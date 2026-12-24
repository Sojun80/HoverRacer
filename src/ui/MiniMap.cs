using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Bottom-left map of the current track, north up, with the craft as an
    /// arrow and a tick at the start line. Hidden on the open floor.
    /// </summary>
    public partial class MiniMap : Control
    {
        private static readonly Color Back = new Color(0.04f, 0.06f, 0.11f, 0.72f);
        private static readonly Color Road = new Color(0.75f, 0.8f, 0.9f, 0.9f);
        private static readonly Color Cyan = new Color(0.3f, 0.95f, 1.0f);
        private static readonly Color StartColor = new Color(1.0f, 0.3f, 0.3f);

        public HoverCraft Craft { get; set; }
        /// <summary>The race whose other cars to show, or null.</summary>
        public Race Race { get; set; }

        private static readonly Color Alternate = new Color(0.2f, 1.0f, 0.6f, 0.9f);
        private Vector2[] _line = new Vector2[0];
        private Vector2[] _branch = new Vector2[0]; // the alternate route, if the track has one
        private Vector2 _min, _max;
        private Vector2 _start, _startDir;

        public void SetTrack(TrackPath track)
        {
            if (track == null || track.Count < 2)
            {
                _line = new Vector2[0];
                Visible = false;
                return;
            }

            Visible = true;
            int step = Mathf.Max(1, track.Count / 300);
            var points = new System.Collections.Generic.List<Vector2>();
            _min = new Vector2(float.MaxValue, float.MaxValue);
            _max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < track.Count; i += step)
            {
                Vector2 q = new Vector2(track.Points[i].X, track.Points[i].Z);
                points.Add(q);
                _min = _min.Min(q);
                _max = _max.Max(q);
            }

            points.Add(points[0]);
            _line = points.ToArray();
            _branch = new Vector2[track.Branch != null ? track.Branch.Count / 5 : 0];
            for (int i = 0; i < _branch.Length; i++)
            {
                Vector3 p = track.Branch.Point(i * (track.Branch.Count - 1) / (_branch.Length - 1));
                _branch[i] = new Vector2(p.X, p.Z);
            }

            _start = new Vector2(track.Points[0].X, track.Points[0].Z);
            _startDir = new Vector2(track.Rights[0].X, track.Rights[0].Z).Normalized();
        }

        public override void _Process(double delta)
        {
            if (Visible)
            {
                QueueRedraw();
            }
        }

        public override void _Draw()
        {
            if (_line.Length < 2)
            {
                return;
            }

            DrawRect(new Rect2(Vector2.Zero, Size), Back, true);
            DrawRect(new Rect2(Vector2.Zero, Size), new Color(Cyan, 0.35f), false, 1.5f);

            var mapped = new Vector2[_line.Length];
            for (int i = 0; i < _line.Length; i++)
            {
                mapped[i] = Map(_line[i]);
            }

            DrawPolyline(mapped, new Color(0, 0, 0, 0.6f), 7.0f, true);
            if (_branch.Length > 1)
            {
                var side = new Vector2[_branch.Length];
                for (int i = 0; i < side.Length; i++)
                {
                    side[i] = Map(_branch[i]);
                }

                DrawPolyline(side, Alternate, 2.5f, true);
            }

            DrawPolyline(mapped, Road, 4.0f, true);

            Vector2 s = Map(_start);
            DrawLine(s - _startDir * 9.0f, s + _startDir * 9.0f, StartColor, 3.0f, true);

            if (Race != null && IsInstanceValid(Race))
            {
                foreach (Racer racer in Race.Racers)
                {
                    if (racer == Race.Player || racer.Left) continue;
                    Vector3 at = racer.Craft.GlobalPosition;
                    DrawCircle(Map(new Vector2(at.X, at.Z)), 6.5f, new Color(0, 0, 0, 0.8f));
                    DrawCircle(Map(new Vector2(at.X, at.Z)), 5.0f, racer.Color);
                }
            }

            if (Craft != null)
            {
                Transform3D xf = Craft.GetGlobalTransformInterpolated();
                Vector2 pos = Map(new Vector2(xf.Origin.X, xf.Origin.Z));
                Vector2 fwd = new Vector2(-xf.Basis.Z.X, -xf.Basis.Z.Z);
                fwd = fwd.LengthSquared() > 1e-4f ? fwd.Normalized() : Vector2.Up;
                Vector2 side = new Vector2(-fwd.Y, fwd.X);
                var arrow = new[] { pos + fwd * 10.0f, pos - fwd * 6.0f + side * 6.0f, pos - fwd * 3.0f, pos - fwd * 6.0f - side * 6.0f };
                DrawColoredPolygon(arrow, Cyan);
                DrawPolyline(new[] { arrow[0], arrow[1], arrow[2], arrow[3], arrow[0] }, Colors.Black, 1.5f, true);
            }
        }

        private Vector2 Map(Vector2 world)
        {
            const float pad = 14.0f;
            Vector2 span = _max - _min;
            float scale = Mathf.Min((Size.X - 2 * pad) / Mathf.Max(span.X, 1.0f), (Size.Y - 2 * pad) / Mathf.Max(span.Y, 1.0f));
            Vector2 centre = (_min + _max) * 0.5f;
            return Size * 0.5f + (world - centre) * scale;
        }
    }
}
