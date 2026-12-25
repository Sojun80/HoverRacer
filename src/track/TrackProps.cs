using Godot;
using System.Collections.Generic;
using System.Linq;

namespace HoverRacer
{
    /// <summary>
    /// What a track file can add to a track without a look of its own: tunnel roofs, and simple scenery by
    /// name. Nothing is ever put on or over another piece of road, except the arches, which stand across it.
    /// </summary>
    public static class TrackProps
    {
        public static readonly string[] Names = { "pines", "rocks", "poles", "arch" };
        private const float Clear = 3.0f; // metres kept free beside any road

        public static void Build(Node3D root, TrackPath path)
        {
            var solid = new List<Vector3>();
            var roads = path.Branch != null ? new[] { path, path.Branch } : new[] { path };
            foreach (TrackPath road in roads)
            {
                foreach (TrackRoof roof in road.Roofs) AddRoof(root, road, roof, solid);
            }

            foreach (string name in Names)
            {
                var places = new List<Transform3D>();
                foreach (TrackPath road in roads)
                {
                    foreach (TrackProp prop in road.Props.Where(p => p.Name == name)) Plan(roads, road, prop, places);
                }

                if (places.Count > 0) Plant(root, name, places, solid);
            }

            if (solid.Count == 0) return;
            var body = new StaticBody3D { Name = "Props", CollisionLayer = TrackBuilder.WallLayer, CollisionMask = 0, PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.05f, Bounce = 0.0f } };
            var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
            shape.SetFaces(solid.ToArray());
            body.AddChild(new CollisionShape3D { Shape = shape });
            root.AddChild(body);
        }

        /// <summary>A flat-topped arch from the top of one wall to the top of the other, with a lamp strip every 12 m.</summary>
        private static void AddRoof(Node3D root, TrackPath road, TrackRoof roof, List<Vector3> solid)
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            var lamps = new SurfaceTool();
            lamps.Begin(Mesh.PrimitiveType.Triangles);
            Vector3 P(int i, int cut)
            {
                i = road.Wrap(i);
                float across = new[] { -1.0f, -0.7f, 0.7f, 1.0f }[cut] * road.HalfWidth(i);
                return road.Points[i] + road.Rights[i] * across + road.Ups[i] * (roof.Height + (cut is 1 or 2 ? 1.6f : 0.0f));
            }

