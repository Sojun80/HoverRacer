using Godot;
using System;

namespace HoverRacer
{
    /// <summary>
    /// What the road and its edges are made of when DETAIL is above PLAIN.
    /// Nothing here changes a shape or anything you can hit: the same meshes
    /// carry a few extra numbers per corner, and DetailSet swaps the plain
    /// material for a shader that reads them.
    ///
    /// All the textures are made in code, once, the first time a track needs
    /// them. Joints and lines are drawn by formula and averaged over the size
    /// of the pixel, so they fade out with distance instead of flickering.
    /// Nothing with much contrast repeats along the road in less than 4 m: at
    /// 270 km/h and 60 frames a second the car covers 1.25 m a frame, and
    /// anything shorter seems to stand still or run backward.
    /// </summary>
    public static class RoadSurface
    {
        // What a stretch of road is laid with.
        public const int Tarmac = 0, Bridge = 1, Town = 2, Beach = 3, Tunnel = 4, Hall = 5, Seabed = 6; // the coast
        public const int Deck = 0, Arcade = 1, Garage = 2;                                  // the night city

        // ---- The road mesh ----------------------------------------------

        public static SurfaceTool Begin()
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            st.SetCustomFormat(0, SurfaceTool.CustomFormat.RgbaFloat);
            for (int k = 1; k < 4; k++) st.SetCustomFormat(k, SurfaceTool.CustomFormat.Rgba8Unorm);
            return st;
        }

        /// <summary>
        /// One piece of road from sample i to j, 2 m long unless told otherwise. The UVs are the ones the plain
        /// texture uses. On top of those each corner carries: metres right of the
        /// centre line, metres along, half the road's width and its left edge
        /// (CUSTOM0), the light of the left and right edges (CUSTOM1 and 2, alpha 0
        /// where the other route joins) and what the road is laid with (CUSTOM3).
        /// `vStart` is where the plain texture starts, if not at `along`.
        /// </summary>
        public static void Quad(SurfaceTool st, TrackPath main, TrackPath path, int i, int j, Vector3 l0, Vector3 r0, Vector3 r1, Vector3 l1, float along, float u0, float u1, float length = TrackPath.Step, float vStart = -1.0f)
        {
            float v0 = (vStart < 0.0f ? along : vStart) / 8.0f, v1 = v0 + length / 8.0f;
            var none = new Color(0, 0, 0, 0);
            Color left0 = none, left1 = none, right0 = none, right1 = none;
            if (main.NightCity)
            {
                left0 = CityScenery.EdgeLightNear(main, path, i, 0, -1); left1 = CityScenery.EdgeLightNear(main, path, i, 1, -1);
                right0 = CityScenery.EdgeLightNear(main, path, i, 0, 1); right1 = CityScenery.EdgeLightNear(main, path, i, 1, 1);
            }

            var laid = new Color((main.NightCity ? CityScenery.LaidWith(path, i) : (main.Coast ? CoastScenery.LaidWith(path, i) : (main.Forest ? ForestScenery.LaidWith(main, path, i) : 0))) / 255.0f, 0, 0, 0);
            void Corner(Vector3 p, int k, float u, float v, bool far, bool onLeft)
            {
                st.SetNormal(path.Ups[k]);
                st.SetUV(new Vector2(u, v));
                if (main.Snow)
                {
                    // The marks run on where two roads join, and the snow lies at the outer edges only: the metres to those are in CUSTOM1 and 2.
                    RoadJoin.Spot spot = RoadJoin.At(main, path, k, onLeft, along + (far ? length : 0.0f));
                    st.SetCustom(0, new Color(spot.Across, spot.Along, spot.Half, path.LeftEdge[k]));
                    st.SetCustom(1, new Color(spot.ToLeft / 64.0f, 0, 0, 0));
                    st.SetCustom(2, new Color(spot.ToRight / 64.0f, 0, 0, 0));
                }
                else
                {
                    st.SetCustom(0, new Color(onLeft ? -path.LeftEdge[k] : path.HalfWidth(k), along + (far ? length : 0.0f), path.HalfWidth(k), path.LeftEdge[k]));
                    st.SetCustom(1, far ? left1 : left0);
                    st.SetCustom(2, far ? right1 : right0);
                }

                st.SetCustom(3, laid);
                st.AddVertex(p);
            }

            // Wound so the top is the front: the back of a triangle is lit from the other side, and the sun never reached it.
            Corner(l0, i, u0, v0, false, true); Corner(r1, j, 1, v1, true, false); Corner(r0, i, 1, v0, false, false);
            Corner(l0, i, u0, v0, false, true); Corner(l1, j, u1, v1, true, true); Corner(r1, j, 1, v1, true, false);
        }

