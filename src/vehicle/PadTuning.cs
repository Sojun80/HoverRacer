using Godot;

namespace HoverRacer
{
    /// <summary>The [pads] numbers from craft.cfg: what a >>> strip on the road gives. A car can have its own, like [heavy.pads].</summary>
    public sealed class PadTuning
    {
        public float Push = 28.0f;
        public float Time = 0.55f;
        public float ExtraTopSpeed = 14.0f;
        public float FovKick = 7.0f;

        public void Load(ConfigFile file, string section = "pads")
        {
            float Get(string key, float fallback) => CraftTuning.Get(file, section, key, fallback);
            Push = Mathf.Max(0.0f, Get("push", Push));
            Time = Mathf.Clamp(Get("time", Time), 0.0f, 5.0f);
            ExtraTopSpeed = Mathf.Clamp(Get("extra_top_speed", ExtraTopSpeed), 0.0f, 40.0f);
            FovKick = Mathf.Clamp(Get("fov_kick", FovKick), 0.0f, 40.0f);
        }
    }
}
