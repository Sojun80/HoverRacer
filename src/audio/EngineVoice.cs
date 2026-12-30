using System;

namespace HoverRacer
{
    /// <summary>What the engine is doing right now, for its sound.</summary>
    public readonly record struct EngineNow(float Revs, float Throttle, float Boost);

    /// <summary>One looping sound in an engine, and how its level and pitch follow the car.</summary>
    public sealed record EngineLayer(string Sound, Func<EngineNow, float> Level, Func<EngineNow, float> Pitch, float Attack, float Release);

    /// <summary>
    /// One engine's sound: up to four loops from audio/sfx, plus the wind that goes with it. The engines a
    /// car can have are made by the brands in EngineBrand.
    /// </summary>
    public sealed record EngineVoice(string Name, string Wind, params EngineLayer[] Layers)
    {
        /// <summary>The brand and size, for the menus: "Varrow, medium".</summary>
        public string Maker { get; init; } = "";
        /// <summary>How long it takes to wind up and down: 1 = as the Kingfisher, more = slower.</summary>
        public float WindUp { get; init; } = 1.0f;
    }
}