        // ---- Kerbs and walls --------------------------------------------

        /// <summary>
        /// A flat piece of kerb or lining between two samples: a0-b0 along its foot
        /// and a1-b1 along its top. UV is metres along and metres up from the foot,
        /// UV2 its height. `light` is for shaders that want a second colour.
        /// </summary>
        public static void Panel(SurfaceTool st, Vector3 a0, Vector3 a1, Vector3 b1, Vector3 b0, Color color, float along, float tall, Color light = default)
        {
            Vector3 n = (b1 - a0).Cross(a1 - a0).Normalized();
            void Corner(Vector3 p, float u, float v)
            {
                st.SetNormal(n);
                st.SetColor(color);
                st.SetUV(new Vector2(u, v));
                st.SetUV2(new Vector2(tall, 0.0f));
                st.SetCustom(0, light);
                st.AddVertex(p);
            }

            float end = along + TrackPath.Step;
            Corner(a0, along, 0); Corner(a1, along, tall); Corner(b1, end, tall);
            Corner(a0, along, 0); Corner(b1, end, tall); Corner(b0, end, 0);
        }

        public static SurfaceTool BeginPanels()
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            st.SetCustomFormat(0, SurfaceTool.CustomFormat.Rgba8Unorm);
            return st;
        }

        /// <summary>Adds the mesh with its plain material, and has the set swap in the fine one above PLAIN.</summary>
        public static void Show(DetailSet set, Node3D parent, string name, SurfaceTool st, Material plain, ShaderMaterial fine, bool shadow = false)
        {
            ArrayMesh mesh = st.Commit();
            if (mesh.GetSurfaceCount() == 0) return;
            var node = new MeshInstance3D { Name = name, Mesh = mesh, MaterialOverride = plain, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off };
            parent.AddChild(node);
            set.Swap(node, fine);
        }

        // ---- Shader parts every surface shares --------------------------

        public const string Common = @"
