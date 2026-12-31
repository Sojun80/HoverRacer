using Godot;
using System.Collections.Generic;
using static HoverRacer.AlpineParts;

namespace HoverRacer
{
    /// <summary>
    /// The mountain's buildings, each as a full mesh for close by (`fine`) and a simple one with the same outline and
    /// windows for further off. All face +z with the ground at about y = 0; their walls go on down below it.
    /// </summary>
    internal static class AlpineHouses
    {
        // ---- Chalets --------------------------------------------------------------

        /// <summary>
        /// 0: a wide farmhouse, plaster below and logs above, with a long balcony. 1: a tall narrow one of dark old
        /// timber with two balconies. 2: a log cabin with a porch, firewood and a string of lights.
        /// </summary>
        internal static Mesh Chalet(int kind, bool fine)
        {
            var s = new SmoothShape();
            float room = 0.0f;
            float Next() => room = (room + 0.137f + kind * 0.011f) % 1.0f;
            var (w, d, low, high, half, eave, ridge) = kind switch
            {
                0 => (11.0f, 9.0f, 3.2f, 5.9f, 7.2f, 5.0f, 9.6f),
                1 => (9.0f, 9.0f, 3.2f, 8.6f, 6.0f, 7.4f, 11.6f),
                _ => (9.6f, 7.6f, 0.5f, 3.5f, 6.6f, 2.7f, 7.6f),
            };
            Color wood = kind switch { 0 => Honey, 1 => Old, _ => Brown };
            float GableHalf(float y) => Mathf.Min(w * 0.5f, (ridge - 0.12f - y) / (ridge - eave) * half); // the walls stop under the roof
            var front = new List<SmoothShape.Hole>();
            var back = new List<SmoothShape.Hole>();
            var sides = new List<SmoothShape.Hole>();
            var door = new SmoothShape.Hole(kind == 2 ? 0.0f : 0.0f, 0.55f, 1.15f, 2.15f);

            // Below: plaster on a stone foot, or for the cabin only the foot.
            float foot = kind == 2 ? 0.55f : 1.0f;
            var lowFront = new List<SmoothShape.Hole>();
            var lowSide = new List<SmoothShape.Hole>();
            if (kind != 2)
            {
                lowFront.Add(door);
                foreach (int k in new[] { -1, 1 }) lowFront.Add(new SmoothShape.Hole(k * w * 0.29f, 1.25f, 1.30f, 1.35f));
                foreach (int k in new[] { -1, 1 }) lowSide.Add(new SmoothShape.Hole(k * d * 0.25f, 1.35f, 1.10f, 1.20f));
                for (int side = 0; side < 4; side++)
                {
                    List<SmoothShape.Hole> holes = side == 0 ? lowFront : side == 2 ? lowSide : lowSide;
                    float wide = (side % 2 == 0 ? w : d) * 0.5f;
                    Face(s, side, w, d, () =>
                    {
                        s.Wall(-wide, wide, foot, low + 0.1f, fine ? holes : System.Array.Empty<SmoothShape.Hole>(), 0.28f, Cream);
                        foreach (SmoothShape.Hole h in holes)
                        {
                            if (h == door) Door(s, h, 0.22f, Timber(wood, 0.8f), true, fine);
                            else Window(s, h, 0.22f, Next(), Timber(wood, 0.7f), kind == 0, 0.86f, fine);
                        }
                    });
                }
            }

            // The stone foot, with the door cut out of it, and corner stones.
            for (int side = 0; side < 4; side++)
            {
                float wide = (side % 2 == 0 ? w : d) * 0.5f + 0.12f;
                var cut = new List<SmoothShape.Hole>();
                if (side == 0 && kind != 2 && fine) cut.Add(new SmoothShape.Hole(door.X, door.Y, door.Wide + 0.36f, 1.0f));
                Face(s, side, w + 0.24f, d + 0.24f, () =>
                {
                    s.Wall(-wide, wide, -5.0f, foot, cut, 0.12f, Rock);
                    s.Quad(new Vector3(-wide, foot, 0), new Vector3(wide, foot, 0), new Vector3(wide - 0.12f, foot + 0.05f, -0.13f), new Vector3(-wide + 0.12f, foot + 0.05f, -0.13f), Vector3.Up, Rock);
                });
            }

            // Above: logs, with the gables reaching up under the roof.
            float floor = kind == 2 ? 0.62f : low;
            if (kind == 2)
            {
                front.Add(new SmoothShape.Hole(0.0f, 0.62f, 1.15f, 2.10f));
                foreach (int k in new[] { -1, 1 }) front.Add(new SmoothShape.Hole(k * 3.0f, 1.25f, 1.50f, 1.25f));
                front.Add(new SmoothShape.Hole(0.0f, 4.55f, 1.10f, 1.10f));
                foreach (int k in new[] { -1, 1 }) sides.Add(new SmoothShape.Hole(k * 2.0f, 1.35f, 1.10f, 1.05f));
                back.Add(new SmoothShape.Hole(0.0f, 1.35f, 1.20f, 1.05f));
            }
            else
            {
                int storeys = kind == 1 ? 2 : 1;
                for (int f = 0; f < storeys; f++)
                {
                    float y = low + 0.15f + f * 2.65f;
                    front.Add(new SmoothShape.Hole(0.0f, y, 1.10f, 2.05f));
                    foreach (int k in new[] { -1, 1 })
                    {
                        front.Add(new SmoothShape.Hole(k * w * 0.28f, y + 0.70f, 1.20f, 1.25f));
                        back.Add(new SmoothShape.Hole(k * w * 0.24f, y + 0.70f, 1.05f, 1.15f));
                        sides.Add(new SmoothShape.Hole(k * d * 0.25f, y + 0.70f, 1.05f, 1.15f));
                    }
                }

                front.Add(new SmoothShape.Hole(0.0f, kind == 1 ? 9.05f : 6.45f, 0.95f, 1.05f));
            }

            for (int side = 0; side < 4; side++)
            {
                bool gable = side % 2 == 0;
                List<SmoothShape.Hole> holes = side == 0 ? front : side == 2 ? back : sides;
                int number = side;
                Face(s, side, w, d, () =>
                {
                    float wide = (gable ? w : d) * 0.5f;
                    System.Func<float, float> reach = gable ? GableHalf : _ => wide;
                    float top = gable ? ridge - 0.25f : eave + (half - w * 0.5f) / half * (ridge - eave) - 0.05f;
                    if (fine)
                    {
                        Within(s, new Transform3D(Basis.Identity, new Vector3(0, gable ? 0.0f : 0.15f, 0)), () => Logs(s, reach, floor, top - (gable ? 0.0f : 0.15f), Lower(holes, gable ? 0.0f : 0.15f), 0.30f, wood, 0.32f, kind * 10 + number));
                    }

                    // A dark wall behind the logs, so no light comes through, or the whole wall from further off.
                    Color behind = Timber(wood, fine ? 0.45f : 0.96f);
                    Within(s, new Transform3D(Basis.Identity, new Vector3(0, 0, fine ? -0.10f : 0.02f)), () =>
                    {
                        float eaves = Mathf.Min(top, gable ? eave + (half - w * 0.5f) / half * (ridge - eave) - 0.1f : top);
                        s.Wall(-wide, wide, floor, eaves, fine ? holes.FindAll(h => h.Y < eaves - 0.5f) : System.Array.Empty<SmoothShape.Hole>(), 0.22f, behind, Timber(wood, 0.7f));
                        if (!gable) return;
                        if (fine)
                        {
                            // Round the gable's own window.
                            SmoothShape.Hole h = side == 0 ? front[^1] : new SmoothShape.Hole(0, ridge - 2.0f, 0.001f, 0.001f);
                            float hw = h.Wide * 0.5f;
                            var top_ = new Vector3(0, ridge - 0.15f, 0);
                            Vector3 l = new Vector3(-wide, eaves, 0), r = new Vector3(wide, eaves, 0), a = new Vector3(-hw, h.Y, 0), b = new Vector3(hw, h.Y, 0), c = new Vector3(hw, h.Y + h.High, 0), e = new Vector3(-hw, h.Y + h.High, 0);
                            s.Quad(l, r, b, a, Vector3.Back, behind);
                            s.Tri(r, c, b, Vector3.Back, behind); s.Tri(r, top_, c, Vector3.Back, behind);
                            s.Tri(l, a, e, Vector3.Back, behind); s.Tri(l, e, top_, Vector3.Back, behind);
                            s.Tri(e, c, top_, Vector3.Back, behind);
                            s.Box(new Vector3(0, h.Y - 0.02f, -0.1f), new Vector3(h.Wide, 0.05f, 0.25f), behind);
                        }
                        else s.Tri(new Vector3(-wide, eaves, 0), new Vector3(wide, eaves, 0), new Vector3(0, ridge - 0.15f, 0), Vector3.Back, behind);
                    });

                    foreach (SmoothShape.Hole h in holes)
                    {
                        Within(s, new Transform3D(Basis.Identity, new Vector3(0, 0, 0.12f)), () =>
                        {
                            if (h.High > 2.0f) Door(s, h, 0.20f, Timber(wood, 0.9f), kind == 2, fine);
                            else Window(s, h, 0.22f, Next(), Timber(wood, 0.62f), side != 2 && h.Y < ridge - 3.0f, 0.86f, fine);
                        });
                    }
                });
            }

            Roof(s, half, eave, ridge, -d * 0.5f - (kind == 2 ? 1.1f : 1.4f), d * 0.5f + (kind == 2 ? 2.5f : 1.9f), 0.62f, wood, 20 + kind, fine, kind != 1);
            Chimney(s, new Vector3(kind == 1 ? -2.0f : 2.6f, ridge - 3.6f, -1.5f), 1.05f, kind == 1 ? 4.2f : 4.4f, fine);

            if (kind == 2)
            {
                // The porch: a deck, four round posts, a rail on both sides of the steps.
                float z = d * 0.5f;
                s.Box(new Vector3(0, 0.40f, z + 1.05f), new Vector3(w + 0.2f, 0.18f, 2.1f), Timber(wood, 0.7f));
                s.Box(new Vector3(0, -1.6f, z + 1.05f), new Vector3(w, 3.8f, 1.9f), Rock);
                foreach (float x in new[] { -4.5f, -1.5f, 1.5f, 4.5f })
                {
                    float top = Mathf.Lerp(ridge, eave, Mathf.Abs(x) / half) - 0.35f;
                    s.Tube(new Vector3(x, 0.45f, z + 1.95f), new Vector3(x, top, z + 1.95f), 0.17f, 0.15f, fine ? 9 : 4, Timber(wood, 1.1f));
                    if (fine) foreach (int k in new[] { -1, 1 }) s.Bar(new Vector3(x, top - 1.0f, z + 1.95f), new Vector3(x + k * 0.75f, top - 0.22f - k * Mathf.Sign(x) * 0.45f, z + 1.95f), 0.12f, 0.12f, Timber(wood));
                }

                s.Box(new Vector3(0, 2.95f, z + 1.95f), new Vector3(w + 0.3f, 0.26f, 0.24f), Timber(wood, 0.9f), 0.03f);
                Within(s, new Transform3D(Basis.Identity, new Vector3(0, 0, z)), () =>
                {
                    Balcony(s, -4.75f, -1.35f, 0.52f, 2.05f, wood, fine, 0.85f);
                    Balcony(s, 1.35f, 4.75f, 0.52f, 2.05f, wood, fine, 0.85f);
                    s.Box(new Vector3(0, 0.12f, 2.35f), new Vector3(2.4f, 0.22f, 0.5f), Rock, 0.03f);
                    if (fine) Skis(s, 1.55f, 0.55f);
                });
                if (fine)
                {
                    Face(s, 1, w, d, () => WoodPile(s, 0.0f, 0.30f, 2.1f, 1.0f, 4));
                    Face(s, 3, w, d, () => WoodPile(s, 0.2f, 0.30f, 5.4f, 0.85f, 5));
                }
            }
            else
            {
                Within(s, new Transform3D(Basis.Identity, new Vector3(0, 0, d * 0.5f)), () =>
                {
                    Balcony(s, -w * 0.5f - 0.3f, w * 0.5f + 0.3f, low + 0.12f, 1.45f, wood, fine);
                    if (kind == 1) Balcony(s, -w * 0.40f, w * 0.40f, low + 2.77f, 1.35f, wood, fine);
                    // Posts from the ground to the roof at both ends of the balcony.
                    foreach (int k in new[] { -1, 1 }) s.Box(new Vector3(k * (w * 0.5f + 0.2f), (eave + 1.2f) * 0.5f - 0.6f, 1.35f), new Vector3(0.24f, eave + 1.6f, 0.24f), Timber(wood, 0.85f), fine ? 0.03f : 0.0f);
                    s.Box(new Vector3(0, 0.36f, 0.55f), new Vector3(2.0f, 0.24f, 1.1f), Rock, fine ? 0.03f : 0.0f);
                    s.Box(new Vector3(0, 0.12f, 0.85f), new Vector3(2.6f, 0.26f, 1.5f), Rock, fine ? 0.03f : 0.0f);
                });
                if (fine) Face(s, 1, w, d, () => WoodPile(s, 0.0f, 0.35f, d - 2.6f, 0.85f, 8 + kind));
            }

            return s.Done();
        }

