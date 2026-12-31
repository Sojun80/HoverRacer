using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>Turns a TrackPath into a road with walls: one mesh to see, one collision shape to drive on.</summary>
    public static class TrackBuilder
    {
        public const string TrackGroup = "track";
        public const uint RoadLayer = 1;   // what the hover rays stand on
        public const uint WallLayer = 2;   // walls: the craft bumps them, the hover rays ignore them
        public const uint CarLayer = 4;    // the cars themselves
        /// <summary>Ground beside the road you can drive on, slower and looser: run-off strips and, off-road, the land.</summary>
        public const string OffRoadGroup = "offroad";
        /// <summary>Patches lying on the road: water is slippery, sand drags.</summary>
        public const string WaterGroup = "surface_water";
        public const string SandGroup = "surface_sand";
        /// <summary>Slick ice: patches on the road, and the ice runs.</summary>
        public const string IceGroup = "surface_ice";

        public static Node3D Build(TrackPath path)
        {
            SceneryNotes.Clear();
            var root = new Node3D { Name = "Track_" + path.Name.Replace(" ", "") };
            var surfaces = new DetailSet { Name = "Surfaces" }; // swaps the road's plain looks for the fine ones above PLAIN
            if (path.Coast)
            {
                // First, because off-road it decides where the barriers come away.
                CoastScenery.Build(root, path, surfaces);
            }

            if (path.Snow)
            {
                SnowScenery.Build(root, path, surfaces); // first too: it opens the edges
            }

            if (path.Forest)
            {
                ForestScenery.Build(root, path, surfaces); // and here
            }

            if (path.Scrap)
            {
                ScrapScenery.Build(root, path, surfaces);
            }

            var body = new StaticBody3D { Name = "TrackBody", PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.15f, Bounce = 0.0f } };
            body.AddToGroup(TrackGroup);
            root.AddChild(body);
            var wallBody = new StaticBody3D { Name = "TrackWalls", CollisionLayer = WallLayer, CollisionMask = 0, PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.05f, Bounce = 0.0f } };
            root.AddChild(wallBody);

            SurfaceTool road = RoadSurface.Begin();
            var walls = new SurfaceTool();
            walls.Begin(Mesh.PrimitiveType.Triangles);
            var faces = new List<Vector3>();
            var wallFaces = new List<Vector3>();

            var apronFaces = new List<Vector3>();
            // The main road and, if there is one, the alternate route.
            foreach (TrackPath p in path.Branch != null ? new[] { path, path.Branch } : new[] { path })
            {
                AddRoad(path, p, road, walls, faces, wallFaces);
                foreach (TrackApron a in p.Aprons)
                {
                    AddApron(p, a, apronFaces);
                }
            }

            foreach (TrackLedge ledge in path.Ledges)
            {
                AddLedge(path, ledge, wallFaces);
            }

            for (int end = 0; path.Branch != null && !path.OpenJunctions && end < 2; end++)
            {
                // The outer wall: one unbroken surface from the main road's to the alternate route's.
                (int om, int ok) = end == 0 ? path.OuterSplit : path.OuterMeet;
                Vector3 onMain = path.Points[om] + path.Rights[om] * path.HalfWidth(om), onBranch = path.Branch.Points[ok] + path.Branch.Rights[ok] * path.Branch.HalfWidth(ok);
                Solid(wallFaces, onMain, onBranch, onBranch + path.Branch.Ups[ok] * path.Branch.RightWalls[ok], onMain + path.Ups[om] * path.RightWalls[om]);

                if (end == 0 && path.ForkSigns)
                {
                    wallBody.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = ForkSigns.Solid(path) } });
                    continue;
                }

                if (end == 1 && path.OpenMeet) continue;
                (Vector3 tip, Vector3 main, Vector3 side, Vector3 up, float height) = path.Nose(end == 0);
                foreach (Vector3 to in new[] { main, side })
                {
                    Quad(walls, wallFaces, tip, to, to + up * height, tip + up * height, up, up, 0.0f, 1.0f);
                }

                // Solid inside, so nothing can be squeezed through between the two walls.
                int on = end == 0 ? 6 : -6;
                int m = path.Wrap((end == 0 ? path.SplitMain : path.MeetMain) + on), k = path.Branch.Wrap((end == 0 ? path.SplitBranch : path.MeetBranch) + on);
                var wedge = new List<Vector3>();
                foreach (Vector3 p in new[] { tip, main, side, path.Points[m] + path.Rights[m] * path.HalfWidth(m), path.Branch.Points[k] - path.Branch.Rights[k] * path.Branch.HalfWidth(k) })
                {
                    wedge.Add(p - up);
                    wedge.Add(p + up * height);
                }

                wallBody.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = wedge.ToArray() } });
            }

            var roadMat = new StandardMaterial3D
            {
                AlbedoTexture = RoadTexture(),
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
                Roughness = 0.85f,
            };
            var wallMat = new StandardMaterial3D
            {
                AlbedoTexture = WallTexture(),
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
            };

            road.GenerateTangents();
            var roadNode = new MeshInstance3D { Name = "Road", Mesh = road.Commit(), MaterialOverride = path.NightCity ? CityScenery.RoadMaterial() : (path.Coast ? CoastScenery.RoadMaterial() : (path.Snow ? SnowScenery.RoadMaterial() : (path.Forest ? ForestScenery.RoadMaterial() : (path.Scrap ? ScrapScenery.RoadMaterial() : roadMat)))) };
            root.AddChild(roadNode);
            if (path.NightCity) surfaces.Swap(roadNode, CityScenery.FineRoadMaterial());
            if (path.Coast) surfaces.Swap(roadNode, CoastScenery.FineRoadMaterial());
            if (path.Snow) surfaces.Swap(roadNode, SnowScenery.FineRoadMaterial());
            if (path.Forest) surfaces.Swap(roadNode, ForestScenery.FineRoadMaterial());
            if (!path.NightCity && !path.Coast && !path.Snow && !path.Forest && !path.Scrap) // these draw their own barriers
            {
                root.AddChild(new MeshInstance3D { Name = "Walls", Mesh = walls.Commit(), MaterialOverride = wallMat });
            }


            var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
            shape.SetFaces(faces.ToArray());
            body.AddChild(new CollisionShape3D { Shape = shape });
            var wallShape = new ConcavePolygonShape3D { BackfaceCollision = true };
            wallShape.SetFaces(wallFaces.ToArray());
            wallBody.AddChild(new CollisionShape3D { Shape = wallShape });

            if (apronFaces.Count > 0)
            {
                var apronBody = new StaticBody3D { Name = "Aprons", PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.15f, Bounce = 0.0f } };
                apronBody.AddToGroup(OffRoadGroup);
                var apronShape = new ConcavePolygonShape3D { BackfaceCollision = true };
                apronShape.SetFaces(apronFaces.ToArray());
                apronBody.AddChild(new CollisionShape3D { Shape = apronShape });
                root.AddChild(apronBody);
            }

            IceRun.AddBody(root, path);
            if (!path.Scrap) PipeLook.Build(root, path, p => 0.0f);
            if (path.Signs && !path.Scrap) TurnSigns.Build(root, path, _ => 0.0f, p => TurnSigns.Beside(path, p, 0.6f), CoastKit.Paint(), CoastKit.Glow());
            AddStartLine(root, path);
            if (path.NightCity)
            {
                CityScenery.Build(root, path, surfaces);
            }

            AddPatches(root, path, surfaces);
            BoostPads.Build(root, path);
            TrackProps.Build(root, path);
            BrandSigns.Build(root, path);
            root.AddChild(surfaces);
            return root;
        }

        /// <summary>Puddles and drifted sand: a thin layer just above the road that the hover rays stand on.</summary>
        private static void AddPatches(Node3D root, TrackPath path, DetailSet surfaces)
        {
            for (int kind = 0; kind < 3; kind++)
            {
                bool water = kind == 0, ice = kind == 2;
                var st = new SurfaceTool();
                st.Begin(Mesh.PrimitiveType.Triangles);
                var faces = new List<Vector3>();
                foreach (RoadPatch patch in path.Patches)
                {
                    if (patch.Water != water || patch.Ice != ice) continue;
                    int n = patch.To - patch.From;
                    for (int i = patch.From; i < patch.To; i++)
                    {
                        // Rounded ends: narrow at each end, full width in the middle.
                        float ShapeAt(int k) => Mathf.Sqrt(Mathf.Clamp(Mathf.Sin(Mathf.Pi * (k - patch.From) / Mathf.Max(n, 1)), 0.0f, 1.0f));
                        Vector3 P(int k, float across) => patch.Width <= 0.0f
                            ? path.Points[path.Wrap(k)] + path.Rights[path.Wrap(k)] * across * path.HalfWidth(k) + path.Ups[path.Wrap(k)] * 0.04f
                            : path.Points[path.Wrap(k)] + path.Rights[path.Wrap(k)] * (patch.Centre + across * patch.Width * 0.5f * Mathf.Max(ShapeAt(k), 0.15f)) + path.Ups[path.Wrap(k)] * 0.04f;
                        Vector3 a = P(i, -1.0f), b = P(i, 1.0f), c = P(i + 1, 1.0f), d = P(i + 1, -1.0f);
                        foreach (Vector3 v in new[] { a, c, b, a, d, c })   // wound so the top face faces up
                        {
                            st.SetNormal(path.Ups[path.Wrap(i)]);
                            st.AddVertex(v);
                            faces.Add(v);
                        }
                    }
                }

                if (faces.Count == 0) continue;
                Material mat = ice ? SnowScenery.IceMaterial(false) : new StandardMaterial3D
                {
                    AlbedoColor = water ? path.Scrap ? new Color(0.10f, 0.15f, 0.18f, 0.80f) : new Color(0.42f, 0.72f, 0.95f, 0.62f) : new Color(0.8f, 0.68f, 0.46f),
                    Transparency = water ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
                    Roughness = water ? 0.03f : 0.95f,
                    Metallic = water ? 0.4f : 0.0f,
                    MetallicSpecular = water ? 1.0f : 0.3f,
                    EmissionEnabled = water && !path.Scrap,
                    Emission = new Color(0.12f, 0.3f, 0.45f),
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                };
                var node = new MeshInstance3D { Name = water ? "Puddles" : (ice ? "Ice" : "DriftedSand"), Mesh = st.Commit(), MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                root.AddChild(node);
                if (ice) surfaces.Follow((ShaderMaterial)mat);
                else if (!(water && path.Scrap)) surfaces.Swap(node, water ? (path.Forest ? ForestScenery.PuddleMaterial() : CoastScenery.PuddleMaterial()) : CoastScenery.SandPatchMaterial());
                var body = new StaticBody3D { Name = water ? "PuddleBody" : (ice ? "IceBody" : "SandBody"), CollisionMask = 0 };
                body.AddToGroup(water ? WaterGroup : (ice ? IceGroup : SandGroup));
                var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
                shape.SetFaces(faces.ToArray());
                body.AddChild(new CollisionShape3D { Shape = shape });
                root.AddChild(body);
            }
        }

        private static void AddRoad(TrackPath main, TrackPath path, SurfaceTool road, SurfaceTool walls, List<Vector3> faces, List<Vector3> wallFaces)
        {
            float v = 0.0f;
            for (int i = 0; i < path.Segments; i++)
            {
                int j = path.Wrap(i + 1);
                if (path.HasTube(i) || path.HasTube(j))
                {
                    if (path.HasTube(i) && path.Tubes[i].Unrolling && path.LeftWalls[i] >= 0.0f)
                    {
                        // Where a pipe lies flat and narrows to the road, it has the road's walls.
                        Vector3 At(int k, int side) => path.TubePoint(k, side * path.Tubes[k].Reach(side));
                        float w0 = v / 8.0f, w1 = (v + TrackPath.Step) / 8.0f;
                        Quad(walls, wallFaces, At(i, -1), At(j, -1), At(j, -1) + path.Ups[j] * path.LeftWalls[j], At(i, -1) + path.Ups[i] * path.LeftWalls[i], path.Rights[i], path.Rights[j], w0, w1);
                        Quad(walls, wallFaces, At(j, 1), At(i, 1), At(i, 1) + path.Ups[i] * path.RightWalls[i], At(j, 1) + path.Ups[j] * path.RightWalls[j], -path.Rights[j], -path.Rights[i], w1, w0);
                    }

                    v += TrackPath.Step;
                    continue; // an ice run is a surface of its own (IceRun)
                }

                if (path.Gap[i] || path.Gap[j])
                {
                    v += TrackPath.Step;
                    continue;
                }

                Vector3 l0 = path.Points[i] - path.Rights[i] * path.LeftEdge[i];
                Vector3 r0 = path.Points[i] + path.Rights[i] * path.HalfWidth(i);
                Vector3 l1 = path.Points[j] - path.Rights[j] * path.LeftEdge[j];
                Vector3 r1 = path.Points[j] + path.Rights[j] * path.HalfWidth(j);
                if (path.LeftEdge[i] + path.HalfWidth(i) < 0.05f && path.LeftEdge[j] + path.HalfWidth(j) < 0.05f)
                {
                    v += TrackPath.Step;
                    continue; // an alternate route that is still entirely on the main road
                }

                float v0 = v / 8.0f, v1 = (v + TrackPath.Step) / 8.0f;
                // Where a branch is trimmed against the main road its lane line still runs down the middle of its own lane.
                float u0 = 0.5f - 0.5f * path.LeftEdge[i] / path.HalfWidth(i), u1 = 0.5f - 0.5f * path.LeftEdge[j] / path.HalfWidth(j);
                RoadSurface.Quad(road, main, path, i, j, l0, r0, r1, l1, v, u0, u1);
                Solid(faces, l0, r0, r1, l1);

                // Walls on both edges, standing along the road's own up direction.
                // A side with no height on either sample is an open edge: no wall at all.
                float li = path.LeftWalls[i], lj = path.LeftWalls[j], ri = path.RightWalls[i], rj = path.RightWalls[j];
                if (Mathf.Min(li, lj) >= 0.0f && li + lj > 0.0f)
                {
                    Quad(walls, wallFaces, l0, l1, l1 + path.Ups[j] * lj, l0 + path.Ups[i] * li, path.Rights[i], path.Rights[j], v0, v1);
                }

                if (Mathf.Min(ri, rj) >= 0.0f && ri + rj > 0.0f)
                {
                    // Drawn walls overlap where one road's takes over from the other's; solid ones must not.
                    bool solid = main.Branch == null || (path == main
                        ? i < main.OuterSplit.Main || (i >= main.SplitMain && i < main.MeetMain) || i >= main.OuterMeet.Main
                        : i >= main.OuterSplit.Branch && i < main.OuterMeet.Branch);
                    Quad(walls, solid ? wallFaces : null, r1, r0, r0 + path.Ups[i] * ri, r1 + path.Ups[j] * rj, -path.Rights[j], -path.Rights[i], v1, v0);
                }

                v += TrackPath.Step;
            }
        }

        public const float ChinBack = 3.2f, ChinDrop = 2.4f; // how the far edge of a jump slopes away under the road

        /// <summary>
        /// The far edge of a jump slopes back under the road, and is solid: a craft that
        /// comes in too low is turned down into the hole instead of stopping dead against
        /// the edge or wedging under it.
        /// </summary>
        private static void AddLedge(TrackPath path, TrackLedge ledge, List<Vector3> wallFaces)
        {
            int m = ledge.Land;
            Vector3 l = path.Points[m] - path.Rights[m] * path.LeftEdge[m], r = path.Points[m] + path.Rights[m] * path.HalfWidth(m);
            Vector3 under = (path.Tangents[m] * ChinBack - path.Ups[m] * ChinDrop) * 3.0f, skin = path.Ups[m] * -0.05f;
            Solid(wallFaces, l + skin, r + skin, r + under, l + under);
        }

        /// <summary>The strip of roof beside an open edge: solid enough to drive back from, but not part of the track.</summary>
        private static void AddApron(TrackPath path, TrackApron apron, List<Vector3> faces)
        {
            for (int i = apron.From; i < apron.To; i++)
            {
                Vector3 a = ApronPoint(path, apron, i, 0.0f), b = ApronPoint(path, apron, i, apron.Width);
                Vector3 c = ApronPoint(path, apron, i + 1, apron.Width), d = ApronPoint(path, apron, i + 1, 0.0f);
                faces.Add(a); faces.Add(b); faces.Add(c);
                faces.Add(a); faces.Add(c); faces.Add(d);
            }
        }

        /// <summary>A point on an apron, `out_` metres beyond the road edge.</summary>
        public static Vector3 ApronPoint(TrackPath path, TrackApron apron, int i, float out_)
        {
            i = path.Wrap(i);
            return path.Points[i] + path.Rights[i] * apron.Side * (path.HalfWidth(i) + out_) - path.Ups[i] * apron.Drop;
        }

        private static void Quad(SurfaceTool st, List<Vector3> faces, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n0, Vector3 n1, float v0, float v1, float u0 = 0.0f, float u1 = 0.0f)
        {
            // a-b at v0, c-d at v1 (a/d on u=0 side, b/c on u=1 side)
            Tri(st, a, b, c, n0, n0, n1, new Vector2(u0, v0), new Vector2(1, v0), new Vector2(1, v1));
            Tri(st, a, c, d, n0, n1, n1, new Vector2(u0, v0), new Vector2(1, v1), new Vector2(u1, v1));
            if (faces != null)
            {
                Solid(faces, a, b, c, d);
            }
        }

        private static void Solid(List<Vector3> faces, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            faces.Add(a); faces.Add(b); faces.Add(c);
            faces.Add(a); faces.Add(c); faces.Add(d);
        }

        private static void Tri(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            st.SetNormal(na); st.SetUV(ua); st.AddVertex(a);
            st.SetNormal(nb); st.SetUV(ub); st.AddVertex(b);
            st.SetNormal(nc); st.SetUV(uc); st.AddVertex(c);
        }

        private static void AddStartLine(Node3D root, TrackPath path)
        {
            // A chequered strip across the road at the start line.
            var mesh = new BoxMesh { Size = new Vector3(path.HalfWidth(0) * 2.0f, 0.05f, 3.0f) };
            var mat = new StandardMaterial3D { AlbedoTexture = CheckerStrip(), TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest };
            Transform3D t = path.SpawnTransform(0, 0.03f);
            root.AddChild(new MeshInstance3D { Name = "StartLine", Mesh = mesh, MaterialOverride = mat, Transform = t });
        }

        private static ImageTexture RoadTexture()
        {
            const int w = 64, h = 64;
            var img = Image.CreateEmpty(w, h, false, Image.Format.Rgb8);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Alternating bands along the road for a sense of speed,
                    // white edge lines and a dashed centre line.
                    Color c = y < h / 2 ? new Color(0.20f, 0.21f, 0.24f) : new Color(0.25f, 0.26f, 0.29f);
                    if (x <= 1 || x >= w - 2) c = new Color(0.92f, 0.92f, 0.92f);
                    if ((x == w / 2 || x == w / 2 - 1) && y < h / 2) c = new Color(0.85f, 0.75f, 0.2f);
                    img.SetPixel(x, y, c);
                }
            }

            img.GenerateMipmaps();
            return ImageTexture.CreateFromImage(img);
        }

        private static ImageTexture WallTexture()
        {
            const int w = 16, h = 16;
            var img = Image.CreateEmpty(w, h, false, Image.Format.Rgb8);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    img.SetPixel(x, y, y < h / 2 ? new Color(0.85f, 0.15f, 0.15f) : new Color(0.92f, 0.92f, 0.92f));
                }
            }

            img.GenerateMipmaps();
            return ImageTexture.CreateFromImage(img);
        }

        private static ImageTexture CheckerStrip()
        {
            const int w = 16, h = 4;
            var img = Image.CreateEmpty(w, h, false, Image.Format.Rgb8);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    img.SetPixel(x, y, ((x + y) % 2 == 0) ? Colors.White : new Color(0.05f, 0.05f, 0.05f));
                }
            }

            return ImageTexture.CreateFromImage(img);
        }
    }
}
