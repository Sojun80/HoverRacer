using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The [energy] numbers from craft.cfg. Kept apart from the rest, and read from a
    /// section you name, so each car can have its own set later.
    /// </summary>
    public sealed class EnergyTuning
    {
        public float BoostTime = 4.0f;
        public float Push = 16.0f;
        public float ExtraTopSpeed = 12.5f;
        public float OffRoadPush = 0.35f;
        public float MinStart = 0.1f;
        public float RefillTime = 40.0f;
        public float SlideGain1 = 0.067f;
        public float FastShare = 0.9f;
        public float FastRefillTime = 12.0f;
        public float SlideGain2 = 0.25f;
        public float StartLevel = 1.0f;
        public float FovKick = 9.0f;

        public void Load(ConfigFile file, string section = "energy")
        {
            float Get(string key, float fallback) => CraftTuning.Get(file, section, key, fallback);
            BoostTime = Mathf.Max(0.1f, Get("boost_time", BoostTime));
            Push = Mathf.Max(0.0f, Get("push", Push));
            ExtraTopSpeed = Mathf.Clamp(Get("extra_top_speed", ExtraTopSpeed), 0.0f, 40.0f);
            OffRoadPush = Mathf.Clamp(Get("offroad_push", OffRoadPush), 0.0f, 1.0f);
            MinStart = Mathf.Clamp(Get("min_start", MinStart), 0.0f, 1.0f);
            RefillTime = Mathf.Max(0.0f, Get("refill_time", RefillTime));
            FastShare = Mathf.Clamp(Get("fast_share", FastShare), 0.1f, 1.5f);
            FastRefillTime = Mathf.Max(0.0f, Get("fast_refill_time", FastRefillTime));
            SlideGain1 = Mathf.Clamp(Get("slide_gain_1", SlideGain1), 0.0f, 1.0f);
            SlideGain2 = Mathf.Clamp(Get("slide_gain_2", SlideGain2), 0.0f, 1.0f);
            StartLevel = Mathf.Clamp(Get("start_level", StartLevel), 0.0f, 1.0f);
            FovKick = Mathf.Clamp(Get("fov_kick", FovKick), 0.0f, 40.0f);
        }
    }
}
