using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// What the mountain's buildings are put together from: windows set into their walls, round logs, balconies,
    /// chimneys, and roofs under a thick blanket of snow with icicles. Every part has a full and a simple version.
    /// Walls stand on z = 0 facing +z; use Face to put them on a side of a house.
    /// </summary>
    internal static class AlpineParts
    {
        internal static readonly Color Honey = new Color(0.74f, 0.50f, 0.30f), Brown = new Color(0.60f, 0.40f, 0.26f), Old = new Color(0.47f, 0.34f, 0.27f);
        internal static readonly Color Cut = SmoothShape.Of(0.80f, 0.60f, 0.38f, SmoothShape.Paint), Cream = SmoothShape.Of(0.93f, 0.89f, 0.80f, SmoothShape.Plaster), White = SmoothShape.Of(0.90f, 0.90f, 0.88f, SmoothShape.Paint);
        internal static readonly Color Rock = SmoothShape.Of(0.62f, 0.60f, 0.60f, SmoothShape.Stone), Snow = SmoothShape.Of(1, 1, 1, SmoothShape.Snow), Iron = SmoothShape.Of(0.14f, 0.14f, 0.16f, SmoothShape.Metal), Ice = SmoothShape.Of(0.8f, 0.9f, 1.0f, SmoothShape.Ice);
        internal static readonly Color Bulb = SmoothShape.Of(1.0f, 0.74f, 0.38f, SmoothShape.Lamp), Accent = SmoothShape.Of(1, 1, 1, SmoothShape.TintPaint);

        internal static Color Timber(Color c, float shade = 1.0f) => SmoothShape.Of(c.R * shade, c.G * shade, c.B * shade, SmoothShape.Wood);

        /// <summary>Works in the frame of one side of a house `wide` by `deep`: 0 front (+z), 1 right, 2 back, 3 left.</summary>
        internal static void Face(SmoothShape s, int side, float wide, float deep, Action build, Vector3 middle = default)
        {
            Transform3D was = s.At;
            s.At = was * new Transform3D(Basis.Identity, middle) * new Transform3D(new Basis(Vector3.Up, side * Mathf.Pi * 0.5f), Vector3.Zero) * new Transform3D(Basis.Identity, new Vector3(0, 0, (side % 2 == 0 ? deep : wide) * 0.5f));
            build();
            s.At = was;
        }

        internal static void Within(SmoothShape s, Transform3D t, Action build)
        {
            Transform3D was = s.At;
            s.At = was * t;
            build();
            s.At = was;
        }

        // ---- Windows and doors ------------------------------------------------

        /// <summary>The pane, sash, casing and snowy sill for a hole in a wall.</summary>
        internal static void Window(SmoothShape s, SmoothShape.Hole h, float recess, float room, Color frame, bool shutters, float lit = 0.86f, bool fine = true)
        {
            float x = h.X, w = h.Wide, t = h.High, y = h.Y;
            if (!fine)
            {
                s.Pane(x, y, 0.03f, w, t, room, lit);
                if (shutters) for (int side = -1; side <= 1; side += 2) s.Box(new Vector3(x + side * w * 0.78f, y + t * 0.5f, 0.05f), new Vector3(w * 0.48f, t, 0.08f), Accent);
                return;
            }

            s.Pane(x, y, -recess, w, t, room, lit);
            const float bar = 0.07f;
            float z = -recess + 0.03f;
            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(new Vector3(x + side * (w - bar) * 0.5f, y + t * 0.5f, z), new Vector3(bar, t, 0.07f), White);
                s.Box(new Vector3(x + side * (w * 0.5f + 0.07f), y + t * 0.5f, 0.02f), new Vector3(0.14f, t + 0.04f, 0.10f), frame);
            }

            s.Box(new Vector3(x, y + bar * 0.5f, z), new Vector3(w - bar * 2.0f, bar, 0.07f), White);
            s.Box(new Vector3(x, y + t - bar * 0.5f, z), new Vector3(w - bar * 2.0f, bar, 0.07f), White);
            s.Box(new Vector3(x, y + t * 0.5f, z), new Vector3(0.05f, t - bar * 2.0f, 0.05f), White);
            s.Box(new Vector3(x, y + t * 0.64f, z), new Vector3(w - bar * 2.0f, 0.045f, 0.045f), White);
            s.Box(new Vector3(x, y + t + 0.09f, 0.04f), new Vector3(w + 0.44f, 0.18f, 0.16f), frame, 0.02f);
            s.Box(new Vector3(x, y - 0.06f, 0.09f), new Vector3(w + 0.36f, 0.12f, 0.30f), frame);
            // Snow heaped on the sill.
            s.Ball(new Vector3(x, y - 0.01f, 0.09f), new Vector3(w + 0.26f, 0.26f, 0.30f), 8, 2, Snow, 0.0f, 1.0f);
            if (!shutters) return;
            for (int side = -1; side <= 1; side += 2)
            {
                float half = w * 0.25f, at = x + side * (w * 0.5f + 0.16f + half);
                s.Box(new Vector3(at, y + t * 0.5f, 0.05f), new Vector3(half * 2.0f, t, 0.05f), Accent);
                foreach (float up in new[] { 0.16f, 0.84f }) s.Box(new Vector3(at, y + t * up, 0.085f), new Vector3(half * 2.0f - 0.06f, 0.10f, 0.03f), Accent);
                s.Bar(new Vector3(at - half * 0.7f * side, y + t * 0.20f, 0.085f), new Vector3(at + half * 0.7f * side, y + t * 0.80f, 0.085f), 0.03f, 0.09f, Accent);
            }
        }

        /// <summary>A plank door with a small window, a step and a lantern beside it.</summary>
        internal static void Door(SmoothShape s, SmoothShape.Hole h, float recess, Color wood, bool lantern, bool fine = true)
        {
            float x = h.X, y = h.Y, w = h.Wide, t = h.High;
            if (!fine)
            {
                s.Box(new Vector3(x, y + t * 0.5f, 0.0f), new Vector3(w, t, 0.08f), wood);
                if (lantern) s.Box(new Vector3(x + w * 0.5f + 0.45f, y + t * 0.86f, 0.18f), new Vector3(0.20f, 0.30f, 0.20f), Bulb);
                return;
            }

            int boards = Mathf.Max(3, Mathf.RoundToInt(w / 0.22f));
            for (int k = 0; k < boards; k++) s.Box(new Vector3(x + ((k + 0.5f) / boards - 0.5f) * w, y + t * 0.5f, -recess), new Vector3(w / boards - 0.012f, t, 0.07f), wood, 0.012f);
            foreach (float up in new[] { 0.13f, 0.50f }) s.Box(new Vector3(x, y + t * up, -recess + 0.05f), new Vector3(w * 0.92f, 0.14f, 0.04f), wood);
            s.Pane(x, y + t * 0.66f, -recess + 0.06f, w * 0.46f, t * 0.19f, 0.37f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(new Vector3(x + side * (w * 0.5f + 0.09f), y + t * 0.5f, 0.03f), new Vector3(0.18f, t, 0.14f), wood, 0.02f);
                s.Box(new Vector3(x + side * w * 0.25f, y + t * 0.755f, -recess + 0.06f), new Vector3(0.05f, t * 0.22f, 0.05f), wood);
            }

            s.Box(new Vector3(x, y + t + 0.12f, 0.05f), new Vector3(w + 0.56f, 0.24f, 0.20f), wood, 0.03f);
            s.Ball(new Vector3(x + w * 0.36f, y + t * 0.46f, -recess + 0.08f), Vector3.One * 0.09f, 6, 3, Iron);
            if (lantern) WallLantern(s, new Vector3(x + w * 0.5f + 0.48f, y + t * 0.84f, 0.0f));
        }

        internal static void WallLantern(SmoothShape s, Vector3 p)
        {
            s.Bar(p + new Vector3(0, 0.34f, 0), p + new Vector3(0, 0.34f, 0.24f), 0.035f, 0.035f, Iron);
            s.Turned(new[] { (0.02f, 0.36f), (0.16f, 0.22f), (0.15f, 0.20f), (0.0f, 0.20f) }, 6, Iron, p + new Vector3(0, 0, 0.24f));
            s.Turned(new[] { (0.06f, -0.12f), (0.10f, 0.20f) }, 6, Bulb, p + new Vector3(0, 0, 0.24f));
            s.Turned(new[] { (0.0f, -0.17f), (0.08f, -0.15f), (0.08f, -0.12f), (0.0f, -0.12f) }, 6, Iron, p + new Vector3(0, 0, 0.24f));
        }

        /// <summary>A round-topped pane in a wall, with its casing. The wall must leave a square hole `wide` by `high`; this fills its corners.</summary>
        internal static void ArchedWindow(SmoothShape s, float x, float y, float wide, float high, float recess, Color wall, Color frame, float room, bool stained, bool fine = true)
        {
            float r = wide * 0.5f, foot = high - r;
            int parts = fine ? 10 : 6;
            Vector3 Arc(int k, float out_, float z) { float a = Mathf.Pi * k / parts; return new Vector3(x + Mathf.Cos(a) * (r + out_), y + foot + Mathf.Sin(a) * (r + out_), z); }
            Vector2 was = s.Extra;
            s.Extra = new Vector2(wide, high);
            Color pane = SmoothShape.Of(room, 1.0f, stained ? 1.0f : 0.0f, SmoothShape.Window);
            float depth = fine ? -recess : 0.03f;
            Vector2 Uv(Vector3 p) => new Vector2(p.X - x + r, p.Y - y);
            void Glass(Vector3 a, Vector3 b, Vector3 c) => s.Tri(a, b, c, Vector3.Back, Vector3.Back, Vector3.Back, Uv(a), Uv(b), Uv(c), pane);
            Vector3 bl = new Vector3(x - r, y, depth), br = new Vector3(x + r, y, depth), tl = new Vector3(x - r, y + foot, depth), tr = new Vector3(x + r, y + foot, depth), hub = new Vector3(x, y + foot, depth);
            Glass(bl, br, tr); Glass(bl, tr, tl);
            for (int k = 0; k < parts; k++) Glass(hub, Arc(k, 0, depth), Arc(k + 1, 0, depth));
            s.Extra = was;
            if (!fine) return;
            for (int k = 0; k < parts; k++)
            {
                var corner = new Vector3(x + (k < parts / 2 ? r : -r), y + high, 0.0f);
                s.Tri(corner, Arc(k, 0, 0), Arc(k + 1, 0, 0), Vector3.Back, wall);
                if (k == parts / 2 - 1) s.Tri(corner, Arc(k + 1, 0, 0), new Vector3(x, y + high, 0), Vector3.Back, wall);
                s.Quad(Arc(k, 0, 0), Arc(k + 1, 0, 0), Arc(k + 1, 0, -recess), Arc(k, 0, -recess), hub - Arc(k, 0, 0), wall);
                s.Bar(Arc(k, 0.09f, 0.03f), Arc(k + 1, 0.09f, 0.03f), 0.12f, 0.20f, frame);
            }

            for (int side = -1; side <= 1; side += 2) s.Box(new Vector3(x + side * (r + 0.09f), y + foot * 0.5f, 0.03f), new Vector3(0.18f, foot, 0.12f), frame);
            s.Box(new Vector3(x, y - 0.08f, 0.10f), new Vector3(wide + 0.5f, 0.16f, 0.32f), frame);
            s.Ball(new Vector3(x, y, 0.10f), new Vector3(wide + 0.3f, 0.30f, 0.30f), 8, 2, Snow, 0.0f, 1.0f);
            s.Box(new Vector3(x, y + high * 0.5f, -recess + 0.03f), new Vector3(0.06f, high, 0.05f), Iron);
            for (float up = 0.8f; up < high - 0.3f; up += 0.8f) s.Box(new Vector3(x, y + up, -recess + 0.03f), new Vector3(wide * (up > foot ? 0.8f : 1.0f), 0.05f, 0.05f), Iron);
        }

        // ---- Logs -----------------------------------------------------------------

        /// <summary>
        /// A wall of round logs with holes in it. `half` is half its width at a height, so gables work too. The ends
        /// stick out past the corners where `ends` says so.
        /// </summary>
        internal static void Logs(SmoothShape s, Func<float, float> half, float y0, float y1, IReadOnlyList<SmoothShape.Hole> holes, float thick, Color wood, float ends, int seed)
        {
            var random = new RandomNumberGenerator { Seed = (ulong)seed + 31 };
            float r = thick * 0.56f;
            Vector2 was = s.Extra;
            s.Extra = new Vector2(1, 0); // no snow lies on these: the next log is on top
            for (float y = y0 + thick * 0.5f; y < y1; y += thick)
            {
                float reach = half(y + thick * 0.3f);
                if (reach < 0.15f) break;
                Color log = Timber(wood, random.RandfRange(0.82f, 1.12f));
                float at = -reach;
                var cuts = new List<SmoothShape.Hole>();
                foreach (SmoothShape.Hole h in holes) if (y > h.Y - 0.05f && y < h.Y + h.High + 0.05f) cuts.Add(h);
                cuts.Sort((a, b) => a.X.CompareTo(b.X));
                foreach (SmoothShape.Hole h in cuts) { Log(at, h.X - h.Wide * 0.5f); at = h.X + h.Wide * 0.5f; }
                Log(at, reach);
                if (ends <= 0.0f) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    float out_ = ends * random.RandfRange(0.8f, 1.15f);
                    s.Tube(new Vector3(side * (reach + out_), y, 0), new Vector3(side * reach, y, 0), r * 0.97f, r, 7, log, true, Cut, 0.0f, 1.0f, false);
                }

                void Log(float a, float b)
                {
                    if (b - a > 0.02f) s.Tube(new Vector3(a, y, 0), new Vector3(b, y, 0), r, r, 5, log, false, null, -0.25f, 0.25f);
                }
            }

            s.Extra = was;
        }

        // ---- Roofs -------------------------------------------------------------------

        /// <summary>
        /// A pitched roof with its ridge along z from z0 to z1 at height `ridge`, out to `half` on both sides where it
        /// is `eave` high: boards, rafters, carved boards at both ends, and snow lying on it, rounded at every edge.
        /// </summary>
        internal static void Roof(SmoothShape s, float half, float eave, float ridge, float z0, float z1, float deep, Color wood, int seed, bool fine = true, bool lights = false, bool backToo = true)
        {
            var random = new RandomNumberGenerator { Seed = (ulong)seed + 5 };
            float slope = Mathf.Sqrt(half * half + (ridge - eave) * (ridge - eave)), long_ = z1 - z0;
            var over = new Vector3((ridge - eave) / slope, half / slope, 0.0f); // away from the right-hand slope
            Vector3 On(float across, float z) => new Vector3(across * half, Mathf.Lerp(ridge, eave, Mathf.Abs(across)), z);
            Color board = Timber(wood, 0.72f), dark = Timber(wood, 0.5f);
            for (int side = -1; side <= 1; side += 2)
            {
                var up = new Vector3(over.X * side, over.Y, 0);
                Vector3 thick = up * 0.12f;
                s.Quad(On(0, z0), On(0, z1), On(side, z1), On(side, z0), -up, board);
                s.Quad(On(side, z0), On(side, z1), On(side, z1) + thick, On(side, z0) + thick, Vector3.Right * side, board);
                foreach (float z in backToo ? new[] { z0, z1 } : new[] { z1 }) s.Quad(On(0, z), On(side, z), On(side, z) + thick, On(0, z) + thick, Vector3.Back * (z == z1 ? 1 : -1), board);
                if (!fine)
                {
                    foreach (float z in backToo ? new[] { z0, z1 } : new[] { z1 })
                    {
                        float way = z == z1 ? 0.05f : -0.05f;
                        s.Quad(On(0, z + way) + thick, On(side, z + way) + thick, On(side, z + way) - up * 0.02f, On(0, z + way) - up * 0.02f, Vector3.Back * way, Accent);
                        s.Quad(On(0, z + way) - up * 0.02f, On(side, z + way) - up * 0.02f, On(side, z + way) - up * 0.28f, On(0, z + way) - up * 0.28f, Vector3.Back * way, Timber(wood, 0.9f));
                    }

                    continue;
                }

                // Rafters under the overhang, and the carved boards that close both ends.
                int count = Mathf.RoundToInt(long_ / 0.9f);
                for (int k = 0; k <= count; k++)
                {
                    float z = Mathf.Lerp(z0 + 0.25f, z1 - 0.25f, k / (float)count);
                    s.Bar(On(side * 0.62f, z) - up * 0.09f, On(side * 0.995f, z) - up * 0.09f, 0.12f, 0.18f, dark);
                }

                foreach (float z in backToo ? new[] { z0, z1 } : new[] { z1 })
                {
                    float way = z == z1 ? 1.0f : -1.0f;
                    Vector3 a = On(side * 0.0f, z + way * 0.05f) - up * 0.08f, b = On(side * 1.02f, z + way * 0.05f) - up * 0.08f;
                    s.Bar(a, b, 0.09f, 0.40f, Timber(wood, 0.9f));
                    s.Bar(a + new Vector3(0, 0.06f, way * 0.06f), b + new Vector3(0, 0.06f, way * 0.06f), 0.05f, 0.12f, Accent);
                    // A row of teeth along its lower edge.
                    int teeth = Mathf.RoundToInt(slope / 0.42f);
                    for (int k = 1; k < teeth; k++)
                    {
                        Vector3 p = a.Lerp(b, k / (float)teeth) - up * 0.20f;
                        s.Tri(p - (b - a).Normalized() * 0.15f, p + (b - a).Normalized() * 0.15f, p - up * 0.17f, Vector3.Back * way, Timber(wood, 0.9f));
                    }

                    if (!lights) continue;
                    int bulbs = Mathf.RoundToInt(slope / 0.55f);
                    for (int k = 0; k <= bulbs; k++) s.Ball(a.Lerp(b, k / (float)bulbs) - up * (0.38f + 0.08f * (k % 2)) + Vector3.Back * way * 0.10f, new Vector3(0.10f, 0.14f, 0.10f), 5, 2, Bulb);
                }
            }

            if (fine)
            {
                // The big logs that carry it stick out at both ends.
                foreach (float across in new[] { -0.86f, -0.45f, 0.0f, 0.45f, 0.86f })
                {
                    Vector3 p = On(across, 0) - new Vector3(0, 0.30f, 0);
                    foreach (float z in backToo ? new[] { z0, z1 } : new[] { z1 }) s.Tube(new Vector3(p.X, p.Y, z == z1 ? z1 - 1.4f : z0 + 1.4f), new Vector3(p.X, p.Y, z == z1 ? z1 - 0.10f : z0 + 0.10f), 0.17f, 0.16f, 8, Timber(wood), true, Cut);
                }
            }

            // The snow: thick in the middle, rounded off at the edges, and heaped a little unevenly.
            int wide = fine ? 22 : 8, tall = fine ? Mathf.Clamp(Mathf.RoundToInt(long_ / 0.8f), 8, 60) : 3;
            var lumps = new FastNoiseLite { Seed = seed, Frequency = 0.23f };
            float Round(float to) { float f = 1.0f - Mathf.Clamp(to / 0.55f, 0.0f, 1.0f); return Mathf.Sqrt(Mathf.Max(1.0f - f * f, 0.0f)); }
            // Points crowd together near the edges, where it bends.
            float Spread(float f) { float g = f * 2.0f - 1.0f; return Mathf.Sign(g) * (1.0f - Mathf.Pow(1.0f - Mathf.Abs(g), 1.6f)); }
            s.Grid((i, k) =>
            {
                float across = Spread(i / (float)wide), along = (Spread(k / (float)tall) + 1.0f) * 0.5f, z = Mathf.Lerp(z0 - 0.16f, z1 + 0.16f, along);
                float edge = Mathf.Min((1.0f - Mathf.Abs(across)) * slope, Mathf.Min(along, 1.0f - along) * long_);
                float high = deep * Round(edge + 0.012f) * (1.0f + 0.30f * lumps.GetNoise2D(across * slope, z));
                var up = new Vector3(over.X * across * Mathf.Min(1.0f / Mathf.Max(Mathf.Abs(across), 0.001f), 6.0f), over.Y, 0).Normalized(); // leans over gently at the ridge
                Vector3 p = On(across * 1.03f, z) + up * (0.10f + high);
                // It sags over the eaves.
                float sag = Mathf.Clamp(1.0f - (1.0f - Mathf.Abs(across)) * slope / 0.30f, 0.0f, 1.0f);
                return p - Vector3.Up * 0.16f * sag * (0.6f + 0.8f * Mathf.Abs(lumps.GetNoise1D(z * 3.0f)));
            }, wide, tall, Snow, false, p =>
            {
                // Its rim looks outward, not up.
                float a = p.X / half, b = (p.Z - (z0 + z1) * 0.5f) / (long_ * 0.5f + 0.16f);
                return new Vector3(Mathf.Sign(a) * Mathf.Pow(Mathf.Abs(a), 24.0f) * 4.0f, 1.0f, Mathf.Sign(b) * Mathf.Pow(Mathf.Abs(b), 40.0f) * 4.0f);
            });
            if (!fine) return;
            Icicles(s, On(1.02f, z0) + Vector3.Down * 0.10f, On(1.02f, z1) + Vector3.Down * 0.10f, random, 0.85f);
            Icicles(s, On(-1.02f, z0) + Vector3.Down * 0.10f, On(-1.02f, z1) + Vector3.Down * 0.10f, random, 0.85f);
        }

        /// <summary>Icicles of all lengths from a to b, in groups.</summary>
        internal static void Icicles(SmoothShape s, Vector3 a, Vector3 b, RandomNumberGenerator random, float longest)
        {
            float length = a.DistanceTo(b), at = random.RandfRange(0.1f, 0.5f);
            while (at < length)
            {
                float group = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(at * 0.9f + a.X)), size = longest * group * random.RandfRange(0.25f, 1.0f);
                Vector3 p = a.Lerp(b, at / length) + Vector3.Up * 0.04f;
                s.Tube(p, p + new Vector3(random.RandfRange(-0.02f, 0.02f), -size, 0), 0.030f + size * 0.05f, 0.002f, 4, Ice);
                at += random.RandfRange(0.10f, 0.42f) + (random.Randf() < 0.12f ? 0.9f : 0.0f);
            }
        }

        internal static void Chimney(SmoothShape s, Vector3 foot, float wide, float high, bool fine = true)
        {
            s.Box(foot + Vector3.Up * high * 0.5f, new Vector3(wide, high, wide), Rock);
            if (fine)
            {
                s.Box(foot + Vector3.Up * (high + 0.06f), new Vector3(wide + 0.26f, 0.16f, wide + 0.26f), Rock, 0.03f);
                for (int k = -1; k <= 1; k += 2) s.Turned(new[] { (0.17f, 0.0f), (0.14f, 0.42f), (0.17f, 0.46f), (0.10f, 0.46f), (0.09f, 0.2f) }, 8, SmoothShape.Of(0.52f, 0.26f, 0.18f, SmoothShape.Paint), foot + new Vector3(k * wide * 0.22f, high + 0.12f, 0));
            }

            s.Ball(foot + Vector3.Up * (high + 0.10f), new Vector3(wide + 0.34f, 0.62f, wide + 0.34f), fine ? 12 : 6, fine ? 4 : 2, Snow, 0.0f, 1.0f);
        }

        // ---- Balconies ---------------------------------------------------------------

        /// <summary>A timber balcony on a wall: floor, brackets, turned rails, and snow on the handrail (which lies there by itself).</summary>
        internal static void Balcony(SmoothShape s, float x0, float x1, float y, float deep, Color wood, bool fine = true, float high = 0.95f)
        {
            float wide = x1 - x0, x = (x0 + x1) * 0.5f;
            Color dark = Timber(wood, 0.62f), rail = Timber(wood, 0.95f);
            s.Box(new Vector3(x, y - 0.08f, deep * 0.5f), new Vector3(wide, 0.16f, deep), dark);
            if (!fine)
            {
                s.Box(new Vector3(x, y + high * 0.5f, deep - 0.06f), new Vector3(wide, high, 0.10f), Timber(wood, 0.75f));
                return;
            }

            s.Box(new Vector3(x, y - 0.10f, deep), new Vector3(wide + 0.1f, 0.30f, 0.09f), rail, 0.02f);
            s.Box(new Vector3(x, y + high, deep - 0.06f), new Vector3(wide + 0.14f, 0.10f, 0.20f), rail, 0.02f);
            s.Box(new Vector3(x, y + 0.14f, deep - 0.06f), new Vector3(wide, 0.08f, 0.09f), rail);
            int posts = Mathf.Max(1, Mathf.RoundToInt(wide / 2.6f)), bars = Mathf.RoundToInt(wide / 0.26f);
            for (int k = 0; k <= posts; k++)
            {
                float at = Mathf.Lerp(x0 + 0.08f, x1 - 0.08f, k / (float)posts);
                s.Box(new Vector3(at, y + high * 0.5f, deep - 0.06f), new Vector3(0.15f, high, 0.15f), rail, 0.02f);
                s.Bar(new Vector3(at, y - 0.20f, deep - 0.15f), new Vector3(at, y - 1.05f, 0.06f), 0.15f, 0.17f, dark); // bracket
                s.Box(new Vector3(at, y - 0.62f, 0.07f), new Vector3(0.15f, 1.0f, 0.12f), dark);
                // Snow lying along the rail between the posts, heaped in the middle.
                if (k < posts) s.Ball(new Vector3(at + wide / posts * 0.5f, y + high + 0.03f, deep - 0.06f), new Vector3(wide / posts * 0.96f, 0.30f, 0.26f), 10, 2, Snow, 0.0f, 1.0f);
            }

            for (int k = 1; k < bars; k++)
            {
                float at = Mathf.Lerp(x0, x1, k / (float)bars);
                s.Turned(new[] { (0.035f, 0.18f), (0.060f, 0.38f), (0.032f, 0.55f), (0.045f, high - 0.04f) }, 4, rail, new Vector3(at, y, deep - 0.06f));
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float at = side < 0 ? x0 + 0.06f : x1 - 0.06f;
                s.Box(new Vector3(at, y + high, deep * 0.5f), new Vector3(0.12f, 0.09f, deep), rail);
                for (float z = 0.22f; z < deep - 0.2f; z += 0.26f) s.Turned(new[] { (0.035f, 0.0f), (0.060f, 0.38f), (0.032f, 0.55f), (0.045f, high - 0.04f) }, 4, rail, new Vector3(at, y, z));
            }
        }

        // ---- Round the house ------------------------------------------------------------

        /// <summary>Split logs stacked against a wall under a little roof of snow.</summary>
        internal static void WoodPile(SmoothShape s, float x, float y, float wide, float high, int seed)
        {
            var random = new RandomNumberGenerator { Seed = (ulong)seed };
            const float r = 0.13f;
            for (int row = 0; row < high / (r * 1.75f); row++)
            {
                for (float at = -wide * 0.5f + (row % 2) * r; at < wide * 0.5f; at += r * 2.02f)
                {
                    float size = r * random.RandfRange(0.82f, 1.05f), z = random.RandfRange(0.58f, 0.70f);
                    var p = new Vector3(x + at, y + r + row * r * 1.75f, 0.0f);
                    s.Tube(p + Vector3.Back * z, p + Vector3.Back * (z - 0.35f), size, size, 6, Timber(Honey, random.RandfRange(0.55f, 0.8f)), true, SmoothShape.Of(0.74f * random.RandfRange(0.8f, 1.1f), 0.54f, 0.34f, SmoothShape.Paint), 0.0f, 1.0f, false);
                }
            }

            s.Ball(new Vector3(x, y + high, 0.33f), new Vector3(wide + 0.5f, 0.55f, 0.95f), 12, 3, Snow, 0.0f, 1.0f);
        }

        /// <summary>Two pairs of skis and their poles leaning on a wall.</summary>
        internal static void Skis(SmoothShape s, float x, float y)
        {
            Color[] colors = { SmoothShape.Of(0.85f, 0.16f, 0.14f, SmoothShape.Paint), SmoothShape.Of(0.12f, 0.42f, 0.85f, SmoothShape.Paint) };
            for (int k = 0; k < 4; k++)
            {
                float at = x + k * 0.17f + k / 2 * 0.22f;
                s.Bar(new Vector3(at, y, 0.42f), new Vector3(at, y + 1.55f, 0.10f), 0.09f, 0.025f, colors[k / 2]);
                s.Bar(new Vector3(at, y + 1.55f, 0.10f), new Vector3(at, y + 1.74f, 0.13f), 0.07f, 0.02f, colors[k / 2]);
                s.Tube(new Vector3(at + 0.07f, y, 0.52f), new Vector3(at + 0.05f, y + 1.15f, 0.08f), 0.012f, 0.012f, 4, Iron);
            }
        }
    }
}