        /// <summary>The same holes, seen from a frame that sits `by` higher.</summary>
        private static List<SmoothShape.Hole> Lower(List<SmoothShape.Hole> holes, float by) => holes.ConvertAll(h => h with { Y = h.Y - by });

        // ---- The church ----------------------------------------------------------

        /// <summary>White walls with buttresses and tall coloured windows, and a tower with a clock, a bell and a steep copper spire.</summary>
        internal static Mesh Church(bool fine)
        {
            var s = new SmoothShape();
            Color copper = SmoothShape.Of(0.25f, 0.50f, 0.44f, SmoothShape.Metal), gold = SmoothShape.Of(0.95f, 0.72f, 0.22f, SmoothShape.Metal), stone = Rock;
            const float w = 10.0f, d = 18.0f, wall = 8.0f;
            var nave = new Vector3(0, 0, -8.0f);
            for (int side = 0; side < 4; side++)
            {
                bool gable = side % 2 == 0;
                Face(s, side, w, d, () =>
                {
                    float wide = (gable ? w : d) * 0.5f;
                    var holes = new List<SmoothShape.Hole>();
                    if (!gable) for (int k = -1; k <= 2; k++) holes.Add(new SmoothShape.Hole((k - 0.5f) * 4.0f * (side == 1 ? 1 : -1), 2.4f, 1.5f, 4.6f));
                    s.Wall(-wide, wide, 1.1f, wall, fine ? holes : System.Array.Empty<SmoothShape.Hole>(), 0.35f, Cream);
                    s.Wall(-wide - 0.14f, wide + 0.14f, -5.0f, 1.1f, System.Array.Empty<SmoothShape.Hole>(), 0.0f, stone);
                    s.Quad(new Vector3(-wide - 0.14f, 1.1f, 0.14f), new Vector3(wide + 0.14f, 1.1f, 0.14f), new Vector3(wide, 1.2f, 0), new Vector3(-wide, 1.2f, 0), Vector3.Up, stone);
                    if (gable) s.Tri(new Vector3(-wide, wall, 0), new Vector3(wide, wall, 0), new Vector3(0, 13.4f, 0), Vector3.Back, Cream);
                    foreach (SmoothShape.Hole h in holes) ArchedWindow(s, h.X, h.Y, h.Wide, h.High, 0.30f, Cream, stone, h.X * 0.07f + 0.5f, true, fine);
                    if (gable) return;
                    // Buttresses between the windows, stepped, each with its cap of snow.
                    for (int k = -2; k <= 2; k++)
                    {
                        float x = k * 4.0f;
                        if (Mathf.Abs(x) > wide - 0.3f) x = Mathf.Sign(x) * (wide - 0.45f);
                        s.Box(new Vector3(x, 0.6f, 0.75f), new Vector3(0.9f, 6.0f, 1.5f), stone, fine ? 0.04f : 0.0f);
                        s.Box(new Vector3(x, 4.8f, 0.40f), new Vector3(0.8f, 2.6f, 0.8f), stone, fine ? 0.04f : 0.0f);
                        if (!fine) continue;
                        s.Ball(new Vector3(x, 3.55f, 1.12f), new Vector3(0.95f, 0.5f, 0.8f), 8, 2, Snow, 0.0f, 1.0f);
                        s.Ball(new Vector3(x, 6.05f, 0.40f), new Vector3(0.90f, 0.5f, 0.85f), 8, 2, Snow, 0.0f, 1.0f);
                    }
                }, nave);
            }

            // Its foot stands proud of the walls.
            Within(s, new Transform3D(Basis.Identity, nave), () => Roof(s, 6.3f, 7.0f, 14.0f, -d * 0.5f - 0.8f, d * 0.5f + 0.3f, 0.55f, Old, 41, fine));

            // The tower.
            const float t = 6.0f, top = 17.0f;
            var tower = new Vector3(0, 0, 3.0f);
            for (int side = 0; side < 4; side++)
            {
                Face(s, side, t, t, () =>
                {
                    var holes = new List<SmoothShape.Hole>();
                    if (side == 0) holes.Add(new SmoothShape.Hole(0, 0.7f, 2.2f, 3.6f));
                    if (side == 0) holes.Add(new SmoothShape.Hole(0, 6.4f, 1.2f, 2.8f));
                    holes.Add(new SmoothShape.Hole(-1.05f, 13.2f, 1.3f, 2.8f));
                    holes.Add(new SmoothShape.Hole(1.05f, 13.2f, 1.3f, 2.8f));
                    s.Wall(-t * 0.5f, t * 0.5f, -5.0f, top, fine ? holes : System.Array.Empty<SmoothShape.Hole>(), 0.4f, Cream);
                    if (side == 0)
                    {
                        // A lit arch over a pair of doors.
                        ArchedWindow(s, 0, 0.7f, 2.2f, 3.6f, 0.36f, Cream, stone, 0.31f, false, fine);
                        ArchedWindow(s, 0, 6.4f, 1.2f, 2.8f, 0.30f, Cream, stone, 0.67f, true, fine);
                        for (int k = -1; k <= 1; k += 2)
                        {
                            s.Box(new Vector3(k * 0.54f, 1.85f, fine ? -0.26f : 0.08f), new Vector3(1.04f, 2.3f, 0.12f), Timber(Brown), fine ? 0.02f : 0.0f);
                            if (fine) WallLantern(s, new Vector3(k * 1.75f, 2.9f, 0));
                        }

                        s.Box(new Vector3(0, 0.35f, 0.7f), new Vector3(3.6f, 0.7f, 1.5f), stone);
                        s.Box(new Vector3(0, 0.05f, 1.2f), new Vector3(4.6f, 0.7f, 1.8f), stone);
                    }

                    if (fine)
                    {
                        // Belfry openings: slats in the dark.
                        foreach (int k in new[] { -1, 1 })
                        {
                            float x = k * 1.05f;
                            s.Quad(new Vector3(x - 0.65f, 13.2f, -0.4f), new Vector3(x + 0.65f, 13.2f, -0.4f), new Vector3(x + 0.65f, 16.0f, -0.4f), new Vector3(x - 0.65f, 16.0f, -0.4f), Vector3.Back, SmoothShape.Of(0.02f, 0.02f, 0.03f, SmoothShape.Paint));
                            for (float y = 13.4f; y < 15.9f; y += 0.34f) s.Quad(new Vector3(x - 0.65f, y, -0.05f), new Vector3(x + 0.65f, y, -0.05f), new Vector3(x + 0.65f, y + 0.24f, -0.30f), new Vector3(x - 0.65f, y + 0.24f, -0.30f), new Vector3(0, 1, 1), Timber(Brown));
                            s.Box(new Vector3(x, 13.1f, 0.10f), new Vector3(1.6f, 0.18f, 0.36f), stone);
                        }

                        // Corner stones, up both edges.
                        for (float y = 0.4f; y < top - 0.6f; y += 0.62f)
                        {
                            float long_ = (int)(y / 0.62f) % 2 == 0 ? 0.75f : 0.45f;
                            foreach (int k in new[] { -1, 1 }) s.Box(new Vector3(k * (t * 0.5f - long_ * 0.5f + 0.04f), y, 0.0f), new Vector3(long_, 0.54f, 0.10f), stone);
                        }
                    }

                    // The clock.
                    var face = SmoothShape.Of(0.95f, 0.88f, 0.70f, SmoothShape.Lamp);
                    Within(s, new Transform3D(new Basis(Vector3.Right, Mathf.Pi * 0.5f), new Vector3(0, 11.2f, 0.0f)), () =>
                    {
                        s.Turned(new[] { (1.32f, 0.0f), (1.32f, 0.14f), (1.12f, 0.16f), (1.10f, 0.06f) }, fine ? 24 : 10, gold);
                        s.Turned(new[] { (1.12f, 0.06f), (0.0f, 0.06f) }, fine ? 24 : 10, SmoothShape.Of(0.30f, 0.27f, 0.20f, SmoothShape.Lamp));
                    });
                    if (!fine) return;
                    for (int k = 0; k < 12; k++)
                    {
                        float a = k * Mathf.Tau / 12.0f;
                        var way = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
                        s.Bar(new Vector3(0, 11.2f, 0.08f) + way * (k % 3 == 0 ? 0.78f : 0.90f), new Vector3(0, 11.2f, 0.08f) + way * 1.02f, k % 3 == 0 ? 0.10f : 0.05f, 0.03f, Iron);
                    }

                    s.Bar(new Vector3(0, 11.2f, 0.11f), new Vector3(0.36f, 11.75f, 0.11f), 0.10f, 0.03f, Iron);
                    s.Bar(new Vector3(0, 11.2f, 0.13f), new Vector3(-0.30f, 12.12f, 0.13f), 0.06f, 0.03f, Iron);
                }, tower);
            }

            // String courses and the cornice, then the spire: a flared foot, eight steep sides, snow on the lower part.
            foreach (var (y, more) in new[] { (5.4f, 0.24f), (9.6f, 0.24f), (12.8f, 0.24f), (top, 0.7f) }) s.Box(tower + new Vector3(0, y, 0), new Vector3(t + more, 0.30f, t + more), stone, fine ? 0.05f : 0.0f);
            float R(float f) => 3.95f * Mathf.Pow(1.0f - f, 1.25f) + 0.06f;
            var line = new List<(float, float)>();
            for (int k = 0; k <= 8; k++) line.Add((R(k / 8.0f), top + 0.1f + 15.0f * k / 8.0f));
            s.Turned(line.ToArray(), fine ? 8 : 6, copper, tower);
            if (fine)
            {
                // Seams down the copper.
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.Tau / 8.0f;
                    Vector3 P(int n) => tower + new Vector3(Mathf.Cos(a) * line[n].Item1, line[n].Item2, Mathf.Sin(a) * line[n].Item1);
                    for (int n = 0; n < 8; n++) s.Tube(P(n), P(n + 1), 0.06f, 0.05f, 4, copper);
                }
            }

