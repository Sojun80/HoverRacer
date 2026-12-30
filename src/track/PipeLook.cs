using Godot;

namespace HoverRacer
{
    /// <summary>
    /// What a pipe looks like, on any track: steel plates with slots high up that let the sky in and a ring of light every
    /// 32 m. So you always know where you are, a bright amber stripe runs along the bottom, arrows on the walls point down to
    /// it, and the ceiling's lane is blue. Before the end three sets of red bands count down, three, two, one, and the rings
    /// between them turn red. Where the pipe unrolls the lanes run on over it, down to the road.
    /// </summary>
    public static class PipeLook
    {
        private const int Stretch = 60, RibEvery = 8; // samples
        private static readonly Color Rib = new Color(0.30f, 0.33f, 0.37f), Leg = new Color(0.22f, 0.24f, 0.27f);

        /// <summary>Draws every pipe on the track. `ground` gives the height its legs stand on.</summary>
        public static void Build(Node3D root, TrackPath track, System.Func<Vector3, float> ground)
        {
            Material plates = null, paint = null;
            foreach (TrackPath path in track.Branch != null ? new[] { track, track.Branch } : new[] { track })
            {
                for (int from = 0; from < path.Segments; from += Stretch)
                {
                    SurfaceTool wall = CoastKit.Begin(), ribs = CoastKit.Begin();
                    bool any = false;
                    for (int i = from; i < Mathf.Min(from + Stretch, path.Segments); i++)
                    {
                        if (!path.HasPipe(i) && !path.HasPipe(i + 1)) continue;
                        any = true;
                        AddWall(path, i, wall);
                        if (i % RibEvery == 0) AddRib(path, i, ribs, ground);
                    }

                    if (!any) continue;
                    CoastKit.Show(root, "Pipe", wall, plates ??= Plates(), true);
                    CoastKit.Show(root, "PipeRibs", ribs, paint ??= CoastKit.Paint(0.6f), true);
                }
            }
        }

        private static void AddWall(TrackPath path, int i, SurfaceTool st)
        {
            int j = path.Wrap(i + 1);
            TubeSlice a = path.SliceBefore(i), b = path.SliceAfter(j);
            float along = i * TrackPath.Step;
            for (int k = 0; k < TubeSlice.Strips; k++)
            {
                float a0 = a.Cut(k), a1 = a.Cut(k + 1), b0 = b.Cut(k), b1 = b.Cut(k + 1);
                if (a1 - a0 + b1 - b0 < 0.02f) continue;
                void Corner(int s, float across, float at)
                {
                    st.SetNormal(path.TubeUp(s, across));
                    st.SetUV(new Vector2(path.LaneAt(s, across), at));
                    st.SetUV2(new Vector2(path.PipeRadius(s), path.ToPipeEnd(s)));
                    st.AddVertex(path.TubePoint(s, across));
                }

                Corner(i, a0, along); Corner(j, b1, along + TrackPath.Step); Corner(i, a1, along);
                Corner(i, a0, along); Corner(j, b0, along + TrackPath.Step); Corner(j, b1, along + TrackPath.Step);
            }
        }

        /// <summary>A hoop round the outside, on two legs.</summary>
        private static void AddRib(TrackPath path, int i, SurfaceTool st, System.Func<Vector3, float> ground)
        {
            TubeSlice t = path.Tubes[i];
            if (Mathf.Min(t.Left, t.Right) < 0.5f) return;
            for (int side = -1; side <= 1; side += 2)
            {
                const int parts = 10;
                Vector3 last = path.TubePoint(i, side * t.Floor, -0.45f);
                for (int n = 1; n <= parts; n++)
                {
                    Vector3 next = path.TubePoint(i, side * Mathf.Lerp(t.Floor, t.Reach(side), n / (float)parts), -0.45f);
                    ScrapScenery.Beam(st, last, next, 0.7f, Rib);
                    last = next;
                }

                if (t.Curl(side) < 1.2f) continue;
                Vector3 top = path.TubePoint(i, side * (t.Floor + t.Round * 1.1f), -0.6f), foot = top + CoastKit.Flat(path.Rights[i]) * side * 2.0f;
                foot.Y = ground(foot) - 0.5f;
                if (top.Y - foot.Y < 60.0f) ScrapScenery.Beam(st, foot, top, 0.8f, Leg);
            }
        }

