using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// What the AI racers in one race share: the racing lines, a look at every car once
    /// a tick, and the catch-up.
    /// </summary>
    public sealed class AiField
    {
        /// <summary>One car as the AI racers see it this tick.</summary>
        public struct Seen
        {
            public Racer Racer;
            public Vector3 Position, Velocity;
        }

        private const float CatchUpFrom = 25.0f, CatchUpFull = 220.0f; // metres apart

        public Seen[] Cars { get; private set; } = Array.Empty<Seen>();

        private readonly Race _race;
        private readonly Dictionary<CraftTuning, (RacingLine main, RacingLine alternate)> _lines = new Dictionary<CraftTuning, (RacingLine, RacingLine)>();
        private ulong _looked = ulong.MaxValue;
        private float _first, _last; // how far the leading and the last person still racing have come
        private bool _people;

        public AiField(Race race)
        {
            _race = race;
        }

        /// <summary>A new set of dice for a driver, so no two races go the same way. Tests can fix the seed.</summary>
        public static int? Seed { get; set; }

        private int _handedOut;
        internal Random Dice() => Seed is int seed ? new Random(seed * 101 + _handedOut++) : new Random();

        /// <summary>The lines round this track for a car with this tuning, worked out the first time it's asked for.</summary>
        public (RacingLine main, RacingLine alternate) LinesFor(CraftTuning tuning)
        {
            if (!_lines.TryGetValue(tuning, out var lines))
            {
                TrackPath track = _race.Track;
                lines = (new RacingLine(track, tuning, false), track.Branch != null ? new RacingLine(track, tuning, true) : null);
                _lines[tuning] = lines;
            }

            return lines;
        }

        /// <summary>Take in where every car is. Only the first call in a tick does anything.</summary>
        public void Look()
        {
            ulong tick = Engine.GetPhysicsFrames();
            if (tick == _looked)
            {
                return;
            }

            _looked = tick;
            if (Cars.Length != _race.Racers.Count) Cars = new Seen[_race.Racers.Count];
            _people = false;
            _first = float.MinValue;
            _last = float.MaxValue;
            for (int i = 0; i < Cars.Length; i++)
            {
                Racer racer = _race.Racers[i];
                Cars[i] = new Seen { Racer = racer, Position = racer.Craft.GlobalPosition, Velocity = racer.Craft.LinearVelocity };
                if (racer.Driver == Driver.Computer || racer.Finished || racer.Left)
                {
                    continue;
                }

                _people = true;
                _first = Mathf.Max(_first, racer.Distance);
                _last = Mathf.Min(_last, racer.Distance);
            }
        }

        /// <summary>
        /// Mild catch-up, as a share of pace: AI racers well ahead of the people take it
        /// easier, and ones well behind try a little harder. It only changes how they
        /// drive, never what their cars can do.
        /// </summary>
        public float CatchUpFor(Racer racer, AiSkill skill)
        {
            if (!_race.Setup.CatchUp || !_people)
            {
                return 0.0f;
            }

            return skill.Push * Mathf.SmoothStep(CatchUpFrom, CatchUpFull, _last - racer.Distance)
                - skill.Ease * Mathf.SmoothStep(CatchUpFrom, CatchUpFull, racer.Distance - _first);
        }
    }
}