            var lumps = new FastNoiseLite { Seed = 6, Frequency = 0.5f };
            int around = fine ? 24 : 8, up = fine ? 6 : 2;
            s.Grid((i, k) =>
            {
                float a = i * Mathf.Tau / around, f = k / (float)up, reach = 0.13f + 0.15f * lumps.GetNoise2D(Mathf.Cos(a) * 3.0f, Mathf.Sin(a) * 3.0f), h = f * reach;
                float thick = k == 0 ? 0.0f : 0.36f * Mathf.Sqrt(Mathf.Max(1.0f - f * f, 0.0f)) + 0.02f, r = R(h) * (k == 0 ? 1.02f : 1.0f) + thick;
                return tower + new Vector3(Mathf.Cos(a) * r, top + 0.1f + 15.0f * h + (k == 0 ? 0.0f : 0.12f), Mathf.Sin(a) * r);
            }, around, up, Snow, true, p => new Vector3(p.X - tower.X, 2.0f, p.Z - tower.Z));
            s.Tube(tower + new Vector3(0, top + 14.8f, 0), tower + new Vector3(0, top + 17.6f, 0), 0.07f, 0.03f, 6, gold);
            s.Ball(tower + new Vector3(0, top + 15.4f, 0), Vector3.One * 0.62f, fine ? 10 : 6, fine ? 6 : 3, gold);
            if (fine)
            {
                s.Bar(tower + new Vector3(-0.7f, top + 16.8f, 0), tower + new Vector3(0.7f, top + 16.8f, 0), 0.06f, 0.06f, gold);
                s.Tri(tower + new Vector3(0.6f, top + 17.05f, 0.02f), tower + new Vector3(1.05f, top + 16.8f, 0.02f), tower + new Vector3(0.6f, top + 16.55f, 0.02f), Vector3.Back, gold);
                s.Tri(tower + new Vector3(0.6f, top + 17.05f, -0.02f), tower + new Vector3(1.05f, top + 16.8f, -0.02f), tower + new Vector3(0.6f, top + 16.55f, -0.02f), Vector3.Forward, gold);
                Icicles(s, tower + new Vector3(-3.3f, top - 0.1f, 3.38f), tower + new Vector3(3.3f, top - 0.1f, 3.38f), new RandomNumberGenerator { Seed = 8 }, 0.6f);
            }

