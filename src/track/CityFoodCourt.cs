using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Yozora Yokocho, the food court in Midnight Skyway's hairpin: a terrace of
    /// stalls on three levels fills the inside of the corner, and a row of
    /// timber restaurants stands round the outside, behind the arrows. It is
    /// the slowest corner of the lap, so there is time to look.
    ///
    /// None of it has collision; the road's own walls keep the car out. Solid
    /// things on the terrace stay under the driver's line of sight across the
    /// corner, or well over it. Its light is worked out once, when the map is
    /// built, and stored in the vertex colours, so it is plain to draw.
    /// </summary>
    public static partial class CityScenery
    {
        /// <summary>Collects pieces and lamps, then makes one mesh with the lamps' light in it.</summary>
        private class Lit
        {
            private class Piece { public Vector3[] Points, Normals; public Color[] Colors; }

            private readonly Dictionary<Mesh, Piece> _pieces = new Dictionary<Mesh, Piece>();
            private readonly List<(Piece piece, Transform3D at, Color tint, float dim)> _copies = new List<(Piece, Transform3D, Color, float)>();
            private readonly Dictionary<(int, int), List<(Vector3 at, float power, float reach)>> _lamps = new Dictionary<(int, int), List<(Vector3, float, float)>>();
            private const float Cell = 9.0f;
            public const float Brightest = 2.0f; // what a vertex colour of 1 stands for

            public void Lamp(Vector3 at, float power, float reach)
            {
                for (int x = Mathf.FloorToInt((at.X - reach) / Cell); x <= Mathf.FloorToInt((at.X + reach) / Cell); x++)
                {
                    for (int z = Mathf.FloorToInt((at.Z - reach) / Cell); z <= Mathf.FloorToInt((at.Z + reach) / Cell); z++)
                    {
                        if (!_lamps.TryGetValue((x, z), out var list)) _lamps[(x, z)] = list = new List<(Vector3, float, float)>();
                        list.Add((at, power, reach));
                    }
                }
            }

            /// <param name="dim">Under 1 for a copy that should sit back.</param>
            public void Add(Mesh mesh, Transform3D at, Color? tint = null, float dim = 1.0f)
            {
                if (!_pieces.TryGetValue(mesh, out Piece piece))
                {
                    var a = mesh.SurfaceGetArrays(0);
                    var points = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var normals = a[(int)Mesh.ArrayType.Normal].AsVector3Array();
                    var colors = a[(int)Mesh.ArrayType.Color].AsColorArray();
                    int[] order = a[(int)Mesh.ArrayType.Index].AsInt32Array();
                    piece = new Piece { Points = new Vector3[order.Length], Normals = new Vector3[order.Length], Colors = new Color[order.Length] };
                    for (int k = 0; k < order.Length; k++)
                    {
                        piece.Points[k] = points[order[k]];
                        piece.Normals[k] = normals[order[k]];
                        piece.Colors[k] = colors[order[k]];
                    }

                    _pieces[mesh] = piece;
                }

                _copies.Add((piece, at, tint ?? Colors.White, dim));
            }

            public MeshInstance3D Commit(string name, Material material)
            {
                int total = 0;
                foreach (var c in _copies) total += c.piece.Points.Length;
                var points = new Vector3[total];
                var colors = new Color[total];
                int n = 0;
                foreach (var c in _copies)
                {
                    Basis turn = c.at.Basis.Orthonormalized();
                    for (int k = 0; k < c.piece.Points.Length; k++, n++)
                    {
                        points[n] = c.at * c.piece.Points[k];
                        colors[n] = Shade(points[n], turn * c.piece.Normals[k], c.piece.Colors[k], c.tint, c.dim);
                    }
                }

                var arrays = new Godot.Collections.Array();
                arrays.Resize((int)Mesh.ArrayType.Max);
                arrays[(int)Mesh.ArrayType.Vertex] = points;
                arrays[(int)Mesh.ArrayType.Color] = colors;
                var mesh = new ArrayMesh();
                mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
                return new MeshInstance3D { Name = name, Mesh = mesh, MaterialOverride = material, CastShadow = Off };
            }

            private Color Shade(Vector3 p, Vector3 n, Color paint, Color tint, float dim)
            {
                float kind = paint.A;
                bool tinted = kind is > 0.85f and < 0.95f or > 0.65f and < 0.75f or < 0.15f;
                if (tinted) paint = new Color(paint.R * tint.R, paint.G * tint.G, paint.B * tint.B, paint.A);
                var c = new Vector3(Mathf.Pow(paint.R, 2.2f), Mathf.Pow(paint.G, 2.2f), Mathf.Pow(paint.B, 2.2f));
                if (kind < 0.3f)
                {
                    c *= 1.45f * dim;
                }
                else
                {
                    // The night's own violet, as on every small piece in the city, and the lamps.
                    Vector3 light = new Vector3(0.40f, 0.26f, 0.50f).Lerp(new Vector3(0.26f, 0.24f, 0.52f), n.Y * 0.5f + 0.5f) * 0.95f;
                    float warm = 0.0f;
                    if (_lamps.TryGetValue((Mathf.FloorToInt(p.X / Cell), Mathf.FloorToInt(p.Z / Cell)), out var near))
                    {
                        foreach (var l in near)
                        {
                            Vector3 d = l.at - p;
                            float r = d.Length();
                            if (r >= l.reach) continue;
                            float fall = 1.0f - r / l.reach;
                            warm += l.power * fall * fall * (0.25f + 0.75f * Mathf.Max(0.0f, n.Dot(d) / Mathf.Max(r, 0.1f)));
                        }
                    }

                    warm = 1.5f * (1.0f - Mathf.Exp(-warm)); // many lamps together level off
                    light += new Vector3(1.15f, 0.78f, 0.50f) * warm;
                    c *= light * dim;
                }

                float Keep(float v) => Mathf.Pow(Mathf.Clamp(v / Brightest, 0.0f, 1.0f), 1.0f / 2.2f);
                return new Color(Keep(c.X), Keep(c.Y), Keep(c.Z));
            }
        }

        private static ShaderMaterial CourtMaterial()
        {
            return new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
void fragment() { ALBEDO = pow(COLOR.rgb, vec3(2.2)) * 2.0; }" } };
        }

        /// <summary>Wisps rising from the pots: one card each, turned to the camera about its own upright.</summary>
        private static ShaderMaterial SteamMaterial()
        {
            return new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never, blend_add;
varying float seed;
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}
void vertex() {
    seed = INSTANCE_CUSTOM.a;
    vec3 up = vec3(0.0, 1.0, 0.0), foot = MODEL_MATRIX[3].xyz;
    vec3 x = normalize(cross(up, INV_VIEW_MATRIX[3].xyz - foot + vec3(0.001)));
    vec3 at = foot + x * VERTEX.x * length(MODEL_MATRIX[0].xyz) + up * VERTEX.y * length(MODEL_MATRIX[1].xyz);
    POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(at, 1.0);
}
void fragment() {
    float y = 1.0 - UV.y, x = UV.x - 0.5;
    x += (noise(vec2(seed * 9.0, y * 3.0 - TIME * 0.9)) - 0.5) * 0.45 * y;
    float thin = noise(vec2(x * 5.0 + seed * 40.0, y * 3.5 - TIME * 1.3)) * 0.6 + noise(vec2(x * 11.0, y * 7.0 - TIME * 2.1 + seed * 13.0)) * 0.4;
    float shape = smoothstep(0.16 + 0.26 * y, 0.0, abs(x)) * smoothstep(0.0, 0.12, y) * smoothstep(1.0, 0.35, y);
    ALBEDO = vec3(0.70, 0.58, 0.56) * shape * smoothstep(0.25, 0.75, thin);
}" } };
        }

        private static void BuildFoodCourt(Node3D city, TrackPath path)
        {
            CityFeature f = path.Features.Find(q => q.Kind == CityFeatureKind.FoodCourt);
            if (f == null) return;

            // The corner itself: round this middle, with the terrace running back between its two legs.
            TrackCorner corner = path.Corners.Find(c => c.From > f.From && c.To < f.To);
            int inner = corner.Direction, apex = (corner.From + corner.To) / 2;
            int from = corner.From + 6, to = corner.To - 6;
            float turn = 0.0f;
            for (int i = from; i < to; i++) turn += path.Tangents[i].AngleTo(path.Tangents[i + 1]);
            Vector3 centre = path.Points[apex] + Flat(path.Rights[apex]) * inner * (to - from) * TrackPath.Step / turn;
            Vector3 deep = Flat(path.Points[apex] - centre); // from the way in toward the apex
            Vector3 over = deep.Cross(Vector3.Up);
            float high = path.Points[apex].Y;

            var court = new Lit();   // always there
            var small = new Lit();   // from LOW up
            var set = new DetailSet { Name = "FoodCourt" };
            var random = new Random(515);
            float Rand(float a, float b) => a + (b - a) * (float)random.NextDouble();
            void Lamp(Vector3 at, float power, float reach) { court.Lamp(at, power, reach); small.Lamp(at, power, reach); }
            Mesh walker = CityProps.Person(false), diner = CourtProps.Diner();
            Color Coat() => Coats[random.Next(Coats.Length)];
            var kit = new DetailKit(null);
            kit.Define("Steam", new QuadMesh { Size = Vector2.One, CenterOffset = new Vector3(0, 0.5f, 0) }, 0.25f, 150.0f, false, true, 80.0f, SteamMaterial(), 2.0f);

            // ---- The terrace ---------------------------------------------

            // How far along `deep` each step down is, and each level's height: the road falls away on both legs.
            float Along(Vector3 p) => (p - centre).Dot(deep);
            float[] steps = { Along(path.Points[corner.From]) + 3.0f, Along(path.Points[corner.From]) - 18.0f };
            float[] levels = { high - 2.1f, high - 3.8f, high - 5.5f };
            float Floor(float along) => along > steps[0] ? levels[0] : (along > steps[1] ? levels[1] : levels[2]);
            Vector3 Rim(int i, float in_) { Vector3 p = Edge(path, path.Wrap(i), inner, path.HalfWidth(i) + in_, 0.0f); return new Vector3(p.X, 0, p.Z); }

            // Outline, one point a sample, from the way in, round the apex and back.
            const float lip = 1.3f, walk = 5.0f;
            float back = Mathf.Max(Along(Rim(f.From, lip)), Along(Rim(f.To, lip)));
            var rim = new List<Vector3>();
            for (int i = f.From; i <= f.To; i++)
            {
                Vector3 p = Rim(i, lip);
                if (Along(p) >= back - 0.01f) rim.Add(p);
            }

            (float a, float b) Across(float along)
            {
                float a = 1e9f, b = -1e9f;
                for (int k = 0; k < rim.Count - 1; k++)
                {
                    float d0 = Along(rim[k]) - along, d1 = Along(rim[k + 1]) - along;
                    if (d0 * d1 > 0.0f || d0 == d1) continue;
                    float v = (rim[k].Lerp(rim[k + 1], d0 / (d0 - d1)) - centre).Dot(over);
                    a = Mathf.Min(a, v);
                    b = Mathf.Max(b, v);
                }

                return (a, b);
            }

            Vector3 On(float along, float v, float y) => new Vector3(centre.X, y, centre.Z) + deep * along + over * v;
            var floor = new Shape();
            Color[] paving = { Shape.Of(new Color(0.72f, 0.64f, 0.62f), Shape.Matte), Shape.Of(new Color(0.62f, 0.55f, 0.56f), Shape.Matte) };
            Color stone = Shape.Of(new Color(0.36f, 0.34f, 0.44f), Shape.Matte), glow = Shape.Of(new Color(0.94f, 0.79f, 0.62f), Shape.Light);
            float end = -1e9f;
            foreach (Vector3 p in rim) end = Mathf.Max(end, Along(p));
            var cuts = new List<float>();
            for (float a = back; a < end - 0.05f; a += Mathf.Min(1.5f, Mathf.Max(0.3f, (end - a) * 0.35f))) cuts.Add(a);
            cuts.Add(end - 0.02f);
            foreach (float s in steps) cuts.Add(s);
            cuts.Sort();
            for (int k = 0; k < cuts.Count - 1; k++)
            {
                float a0 = cuts[k] + 0.001f, a1 = cuts[k + 1] - 0.001f;
                if (a1 - a0 < 0.02f) continue;
                (float l0, float r0) = Across(a0);
                (float l1, float r1) = Across(a1);
                float y = Floor((a0 + a1) * 0.5f);
                int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Max(r0 - l0, r1 - l1) / 1.6f));
                for (int m = 0; m < n; m++)
                {
                    float u0 = m / (float)n, u1 = (m + 1) / (float)n;
                    floor.Quad(On(a0, Mathf.Lerp(l0, r0, u0), y), On(a0, Mathf.Lerp(l0, r0, u1), y), On(a1, Mathf.Lerp(l1, r1, u1), y), On(a1, Mathf.Lerp(l1, r1, u0), y), paving[(k + m) % 2]);
                }
            }

            foreach (float s in steps)
            {
                // Three stone steps across the terrace, each with a light along it.
                (float l, float r) = Across(s);
                float y1 = Floor(s + 0.1f), y0 = Floor(s - 0.1f);
                for (int n = 0; n < 3; n++)
                {
                    float y = Mathf.Lerp(y0, y1, (3 - n) / 3.0f), a = s - n * 0.6f;
                    floor.Quad(On(a, l, y), On(a, r, y), On(a, r, y - (y1 - y0) / 3.0f), On(a, l, y - (y1 - y0) / 3.0f), stone);
                    if (n > 0) floor.Quad(On(a + 0.6f, l, y), On(a + 0.6f, r, y), On(a, r, y), On(a, l, y), stone);
                    floor.Quad(On(a - 0.02f, l + 0.4f, y - 0.05f), On(a - 0.02f, r - 0.4f, y - 0.05f), On(a - 0.02f, r - 0.4f, y - 0.13f), On(a - 0.02f, l + 0.4f, y - 0.13f), glow);
                }
            }

            // A curb with a light under its edge, and the terrace's thick side.
            rim.Add(rim[0]);
            for (int k = 0; k < rim.Count - 1; k++)
            {
                Vector3 a = rim[k], b = rim[k + 1];
                float y = Floor((Along(a) + Along(b)) * 0.5f);
                Vector3 up = Vector3.Up * y, in_ = (centre - a).Normalized() * 0.35f;
                floor.Quad(a + up, b + up, b + up + Vector3.Up * 0.35f, a + up + Vector3.Up * 0.35f, stone);
                floor.Quad(a + up + Vector3.Up * 0.35f, b + up + Vector3.Up * 0.35f, b + up + Vector3.Up * 0.35f + in_, a + up + Vector3.Up * 0.35f + in_, stone);
                floor.Quad(a + up + in_, b + up + in_, b + up + in_ + Vector3.Up * 0.35f, a + up + in_ + Vector3.Up * 0.35f, stone);
                floor.Quad(a + up + Vector3.Up * 0.25f + in_ * 1.05f, b + up + Vector3.Up * 0.25f + in_ * 1.05f, b + up + Vector3.Up * 0.15f + in_ * 1.05f, a + up + Vector3.Up * 0.15f + in_ * 1.05f, glow);
                floor.Quad(a + up, b + up, b + Vector3.Up * (levels[2] - 3.0f), a + Vector3.Up * (levels[2] - 3.0f), stone);
                floor.Quad(a + up - in_ * 0.1f + Vector3.Down * 1.2f, b + up - in_ * 0.1f + Vector3.Down * 1.2f, b + up - in_ * 0.1f + Vector3.Down * 1.5f, a + up - in_ * 0.1f + Vector3.Down * 1.5f, glow);
            }

            for (int k = 0; k < 3; k++)
            {
                Vector3 foot = On(Mathf.Lerp(back + 8.0f, end - 14.0f, k / 2.0f), 0, 0);
                floor.Tube(foot, foot + Vector3.Up * (levels[2] - 2.5f), 3.2f, 3.2f, 10, stone);
            }

            court.Add(floor.Done(), Transform3D.Identity);

            // Stalls all the way round, facing the road, each with its lamp, diners and steam.
            var stalls = new Dictionary<CourtProps.Dish, (Mesh stall, Mesh goods)>();
            CourtProps.Dish[] order = { CourtProps.Dish.Udon, CourtProps.Dish.Gyoza, CourtProps.Dish.Yakitori, CourtProps.Dish.Sushi, CourtProps.Dish.Ramen, CourtProps.Dish.Takoyaki, CourtProps.Dish.Dango, CourtProps.Dish.Sushi, CourtProps.Dish.Tempura, CourtProps.Dish.Ramen, CourtProps.Dish.Oden };
            var stood = new List<Vector3>();
            int placed = 0;
            for (int i = f.From; i <= f.To; i++)
            {
                Vector3 p = Rim(i, lip + walk + 1.4f), face = -Flat(path.Rights[path.Wrap(i)]) * inner, side = Vector3.Up.Cross(face);
                float a0 = Along(p - side * 3.1f), a1 = Along(p + side * 3.1f);
                bool level = Floor(a0) == Floor(a1) && Mathf.Min(a0, a1) > back + 3.0f; // not across a step
                foreach (float s in steps) level &= Mathf.Min(a0, a1) > s || Mathf.Max(a0, a1) < s - 1.4f;
                foreach (Vector3 q in stood) level &= new Vector2(p.X - q.X, p.Z - q.Z).Length() > 6.35f;
                if (!level) continue;
                stood.Add(p);
                CourtProps.Dish dish = order[placed++ % order.Length];
                if (!stalls.TryGetValue(dish, out var made)) stalls[dish] = made = (CourtProps.Stall(dish), CourtProps.Goods(dish));
                Transform3D at = Standing(new Vector3(p.X, Floor(Along(p)), p.Z), face);
                court.Add(made.stall, at);
                small.Add(made.goods, at);
                Lamp(at * new Vector3(0, 2.25f, 0.4f), 1.7f, 7.0f);
                Lamp(at * new Vector3(0, 2.6f, -2.4f), 0.8f, 6.5f);
                Lamp(at * new Vector3(-2.7f, 2.0f, 2.0f), 1.2f, 7.0f);
                Lamp(at * new Vector3(2.7f, 2.0f, 2.0f), 1.2f, 7.0f);
                for (int n = 0; n < 4; n++)
                {
                    if (Rand(0, 1) < 0.72f) small.Add(diner, at * Standing(new Vector3(-1.95f + n * 1.3f, 0.08f, 1.98f), Vector3.Forward), Coat());
                }

                if (dish is CourtProps.Dish.Ramen or CourtProps.Dish.Udon or CourtProps.Dish.Oden or CourtProps.Dish.Yakitori)
                {
                    foreach (float x in new[] { -1.3f, 1.3f }) kit.Add("Steam", at * new Transform3D(Basis.Identity.Scaled(new Vector3(1.7f, 2.9f, 1.0f)), new Vector3(x, 1.35f, 0.75f)), Colors.White, Rand(0.05f, 1.0f));
                }
            }

            // Between the stalls and the curb: tables, walkers and poles for the lanterns.
            Mesh table = CourtProps.Table();
            var poles = new List<Vector3>();
            float gone = 0.0f;
            for (int i = f.From + 1; i < f.To; i++)
            {
                gone += Rim(i, lip + 1.6f).DistanceTo(Rim(i - 1, lip + 1.6f));
                Vector3 p = Rim(i, lip + 1.7f), face = Flat(path.Rights[path.Wrap(i)]) * inner;
                float along = Along(p), y = Floor(along);
                bool clear = along > back + 1.5f;
                foreach (float s in steps) clear &= Mathf.Abs(along - s + 0.6f) > 2.4f;
                if (!clear) continue;
                Vector3 way = Flat(path.Tangents[path.Wrap(i)]);
                if (Rand(0, 1) < 0.35f) small.Add(walker, Standing(new Vector3(p.X, y, p.Z) + face * Rand(1.4f, 2.2f), Rand(0, 1) < 0.5f ? way : -way, Rand(0.95f, 1.05f)), Coat());
                if (gone < 4.6f) continue;
                gone = 0.0f;
                if (poles.Count * 3 <= placed && random.Next(3) == 0 || poles.Count == 0)
                {
                    poles.Add(new Vector3(p.X, y, p.Z) - face * 0.8f);
                    continue;
                }

                Transform3D t = Standing(new Vector3(p.X, y, p.Z), face);
                court.Add(table, t);
                Lamp(t * new Vector3(0, 1.3f, 0), 0.7f, 3.5f);
                foreach (float x in new[] { -0.45f, 0.45f })
                {
                    if (Rand(0, 1) < 0.6f) small.Add(diner, t * Standing(new Vector3(x, -0.12f, -0.80f), Vector3.Back), Coat());
                    if (Rand(0, 1) < 0.6f) small.Add(diner, t * Standing(new Vector3(x, -0.12f, 0.80f), Vector3.Forward), Coat());
                }
            }

            // In the middle: the drum tower, with lines of lanterns out to the poles, and two cherry trees.
            Vector3 drum = On(0.0f, 0, levels[0]);
            court.Add(CourtProps.DrumTower(), Standing(drum, -deep));
            Lamp(drum + Vector3.Up * 5.4f, 1.6f, 10.0f);
            Lamp(drum + Vector3.Up * 8.4f, 0.9f, 5.0f);
            var lines = new Shape();
            Color pole = Shape.Of(new Color(0.72f, 0.24f, 0.26f), Shape.Matte);
            foreach (Vector3 q in poles)
            {
                lines.Tube(q, q + Vector3.Up * 6.9f, 0.10f, 0.08f, 6, pole);
                CourtProps.Lantern(lines, q + Vector3.Up * 7.1f, 0.55f, Shape.Of(new Color(0.94f, 0.79f, 0.62f), Shape.Light));
                Vector3 top = drum + Vector3.Up * 8.9f + Flat(q - drum) * 2.6f;
                CourtProps.LanternLine(lines, top, q + Vector3.Up * 6.8f, 0.6f, 1.7f, 0.42f);
                for (float g = 0.3f; g < 1.0f; g += 0.35f) Lamp(top.Lerp(q + Vector3.Up * 6.8f, g) + Vector3.Down, 0.8f, 9.0f);
            }

            court.Add(lines.Done(), Transform3D.Identity);
            Mesh cherry = CourtProps.CherryTree();
            foreach (float a in new[] { steps[0] - 9.0f, steps[1] - 7.0f })
            {
                (float l, float r) = Across(a);
                Vector3 p = On(a, (l + r) * 0.5f, Floor(a));
                court.Add(cherry, Standing(p, over));
                Lamp(p + Vector3.Up * 4.0f, 2.2f, 8.0f);
            }

            (float left, float right) = Across(back + 1.0f);
            float span = Mathf.Min(13.0f, right - left - 3.0f);
            Vector3 gate = On(back + 1.4f, (left + right) * 0.5f, levels[2]);
            court.Add(CourtProps.NameArch(span), Standing(gate, -deep));
            foreach (int k in new[] { -1, 1 }) Lamp(gate + over * span * 0.5f * k + Vector3.Up * 4.6f, 1.6f, 8.0f);

            // ---- Round the outside ---------------------------------------

            const float off = 7.5f; // from the road's edge to the fronts
            var houses = new Mesh[4];
            for (int k = 0; k < 4; k++) houses[k] = CourtProps.House(k);
            CourtProps.Dish[] roofs = { CourtProps.Dish.Udon, CourtProps.Dish.Sushi, CourtProps.Dish.Takoyaki, CourtProps.Dish.Ramen, CourtProps.Dish.Dango, CourtProps.Dish.Sushi, CourtProps.Dish.Tempura };
            string[] uprights = { "居酒屋", "ラーメン", "すし", "お茶", "やきとり", "そば", "餃子", "おむすび", "おでん" };
            Vector3 Front(int i, float out_) { Vector3 p = Edge(path, path.Wrap(i), -inner, path.HalfWidth(i) + out_, 0.0f); return p; }
            var ground = new Shape();
            Vector3 last = Front(corner.From - 7, off);
            int house = 0;
            for (int i = corner.From - 6; i <= corner.To + 6; i++)
            {
                // The pavement behind the barrier.
                Vector3 a = Front(i, 1.3f), b = Front(i + 1, 1.3f), c = Front(i + 1, off), d = Front(i, off), down = Vector3.Down * 0.5f;
                ground.Quad(a + down, b + down, (b + c) * 0.5f + down, (a + d) * 0.5f + down, paving[i & 1]);
                ground.Quad((a + d) * 0.5f + down, (b + c) * 0.5f + down, c + down, d + down, paving[1 - (i & 1)]);
                ground.Quad(b + down, a + down, a + down * 7.0f, b + down * 7.0f, stone);
                Vector3 p = d;
                if (p.DistanceTo(last) < 6.1f) continue;
                Vector3 middle = (p + last) * 0.5f, side = Flat(p - last), face = side.Cross(Vector3.Up);
                if (face.Dot(path.Points[path.Wrap(i)] - middle) < 0.0f) face = -face;
                last = p;
                int look = house % 4;
                Transform3D at = Standing(new Vector3(middle.X, middle.Y - 0.5f, middle.Z), face);
                court.Add(houses[look], at, null, 0.92f);
                Lamp(at * new Vector3(0, 3.6f, 2.0f), 0.8f, 5.0f);
                Lamp(at * new Vector3(0, 6.6f, 1.6f), 0.7f, 4.0f);
                if (look % 2 == 0) Lamp(at * new Vector3(0, 9.8f, 1.6f), 0.6f, 4.0f);
                if (house % 2 == 0)
                {
                    string text = uprights[house / 2 % uprights.Length];
                    court.Add(CourtProps.UprightSign(text, CourtProps.Neons[(house / 2 * 4 + 1) % 9]), at * new Transform3D(Basis.Identity, new Vector3(-3.0f, 4.9f + text.Length * 0.56f, 0.2f)));
                }

                if (house % 4 == 2) court.Add(CourtProps.RoofSign(roofs[house / 4 % roofs.Length]), at * new Transform3D(Basis.Identity, new Vector3(0, 11.4f, -0.4f)));
                for (int n = 0; n < 2; n++)
                {
                    if (Rand(0, 1) < 0.6f) small.Add(walker, at * Standing(new Vector3(Rand(-2.8f, 2.8f), 0, Rand(1.6f, 4.6f)), new Vector3(Rand(-1, 1), 0, Rand(-0.4f, 1)), Rand(0.95f, 1.05f)), Coat());
                }

                house++;
            }

            court.Add(ground.Done(), Transform3D.Identity);
            ShaderMaterial plain = CourtMaterial();
            city.AddChild(court.Commit("FoodCourtSolid", plain));
            MeshInstance3D goods = small.Commit("FoodCourtSmall", plain);
            goods.Layers = DetailKit.SmallLayer;
            goods.VisibilityRangeEnd = 260.0f;
            set.AddChild(goods);
            set.Show(goods, 0.25f);
            kit.Commit(set);
            city.AddChild(set);
        }
    }
}
