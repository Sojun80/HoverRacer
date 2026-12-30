using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace HoverRacer
{
    /// <summary>
    /// The night city round a TrackPath with NightCity set: neon road edges and
    /// barriers, corner arrows and brake boards, light arches, the deck and its
    /// pylons, and the skyline. Everything repeated is a MultiMesh and every
    /// surface is unshaded or a small shader, so the whole city is a few dozen
    /// draw calls. The layout is seeded, so it is the same city every time.
    /// </summary>
    public static partial class CityScenery
    {
        // One colour, one meaning, all round the lap.
        private static readonly Color EdgeColor = new Color(0.20f, 0.90f, 1.0f);   // road edge
        private static readonly Color CornerColor = new Color(1.0f, 0.58f, 0.04f); // corner coming: carry speed or drift
        private static readonly Color BrakeColor = new Color(1.0f, 0.10f, 0.08f);  // brake, or an edge with no barrier
        private static readonly Color ArchColor = new Color(0.55f, 0.25f, 1.0f);
        private static readonly Color AlternateColor = new Color(0.03f, 1.0f, 0.34f); // the alternate route
        private const float KerbHeight = 0.9f;
        private const int JumpGate = 48; // samples before a jump's lip where its gate stands: low on the climb, in view from the arcade

        public static void Build(Node3D root, TrackPath path, DetailSet surfaces)
        {
            var city = new Node3D { Name = "City" };
            root.AddChild(city);
            TrackPath[] roads = path.Branch != null ? new[] { path, path.Branch } : new[] { path };
            foreach (TrackPath road in roads)
            {
                BuildEdges(city, road, path, surfaces);
                BuildDeck(city, road, roads);
                BuildArrows(city, road);
            }

            BuildBrakeBoards(city, path);
            BuildOpenEdgeSigns(city, path);
            BuildForkSigns(city, path);
            BuildIslands(city, path);
            BuildJumps(city, path, EdgeColor);
            BuildArches(city, path);
            var shops = new List<ShopRow>();
            List<Block> blocks = BuildFeatures(city, roads, shops);
            BuildSkyline(city, path, roads, blocks, shops);
            BuildFoodCourt(city, path);
            BuildTrain(city, path, roads);
        }

        /// <summary>For shaders that draw the city by its own lights: the daylight on a surface facing `way`.</summary>
        public const string Daylight = @"
global uniform vec3 sun;
global uniform vec3 city_sun;
global uniform vec3 city_air;
global uniform vec3 haze;
// 0 in the city's own light, 1 in full day.
float daytime() { return clamp(city_air.g * 1.6, 0.0, 1.0); }
// What daylight adds to a surface that is drawn for the night. Nothing in the city's own light.
vec3 by_day(vec3 own_color, vec3 way) { return own_color * (city_air * (0.7 + 0.3 * way.y) + city_sun * max(dot(way, sun), 0.0)); }
";

        // ---- The sky -----------------------------------------------------

        /// <summary>Colour of the far haze, the same as the sky just above the rooftops.</summary>
        public static readonly Color HazeColor = new Color(0.27f, 0.075f, 0.38f);

        /// <summary>
        /// Deep violet overhead, brightening to magenta where the city lights
        /// the haze, with thin streaks of lit cloud and a few faint stars. It
        /// never moves, so it costs about as much as a plain gradient.
        /// </summary>
        public static Material SkyMaterial()
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type sky;
uniform vec3 haze : source_color;
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}
void sky() {
    float h = max(EYEDIR.y, 0.0);
    vec3 high = vec3(0.010, 0.004, 0.045);
    vec3 violet = vec3(0.070, 0.014, 0.170);
    vec3 c = mix(haze, violet, smoothstep(0.0, 0.26, h));
    c = mix(c, high, smoothstep(0.16, 0.80, h));
    // Streaks of cloud, stretched sideways and lit from below.
    vec2 flat_dir = EYEDIR.xz / (h + 0.22);
    float cloud = noise(flat_dir * vec2(1.3, 3.4)) * 0.65 + noise(flat_dir * vec2(3.1, 8.3)) * 0.35;
    cloud = smoothstep(0.52, 0.86, cloud) * smoothstep(0.02, 0.14, h) * (1.0 - smoothstep(0.35, 0.75, h));
    c += vec3(0.24, 0.035, 0.22) * cloud * 0.55;
    // Stars, only well above the haze.
    vec2 grid = EYEDIR.xz / (h + 0.35) * 70.0;
    vec2 cell = floor(grid);
    float star = step(0.985, hash(cell)) * smoothstep(0.32, 0.0, length(fract(grid) - 0.5 - (vec2(hash(cell + 7.0), hash(cell + 13.0)) - 0.5) * 0.4));
    c += vec3(0.75, 0.70, 1.0) * star * smoothstep(0.22, 0.5, h) * (0.25 + 0.6 * hash(cell + 3.0));
    COLOR = c;
}" } };
            material.SetShaderParameter("haze", HazeColor);
            return material;
        }

        // ---- Road, edges and barriers ------------------------------------

        public static Material RoadMaterial()
        {
            // Dark road with soft cross bands for a sense of speed and a dim lane line.
            const int w = 64, h = 64;
            var img = Image.CreateEmpty(w, h, false, Image.Format.Rgb8);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = y < h / 2 ? new Color(0.115f, 0.125f, 0.17f) : new Color(0.15f, 0.16f, 0.21f);
                    if ((x == w / 2 || x == w / 2 - 1) && y < h / 2) c = new Color(0.55f, 0.6f, 0.7f);
                    img.SetPixel(x, y, c);
                }
            }

            img.GenerateMipmaps();
            return new StandardMaterial3D
            {
                AlbedoTexture = ImageTexture.CreateFromImage(img),
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
                Roughness = 0.7f,
                EmissionEnabled = true, // a little light of its own, so the road never goes black
                EmissionTexture = ImageTexture.CreateFromImage(img),
                EmissionEnergyMultiplier = 0.55f,
            };
        }

        private static void BuildEdges(Node3D city, TrackPath path, TrackPath main, DetailSet surfaces)
        {
            var glow = Begin();
            var kerb = RoadSurface.BeginPanels();
            var energy = Begin();
            var spill = Begin();
            for (int i = 0; i < path.Segments; i++)
            {
                int j = path.Wrap(i + 1);
                if (path.Gap[i] || path.Gap[j])
                {
                    continue; // a jump: BuildJumps draws what is there
                }

                for (int side = -1; side <= 1; side += 2)
                {
                    float hi = side < 0 ? path.LeftWalls[i] : path.RightWalls[i];
                    float hj = side < 0 ? path.LeftWalls[j] : path.RightWalls[j];
                    if (Mathf.Min(hi, hj) < 0.0f || Trimmed(path, i))
                    {
                        continue; // the other route joins on this side
                    }

                    bool open = hi + hj <= 0.0f;
                    Color line = new Color(EdgeLight(main, path, i, side), 1.0f);
                    if (open)
                    {
                        // No barrier here: a wide, dashed red strip.
                        line = (i / 2) % 2 == 0 ? BrakeColor : new Color(1.0f, 0.85f, 0.8f);
                    }

                    float strip = open ? 1.3f : 0.5f;
                    float wi = path.HalfWidth(i), wj = path.HalfWidth(j);
                    Vector3 a0 = Edge(path, i, side, wi - strip, 0.03f), a1 = Edge(path, j, side, wj - strip, 0.03f);
                    Vector3 b0 = Edge(path, i, side, wi, 0.03f), b1 = Edge(path, j, side, wj, 0.03f);
                    // A hot core in the edge's colour, and its light falling across
                    // the road: two see-through strips, so the wide glow costs
                    // almost nothing next to what the bloom already does.
                    Color core = open || line == AlternateColor ? line : (line == CornerColor ? new Color(1.0f, 0.42f, 0.02f) : line.Lerp(Colors.White, 0.10f));
                    Strip(glow, a0, b0, b1, a1, core);
                    float near = strip + 1.1f, far = Mathf.Min(6.0f, Mathf.Min(wi, wj) * 0.62f);
                    Vector3 n0 = Edge(path, i, side, wi - near, 0.035f), n1 = Edge(path, j, side, wj - near, 0.035f);
                    Fade(spill, Edge(path, i, side, wi - strip, 0.035f), Edge(path, j, side, wj - strip, 0.035f), n0, n1, new Color(line, 0.62f), new Color(line, 0.24f));
                    Fade(spill, n0, n1, Edge(path, i, side, wi - far, 0.035f), Edge(path, j, side, wj - far, 0.035f), new Color(line, 0.24f), new Color(line, 0.0f));
                    if (open)
                    {
                        continue;
                    }

                    // Solid kerb with a bright cap, then a see-through barrier above it.
                    Vector3 k0 = Edge(path, i, side, wi, KerbHeight), k1 = Edge(path, j, side, wj, KerbHeight);
                    Vector3 c0 = Edge(path, i, side, wi, KerbHeight + 0.32f), c1 = Edge(path, j, side, wj, KerbHeight + 0.32f);
                    Color panel = (i / 4) % 2 == 0 ? new Color(0.16f, 0.17f, 0.25f) : new Color(0.26f, 0.28f, 0.38f);
                    RoadSurface.Panel(kerb, b0, k0, k1, b1, panel, i * TrackPath.Step, KerbHeight, line);
                    Strip(glow, k0, c0, c1, k1, core);
                    // Brightest at the kerb and fading out toward the top.
                    var low = new Color(line.R, line.G, line.B, 0.22f);
                    var mid = new Color(line.R, line.G, line.B, 0.07f);
                    var none = new Color(line.R, line.G, line.B, 0.0f);
                    // Beside a fork or a join it sinks into the kerb instead of
                    // stopping dead, which left a sheet of light hanging in the air.
                    float fi = BarrierShare(main, path, side, i), fj = BarrierShare(main, path, side, j), foot = KerbHeight + 0.32f;
                    Vector3 m0 = Edge(path, i, side, wi, Mathf.Lerp(foot, 3.5f, fi)), m1 = Edge(path, j, side, wj, Mathf.Lerp(foot, 3.5f, fj));
                    Fade(energy, c0, c1, m0, m1, low, mid, fi, fj);
                    Fade(energy, m0, m1, Edge(path, i, side, wi, Mathf.Lerp(foot, hi, fi)), Edge(path, j, side, wj, Mathf.Lerp(foot, hj, fj)), mid, none, fi, fj);
                }
            }

            city.AddChild(new MeshInstance3D { Name = "EdgeLights", Mesh = glow.Commit(), MaterialOverride = Neon(1.75f), CastShadow = Off });
            RoadSurface.Show(surfaces, city, "Kerbs", kerb, Neon(1.0f), FineKerbMaterial());
            var see = Neon(1.0f);
            see.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
            see.BlendMode = BaseMaterial3D.BlendModeEnum.Add;
            var spillNode = new MeshInstance3D { Name = "EdgeSpill", Mesh = spill.Commit(), MaterialOverride = see, CastShadow = Off };
            city.AddChild(spillNode);
            surfaces.Show(spillNode, 0.0f, 0.001f); // above PLAIN the road's own shader does this
            city.AddChild(new MeshInstance3D { Name = "Barriers", Mesh = energy.Commit(), MaterialOverride = see, CastShadow = Off });
        }

        /// <summary>The slab under the road, with a light line along it, and pylons down to the street.</summary>
        private static void BuildDeck(Node3D city, TrackPath path, TrackPath[] roads)
        {
            var slab = Begin();
            var glow = Begin();
            var dark = new Color(0.16f, 0.16f, 0.24f);
            var darker = new Color(0.09f, 0.09f, 0.14f);
            for (int i = 0; i < path.Segments; i++)
            {
                int j = path.Wrap(i + 1);
                if (Trimmed(path, i) || path.Gap[i] || path.Gap[j])
                {
                    continue;
                }

                // Left and right edges of the slab. Where two routes meet, no lip.
                bool mergedLeft = Mathf.Min(path.LeftWalls[i], path.LeftWalls[j]) < 0.0f, mergedRight = Mathf.Min(path.RightWalls[i], path.RightWalls[j]) < 0.0f;
                float li = -path.LeftEdge[i] - (mergedLeft ? 0.0f : 0.6f), lj = -path.LeftEdge[j] - (mergedLeft ? 0.0f : 0.6f);
                float ri = path.HalfWidth(i) + (mergedRight ? 0.0f : 0.6f), rj = path.HalfWidth(j) + (mergedRight ? 0.0f : 0.6f);
                float inL = mergedLeft ? 0.0f : 2.0f, inR = mergedRight ? 0.0f : 2.0f;
                if (!mergedLeft)
                {
                    Strip(slab, Edge(path, i, 1, li, -0.05f), Edge(path, i, 1, li + inL, -2.4f), Edge(path, j, 1, lj + inL, -2.4f), Edge(path, j, 1, lj, -0.05f), dark);
                    Strip(glow, Edge(path, i, 1, li - 0.02f, -0.7f), Edge(path, i, 1, li - 0.02f, -0.95f), Edge(path, j, 1, lj - 0.02f, -0.95f), Edge(path, j, 1, lj - 0.02f, -0.7f), ArchColor);
                }

                if (!mergedRight)
                {
                    Strip(slab, Edge(path, i, 1, ri, -0.05f), Edge(path, i, 1, ri - inR, -2.4f), Edge(path, j, 1, rj - inR, -2.4f), Edge(path, j, 1, rj, -0.05f), dark);
                    Strip(glow, Edge(path, i, 1, ri + 0.02f, -0.7f), Edge(path, i, 1, ri + 0.02f, -0.95f), Edge(path, j, 1, rj + 0.02f, -0.95f), Edge(path, j, 1, rj + 0.02f, -0.7f), ArchColor);
                }

                Strip(slab, Edge(path, i, 1, li + inL, -2.4f), Edge(path, i, 1, ri - inR, -2.4f), Edge(path, j, 1, rj - inR, -2.4f), Edge(path, j, 1, lj + inL, -2.4f), darker);
            }

            city.AddChild(new MeshInstance3D { Name = "Deck", Mesh = slab.Commit(), MaterialOverride = Neon(1.0f), CastShadow = Off });
            city.AddChild(new MeshInstance3D { Name = "DeckLights", Mesh = glow.Commit(), MaterialOverride = Neon(1.2f), CastShadow = Off });

            var pylons = new List<Transform3D>();
            var colors = new List<Color>();
            for (int i = 0; i < path.Count; i += 24)
            {
                float top = path.Points[i].Y - 2.4f;
                if (top < 1.0f || path.Gap[i] || Held(path, i) || RoadBelow(roads, path.Points[i], 13.0f))
                {
                    continue;
                }

                Vector3 across = Flat(path.Rights[i]);
                Basis basis = new Basis(across * path.HalfWidth(i) * 0.6f, Vector3.Up * top, across.Cross(Vector3.Up) * 3.0f);
                pylons.Add(new Transform3D(basis, new Vector3(path.Points[i].X, top * 0.5f, path.Points[i].Z)));
                colors.Add(new Color(0.15f, 0.15f, 0.24f));
            }

            AddBoxes(city, "Pylons", pylons, colors, Neon(1.0f));
        }

        // ---- Signs you drive by ------------------------------------------

        private static void BuildArrows(Node3D city, TrackPath path)
        {
            var transforms = new List<Transform3D>();
            var colors = new List<Color>();
            foreach (TrackCorner c in path.Corners)
            {
                int spacing = c.Braking ? 4 : 9;
                int side = -c.Direction;
                for (int i = c.From - 2; i <= c.To - 4; i += spacing)
                {
                    int k = path.Wrap(i);
                    float height = side < 0 ? path.LeftWalls[k] : path.RightWalls[k];
                    if (height <= 0.0f)
                    {
                        continue;
                    }

                    // On the outside barrier, facing the road, pointing the way the corner goes.
                    Vector3 up = path.Ups[k];
                    Vector3 facing = -path.Rights[k] * side;
                    Vector3 x = up.Cross(facing).Normalized();
                    float w = c.Braking ? 5.0f : 6.5f;
                    var basis = new Basis(x * w, up * 2.5f, facing);
                    transforms.Add(new Transform3D(basis, Edge(path, k, side, path.HalfWidth(k) - 0.12f, 2.6f)));
                    Color color = c.Braking ? BrakeColor : CornerColor;
                    // Alpha says which way the arrow points on the quad.
                    color.A = x.Dot(path.Tangents[k]) > 0.0f ? 1.0f : 0.0f;
                    colors.Add(color);
                }
            }

            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
varying vec4 tint;
void vertex() { tint = COLOR; }
void fragment() {
    float u = tint.a > 0.5 ? UV.x : 1.0 - UV.x;
    float d = abs(UV.y - 0.5);
    float p = fract((u + d * 0.55) * 2.0);
    float on = step(0.35, p) * step(p, 0.85);
    ALBEDO = mix(vec3(0.012, 0.012, 0.02), pow(tint.rgb, vec3(2.2)) * 1.6, on);
}" } };
            AddMulti(city, "CornerArrows", new QuadMesh { Size = Vector2.One }, transforms, colors, material);
        }

        private static void BuildBrakeBoards(Node3D city, TrackPath path)
        {
            foreach (int turnIn in path.BrakeBoards)
            {
                // Three red gates across the road with a countdown in metres.
                for (int n = 3; n >= 1; n--)
                {
                    int metres = n * 50;
                    int i = path.Wrap(turnIn - (int)(metres / TrackPath.Step));
                    if (Mathf.Min(path.LeftWalls[i], path.RightWalls[i]) < 0.0f || Mathf.Min(path.LeftWalls[path.Wrap(i + 12)], path.RightWalls[path.Wrap(i + 12)]) < 0.0f
                        || Mathf.Min(path.LeftWalls[path.Wrap(i - 12)], path.RightWalls[path.Wrap(i - 12)]) < 0.0f)
                    {
                        continue; // its post would stand in the other route
                    }

                    AddGantry(city, path, i, 7.5f, BrakeColor, $"BRAKE  {metres}", 260);
                }
            }
        }

        private static void BuildOpenEdgeSigns(Node3D city, TrackPath path)
        {
            for (int i = 0; i < path.Count; i++)
            {
                int j = path.Wrap(i + 1);
                bool opensLeft = path.LeftWalls[i] > 0.0f && path.LeftWalls[j] == 0.0f;
                bool opensRight = path.RightWalls[i] > 0.0f && path.RightWalls[j] == 0.0f;
                if (opensLeft || opensRight)
                {
                    AddGantry(city, path, path.Wrap(i - 40), 8.5f, BrakeColor, opensLeft ? "<  OPEN EDGE" : "OPEN EDGE  >", 260);
                }
            }
        }

        /// <summary>A gate over the road with words on it, facing the driver.</summary>
        private static void AddGantry(Node3D city, TrackPath path, int i, float height, Color color, string text, int fontSize)
        {
            float half = path.HalfWidth(i) + 0.5f;
            Transform3D t = path.SpawnTransform(i, 0.0f);
            var gate = new Node3D { Transform = t };
            var transforms = new List<Transform3D>
            {
                Box(new Vector3(-half, height * 0.5f, 0), new Vector3(0.5f, height, 0.5f)),
                Box(new Vector3(half, height * 0.5f, 0), new Vector3(0.5f, height, 0.5f)),
                Box(new Vector3(0, height + 1.3f, -0.15f), new Vector3(half * 2.0f, 2.6f, 0.2f)),
                Box(new Vector3(0, height, 0), new Vector3(half * 2.0f, 0.18f, 0.5f)),
                Box(new Vector3(0, height + 2.6f, 0), new Vector3(half * 2.0f, 0.18f, 0.5f)),
            };
            var panel = new Color(0.06f, 0.06f, 0.10f);
            AddBoxes(gate, "Frame", transforms, new List<Color> { color, color, panel, color, color }, Neon(1.5f));
            gate.AddChild(new Label3D
            {
                Text = text,
                FontSize = fontSize,
                PixelSize = 0.0085f,
                OutlineSize = 0,
                Modulate = new Color(color.R * 1.2f + 0.2f, color.G * 1.2f + 0.2f, color.B * 1.2f + 0.2f),
                Shaded = false,
                Position = new Vector3(0, height + 1.3f, 0.05f),
            });
            city.AddChild(gate);
        }

        private static void BuildArches(Node3D city, TrackPath path)
        {
            AddGantry(city, path, 0, 9.0f, EdgeColor, path.Name.ToUpperInvariant(), 230);

            // Plain light arches on the fast stretches, where nothing else needs reading.
            var transforms = new List<Transform3D>();
            var colors = new List<Color>();
            for (int i = 0; i < path.Count; i += 20)
            {
                float half = path.HalfWidth(i) + 0.5f;
                bool busy = i < 15 || i > path.Count - 15 || (path.Branch != null && i > path.BranchFrom - 60 && i < path.BranchTo + 5);
                foreach (CityFeature f in path.Features)
                {
                    busy |= i > f.From - 12 && i < f.To + 8;
                }

                foreach (TrackLedge ledge in path.Ledges)
                {
                    busy |= (i > ledge.Lip - 22 && i < ledge.FlightEnd) || Mathf.Abs(i - (ledge.Lip - JumpGate)) < 8; // nothing over the road where you fly
                }

                foreach (TrackCorner c in path.Corners)
                {
                    busy |= i > c.From - 80 && i < c.To + 10;
                }

                if (busy)
                {
                    continue;
                }

                Transform3D t = path.SpawnTransform(i, 0.0f);
                const float height = 10.5f;
                Color color = (i / 20) % 2 == 0 ? ArchColor : new Color(1.0f, 0.15f, 0.55f);
                transforms.Add(t * Box(new Vector3(-half, height * 0.5f, 0), new Vector3(0.35f, height, 0.35f)));
                transforms.Add(t * Box(new Vector3(half, height * 0.5f, 0), new Vector3(0.35f, height, 0.35f)));
                transforms.Add(t * Box(new Vector3(0, height, 0), new Vector3(half * 2.0f, 0.35f, 0.35f)));
                colors.Add(color); colors.Add(color); colors.Add(color);
            }

            AddBoxes(city, "Arches", transforms, colors, Neon(1.3f));
        }

        /// <summary>
        /// The jumps: a gate that says so on the way up, a hot line along the lip,
        /// the cut end of the climb, and the edge you have to reach.
        /// </summary>
        private static void BuildJumps(Node3D city, TrackPath path, Color edgeColor)
        {
            foreach (TrackLedge ledge in path.Ledges)
            {
                var solid = Begin();
                var glow = Begin();
                int l = ledge.Lip, m = ledge.Land;
                Color hot = new Color(1.0f, 0.08f, 0.42f), dark = new Color(0.16f, 0.16f, 0.24f), darker = new Color(0.09f, 0.09f, 0.14f);
                AddGantry(city, path, l - JumpGate, 8.5f, new Color(1.0f, 0.15f, 0.55f), $"JUMP  {ledge.ClearSpeed}+", 280);

                // Three bars across the road, closer together toward the edge, then the edge itself.
                foreach ((float back, float deep, float share) in new[] { (22.0f, 1.0f, 0.45f), (12.0f, 1.0f, 0.7f), (0.0f, 0.9f, 1.0f) })
                {
                    float half = path.HalfWidth(l) - 0.5f;
                    Vector3 On(float s, int side) => path.Point(l - Mathf.FloorToInt(s / TrackPath.Step)).Lerp(path.Point(l - Mathf.FloorToInt(s / TrackPath.Step) - 1), s / TrackPath.Step % 1.0f) + path.Rights[l] * side * half + path.Ups[l] * 0.04f;
                    Strip(glow, On(back + deep, -1), On(back + deep, 1), On(back, 1), On(back, -1), hot * share);
                }

                // The end of the climb, as a slab cut off square, with a light line under the edge.
                float w = path.HalfWidth(l) + 0.6f;
                Strip(solid, Edge(path, l, -1, w, -0.05f), Edge(path, l, 1, w, -0.05f), Edge(path, l, 1, w - 2.0f, -2.4f), Edge(path, l, -1, w - 2.0f, -2.4f), dark);
                Strip(glow, Edge(path, l, -1, w, 0.03f), Edge(path, l, 1, w, 0.03f), Edge(path, l, 1, w, -0.45f), Edge(path, l, -1, w, -0.45f), hot);

                // The far edge: the slab slopes away under the road, with the same hot line
                // along it and two bars behind, so you can see from the air what to aim for.
                w = path.HalfWidth(m) + 0.6f;
                Vector3 Under(int side, float along, float down) => Edge(path, m, side, w - 0.6f * along, 0.0f) + path.Tangents[m] * TrackBuilder.ChinBack * along - path.Ups[m] * TrackBuilder.ChinDrop * down;
                Strip(solid, Under(-1, 0.0f, 0.02f), Under(1, 0.0f, 0.02f), Under(1, 1.0f, 1.0f), Under(-1, 1.0f, 1.0f), dark);
                Strip(glow, Edge(path, m, -1, w, 0.03f), Edge(path, m, 1, w, 0.03f), Under(1, 0.22f, 0.22f) - path.Tangents[m] * 0.03f, Under(-1, 0.22f, 0.22f) - path.Tangents[m] * 0.03f, hot);
                foreach ((float on, float deep, float share) in new[] { (0.0f, 1.2f, 1.0f), (8.0f, 1.0f, 0.7f), (16.0f, 1.0f, 0.45f) })
                {
                    Vector3 On(float s, int side)
                    {
                        int k = m + Mathf.FloorToInt(s / TrackPath.Step);
                        float half = path.HalfWidth(m) - 0.5f;
                        return Edge(path, k, side, half, 0.04f).Lerp(Edge(path, k + 1, side, half, 0.04f), s / TrackPath.Step % 1.0f);
                    }

                    Strip(glow, On(on, -1), On(on, 1), On(on + deep, 1), On(on + deep, -1), hot * share);
                }

                // Caps on the cut ends of the kerbs, both sides of the hole.
                foreach (int k in new[] { l, m })
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float half = path.HalfWidth(k);
                        Strip(solid, Edge(path, k, side, half, -0.05f), Edge(path, k, side, half + 0.6f, -0.05f), Edge(path, k, side, half + 0.6f, KerbHeight), Edge(path, k, side, half, KerbHeight), dark);
                        Strip(glow, Edge(path, k, side, half, KerbHeight), Edge(path, k, side, half + 0.6f, KerbHeight), Edge(path, k, side, half + 0.6f, KerbHeight + 0.32f), Edge(path, k, side, half, KerbHeight + 0.32f), hot);
                    }
                }

                city.AddChild(new MeshInstance3D { Name = "JumpEnds", Mesh = solid.Commit(), MaterialOverride = Neon(1.0f), CastShadow = Off });
                city.AddChild(new MeshInstance3D { Name = "JumpLights", Mesh = glow.Commit(), MaterialOverride = Neon(1.75f), CastShadow = Off });
            }
        }

        // ---- The city ----------------------------------------------------

        private static void BuildSkyline(Node3D city, TrackPath path, TrackPath[] roads, List<Block> blocks, List<ShopRow> shops)
        {
            var random = new Random(4021);
            float Rand(float a, float b) => a + (b - a) * (float)random.NextDouble();

            // Points towers must keep away from: the road itself, and the lines of
            // sight across the inside of each corner, so you can see where it goes.
            var road = new List<(Vector3 p, float half)>();
            var sight = new List<Vector3>();
            foreach (TrackPath other in roads)
            {
                for (int i = 0; i < other.Count; i += 4)
                {
                    road.Add((other.Points[i], other.HalfWidth(i)));
                }
            }

            Vector2 min = new Vector2(1e9f, 1e9f), max = -min;
            for (int i = 0; i < path.Count; i += 4)
            {
                Vector3 p = path.Points[i];
                min = min.Min(new Vector2(p.X, p.Z));
                max = max.Max(new Vector2(p.X, p.Z));
                // Nothing tall beside an open edge either, so the drop shows.
                for (int side = -1; side <= 1; side += 2)
                {
                    if ((side < 0 ? path.LeftWalls[i] : path.RightWalls[i]) == 0.0f)
                    {
                        for (float outward = 30.0f; outward <= 170.0f; outward += 20.0f)
                        {
                            sight.Add(p + Flat(path.Rights[i]) * side * outward);
                        }
                    }
                }

                foreach (int ahead in new[] { 50, 90 })
                {
                    Vector3 q = path.Point(i + ahead);
                    for (float f = 0.2f; f < 0.9f; f += 0.15f)
                    {
                        sight.Add(p.Lerp(q, f));
                    }
                }
            }

            var towers = new List<Transform3D>();
            var towerColors = new List<Color>();
            var trims = new List<Transform3D>();
            var trimColors = new List<Color>();
            var neon = new[]
            {
                new Color(1.0f, 0.12f, 0.55f), new Color(0.15f, 0.75f, 1.0f), new Color(0.55f, 0.25f, 1.0f),
                new Color(0.1f, 1.0f, 0.65f), new Color(0.25f, 0.4f, 1.0f),
            };

            const float block = 58.0f, margin = 480.0f;
            for (float x = min.X - margin; x < max.X + margin; x += block)
            {
                for (float z = min.Y - margin; z < max.Y + margin; z += block)
                {
                    var c = new Vector2(x + Rand(-5, 5), z + Rand(-5, 5));
                    float sx = Rand(24, 40), sz = Rand(24, 40);
                    float reach = Mathf.Max(sx, sz) * 0.62f;
                    bool taken = false;
                    foreach (Block b in blocks)
                    {
                        taken |= b.DistanceTo(c) < reach + 3.0f;
                    }

                    if (taken)
                    {
                        continue; // a set piece stands here
                    }

                    // Stay under every road that passes close by, not just the nearest.
                    float edge = float.MaxValue, cap = float.MaxValue;
                    foreach (var q in road)
                    {
                        float d = new Vector2(q.p.X - c.X, q.p.Z - c.Y).Length() - reach - q.half;
                        edge = Mathf.Min(edge, d);
                        if (d < 9.0f) cap = Mathf.Min(cap, q.p.Y - 12.0f);
                    }

                    foreach (Vector3 p in sight)
                    {
                        if (new Vector2(p.X - c.X, p.Z - c.Y).Length() < reach + 9.0f) cap = Mathf.Min(cap, p.Y - 10.0f);
                    }

                    float height;
                    if (cap < float.MaxValue)
                    {
                        if (cap < 6.0f)
                        {
                            continue; // the road is down at street level here
                        }

                        height = Mathf.Min(Rand(0, 1) < 0.5f ? Rand(16, 40) : Rand(40, 95), cap); // rooftops below the road
                    }
                    else
                    {
                        float tall = Mathf.Pow(Rand(0, 1), 2.2f);
                        height = 62.0f + 170.0f * tall * Mathf.Clamp(0.45f + edge / 260.0f, 0.0f, 1.0f) + Rand(0, 22);
                    }

                    AddTower(towers, towerColors, c, sx, sz, height, Rand(0, 1), Rand(0, 1));
                    bool high = height > 60.0f && cap == float.MaxValue;
                    if (high && Rand(0, 1) < 0.35f)
                    {
                        // A slimmer upper block, for a less boxy outline.
                        float extra = Rand(18, 60);
                        AddTower(towers, towerColors, c, sx * 0.6f, sz * 0.6f, height + extra, Rand(0, 1), Rand(0, 1));
                    }

                    if (high && Rand(0, 1) < 0.42f)
                    {
                        // Neon: a lit roof line, or a tall strip down one corner. Never
                        // amber or red, which mean something on the road.
                        Color color = neon[random.Next(neon.Length)];
                        if (Rand(0, 1) < 0.5f)
                        {
                            foreach (int s in new[] { -1, 1 })
                            {
                                trims.Add(Box(new Vector3(c.X, height, c.Y + s * sz * 0.5f), new Vector3(sx + 0.8f, 0.8f, 0.8f)));
                                trims.Add(Box(new Vector3(c.X + s * sx * 0.5f, height, c.Y), new Vector3(0.8f, 0.8f, sz + 0.8f)));
                                trimColors.Add(color); trimColors.Add(color);
                            }
                        }
                        else
                        {
                            float length = height * Rand(0.3f, 0.6f);
                            float px = c.X + (random.Next(2) * 2 - 1) * sx * 0.5f, pz = c.Y + (random.Next(2) * 2 - 1) * sz * 0.5f;
                            trims.Add(Box(new Vector3(px, height - length * 0.5f, pz), new Vector3(1.1f, length, 1.1f)));
                            trimColors.Add(color);
                        }
                    }
                }
            }

            // A ring of big, plain towers further out closes the horizon.
            Vector2 middle = (min + max) * 0.5f;
            for (int k = 0; k < 130; k++)
            {
                float angle = Mathf.Tau * k / 130.0f + Rand(-0.02f, 0.02f);
                float distance = Rand(1250, 1750);
                var c = middle + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                AddTower(towers, towerColors, c, Rand(50, 90), Rand(50, 90), Rand(110, 380), Rand(0, 1), Rand(0, 1));
            }

            AddBoxes(city, "Towers", towers, towerColors, TowerMaterial());
            AddBoxes(city, "Neon", trims, trimColors, Neon(1.3f));
            AddSkySigns(city, path, random);
            AddDetail(city, path, roads, blocks, shops, towers, min - new Vector2(margin, margin), max + new Vector2(margin, margin));

            // Street level: dark blocks with lit streets on the same grid as the towers.
            var ground = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, shadows_disabled;
" + Daylight + @"
varying vec3 world;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
    vec2 g = abs(fract(world.xz / 58.0) - 0.5) * 58.0;
    float aa = clamp(fwidth(world.x) + fwidth(world.z), 0.01, 40.0);
    float street = smoothstep(9.0 + aa, 9.0 - aa * 0.2, min(g.x, g.y));
    ALBEDO = mix(vec3(0.004, 0.005, 0.011), vec3(0.10, 0.035, 0.060), street * 0.8) + by_day(mix(vec3(0.20, 0.21, 0.22), vec3(0.10, 0.10, 0.11), street), vec3(0.0, 1.0, 0.0));
}" } };
            city.AddChild(new MeshInstance3D
            {
                Name = "Streets",
                Mesh = new PlaneMesh { Size = new Vector2(5000, 5000) },
                Position = new Vector3(middle.X, 0.05f, middle.Y),
                MaterialOverride = ground,
                CastShadow = Off,
            });
        }

        private static void AddTower(List<Transform3D> towers, List<Color> colors, Vector2 c, float sx, float sz, float height, float seed, float hue)
        {
            towers.Add(Box(new Vector3(c.X, height * 0.5f, c.Y), new Vector3(sx, height, sz)));
            colors.Add(new Color(seed, hue, 0.0f));
        }

        /// <summary>Made-up shop and city names hung high beside the fast stretches.</summary>
        private static void AddSkySigns(Node3D city, TrackPath path, Random random)
        {
            string[] names = { "NIGHTLINE", "ORBIT TEA", "KITE NOODLES", "LUMA HOTEL", "9TH CLOUD", "TIDEWIRE" };
            var colors = new[] { new Color(1.0f, 0.25f, 0.65f), new Color(0.3f, 0.85f, 1.0f), new Color(0.7f, 0.45f, 1.0f), new Color(0.3f, 1.0f, 0.75f) };
            for (int n = 0; n < names.Length; n++)
            {
                int i = path.Wrap(70 + n * path.Count / names.Length);
                foreach (CityFeature f in path.Features)
                {
                    if (f.Kind != CityFeatureKind.FoodCourt && i > f.From - 25 && i < f.To + 10) i = path.Wrap(f.To + 12); // clear of the buildings on the road
                }

                int side = 1;
                foreach (TrackCorner c in path.Corners)
                {
                    if (i > c.From - 90 && i < c.To) side = -c.Direction; // outside of the corner
                }

                // Turned toward the traffic, floating clear of the barrier.
                Vector3 back = -Flat(path.Tangents[i]);
                Vector3 facing = (back - Flat(path.Rights[i]) * side * 0.6f).Normalized();
                Vector3 position = path.Points[i] + Flat(path.Rights[i]) * side * (path.HalfWidth(i) + 16.0f) + Vector3.Up * 15.0f;
                Vector3 x = Vector3.Up.Cross(facing).Normalized();
                city.AddChild(new Label3D
                {
                    Text = names[n],
                    FontSize = 300,
                    PixelSize = 0.014f,
                    OutlineSize = 0,
                    Shaded = false,
                    Modulate = colors[n % colors.Length],
                    Transform = new Transform3D(new Basis(x, Vector3.Up, facing), position),
                });
            }
        }

        private static ShaderMaterial TowerMaterial()
        {
            // Lit windows worked out from position, so there are no textures. Far
            // away, where windows would shimmer, they fade to their average glow.
            return new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, shadows_disabled;
uniform vec4 portal_at[2];   // openings where a road goes through: position, half width
uniform vec4 portal_way[2];  // direction of the road there, height
uniform float round_radius = 0.0; // above 0: a round tower
" + Daylight + @"
varying vec3 local;
varying vec3 face;
varying vec3 world;
varying vec2 seed;
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
void vertex() {
    vec3 size = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
    local = (VERTEX + 0.5) * size;
    face = NORMAL;
    seed = COLOR.rg;
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}
void fragment() {
    for (int k = 0; k < 2; k++) {
        if (portal_at[k].w > 0.0) {
            vec3 d = world - portal_at[k].xyz;
            vec3 way = portal_way[k].xyz;
            float across = abs(d.x * way.z - d.z * way.x);
            if (across < portal_at[k].w && d.y > -2.0 && d.y < portal_way[k].w && abs(dot(d, way)) < 22.0) discard;
        }
    }
    vec3 base = mix(vec3(0.006, 0.008, 0.022), vec3(0.016, 0.008, 0.028), seed.y);
    if (abs(face.y) > 0.5) {
        ALBEDO = base * 0.7 + by_day(vec3(0.24), vec3(0.0, 1.0, 0.0));
    } else {
        float along = round_radius > 0.0 ? atan(local.x - round_radius, local.z - round_radius) * round_radius : (abs(face.x) > 0.5 ? local.z : local.x);
        vec2 cell = vec2(along / 2.3, local.y / 3.3);
        vec2 id = floor(cell);
        vec2 f = fract(cell);
        float h = hash(id + floor(seed * 971.0) + (round_radius > 0.0 ? 0.0 : abs(face.x) * 37.0));
        float row = hash(vec2(id.y, floor(seed.x * 613.0)));
        float share = 0.10 + 0.26 * seed.x;
        float lit = step(1.0 - share, h) + step(0.93, row) * 0.6;
        float window = step(0.18, f.x) * step(f.x, 0.82) * step(0.25, f.y) * step(f.y, 0.75);
        vec3 warm = vec3(1.0, 0.72, 0.42);
        vec3 cool = vec3(0.45, 0.75, 1.0);
        vec3 pink = vec3(1.0, 0.42, 0.80);
        vec3 tone = seed.y < 0.45 ? cool : (seed.y < 0.8 ? warm : pink);
        float blur = clamp(max(fwidth(cell.x), fwidth(cell.y)) * 1.6 - 0.3, 0.0, 1.0);
        float amount = mix(lit * window * (0.45 + 0.55 * fract(h * 57.0)), share * 0.22, blur);
        // Brighter toward street level, as if lit from below.
        vec3 spill = vec3(0.055, 0.016, 0.060) * exp(-local.y / 34.0);
        vec3 stone = mix(vec3(0.30, 0.32, 0.36), vec3(0.42, 0.36, 0.33), seed.y);
        ALBEDO = base + (tone * amount * 1.0 + spill) * (1.0 - 0.8 * daytime()) + by_day(mix(stone, vec3(0.07, 0.10, 0.14), mix(window, 0.4, blur)), normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz));
    }
}" } };
        }

        // ---- Helpers -----------------------------------------------------

        /// <summary>True where an alternate route is still entirely on the main road, so it has no surface of its own.</summary>
        private static bool Trimmed(TrackPath path, int i)
        {
            int j = path.Wrap(i + 1);
            return path.LeftEdge[i] + path.HalfWidth(i) < 0.05f && path.LeftEdge[j] + path.HalfWidth(j) < 0.05f;
        }

        private const GeometryInstance3D.ShadowCastingSetting Off = GeometryInstance3D.ShadowCastingSetting.Off;

        private static Vector3 Edge(TrackPath path, int i, int side, float out_, float up)
        {
            return path.Points[i] + path.Rights[i] * side * out_ + path.Ups[i] * up;
        }

        private static Vector3 Flat(Vector3 v) { return new Vector3(v.X, 0.0f, v.Z).Normalized(); }

        private static Transform3D Box(Vector3 centre, Vector3 size)
        {
            return new Transform3D(Basis.Identity.Scaled(size), centre);
        }

        private static SurfaceTool Begin()
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            return st;
        }

        private static void Strip(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            foreach (Vector3 p in new[] { a, b, c, a, c, d })
            {
                st.SetColor(color);
                st.AddVertex(p);
            }
        }

        /// <summary>A see-through strip from a0-a1 to b0-b1. The shares scale how strong it is at the 0 end and the 1 end.</summary>
        private static void Fade(SurfaceTool st, Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1, Color bottom, Color top, float share0 = 1.0f, float share1 = 1.0f)
        {
            Color low0 = new Color(bottom, bottom.A * share0), low1 = new Color(bottom, bottom.A * share1);
            Color top0 = new Color(top, top.A * share0), top1 = new Color(top, top.A * share1);
            st.SetColor(low0); st.AddVertex(a0);
            st.SetColor(top0); st.AddVertex(b0);
            st.SetColor(top1); st.AddVertex(b1);
            st.SetColor(low0); st.AddVertex(a0);
            st.SetColor(top1); st.AddVertex(b1);
            st.SetColor(low1); st.AddVertex(a1);
        }

        /// <summary>Unshaded, coloured per vertex or per instance; energy above 1 feeds the glow.</summary>
        private static StandardMaterial3D Neon(float energy)
        {
            return new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                VertexColorUseAsAlbedo = true,
                VertexColorIsSrgb = true,
                AlbedoColor = new Color(energy, energy, energy),
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            };
        }

        private static void AddBoxes(Node3D parent, string name, List<Transform3D> transforms, List<Color> colors, Material material, [CallerMemberName] string by = "", [CallerFilePath] string file = "")
        {
            AddMulti(parent, name, new BoxMesh { Size = Vector3.One }, transforms, colors, material, by, file);
        }

        private static void AddMulti(Node3D parent, string name, Mesh mesh, List<Transform3D> transforms, List<Color> colors, Material material, [CallerMemberName] string by = "", [CallerFilePath] string file = "")
        {
            var multi = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true,
                Mesh = mesh,
                InstanceCount = transforms.Count,
            };
            for (int i = 0; i < transforms.Count; i++)
            {
                multi.SetInstanceTransform(i, transforms[i]);
                multi.SetInstanceColor(i, colors[i]);
            }

            var node = new MultiMeshInstance3D { Name = name, Multimesh = multi, MaterialOverride = material, CastShadow = Off };
            parent.AddChild(node);
            SceneryNotes.Add(node, name, transforms.ToArray(), new[] { SceneryNotes.Number(file, by) });
        }
    }
}