            return s.Done();
        }

        // ---- The lodge -----------------------------------------------------------

        /// <summary>A long low log lodge: big windows, a gabled entrance, a stone chimney and a deck in front.</summary>
        internal static Mesh Lodge(bool fine)
        {
            var s = new SmoothShape();
            const float w = 22.0f, d = 10.0f, eave = 3.7f, ridge = 8.2f, half = 6.8f, porch = 2.0f;
            float room = 0.21f;
            float Next() => room = (room + 0.173f) % 1.0f;
            float WallTop = Mathf.Lerp(ridge, eave, d * 0.5f / half) - 0.1f;
            for (int side = 0; side < 4; side++)
            {
                bool gable = side % 2 == 1; // the ridge runs along x here
                Face(s, side, w, d, () =>
                {
                    float wide = (gable ? d : w) * 0.5f;
                    var holes = new List<SmoothShape.Hole>();
                    if (side == 0) { for (int k = -4; k <= 4; k++) if (k != 0) holes.Add(new SmoothShape.Hole(k * 2.3f, 1.05f, 1.75f, 2.1f)); holes.Add(new SmoothShape.Hole(0, 0.35f, 1.7f, 2.5f)); }
                    else if (side == 2) for (int k = -3; k <= 3; k++) holes.Add(new SmoothShape.Hole(k * 3.0f, 1.3f, 1.1f, 1.2f));
                    else holes.Add(new SmoothShape.Hole(0, 1.1f, 3.4f, 2.0f));
                    s.Wall(-wide - 0.3f, wide + 0.3f, -6.5f, 0.35f, System.Array.Empty<SmoothShape.Hole>(), 0.0f, Rock);
                    float Reach(float y) => gable ? Mathf.Min(wide, (ridge - 0.15f - y) / (ridge - eave) * half) : wide;
                    float top = gable ? ridge - 0.3f : WallTop, square = Mathf.Min(top, WallTop);
                    if (fine) Logs(s, Reach, 0.35f, top, holes, 0.32f, Honey, 0.35f, 60 + side);
                    Within(s, new Transform3D(Basis.Identity, new Vector3(0, 0, fine ? -0.10f : 0.02f)), () =>
                    {
                        s.Wall(-wide, wide, 0.3f, square, fine ? holes : System.Array.Empty<SmoothShape.Hole>(), 0.2f, Timber(Honey, fine ? 0.45f : 0.96f), Timber(Honey, 0.7f));
                        if (gable) s.Tri(new Vector3(-wide, square, 0), new Vector3(wide, square, 0), new Vector3(0, ridge - 0.15f, 0), Vector3.Back, Timber(Honey, fine ? 0.45f : 0.96f));
                    });
                    Within(s, new Transform3D(Basis.Identity, new Vector3(0, 0, 0.12f)), () =>
                    {
                        foreach (SmoothShape.Hole h in holes)
                        {
                            if (h.High > 2.4f) Door(s, h, 0.20f, Timber(Brown), true, fine);
                            else Window(s, h, 0.22f, Next(), Timber(Brown, 0.8f), false, 0.95f, fine);
                        }
                    });
                });
            }

            Within(s, new Transform3D(new Basis(Vector3.Up, Mathf.Pi * 0.5f), Vector3.Zero), () => Roof(s, half, eave, ridge, -w * 0.5f - 1.4f, w * 0.5f + 1.4f, 0.70f, Brown, 61, fine));
            // The entrance: its own gable, out over the deck on four posts, with tall windows in it.
            const float gz = d * 0.5f + porch, gHalf = 5.6f, gEave = 4.6f, gRidge = 9.5f;
            float G(float y) => Mathf.Min(4.7f, (gRidge - 0.15f - y) / (gRidge - gEave) * gHalf);
            Within(s, new Transform3D(Basis.Identity, new Vector3(0, 0, gz)), () =>
            {
                var holes = new List<SmoothShape.Hole>();
                for (int k = -1; k <= 1; k++) holes.Add(new SmoothShape.Hole(k * 1.75f, 5.25f, 1.25f, k == 0 ? 2.2f : 1.5f));
                if (fine) Logs(s, G, 4.7f, gRidge - 0.3f, holes, 0.32f, Honey, 0.0f, 66);
                var behind = Timber(Honey, fine ? 0.45f : 0.96f);
                s.Tri(new Vector3(-4.7f, 4.7f, -0.35f), new Vector3(4.7f, 4.7f, -0.35f), new Vector3(4.7f, 5.3f, -0.35f), Vector3.Back, behind);
                s.Tri(new Vector3(-4.7f, 4.7f, -0.35f), new Vector3(4.7f, 5.3f, -0.35f), new Vector3(-4.7f, 5.3f, -0.35f), Vector3.Back, behind);
                s.Tri(new Vector3(-4.7f, 5.3f, -0.35f), new Vector3(4.7f, 5.3f, -0.35f), new Vector3(0, gRidge - 0.15f, -0.35f), Vector3.Back, behind);
                Within(s, new Transform3D(Basis.Identity, new Vector3(0, 0, 0.12f)), () => { foreach (SmoothShape.Hole h in holes) Window(s, h, fine ? 0.22f : 0.0f, Next(), Timber(Brown, 0.8f), false, 1.0f, fine); });
                s.Box(new Vector3(0, 4.55f, -0.1f), new Vector3(10.0f, 0.42f, 0.42f), Timber(Brown), fine ? 0.04f : 0.0f);
                foreach (float x in new[] { -4.5f, -1.8f, 1.8f, 4.5f })
                {
                    s.Tube(new Vector3(x, -1.0f, -0.1f), new Vector3(x, 4.4f, -0.1f), 0.28f, 0.24f, fine ? 10 : 5, Timber(Honey, 1.05f));
                    if (fine) s.Turned(new[] { (0.46f, 0.0f), (0.46f, 0.65f), (0.34f, 0.75f) }, 10, Rock, new Vector3(x, 0.1f, -0.1f));
                }
            });
            Roof(s, gHalf, gEave, gRidge, -1.0f, d * 0.5f + 3.4f, 0.65f, Brown, 67, fine, true, false);
            // The deck, with a rail at both ends.
            s.Box(new Vector3(0, -2.2f, d * 0.5f + 7.0f), new Vector3(w + 2.0f, 4.6f, 13.0f), Timber(Brown, 0.8f));
            s.Box(new Vector3(0, 0.14f, d * 0.5f + 7.0f), new Vector3(w + 2.2f, 0.10f, 13.2f), Timber(Brown));
            Chimney(s, new Vector3(7.0f, 4.0f, -1.8f), 1.7f, 6.2f, fine);
            return s.Done();
        }