            void Quad(SurfaceTool to, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
            {
                foreach (Vector3 v in new[] { a, b, c, a, c, d })
                {
                    to.SetNormal(n);
                    to.AddVertex(v);
                }
            }

            for (int i = roof.From; i < roof.To; i++)
            {
                Vector3 down = -road.Ups[road.Wrap(i)];
                for (int cut = 0; cut < 3; cut++)
                {
                    Vector3 a = P(i, cut), b = P(i, cut + 1), c = P(i + 1, cut + 1), d = P(i + 1, cut);
                    Quad(st, a, b, c, d, down);
                    solid.AddRange(new[] { a, b, c, a, c, d });
                }

                if ((i - roof.From) % 6 == 2)
                {
                    Vector3 a = P(i, 1) + down * 0.1f, b = P(i, 2) + down * 0.1f, along = road.Tangents[road.Wrap(i)] * 0.5f;
                    Quad(lamps, a, b, b + along, a + along, down);
                }
            }

            root.AddChild(new MeshInstance3D { Name = "TunnelRoof", Mesh = st.Commit(), MaterialOverride = Plain(new Color(0.36f, 0.38f, 0.42f)) });
            var light = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1.0f, 0.93f, 0.75f), CullMode = BaseMaterial3D.CullModeEnum.Disabled };
            root.AddChild(new MeshInstance3D { Name = "TunnelLamps", Mesh = lamps.Commit(), MaterialOverride = light });
        }

        private static StandardMaterial3D Plain(Color color) => new StandardMaterial3D { AlbedoColor = color, Roughness = 0.9f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };

        /// <summary>Always the same scatter for the same line: the wobble comes from the place, not from chance.</summary>
        private static float Wobble(int i, int salt) => (float)(((uint)(i * 73856093) ^ (uint)(salt * 19349663)) % 1000u) / 999.0f;

        private static void Plan(TrackPath[] roads, TrackPath road, TrackProp prop, List<Transform3D> places)
        {
            int every = Mathf.Max(Mathf.RoundToInt(prop.Every / TrackPath.Step), 1);
            for (int i = prop.From; i <= prop.To; i += every)
            {
                int at = road.Wrap(i);
                Vector3 ahead = new Vector3(road.Tangents[at].X, 0.0f, road.Tangents[at].Z).Normalized();
                if (prop.Name == "arch")
                {
                    var across = new Basis(ahead.Cross(Vector3.Up), Vector3.Up, -ahead);
                    places.Add(new Transform3D(across * Basis.FromScale(new Vector3(road.HalfWidth(at) * 2.0f + 2.0f, 1.0f, 1.0f)), road.Points[at]));
                    continue;
                }

                foreach (int side in new[] { -1, 1 })
                {
                    if (prop.Side != 0 && prop.Side != side) continue;
                    bool even = prop.Name == "poles";
                    float past = prop.Out + (even ? 0.0f : 8.0f * Wobble(at, side + 5)), size = even ? 1.0f : 0.75f + 0.6f * Wobble(at, side + 9);
                    Vector3 p = road.Points[at] + road.Rights[at] * side * (road.HalfWidth(at) + past);
                    p.Y = 0.0f; // the floor
                    if (roads.Any(r => Enumerable.Range(0, r.Count).Any(k => new Vector2(r.Points[k].X - p.X, r.Points[k].Z - p.Z).Length() < r.HalfWidth(k) + Clear))) continue;
                    places.Add(new Transform3D(new Basis(Vector3.Up, 6.28f * Wobble(at, side + 2)).Scaled(Vector3.One * size), p));
                }
            }
        }

        private static void Plant(Node3D root, string name, List<Transform3D> places, List<Vector3> solid)
        {
            // Each kind is a few plain shapes: mesh, colour, where, and whether a car hits it.
            var parts = name switch
            {
                "pines" => new (Mesh mesh, Color color, Vector3 at, bool hard)[]
                {
                    (new CylinderMesh { TopRadius = 0.35f, BottomRadius = 0.5f, Height = 4.0f, RadialSegments = 7, Rings = 0 }, new Color(0.35f, 0.25f, 0.18f), new Vector3(0.0f, 2.0f, 0.0f), true),
                    (new CylinderMesh { TopRadius = 0.0f, BottomRadius = 3.0f, Height = 6.0f, RadialSegments = 8, Rings = 0 }, new Color(0.13f, 0.34f, 0.2f), new Vector3(0.0f, 6.0f, 0.0f), false),
                    (new CylinderMesh { TopRadius = 0.0f, BottomRadius = 2.1f, Height = 5.0f, RadialSegments = 8, Rings = 0 }, new Color(0.16f, 0.4f, 0.24f), new Vector3(0.0f, 9.5f, 0.0f), false),
                },
                "rocks" => new (Mesh, Color, Vector3, bool)[] { (new SphereMesh { Radius = 2.4f, Height = 3.8f, RadialSegments = 7, Rings = 3 }, new Color(0.45f, 0.45f, 0.48f), new Vector3(0.0f, 0.7f, 0.0f), true) },
                "poles" => new (Mesh, Color, Vector3, bool)[]
                {
                    (new CylinderMesh { TopRadius = 0.18f, BottomRadius = 0.25f, Height = 9.0f, RadialSegments = 7, Rings = 0 }, new Color(0.8f, 0.82f, 0.86f), new Vector3(0.0f, 4.5f, 0.0f), true),
                    (new SphereMesh { Radius = 0.5f, Height = 1.0f, RadialSegments = 8, Rings = 4 }, new Color(1.0f, 0.55f, 0.1f), new Vector3(0.0f, 9.3f, 0.0f), false),
                },
                _ => new (Mesh, Color, Vector3, bool)[] // an arch: as wide as its road, so made 1 m wide here
                {
                    (new BoxMesh { Size = new Vector3(0.03f, 11.0f, 1.0f) }, new Color(0.9f, 0.45f, 0.1f), new Vector3(-0.5f, 5.0f, 0.0f), true),
                    (new BoxMesh { Size = new Vector3(0.03f, 11.0f, 1.0f) }, new Color(0.9f, 0.45f, 0.1f), new Vector3(0.5f, 5.0f, 0.0f), true),
                    (new BoxMesh { Size = new Vector3(1.03f, 1.6f, 1.2f) }, new Color(0.95f, 0.95f, 0.97f), new Vector3(0.0f, 11.0f, 0.0f), true),
                },
            };
            foreach ((Mesh mesh, Color color, Vector3 at, bool hard) in parts)
            {
                var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = places.Count };
                Vector3[] faces = hard ? mesh.GetFaces() : System.Array.Empty<Vector3>();
                for (int k = 0; k < places.Count; k++)
                {
                    Transform3D t = places[k].TranslatedLocal(at);
                    many.SetInstanceTransform(k, t);
                    foreach (Vector3 v in faces) solid.Add(t * v);
                }

                var node = new MultiMeshInstance3D { Name = "Scenery_" + name, Multimesh = many, MaterialOverride = Plain(color) };
                root.AddChild(node);
                bool first = mesh == parts[0].Item1; // the other parts are the same things again
                SceneryNotes.Add(node, first ? name : null, first ? places.Select(p => p.TranslatedLocal(at)).ToArray() : null, first ? new[] { SceneryNotes.Number("src/track/TrackProps.cs", nameof(Plant)) } : null);
            }
        }
    }
}