        private static ShaderMaterial Plates()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled;
" + RoadSurface.Common + @"
float line_at(float d, float w, float half_width) { return 1.0 - smoothstep(half_width, half_width + w, abs(d)); }
void fragment() {
    float s = UV.x, along = UV.y, round_ = UV2.x, left = UV2.y; // metres from the lowest line, along, the pipe's radius, and metres to where it unrolls
    float lean = abs(s) / round_, top = abs(PI * round_ - abs(s)); // metres from the middle of the ceiling
    vec4 g = texture(grain, UV / 2.5), w = texture(wear, UV / vec2(13.0, 31.0));
    float ws = fwidth(s), wa = fwidth(along), ring_at = mod(along, 32.0);
    float whole = step(0.0, left), warn = whole * (1.0 - smoothstep(330.0, 350.0, left));
    // Slots high up on both sides: sky, and something to tell the way up by. None where it unrolls, that's road.
    float slot = whole * step(1.75, lean) * step(lean, 2.55) * step(0.10, fract(lean / 0.27)) * step(6.0, ring_at) * step(ring_at, 26.0);
    if (slot > 0.5) discard;
    vec2 cell = floor(UV / vec2(4.0, 8.0));
    float band = step(0.5, fract(along / 64.0));
    vec3 c = mix(vec3(0.20, 0.23, 0.27), vec3(0.29, 0.31, 0.34), band) * (0.8 + 0.35 * g.b) * (0.85 + 0.3 * hash(cell)) * mix(0.8, 1.1, w.r);
    c *= mix(vec3(1.15, 1.02, 0.86), vec3(0.72, 0.86, 1.12), smoothstep(0.9, 2.4, lean)); // warm low down, cold overhead
    c *= 1.0 - 0.65 * max(lines(s, ws, 4.0, 0.12), lines(along, wa, 8.0, 0.16));
    vec3 glow = vec3(0.0);
    if (FRONT_FACING) {
        // The bottom lane is dark road with a wide amber stripe down it, the ceiling's is blue.
        float low = 1.0 - smoothstep(4.0 - ws, 4.0 + ws, abs(s)), high = 1.0 - smoothstep(4.0 - ws, 4.0 + ws, top);
        c = mix(c, vec3(0.085, 0.085, 0.095) * (0.7 + 0.6 * g.b), low);
        c = mix(c, vec3(0.045, 0.085, 0.14) * (0.7 + 0.6 * g.b), high);
        vec3 amber = vec3(1.0, 0.55, 0.10), blue = vec3(0.10, 0.60, 1.0), red = vec3(1.0, 0.045, 0.02);
        float dash = bars(along, wa, 16.0, 7.0);
        glow += amber * (1.5 * line_at(s, ws, 0.75) + 0.9 * line_at(abs(s) - 4.0, ws, 0.14));
        glow += blue * (1.2 * line_at(top - 4.0, ws, 0.14) + 1.0 * dash * (1.0 - smoothstep(0.14, 0.14 + ws, top)));
        // Arrows on both walls, three in a row, that point down to the floor.
        float side = abs(ring_at - 16.0), arrow = 0.0;
        for (float k = 0.0; k < 3.0; k += 1.0) arrow = max(arrow, line_at(abs(s) - round_ * (0.85 + 0.27 * k) - side * 0.8, ws + wa, 0.42));
        glow += whole * amber * arrow * step(side, 3.2) * 1.3;
        // A ring of light every 32 m, amber low down and blue overhead. Red near the end.
        vec3 ring = mix(mix(amber, blue, smoothstep(1.0, 2.2, lean)), red, warn);
        float close = 1.0 - smoothstep(0.8, 5.0, abs(mod(along + 16.0, 32.0) - 16.0));
        glow += whole * (ring * lines(along, wa, 32.0, 0.7) * 1.1 + c * ring * close * 1.6);
        // Three red bands all the way round 300 m before the end, two at 200 m, one at 100 m.
        float mark = floor(left / 100.0 + 0.5), into = mark * 100.0 - left;
        float bands = step(0.5, mark) * step(mark, 3.5) * step(-0.01, into) * step(into, mark * 7.0) * step(mod(into, 7.0), 3.5);
        glow += whole * red * bands * 1.1 * (1.0 - line_at(s, ws, 0.75));
        c = mix(c, vec3(0.12, 0.02, 0.01), whole * bands);
        glow += c * 0.22; // never quite dark in there
    }
    ALBEDO = c;
    EMISSION = glow;
    ROUGHNESS = 0.55;
    METALLIC = 0.25;
}");
        }
    }
}