        // ---- The grand hotel --------------------------------------------------------

        /// <summary>Five floors of plaster with a gabled middle, balconies along both wings, dormers, and two round towers under copper roofs.</summary>
        internal static Mesh Hotel(bool fine)
        {
            var s = new SmoothShape();
            const float w = 50.0f, d = 15.0f, floor = 3.4f, out_ = 2.5f;
            const int floors = 5;
            const float eaves = floors * floor + 1.0f;
            Color copper = SmoothShape.Of(0.25f, 0.50f, 0.44f, SmoothShape.Metal), gold = SmoothShape.Of(0.95f, 0.72f, 0.22f, SmoothShape.Metal), trim = Timber(Brown, 0.8f), none = Cream;
            var empty = System.Array.Empty<SmoothShape.Hole>();
            float room = 0.05f;
            float Next() => room = (room + 0.1931f) % 1.0f;

            void Front(float wide, float top, System.Func<int, IEnumerable<float>> columns, bool shutters, bool grand)
            {
                var holes = new List<SmoothShape.Hole>();
                for (int f = 0; f < floors; f++)
                {
                    foreach (float x in columns(f)) holes.Add(new SmoothShape.Hole(x, 1.65f + f * floor - (f == 0 ? 0.35f : 0.0f), 1.3f, f == 0 ? 2.25f : 1.85f));
                }

                s.Wall(-wide, wide, 1.0f, top, fine ? holes : empty, 0.30f, none);
                foreach (SmoothShape.Hole h in holes) Window(s, h, 0.24f, Next(), h.Y < floor ? Rock : trim, shutters && h.Y > floor, 0.80f, fine);
                // A band of stone at each floor.
                for (int f = 1; f < floors; f++) if (!grand || f < 3) s.Box(new Vector3(0, 1.0f + f * floor, 0.05f), new Vector3(wide * 2.0f, 0.22f, 0.20f), Rock);
            }

            IEnumerable<float> Wings(int f) { for (int k = -8; k <= 8; k++) if (Mathf.Abs(k) > 2 && Mathf.Abs(k) < 8) yield return k * 2.8f; }
            IEnumerable<float> All(int f) { for (int k = -8; k <= 8; k++) yield return k * 2.8f; }
            IEnumerable<float> Three(int f) { yield return -4.4f; yield return 0.0f; yield return 4.4f; }
            for (int side = 0; side < 4; side++)
            {
                float wide = (side % 2 == 0 ? w : d) * 0.5f;
                Face(s, side, w, d, () => Front(wide, eaves, side == 0 ? Wings : side == 2 ? All : Three, side % 2 == 0, false));
                Face(s, side, w + 0.8f, d + 0.8f, () => s.Wall(-wide - 0.4f, wide + 0.4f, -9.0f, 1.0f, empty, 0.0f, Rock));
            }

            // The middle: further out and higher, with tall windows and the way in.
            IEnumerable<float> Middle(int f) { if (f == 0) { yield return -5.0f; yield return 5.0f; } else for (int k = -2; k <= 2; k++) yield return k * 2.6f; }
            const float mw = 6.8f, mTop = eaves + 3.0f;
            Within(s, new Transform3D(Basis.Identity, new Vector3(0, 0, d * 0.5f + out_)), () =>
            {
                Front(mw, mTop, Middle, false, true);
                s.Wall(-mw - 0.2f, mw + 0.2f, -9.0f, 1.0f, empty, 0.0f, Rock);
                s.Tri(new Vector3(-mw, mTop, 0), new Vector3(mw, mTop, 0), new Vector3(0, eaves + 9.8f, 0), Vector3.Back, Timber(Honey, 0.8f));
                if (fine)
                {
                    // Timber framing in the gable.
                    for (int k = -4; k <= 4; k++) s.Bar(new Vector3(k * 1.45f, mTop, 0.05f), new Vector3(k * 1.45f, mTop + 6.4f * (1.0f - Mathf.Abs(k) * 1.45f / mw), 0.05f), 0.22f, 0.14f, trim);
                    s.Box(new Vector3(0, mTop, 0.08f), new Vector3(mw * 2.0f + 0.3f, 0.36f, 0.30f), trim, 0.04f);
                    s.Box(new Vector3(0, mTop + 3.0f, 0.08f), new Vector3(mw * 1.05f, 0.26f, 0.20f), trim);
                    // Balconies on every floor of the middle.
                    for (int f = 1; f < 4; f++) Balcony(s, -mw + 0.5f, mw - 0.5f, 1.15f + f * floor, 1.2f, Brown);
                }

                // The entrance: glass doors under a canopy with lamps.
                s.Pane(0, 1.0f, 0.06f, 4.6f, 2.7f, 0.44f);
                for (int k = -2; k <= 2; k++) s.Box(new Vector3(k * 1.15f, 2.35f, 0.10f), new Vector3(0.12f, 2.7f, 0.12f), gold);
                s.Box(new Vector3(0, 3.95f, 1.9f), new Vector3(7.0f, 0.36f, 4.0f), trim, fine ? 0.05f : 0.0f);
                s.Ball(new Vector3(0, 4.10f, 1.9f), new Vector3(7.2f, 0.9f, 4.2f), fine ? 16 : 6, fine ? 3 : 1, Snow, 0.0f, 1.0f);
                for (int k = -1; k <= 1; k += 2)
                {
                    s.Tube(new Vector3(k * 3.1f, -2.0f, 3.5f), new Vector3(k * 3.1f, 3.8f, 3.5f), 0.20f, 0.17f, fine ? 10 : 4, White);
                    s.Ball(new Vector3(k * 2.2f, 3.60f, 3.4f), Vector3.One * 0.34f, fine ? 8 : 5, fine ? 5 : 3, Bulb);
                    s.Ball(new Vector3(k * 0.8f, 3.60f, 3.4f), Vector3.One * 0.34f, fine ? 8 : 5, fine ? 5 : 3, Bulb);
                }

                for (int step = 0; step < 4; step++) s.Box(new Vector3(0, 0.75f - step * 0.25f - 1.0f, 2.4f + step * 0.4f), new Vector3(5.6f, 2.5f, 4.0f), Rock);
            });
            foreach (int side in new[] { 1, 3 }) Face(s, side, mw * 2.0f, d, () => s.Wall(-d * 0.5f - (side == 1 ? out_ : 0.0f), d * 0.5f + (side == 3 ? out_ : 0.0f), 1.0f, mTop, empty, 0.0f, none));

            // Iron balconies along both wings.
            foreach (int k in new[] { -1, 1 })
            {
                Within(s, new Transform3D(Basis.Identity, new Vector3(k * 14.2f, 0, d * 0.5f)), () =>
                {
                    for (int f = 1; f < floors; f++)
                    {
                        float y = 1.15f + f * floor;
                        s.Box(new Vector3(0, y - 0.1f, 0.65f), new Vector3(13.4f, 0.20f, 1.3f), Rock);
                        if (!fine) { s.Box(new Vector3(0, y + 0.45f, 1.25f), new Vector3(13.4f, 0.9f, 0.05f), Timber(Brown, 0.7f)); continue; }
                        s.Box(new Vector3(0, y + 0.95f, 1.25f), new Vector3(13.4f, 0.09f, 0.14f), trim);
                        s.Ball(new Vector3(0, y + 0.98f, 1.25f), new Vector3(13.2f, 0.26f, 0.20f), 12, 2, Snow, 0.0f, 1.0f);
                        for (float x = -6.6f; x <= 6.61f; x += 0.44f) s.Tube(new Vector3(x, y, 1.25f), new Vector3(x, y + 0.92f, 1.25f), 0.022f, 0.022f, 3, Iron);
                        foreach (float x in new[] { -6.0f, -2.0f, 2.0f, 6.0f }) s.Bar(new Vector3(x, y - 0.2f, 1.1f), new Vector3(x, y - 0.95f, 0.05f), 0.16f, 0.18f, Rock);
                    }
                });
            }

            // Roofs: the long one, with dormers in it, and the middle's.
            Within(s, new Transform3D(new Basis(Vector3.Up, Mathf.Pi * 0.5f), Vector3.Zero), () => Roof(s, d * 0.5f + 1.6f, eaves - 0.6f, eaves + 7.0f, -w * 0.5f - 1.2f, w * 0.5f + 1.2f, 0.85f, Brown, 71, fine));
            foreach (int side in new[] { 1, 3 }) Face(s, side, w, d, () => s.Tri(new Vector3(-d * 0.5f, eaves - 0.1f, 0), new Vector3(d * 0.5f, eaves - 0.1f, 0), new Vector3(0, eaves + 6.8f, 0), Vector3.Back, Timber(Honey, 0.75f)));
            Roof(s, 8.4f, eaves + 2.2f, eaves + 10.5f, -d * 0.5f, d * 0.5f + 4.0f, 0.85f, Brown, 72, fine, true, false);
            foreach (float x in new[] { -18.0f, -14.2f, -10.4f, 10.4f, 14.2f, 18.0f })
            {
                Within(s, new Transform3D(Basis.Identity, new Vector3(x, eaves + 1.0f, d * 0.5f - 1.4f)), () =>
                {
                    var h = new SmoothShape.Hole(0, 0.5f, 1.1f, 1.35f);
                    s.Wall(-1.0f, 1.0f, -0.6f, 2.0f, fine ? new[] { h } : empty, 0.2f, none);
                    s.Tri(new Vector3(-1.0f, 2.0f, 0), new Vector3(1.0f, 2.0f, 0), new Vector3(0, 3.0f, 0), Vector3.Back, none);
                    Window(s, h, 0.18f, Next(), trim, false, 0.8f, fine);
                    foreach (int k in new[] { -1, 1 }) s.Quad(new Vector3(k, -0.6f, 0), new Vector3(k, 2.0f, 0), new Vector3(k, 2.0f, -3.4f), new Vector3(k, -0.6f, -3.4f), Vector3.Right * k, none);
                    Roof(s, 1.5f, 1.75f, 3.15f, -3.6f, 0.45f, 0.40f, Brown, 73, false, false, false);
                });
            }

            // The towers.
            foreach (int k in new[] { -1, 1 })
            {
                var at = new Vector3(k * (w * 0.5f - 2.0f), 0, d * 0.5f);
                int around = fine ? 20 : 10;
                const float r = 3.7f;
                s.Turned(new[] { (r + 0.25f, -9.0f), (r + 0.25f, 1.0f), (r, 1.15f) }, around, Rock, at);
                s.Turned(new[] { (r, 1.1f), (r, eaves + 4.0f) }, around, none, at);
                for (int f = 1; f <= floors; f++) s.Turned(new[] { (r, 0.92f + f * 3.9f), (r + 0.14f, 0.95f + f * 3.9f), (r + 0.14f, 1.15f + f * 3.9f), (r, 1.22f + f * 3.9f) }, around, Rock, at);
                s.Turned(new[] { (r, eaves + 3.6f), (r + 0.55f, eaves + 4.0f), (r + 0.55f, eaves + 4.2f), (r, eaves + 4.2f) }, around, trim, at);
                for (int f = 0; f < floors; f++)
                {
                    foreach (float turn in new[] { -0.9f, 0.0f, 0.9f })
                    {
                        float a = turn + k * 0.45f;
                        Within(s, new Transform3D(new Basis(Vector3.Up, a), at), () => Within(s, new Transform3D(Basis.Identity, new Vector3(0, 0, r + 0.02f)), () =>
                        {
                            var h = new SmoothShape.Hole(0, 1.95f + f * 3.9f, 1.15f, 1.95f);
                            // Set on the round wall rather than in it.
                            if (fine) Within(s, new Transform3D(Basis.Identity, new Vector3(0, 0, 0.10f)), () => Window(s, h, 0.08f, Next(), trim, false, 0.85f));
                            else Window(s, h, 0, Next(), trim, false, 0.85f, false);
                        }));
                    }
                }

                var line = new List<(float, float)>();
                float R(float f) => 4.55f * Mathf.Pow(1.0f - f, 1.15f) + 0.05f;
                for (int n = 0; n <= 8; n++) line.Add((R(n / 8.0f), eaves + 4.1f + 11.0f * n / 8.0f));
                s.Turned(line.ToArray(), around, copper, at);
                var lumps = new FastNoiseLite { Seed = 3 + k, Frequency = 0.5f };
                int up = fine ? 6 : 2;
                s.Grid((i, n) =>
                {
                    float a = i * Mathf.Tau / around, f = n / (float)up, reach = 0.22f + 0.20f * lumps.GetNoise2D(Mathf.Cos(a) * 3.0f, Mathf.Sin(a) * 3.0f), h = f * reach;
                    float thick = n == 0 ? 0.0f : 0.40f * Mathf.Sqrt(Mathf.Max(1.0f - f * f, 0.0f)) + 0.02f, rr = R(h) + thick;
                    return at + new Vector3(Mathf.Cos(a) * rr, eaves + 4.1f + 11.0f * h + (n == 0 ? 0.0f : 0.14f), Mathf.Sin(a) * rr);
                }, around, up, Snow, true, p => new Vector3(p.X - at.X, 2.0f, p.Z - at.Z));
                s.Tube(at + new Vector3(0, eaves + 14.8f, 0), at + new Vector3(0, eaves + 17.2f, 0), 0.08f, 0.03f, 6, gold);
                s.Ball(at + new Vector3(0, eaves + 15.4f, 0), Vector3.One * 0.6f, 8, 5, gold);
            }

            foreach (float x in new[] { -17.0f, -9.5f, 11.0f, 18.5f }) Chimney(s, new Vector3(x, eaves + 3.5f, -2.6f), 1.6f, 6.4f, fine);
            return s.Done();
        }

