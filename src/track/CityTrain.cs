using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The sky train: a raised line straight across the city, over the start
    /// straight, under the High Line and over the plaza and the food court,
    /// with a lit train running each way. It is out of reach and has no collision.
    /// The trains move in the shader, so they cost two draws and nothing else.
    /// </summary>
    public static partial class CityScenery
    {
        private const float TrainRail = 88.0f, TrainZ = -12.0f, TrainWidth = 9.0f; // height of the line, where it crosses, and the room it takes

        /// <summary>The room the line needs, so that no building is put in its way.</summary>
        private static Block TrainRoom(TrackPath path)
        {
            (float from, float to) = TrainSpan(path);
            return new Block { Centre = new Vector2((from + to) * 0.5f, TrainZ), Along = Vector2.Right, HalfLength = (to - from) * 0.5f, HalfDepth = TrainWidth * 0.5f + 1.5f, Y0 = TrainRail - 3.0f, Y1 = TrainRail + 8.0f };
        }

        private static (float from, float to) TrainSpan(TrackPath path)
        {
            float min = float.MaxValue, max = float.MinValue;
            foreach (Vector3 p in path.Points)
            {
                min = Mathf.Min(min, p.X);
                max = Mathf.Max(max, p.X);
            }

            return (min - 700.0f, max + 700.0f);
        }

        private static void BuildTrain(Node3D city, TrackPath path, TrackPath[] roads)
        {
            (float from, float to) = TrainSpan(path);
            float length = to - from, middle = (from + to) * 0.5f;
            var dark = new Color(0.13f, 0.13f, 0.21f);
            var line = new List<Transform3D>
            {
                Box(new Vector3(middle, TrainRail - 0.9f, TrainZ - 2.4f), new Vector3(length, 1.8f, 1.6f)),
                Box(new Vector3(middle, TrainRail - 0.9f, TrainZ + 2.4f), new Vector3(length, 1.8f, 1.6f)),
                Box(new Vector3(middle, TrainRail - 1.2f, TrainZ - 3.25f), new Vector3(length, 0.25f, 0.12f)),
                Box(new Vector3(middle, TrainRail - 1.2f, TrainZ + 3.25f), new Vector3(length, 0.25f, 0.12f)),
            };
            var colors = new List<Color> { dark, dark, ArchColor, ArchColor };
            for (float x = from + 20.0f; x < to; x += 46.0f)
            {
                line.Add(Box(new Vector3(x, TrainRail - 2.2f, TrainZ), new Vector3(2.0f, 1.0f, 7.0f)));
                colors.Add(dark);
                var foot = new Block { Centre = new Vector2(x, TrainZ), Along = Vector2.Right, HalfLength = 2.5f, HalfDepth = 2.5f, Y0 = 0.0f, Y1 = TrainRail };
                if (new Pieces { Roads = roads }.Clear(foot))
                {
                    line.Add(Box(new Vector3(x, TrainRail * 0.5f - 1.3f, TrainZ), new Vector3(2.2f, TrainRail - 2.6f, 2.2f)));
                    colors.Add(dark);
                }
            }

            AddBoxes(city, "TrainLine", line, colors, Neon(1.0f));

            // Four trains of six cars each way, evenly spaced along the line.
            var cars = new List<Transform3D>();
            var tints = new List<Color>();
            foreach (int side in new[] { -1, 1 })
            {
                for (int n = 0; n < 24; n++)
                {
                    cars.Add(Box(new Vector3(from + (n / 6) * length * 0.25f + n % 6 * 19.0f, TrainRail + 1.9f, TrainZ + side * 2.4f), new Vector3(18.2f, 3.6f, 3.0f)));
                    tints.Add(side < 0 ? Pink : EdgeColor);
                }
            }

            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, shadows_disabled, world_vertex_coords;
uniform float start;
uniform float span;
uniform float middle;
varying vec3 local;
varying vec3 face;
varying vec3 tint;
void vertex() {
    vec3 c = MODEL_MATRIX[3].xyz;
    local = VERTEX - c;
    face = NORMAL;
    tint = COLOR.rgb;
    float way = c.z > middle ? 1.0 : -1.0;
    VERTEX.x += mod(c.x - start + way * TIME * 34.0, span) + start - c.x;
}
void fragment() {
    vec3 c = vec3(0.10, 0.10, 0.16);
    if (abs(face.z) > 0.5) {
        float x = fract((local.x + 9.1) / 2.6);
        float window = step(0.12, x) * step(x, 0.88) * step(-0.3, local.y) * step(local.y, 1.0);
        c = mix(c, vec3(1.0, 0.86, 0.62) * 0.95, window);
        c = mix(c, tint * 1.5, step(-1.3, local.y) * step(local.y, -0.95));
    } else if (abs(face.x) > 0.5) {
        c = mix(c, vec3(1.0, 0.95, 0.85) * 1.6, step(local.y, -0.6) * step(-1.1, local.y));
    }
    ALBEDO = pow(c, vec3(2.2)) * 1.3;
}" } };
            material.SetShaderParameter("start", from);
            material.SetShaderParameter("span", length);
            material.SetShaderParameter("middle", TrainZ);
            AddBoxes(city, "Trains", cars, tints, material);
            // They are drawn away from where they stand, so say how far they may get.
            city.GetNode<GeometryInstance3D>("Trains").CustomAabb = new Aabb(new Vector3(from - 20.0f, TrainRail - 2.0f, TrainZ - 6.0f), new Vector3(length + 40.0f, 8.0f, 12.0f));
        }
    }
}
