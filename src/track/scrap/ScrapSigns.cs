using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>The boards over a Scrap track's road: its name, the jumps, and which way each route goes. The signs before the turns are in TurnSigns.</summary>
    public static partial class ScrapScenery
    {
        private static void AddSigns(Node3D city, TrackPath path, ScrapTerrain land, List<(Vector2 at, float room)> machines, List<(Vector2 at, float room)> stands, Material painted, Material lit)
        {
            SurfaceTool steel = CoastKit.Begin(), boards = CoastKit.Begin();
            void Board(int i, float from, float to, float height, Color color, string text)
            {
                Transform3D t = path.SpawnTransform(i, 0.0f);
                float middle = (from + to) * 0.5f, size = Mathf.Min(1.75f, (to - from) * 1.25f / text.Length);
                SnowScenery.AddBox(boards, t * CoastKit.Box(new Vector3(middle, height + 1.4f, 0.0f), new Vector3(to - from, 2.4f, 0.5f)), color);
                SnowScenery.AddBox(steel, t * CoastKit.Box(new Vector3(middle, height + 2.85f, 0.0f), new Vector3(to - from + 0.6f, 0.5f, 0.9f)), Rust);
                SnowScenery.AddBox(steel, t * CoastKit.Box(new Vector3(middle, height - 0.05f, 0.0f), new Vector3(to - from + 0.6f, 0.5f, 0.9f)), Rust);
                city.AddChild(new Label3D
                {
                    Text = text, FontSize = 128, PixelSize = size / 96.0f, OutlineSize = 0, Shaded = false, DoubleSided = false, Modulate = new Color(1.0f, 0.95f, 0.85f),
                    Transform = t * new Transform3D(Basis.Identity, new Vector3(middle, height + 1.4f, 0.3f)),
                });
            }

            void Legs(int i, float half, float height)
            {
                foreach (float x in new[] { -half, half }) SnowScenery.AddBox(steel, path.SpawnTransform(i, 0.0f) * CoastKit.Box(new Vector3(x, height * 0.5f - 1.0f, 0.0f), new Vector3(0.9f, height + 2.0f, 0.9f)), Dark);
            }

            void Gantry(int i, float height, Color color, string text)
            {
                i = path.Wrap(i);
                float half = path.HalfWidth(i) + 1.4f;
                Legs(i, half, height + 3.2f);
                Board(i, -half, half, height, color, text);
            }

            var hot = new Color(0.85f, 0.26f, 0.05f);
            Gantry(3, 9.0f, Teal, path.Name.ToUpperInvariant());
            foreach (TrackLedge l in path.Ledges) Gantry(l.Lip - 45, 8.5f, new Color(0.70f, 0.40f, 0.02f), $"JUMP   {l.ClearSpeed}+");
            if (path.Branch != null)
            {
                Gantry(path.BranchFrom - 26, 8.5f, hot, "ALTERNATE ROUTE  >");
                int at = path.Wrap(path.SplitMain - 14);
                float half = path.HalfWidth(at) + 1.0f, middle = half - path.Branch.HalfWidth(0) * 2.0f;
                Board(at, -half, middle - 0.2f, 8.5f, Teal, "HEAP ROAD");
                Board(at, middle + 0.2f, half, 8.5f, hot, path.Branch.Name.ToUpperInvariant());
                Legs(at, half, 11.7f);
            }

            CoastKit.Show(city, "Signs", steel, painted, true);
            CoastKit.Show(city, "Boards", boards, lit);
            TurnSigns.Build(city, path, Ground, Blocked, painted, lit, stands);
            if (path.Branch != null) TurnSigns.Build(city, path.Branch, Ground, Blocked, painted, lit, stands);

            // Where a sign may stand: not on a bridge's edge or a cliff too deep for its legs.
            float? Ground(Vector3 p)
            {
                float g = land.Height(p);
                return p.Y - g > 14.0f ? null : g;
            }

            // On a road or short cut, in a machine, or in front of an engine maker's board.
            bool Blocked(Vector3 p)
            {
                var at = new Vector2(p.X, p.Z);
                foreach (var (middle, room) in machines) if (at.DistanceSquaredTo(middle) < room * room) return true;
                foreach (TrackPath road in path.Branch != null ? new[] { path, path.Branch } : new[] { path })
                {
                    foreach (BrandPlace b in road.Brands)
                    {
                        if (b.Kind != "board") continue;
                        Vector3 board = CoastKit.Beside(road, b.At, b.Side * (road.HalfWidth(b.At) + b.Out + 5.0f), 0.0f);
                        if (at.DistanceSquaredTo(new Vector2(board.X, board.Z)) < 36.0f) return true;
                    }
                }

                return Near(land, p, 0.6f);
            }
        }
    }
}
