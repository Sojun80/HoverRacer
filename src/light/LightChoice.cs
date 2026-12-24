using Godot;

namespace HoverRacer
{
    /// <summary>When the race is driven. TracksOwn is the look each map was built with.</summary>
    public enum TimeOfDay { TracksOwn, Morning, Day, Dusk, Night }

    public enum FogLevel { None, Light, Heavy }

    /// <summary>The time and the fog picked for a race. The same driving in every one: they change only what you see.</summary>
    public readonly record struct LightChoice(TimeOfDay Time, FogLevel Fog)
    {
        private static readonly string[] Times = { "TRACK'S OWN", "MORNING", "DAY", "DUSK", "NIGHT" };
        private static readonly string[] Fogs = { "NONE", "LIGHT", "HEAVY" };

        public string TimeName => Times[(int)Time];
        public string FogName => Fogs[(int)Fog];

        /// <summary>For one line of text, like "night, heavy fog". Empty for the track's own light with no fog.</summary>
        public string InWords
        {
            get
            {
                string time = Time == TimeOfDay.TracksOwn ? "" : TimeName.ToLower(), fog = Fog == FogLevel.None ? "" : $"{FogName.ToLower()} fog";
                return time != "" && fog != "" ? $"{time}, {fog}" : time + fog;
            }
        }

        public LightChoice StepTime(int by) => this with { Time = (TimeOfDay)Mathf.PosMod((int)Time + by, Times.Length) };
        public LightChoice StepFog(int by) => this with { Fog = (FogLevel)Mathf.PosMod((int)Fog + by, Fogs.Length) };

        /// <summary>From two saved or received numbers. Anything unknown is the track's own light, or no fog.</summary>
        public static LightChoice From(int time, int fog) => new LightChoice(time > 0 && time < Times.Length ? (TimeOfDay)time : TimeOfDay.TracksOwn, fog > 0 && fog < Fogs.Length ? (FogLevel)fog : FogLevel.None);

        public static LightChoice Load() => From(GameSettings.LoadNumber("race", "time", 0), GameSettings.LoadNumber("race", "fog", 0));

        public void Save()
        {
            GameSettings.SaveNumber("race", "time", (int)Time);
            GameSettings.SaveNumber("race", "fog", (int)Fog);
        }
    }
}
