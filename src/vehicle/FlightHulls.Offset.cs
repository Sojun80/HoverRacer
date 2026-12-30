using Godot;
using static HoverRacer.HullKit;
using MeshPart = HoverRacer.CraftModel.MeshPart;

namespace HoverRacer
{
    internal static partial class FlightHulls
    {
        public static readonly CarShape Magpie = new CarShape
        {
            HalfSpan = 1.37f, WidestZ = 0.1f, RearZ = 1.96f, TrailGap = 0.30f,
            Accent = new Color("#ffa632"), Flame = new Color("#ff8429"),
            Jets = SideJets(0.81f, 0.81f, -0.74f, 0.93f), JetRadius = 0.142f,
            Nozzles = new[]
            {
                new CarNozzle(0.81f, 0.20f, 1.96f, 0.435f),
                new CarNozzle(V(-0.81f, 0.16f, 1.84f), 0.155f, new Vector2(1.52f, 0.67f), 0.61f)
            },
            Hull = Sidecar
        };

        public static readonly CarShape MagpieOffset = new CarShape
        {
            HalfSpan = 1.64f, WidestZ = 0.18f, RearZ = 1.96f, TrailGap = 0.35f,
            Accent = new Color("#ff6887"), Flame = new Color("#ffc057"),
            Jets = SideJets(0.87f, 0.81f, -0.47f, 0.60f), JetRadius = 0.142f,
            Nozzles = new[]
            {
                new CarNozzle(0.87f, 0.20f, 1.96f, 0.435f),
                new CarNozzle(-1.36f, 0.13f, 1.55f, 0.213f, 0.76f),
                new CarNozzle(V(-0.32f, 0.16f, 1.84f), 0.155f, new Vector2(1.52f, 0.67f), 0.61f)
            },
            Hull = Offset
        };

        private static Vector3[] SideJets(float x, float y, float front, float rear)
        {
            Vector3[] points = Jets(x, y, front, rear);
            points[0] = V(-x, 0.656f, front);
            points[2] = V(-x, 0.656f, rear);
            return points;
        }

        private static void Sidecar(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            Asymmetric(paint, glass, lines, panels, false);
        }

        private static void Offset(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            Asymmetric(paint, glass, lines, panels, true);
        }

        private static void Asymmetric(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels, bool trim)
        {
            float x = trim ? -0.32f : -0.81f;
            float engine = trim ? 0.87f : 0.81f;
            Color body = trim ? new Color("#be2554") : Pearl;
            Vector3[][] pod =
            {
                Box(x, 0.06f, -2.30f, 0.062f, 0.058f, 0.032f),
                Box(x, 0.19f, -1.24f, 0.35f, 0.214f, 0.094f),
                Box(x, 0.24f, -0.74f, 0.456f, 0.32f, 0.11f),
                Box(x, 0.24f, 0.98f, 0.456f, 0.32f, 0.11f),
                Box(x, 0.17f, 1.62f, 0.30f, 0.16f, 0.066f)
            };
            Shell(paint, pod, body, body.Darkened(0.21f), Iron);
            Canopy(glass, x, 0.065f, 0.546f, trim ? 0.87f : 0.60f, 0.212f, 0.21f);
            Turbine(paint, engine, 0.20f, -1.56f, 1.67f, 0.52f, trim ? Iron : Blue, Gold);
            HullDetail.Cowl(paint, panels, engine, 0.20f, 0.52f, -1.32f, -0.01f, trim ? Iron : Blue);
            HullDetail.Cowl(paint, panels, engine, 0.20f, 0.52f, 0.38f, 1.32f, trim ? Iron : Blue);
            HullDetail.Vent(paint, lines, V(x, 0.441f, 1.31f), V(0.20f, 0, 0), V(0, -0.086f, 0.24f));
            Collar(paint, engine, 0.20f, 0.10f, 0.548f, 0.059f, Gold);
            Collar(paint, engine, 0.20f, 0.29f, 0.548f, 0.041f, Gold);
            for (int i = 0; i < 3; i++)
            {
                float z = -0.88f + i * 0.86f;
                Brace(paint, V(x + 0.31f, 0.18f, z), V(engine - 0.44f, 0.18f, z), 0.055f, Gold);
                if (i < 2)
                {
                    Brace(paint, V(x + 0.31f, 0.18f, z), V(engine - 0.44f, 0.18f, z + 0.86f), 0.04f, Gold);
                }
            }
            if (trim)
            {
                Turbine(paint, -1.36f, 0.13f, -0.78f, 1.25f, 0.27f, Gold, Iron);
                HullDetail.Cowl(paint, panels, -1.36f, 0.13f, 0.27f, -0.58f, 0.255f, Gold);
                Collar(paint, -1.36f, 0.13f, 0.35f, 0.28f, 0.05f, Iron);
                Brace(paint, V(-0.68f, 0.18f, -0.73f), V(-1.20f, 0.18f, -0.40f), 0.054f, Gold);
                Brace(paint, V(-0.68f, 0.18f, 0.41f), V(-1.20f, 0.18f, -0.40f), 0.042f, Gold);
                Brace(paint, V(-0.68f, 0.18f, 0.41f), V(-1.20f, 0.18f, 0.79f), 0.054f, Gold);
                // Move the left pair off the canopy onto dedicated side sponsons.
                for (int i = 0; i < 2; i++)
                {
                    float z = i == 0 ? -0.47f : 0.60f;
                    Brace(paint, V(-0.57f, 0.42f, z), V(-0.95f, 0.42f, z), 0.15f, Iron);
                }
            }
            Line(lines, V(x - 0.24f, 0.26f, 1.627f), V(x + 0.24f, 0.26f, 1.627f), Vector3.Back, 0.035f);
            Line(panels, V(x - 0.15f, 0.569f, 0.92f), V(x + 0.15f, 0.569f, 0.92f), Vector3.Up, 0.042f);
            Hardware(paint, trim ? MagpieOffset : Magpie, Gold, 0.20f, 0);
        }
    }
}
