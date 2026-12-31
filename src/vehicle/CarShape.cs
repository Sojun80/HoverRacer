using Godot;
using System;

namespace HoverRacer
{
    internal enum NozzleStyle { Standard, Heart, Star }

    /// <summary>One exhaust. Stretch squashes it from a circle (X wide, Y high); FlameLength is a share of the normal flame.</summary>
    public sealed record CarNozzle(Vector3 Centre, float Radius, Vector2 Stretch, float FlameLength = 1.0f)
    {
        public CarNozzle(float x, float y, float z, float radius, float flameLength = 1.0f) : this(new Vector3(x, y, z), radius, Vector2.One, flameLength) { }
    }

    /// <summary>
    /// What a car looks like: its hull, and where its jets, exhausts and lights go.
    /// Purely visual. Metres, nose to -Z, origin at the centre of the physics hull
    /// (2 x 0.5 x 4 m, the same for every car).
    /// </summary>
    public sealed class CarShape
    {
        internal delegate void HullBuilder(CraftModel.MeshPart paint, CraftModel.MeshPart glass, CraftModel.MeshPart lines, CraftModel.MeshPart panels);

        /// <summary>Furthest the body reaches to the side, and where along the car that is.</summary>
        public float HalfSpan { get; init; }
        public float WidestZ { get; init; }
        public float RearZ { get; init; }
        /// <summary>The colour of its glowing lines and light trails.</summary>
        public Color Accent { get; init; }
        /// <summary>The colour of the engine flame when not boosting.</summary>
        public Color Flame { get; init; }
        /// <summary>Front-left, front-right, rear-left, rear-right.</summary>
        public Vector3[] Jets { get; init; }
        public float JetRadius { get; init; }
        // Bank the Swift's whole assembly with the curved wing. The disc and
        // halo use the same frame as the jet housing.
        internal Vector3 JetMount(int jet, int detail)
        {
            return detail > 0 && this == CarHulls.Kite ? Jets[jet] + Vector3.Up * 0.062f : Jets[jet];
        }

        internal Basis JetOrientation(int jet, int detail)
        {
            if (detail == 0 || this != CarHulls.Kite) return CraftModel.JetBasis(jet);
            float bank = jet < 2 ? 0.49f : 0.63f;
            return new Basis(Vector3.Back, jet % 2 == 0 ? -bank : bank) * new Basis(Vector3.Right, 0.19f);
        }
        public CarNozzle[] Nozzles { get; init; }
        internal NozzleStyle ExhaustStyle { get; init; }
        public float TrailGap { get; init; } = 0.275f;
        internal HullBuilder Hull { get; init; }
        internal bool Glitter { get; init; }

        public static readonly CarShape Kingfisher = new CarShape
        {
            HalfSpan = CraftModel.HalfSpan,
            WidestZ = CraftModel.WingTipZ,
            RearZ = CraftModel.RearZ,
            Accent = CraftModel.Cyan,
            Flame = new Color(0.25f, 0.9f, 1.0f),
            Jets = CraftModel.JetPositions,
            JetRadius = CraftModel.JetRadius,
            Nozzles = new[]
            {
                new CarNozzle(-CraftModel.NozzleCentre.X, CraftModel.NozzleCentre.Y, CraftModel.NozzleCentre.Z, CraftModel.NozzleRadius),
                new CarNozzle(CraftModel.NozzleCentre.X, CraftModel.NozzleCentre.Y, CraftModel.NozzleCentre.Z, CraftModel.NozzleRadius),
            },
            Hull = CraftModel.KingfisherHull,
        };
    }
}