uniform sampler2D grain : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D wear : repeat_enable, filter_linear_mipmap_anisotropic;
uniform float detail = 0.5;
global uniform vec3 unlit; // how bright surfaces that ignore the lights are: 1 by day, dark at night (see DayLight)
// Stripes `wide` across, every `period`, averaged over a pixel w across.
float bars(float x, float w, float period, float wide) {
    float duty = wide / period;
    x /= period;
    w = max(w / period, 0.0001);
    vec2 e = vec2(x + 0.5 * w, x - 0.5 * w);
    vec2 sum = floor(e) * duty + min(fract(e), vec2(duty));
    return clamp((sum.x - sum.y) / w, 0.0, 1.0);
}
// The same, centred on multiples of the period.
float lines(float x, float w, float period, float wide) { return bars(x + 0.5 * wide, w, period, wide); }
// How much of a pixel w across lies between a and b.
float band(float x, float w, float a, float b) {
    w = max(w, 0.0001);
    return clamp((min(x + 0.5 * w, b) - max(x - 0.5 * w, a)) / w, 0.0, 1.0);
}
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
vec3 linear(vec3 c) { return pow(c, vec3(2.2)); }
";

        public static ShaderMaterial Make(string code, params Texture2D[] extra)
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = code } };
            material.SetShaderParameter("grain", Grain);
            material.SetShaderParameter("wear", Wear);
            if (extra.Length > 0) material.SetShaderParameter("setts", extra[0]);
            return material;
        }

        // ---- Textures ---------------------------------------------------

        private static ImageTexture _grain, _wear, _setts;

        /// <summary>Small stones in a binder, 3 m to a side. Red and green: slope. Blue: how light each stone is. Alpha: height.</summary>
        public static ImageTexture Grain => _grain ??= MakeGrain();

        /// <summary>Wear and tear, for 20 to 60 m to a side. Red: soft stains. Green: cracks and tar lines. Blue: fine flaking. Alpha: streaks along the road.</summary>
        public static ImageTexture Wear => _wear ??= MakeWear();

        /// <summary>Square-cut paving stones in rows, 1.6 m to a side. Red and green: slope. Blue: tone. Alpha: 1 on stone, 0 in the joints.</summary>
        public static ImageTexture Setts => _setts ??= MakeSetts();

        private static float Hash(int x, int y, int seed)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216.0f;
        }

        /// <summary>Smooth noise that repeats after nx by ny cells, so the texture's edges meet.</summary>
        private static float Noise(float x, float y, int nx, int ny, int seed)
        {
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int x0 = Mathf.PosMod(ix, nx), x1 = (x0 + 1) % nx, y0 = Mathf.PosMod(iy, ny), y1 = (y0 + 1) % ny;
            float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed), c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
            return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy;
        }

        /// <summary>Layers of noise; u and v run 0 to 1 over the tile.</summary>
        private static float Layers(float u, float v, int nx, int ny, int layers, int seed)
        {
            float sum = 0, total = 0, tall = 1;
            for (int k = 0; k < layers; k++)
            {
                sum += Noise(u * nx, v * ny, nx, ny, seed + k * 17) * tall;
                total += tall;
                tall *= 0.55f; nx *= 2; ny *= 2;
            }

            return sum / total;
        }

        private static ImageTexture Finish(byte[] data, int size)
        {
            var img = Image.CreateFromData(size, size, false, Image.Format.Rgba8, data);
            img.GenerateMipmaps();
            return ImageTexture.CreateFromImage(img);
        }

        private static byte Pack(float v) { return (byte)Math.Clamp((int)(v * 255.0f + 0.5f), 0, 255); }

        /// <summary>Writes the slope of a height map into red and green.</summary>
        private static void Slopes(float[] height, byte[] data, int size, float strength)
        {
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = height[y * size + (x + 1) % size] - height[y * size + (x + size - 1) % size];
                    float dy = height[(y + 1) % size * size + x] - height[(y + size - 1) % size * size + x];
                    data[(y * size + x) * 4] = Pack(0.5f + dx * strength);
                    data[(y * size + x) * 4 + 1] = Pack(0.5f + dy * strength);
                }
            }
        }

        private static ImageTexture MakeGrain()
        {
            const int size = 512, cells = 104;
            var height = new float[size * size];
            var data = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // The nearest stone, and how close its neighbour comes.
                    float px = (x + 0.5f) * cells / size, py = (y + 0.5f) * cells / size;
                    int cx = (int)px, cy = (int)py;
                    float first = 9, second = 9, tone = 0;
                    for (int j = -1; j <= 1; j++)
                    {
                        for (int i = -1; i <= 1; i++)
                        {
                            int gx = (cx + i + cells) % cells, gy = (cy + j + cells) % cells;
                            float dx = cx + i + Hash(gx, gy, 1) - px, dy = cy + j + Hash(gx, gy, 2) - py;
                            float d = dx * dx + dy * dy;
                            if (d < first) { second = first; first = d; tone = Hash(gx, gy, 3); }
                            else if (d < second) second = d;
                        }
                    }

                    float gap = Math.Clamp((MathF.Sqrt(second) - MathF.Sqrt(first)) * 2.4f, 0, 1);
                    float fine = Noise(px * 2.5f, py * 2.5f, cells * 5 / 2, cells * 5 / 2, 4);
                    height[y * size + x] = gap * (0.45f + 0.55f * Hash((int)(tone * 9999), 7, 5)) + fine * 0.25f;
                    // Mostly alike, with a few pale and a few dark stones.
                    float light = 0.5f + (tone - 0.5f) * 0.35f + (tone > 0.93f ? 0.30f : 0.0f) - (tone < 0.06f ? 0.22f : 0.0f);
                    data[(y * size + x) * 4 + 2] = Pack(0.36f + (light - 0.36f) * (0.35f + 0.65f * gap) + (fine - 0.5f) * 0.12f);
                    data[(y * size + x) * 4 + 3] = Pack(height[y * size + x] * 0.8f);
                }
            }

            Slopes(height, data, size, 0.55f);
            return Finish(data, size);
        }

        private static ImageTexture MakeWear()
        {
            const int size = 512;
            var data = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                    float stain = Math.Clamp((Layers(u, v, 5, 5, 5, 11) - 0.5f) * 2.1f + 0.5f, 0, 1);
                    // Cracks are the contour line of a wobbly noise, with stretches left out.
                    float bend = (Layers(u, v, 14, 14, 3, 31) - 0.5f) * 0.10f;
                    float line = MathF.Abs(Noise((u + bend) * 5, (v - bend) * 4, 5, 4, 51) - 0.5f);
                    float keep = Math.Clamp((Noise(u * 7, v * 7, 7, 7, 61) - 0.50f) * 6.0f, 0, 1);
                    float crack = Math.Clamp(1.0f - line * 85.0f, 0, 1) * keep;
                    float flake = Math.Clamp((Layers(u, v, 46, 46, 3, 71) - 0.5f) * 2.4f + 0.5f, 0, 1);
                    float streak = Math.Clamp((Layers(u, v, 34, 2, 3, 81) - 0.5f) * 2.0f + 0.5f, 0, 1);
                    int at = (y * size + x) * 4;
                    data[at] = Pack(stain); data[at + 1] = Pack(crack); data[at + 2] = Pack(flake); data[at + 3] = Pack(streak);
                }
            }

            return Finish(data, size);
        }

        private static ImageTexture MakeSetts()
        {
            const int size = 256, rows = 8, across = 6;
            var height = new float[size * size];
            var data = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float v = (y + 0.5f) * rows / size, wobble = (Layers((x + 0.5f) / size, (y + 0.5f) / size, 9, 9, 2, 91) - 0.5f) * 0.12f;
                    int row = (int)v;
                    float u = (x + 0.5f) * across / size + (row % 2) * 0.5f + (Hash(row, 0, 92) - 0.5f) * 0.3f + across;
                    int stone = (int)u % across;
                    float fx = u - MathF.Floor(u) + wobble, fy = v - row + wobble;
                    float edge = MathF.Min(MathF.Min(fx, 1 - fx) * 1.33f, MathF.Min(fy, 1 - fy));
                    float on = Math.Clamp((edge - 0.05f) * 9.0f, 0, 1);
                    height[y * size + x] = MathF.Sqrt(on) * (0.8f + 0.2f * Hash(stone, row, 93)) + 0.1f * Noise(x * 0.25f, y * 0.25f, 64, 64, 94);
                    data[(y * size + x) * 4 + 2] = Pack(0.32f + 0.4f * Hash(stone, row, 95) + 0.12f * (Noise(x * 0.25f, y * 0.25f, 64, 64, 96) - 0.5f));
                    data[(y * size + x) * 4 + 3] = Pack(on);
                }
            }

            Slopes(height, data, size, 0.9f);
            return Finish(data, size);
        }
    }
}
