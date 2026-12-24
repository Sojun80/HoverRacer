using Godot;

namespace HoverRacer
{
    /// <summary>Player settings kept between runs, in settings.cfg in the game's user folder.</summary>
    public static class GameSettings
    {
        private const string File = "user://settings.cfg";

        /// <summary>The detail level saved last time, or the middle setting on a first run.</summary>
        public static float LoadDetail()
        {
            var config = new ConfigFile();
            if (config.Load(File) != Error.Ok)
            {
                return SceneryDetail.Default;
            }

            return Mathf.Clamp((float)config.GetValue("graphics", "detail", SceneryDetail.Default), 0.0f, 1.0f);
        }

        /// <summary>Whether the best lap ghost is shown (on unless switched off).</summary>
        public static bool LoadGhost()
        {
            var config = new ConfigFile();
            return config.Load(File) != Error.Ok || config.GetValue("race", "ghost", true).AsBool();
        }

        public static void SaveGhost(bool on)
        {
            var config = new ConfigFile();
            config.Load(File);
            config.SetValue("race", "ghost", on);
            config.Save(File);
        }

        public static void SaveDetail(float level)
        {
            var config = new ConfigFile();
            config.Load(File);
            config.SetValue("graphics", "detail", level);
            config.Save(File);
        }

        /// <summary>Which of a car's engine sounds was on last time, counting from 0.</summary>
        public static int LoadEngine(string car)
        {
            var config = new ConfigFile();
            return config.Load(File) != Error.Ok ? 0 : (int)config.GetValue(car, "engine", 0).AsDouble();
        }

        public static void SaveEngine(string car, int engine)
        {
            var config = new ConfigFile();
            config.Load(File);
            config.SetValue(car, "engine", engine);
            config.Save(File);
        }

        public static string LoadText(string section, string key, string fallback)
        {
            var config = new ConfigFile();
            return config.Load(File) != Error.Ok ? fallback : config.GetValue(section, key, fallback).AsString();
        }

        public static int LoadNumber(string section, string key, int fallback)
        {
            var config = new ConfigFile();
            return config.Load(File) != Error.Ok ? fallback : (int)config.GetValue(section, key, fallback).AsDouble();
        }

        public static void SaveText(string section, string key, string value) => Save(section, key, value);
        public static void SaveNumber(string section, string key, int value) => Save(section, key, value);

        /// <summary>The car driven last time, by its Id, or "" on a first run.</summary>
        public static string LoadCar() => LoadText("race", "car", "");
        public static void SaveCar(string car) => Save("race", "car", car);

        private static void Save(string section, string key, Variant value)
        {
            var config = new ConfigFile();
            config.Load(File);
            config.SetValue(section, key, value);
            config.Save(File);
        }

        private const float DefaultVolume = 0.8f;

        /// <summary>Music or effects volume (0 to 1) saved last time.</summary>
        public static float LoadVolume(string name)
        {
            var config = new ConfigFile();
            return config.Load(File) != Error.Ok ? DefaultVolume : Mathf.Clamp((float)config.GetValue("audio", name, DefaultVolume), 0.0f, 1.0f);
        }

        public static void SaveVolume(string name, float volume)
        {
            var config = new ConfigFile();
            config.Load(File);
            config.SetValue("audio", name, volume);
            config.Save(File);
        }
    }
}
