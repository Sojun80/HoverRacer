using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Lighting, shadows and water that follow the same detail slider as the scenery.
    /// Level 0 is the look (and cost) the game had before the slider; each step up adds
    /// a little. Rough cost order, cheapest first: bloom and sky reflections (0.25),
    /// softer and longer sun shadows (0.5), the scenery's small-piece shadows (0.7),
    /// ambient occlusion in corners (0.75), sharper shadow map and 4x anti-aliasing (0.85).
    /// </summary>
    public static class GraphicsQuality
    {
        public const float BaseShadowDistance = 250.0f;

        /// <summary>Shows the DETAIL row on the title and pause screens. Set false to hide it and keep the plainest look.</summary>
        public const bool SliderEnabled = true;

        public static string Name(float level)
        {
            if (level < 0.125f) return "PLAIN";
            if (level < 0.375f) return "LOW";
            if (level < 0.625f) return "MEDIUM";
            if (level < 0.875f) return "HIGH";
            return "MAX";
        }

        /// <summary>Applies the level to the sun, the skies and the window.</summary>
        public static void Apply(float level, DirectionalLight3D sun, Viewport viewport, Environment day, Environment night, Environment coast, Environment snow, Environment forest)
        {
            // Sun shadows: further out, softer, and split blending to hide the seams.
            sun.DirectionalShadowMaxDistance = Mathf.Lerp(BaseShadowDistance, 400.0f, level);
            sun.DirectionalShadowBlendSplits = level >= 0.5f;
            RenderingServer.DirectionalSoftShadowFilterSetQuality(level >= 0.85f ? RenderingServer.ShadowQuality.SoftHigh : (level >= 0.5f ? RenderingServer.ShadowQuality.SoftMedium : RenderingServer.ShadowQuality.SoftLow));
            RenderingServer.DirectionalShadowAtlasSetSize(level >= 0.85f ? 8192 : 4096, true);

            // Ambient occlusion: darker corners where buildings meet the ground.
            RenderingServer.EnvironmentSetSsaoQuality(level >= 0.95f ? RenderingServer.EnvironmentSsaoQuality.Medium : RenderingServer.EnvironmentSsaoQuality.Low, true, 0.5f, 2, 50.0f, 300.0f);
            foreach (Environment env in new[] { day, night, coast, snow, forest })
            {
                env.SsaoEnabled = level >= 0.75f;
                env.SsaoRadius = 1.6f;
                env.SsaoIntensity = 1.4f;
                env.SsaoDetail = 0.5f;
            }

            // On the coast and in the snow: water, ice and paint pick up the sky, and the sun's glints bloom.
            foreach (Environment env in new[] { coast, snow })
            {
                env.ReflectedLightSource = level >= 0.25f ? Environment.ReflectionSource.Sky : Environment.ReflectionSource.Disabled;
                env.GlowEnabled = level >= 0.25f;
                env.GlowIntensity = 0.35f;
                env.GlowStrength = 1.0f;
                env.GlowBloom = 0.0f;
                env.GlowHdrThreshold = 1.05f;
                env.GlowBlendMode = Environment.GlowBlendModeEnum.Softlight;
            }

            ForestScenery.SetLight(level, forest, sun);

            // Night city: a touch more neon bloom.
            night.GlowIntensity = Mathf.Lerp(0.6f, 0.8f, level);

            viewport.Msaa3D = level >= 0.85f ? Viewport.Msaa.Msaa4X : Viewport.Msaa.Msaa2X;
            CoastScenery.SetSeaDetail(level);
        }
    }
}
