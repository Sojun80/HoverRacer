using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Morning, day, dusk, night and fog on any map. Main lights a map the way it was built, then
    /// this puts the chosen light over it. Every map has its own four looks (see LookFor).
    /// Surfaces that work out their own light, like water and the city's towers, read it from
    /// shader values every material shares: they are listed in project.godot under shader_globals.
    /// </summary>
    public static class DayLight
    {
        /// <summary>
        /// One time of day on one map. High and From are the sun's or moon's height and bearing in degrees.
        /// Unlit is how bright things that ignore the lights are, Glint the colour of sun glints and drawn beams.
        /// </summary>
        private record Look
        {
            public float High, From, Energy, AmbientEnergy, Fog, Exposure = 1.0f, Mist, Beams = 1.0f;
            public Color Sun, Ambient, Haze, Top, Low, Cloud;
            public Vector3 Unlit = Vector3.One, Glint = Vector3.One;
        }

        private enum Place { Plain, City, Coast, Snow, Forest }

        // ---- What other parts of the game ask --------------------------------

        /// <summary>Cars have their headlights on.</summary>
        public static bool Headlights { get; private set; }
        /// <summary>How strong lamps are: full in the dark forest, less on the brighter maps.</summary>
        public static float LampStrength { get; private set; } = 1.0f;
        /// <summary>The road needs lamps along it: night, on every map but the city, which has its own.</summary>
        public static bool RoadLamps { get; private set; }

        // The air as it is above water, for CoastAir, which changes it below.
        public static float AirFog { get; private set; }
        public static Color AirColor { get; private set; }
        public static float AirSky { get; private set; }
        /// <summary>How bright things that ignore the lights are, as a colour. White in a map's own light.</summary>
        public static Color Brightness { get; private set; } = Colors.White;

        // ---- Lighting a map ---------------------------------------------------

        /// <summary>
        /// The environment for this choice, and the sun set to match. `own` and `sun` come as the map was
        /// built, with the DETAIL level already on them. `own` itself is never changed.
        /// </summary>
        public static Environment Dress(Environment own, DirectionalLight3D sun, TrackPath track, LightChoice choice)
        {
            Place place = track == null ? Place.Plain : track.NightCity ? Place.City : track.Coast ? Place.Coast : track.Snow ? Place.Snow : track.Forest ? Place.Forest : Place.Plain;
            // The city is built for the night: its own look is its night.
            Look look = choice.Time == TimeOfDay.TracksOwn || place == Place.City && choice.Time == TimeOfDay.Night ? null : LookFor(place, choice.Time);
            bool night = choice.Time == TimeOfDay.Night, city = place == Place.City;
            Headlights = night;
            // Pale roads and walls throw back more of a lamp than the forest does.
            LampStrength = place switch { Place.Forest => 1.0f, Place.Snow => 0.35f, Place.City => 0.35f, _ => 0.45f };
            RoadLamps = night && !city && track != null;

            Environment air = own;
            if (look != null || choice.Fog != FogLevel.None)
            {
                air = (Environment)own.Duplicate();
                if (look != null) PutOn(air, sun, look, night, place == Place.Snow);
                if (choice.Fog != FogLevel.None) AddFog(air, sun, choice.Fog, night, look?.Mist ?? own.VolumetricFogDensity);
            }

            AirFog = air.FogDensity;
            AirColor = air.FogLightColor;
            AirSky = air.FogSkyAffect;
            Vector3 unlit = look?.Unlit ?? Vector3.One;
            Brightness = new Color(unlit.X, unlit.Y, unlit.Z);
            Share("sun", sun.Basis.Z);
            Share("haze", Linear(air.FogLightColor));
            Share("unlit", unlit);
            Share("glint", (look?.Glint ?? Vector3.One) * (1.0f - Veil(choice.Fog)));
            Share("veil", choice.Fog != FogLevel.None ? 1.0f : look == null ? 0.0f : 0.45f);
            Share("windows", look == null ? 0.0f : night ? 1.0f : choice.Time == TimeOfDay.Dusk ? 0.45f : 0.0f);
            Share("city_sun", city && look != null ? Linear(sun.LightColor) * sun.LightEnergy : Vector3.Zero);
            Share("city_air", city && look != null ? Linear(look.Ambient) * look.AmbientEnergy : Vector3.Zero);
            return air;
        }

        private static void PutOn(Environment air, DirectionalLight3D sun, Look look, bool night, bool peaks)
        {
            sun.RotationDegrees = new Vector3(-look.High, look.From, 0.0f);
            air.BackgroundMode = Environment.BGMode.Sky;
            air.Sky = DaySky.Make(look.Top, look.Low, look.Haze, look.Sun, look.Cloud, sun.Basis.Z, night, peaks);
            air.AmbientLightSource = Environment.AmbientSource.Color;
            air.AmbientLightColor = look.Ambient;
            air.AmbientLightEnergy = look.AmbientEnergy;
            air.TonemapExposure = look.Exposure;
            air.FogDensity = look.Fog;
            air.FogLightColor = look.Haze;
            air.FogSkyAffect = 0.0f;
            air.FogSunScatter = 0.06f;
            if (look.Mist > 0.0f)
            {
                air.VolumetricFogDensity = look.Mist;
                air.VolumetricFogAlbedo = night ? new Color(0.7f, 0.8f, 1.0f) : Colors.White;
                air.VolumetricFogAmbientInject = night ? 0.25f : 0.05f;
            }

            if (night)
            {
                // One way of turning light into colour for every map's night, so lamps look the same on all of them.
                air.TonemapMode = Environment.ToneMapper.Filmic;
                air.TonemapWhite = 5.0f;
                air.GlowIntensity = 0.7f;
                air.GlowBloom = 0.0f;
                air.GlowHdrThreshold = 1.0f;
            }

            sun.LightEnergy = look.Energy;
            sun.LightColor = look.Sun;
            sun.LightVolumetricFogEnergy = look.Beams;
        }

        /// <summary>How far fog pulls the sun and sky toward its own colour.</summary>
        private static float Veil(FogLevel fog) => fog == FogLevel.Heavy ? 0.75f : fog == FogLevel.Light ? 0.35f : 0.0f;

        private static void AddFog(Environment air, DirectionalLight3D sun, FogLevel fog, bool night, float mist)
        {
            bool heavy = fog == FogLevel.Heavy;
            air.FogDensity = Mathf.Max(air.FogDensity, heavy ? 0.0135f : 0.0052f);
            air.FogSkyAffect = 1.0f;
            air.BackgroundMode = Environment.BGMode.Color; // no sky to see
            air.BackgroundColor = air.FogLightColor;
            // By day the plain fog does the thickening: thick mist gets no light under the trees and turns dark.
            air.VolumetricFogDensity = night ? (heavy ? 0.017f : 0.0075f) : mist * (heavy ? 0.35f : 0.8f);
            sun.LightEnergy *= 1.0f - Veil(fog) * 0.6f;
        }

        private static void Share(StringName name, Variant value) => RenderingServer.GlobalShaderParameterSet(name, value);

        private static Vector3 Linear(Color c)
        {
            Color l = c.SrgbToLinear();
            return new Vector3(l.R, l.G, l.B);
        }

        // ---- The looks ----------------------------------------------------------

        private static Color C(float r, float g, float b) => new Color(r, g, b);

        private static Look LookFor(Place place, TimeOfDay time)
        {
            if (place == Place.Forest) return Forest(time);

            // Open country: the coast, which the others change a little.
            Look look = time switch
            {
                TimeOfDay.Morning => new Look
                {
                    High = 20, Energy = 1.10f, Sun = C(1.0f, 0.80f, 0.55f), Ambient = C(0.70f, 0.76f, 0.92f), AmbientEnergy = 0.60f,
                    Haze = C(0.96f, 0.86f, 0.74f), Fog = 0.0010f, Top = C(0.25f, 0.48f, 0.82f), Low = C(1.0f, 0.84f, 0.64f), Cloud = C(1.0f, 0.90f, 0.78f),
                    Unlit = new Vector3(0.95f, 0.86f, 0.80f), Glint = new Vector3(1.0f, 0.82f, 0.60f),
                },
                TimeOfDay.Dusk => new Look
                {
                    High = 11, Energy = 1.15f, Sun = C(1.0f, 0.50f, 0.24f), Ambient = C(0.66f, 0.56f, 0.72f), AmbientEnergy = 0.66f,
                    Haze = C(0.80f, 0.48f, 0.42f), Fog = 0.0011f, Top = C(0.13f, 0.14f, 0.38f), Low = C(1.0f, 0.52f, 0.30f), Cloud = C(1.0f, 0.55f, 0.42f),
                    Unlit = new Vector3(0.62f, 0.46f, 0.48f), Glint = new Vector3(1.0f, 0.52f, 0.28f),
                },
                TimeOfDay.Night => new Look
                {
                    High = 42, Energy = 0.62f, Sun = C(0.50f, 0.64f, 1.0f), Ambient = C(0.22f, 0.32f, 0.58f), AmbientEnergy = 0.42f, Exposure = 1.30f,
                    Haze = C(0.035f, 0.055f, 0.11f), Fog = 0.0011f, Top = C(0.010f, 0.016f, 0.045f), Low = C(0.060f, 0.090f, 0.18f), Cloud = C(0.075f, 0.095f, 0.16f),
                    Unlit = new Vector3(0.055f, 0.080f, 0.15f), Glint = new Vector3(0.22f, 0.28f, 0.40f),
                },
                _ => new Look
                {
                    High = 62, Energy = 1.08f, Sun = C(1.0f, 0.97f, 0.92f), Ambient = C(0.80f, 0.87f, 0.97f), AmbientEnergy = 0.68f,
                    Haze = C(0.70f, 0.84f, 0.94f), Fog = 0.0004f, Top = C(0.06f, 0.28f, 0.68f), Low = C(0.62f, 0.80f, 0.93f), Cloud = C(1.0f, 0.99f, 0.97f),
                },
            };
            // Morning from one side and evening from the other, near where the map's own sun stands.
            float own = place == Place.Snow ? 128.0f : place == Place.Coast ? 145.0f : -30.0f;
            look = look with { From = own + (time == TimeOfDay.Morning ? -25.0f : time == TimeOfDay.Dusk ? 35.0f : 0.0f) };
            return place switch
            {
                Place.Snow => look with { Energy = look.Energy * 1.15f, High = look.High * 0.8f, AmbientEnergy = look.AmbientEnergy * 0.95f },
                Place.City => look with { Energy = look.Energy * 1.5f, AmbientEnergy = look.AmbientEnergy * 1.2f },
                Place.Plain => look with { Energy = look.Energy * 1.15f, AmbientEnergy = look.AmbientEnergy * (time == TimeOfDay.Night ? 1.0f : 0.9f) },
                _ => look,
            };
        }

        /// <summary>Under the trees everything is stronger: little of the light gets down to the road.</summary>
        private static Look Forest(TimeOfDay time)
        {
            return time switch
            {
                TimeOfDay.Morning => new Look
                {
                    High = 30, From = -122, Energy = 7.5f, Sun = C(1.0f, 0.78f, 0.50f), Ambient = C(0.60f, 0.72f, 0.84f), AmbientEnergy = 0.90f, Exposure = 1.30f,
                    Haze = C(0.86f, 0.80f, 0.66f), Fog = 0.0024f, Mist = 0.0052f, Beams = 2.4f, Top = C(0.46f, 0.66f, 0.90f), Low = C(1.0f, 0.88f, 0.68f), Cloud = C(1.0f, 0.93f, 0.82f),
                    Unlit = new Vector3(1.0f, 0.95f, 0.86f), Glint = new Vector3(1.2f, 1.1f, 1.0f),
                },
                TimeOfDay.Dusk => new Look
                {
                    High = 20, From = -140, Energy = 7.5f, Sun = C(1.0f, 0.50f, 0.20f), Ambient = C(0.56f, 0.55f, 0.82f), AmbientEnergy = 0.90f, Exposure = 1.30f,
                    Haze = C(0.66f, 0.46f, 0.36f), Fog = 0.0019f, Mist = 0.0022f, Beams = 1.6f, Top = C(0.24f, 0.22f, 0.50f), Low = C(1.0f, 0.55f, 0.32f), Cloud = C(1.0f, 0.60f, 0.45f),
                    Unlit = new Vector3(0.75f, 0.58f, 0.55f), Glint = new Vector3(1.0f, 0.60f, 0.38f),
                },
                TimeOfDay.Night => new Look
                {
                    High = 48, From = -60, Energy = 0.95f, Sun = C(0.50f, 0.64f, 1.0f), Ambient = C(0.22f, 0.32f, 0.58f), AmbientEnergy = 0.50f, Exposure = 1.30f,
                    Haze = C(0.035f, 0.055f, 0.11f), Fog = 0.0022f, Mist = 0.0026f, Beams = 0.8f, Top = C(0.010f, 0.016f, 0.045f), Low = C(0.045f, 0.070f, 0.15f), Cloud = C(0.06f, 0.08f, 0.14f),
                    Unlit = new Vector3(0.09f, 0.12f, 0.20f), Glint = new Vector3(0.12f, 0.17f, 0.30f),
                },
                _ => new Look
                {
                    High = 64, From = -125, Energy = 4.2f, Sun = C(1.0f, 0.96f, 0.88f), Ambient = C(0.62f, 0.74f, 0.80f), AmbientEnergy = 1.05f, Exposure = 1.30f,
                    Haze = C(0.66f, 0.76f, 0.78f), Fog = 0.0009f, Mist = 0.0010f, Beams = 1.0f, Top = C(0.22f, 0.46f, 0.82f), Low = C(0.72f, 0.84f, 0.92f), Cloud = C(1.0f, 0.99f, 0.97f),
                    Glint = new Vector3(0.7f, 0.7f, 0.7f),
                },
            };
        }
    }
}
