using Godot;

namespace HoverRacer
{
    /// <summary>
    /// One wide rear-view mirror across the top of the screen. A second camera
    /// above the craft looks backwards and draws into a small off-screen image,
    /// shown flipped like a real mirror. It renders without anti-aliasing at the
    /// resolution and rate set in craft.cfg ([hud] mirror_resolution and
    /// mirror_every). M (or [hud] mirror=0) turns it off, which removes its cost.
    /// </summary>
    public partial class RearMirror : Control
    {
        public HoverCraft Craft { get; set; }

        // The player's own body is drawn on this layer, which only the mirror leaves out:
        // some cars have wings or engines tall enough to get in its way.
        private const uint OwnCarLayer = 1u << 18;
        private Node3D _hidden;

        private SubViewport _viewport;
        private Camera3D _camera;
        private TextureRect _image;
        private int _frame;
        private int _every = 1;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            _viewport = new SubViewport
            {
                Size = new Vector2I(640, 128),
                Msaa3D = Viewport.Msaa.Disabled,
                RenderTargetUpdateMode = SubViewport.UpdateMode.Once,
                PositionalShadowAtlasSize = 0,
            };
            AddChild(_viewport);
            RenderingServer.ViewportSetMeasureRenderTime(_viewport.GetViewportRid(), true);
            // Wide and short like a real mirror: the field of view is set across the width.
            _camera = new Camera3D { Fov = 70.0f, KeepAspect = Camera3D.KeepAspectEnum.Width, Near = 0.3f, Far = 900.0f, Current = true, CullMask = 0xFFFFF & ~DetailKit.SmallLayer & ~OwnCarLayer };
            _camera.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
            _viewport.AddChild(_camera);

            var frame = new Panel { MouseFilter = MouseFilterEnum.Ignore };
            frame.SetAnchorsPreset(LayoutPreset.FullRect);
            frame.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = new Color(0.02f, 0.03f, 0.06f, 0.9f),
                BorderColor = new Color(0.3f, 0.95f, 1.0f, 0.6f),
                BorderWidthLeft = 3, BorderWidthRight = 3, BorderWidthTop = 3, BorderWidthBottom = 3,
                CornerRadiusBottomLeft = 18, CornerRadiusBottomRight = 18, CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6,
            });
            AddChild(frame);

            _image = new TextureRect
            {
                Texture = _viewport.GetTexture(),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                FlipH = true,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            _image.SetAnchorsPreset(LayoutPreset.FullRect);
            _image.OffsetLeft = 4; _image.OffsetTop = 4; _image.OffsetRight = -4; _image.OffsetBottom = -4;
            AddChild(_image);
        }

        /// <summary>Resolution width (height follows the mirror's shape) and how often it redraws.</summary>
        public void Configure(int width, int every)
        {
            width = Mathf.Clamp(width, 160, 1600);
            _viewport.Size = new Vector2I(width, Mathf.Max(32, Mathf.RoundToInt(width * Size.Y / Mathf.Max(Size.X, 1.0f))));
            _every = Mathf.Clamp(every, 1, 4);
        }

        public void SetOn(bool on)
        {
            Visible = on;
            _viewport.RenderTargetUpdateMode = on ? SubViewport.UpdateMode.Once : SubViewport.UpdateMode.Disabled;
        }

        /// <summary>What the mirror's own picture costs the graphics card a frame, in ms. 0 when it's off.</summary>
        public double GpuTime => Visible ? RenderingServer.ViewportGetMeasuredRenderTimeGpu(_viewport.GetViewportRid()) : 0.0;

        /// <summary>The same for the processor, which has to hand every piece to the graphics card.</summary>
        public double CpuTime => Visible ? RenderingServer.ViewportGetMeasuredRenderTimeCpu(_viewport.GetViewportRid()) : 0.0;

        public override void _Process(double delta)
        {
            if (!Visible || Craft == null)
            {
                return;
            }

            if (_hidden != Craft.Model)
            {
                _hidden = Craft.Model;
                foreach (Node part in _hidden.GetChildren())
                {
                    if (part is MeshInstance3D mesh) mesh.Layers = OwnCarLayer;
                }
            }

            Transform3D xf = Craft.GetGlobalTransformInterpolated();
            Vector3 back = xf.Basis.Z;
            // Tilt with the craft, so on a steep hill the mirror looks along the
            // road behind instead of into it, but never past 30 degrees.
            Vector2 level = new Vector2(back.X, back.Z);
            level = level.LengthSquared() > 1e-4f ? level.Normalized() : new Vector2(0.0f, 1.0f);
            back = new Vector3(level.X, Mathf.Clamp(back.Y, -0.5f, 0.5f), level.Y).Normalized();
            Vector3 eye = xf.Origin + Vector3.Up * 1.6f - back * 0.6f;
            _camera.GlobalTransform = new Transform3D(Basis.Identity, eye).LookingAt(eye + back * 20.0f - Vector3.Up * 1.2f, Vector3.Up);
            if (Craft.RunShare + Craft.PipeShare > 0.01f)
            {
                // On the wall of an ice run or a pipe the mirror leans with the craft, or it would look into the ice.
                Vector3 up = xf.Basis.Y;
                Transform3D onWall = new Transform3D(Basis.Identity, xf.Origin + up * 1.6f - xf.Basis.Z * 0.6f);
                onWall = onWall.LookingAt(onWall.Origin + xf.Basis.Z * 20.0f - up * 1.2f, up);
                _camera.GlobalTransform = _camera.GlobalTransform.InterpolateWith(onWall, Mathf.Clamp((Craft.RunShare + Craft.PipeShare) * 1.5f, 0.0f, 1.0f));
            }

            _frame++;
            if (_frame % _every == 0)
            {
                _viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            }
        }
    }
}
