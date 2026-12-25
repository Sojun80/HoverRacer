using Godot;

namespace HoverRacer
{
    /// <summary>Visuals only. TrackBuilder owns both drivable routes, barriers and gaps.</summary>
    public partial class RustfallScenery : Node3D
    {
        public override void _Process(double delta)
        {
            Camera3D camera = GetViewport().GetCamera3D();
            if (camera != null)
            {
                GlobalPosition = camera.GlobalPosition;
            }
        }

        public static void Build(Node3D circuit, TrackPath path)
        {
            var scene = GD.Load<PackedScene>("res://art/rustfall/Rustfall.scn");
            if (scene == null)
            {
                GD.PushWarning("Rustfall Waste City scenery missing. Check the art/rustfall directory.");
                return;
            }

            var district = scene.Instantiate<Node3D>();
            circuit.AddChild(district);
            Note(district, "art/rustfall/Rustfall.scn (one baked mesh for each kind, put in by src/track/RustfallScenery.cs, Build())");
            var shower = new RustfallScenery { Name = "Shower" };
            circuit.AddChild(shower);
            district.GetNode<GpuParticles3D>("Drizzle").Reparent(shower, false);

            var asphalt = circuit.GetNode<MeshInstance3D>("Road");
            if (asphalt.MaterialOverride is StandardMaterial3D surface)
            {
                surface.Roughness = 0.33f;
                surface.Metallic = 0.12f;
            }

            AddLoadingDocks(circuit, path);

            var train = district.GetNode<Node3D>("ScrapTrain");
            train.Position = new Vector3(0f, 0f, -620f);
            var freight = train.CreateTween().SetLoops();
            freight.TweenProperty(train, "position", new Vector3(0f, 0f, 1040f), 27.8)
                .From(new Vector3(0f, 0f, -620f));

            // The pours land below the roadway. Keep the spray clear of the road.
            var ember = new BoxMesh
            {
                Size = new Vector3(0.16f, 0.45f, 0.16f),
                Material = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    AlbedoColor = new Color(1f, 0.75f, 0.20f)
                }
            };
            for (int row = 0; row < 5; row++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    district.AddChild(new CpuParticles3D
                    {
                        Mesh = ember,
                        Amount = 48,
                        Lifetime = 1.3f,
                        Position = new Vector3(430f + 66f * row, 49.5f, -494f + 15f * side),
                        Direction = Vector3.Up,
                        Spread = 16f,
                        InitialVelocityMin = 11f,
                        InitialVelocityMax = 19f,
                        Gravity = new Vector3(0f, -19f, 0f),
                        Emitting = true
                    });
                }
            }
        }

        /// <summary>So the map viewer can say where a thing comes from.</summary>
        private static void Note(Node3D thing, string from) => SceneryNotes.Add(thing, null, null, new[] { SceneryNotes.Number(from, "") });

        private static void AddLoadingDocks(Node3D circuit, TrackPath path)
        {
            var deck = new SurfaceTool();
            deck.Begin(Mesh.PrimitiveType.Triangles);
            foreach (TrackApron apron in path.Aprons)
            {
                for (int i = apron.From; i < apron.To; i++)
                {
                    // The visual deck and the built-in off-road collision use the same points.
                    Vector3 a = TrackBuilder.ApronPoint(path, apron, i, 0f);
                    Vector3 b = TrackBuilder.ApronPoint(path, apron, i, apron.Width);
                    Vector3 c = TrackBuilder.ApronPoint(path, apron, i + 1, apron.Width);
                    Vector3 d = TrackBuilder.ApronPoint(path, apron, i + 1, 0f);
                    deck.SetColor(i % 4 == 0 ? new Color(0.24f, 0.42f, 0.45f) : new Color(0.19f, 0.31f, 0.36f));
                    deck.SetNormal(path.Ups[i]);
                    foreach (Vector3 v in apron.Side > 0 ? new[] { a, c, b, a, d, c } : new[] { a, b, c, a, c, d })
                    {
                        deck.AddVertex(v);
                    }
                }
            }
            var docks = new MeshInstance3D
            {
                Name = "LoadingDocks",
                Mesh = deck.Commit(),
                MaterialOverride = new StandardMaterial3D
                {
                    VertexColorUseAsAlbedo = true,
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled
                }
            };
            circuit.AddChild(docks);
            Note(docks, "src/track/RustfallScenery.cs, AddLoadingDocks(), from the Aprons in TrackDefinitions.RustfallCanyon.cs");
        }

        public static Godot.Environment BlueHour(Godot.Environment source, DirectionalLight3D sun)
        {
            var sky = (Godot.Environment)source.Duplicate();
            sun.RotationDegrees = new Vector3(-31f, 121f, 0f);
            sun.LightColor = new Color(0.68f, 0.81f, 1f);
            sun.LightEnergy = 1.15f;
            var haze = new Color(0.21f, 0.38f, 0.46f);
            sky.BackgroundMode = Godot.Environment.BGMode.Sky;
            sky.Sky = DaySky.Make(new Color(0.035f, 0.06f, 0.17f), new Color(0.19f, 0.42f, 0.54f),
                haze, new Color(0.79f, 0.91f, 1f), new Color(0.38f, 0.46f, 0.62f), sun.Basis.Z, false, false);
            sky.FogEnabled = true;
            sky.FogDensity = 0.0028f;
            sky.FogLightColor = haze;
            sky.FogSkyAffect = 0f;
            sky.AmbientLightSource = Godot.Environment.AmbientSource.Color;
            sky.AmbientLightColor = new Color(0.6f, 0.75f, 0.91f);
            sky.AmbientLightEnergy = 0.83f;
            return sky;
        }
    }
}
