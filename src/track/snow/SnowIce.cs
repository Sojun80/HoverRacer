using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>The ice itself: the runs you ride up the walls of, and the cave the second one goes through.</summary>
    public static partial class SnowScenery
    {
        /// <summary>
        /// Ice meshes carry, on top of a normal: metres across and metres along (UV), how
        /// much light comes through from behind and how high up a wall it is (UV2). White ones
        /// (the runs) also get course markings.
        /// </summary>
        internal static SurfaceTool BeginIce()
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            return st;
        }

        private static void IceCorner(SurfaceTool st, Vector3 p, Vector3 normal, float across, float along, float light, float lean, bool marked = false)
        {
            st.SetNormal(normal);
            st.SetColor(marked ? Colors.White : Colors.Black);
            st.SetUV(new Vector2(across, along));
            st.SetUV2(new Vector2(light, lean));
            st.AddVertex(p);
        }

        /// <summary>A flat piece of ice: a-b along its top, d-c along its foot.</summary>
        internal static void IceQuad(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float across, float down, float light)
        {
            float wide = a.DistanceTo(b), deep = a.DistanceTo(d);
            IceCorner(st, a, normal, across, down, light, 1); IceCorner(st, b, normal, across + wide, down, light, 1); IceCorner(st, c, normal, across + wide, down + deep, light, 1);
            IceCorner(st, a, normal, across, down, light, 1); IceCorner(st, c, normal, across + wide, down + deep, light, 1); IceCorner(st, d, normal, across, down + deep, light, 1);
        }

        private static void AddRun(TrackPath path, int from, int to, SurfaceTool ice, SurfaceTool glow)
        {
            for (int i = from; i < to; i++)
            {
                int j = path.Wrap(i + 1);
                if (!path.HasTube(i) && !path.HasTube(j)) continue;
                TubeSlice a = path.Tubes[i], b = path.Tubes[j];
                float along = i * TrackPath.Step;
                for (int k = 0; k < TubeSlice.Strips; k++)
                {
                    float a0 = a.Cut(k), a1 = a.Cut(k + 1), b0 = b.Cut(k), b1 = b.Cut(k + 1);
                    if (a1 - a0 + b1 - b0 < 0.02f) continue;
                    void Corner(int s, TubeSlice slice, float across, float at)
                    {
                        // UV2.y: how high up the wall, 0 on the floor to 1 at the very top.
                        float reach = slice.Reach(across < 0 ? -1 : 1), up = Mathf.Max(Mathf.Abs(across) - slice.Floor, 0.0f) / Mathf.Max(reach - slice.Floor, 0.01f);
                        IceCorner(ice, path.TubePoint(s, across), path.TubeUp(s, across), across, at, 0.35f, up, true);
                    }

                    Corner(i, a, a0, along); Corner(i, a, a1, along); Corner(j, b, b1, along + TrackPath.Step);
                    Corner(i, a, a0, along); Corner(j, b, b1, along + TrackPath.Step); Corner(j, b, b0, along + TrackPath.Step);
                }

                for (int side = -1; side <= 1; side += 2)
                {
                    // A painted rail along the top of the wall, so its edge is easy to see.
                    float ra = side * a.Reach(side), rb = side * b.Reach(side);
                    if (a.Curl(side) < 0.12f || b.Curl(side) < 0.12f) continue;
                    Color block = (i / 2) % 2 == 0 ? (a.Curl(side) > 1.7f ? CornerColor : EdgeColor) : White;
                    Vector3 up = Vector3.Up * 0.35f, outA = CoastKit.Flat(path.Rights[i]) * side * 0.5f, outB = CoastKit.Flat(path.Rights[j]) * side * 0.5f;
                    Vector3 p = path.TubePoint(i, ra), q = path.TubePoint(j, rb), pa = path.TubePoint(i, ra - side * 0.55f, 0.03f), qa = path.TubePoint(j, rb - side * 0.55f, 0.03f);
                    CoastKit.Quad(glow, pa, p + up, q + up, qa, block);
                    CoastKit.Quad(glow, p + up, p + up + outA, q + up + outB, q + up, White);
                }
            }
        }

        // ---- The cave ---------------------------------------------------------

        private const int VaultStrips = 14;
        private static ShaderMaterial _ground; // the snow's own material, for what has to match it

        /// <summary>The cave's roof at sample i, from the top of the left wall of the run over to the right one.</summary>
        private static Vector3 Vault(TrackPath path, int i, int k)
        {
            TubeSlice t = path.Tubes[i];
            Vector2 l = t.At(-t.Reach(-1)), r = t.At(t.Reach(1));
            l += new Vector2(-0.6f, -0.4f); r += new Vector2(0.6f, -0.4f);
            float f = k / (float)VaultStrips, x = Mathf.Lerp(l.X, r.X, f), y = Mathf.Lerp(l.Y, r.Y, f);
            // Bulge out sideways and up, roughly: it's a cave.
            float rise = Mathf.Max(Mathf.Sin(f * Mathf.Pi), 0.0f), lump = Lump(i * 0.31f, k * 0.9f) * 0.9f * rise;
            y = Mathf.Lerp(y, SnowTerrain.CaveRoof - 1.5f, Mathf.Pow(rise, 0.6f)) + lump;
            x += Mathf.Cos(f * Mathf.Pi) * -4.0f * rise;
            return path.Points[i] + path.Rights[i] * x + path.Ups[i] * y;
        }

        private static float Lump(float a, float b) { return Mathf.Sin(a) * 0.5f + Mathf.Sin(a * 2.3f + b * 1.7f) * 0.35f + Mathf.Sin(b * 2.9f + a * 0.6f) * 0.3f; }

        private static void AddCave(Node3D snow, TrackPath main, SnowTerrain land, SurfaceTool paint, Material lit)
        {
            TrackPath path = main.Branch;
            SnowMarks marks = main.Snowfields;
            var random = new RandomNumberGenerator { Seed = 8 };
            var icicle = new Shape();
            icicle.Tube(Vector3.Zero, Vector3.Down, 0.5f, 0.02f, 5, Shape.Of(new Color(0.72f, 0.90f, 1.0f), 1.0f));
            var kit = new CoastKit();
            kit.Define("Icicle", icicle.Done(), CoastKit.Outdoors(0.92f), false, 260.0f);
            SurfaceTool glow = CoastKit.Begin();
            for (int from = marks.CaveFrom; from < marks.CaveTo; from += Stretch)
            {
                SurfaceTool roof = BeginIce();
                for (int i = from; i < Mathf.Min(from + Stretch, marks.CaveTo); i++)
                {
                    for (int k = 0; k < VaultStrips; k++)
                    {
                        Vector3 N(int s, int m) => (Vault(path, s, Mathf.Min(m + 1, VaultStrips)) - Vault(path, s, Mathf.Max(m - 1, 0))).Cross(path.Tangents[s]).Normalized() * -1.0f;
                        void Corner(int s, int m)
                        {
                            // More daylight through the top of the ice.
                            float light = 0.25f + 0.75f * Mathf.Sin(m / (float)VaultStrips * Mathf.Pi);
                            Vector3 n = N(s, m);
                            IceCorner(roof, Vault(path, s, m), n.Dot(path.Ups[s]) > 0.0f ? -n : n, m * 2.4f, s * TrackPath.Step, light, 1.0f);
                        }

                        Corner(i, k); Corner(i, k + 1); Corner(i + 1, k + 1);
                        Corner(i, k); Corner(i + 1, k + 1); Corner(i + 1, k);
                    }

                    if (i % 3 == 0)
                    {
                        int k = random.RandiRange(4, VaultStrips - 4);
                        float thick = random.RandfRange(0.6f, 1.5f), longs = random.RandfRange(1.0f, 3.4f);
                        kit.Add("Icicle", new Transform3D(Basis.Identity.Scaled(new Vector3(thick, longs, thick)), Vault(path, i, k) + Vector3.Up * 0.3f), Colors.White);
                    }

                    if ((i - marks.CaveFrom) % 12 < 5)
                    {
                        // Lamps along the roof, showing the way it bends.
                        for (int side = -1; side <= 1; side += 2)
                        {
                            int k = VaultStrips / 2 + side * 3;
                            Vector3 a = Vault(path, i, k) - path.Ups[i] * 0.25f, b = Vault(path, i + 1, k) - path.Ups[i] * 0.25f, w = path.Rights[i] * 0.35f;
                            CoastKit.Quad(glow, a - w, a + w, b + w, b - w, side < 0 ? new Color(0.45f, 1.0f, 0.75f) : new Color(1.0f, 0.97f, 0.85f));
                        }
                    }
                }

                ShaderMaterial ice = IceMaterial(true, true);
                CoastKit.Show(snow, "CaveRoof", roof, ice);
            }

            CoastKit.Show(snow, "CaveLamps", glow, lit);
            kit.Commit(snow);
            AddCaveFront(snow, main, path, marks.CaveFrom, -1.0f, land);
            AddCaveFront(snow, main, path, marks.CaveTo, 1.0f, land);

            // The roof is solid, for a craft that comes off the top of a wall.
            var faces = new List<Vector3>();
            for (int i = marks.CaveFrom; i < marks.CaveTo; i++)
            {
                for (int k = 0; k < VaultStrips; k++) AddFace(faces, Vault(path, i, k), Vault(path, i, k + 1), Vault(path, i + 1, k + 1), Vault(path, i + 1, k));
            }

            AddBody(snow, "CaveRoofBody", faces, TrackBuilder.WallLayer, null, 0.02f);
        }

        /// <summary>A ragged wall of glacier ice round a mouth of the cave, wide enough to meet the hill.</summary>
        private static void AddCaveFront(Node3D snow, TrackPath main, TrackPath path, int i, float way, SnowTerrain land)
        {
            SurfaceTool st = BeginIce();
            Vector3 along = CoastKit.Flat(path.Tangents[i]) * way, across = CoastKit.Flat(path.Rights[i]), centre = path.Points[i];
            float top = SnowTerrain.CaveRoof + 7.0f;
            var reach = new float[2];
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1.0f : 1.0f;
                reach[s] = path.HalfWidth(i) + 3.0f;
                while (reach[s] < path.HalfWidth(i) + 17.0f && !NearRoad(main, centre + across * side * (reach[s] + 2.0f))) reach[s] += 1.0f;
            }

            TubeSlice tube = path.Tubes[i];
            int n = VaultStrips + 2;
            Vector3 Inner(int k) => k == 0 ? path.TubePoint(i, -tube.Reach(-1)) + Vector3.Down * 3.0f : (k == n ? path.TubePoint(i, tube.Reach(1)) + Vector3.Down * 3.0f : Vault(path, i, k - 1));
            Vector3 Outer(int k)
            {
                float f = k / (float)n, x = k == 0 ? -reach[0] : (k == n ? reach[1] : Mathf.Lerp(-reach[0], reach[1], (k - 1) / (float)(n - 2)));
                float up = k == 0 || k == n ? -6.0f : top * (0.82f + 0.18f * Mathf.Sin((k - 1) / (float)(n - 2) * Mathf.Pi)) + Lump(k * 1.9f, i) * 1.6f;
                return centre + across * x + Vector3.Up * up;
            }

            var front = new List<Vector3>();
            for (int k = 0; k < n; k++)
            {
                Vector3 a = Inner(k), b = Inner(k + 1), c = Outer(k + 1), d = Outer(k);
                Vector3 am = a.Lerp(d, 0.45f) + along * (2.2f + Lump(k, 3.0f)), bm = b.Lerp(c, 0.45f) + along * (2.2f + Lump(k + 1, 3.0f));
                AddFace(front, am, bm, b, a);
                AddFace(front, d - along * 2.0f, c - along * 2.0f, bm, am);
                IceQuad(st, am, bm, b, a, along, k * 3.0f, 0.0f, 0.75f);
                IceQuad(st, d - along * 2.0f, c - along * 2.0f, bm, am, along, k * 3.0f, 4.0f, 0.55f);
            }

            CoastKit.Show(snow, "CaveFront", st, IceMaterial(true));
            AddBody(snow, "CaveFrontBody", front, TrackBuilder.WallLayer, null, 0.05f);

            // Snow over the cave, from the top of the front back to where the hill itself is high enough to cover it.
            SurfaceTool cover = CoastKit.Begin();
            var solid = new List<Vector3>(); // it can be driven on, like the ground round it
            const int ringStep = 4, blend = 4;
            int rings = blend;
            while (rings < 24 && !(Covered(path, i - (int)way * (rings - 2) * ringStep, land) && Covered(path, i - (int)way * (rings - 1) * ringStep, land))) rings++;
            Vector3 Back(int k, int ring)
            {
                int at = i - (int)way * ring * ringStep;
                Vector3 d = Outer(k) - centre, right = CoastKit.Flat(path.Rights[at]);
                if (ring == 0) return centre + d - along * 2.0f;
                // Behind the front it eases down to a low snowy back over the cave, whose sides run out into the land.
                float t = Mathf.SmoothStep(0.0f, 1.0f, ring / (float)blend), side = k * 2 < n ? -1.0f : 1.0f;
                float x = Mathf.Lerp(d.Dot(across), CoverRoom(main, path, at, side) * (2.0f * k / n - 1.0f), t);
                Vector3 p = path.Points[at] + right * x;
                float back = path.Points[at].Y + SnowTerrain.CaveRoof + 1.8f + Lump(k + ring * 2.0f, 1.0f) * 0.5f - Mathf.Max(0.0f, Mathf.Abs(x) - 15.0f) * 0.62f;
                float ground = land.Height(p.X, p.Z) - 0.4f;
                if (k == 0 || k == n) back = Mathf.Min(back, ground);
                return new Vector3(p.X, Mathf.Lerp(centre.Y + d.Y, Mathf.Max(back, ground), t), p.Z);
            }

            SurfaceTool flank = BeginIce(); // where its side drops straight down, beside the road or the lake, it shows the glacier's ice
            for (int ring = 0; ring < rings; ring++)
            {
                for (int k = 0; k < n; k++)
                {
                    int top_ = k == 0 ? 1 : n - 1, foot = k == 0 ? 0 : n;
                    bool cliff = (k == 0 || k == n - 1) && Back(top_, ring).Y - Back(foot, ring).Y > 5.0f;
                    if (cliff) Flank(flank, Back(top_, ring), Back(top_, ring + 1), Back(foot, ring + 1), Back(foot, ring), across * (k == 0 ? -1.0f : 1.0f), ring);

                    foreach (var (r, m) in new[] { (ring, k), (ring, k + 1), (ring + 1, k + 1), (ring, k), (ring + 1, k + 1), (ring + 1, k) })
                    {
                        Vector3 up = (Back(Mathf.Min(m + 1, n), r) - Back(Mathf.Max(m - 1, 0), r)).Cross(CoastKit.Flat(path.Tangents[i])).Normalized();
                        solid.Add(Back(m, r));
                        if (cliff) continue;
                        cover.SetNormal(((up.Y < 0.0f ? -up : up) + Vector3.Up * 0.8f).Normalized()); // snow right down its sides
                        cover.SetColor(Colors.Black);
                        cover.AddVertex(Back(m, r));
                    }
                }
            }

            CoastKit.Show(snow, "CaveCover", cover, _ground);
            CoastKit.Show(snow, "CaveFlank", flank, IceMaterial(true));
            AddBody(snow, "CaveCoverGround", solid, TrackBuilder.RoadLayer, TrackBuilder.OffRoadGroup, 0.15f);
        }

        /// <summary>One piece of the glacier's side, a-b along its top and d-c along its foot, broken up into bulges and hollows.</summary>
        private static void Flank(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 out_, int piece)
        {
            const int wide = 3, tall = 6;
            Vector3 P(int x, int y)
            {
                float u = x / (float)wide, v = y / (float)tall, bulge = piece == 0 && x == 0 ? 0.0f : Mathf.Sin(v * Mathf.Pi); // its front edge stays on the ice front
                return a.Lerp(b, u).Lerp(d.Lerp(c, u), v) + out_ * bulge * (0.7f + 0.8f * Lump((piece * wide + x) * 1.7f, v * 5.0f));
            }

            for (int x = 0; x < wide; x++)
            {
                for (int y = 0; y < tall; y++)
                {
                    Vector3 p = P(x, y), q = P(x + 1, y), r = P(x + 1, y + 1), s = P(x, y + 1), n = (q - p).Cross(s - p).Normalized();
                    IceQuad(st, p, q, r, s, n.Dot(out_) < 0.0f ? -n : n, (piece * wide + x) * 2.7f, y * 3.0f, 0.3f + 0.4f * (1.0f - y / (float)tall));
                }
            }
        }

        /// <summary>True where the hill lies over the whole width of the cave, so nothing of it shows from above.</summary>
        private static bool Covered(TrackPath cave, int i, SnowTerrain land)
        {
            Vector3 p = cave.Points[i], right = CoastKit.Flat(cave.Rights[i]);
            for (float x = -14.0f; x <= 14.0f; x += 2.0f)
            {
                if (land.Height(p + right * x) < p.Y + SnowTerrain.CaveRoof + 1.4f) return false;
            }

            return true;
        }

        /// <summary>How far out to one side the snow over the cave may run: to where it has come down to the land, or short of a road.</summary>
        private static float CoverRoom(TrackPath main, TrackPath cave, int i, float side)
        {
            float x = 16.0f;
            while (x < 38.0f && !NearRoad(main, cave.Points[i] + CoastKit.Flat(cave.Rights[i]) * side * (x + 3.0f))) x += 1.0f;
            return x;
        }

        private static bool NearRoad(TrackPath road, Vector3 p)
        {
            for (int i = 0; i < road.Count; i += 2)
            {
                if (new Vector2(road.Points[i].X - p.X, road.Points[i].Z - p.Z).Length() < road.HalfWidth(i) + 1.5f) return true;
            }

            return false;
        }
    }
}
