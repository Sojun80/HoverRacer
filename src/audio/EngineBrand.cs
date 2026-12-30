using System;

namespace HoverRacer
{
    public enum EngineSize { Small, Medium, Big }

    /// <summary>
    /// The three makes of engine. Engines of one make sound alike; a big one is deeper, has more low end and
    /// takes longer to wind up, a small one is higher and quick. Every make and size has its own loops
    /// in audio/sfx (tools/sound/engines.sh makes them).
    /// To give a car an engine, name the make and size in CarProfile: EngineBrand.Drumlok.Of(EngineSize.Big).
    /// tune and bright set two cars with the same engine a little apart: tune is the pitch (0.95 = a bit
    /// lower), bright is how much of the upper tones you hear.
    /// </summary>
    public sealed record EngineBrand(string Name, Func<EngineSize, float, float, EngineVoice> Make)
    {
        /// <summary>A turbine: a throaty hum, a whine that comes in with speed, and a roar with the throttle down.</summary>
        public static readonly EngineBrand Varrow = new EngineBrand("Varrow", (size, tune, bright) => size == EngineSize.Medium
            ? Turbine("classic", "classic", "wind", tune, bright, 1.0f) // the first car's engine
            : Turbine($"varrow_{Word(size)}", $"varrow_{Word(size)}", "wind_soft", tune, bright, Trim(size, 1.0f, 1.0f, 1.08f)));

        /// <summary>An electric motor: a clean, smooth note with octaves and fifths on top.</summary>
        public static readonly EngineBrand Ilumeen = new EngineBrand("Ilumeen", (size, tune, bright) => Electric($"ilumeen_{Word(size)}", tune, bright, Trim(size, 1.04f, 1.05f, 1.05f)));

        /// <summary>A pulse engine: a hollow note that throbs, faster as the car speeds up.</summary>
        public static readonly EngineBrand Drumlok = new EngineBrand("Drumlok", (size, tune, bright) => Pulse($"drumlok_{Word(size)}", tune, bright, Trim(size, 1.34f, 1.35f, 1.36f)));

        /// <summary>One of this make's engines, for a car.</summary>
        public EngineChoice Of(EngineSize size, float tune = 1.0f, float bright = 1.0f) => Choice(size, null, Make(size, tune, bright));

        /// <summary>The Kingfisher's two: the medium Varrow with less hiss than it began with, or even less.</summary>
        public static readonly EngineChoice[] Kingfisher =
        {
            Varrow.Choice(EngineSize.Medium, "Less hiss", Varrow.Make(EngineSize.Medium, 1.0f, 1.0f)),
            Varrow.Choice(EngineSize.Medium, "Even less hiss", Turbine("classic", "classic_soft", "wind_soft", 1.0f, 1.0f, 1.0f)),
        };

        private EngineChoice Choice(EngineSize size, string label, EngineVoice voice)
        {
            string maker = $"{Name}, {Word(size)}";
            float windUp = size == EngineSize.Small ? 0.75f : (size == EngineSize.Big ? 2.2f : 1.0f);
            return new EngineChoice(label ?? maker, voice with { Maker = maker, WindUp = windUp });
        }

        private static string Word(EngineSize size) => size.ToString().ToLowerInvariant();

        /// <summary>Levels that make every engine as loud as the Kingfisher's, measured with tools/sound/engines.sh.</summary>
        private static float Trim(EngineSize size, float small, float medium, float big) => size == EngineSize.Small ? small : (size == EngineSize.Big ? big : medium);

        private static EngineVoice Turbine(string hum, string name, string wind, float tune, float bright, float loud) => new EngineVoice(name, wind,
            new EngineLayer($"engine_{hum}_hum", e => loud * (0.55f + 0.30f * e.Throttle), e => tune * (0.72f + 1.10f * e.Revs), 0.08f, 0.15f),
            new EngineLayer($"engine_{name}_turbine", e => loud * bright * (0.10f + 0.62f * e.Revs * (0.55f + 0.45f * e.Throttle)), e => tune * (0.55f + 1.75f * e.Revs), 0.08f, 0.20f),
            new EngineLayer($"engine_{name}_thrust", e => loud * ((0.06f + 0.60f * e.Throttle) * (0.35f + 0.65f * Math.Min(e.Revs, 1.0f)) + 0.30f * e.Boost), e => tune * (0.80f + 0.45f * e.Revs + 0.12f * e.Boost), 0.05f, 0.16f));

        // The tonal loops of the next two makes are built on one base note and share one pitch, so they stay in tune with each other.
        private static float Pull(EngineNow e) => Math.Min(e.Throttle + 0.4f * e.Boost, 1.3f);

        private static EngineVoice Electric(string name, float tune, float bright, float loud)
        {
            float Pitch(EngineNow e) => tune * (0.76f + 1.58f * e.Revs);
            return new EngineVoice(name, "wind_soft",
                new EngineLayer($"engine_{name}_body", e => loud * (0.64f + 0.11f * e.Throttle), Pitch, 0.08f, 0.16f),
                new EngineLayer($"engine_{name}_drive", e => loud * (0.05f + 0.64f * Pull(e) * (0.45f + 0.55f * Math.Min(e.Revs, 1.0f))), Pitch, 0.08f, 0.16f),
                new EngineLayer($"engine_{name}_sing", e => loud * bright * 0.58f * Math.Min(e.Revs, 1.1f) * (0.6f + 0.4f * e.Throttle), Pitch, 0.10f, 0.18f),
                new EngineLayer($"engine_{name}_air", e => loud * (0.03f + 0.18f * Pull(e)), e => 0.9f + 0.3f * e.Revs, 0.10f, 0.18f));
        }

        private static EngineVoice Pulse(string name, float tune, float bright, float loud)
        {
            float Pitch(EngineNow e) => tune * (0.78f + 1.42f * e.Revs);
            return new EngineVoice(name, "wind_soft",
                new EngineLayer($"engine_{name}_body", e => loud * (0.46f + 0.10f * e.Throttle), Pitch, 0.08f, 0.16f),
                new EngineLayer($"engine_{name}_beat", e => loud * (0.34f + 0.56f * Pull(e) * (0.55f + 0.45f * Math.Min(e.Revs, 1.0f))), Pitch, 0.06f, 0.14f),
                new EngineLayer($"engine_{name}_ring", e => loud * bright * 0.52f * Math.Min(e.Revs, 1.1f) * (0.6f + 0.4f * e.Throttle), Pitch, 0.10f, 0.18f));
        }
    }
}
