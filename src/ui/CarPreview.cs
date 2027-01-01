using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The chosen car turning slowly in the menu, with a line about it and bars for how it
    /// drives. The bars come from the same numbers the car drives by, so they follow craft.cfg.
    /// </summary>
    public partial class CarPreview : Control
    {
        private const float TurnSpeed = 0.5f; // radians per second
        private static readonly string[] BarNames = { "Top speed", "Acceleration", "Turning", "Slide boost" };

        private readonly ColorRect[] _bars = new ColorRect[BarNames.Length];
        private const float BarWidth = 420.0f;
        private Node3D _turntable;
        private readonly Dictionary<CarShape, CraftModel> _models = new Dictionary<CarShape, CraftModel>(); // built once each and kept: flipping through the cars makes nothing new
        private CraftModel _shown;
        private Label _name, _about, _engine;
        private BrandLogo _maker;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            var view = new SubViewport
            {
                Size = new Vector2I(760, 420),
                OwnWorld3D = true,
                TransparentBg = true,
                Msaa3D = Viewport.Msaa.Msaa4X,
                RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible,
            };
            var frame = new SubViewportContainer { Size = new Vector2(760, 420), MouseFilter = MouseFilterEnum.Ignore };
            frame.AddChild(view);
            AddChild(frame);

            view.AddChild(new WorldEnvironment
            {
                Environment = new Godot.Environment
                {
                    BackgroundMode = Godot.Environment.BGMode.Color,
                    BackgroundColor = Colors.Black,
                    AmbientLightSource = Godot.Environment.AmbientSource.Color,
                    AmbientLightColor = new Color(0.7f, 0.8f, 1.0f),
                    AmbientLightEnergy = 0.6f,
                    TonemapMode = Godot.Environment.ToneMapper.Filmic,
                },
            });
            view.AddChild(new DirectionalLight3D { LightEnergy = 1.3f, RotationDegrees = new Vector3(-45.0f, -35.0f, 0.0f) });
            var camera = new Camera3D { Fov = 30.0f };
            view.AddChild(camera);
            camera.LookAtFromPosition(new Vector3(0.0f, 3.6f, 9.2f), new Vector3(0.0f, 0.15f, 0.0f), Vector3.Up);
            _turntable = new Node3D { Rotation = new Vector3(0.0f, 0.6f, 0.0f) };
            view.AddChild(_turntable);

            _name = Text("", 40, Colors.White, 0, 425);
            _about = Text("", 22, new Color(1, 1, 1, 0.8f), 0, 480);
            _about.AutowrapMode = TextServer.AutowrapMode.WordSmart; // two lines at most, inside the screen
            _about.Size = new Vector2(655.0f, 0.0f);
            for (int i = 0; i < _bars.Length; i++)
            {
                float y = 551.0f + i * 34.0f;
                Text(BarNames[i], 20, new Color(1, 1, 1, 0.75f), 0, y);
                AddChild(new ColorRect { Position = new Vector2(170, y + 9), Size = new Vector2(BarWidth, 10), Color = new Color(1, 1, 1, 0.14f), MouseFilter = MouseFilterEnum.Ignore });
                _bars[i] = new ColorRect { Position = new Vector2(170, y + 9), Size = new Vector2(0, 10), MouseFilter = MouseFilterEnum.Ignore };
                AddChild(_bars[i]);
            }

            float last = 551.0f + _bars.Length * 34.0f;
            Text("Engine", 20, new Color(1, 1, 1, 0.75f), 0, last);
            _engine = Text("", 20, Colors.White, 170, last);
            AddChild(_maker = new BrandLogo { Position = new Vector2(400, last - 3), Size = new Vector2(0, 34) });
        }

        public void Show(CarProfile car, CraftTuning tuning)
        {
            if (!_models.TryGetValue(car.Shape, out CraftModel model)) _models[car.Shape] = model = new CraftModel(car.Shape);
            if (model != _shown)
            {
                if (_shown != null) _turntable.RemoveChild(_shown);
                _turntable.AddChild(_shown = model);
                model.SetEngine(0.35f, 0.0f, 0.0f, car.Shape.Accent);
            }

            _name.Text = car.Name.ToUpper();
            _about.Text = car.About;
            _engine.Text = car.Engine.Voice.Maker;
            _maker.Show(BrandMark.Find(car.Engine.Voice.Maker.Split(',')[0]));

            float[] levels =
            {
                Mathf.InverseLerp(70.0f, 98.0f, tuning.MaxSpeed + tuning.MomentumMax),
                Mathf.InverseLerp(14.0f, 38.0f, tuning.Acceleration),
                Mathf.InverseLerp(40.0f, 90.0f, Mathf.RadToDeg(tuning.TurnRateAtTopSpeed)),
                Mathf.InverseLerp(6.0f, 28.0f, tuning.BoostPush2 * tuning.BoostTime2),
            };
            for (int i = 0; i < _bars.Length; i++)
            {
                _bars[i].Size = new Vector2(BarWidth * Mathf.Clamp(levels[i], 0.05f, 1.0f), 10);
                _bars[i].Color = car.Shape.Accent.Lightened(0.15f);
            }
        }

        public override void _ExitTree()
        {
            foreach (CraftModel model in _models.Values) if (model != _shown) model.Free();
            _models.Clear();
        }

        public override void _Process(double delta)
        {
            if (IsVisibleInTree())
            {
                _turntable.RotateY(TurnSpeed * (float)delta);
            }
        }

        private Label Text(string text, int size, Color color, float x, float y)
        {
            var label = new Label
            {
                Text = text,
                Position = new Vector2(x, y),
                LabelSettings = new LabelSettings { FontSize = size, FontColor = color, OutlineSize = 4, OutlineColor = new Color(0, 0, 0, 0.6f) },
            };
            AddChild(label);
            return label;
        }
    }
}
