using System;

namespace HoverRacer
{
    /// <summary>What the engine is doing right now, for its sound.</summary>
    public readonly record struct EngineNow(float Revs, float Throttle, float Boost);

    /// <summary>One looping sound in an engine, and how its level and pitch follow the car.</summary>
    public sealed record EngineLayer(string Sound, Func<EngineNow, float> Level, Func<EngineNow, float> Pitch, float Attack, float Release);

    /// <summary>
    /// One car's engine sound: up to four loops from audio/sfx, plus the wind that goes with it.
    /// To give another car its own engine, make its loops in tools/sound/sfx.py, add it here and
    /// give it to the car in CarProfile.
    /// </summary>
    public sealed record EngineVoice(string Name, string Wind, params EngineLayer[] Layers)
    {
        /// <summary>The first car's engine, with less hiss and crackle than it began with.</summary>
        public static readonly EngineVoice Classic = Roaring("classic", "wind");
        /// <summary>The same engine with even less.</summary>
        public static readonly EngineVoice ClassicSoft = Roaring("classic_soft", "wind_soft");

        // The Condor's low, warm hum, and the Swift's light, electric one.
        public static readonly EngineVoice Deep = Smooth("deep", 1.52f, 0.72f, 0.12f, 0.66f, 0.50f, 0.04f, 0.22f);
        public static readonly EngineVoice Glide = Smooth("glide", 1.62f, 0.62f, 0.10f, 0.62f, 0.62f, 0.03f, 0.17f);

        /// <summary>A throaty hum, a turbine whine that comes in with speed, and the roar of the thrust.</summary>
        private static EngineVoice Roaring(string name, string wind) => new EngineVoice(name, wind,
            new EngineLayer("engine_classic_hum", e => 0.55f + 0.30f * e.Throttle, e => 0.72f + 1.10f * e.Revs, 0.08f, 0.15f),
            new EngineLayer($"engine_{name}_turbine", e => 0.10f + 0.62f * e.Revs * (0.55f + 0.45f * e.Throttle), e => 0.55f + 1.75f * e.Revs, 0.08f, 0.20f),
            new EngineLayer($"engine_{name}_thrust", e => (0.06f + 0.60f * e.Throttle) * (0.35f + 0.65f * Math.Min(e.Revs, 1.0f)) + 0.30f * e.Boost, e => 0.80f + 0.45f * e.Revs + 0.12f * e.Boost, 0.05f, 0.16f));

        /// <summary>Clean harmonics that share one pitch, with a little low, soft air.</summary>
        private static EngineVoice Smooth(string name, float climb, float body, float bodyPull, float drive, float sing, float air, float airPull)
        {
            float Pitch(EngineNow e) => 0.76f + climb * e.Revs;
            float Pull(EngineNow e) => Math.Min(e.Throttle + 0.4f * e.Boost, 1.3f);
            return new EngineVoice(name, "wind_soft",
                new EngineLayer($"engine_{name}_body", e => body + bodyPull * e.Throttle, Pitch, 0.08f, 0.16f),
                new EngineLayer($"engine_{name}_drive", e => 0.05f + drive * Pull(e) * (0.45f + 0.55f * Math.Min(e.Revs, 1.0f)), Pitch, 0.08f, 0.16f),
                new EngineLayer($"engine_{name}_sing", e => sing * Math.Min(e.Revs, 1.1f) * (0.6f + 0.4f * e.Throttle), Pitch, 0.10f, 0.18f),
                new EngineLayer($"engine_{name}_air", e => air + airPull * Pull(e), e => 0.9f + 0.3f * e.Revs, 0.10f, 0.18f));
        }
    }
}