        // ---- The lifts ------------------------------------------------------------------

        /// <summary>Where a chairlift turns round: a hut with a window for the attendant, and the big wheel under a roof on four legs, open toward the cable (+z).</summary>
        internal static Mesh LiftHouse(bool fine)
        {
            var s = new SmoothShape();
            Color red = SmoothShape.Of(0.80f, 0.14f, 0.12f, SmoothShape.Metal), steel = SmoothShape.Of(0.55f, 0.60f, 0.66f, SmoothShape.Metal), blue = SmoothShape.Of(0.10f, 0.42f, 0.82f, SmoothShape.Paint);
            s.Box(new Vector3(0, -3.0f, 0), new Vector3(9.0f, 7.0f, 10.0f), Rock);
            for (int side = 0; side < 4; side++)
            {
                float wide = side % 2 == 0 ? 4.0f : 2.5f;
                Face(s, side, 8.0f, 5.0f, () =>
                {
                    var holes = new List<SmoothShape.Hole>();
                    if (side % 2 == 1) holes.Add(new SmoothShape.Hole(0, 1.7f, 3.0f, 1.3f));
                    if (side == 0) holes.Add(new SmoothShape.Hole(-2.4f, 1.7f, 1.8f, 1.3f));
                    if (side == 0) holes.Add(new SmoothShape.Hole(2.4f, 0.5f, 1.1f, 2.2f));
                    if (fine) Logs(s, _ => wide, 0.5f, 4.4f, holes, 0.30f, Honey, 0.28f, 80 + side);
                    Within(s, new Transform3D(Basis.Identity, new Vector3(0, 0, fine ? -0.1f : 0.0f)), () => s.Wall(-wide, wide, 0.4f, 4.4f, fine ? holes : System.Array.Empty<SmoothShape.Hole>(), 0.2f, Timber(Honey, fine ? 0.45f : 0.96f)));
                    Within(s, new Transform3D(Basis.Identity, new Vector3(0, 0, 0.12f)), () =>
                    {
                        foreach (SmoothShape.Hole h in holes)
                        {
                            if (h.High > 2.0f) Door(s, h, 0.2f, Timber(Brown), true, fine);
                            else Window(s, h, 0.2f, 0.13f + side * 0.21f, Timber(Brown, 0.8f), false, 1.0f, fine);
                        }
                    });
                }, new Vector3(0, 0, -2.5f));
            }

            foreach (float x in new[] { -3.8f, 3.8f }) foreach (float z in new[] { -4.6f, 4.4f }) s.Tube(new Vector3(x, 0.4f, z), new Vector3(x, 10.2f, z), 0.24f, 0.20f, fine ? 10 : 4, steel);
            // The wheel: a rim, spokes and the drive on top.
            var hub = new Vector3(0, 7.2f, 1.0f);
            int around = fine ? 28 : 12;
            s.Turned(new[] { (1.95f, -0.12f), (2.2f, -0.16f), (2.25f, -0.10f), (2.12f, 0.0f), (2.25f, 0.10f), (2.2f, 0.16f), (1.95f, 0.12f), (1.95f, -0.12f) }, around, red, hub);
            for (int k = 0; k < 6; k++) s.Bar(hub, hub + new Vector3(Mathf.Cos(k * 1.047f), 0, Mathf.Sin(k * 1.047f)) * 2.0f, 0.16f, 0.12f, red);
            s.Tube(new Vector3(0, 0.4f, 1.0f), new Vector3(0, 10.2f, 1.0f), 0.42f, 0.34f, fine ? 12 : 5, steel);
            s.Turned(new[] { (0.0f, 1.3f), (0.7f, 1.2f), (0.75f, 0.3f), (0.4f, 0.2f) }, fine ? 14 : 6, blue, hub);
            // The roof: a shallow vault under snow.
            s.Box(new Vector3(0, 10.35f, 0), new Vector3(9.6f, 0.5f, 11.6f), blue, fine ? 0.06f : 0.0f);
            Within(s, new Transform3D(Basis.Identity, new Vector3(0, 0, 0)), () => Roof(s, 4.9f, 10.45f, 11.3f, -5.9f, 5.9f, 0.70f, Brown, 83, false));
            if (fine) foreach (int k in new[] { -1, 1 }) Icicles(s, new Vector3(k * 4.85f, 10.3f, -5.7f), new Vector3(k * 4.85f, 10.3f, 5.7f), new RandomNumberGenerator { Seed = 9 }, 0.6f);
            return s.Done();
        }
    }
}
