using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The look of the player's craft, built as tiered meshes in code: jets, engine
    /// glow, flames and trails for any CarShape, plus the first car's own hull (the
    /// Kingfisher: the pale arrowhead on dark, cyan-edged wings from the cover of the
    /// design plan). Other cars' hulls are in CarHulls.cs.
    /// Purely visual. It has no collision and knows nothing about handling.
    ///
    /// Use: add it under the craft's visual node, then each tick call SetJet for
    /// the four corner jets and SetEngine for the exhaust.
    /// The nose points to -Z and the origin is the centre of the physics hull.
    /// </summary>
    public partial class CraftModel : Node3D
    {
        // ----- Proportions (metres). The cover art is 1.8x wider than it is long;
        // ----- the game craft is stretched lengthwise to sit over a 2 x 4 m hull.
        internal const float HalfSpan = 1.85f;    // wing tip distance from the centre line
        private const float NoseZ = -2.2f;
        internal const float RearZ = 1.85f;
        private const float WidthCurve = 0.9f;   // below 1 widens the middle of the craft a little more than the wings
        private const float TipRise = 0.42f;     // how far the wing tips sweep up, which keeps them out of banked roads
        private const float LineWidth = 0.05f;

        // ----- Colours from the cover (the painted ones a little darker, since sunlight brightens them)
        private static readonly Color Pale = new Color("#a2c1ca");
        private static readonly Color PaleShade = new Color("#7d9fab");
        private static readonly Color Navy = new Color("#15293e");
        private static readonly Color NavyDark = new Color("#0d1c2c");
        private static readonly Color Gunmetal = new Color("#435e69");
        private static readonly Color Dark = new Color("#0a121a");
        internal static readonly Color Cyan = new Color("#00bcd0");
        private static readonly Color JetOff = new Color(0.05f, 0.09f, 0.12f);

        internal static readonly Vector3[] JetPositions =
        {
            new Vector3(-0.84f, 0.31f, -0.45f), new Vector3(0.84f, 0.31f, -0.45f),
            new Vector3(-1.38f, 0.37f, 0.36f), new Vector3(1.38f, 0.37f, 0.36f),
        };
        internal const float JetRadius = 0.19f;
        private const float JetTilt = 0.42f; // radians the jet discs lean back toward the chase camera

        internal static readonly Vector3 NozzleCentre = new Vector3(0.55f, 0.13f, 1.86f);
        internal const float NozzleRadius = 0.2f;

        private readonly StandardMaterial3D[] _jetMaterials = new StandardMaterial3D[4];
        private readonly StandardMaterial3D[] _jetHaloMaterials = new StandardMaterial3D[4];
        private readonly MeshInstance3D[] _jetHalos = new MeshInstance3D[4];
        private readonly CarShape _shape;
        private readonly MeshInstance3D[] _flames;
        private StandardMaterial3D _engineMaterial;
        private StandardMaterial3D _panelMaterial;
        private StandardMaterial3D _flameMaterial;
        private StandardMaterial3D _engineHaloMaterial;
        private StandardMaterial3D _trailMaterial;
        private MeshInstance3D _trails;

        /// <summary>Triangles in the whole craft, effects included.</summary>
        public int TriangleCount { get; private set; }

        public CraftModel() : this(CarShape.Kingfisher)
        {
        }

        public CraftModel(CarShape shape)
        {
            _shape = shape;
            _flames = new MeshInstance3D[shape.Nozzles.Length];
            Name = "CraftModel";
            ApplyDetail(SceneryDetail.Level);
            BuildJets();
            BuildExhaust();
            for (int j = 0; j < 4; j++)
            {
                SetJet(j, 0.0f, shape.Accent, 0.0f);
            }

            SetEngine(0.0f, 0.0f, 0.0f, shape.Accent);
        }

        /// <summary>
        /// Light one corner jet. Order: front-left, front-right, rear-left, rear-right.
        /// level is 0..1, energy is the glow strength at full level.
        /// </summary>
        public void SetJet(int index, float level, Color color, float energy)
        {
            StandardMaterial3D disc = _jetMaterials[index];
            disc.AlbedoColor = JetOff.Lerp(color, level);
            disc.Emission = color;
            disc.EmissionEnergyMultiplier = level * Mathf.Min(energy, 2.2f); // more just washes out to white

            // A soft halo round the disc makes a firing jet readable from the chase camera.
            _jetHalos[index].Visible = level > 0.02f;
            _jetHaloMaterials[index].AlbedoColor = new Color(color.R, color.G, color.B, level * 0.85f);
        }

        /// <summary>
        /// Engine glow. throttle and boost are 0..1, speed is 0..1 of top speed,
        /// boostColor tints the flame while a boost is running.
        /// </summary>
        public void SetEngine(float throttle, float boost, float speed, Color boostColor)
        {
            speed = Mathf.Clamp(speed, 0.0f, 1.0f);
            float power = Mathf.Clamp(0.25f + 0.55f * throttle + 0.2f * speed, 0.0f, 1.0f);
            Color hot = _shape.Flame.Lerp(boostColor, boost);
            _engineMaterial.Emission = hot;
            _engineMaterial.EmissionEnergyMultiplier = 0.8f + 2.2f * power + 2.0f * boost;
            _panelMaterial.EmissionEnergyMultiplier = 0.7f + 0.4f * power + 0.6f * boost;

            float length = 0.25f + 1.0f * throttle + 0.5f * speed * throttle + 1.8f * boost;
            float width = 1.0f + 0.35f * boost;
            for (int k = 0; k < _flames.Length; k++)
            {
                CarNozzle n = _shape.Nozzles[k];
                float size = n.Radius / NozzleRadius;
                _flames[k].Scale = new Vector3(width * size * n.Stretch.X, width * size * n.Stretch.Y, length * n.FlameLength);
            }

            Color plume = _shape.ExhaustStyle == NozzleStyle.Heart
                ? hot.Lerp(Colors.White, 0.56f * power * (1 - boost))
                : hot;
            _flameMaterial.AlbedoColor = new Color(plume.R, plume.G, plume.B, 0.35f + 0.5f * power + 0.15f * boost);
            _engineHaloMaterial.AlbedoColor = new Color(hot.R, hot.G, hot.B, 0.15f + 0.3f * power + 0.4f * boost);

            float streak = Mathf.Clamp((speed - 0.25f) / 0.75f, 0.0f, 1.0f);
            _trails.Visible = streak > 0.01f;
            _trails.Scale = new Vector3(1.0f, 1.0f, 0.5f + 2.5f * streak + 1.5f * boost);
            Color streakColor = _shape.Accent.Lerp(boostColor, boost * 0.7f);
            _trailMaterial.AlbedoColor = new Color(streakColor.R, streakColor.G, streakColor.B, 0.55f * streak);
        }

        /// <summary>
        /// The wings reach further out than the physics hull. When a wall is within
        /// wing reach this slides the model (only the model) toward the other side,
        /// so the tip rides along the wall instead of poking through it.
        /// Call once per physics tick with the craft's physics body.
        /// </summary>
        public void KeepOffWalls(RigidBody3D body, uint wallMask, float dt)
        {
            float reach = _shape.HalfSpan + 0.05f;
            Transform3D xf = body.GlobalTransform;
            PhysicsDirectSpaceState3D space = body.GetWorld3D().DirectSpaceState;
            float shift = 0.0f;
            for (int side = -1; side <= 1; side += 2)
            {
                // From the centre line out past the wing tip, at the tip's place along the craft.
                Vector3 from = xf * new Vector3(0.0f, 0.1f, _shape.WidestZ);
                Vector3 to = from + xf.Basis.X * side * reach;
                SolidRay hit = SolidRay.Cast(space, from, to, wallMask);
                if (hit.Hit)
                {
                    shift -= side * (reach - from.DistanceTo(hit.Position));
                }
            }

            float rate = Mathf.Abs(shift) > Mathf.Abs(Position.X) ? 25.0f : 6.0f;
            float x = Mathf.Lerp(Position.X, shift, 1.0f - Mathf.Exp(-rate * dt));
            Position = new Vector3(x, Mathf.Abs(x) * 0.25f, 0.0f); // up a little too, so the far wing stays off the road
        }

        // ------------------------------------------------------------------
        // Shape. Outline points are the cover art's own polygon points: u is the
        // distance from the centre line, v the distance up the page.
        // ------------------------------------------------------------------

        private static float X(float u)
        {
            return HalfSpan * Mathf.Pow(u / 160.0f, WidthCurve);
        }

        private static float Z(float v)
        {
            return RearZ - (v - 181.2f) / 174.4f * (RearZ - NoseZ);
        }

        /// <summary>Upward sweep of the wings at a distance from the centre line.</summary>
        private static float Sweep(float x)
        {
            float f = Mathf.Clamp((Mathf.Abs(x) - 0.6f) / (HalfSpan - 0.6f), 0.0f, 1.0f);
            return TipRise * Mathf.Pow(f, 1.4f);
        }

        private static Vector3 P(float u, float v, float y)
        {
            float x = X(u);
            return new Vector3(x, y + Sweep(x), Z(v));
        }

        private MeshInstance3D _hull;
        private int _detail = -1;

        public override void _EnterTree()
        {
            SceneryDetail.Changed += ApplyDetail;
            ApplyDetail(SceneryDetail.Level);
        }

        public override void _Notification(int what)
        {
            if (what != NotificationPredelete) return;
            foreach (StandardMaterial3D material in _jetMaterials) material?.Dispose();
            foreach (StandardMaterial3D material in _jetHaloMaterials) material?.Dispose();
            foreach (StandardMaterial3D material in new[] { _engineMaterial, _panelMaterial, _flameMaterial, _engineHaloMaterial, _trailMaterial }) material?.Dispose();
        }

        public override void _ExitTree()
        {
            SceneryDetail.Changed -= ApplyDetail;
        }

        private void ApplyDetail(float level)
        {
            // PLAIN and LOW use the original Build 16 hulls.
            int detail = Mathf.Clamp(Mathf.RoundToInt(level * 4) - 1, 0, 3);
            if (detail == _detail) return;
            _detail = detail;

            var paint = new MeshPart { Detail = detail };
            var glass = new MeshPart { Detail = detail };
            var lines = new MeshPart { Detail = detail };
            var panels = new MeshPart { Detail = detail };
            _shape.Hull(paint, glass, lines, panels);
            if (detail > 0)
            {
                paint.Side = lines.Side = panels.Side = 1;
                HullDetail.Build(_shape, paint, panels);
            }

            Color accent = _shape.Accent;
            // Given back at once (the mesh keeps what it needs), so nothing of a car waits for C# to clean it up later.
            using var paintMaterial = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Metallic = 0.1f, Roughness = 0.62f };
            using var glassMaterial = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Metallic = 0.55f, Roughness = 0.14f };
            using var lineMaterial = new StandardMaterial3D { AlbedoColor = accent * 0.25f, EmissionEnabled = true, Emission = accent, EmissionEnergyMultiplier = 1.25f };
            _panelMaterial ??= new StandardMaterial3D { AlbedoColor = accent * 0.35f, EmissionEnabled = true, Emission = accent, Roughness = 0.35f };

            using var mesh = new ArrayMesh();
            paint.AddTo(mesh, paintMaterial);
            glass.AddTo(mesh, glassMaterial);
            lines.AddTo(mesh, lineMaterial);
            panels.AddTo(mesh, _panelMaterial);
            if (_hull == null)
            {
                _hull = AddMesh("Hull", mesh, null, true);
            }
            else
            {
                // Keep race paint overrides, ghost visibility and live engine state.
                using var old = (ArrayMesh)_hull.Mesh;
                TriangleCount += CountTriangles(mesh) - CountTriangles(old);
                _hull.Mesh = mesh;
                for (int j = 0; j < _shape.Jets.Length; j++)
                {
                    PositionJet(j, GetNode<MeshInstance3D>($"Jet{j}"));
                }
            }

            Finish(paintMaterial);
            if (_hull.GetSurfaceOverrideMaterial(0) is StandardMaterial3D tinted) Finish(tinted);

            void Finish(StandardMaterial3D material)
            {
                material.Roughness = detail == 0 ? 0.62f : 0.49f - 0.055f * detail;
                material.Metallic = 0.1f + 0.055f * detail;
                material.ClearcoatEnabled = detail >= 2;
                material.Clearcoat = detail == 3 ? 0.55f : 0.28f;
                material.ClearcoatRoughness = 0.22f;
                if (_shape.Glitter)
                {
                    material.Metallic = 0.28f;
                    material.Roughness = 0.235f;
                    material.ClearcoatEnabled = detail > 0;
                    material.Clearcoat = 0.85f;
                    material.ClearcoatRoughness = 0.14f;
                    material.NextPass = detail > 0 ? GlitterCoat : null;
                }
            }
        }

        // Object-space flakes stay in the paint as the car moves. Fade subpixel
        // glints on distant opponents and leave the base material available for race tints.
        private static ShaderMaterial _glitterCoat;
        private static ShaderMaterial GlitterCoat => _glitterCoat ??= new ShaderMaterial
        {
            Shader = new Shader
            {
                Code = """
                    shader_type spatial;
                    render_mode blend_add, unshaded, depth_draw_never, shadows_disabled;
                    varying vec3 local_position;
                    void vertex()
                    {
                        local_position = VERTEX;
                    }
                    void fragment()
                    {
                        vec3 pos = local_position * 34.0;
                        vec3 cell = fract(floor(pos) * vec3(0.1031, 0.1030, 0.0973));
                        cell += dot(cell, cell.yxz + 33.33);
                        vec3 seed = fract((cell.xxy + cell.yxx) * cell.zyx);
                        float dist = length(fract(pos) - (0.22 + seed * 0.56));
                        float pixel = max(length(dFdx(pos)), length(dFdy(pos)));
                        float fleck = 1.0 - smoothstep(0.09, 0.19 + min(pixel, 0.28) * 0.5, dist);
                        float angle = dot(NORMAL, VIEW) * 10.0 + seed.x * 31.4;
                        float flash = pow(max(cos(angle), 0.0), 8.0);
                        float paint = smoothstep(0.35, 0.7, max(COLOR.r, COLOR.b));
                        ALBEDO = mix(vec3(0.6, 0.9, 1.0), vec3(1.0, 0.76, 0.92), seed.y);
                        ALPHA = paint * fleck * (0.24 + 0.76 * flash) * (1.0 - smoothstep(0.32, 1.0, pixel));
                    }
                    """
            }
        };

        internal static float WingTipZ => Z(200);

        /// <summary>The Kingfisher's own hull, for CarShape.Kingfisher.</summary>
        internal static void KingfisherHull(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            // --- Dark wing: outline from the nose, round the tip, to the rear notch.
            Vector3[] wing =
            {
                P(0, 355.6f, 0.0f), P(46.4f, 306, 0.0f), P(131.2f, 262.8f, 0.0f), P(160, 194, 0.0f),
                P(104, 218, 0.0f), P(51.2f, 181.2f, 0.0f), P(0, 200.4f, 0.0f),
            };
            // --- Pale body: same number of points, so the two outlines pair up.
            Vector3[] body =
            {
                P(0, 342.8f, 0.07f), P(41.6f, 288.4f, 0.17f), P(100.8f, 258, 0.13f), P(118, 217.5f, 0.07f),
                P(88, 224.4f, 0.14f), P(38.4f, 194, 0.16f), P(0, 214.8f, 0.2f),
            };

            // --- Flat keel underneath, paired with the wing outline too.
            Vector3[] keel =
            {
                new Vector3(0.0f, -0.2f, -1.4f), new Vector3(0.33f, -0.2f, -0.6f), new Vector3(0.85f, -0.2f, 0.05f), new Vector3(0.98f, -0.18f, 0.35f),
                new Vector3(0.75f, -0.2f, 0.45f), new Vector3(0.4f, -0.2f, 1.35f), new Vector3(0.0f, -0.2f, 1.1f),
            };

            Vector3[] inset = Inset(wing, LineWidth);
            Vector3[] skirt = Inset(body, -0.035f);
            var up = Vector3.Up;
            var lift = new Vector3(0.0f, 0.03f, 0.0f);

            for (int side = -1; side <= 1; side += 2)
            {
                paint.Side = glass.Side = lines.Side = panels.Side = side;
                for (int i = 0; i < 6; i++)
                {
                    int j = i + 1;
                    Vector3 outward = Outward(wing[i], wing[j]);

                    // Glowing edge line: a thin strip on top and the edge itself.
                    lines.Quad(wing[i] + lift, wing[j] + lift, inset[j] + lift, inset[i] + lift, up, Cyan);
                    lines.Quad(wing[i] + lift, wing[j] + lift, wing[j] - lift, wing[i] - lift, outward, Cyan);

                    // Keep the swept wing below the lift jets.
                    Color tone = i % 2 == 0 ? Navy : Navy.Lerp(NavyDark, 0.35f);
                    paint.Quad(inset[i] + lift, inset[j] + lift, Low(skirt[j]), Low(skirt[i]), up, tone);
                    if (paint.Detail == 0)
                    {
                        paint.Quad(body[i], body[j], Low(skirt[j]), Low(skirt[i]), Outward(body[i], body[j]) + up * 0.3f, PaleShade);
                    }
                    else
                    {
                        paint.Tri(Low(skirt[i]), Low(skirt[j]), lift, up, Navy);
                    }

                    // Underside: out to a flat keel.
                    Vector3 k0 = keel[i], k1 = keel[j];
                    paint.Quad(wing[i] - lift, wing[j] - lift, k1, k0, Vector3.Down + outward * 0.2f, NavyDark);
                    paint.Tri(k0, k1, new Vector3(0.0f, -0.23f, 0.35f), Vector3.Down, Dark);
                }

                // Hover strip along the belly, seen on jumps.
                lines.Quad(new Vector3(0.22f, -0.235f, -0.35f), new Vector3(0.34f, -0.235f, -0.35f), new Vector3(0.34f, -0.235f, 0.75f), new Vector3(0.22f, -0.235f, 0.75f), Vector3.Down, Cyan);

                if (paint.Detail == 0)
                {
                    BuildDeck(paint, body);
                    BuildCanopy(glass, lines, paint);
                }
                else
                {
                    RoundedDeck(paint, glass, lines);
                }
                BuildPanels(panels, paint);
                BuildTailBlock(paint);
            }

            paint.Side = 1;
            HullDetail.Vent(paint, panels, new Vector3(0, 0.454f, 1.04f),
                Vector3.Right * 0.20f, new Vector3(0, -0.033f, 0.19f));
            BuildNozzles(paint);
            BuildJetPods(paint);
        }

        /// <summary>The faceted top of the pale body (one half).</summary>
        private static void RoundedDeck(MeshPart paint, MeshPart glass, MeshPart lines)
        {
            Vector3[][] shell =
            {
                HullKit.Half(-1.94f, 0.076f, 0.04f, 0.07f, 0.06f, 0.046f, 0.04f, 0.01f),
                HullKit.Half(-1.19f, 0.221f, 0.20f, 0.18f, 0.34f, 0.091f, 0.27f, 0.01f),
                HullKit.Half(-0.63f, 0.328f, 0.35f, 0.265f, 0.615f, 0.131f, 0.55f, 0.01f),
                HullKit.Half( 0.08f, 0.42f, 0.47f, 0.34f, 1.18f, 0.199f, 1.05f, 0.01f),
                HullKit.Half( 0.55f, 0.44f, 0.55f, 0.40f, 1.29f, 0.224f, 1.17f, 0.01f),
                HullKit.Half( 1.01f, 0.39f, 0.48f, 0.36f, 1.03f, 0.185f, 0.9f, 0.01f),
                HullKit.Half( 1.45f, 0.23f, 0.34f, 0.221f, 0.62f, 0.152f, 0.51f, 0.01f)
            };
            var skin = HullLoft.Body(paint, shell, false, (i, k) => k < 2 ? Pale : PaleShade);
            skin.Trim(lines, 1, 4, 0.82f, Vector3.Up, 0.035f);
            if (paint.Side == 1)
            {
                HullLoft.Bubble(glass, 0, -0.26f, 0.343f, 0.93f, 0.364f, 0.337f,
                    new Color("#17405c"), 0.107f);
            }
        }

        private static void BuildDeck(MeshPart paint, Vector3[] b)
        {
            var up = Vector3.Up;
            var spine = new Vector3(0.0f, 0.25f, Z(312));
            var canopySide = new Vector3(0.36f, 0.33f, Z(272.4f));
            var canopyRear = new Vector3(0.27f, 0.42f, Z(234));
            var shoulder = new Vector3(0.63f, 0.40f, Z(244));
            var boom = new Vector3(0.56f, 0.40f, Z(208));
            var spineRear = new Vector3(0.0f, 0.44f, Z(234));

            paint.Tri(b[0], spine, b[1], up, Pale);
            paint.Tri(spine, canopySide, b[1], up, Pale.Lerp(PaleShade, 0.3f));
            paint.Tri(b[1], canopySide, shoulder, up, Pale);
            paint.Tri(b[1], shoulder, b[2], up, Pale.Lerp(PaleShade, 0.2f));
            paint.Tri(b[2], shoulder, b[4], up, Pale);
            paint.Tri(b[2], b[4], b[3], up, Pale.Lerp(PaleShade, 0.35f));
            paint.Tri(shoulder, boom, b[4], up, Pale.Lerp(PaleShade, 0.15f));
            paint.Tri(b[4], boom, b[5], up, Pale.Lerp(PaleShade, 0.4f));
            paint.Tri(canopySide, canopyRear, shoulder, up, PaleShade);
            paint.Tri(canopyRear, boom, shoulder, up, Pale);
            paint.Tri(canopyRear, spineRear, b[6], up, PaleShade);
            paint.Tri(canopyRear, b[6], boom, up, PaleShade.Lerp(Gunmetal, 0.3f));
            paint.Tri(boom, b[6], b[5], up, PaleShade);

            // Details laid just above the facets: an intake beside the canopy and panel seams.
            Inlay(paint, canopySide, shoulder, canopyRear, 0.62f, Dark);
            Seam(paint, b[1], canopySide, shoulder, 0.55f, 0.55f, 0.95f);
            Seam(paint, b[2], shoulder, b[4], 0.45f, 0.45f, 1.0f);
            Seam(paint, b[1], shoulder, b[2], 0.5f, 0.5f, 1.0f);
        }

        /// <summary>A smaller copy of a facet, sitting on it in another colour.</summary>
        private static void Inlay(MeshPart paint, Vector3 a, Vector3 b, Vector3 c, float size, Color color)
        {
            Vector3 m = (a + b + c) / 3.0f;
            Vector3 raise = UpNormal(a, b, c) * 0.008f;
            paint.Tri(m + (a - m) * size + raise, m + (b - m) * size + raise, m + (c - m) * size + raise, Vector3.Up, color);
        }

        /// <summary>A thin dark line across facet a-b-c, from a point on edge a-b to a point on edge a-c.</summary>
        private static void Seam(MeshPart paint, Vector3 a, Vector3 b, Vector3 c, float alongB, float alongC, float reach)
        {
            Vector3 raise = UpNormal(a, b, c) * 0.006f;
            Vector3 p = a.Lerp(b, alongB) + raise, q = p.Lerp(a.Lerp(c, alongC) + raise, reach);
            Vector3 across = (q - p).Cross(raise).Normalized() * 0.009f;
            paint.Quad(p - across, q - across, q + across, p + across, Vector3.Up, Gunmetal);
        }

        private static Vector3 UpNormal(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = (b - a).Cross(c - a).Normalized();
            return n.Y < 0.0f ? -n : n;
        }

        private static void BuildCanopy(MeshPart glass, MeshPart lines, MeshPart paint)
        {
            var front = new Vector3(0.0f, 0.24f, Z(310.8f));
            var side = new Vector3(0.33f, 0.36f, Z(272.4f));
            var rear = new Vector3(0.24f, 0.44f, Z(234));
            var rearMid = new Vector3(0.0f, 0.44f, Z(234));
            var peak = new Vector3(0.0f, 0.68f, Z(262));
            var peakSide = new Vector3(0.13f, 0.62f, Z(256));
            var tail = new Vector3(0.0f, 0.62f, Z(241));
            var up = Vector3.Up;
            var glass1 = new Color("#17405c");
            var glass2 = new Color("#123754");
            var glass3 = new Color("#0c2539");

            glass.Tri(front, peak, side, up, glass1);
            glass.Tri(peak, peakSide, side, up, glass2);
            glass.Tri(side, peakSide, rear, up + Vector3.Right, glass3);
            glass.Tri(peak, tail, peakSide, up, glass1);
            glass.Tri(peakSide, tail, rear, up + Vector3.Back, glass2);
            glass.Tri(tail, rearMid, rear, Vector3.Back + up, glass2);
            HullDetail.Rail(paint, peak, peakSide, up);
            HullDetail.Rail(paint, peakSide, side, up + Vector3.Right);
            HullDetail.Rail(paint, peakSide, rear, up + Vector3.Right);

            // Glowing trim round the base.
            Vector3 raise = new Vector3(0.0f, 0.018f, 0.0f);
            Vector3 wide = new Vector3(0.05f, -0.05f, 0.0f);
            front += raise;
            side += raise;
            rear += raise;
            rearMid += raise;
            var frontOut = front + new Vector3(0.0f, -0.045f, -0.12f);
            Vector3 down = new Vector3(0.0f, -0.05f, 0.0f);
            lines.Quad(front, side, side + down, front + down, Vector3.Left, Cyan); // inner lip, so there is no gap to see under
            lines.Quad(side, rear, rear + down, side + down, Vector3.Left, Cyan);
            lines.Quad(front, side, side + wide, frontOut, up, Cyan);
            lines.Quad(side, rear, rear + wide + new Vector3(0, 0, 0.04f), side + wide, up, Cyan);
            lines.Quad(rear, rearMid, rearMid + new Vector3(0.0f, -0.05f, 0.05f), rear + wide + new Vector3(0, 0, 0.04f), up, Cyan);
        }

        private static void BuildPanels(MeshPart panels, MeshPart paint)
        {
            // The two bright flaps near the tail, raised off the deck like air brakes.
            Vector3 a = P(99.2f, 235.6f, 0.17f), b = P(112, 214.8f, 0.13f), c = P(76.8f, 203.6f, 0.23f), d = P(59.2f, 224.4f, 0.34f);
            panels.Quad(a, b, c, d, Vector3.Up, Cyan);
            if (paint.Detail >= 2)
            {
                // Split the luminous brake panel along its two original triangles.
                int ribs = paint.Detail == 3 ? 5 : 3;
                for (int i = 1; i < ribs; i++)
                {
                    float t = (float)i / ribs;
                    Vector3 bend = a.Lerp(c, t);
                    HullDetail.Rail(paint, a.Lerp(b, t), bend, Vector3.Up, 0.015f);
                    HullDetail.Rail(paint, bend, d.Lerp(c, t), Vector3.Up, 0.015f);
                }
            }
            var under = new Vector3(0.0f, -0.065f, 0.0f);
            paint.Quad(a + under, b + under, c + under, d + under, Vector3.Down, Dark);
            Vector3 centre = (a + b + c + d) * 0.25f;
            Vector3[] q = { a, b, c, d };
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = q[i], n = q[(i + 1) % 4];
                paint.Quad(p, n, n + under, p + under, (p + n) * 0.5f - centre, Dark);
            }
        }

        private static void BuildTailBlock(MeshPart paint)
        {
            // Gunmetal engine block on the centre line.
            Vector3 a = new Vector3(0.0f, 0.50f, Z(227.6f)), b = new Vector3(0.24f, 0.50f, Z(227.6f));
            Vector3 c = new Vector3(0.36f, 0.42f, Z(213.2f)), d = new Vector3(0.0f, 0.40f, Z(202));
            var up = Vector3.Up;
            paint.Quad(a, b, c, d, up, Gunmetal);
            Vector3 drop = new Vector3(0.0f, -0.4f, 0.0f);
            paint.Quad(b, c, c + drop, b + drop, Vector3.Right, Gunmetal);
            paint.Quad(c, d, d + drop, c + drop, Vector3.Back, Gunmetal.Lerp(Dark, 0.5f));
            paint.Quad(a, b, b + drop, a + drop, Vector3.Forward, Gunmetal);
        }

        private static void BuildNozzles(MeshPart paint)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 c = new Vector3(NozzleCentre.X * side, NozzleCentre.Y, NozzleCentre.Z);
                int n = paint.Sides(8);
                for (int i = 0; i < n; i++)
                {
                    Vector3 d0 = Around(i, n), d1 = Around(i + 1, n);
                    Vector3 mid = d0 + d1;
                    float r = NozzleRadius;
                    Vector3 front = new Vector3(0, 0, -0.7f), waist = new Vector3(0, 0, -0.14f);
                    paint.Quad(c + front + d0 * r * 0.8f, c + front + d1 * r * 0.8f, c + waist + d1 * r * 1.12f, c + waist + d0 * r * 1.12f, mid, Gunmetal);
                    paint.Quad(c + waist + d0 * r * 1.12f, c + waist + d1 * r * 1.12f, c + d1 * r, c + d0 * r, mid, Gunmetal.Lerp(Dark, 0.4f));
                    // Rim and inside wall.
                    paint.Quad(c + d0 * r, c + d1 * r, c + d1 * r * 0.82f, c + d0 * r * 0.82f, Vector3.Back, Gunmetal.Lerp(Colors.White, 0.2f));
                    paint.Quad(c + d0 * r * 0.82f, c + d1 * r * 0.82f, c + waist + d1 * r * 0.75f, c + waist + d0 * r * 0.75f, -mid, Dark);
                }
            }
        }

        internal static Basis JetBasis(int index)
        {
            float outward = index % 2 == 0 ? 1.0f : -1.0f;
            return new Basis(Vector3.Right, JetTilt) * new Basis(Vector3.Back, outward * 0.12f);
        }

        private static void BuildJetPods(MeshPart paint)
        {
            int n = paint.Sides(12);
            for (int j = 0; j < 4; j++)
            {
                // A low blister: its open end faces up and back with the jet disc in it,
                // and the cowl runs forward down to the wing.
                var t = new Transform3D(JetBasis(j), JetPositions[j]);
                Vector3 axis = t.Basis.Y;
                for (int i = 0; i < n; i++)
                {
                    Vector3 d0 = Flat(i, n), d1 = Flat(i + 1, n);
                    float r = JetRadius;
                    Vector3 lip = new Vector3(0.0f, 0.03f, 0.0f);
                    Vector3 rim0 = t * (d0 * r * 1.22f), rim1 = t * (d1 * r * 1.22f);
                    Vector3 mid = d0 + d1;
                    paint.Quad(rim0, rim1, CowlFoot(j, d1), CowlFoot(j, d0), mid + Vector3.Up * 0.8f, mid.Z < -0.5f ? Navy.Lerp(PaleShade, 0.12f) : Navy);
                    paint.Quad(rim0, rim1, t * (d1 * r * 1.1f + lip), t * (d0 * r * 1.1f + lip), axis + t.Basis * mid, PaleShade);
                    paint.Quad(t * (d0 * r * 1.1f + lip), t * (d1 * r * 1.1f + lip), t * (d1 * r), t * (d0 * r), axis - t.Basis * mid * 0.3f, Dark);
                }
            }
        }

        /// <summary>Where a jet's cowl meets the wing: a teardrop, longer toward the nose.</summary>
        private static Vector3 CowlFoot(int jet, Vector3 d)
        {
            Vector3 c = JetPositions[jet];
            float x = c.X + d.X * JetRadius * 1.15f;
            float z = c.Z + d.Z * JetRadius * 1.15f;
            if (d.Z < 0.0f)
            {
                // Run forward along the wing's edge, which is swept more at the front pair.
                float forward = -d.Z * JetRadius * 1.5f;
                z -= forward;
                x -= Mathf.Sign(c.X) * forward * (jet < 2 ? 0.9f : 0.3f);
            }

            return new Vector3(x, Sweep(x), z);
        }

        private void BuildJets()
        {
            const int n = 16;
            float radius = _shape.JetRadius;
            var disc = new MeshPart();
            var halo = new MeshPart();
            for (int i = 0; i < n; i++)
            {
                Vector3 d0 = Flat(i, n), d1 = Flat(i + 1, n);
                disc.Tri(Vector3.Zero, d0 * radius, d1 * radius, Vector3.Up, Colors.White);
                halo.Fade(Vector3.Zero, d0 * radius * 3.0f, d1 * radius * 3.0f, 1.0f, 0.0f, 0.0f);
            }

            using var discMesh = new ArrayMesh();
            disc.AddTo(discMesh, null);
            using var haloMesh = new ArrayMesh();
            halo.AddTo(haloMesh, null);

            for (int j = 0; j < 4; j++)
            {
                _jetMaterials[j] = new StandardMaterial3D { EmissionEnabled = true, Roughness = 1.0f, MetallicSpecular = 0.1f } /* no sun glint, or an idle jet looks lit */;
                _jetHaloMaterials[j] = GlowMaterial();
                var discNode = AddMesh($"Jet{j}", discMesh, _jetMaterials[j], false);
                _jetHalos[j] = AddMesh($"JetHalo{j}", haloMesh, _jetHaloMaterials[j], false);
                PositionJet(j, discNode);
            }
        }

        private void PositionJet(int j, MeshInstance3D disc)
        {
            var t = new Transform3D(_shape.JetOrientation(j, _detail), _shape.JetMount(j, _detail));
            disc.Transform = t.TranslatedLocal(new Vector3(0, 0.005f, 0));
            _jetHalos[j].Transform = t.TranslatedLocal(new Vector3(0, 0.06f, 0));
        }

        private void BuildExhaust()
        {
            const int n = 16;
            bool decorated = _shape.ExhaustStyle != NozzleStyle.Standard;
            var disc = new MeshPart();
            var halo = new MeshPart();
            var flame = new MeshPart();
            if (decorated)
            {
                foreach (CarNozzle nozzle in _shape.Nozzles)
                {
                    ExhaustTrim.Glow(disc, _shape.ExhaustStyle, nozzle);
                }
            }
            for (int i = 0; i < n; i++)
            {
                Vector3 d0 = Around(i, n), d1 = Around(i + 1, n);
                foreach (CarNozzle nozzle in _shape.Nozzles)
                {
                    float nr = nozzle.Radius * 0.8f;
                    var stretch = new Vector3(nozzle.Stretch.X, nozzle.Stretch.Y, 1.0f);
                    var spread = new Vector3(0.352f, 0.352f, 0.0f); // how far the glow reaches past the rim
                    Vector3 c = nozzle.Centre - new Vector3(0, 0, 0.08f);
                    if (!decorated)
                    {
                        disc.Tri(c, c + d0 * stretch * nr, c + d1 * stretch * nr, Vector3.Back, Colors.White);
                    }
                    // Keep the additive halo behind Starling's recessed face.
                    Vector3 h = c + Vector3.Back * (_shape.ExhaustStyle == NozzleStyle.Star ? 0.1f : 0.12f);
                    halo.Fade(h, h + d0 * (stretch * nr + spread), h + d1 * (stretch * nr + spread), 1.0f, 0.0f, 0.0f);
                }

                // Keep the plume inside the opening so the rim reads at full throttle.
                float r = NozzleRadius * (_shape.ExhaustStyle switch
                {
                    NozzleStyle.Heart => 0.42f,
                    NozzleStyle.Star => 0.32f,
                    _ => 0.8f
                });

                // Flame: a bright inner cone inside a soft outer one, one metre long before scaling.
                AddCone(flame, d0, d1, r * 0.9f, 1.0f, 0.5f);
                AddCone(flame, d0, d1, r * 0.5f, 0.6f, 0.9f);
            }

            _engineMaterial = new StandardMaterial3D { AlbedoColor = decorated ? _shape.Flame : _shape.Accent, EmissionEnabled = true };
            _engineHaloMaterial = GlowMaterial();
            _flameMaterial = GlowMaterial();
            _trailMaterial = GlowMaterial();

            using var discMesh = new ArrayMesh();
            disc.AddTo(discMesh, null);
            AddMesh("EngineGlow", discMesh, _engineMaterial, false);
            using var haloMesh = new ArrayMesh();
            halo.AddTo(haloMesh, null);
            AddMesh("EngineHalo", haloMesh, _engineHaloMaterial, false);

            using var flameMesh = new ArrayMesh();
            flame.AddTo(flameMesh, null);
            for (int k = 0; k < _flames.Length; k++)
            {
                _flames[k] = AddMesh($"Flame{k}", flameMesh, _flameMaterial, false);
                _flames[k].Position = _shape.Nozzles[k].Centre - new Vector3(0.0f, 0.0f, 0.04f);
            }

            // The five thin light trails from the cover. They stretch with speed.
            var trail = new MeshPart();
            for (int i = -2; i <= 2; i++)
            {
                float x = i * _shape.TrailGap, w = 0.018f;
                Vector3 a = new Vector3(x - w, 0, 0), b = new Vector3(x + w, 0, 0), back = new Vector3(0, 0, 1.0f);
                trail.Fade(a, b, b + back, 1.0f, 1.0f, 0.0f);
                trail.Fade(a, b + back, a + back, 1.0f, 0.0f, 0.0f);
            }

            using var trailMesh = new ArrayMesh();
            trail.AddTo(trailMesh, null);
            _trails = AddMesh("Trails", trailMesh, _trailMaterial, false);
            _trails.Position = new Vector3(0, decorated ? -0.18f : 0, _shape.RearZ - 0.1f);
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private static void AddCone(MeshPart part, Vector3 d0, Vector3 d1, float radius, float length, float alpha)
        {
            var tip = new Vector3(0.0f, 0.0f, length);
            Vector3 bulge = new Vector3(0.0f, 0.0f, length * 0.25f);
            part.Fade(d0 * radius * 0.8f, d1 * radius * 0.8f, bulge + d1 * radius, alpha, alpha, alpha * 0.7f);
            part.Fade(d0 * radius * 0.8f, bulge + d1 * radius, bulge + d0 * radius, alpha, alpha * 0.7f, alpha * 0.7f);
            part.Fade(bulge + d0 * radius, bulge + d1 * radius, tip, alpha * 0.7f, alpha * 0.7f, 0.0f);
        }

        private MeshInstance3D AddMesh(string name, ArrayMesh mesh, Material material, bool shadow)
        {
            var node = new MeshInstance3D
            {
                Name = name,
                Mesh = mesh,
                MaterialOverride = material,
                CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(node);
            TriangleCount += CountTriangles(mesh);
            return node;
        }

        private static int CountTriangles(ArrayMesh mesh)
        {
            int count = 0;
            for (int s = 0; s < mesh.GetSurfaceCount(); s++)
            {
                count += mesh.SurfaceGetArrayLen(s) / 3;
            }
            return count;
        }

        /// <summary>Unlit, see-through, adds light to whatever is behind it.</summary>
        private static StandardMaterial3D GlowMaterial()
        {
            return new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BlendMode = BaseMaterial3D.BlendModeEnum.Add,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                VertexColorUseAsAlbedo = true,
                DisableFog = true,
            };
        }

        private static Vector3 Around(int i, int n)
        {
            float a = Mathf.Tau * (i + 0.5f) / n;
            return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.0f);
        }

        private static Vector3 Flat(int i, int n)
        {
            float a = Mathf.Tau * i / n;
            return new Vector3(Mathf.Cos(a), 0.0f, Mathf.Sin(a));
        }

        private static Vector3 Low(Vector3 p)
        {
            return new Vector3(p.X, Sweep(p.X) + 0.02f, p.Z);
        }

        /// <summary>Level direction pointing away from the craft across an outline edge (right-hand half).</summary>
        private static Vector3 Outward(Vector3 a, Vector3 b)
        {
            // Outlines run nose -> tip -> tail on the +X side.
            Vector3 along = b - a;
            return new Vector3(-along.Z, 0.0f, along.X).Normalized() * -1.0f;
        }

        /// <summary>Move a half outline inward by a distance (negative = outward), mitred at the corners.</summary>
        private static Vector3[] Inset(Vector3[] half, float distance)
        {
            var result = new Vector3[half.Length];
            for (int i = 0; i < half.Length; i++)
            {
                Vector3 previous = i > 0 ? half[i - 1] : new Vector3(-half[1].X, half[1].Y, half[1].Z);
                int last = half.Length - 1;
                Vector3 next = i < last ? half[i + 1] : new Vector3(-half[last - 1].X, half[last - 1].Y, half[last - 1].Z);
                Vector3 n0 = Outward(previous, half[i]), n1 = Outward(half[i], next);
                Vector3 mitre = (n0 + n1).Normalized();
                float scale = 1.0f / Mathf.Max(mitre.Dot(n0), 0.35f);
                result[i] = half[i] - mitre * distance * scale;
            }

            return result;
        }

        /// <summary>
        /// Collects triangles for one material. Flat faces are given a
        /// rough outward direction and is flipped to match, so nothing ends up
        /// inside out, on either side of the mirror line.
        /// </summary>
        internal sealed class MeshPart
        {
            /// <summary>1 = as given, -1 = mirrored to the left half.</summary>
            public int Side { get; set; } = 1;
            public int Detail { get; init; }
            public int Sides(int original) => original * (Detail + 1);

            private readonly List<Vector3> _points = new List<Vector3>();
            private readonly List<Vector3> _normals = new List<Vector3>();
            private readonly List<Color> _colors = new List<Color>();

            // Loft grids run clockwise round the body and from nose to tail.
            // Mirroring the grid also reverses its winding.
            public void SmoothQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Color color)
            {
                Vector3 mirror = new Vector3(Side, 1, 1);
                if (Side < 0)
                {
                    (b, d) = (d, b);
                    (nb, nd) = (nd, nb);
                }
                Add(a * mirror, na * mirror, color);
                Add(b * mirror, nb * mirror, color);
                Add(c * mirror, nc * mirror, color);
                Add(a * mirror, na * mirror, color);
                Add(c * mirror, nc * mirror, color);
                Add(d * mirror, nd * mirror, color);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color color)
            {
                Tri(a, b, c, outward, color);
                Tri(a, c, d, outward, color);
            }

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Color color)
            {
                a.X *= Side;
                b.X *= Side;
                c.X *= Side;
                outward.X *= Side;
                Vector3 normal = (b - a).Cross(c - a);
                if (normal.LengthSquared() < (Detail == 0 ? 1e-9f : 1e-13f))
                {
                    return; // no area
                }

                normal = normal.Normalized();
                if (normal.Dot(outward) < 0.0f)
                {
                    normal = -normal;
                    (b, c) = (c, b);
                }

                // Godot's front faces are clockwise.
                Add(a, normal, color);
                Add(c, normal, color);
                Add(b, normal, color);
            }

            /// <summary>A white triangle with its own opacity at each corner, for glow effects.</summary>
            public void Fade(Vector3 a, Vector3 b, Vector3 c, float alphaA, float alphaB, float alphaC)
            {
                Add(a, Vector3.Up, new Color(1, 1, 1, alphaA));
                Add(b, Vector3.Up, new Color(1, 1, 1, alphaB));
                Add(c, Vector3.Up, new Color(1, 1, 1, alphaC));
            }

            public void AddTo(ArrayMesh mesh, Material material)
            {
                SafeMesh.Add(mesh, _points.ToArray(), _normals.ToArray(), _colors.ToArray());
                mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, material);
            }

            private void Add(Vector3 point, Vector3 normal, Color color)
            {
                _points.Add(point);
                _normals.Add(normal);
                _colors.Add(color);
            }
        }
    }
}
