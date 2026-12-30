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
        public float Push = 20.0f;
        public float ExtraTopSpeed = 12.5f;
        public float OffRoadPush = 0.28f;
        public float MinStart = 0.1f;
        public float RefillTime = 40.0f;
        public float FastShare = 0.9f;
        public float FastRefillTime = 12.0f;
        public float RefillShare = 0.9f;
        public float StartLevel = 0.3f;
        public float Kick = 0.6f;
        public float KickTime = 0.35f;
        public float BrakeGain = 0.01f;
        public float BrakeMost = 0.15f;
        public float BrakeFrom = 22.0f;
        public float BrakeKeep = 1.0f;
        public float FovKick = 18.0f;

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
            RefillShare = Mathf.Clamp(Get("refill_share", RefillShare), 0.0f, 5.0f);
            StartLevel = Mathf.Clamp(Get("start_level", StartLevel), 0.0f, 1.0f);
            Kick = Mathf.Clamp(Get("kick", Kick), 0.0f, 3.0f);
            KickTime = Mathf.Clamp(Get("kick_time", KickTime), 0.0f, 2.0f);
            BrakeGain = Mathf.Clamp(Get("brake_gain", BrakeGain), 0.0f, 0.05f);
            BrakeMost = Mathf.Clamp(Get("brake_most", BrakeMost), 0.01f, 1.0f);
            BrakeFrom = Mathf.Max(0.0f, Get("brake_from", BrakeFrom));
            BrakeKeep = Mathf.Clamp(Get("brake_keep", BrakeKeep), 0.0f, 5.0f);
            FovKick = Mathf.Clamp(Get("fov_kick", FovKick), 0.0f, 40.0f);
        }
    }
}
