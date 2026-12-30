using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>One maker's sign beside or over a road. `At` is a sample; Side -1 = left, +1 = right; Out = metres past the road's edge.</summary>
    public struct BrandPlace
    {
        public BrandMark Brand;
        public string Kind; // board, arch, wall or flags: see BrandSigns.Kinds
        public int At, Side;
        public float Out;
    }

    public partial class TrackPath
    {
        /// <summary>Where the engine makers' names stand along this road.</summary>
        public readonly List<BrandPlace> Brands = new List<BrandPlace>();
    }

    /// <summary>
    /// The engine makers' names along the road, as at any real race: billboards, arches over the road, boards on the
    /// walls and rows of flags, each in the style of its map. They stand on whatever ground is there, so they are put up
    /// in the first moment after the map is ready. Where they go: BrandPlaces for the maps in C#, "brand" lines in track files.
    /// </summary>
    public partial class BrandSigns : Node3D
    {
        public static readonly string[] Kinds = { "board", "arch", "wall", "flags" };

        /// <summary>Signs that found no ground to stand on, for the tests.</summary>
        public static readonly List<string> Skipped = new List<string>();

        private enum Style { Plain, Neon, Beach, Snow, Wood, Scrap }

        private readonly TrackPath[] _roads;
        private readonly Style _style;
        private readonly SurfaceTool _solid = CoastKit.Begin(), _paint = CoastKit.Begin(), _glow = CoastKit.Begin();
        private readonly List<Vector3> _faces = new List<Vector3>();
        private int _ticks;

        public BrandSigns(TrackPath path)
        {
            Name = "Brands";
            _roads = path.Branch != null ? new[] { path, path.Branch } : new[] { path };
            _style = path.NightCity ? Style.Neon : path.Coast ? Style.Beach : path.Snow ? Style.Snow : path.Forest ? Style.Wood : path.Scrap ? Style.Scrap : Style.Plain;
        }

        public static void Build(Node3D root, TrackPath path)
        {
            if (path.File == null) BrandPlaces.AddTo(path);
            if (path.Brands.Count > 0 || path.Branch != null && path.Branch.Brands.Count > 0) root.AddChild(new BrandSigns(path));
        }

        public override void _PhysicsProcess(double delta)
        {
            if (++_ticks < 2) return; // the ground has to be there first
            SetPhysicsProcess(false);
            Skipped.Clear();
            foreach (TrackPath road in _roads) foreach (BrandPlace p in road.Brands) Put(road, p);
            CoastKit.Show(this, "BrandStands", _solid, CoastKit.Paint(), true);
            CoastKit.Show(this, "BrandSigns", _paint, CoastKit.Paint(0.7f), true);
            CoastKit.Show(this, "BrandLights", _glow, CoastKit.Glow(0.88f));
            SnowScenery.AddBody(this, "BrandBody", _faces, TrackBuilder.WallLayer, null, 0.05f);
        }

        /// <summary>Signs with a light of their own, so they read well in the dark and against the sun. Not the painted wood in the forest.</summary>
        private bool Lit => _style != Style.Wood;
        private SurfaceTool Face => Lit ? _glow : _paint;
        private Color Post => _style switch
        {
            Style.Wood => new Color(0.36f, 0.24f, 0.15f), Style.Beach => new Color(0.92f, 0.92f, 0.90f), Style.Snow => new Color(0.30f, 0.34f, 0.40f),
            Style.Scrap => ScrapScenery.Rust, _ => new Color(0.12f, 0.13f, 0.16f),
        };

        /// <summary>How high the ground lies at a spot, or nothing where there is none near the road's own height.</summary>
        private float? Ground(Vector3 p, float down = 9.0f)
        {
            var ray = new PhysicsRayQueryParameters3D { From = p + Vector3.Up * 6.0f, To = p + Vector3.Down * down, CollisionMask = TrackBuilder.RoadLayer, HitBackFaces = true };
            Godot.Collections.Dictionary hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
            return hit.Count > 0 ? ((Vector3)hit["position"]).Y : null;
        }

        private void Put(TrackPath road, BrandPlace p)
        {
            int at = road.Wrap(p.At);
            bool stands = p.Kind switch { "arch" => Arch(road, at, p.Brand), "wall" => OnWall(road, at, p), "flags" => Flags(road, at, p), _ => Board(road, at, p) };
            if (!stands) Skipped.Add($"{p.Kind} at {road.Name} {at * TrackPath.Step:0} m");
        }

        private void Post3(Vector3 foot, Vector3 top, float thick, bool solid)
        {
            ScrapScenery.Beam(_solid, foot, top, thick, Post);
            if (!solid) return;
            var h = new Vector3(thick, 0.0f, thick) * 0.6f;
            Vector3 P(float x, float z, float y) => new Vector3(foot.X + x * h.X, y, foot.Z + z * h.Z);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.Pi * 0.5f + Mathf.Pi * 0.25f, b = a + Mathf.Pi * 0.5f;
                float ax = Mathf.Sign(Mathf.Cos(a)), az = Mathf.Sign(Mathf.Sin(a)), bx = Mathf.Sign(Mathf.Cos(b)), bz = Mathf.Sign(Mathf.Sin(b));
                SnowScenery.AddFace(_faces, P(ax, az, foot.Y), P(ax, az, top.Y), P(bx, bz, top.Y), P(bx, bz, foot.Y));
            }
        }

        /// <summary>A panel with a logo on it, facing `face`. The logo fills it as far as it fits.</summary>
        private void Panel(BrandMark brand, Vector3 middle, Vector3 face, Vector3 up, float wide, float high, float thick = 0.25f, bool marks = false)
        {
            Vector3 right = up.Cross(face).Normalized();
            var box = new Basis(right * wide, up * high, face * thick);
            Color back = _style == Style.Wood ? new Color(0.33f, 0.22f, 0.14f) : new Color(0.10f, 0.10f, 0.12f);
            SnowScenery.AddBox(_solid, new Transform3D(box, middle), back);
            Vector3 front = middle + face * (thick * 0.5f + 0.03f);
            void Flat(Vector3 at, float w, float h, Color c) => CoastKit.Quad(Face, at - right * w * 0.5f - up * h * 0.5f, at - right * w * 0.5f + up * h * 0.5f, at + right * w * 0.5f + up * h * 0.5f, at + right * w * 0.5f - up * h * 0.5f, c);

            Color ground = brand.Ground, ink = brand.Ink;
            float rim = Mathf.Min(high * 0.05f, 0.14f);
            if (_style == Style.Wood)
            {
                // Painted planks, in quiet colors.
                int planks = Mathf.Max(Mathf.RoundToInt(high / 0.45f), 2);
                for (int n = 0; n < planks; n++)
                {
                    float y = (n + 0.5f) / planks - 0.5f;
                    Flat(front + up * high * y, wide * 0.985f, high / planks - 0.035f, new Color(0.47f, 0.33f, 0.21f).Lerp(ground, 0.62f) * (0.94f + 0.05f * (n % 3)));
                }

                ink = ink.Lerp(new Color(0.75f, 0.68f, 0.55f), 0.25f);
            }
            else
            {
                Flat(front, wide * 0.99f, high * 0.985f, _style == Style.Neon ? brand.Accent : brand.Ink);
                Flat(front + face * 0.03f, wide - rim * 2.0f, high - rim * 2.0f, _style == Style.Neon ? ground.Darkened(brand.Ground.Luminance > 0.5f ? 0.0f : 0.45f) : ground);
            }

            float size = Mathf.Min(high * 0.70f, wide * 0.86f / brand.Wide);
            brand.Paint(Face, front + face * 0.07f, right, up, size, false, ink);
            if (marks && wide > size * brand.Wide + high * 2.4f)
            {
                foreach (float s in new[] { -1.0f, 1.0f }) brand.Paint(Face, front + face * 0.07f + right * s * (wide * 0.5f - high * 0.7f), right, up, high * 0.62f, true, ink);
            }

            if (_style == Style.Snow && Mathf.Abs(up.Y) > 0.9f) SnowScenery.AddBox(_solid, new Transform3D(new Basis(right * (wide + 0.3f), Vector3.Up * 0.3f, face * (thick + 0.35f)), middle + up * (high * 0.5f + 0.12f)), new Color(0.95f, 0.97f, 1.0f));
        }

        /// <summary>A billboard on two posts, turned a little toward the road.</summary>
        private bool Board(TrackPath road, int at, BrandPlace p)
        {
            bool small = _style == Style.Wood;
            float wide = small ? 3.6f : 10.0f, high = small ? 1.35f : 3.4f, clear = small ? 1.1f : 2.6f;
            Vector3 ahead = CoastKit.Flat(road.Tangents[at]), spot = CoastKit.Beside(road, at, p.Side * (road.HalfWidth(at) + p.Out + wide * 0.5f), 0.0f);
            Vector3 face = (-ahead - CoastKit.Flat(road.Rights[at]) * p.Side * 0.35f).Normalized(), right = Vector3.Up.Cross(face);
            float? left = Ground(spot - right * wide * 0.32f), other = Ground(spot + right * wide * 0.32f);
            if (left == null || other == null) return false;
            var middle = new Vector3(spot.X, Mathf.Max(Mathf.Max(left.Value, other.Value), road.Points[at].Y - 2.0f) + clear + high * 0.5f, spot.Z);
            foreach ((float s, float y) in new[] { (-1.0f, left.Value), (1.0f, other.Value) })
            {
                Vector3 post = middle + right * s * wide * 0.32f - face * 0.25f;
                Post3(new Vector3(post.X, y - 0.8f, post.Z), post + Vector3.Up * high * 0.45f, small ? 0.16f : 0.42f, !small);
            }

            Panel(p.Brand, middle, face, Vector3.Up, wide, high);
            return true;
        }

        /// <summary>An arch over the road. Its legs stand clear of the edge, on the ground if it's near, else on brackets from the road.</summary>
        private bool Arch(TrackPath road, int at, BrandMark brand)
        {
            Transform3D t = road.SpawnTransform(at, 0.0f);
            Vector3 up = t.Basis.Y, right = t.Basis.X, face = t.Basis.Z;
            float half = road.HalfWidth(at) + 2.4f, bottom = 8.8f, high = 3.0f;
            foreach (float s in new[] { -1.0f, 1.0f })
            {
                Vector3 leg = t.Origin + right * s * half;
                float? g = Ground(leg);
                Vector3 foot = g is float y ? new Vector3(leg.X, Mathf.Min(y, leg.Y) - 1.0f, leg.Z) : leg - up * 1.2f;
                Post3(foot, leg + up * (bottom + high), 0.7f, true);
                if (g == null) ScrapScenery.Beam(_solid, foot, foot - right * s * 3.0f, 0.6f, Post);
            }

            ScrapScenery.Beam(_solid, t.Origin + up * (bottom + high) - right * half, t.Origin + up * (bottom + high) + right * half, 0.5f, Post);
            float wide = Mathf.Min(half * 2.0f - 0.8f, 26.0f);
            Panel(brand, t.Origin + up * (bottom + high * 0.5f) + face * 0.3f, face, up, wide, high, 0.3f, true);
            return true;
        }

        /// <summary>A run of low boards along the road: on its wall where there is one, else standing beside it.</summary>
        private bool OnWall(TrackPath road, int at, BrandPlace p)
        {
            const int boards = 5, length = 4; // samples to a board
            bool any = false;
            for (int n = 0; n < boards; n++)
            {
                int i = road.Wrap(at + n * (length + 1)), j = road.Wrap(i + length), mid = road.Wrap(i + length / 2);
                if (road.Gap[i] || road.Gap[j]) continue; // nothing hangs beside a jump
                float wall = Mathf.Min(Wall(road, i, p.Side), Wall(road, j, p.Side));
                BrandMark brand = p.Brand;
                Vector3 up, face, a, b;
                float high, wide;
                if (wall > 0.7f && p.Out <= 0.0f)
                {
                    float edge = p.Side * (road.HalfWidth(i) - 0.12f), edge2 = p.Side * (road.HalfWidth(j) - 0.12f);
                    high = Mathf.Min(wall * 0.62f, 1.5f);
                    float y = wall > 3.0f ? 1.9f : wall * 0.52f;
                    a = CoastKit.Beside(road, i, edge, y);
                    b = CoastKit.Beside(road, j, edge2, y);
                    // In a bend the middle of a straight board would stand in the wall, or out from it: bring it in.
                    float bow = ((a + b) * 0.5f - CoastKit.Beside(road, mid, p.Side * (road.HalfWidth(mid) - 0.12f), y)).Dot(road.Rights[mid]) * p.Side;
                    if (Mathf.Abs(bow) > 0.35f) continue;
                    if (bow > 0.0f) { a -= road.Rights[mid] * p.Side * bow; b -= road.Rights[mid] * p.Side * bow; }
                    up = road.Ups[mid];
                }
                else
                {
                    float out_ = Mathf.Max(p.Out, 1.5f);
                    a = CoastKit.Beside(road, i, p.Side * (road.HalfWidth(i) + out_), 0.0f);
                    b = CoastKit.Beside(road, j, p.Side * (road.HalfWidth(j) + out_), 0.0f);
                    if (Ground(a) is not float ga || Ground(b) is not float gb) continue;
                    high = 1.2f;
                    a.Y = ga + high * 0.5f + 0.15f;
                    b.Y = gb + high * 0.5f + 0.15f;
                    up = Vector3.Up;
                }

                Vector3 along = (b - a).Normalized();
                face = (-road.Rights[mid] * p.Side).Normalized();
                face = (face - along * face.Dot(along)).Normalized();
                up = along.Cross(face).Normalized();
                if (up.Y < 0.0f) up = -up;
                wide = a.DistanceTo(b);
                Panel(brand, (a + b) * 0.5f, face, up, wide, high, 0.1f);
                any = true;
            }

            return any;
        }

        private static float Wall(TrackPath road, int i, int side) => side < 0 ? road.LeftWalls[i] : road.RightWalls[i];

        /// <summary>A row of tall flags beside the road, the named maker first and the others after it.</summary>
        private bool Flags(TrackPath road, int at, BrandPlace p)
        {
            int first = Array.IndexOf(BrandMark.All, p.Brand);
            bool any = false;
            for (int n = 0; n < 6; n++)
            {
                BrandMark brand = BrandMark.All[(first + n) % 3];
                int i = road.Wrap(at + n * 5);
                Vector3 spot = CoastKit.Beside(road, i, p.Side * (road.HalfWidth(i) + p.Out), 0.0f);
                if (Ground(spot) is not float g) continue;
                Vector3 ahead = CoastKit.Flat(road.Tangents[i]), foot = new Vector3(spot.X, g, spot.Z), away = CoastKit.Flat(road.Rights[i]) * p.Side;
                const float tall = 6.2f, wide = 1.35f, high = 4.7f;
                ScrapScenery.Beam(_solid, foot + Vector3.Down * 0.5f, foot + Vector3.Up * tall, 0.12f, Post);
                Vector3 middle = foot + Vector3.Up * (tall - high * 0.5f - 0.1f) + away * (wide * 0.5f + 0.08f);
                foreach (float s in new[] { 1.0f, -1.0f }) // seen from both ways
                {
                    Vector3 face = -ahead * s, right = Vector3.Up.Cross(face), f = middle + face * 0.03f;
                    CoastKit.Quad(Face, f - right * wide * 0.5f - Vector3.Up * high * 0.5f, f - right * wide * 0.5f + Vector3.Up * high * 0.5f, f + right * wide * 0.5f + Vector3.Up * high * 0.5f, f + right * wide * 0.5f - Vector3.Up * high * 0.5f, brand.Ground);
                    // The name reads from the bottom to the top.
                    brand.Paint(Face, f + face * 0.03f, Vector3.Up, -right, Mathf.Min(wide * 0.66f, high * 0.9f / brand.Wide));
                }

                any = true;
            }

            return any;
        }
    }
}
