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

        private const float CatchUpFrom = 25.0f, CatchUpFull = 220.0f, OutOfSight = 300.0f; // metres apart

        public Seen[] Cars { get; private set; } = Array.Empty<Seen>();

        private readonly Race _race;
        private readonly Dictionary<string, (RacingLine main, RacingLine alternate)> _lines = new Dictionary<string, (RacingLine, RacingLine)>();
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

        /// <summary>The lines round this track for a kind of car, worked out the first time they're asked for.</summary>
        public (RacingLine main, RacingLine alternate) LinesFor(HoverCraft craft)
        {
            if (!_lines.TryGetValue(craft.Profile.Id, out var lines))
            {
                CraftTuning tuning = craft.Tuning;
                TrackPath track = _race.Track;
                lines = (new RacingLine(track, tuning, false), track.Branch != null ? new RacingLine(track, tuning, true) : null);
                _lines[craft.Profile.Id] = lines;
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
                if (racer.Driver == Driver.Computer || racer.Left)
                {
                    continue;
                }

                // Someone who has finished still counts as the one in front, just not as one to wait for.
                _first = Mathf.Max(_first, racer.Distance);
                if (!racer.Finished)
                {
                    _people = true;
                    _last = Mathf.Min(_last, racer.Distance);
                }
            }
        }

        /// <summary>
        /// Mild catch-up, as a share of pace: an AI racer well ahead of the person it races
        /// takes it easier, a good deal easier once it is out of their sight, and one well
        /// behind tries a little harder. The best barely wait and the slowest are never hurried. With two or more people racing, the quicker half of
        /// the field goes by the one in front and the slower half by the one at the back, so
        /// everyone has company. It only changes how they drive, never what their cars can do.
        /// </summary>
        public float CatchUpFor(Racer racer, AiRacer who, AiSkill skill)
        {
            if (!_race.Setup.CatchUp || !_people)
            {
                return 0.0f;
            }

            // The quickest settle a little way in front of their person and the slowest behind.
            float ahead = racer.Distance - (who.Form > 0.0f ? _first : _last) + skill.Yield * (0.5f - who.Form);

            // It must not bunch the field up: the best racers hardly wait, so a win has to be
            // earned, and the slowest are never hurried along, so there is someone to beat.
            float waits = Mathf.Lerp(1.0f, 0.25f, Mathf.Clamp(who.Form, 0.0f, 1.0f));
            float hurries = Mathf.Clamp(0.5f + who.Form, 0.0f, 1.0f);
            return skill.Push * hurries * Mathf.SmoothStep(CatchUpFrom, CatchUpFull, -ahead)
                - skill.Ease * waits * (Mathf.SmoothStep(CatchUpFrom, CatchUpFull, ahead) + 1.2f * Mathf.SmoothStep(OutOfSight, 3.0f * OutOfSight, ahead));
        }
    }
}
