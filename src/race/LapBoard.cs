using Godot;

namespace HoverRacer
{
    /// <summary>
    /// A lit board over the start line that shows which lap you start when
    /// you cross the line. It is dark until the first lap is nearly done, then
    /// reads LAP 2, LAP 3 and so on.
    /// </summary>
    public partial class LapBoard : Node3D
    {
        private const float Width = 13.0f;
        private const float Height = 4.4f;
        private const float OnLights = 7.1f;     // just above the start lights' crossbar
        private const float OnNameSign = 12.1f;  // on the big maps: on top of the sign with the track's name
        private static readonly Color Lit = new Color(1.0f, 0.9f, 0.3f);

        private Label3D _text;
        private int _shown;

        public static LapBoard Build(TrackPath track)
        {
            // Faces back down the track, like the start lights. The name signs of Riviera Keys,
            // Icefall Pass and Redbark Hollow stand three samples past the line.
            bool nameSign = track.NightCity || track.Coast || track.Snow || track.Forest || track.Scrap;
            var board = new LapBoard { Name = "LapBoard", Transform = track.SpawnTransform(track.Coast || track.Snow || track.Forest || track.Scrap ? 3 : 0, 0.0f) };
            var middle = new Vector3(0.0f, (nameSign ? OnNameSign : OnLights) + Height * 0.5f, 0.0f);
            board.AddBox(new Vector3(Width + 0.4f, Height + 0.4f, 0.4f), middle, new Color(0.2f, 0.85f, 1.0f), true);
            board.AddBox(new Vector3(Width, Height, 0.5f), middle, new Color(0.015f, 0.02f, 0.035f), false);

            board._text = new Label3D
            {
                Position = middle + new Vector3(0.0f, 0.0f, 0.3f),
                FontSize = 256,
                PixelSize = 0.0165f,
                OutlineSize = 0,
                Modulate = Lit,
                Shaded = false,
                DoubleSided = false,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
                AlphaCut = Label3D.AlphaCutMode.Disabled,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            board.AddChild(board._text);
            return board;
        }

        /// <summary>Show this lap number, or leave the board dark for 0. With a number of laps to race, the last two are named.</summary>
        public void Show(int lap, int laps = 0)
        {
            if (lap != _shown)
            {
                _shown = lap;
                bool last = laps > 1 && lap == laps;
                _text.Text = lap <= 0 ? "" : (laps > 0 && lap > laps ? "FINISH" : (last ? "FINAL LAP" : $"LAP {lap}"));
                _text.PixelSize = _text.Text.Length > 6 ? 0.0115f : 0.0165f;
            }
        }

        private void AddBox(Vector3 size, Vector3 at, Color color, bool unshaded)
        {
            AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = size },
                Position = at,
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = color,
                    Roughness = 0.9f,
                    ShadingMode = unshaded ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerPixel,
                },
            });
        }
    }
}
