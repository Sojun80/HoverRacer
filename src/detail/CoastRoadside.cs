using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The roadside of Riviera Keys: broken boulders with small stones round their feet, and on the open
    /// ground beside the road tufts, taller clumps, flowers and low shrubs. Only what you see: nothing here
    /// is solid, and it all stays low enough to look over. The boulders keep the places and the solid shapes
    /// CoastOffRoad gives them.
    /// </summary>
    public static partial class CoastScenery
    {
        /// <summary>The open ground beside one side of a road, as AddEmbankments laid it: a row of points per sample, or null.</summary>
        private struct Verge
        {
            public TrackPath Road;
            public int Side;
            public Vector3[][] Rows;
        }

        private static readonly List<Verge> _verges = new List<Verge>();
        private const int RockKinds = 3;

        private static readonly Color[] RockTints = { new Color(0.74f, 0.66f, 0.55f), new Color(0.66f, 0.62f, 0.57f), new Color(0.78f, 0.64f, 0.49f), new Color(0.60f, 0.56f, 0.50f) };
        private static readonly Color[] WildFlowers = { new Color(0.97f, 0.96f, 0.90f), new Color(0.99f, 0.82f, 0.20f), new Color(0.90f, 0.20f, 0.14f), new Color(0.62f, 0.44f, 0.86f) };

        private static void DefineRoadside(Dressing d)
        {
            ShaderMaterial rock = RockMaterial(), plant = TurfMaterial();
            d.Set.Follow(plant);
            for (int k = 0; k < RockKinds; k++)
            {
                d.Kit.Define("Boulder" + k, BrokenRock(k + 1, 16, 34), 0.05f, 0.0f, true, false, 240.0f, rock, 0.0f, 0.05f);
                d.Kit.Define("Stone" + k, BrokenRock(k + 7, 11, 0), 0.05f, 190.0f, true, false, 80.0f, rock);
            }

            d.Kit.Define("Tuft", TuftMesh(22, 0.62f, 0.15f, 0.34f, 0.08f), 0.05f, TurfRange, false, true, 40.0f, plant);
            d.Kit.Define("Clump", TuftMesh(34, 0.36f, 0.42f, 0.82f, 0.075f), 0.05f, TurfRange, false, true, 40.0f, plant);
            d.Kit.Define("Wildflowers", FlowerMesh(), 0.05f, TurfRange, false, true, 40.0f, plant);
            d.Kit.Define("LowShrub", ShrubMesh(), 0.05f, TurfRange, false, false, 40.0f, plant);
        }

        private const float TurfRange = 130.0f; // metres, at the top DETAIL step

        private static void AddRock(Dressing d, string kind, Transform3D at, float ground)
        {
            // The number is where the ground meets it, in the rock's own height, for the dirt at its foot.
            float foot = (ground - at.Origin.Y) / at.Basis.Scale.Y;
            // Its kind and tint come from where it lies, which leaves the random numbers of everything else alone.
            int pick = Mathf.Abs(Mathf.FloorToInt(at.Origin.X * 7.3f) + Mathf.FloorToInt(at.Origin.Z * 11.9f));
            d.Kit.Add(kind + pick % RockKinds, at, RockTints[pick / RockKinds % RockTints.Length] * (0.90f + pick % 7 * 0.03f), foot);
        }

        private static void DressRoadside(Dressing d)
        {
            var near = new RoadFinder(d.Town.Roads);
            foreach (Transform3D rock in _rocks)
            {
                Vector3 c = rock.Origin;
                float size = rock.Basis.Scale.X, ground = SurfaceHeight(d, near, c);
                AddRock(d, "Boulder", rock, ground);
                for (int k = 0; k < 11; k++)
                {
                    // Pieces that broke off it, half sunk, close in so they read as part of it.
                    float a = d.Rand(0, Mathf.Tau), s = d.Rand(0.22f, 0.75f), r = size * 0.47f + d.Rand(-0.1f, 0.75f);
                    Vector3 p = c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                    if (near.Gap(p) < 1.5f) continue;
                    p.Y = SurfaceHeight(d, near, p) + s * 0.10f;
                    AddRock(d, "Stone", new Transform3D(new Basis(Vector3.Up, d.Rand(0, 6)).Scaled(new Vector3(s, s * 0.7f, s * d.Rand(0.8f, 1.2f))), p), p.Y - s * 0.10f);
                }

                for (int k = 0; k < 15; k++)
                {
                    float a = d.Rand(0, Mathf.Tau), r = size * 0.46f + d.Rand(0.0f, 0.7f);
                    Vector3 p = c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                    if (near.Gap(p) < 1.0f) continue;
                    p.Y = SurfaceHeight(d, near, p) - 0.03f;
                    Plant(d, k % 5 == 4 ? "Wildflowers" : "Clump", p, Vector3.Up, d.Rand(0.8f, 1.15f));
                }
            }

            foreach (Verge v in _verges) Sow(d, near, v);
        }

        private static void Plant(Dressing d, string kind, Vector3 p, Vector3 up, float size)
        {
            Vector3 x = up.Cross(Vector3.Forward.Rotated(Vector3.Up, d.Rand(0, Mathf.Tau))).Normalized();
            d.Kit.Add(kind, new Transform3D(new Basis(x * size, up * size, x.Cross(up) * size), p), d.Pick(WildFlowers), d.Rand(0.0f, 1.0f));
        }

        /// <summary>Plants one side of a road: thin by the kerb, thicker and taller further out, in patches rather than evenly.</summary>
        private static void Sow(Dressing d, RoadFinder near, Verge v)
        {
            CoastPlace beach = Find(v.Road, CoastKind.Beach);
            CoastTerrain land = d.Town.Land;
            int last = v.Road.Open ? v.Road.Count - 1 : v.Road.Count;
            for (int i = 0; i < last; i++)
            {
                Vector3[] a = v.Rows[i], b = v.Rows[v.Road.Wrap(i + 1)];
                if (a == null || b == null) continue;
                int steps = a.Length - 1;
                float reach = new Vector2(a[steps].X - a[0].X, a[steps].Z - a[0].Z).Length(), length = a[0].DistanceTo(b[0]);
                bool sandy = beach != null && i >= beach.From && i <= beach.To;
                var middle = new Vector2(a[steps / 2].X, a[steps / 2].Z);
                List<Plot> plots = d.Town.Plots.FindAll(p => p.DistanceTo(middle) < reach + 26.0f);
                bool Free(Vector3 p, float room) => near.Gap(p) > room && !plots.Exists(q => q.DistanceTo(new Vector2(p.X, p.Z)) < 0.5f);

                // On the bank itself.
                float wanted = reach * length * (sandy ? 0.10f : 1.7f);
                for (int n = (int)(wanted + d.Rand(0, 1)); n > 0; n--)
                {
                    float across = d.Rand(0.0f, 1.0f), along = d.Rand(0.0f, 1.0f), at = across * steps, from = across * reach;
                    int k = Mathf.Min((int)at, steps - 1);
                    Vector3 p = a[k].Lerp(a[k + 1], at - k).Lerp(b[k].Lerp(b[k + 1], at - k), along);
                    if (from < 0.45f || !Free(p, 0.4f)) continue;
                    Vector3 up = (a[k + 1] - a[k]).Cross(b[k] - a[k]).Normalized();
                    if (up.Y < 0.0f) up = -up;
                    Grow(d, p, up, from, sandy);
                }

                // Rougher growth along the foot of the fence.
                if (!sandy && d.Chance(0.75f) && reach > 3.0f && Free(a[steps], 2.0f)) Plant(d, "Clump", a[steps].Lerp(a[steps - 1], 0.35f / reach * steps), Vector3.Up, d.Rand(0.65f, 1.0f));

                // And on over open land, where no fence ends it.
                if (sandy || _fences.TryGetValue(v.Road, out var plan) && plan[v.Side < 0 ? 0 : 1, i] > 0.0f) continue;
                Vector3 way = CoastKit.Flat(v.Road.Rights[i]) * v.Side;
                for (int n = 0; n < 9; n++)
                {
                    float more = d.Rand(0.0f, 24.0f);
                    Vector3 p = a[steps].Lerp(b[steps], d.Rand(0.0f, 1.0f)) + way * more;
                    p.Y = land.Height(p.X, p.Z);
                    if (p.Y < land.Sea + 1.8f || !Free(p, 16.0f)) continue; // nearer a road, its own bank covers it
                    var slope = new Vector3(land.Height(p.X - 1, p.Z) - land.Height(p.X + 1, p.Z), 2.0f, land.Height(p.X, p.Z - 1) - land.Height(p.X, p.Z + 1));
                    if (slope.Normalized().Y > 0.84f) Grow(d, p, slope.Normalized(), reach + more, false);
                }
            }
        }

        private static void Grow(Dressing d, Vector3 p, Vector3 up, float from, bool sandy)
        {
            float patch = Patches(p.X * 0.11f, p.Z * 0.11f), other = Patches(p.X * 0.07f + 40.0f, p.Z * 0.07f - 17.0f);
            p -= up * 0.02f;
            if (sandy)
            {
                if (patch > 0.55f) Plant(d, "Clump", p, up, d.Rand(0.5f, 0.85f));
                return;
            }

            float edge = Mathf.SmoothStep(0.4f, 3.5f, from);
            if (d.Rand(0.0f, 1.0f) > Mathf.Lerp(0.35f, 1.0f, edge) * Mathf.Lerp(0.45f, 1.0f, patch)) return;
            float roll = d.Rand(0.0f, 1.0f);
            if (from > 4.5f && other > 0.55f && roll < 0.035f) Plant(d, "LowShrub", p, up, d.Rand(0.75f, 1.2f));
            else if (from > 1.6f && other < 0.42f && roll < 0.16f) Plant(d, "Wildflowers", p, up, d.Rand(0.8f, 1.2f));
            else if (from > 2.2f && patch > 0.42f && roll < 0.34f) Plant(d, "Clump", p, up, d.Rand(0.6f, 1.05f));
            else Plant(d, "Tuft", p, up, d.Rand(0.75f, 1.2f) * Mathf.Lerp(0.6f, 1.0f, edge));
        }

        /// <summary>Smooth noise from 0 to 1, so plants stand in patches.</summary>
        private static float Patches(float x, float z)
        {
            static float Hash(int i, int k) { float h = Mathf.Sin(i * 127.1f + k * 311.7f) * 43758.5453f; return h - Mathf.Floor(h); }
            int xi = Mathf.FloorToInt(x), zi = Mathf.FloorToInt(z);
            float u = Mathf.SmoothStep(0.0f, 1.0f, x - xi), w = Mathf.SmoothStep(0.0f, 1.0f, z - zi);
            return Mathf.Lerp(Mathf.Lerp(Hash(xi, zi), Hash(xi + 1, zi), u), Mathf.Lerp(Hash(xi, zi + 1), Hash(xi + 1, zi + 1), u), w);
        }

        /// <summary>The top of the bank at a point, or of the land where no bank covers it.</summary>
        private static float SurfaceHeight(Dressing d, RoadFinder near, Vector3 p)
        {
            float best = d.Ground(p);
            (TrackPath road, int i, float right) = near.Nearest(p);
            if (road == null) return best;
            foreach (Verge v in _verges)
            {
                if (v.Road != road || v.Side != (right < 0 ? -1 : 1) || v.Rows[i] == null) continue;
                Vector3[] row = v.Rows[i];
                float gone = Mathf.Abs(right) - road.HalfWidth(i), reach = new Vector2(row[^1].X - row[0].X, row[^1].Z - row[0].Z).Length();
                if (gone < 0.0f || gone > reach) continue;
                float at = gone / reach * (row.Length - 1);
                int k = Mathf.Min((int)at, row.Length - 2);
                best = Mathf.Max(best, Mathf.Lerp(row[k].Y, row[k + 1].Y, at - k));
            }

            return best;
        }

        /// <summary>Finds the road nearest to a point quickly, for thousands of plants.</summary>
        private class RoadFinder
        {
            private const float Cell = 32.0f;
            private readonly Dictionary<(int, int), List<(TrackPath road, int i)>> _cells = new Dictionary<(int, int), List<(TrackPath, int)>>();

            public RoadFinder(TrackPath[] roads)
            {
                foreach (TrackPath road in roads)
                {
                    for (int i = 0; i < road.Count; i++)
                    {
                        var key = (Mathf.FloorToInt(road.Points[i].X / Cell), Mathf.FloorToInt(road.Points[i].Z / Cell));
                        if (!_cells.TryGetValue(key, out var list)) _cells[key] = list = new List<(TrackPath, int)>();
                        list.Add((road, i));
                    }
                }
            }

            /// <summary>Metres from the nearest road's edge at about this height (99 when none is close).</summary>
            public float Gap(Vector3 p)
            {
                float best = 99.0f;
                foreach (var (road, i) in Around(p)) best = Mathf.Min(best, Flat(road.Points[i], p) - road.HalfWidth(i));
                return best;
            }

            /// <summary>The nearest road, its sample, and how far right of its middle the point is.</summary>
            public (TrackPath road, int i, float right) Nearest(Vector3 p)
            {
                (TrackPath road, int i, float right) best = (null, 0, 0.0f);
                float nearest = float.MaxValue;
                foreach (var (road, i) in Around(p))
                {
                    float far = Flat(road.Points[i], p) - road.HalfWidth(i);
                    if (far >= nearest) continue;
                    nearest = far;
                    best = (road, i, (p - road.Points[i]).Dot(CoastKit.Flat(road.Rights[i])));
                }

                return best;
            }

            private static float Flat(Vector3 a, Vector3 b) { return new Vector2(a.X - b.X, a.Z - b.Z).Length(); }

            private IEnumerable<(TrackPath road, int i)> Around(Vector3 p)
            {
                int cx = Mathf.FloorToInt(p.X / Cell), cz = Mathf.FloorToInt(p.Z / Cell);
                for (int x = cx - 1; x <= cx + 1; x++)
                {
                    for (int z = cz - 1; z <= cz + 1; z++)
                    {
                        if (!_cells.TryGetValue((x, z), out var list)) continue;
                        foreach (var one in list)
                        {
                            if (Mathf.Abs(one.road.Points[one.i].Y - p.Y) < 12.0f) yield return one;
                        }
                    }
                }
            }
        }

        // ---- Shapes ------------------------------------------------------

        /// <summary>
        /// A rock about one unit across, bounded by flat faces the way stone breaks: big ones first, then
        /// small chips off the corners. It fills the plain ball's outline, so it matches the solid shape.
        /// </summary>
        private static Mesh BrokenRock(int seed, int faces, int chips)
        {
            var random = new Random(seed * 97);
            float Rand(float a, float b) => a + (b - a) * (float)random.NextDouble();
            var cuts = new List<(Vector3 way, float far)>();
            void Cut(int count, float low, float high, float turn)
            {
                for (int k = 0; k < count; k++)
                {
                    float y = 1.0f - 2.0f * (k + 0.5f) / count, a = k * 2.4f + turn + Rand(-0.45f, 0.45f), r = Mathf.Sqrt(1.0f - y * y);
                    cuts.Add((new Vector3(Mathf.Cos(a) * r, y + Rand(-0.15f, 0.15f), Mathf.Sin(a) * r).Normalized(), Rand(low, high)));
                }
            }

            Cut(faces, 0.40f, 0.46f, 0.0f);
            Cut(chips, 0.475f, 0.51f, 1.1f);
            SurfaceTool st = CoastKit.Begin();
            foreach (var (way, far) in cuts)
            {
                // Start with a big square on this face and trim it by every other one.
                Vector3 u = way.Cross(Mathf.Abs(way.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized() * 3.0f, v = way.Cross(u);
                var edge = new List<Vector3> { way * far + u + v, way * far + u - v, way * far - u - v, way * far - u + v };
                foreach (var other in cuts)
                {
                    if (other.way == way) continue;
                    var kept = new List<Vector3>();
                    for (int k = 0; k < edge.Count; k++)
                    {
                        Vector3 a = edge[k], b = edge[(k + 1) % edge.Count];
                        float da = other.way.Dot(a) - other.far, db = other.way.Dot(b) - other.far;
                        if (da <= 0.0f) kept.Add(a);
                        if (da < 0.0f != db < 0.0f && Mathf.Abs(da - db) > 1e-6f) kept.Add(a.Lerp(b, da / (da - db)));
                    }

                    edge = kept;
                    if (edge.Count < 3) break;
                }

                for (int k = 1; k + 1 < edge.Count; k++)
                {
                    foreach (Vector3 p in new[] { edge[0], edge[k], edge[k + 1] })
                    {
                        st.SetNormal(way);
                        st.AddVertex(p);
                    }
                }
            }

            return st.Commit();
        }

        // In the plant meshes UV.y is how far up a plant a corner is, UV.x a tone of its own, and red marks a petal.
        private static void Leaf(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, float low, float high, float tone, bool petal = false)
        {
            foreach (var (p, up) in new[] { (a, low), (b, low), (c, high) })
            {
                st.SetNormal(Vector3.Up);
                st.SetColor(petal ? Colors.Red : Colors.Black);
                st.SetUV(new Vector2(tone, up));
                st.AddVertex(p);
            }
        }

        private static Mesh TuftMesh(int blades, float spread, float low, float high, float wide)
        {
            var random = new Random(blades);
            float Rand(float a, float b) => a + (b - a) * (float)random.NextDouble();
            SurfaceTool st = CoastKit.Begin();
            for (int k = 0; k < blades; k++)
            {
                float a = k * 2.4f, r = spread * Mathf.Sqrt((k + 0.5f) / blades), turn = Rand(0, Mathf.Tau), tall = Rand(low, high);
                var foot = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                Vector3 side = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * wide * 0.5f;
                Vector3 lean = (foot * 0.5f / spread + new Vector3(Rand(-0.4f, 0.4f), 0, Rand(-0.4f, 0.4f))) * tall;
                Leaf(st, foot - side, foot + side, foot + lean + Vector3.Up * tall, 0.0f, 1.0f, Rand(0, 1));
            }

            return st.Commit();
        }

        private static Mesh FlowerMesh()
        {
            var random = new Random(3);
            float Rand(float a, float b) => a + (b - a) * (float)random.NextDouble();
            SurfaceTool st = CoastKit.Begin();
            for (int k = 0; k < 9; k++)
            {
                float a = k * 2.4f, r = 0.55f * Mathf.Sqrt((k + 0.5f) / 9.0f), tall = Rand(0.22f, 0.40f), turn = Rand(0, 2);
                var foot = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                Vector3 head = foot + new Vector3(Rand(-0.05f, 0.05f), tall, Rand(-0.05f, 0.05f)), side = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                Leaf(st, foot - side * 0.02f, foot + side * 0.02f, head, 0.0f, 0.8f, 0.5f);
                Leaf(st, foot - side * 0.05f, foot + side * 0.05f, foot + side.Rotated(Vector3.Up, 1.0f) * 0.12f + Vector3.Up * tall * 0.6f, 0.0f, 0.7f, Rand(0, 1));
                for (int n = 0; n < 3; n++)
                {
                    // Three petals in a shallow cup, seen from above and from the side.
                    Vector3 p0 = side.Rotated(Vector3.Up, n * 2.094f) * 0.085f, p1 = side.Rotated(Vector3.Up, n * 2.094f + 1.5f) * 0.085f;
                    Leaf(st, head + p0 + Vector3.Up * 0.045f, head + p1 + Vector3.Up * 0.045f, head - Vector3.Up * 0.02f, 1.0f, 0.7f, Rand(0, 1), true);
                }
            }

            return st.Commit();
        }

        /// <summary>A knee-high shrub: leaves over a low dome, dark inside and light on top.</summary>
        private static Mesh ShrubMesh()
        {
            var random = new Random(11);
            float Rand(float a, float b) => a + (b - a) * (float)random.NextDouble();
            SurfaceTool st = CoastKit.Begin();
            const int leaves = 84;
            for (int k = 0; k < leaves; k++)
            {
                float y = (k + 0.5f) / leaves, a = k * 2.4f, r = Mathf.Sqrt(1.0f - y * y), lump = 0.86f + 0.16f * Mathf.Sin(a * 3.0f + y * 7.0f);
                var way = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                Vector3 p = way * new Vector3(0.62f, 0.52f, 0.62f) * lump, side = way.Cross(Vector3.Up.Lerp(Vector3.Right, 0.2f)).Normalized().Rotated(way, Rand(-0.8f, 0.8f)) * 0.13f;
                Vector3 tip = p + (way * 0.4f + Vector3.Up * 0.8f + new Vector3(Rand(-0.4f, 0.4f), 0, Rand(-0.4f, 0.4f))).Normalized() * 0.20f;
                Leaf(st, p - side, p + side, tip, y * 0.55f, 0.45f + y * 0.55f, Rand(0, 1));
            }

            return st.Commit();
        }

        // ---- Looks -------------------------------------------------------

        /// <summary>What colour the turf is at a spot, from three sizes of noise. The ground and the plants on it share it, so they match.</summary>
        private const string Turf = @"
vec3 turf(float broad, float mid, float small) {
    vec3 c = mix(vec3(0.075, 0.165, 0.035), vec3(0.185, 0.300, 0.065), smoothstep(0.34, 0.66, mid * 0.6 + small * 0.4));
    c = mix(c, vec3(0.115, 0.235, 0.075), smoothstep(0.50, 0.62, small) * 0.5);
    float dry = smoothstep(0.46, 0.58, broad * 0.4 + mid * 0.4 + small * 0.2);
    return mix(c, vec3(0.360, 0.315, 0.125), dry * 0.85);
}
";

        /// <summary>
        /// The bank beside the road. At PLAIN one flat colour; above it turf with dry patches, and by the kerb
        /// a worn edge of earth and grit. UV.x is metres from the road's edge; UV2.x is 1 on the beach.
        /// </summary>
        private static ShaderMaterial BankMaterial()
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_disabled;
uniform sampler2D waves : repeat_enable, filter_linear_mipmap_anisotropic;
uniform float detail = 0.0;
varying vec2 at;
" + Turf + @"
void vertex() { at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz; }
void fragment() {
    vec3 plain = pow(COLOR.rgb, vec3(2.2)) * 0.88;
    vec3 c = plain;
    if (detail > 0.0) {
        float broad = texture(waves, at / 151.0).z, mid = texture(waves, at / 37.0).z, small = texture(waves, at.yx / 9.0).z;
        float fine = texture(waves, at / 2.3).z, grit = texture(waves, at.yx / 0.8).z;
        vec3 grass = turf(broad, mid, small) * (0.62 + 0.76 * smoothstep(0.34, 0.66, fine * 0.4 + grit * 0.6));
        vec3 earth = mix(vec3(0.155, 0.110, 0.066), vec3(0.300, 0.235, 0.155), smoothstep(0.35, 0.65, fine));
        earth = mix(earth, vec3(0.46, 0.41, 0.34), smoothstep(0.60, 0.68, grit) * 0.8);
        float worn = 1.0 - smoothstep(0.25, 1.35, UV.x + (small - 0.5) * 3.0 + (fine - 0.5) * 1.6);
        worn = max(worn, smoothstep(0.64, 0.72, small * 0.7 + fine * 0.3) * 0.7); // bare spots further out
        grass = mix(grass, earth, worn);
        vec3 sand = plain * (0.86 + 0.28 * smoothstep(0.3, 0.7, small * 0.5 + fine * 0.5)) * (0.94 + 0.12 * grit);
        c = mix(grass, sand, UV2.x);
    }
    ALBEDO = c;
}" } };
            material.SetShaderParameter("waves", Waves);
            return material;
        }

        /// <summary>
        /// Grass, flowers and shrubs: the turf's own colour at their foot, dark at the root and lit at the tip.
        /// They sway a little, and sink into the ground far off instead of popping away.
        /// </summary>
        private static ShaderMaterial TurfMaterial()
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_disabled;
uniform sampler2D waves : repeat_enable, filter_linear_mipmap;
uniform float detail = 1.0;
varying vec3 paint;
" + Turf + @"
void vertex() {
    vec3 foot = MODEL_MATRIX[3].xyz;
    vec2 at = foot.xz;
    vec3 c = turf(textureLod(waves, at / 151.0, 0.0).z, textureLod(waves, at / 37.0, 0.0).z, textureLod(waves, at.yx / 9.0, 0.0).z);
    c *= (0.80 + 0.40 * UV.x) * (0.85 + 0.30 * INSTANCE_CUSTOM.a);
    c = mix(c, vec3(0.42, 0.36, 0.16), step(0.86, UV.x) * 0.6); // a dry blade here and there
    c *= mix(0.42, 1.75, UV.y);
    paint = mix(c, pow(INSTANCE_CUSTOM.rgb, vec3(2.2)) * mix(0.55, 0.95, UV.y), COLOR.r);
    float range = " + TurfRange.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + @" * mix(0.30, 1.0, detail);
    VERTEX *= 1.0 - smoothstep(0.65, 1.0, distance(foot, CAMERA_POSITION_WORLD) / range);
    VERTEX.xz += vec2(sin(TIME * 1.7 + at.x * 0.6 + at.y * 0.3), cos(TIME * 1.3 + at.y * 0.5)) * 0.10 * VERTEX.y * UV.y;
}
void fragment() {
    NORMAL = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz); // lit like the ground it stands on
    ALBEDO = paint;
}" } };
            material.SetShaderParameter("waves", Waves);
            return material;
        }

        /// <summary>
        /// Broken rock. The coast's fill light is the same from every side, so whatever faces away from the
        /// sun would come out as one flat tone. This adds what the eye misses: faces turned to the sky or
        /// toward the sun are lighter, the foot is darker, and the stone has layers, stains and lichen.
        /// </summary>
        private static ShaderMaterial RockMaterial()
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_disabled;
uniform sampler2D waves : repeat_enable, filter_linear_mipmap_anisotropic;
global uniform vec3 sun;
varying vec3 world;
varying flat vec3 face;
varying flat vec4 own;
varying float rise;
varying flat float tall;
void vertex() {
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    face = normalize(MODEL_NORMAL_MATRIX * NORMAL);
    own = INSTANCE_CUSTOM;
    tall = length(MODEL_MATRIX[1].xyz);
    rise = (VERTEX.y - own.a) * tall;
}
void fragment() {
    vec3 stone = pow(own.rgb, vec3(2.2));
    vec2 on = mix(vec2(world.x + world.z, world.y * 1.6), world.xz, step(0.75, abs(face.y)));
    float stain = texture(waves, on / 19.0).z, grain = texture(waves, on.yx / 4.3).z, fine = texture(waves, on / 1.3).z;
    float cut = fract(sin(dot(floor(face * 9.0 + 0.5), vec3(12.99, 78.23, 37.72))) * 43758.55); // each face its own tone
    stone *= 0.62 + 0.70 * cut;
    stone *= 0.68 + 0.62 * smoothstep(0.36, 0.64, stain * 0.5 + grain * 0.5);
    stone *= 0.74 + 0.46 * smoothstep(0.36, 0.62, fine);
    stone = mix(stone, stone * vec3(1.16, 0.93, 0.72), smoothstep(0.50, 0.64, stain) * 0.6); // rust
    stone = mix(stone, vec3(0.26, 0.28, 0.13), smoothstep(0.50, 0.60, grain * 0.7 + fine * 0.3) * smoothstep(0.45, 0.90, face.y) * 0.6); // lichen on top
    stone = mix(vec3(0.10, 0.085, 0.045), stone, smoothstep(-0.1, 1.0, rise / min(0.6, tall * 0.3) + (grain - 0.5))); // earth at its foot
    float sky = mix(0.12, 1.25, face.y * 0.5 + 0.5), toward = 0.45 + 0.90 * (dot(face, sun) * 0.5 + 0.5);
    ALBEDO = clamp(stone * sky * toward * 1.35, vec3(0.0), vec3(0.9));
}" } };
            material.SetShaderParameter("waves", Waves);
            return material;
        }
    }
}
