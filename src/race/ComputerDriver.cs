using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Drives a car in a race by itself, with the same controls a player has. It reads
    /// where its car is, the racing line and the other cars, and answers with
    /// steering, throttle, brake, slide and boost. It never touches the car itself,
    /// so an AI racer can't do anything a player couldn't. Who it is comes from
    /// AiRoster, how hard it tries from the race's AiLevel.
    /// </summary>
    public sealed class ComputerDriver : CarControls
    {
        private const float CarLength = 4.6f;
        private const float Settle = 14.0f;      // m/s^2 of turning below which a slide is let go
        private const int ThinkEvery = 4;        // ticks between looks at the traffic
        private const float RollOn = 42.0f, EaseOff = 9.0f; // after the finish: the speed it settles at (m/s), and how gently it gets there (m/s^2)

        public AiRacer Who { get; }
        public AiSkill Skill { get; }

        /// <summary>What it is up to, for tests: "", "pass", "defend", "slip", "back up".</summary>
        public string Doing { get; private set; } = "";
        public int Sample => _i;
        public RacingLine Line => _line;
        /// <summary>Energy from its timed start, as a share of the bar. Quick reactions time it better: about 24 to 29% on Hard, 6 to 24% on Easy.</summary>
        public float StartBonus { get; }

        private readonly AiField _field;
        private readonly Racer _me;
        private readonly RacingLine _main, _alternate;
        private readonly Random _random;
        private readonly int _turnToThink;
        private readonly float _form;            // this driver's pace on this day, about 1
        private readonly float _carPace;         // and what evens out the car it drives
        private readonly float _room;            // sideways metres it wants between cars
        private RacingLine _line;
        private int _i = -1;
        private float _rev;
        private int _tick;
        private Vector3 _last;
        private bool _drift;
        private float _shift, _wantShift;        // metres right of the racing line: now, and where it is heading
        private float _hold = 999.0f;            // the most speed the traffic ahead allows
        private double _time, _reaction;
        private float _rollOn = 999.0f;          // the most speed it wants since it finished
        private double _defendUntil, _defendAgain, _keepSideUntil;
        private double _stuck, _backUntil, _backAgain;
        private int _backed;
        private double _nextSlip, _slipUntil;
        private int _slip;
        private float _slipSide;

        public ComputerDriver(Race race, Racer me)
        {
            _field = race.Computers;
            _me = me;
            AiRacer racer = Who = AiRoster.Find(me.Name, me.Index);
            AiSkill skill = Skill = AiSkill.For(race.Setup.Level);
            (_main, _alternate) = _field.LinesFor(me.Craft);
            _line = _main;
            _random = _field.Dice();
            _turnToThink = me.Index;
            _form = 1.0f + skill.Spread * (racer.Form + 0.2f * (Roll() * 2.0f - 1.0f)); // good and bad days, but the best stay the best
            _carPace = AiRoster.CarPace.GetValueOrDefault(me.Craft.Profile.TuningId, 1.0f);
            _room = Mathf.Lerp(4.0f, 3.1f, racer.Bold);
            _reaction = skill.Reaction * (0.25f + 0.75f * Roll());
            _nextSlip = 8.0 + NextSlip();
            StartBonus = StartBoost.Worth(me.Craft.Tuning, me.Craft.Tuning.StartBoostAt + 0.6f * (float)_reaction);
        }

        private float Roll() => (float)_random.NextDouble();

        /// <summary>Seconds to the next small mistake: random, but never bunched up right after the last.</summary>
        private double NextSlip()
        {
            float perMinute = Skill.Slips * Who.Slips;
            return perMinute <= 0.0f ? 1e9 : (0.3 - 0.7 * Math.Log(1.0 - 0.99 * _random.NextDouble())) * 60.0 / perMinute;
        }

        public override void Update(HoverCraft craft, double delta)
        {
            float dt = (float)delta;
            _field.Look();
            Throttle = Brake = Steer = 0.0f;
            Drift = Boost = false;
            Vector3 pos = craft.GlobalPosition, velocity = craft.LinearVelocity;
            Vector3 nose = -craft.GlobalTransform.Basis.Z;
            float speed = velocity.Length();
            FindPlace(pos);
            _last = pos;
            RacingLine line = _line;
            int i = _i;
            float mine = (pos - line.Centre[i]).Dot(line.Right[i]) - line.Offset[i]; // where I really am, right of the line

            if (craft.Held)
            {
                _time = 0.0;
                _shift = _wantShift = mine; // leave the grid straight ahead
                _rev = _random.NextDouble() < 0.02 ? 1.0f - _rev : _rev;
                Throttle = _rev; // it goes nowhere yet, but it can be heard
                return;
            }

            _time += dt;
            if (_time < _reaction)
            {
                return;
            }

            bool coolDown = _me.Finished;
            float pace = _form * _carPace * (1.0f + _field.CatchUpFor(_me, Who, Skill));
            _tick++;
            bool settled = line.Steady[i];
            Slip(line, i, speed, settled || coolDown);
            if (((_tick + _turnToThink) & (ThinkEvery - 1)) == 0)
            {
                WatchTraffic(craft, line, i, mine, speed, settled);
            }

            float sideways = Mathf.Clamp(2.0f + speed * 0.09f, 2.0f, 7.0f) * (_time < 4.0 ? 0.6f : 1.0f);
            _shift = Mathf.MoveToward(_shift, _wantShift, sideways * dt);

            // Aim at the line a little way ahead, further at speed.
            int look = 5 + (int)(speed * 0.18f);
            int at = line.Wrap(i + look);
            float across = Mathf.Clamp(line.Offset[at] + _shift + (_slip == 2 ? _slipSide : 0.0f), line.Left[at], line.RightEdge[at]);
            Vector3 to = line.Centre[at] + line.Right[at] * across - pos;
            Vector3 heading = speed > 5.0f ? (velocity / speed).Lerp(nose, 0.5f) : nose;
            float angle = Turn(heading, to);
            Steer = Mathf.Clamp(angle * 4.0f, -1.0f, 1.0f);

            // How fast: the line's own speed, a bit less on the inside of it, times how bold this driver is today.
            int soon = line.Wrap(i + 3);
            float corner = Mathf.Min(Skill.Corner * pace, 1.03f) * (_slip == 1 ? 1.1f : 1.0f);
            float target = line.Speed[soon] * corner * Mathf.Sqrt(Mathf.Clamp(1.0f - line.Bend[soon] * _shift, 0.5f, 1.3f));
            float cap = craft.BaseTopSpeed * Skill.Straight * pace;
            if (Mathf.Abs(angle) > 1.2f) target = Mathf.Min(target, 14.0f); // pointing the wrong way: turn round first
            target = Mathf.Min(target, _hold);
            if (coolDown)
            {
                _rollOn = Mathf.Max(RollOn, Mathf.Min(_rollOn, speed) - EaseOff * dt);
                target = Mathf.Min(target, _rollOn);
            }

            target = Mathf.Max(target, line.NeedSpeed[i]);
            cap = Mathf.Max(cap, line.NeedSpeed[i]);
            if (line.FlatOut[i]) cap = Mathf.Max(cap, craft.BaseTopSpeed);

            Throttle = 1.0f;
            if (speed > target + 2.0f)
            {
                Throttle = 0.0f;
                Brake = Mathf.Clamp((speed - target) / 6.0f, 0.2f, 1.0f);
            }
            else if (speed > cap - 2.0f)
            {
                Throttle = Mathf.Clamp((cap - speed) * 0.5f, 0.05f, 1.0f); // cruising: easing off, not lifting
            }

            if (_slip == 3) Throttle = Mathf.Min(Throttle, 0.35f);

            if (line.Run[i]) _drift = false; // no sliding up the wall of an ice run
            else Slide(craft, line, i, speed);
            Boost = Skill.Boost > 0.0f && !coolDown && Throttle > 0.95f && !_drift && !settled
                && (craft.IsOffRoad ? speed < OffRoadBoostSpeed && Mathf.Abs(angle) < 0.6f : WantsBoost(line, i, speed));
            BackUp(craft, speed, angle, dt);
        }

        /// <summary>Angle from a heading to a direction on the ground: positive = to the right.</summary>
        private static float Turn(Vector3 from, Vector3 to)
        {
            return Mathf.Atan2(from.X * to.Z - from.Z * to.X, from.X * to.X + from.Z * to.Z);
        }

        // ----- Where am I

        private void FindPlace(Vector3 pos)
        {
            if (_i < 0 || pos.DistanceSquaredTo(_last) > 144.0f)
            {
                PutDown(pos);
                return;
            }

            int before = _i;
            _i = _line.Near(pos, _i);
            if (_line.Centre[_i].DistanceSquaredTo(pos) > 45.0f * 45.0f)
            {
                PutDown(pos); // a long way off the road: look for it afresh
                return;
            }

            if (_alternate != null && _i > _line.ForkAt && _i < _line.JoinAt && !On(_line, _i, pos))
            {
                // Knocked across at the fork: drive the road the car is on, or it aims at the other one through the wall.
                RacingLine other = _line == _main ? _alternate : _main;
                int k = other.Find(pos);
                if (On(other, k, pos))
                {
                    _line = other;
                    _i = k;
                    _drift = false;
                    _shift = _wantShift = (pos - other.Centre[k]).Dot(other.Right[k]) - other.Offset[k];
                }
            }

            if (before > _line.Count * 3 / 4 && _i < _line.Count / 4)
            {
                ChooseRoute(); // a new lap; both routes count samples the same way until they part
            }

            // A lap that only counts by the alternate route.
            if (_line == _main && _alternate != null && _i < _main.ForkAt && _me.Laps.MustTakeAlternate) _line = _alternate;
        }

        private static bool On(RacingLine line, int i, Vector3 pos)
        {
            Vector3 off = pos - line.Centre[i];
            float across = off.Dot(line.Right[i]);
            return line.Run[i] || (across > line.Left[i] - RacingLine.EdgeRoom && across < line.RightEdge[i] + RacingLine.EdgeRoom && Mathf.Abs(off.Dot(line.Up[i])) < 5.0f);
        }

        /// <summary>Just placed on the road (the grid, or put back after leaving it).</summary>
        private void PutDown(Vector3 pos)
        {
            bool first = _i < 0;
            _line = _main;
            _i = _main.Find(pos);
            if (_alternate != null)
            {
                int k = _alternate.Find(pos);
                if (_alternate.Centre[k].DistanceTo(pos) + 3.0f < _main.Centre[_i].DistanceTo(pos))
                {
                    _line = _alternate;
                    _i = k;
                }
                else if (first || _i < _main.ForkAt - 60)
                {
                    int fromEnd = _i - _main.Count;
                    ChooseRoute();
                    if (_i > _main.ForkAt) _i = _line.Count + fromEnd;
                }
            }

            _drift = false;
            _shift = _wantShift = (pos - _line.Centre[_i]).Dot(_line.Right[_i]) - _line.Offset[_i];
            _stuck = 0.0;
            _backUntil = 0.0;
            _backed = 0;
            _slip = 0;
        }

        private void ChooseRoute()
        {
            _line = _alternate != null && Roll() < Who.Explorer ? _alternate : _main;
        }

        // ----- Traffic

        /// <summary>
        /// Pick how far to run off the line. Every place across the road gets a price:
        /// for leaving the line, for moving over, for bad ground, and most of all for
        /// being where another car is. The cheapest wins, which passes, gives room and
        /// follows without a separate rule for each.
        /// </summary>
        private void WatchTraffic(HoverCraft craft, RacingLine line, int i, float mine, float speed, bool settled)
        {
            const int choices = 11;
            int look = line.Wrap(i + 5 + (int)(speed * 0.18f)), later = line.Wrap(i + 12 + (int)(speed * 0.35f));
            float low = Mathf.Max(line.Left[look] - line.Offset[look], line.Left[later] - line.Offset[later]);
            float high = Mathf.Min(line.RightEdge[look] - line.Offset[look], line.RightEdge[later] - line.Offset[later]);
            if (high < low) low = high = 0.5f * (low + high);

            Span<float> price = stackalloc float[choices];
            Span<float> place = stackalloc float[choices];
            float usual = Who.Side * (settled ? 0.3f : 1.0f);
            for (int k = 0; k < choices; k++)
            {
                float s = place[k] = Mathf.Lerp(low, high, k / (choices - 1.0f));
                price[k] = 0.45f * Mathf.Abs(s - usual) + 0.5f * Mathf.Abs(s - _shift)
                    + line.PatchCost(look, line.Offset[look] + s) + line.PatchCost(later, line.Offset[later] + s);
            }

            KeepSidesAtTheJoin(line, i, look, place, price);
            _hold = 999.0f;
            bool passing = false;
            Vector3 pos = craft.GlobalPosition;
            float reach = Mathf.Clamp(speed * 2.2f, 25.0f, 130.0f);
            foreach (AiField.Seen other in _field.Cars)
            {
                if (other.Racer == _me || other.Racer.Left || other.Racer.Ghost || other.Position.DistanceSquaredTo(pos) > reach * reach) continue;
                float along = (other.Position - pos).Dot(line.Along[i]);
                if (along < -22.0f) continue;
                int j = line.Near(other.Position, i + (int)(along * 0.5f), 12, 12);
                Vector3 off = other.Position - line.Centre[j];
                float there = off.Dot(line.Right[j]);
                if (Mathf.Abs(off.Dot(line.Up[j])) > 6.0f || there < line.Left[j] - 8.0f || there > line.RightEdge[j] + 8.0f) continue;
                int apart = j - i;
                if (apart > line.Count / 2) apart -= line.Count;
                if (apart < -line.Count / 2) apart += line.Count;
                float ahead = Mathf.Abs(apart) > 6 ? apart * TrackPath.Step : along;
                float theirSpeed = other.Velocity.Dot(line.Along[j]);
                float closing = speed - theirSpeed;
                float theirs = there - line.Offset[j]
                    + Mathf.Clamp(other.Velocity.Dot(line.Right[j]) - LineDrift(line, j, theirSpeed), -4.0f, 4.0f) * 0.25f;

                // Behind it: don't run into the back of it.
                if (ahead > 2.5f && ahead < 70.0f && Mathf.Min(Mathf.Abs(mine - theirs), Mathf.Abs(_wantShift - theirs) + 1.0f) < 3.0f)
                {
                    _hold = Mathf.Min(_hold, Mathf.Max(theirSpeed + (ahead - CarLength - 1.4f) * Mathf.Lerp(1.2f, 1.8f, Who.Bold), 6.0f));
                }

                if (ahead > CarLength + 0.8f)
                {
                    float time = (ahead - CarLength) / Mathf.Max(closing, 0.5f);
                    float near = Mathf.Max(1.0f - time / 2.4f, ahead < 14.0f ? 0.35f : 0.0f);
                    if (near > 0.0f)
                    {
                        passing |= closing > 0.5f;
                        for (int k = 0; k < choices; k++)
                        {
                            price[k] += 14.0f * near * Overlap(place[k] - theirs, _room);
                        }
                    }

                }
                else if (ahead > -CarLength - 0.8f)
                {
                    // Side by side: leave it a lane, whatever the line says.
                    float side = Mathf.Sign(mine - theirs);
                    for (int k = 0; k < choices; k++)
                    {
                        float gap = (place[k] - theirs) * side;
                        if (gap < _room) price[k] += 10.0f + 12.0f * (_room - gap);
                    }
                }
                else
                {
                    // Someone behind. Cover the line now and then; otherwise don't chop across in front of them.
                    bool threat = closing < -0.5f || ahead > -12.0f;
                    if (threat && !settled && Skill.Boost > 0.0f && _time > _defendAgain && _time > 12.0 && ahead < -7.0f && Roll() < 0.05f * Who.Defend)
                    {
                        _defendUntil = _time + 1.2;
                        _defendAgain = _time + 7.0;
                    }

                    bool defending = _time < _defendUntil;
                    for (int k = 0; k < choices && threat; k++)
                    {
                        float overlap = Overlap(place[k] - theirs, _room);
                        price[k] += defending && ahead < -7.0f ? 1.6f * (1.0f - overlap) : (ahead > -10.0f ? 2.5f * overlap * Mathf.Min(Mathf.Abs(place[k] - _shift), 1.0f) : 0.0f);
                    }
                }
            }

            int best = 0;
            for (int k = 1; k < choices; k++)
            {
                if (price[k] < price[best]) best = k;
            }

            _wantShift = place[best];
            Doing = _slip != 0 ? "slip" : (_time < _defendUntil ? "defend" : (passing ? "pass" : ""));
        }

        /// <summary>
        /// Where the two routes meet again, a car from each can arrive side by side at quite
        /// different speeds. The alternate route comes in from the right, so cars from it keep
        /// right for a moment, and the others leave them that side if anyone is coming.
        /// </summary>
        private void KeepSidesAtTheJoin(RacingLine line, int i, int look, Span<float> place, Span<float> price)
        {
            int past = i - line.JoinAt; // samples since the join, or before it if below 0
            if (line.JoinAt < 0 || past < -70 || past > 35)
            {
                return;
            }

            bool wary = line.Alternate;
            foreach (AiField.Seen other in _field.Cars)
            {
                if (wary || line.Alternate || other.Racer.Ghost || !other.Racer.Laps.OnAlternateRoute) continue;
                wary = other.Racer.Laps.Index - line.JoinAt > -60;
            }

            if (!wary && _time > _keepSideUntil) return;
            if (wary) _keepSideUntil = _time + 1.0;
            for (int k = 0; k < place.Length; k++)
            {
                float across = line.Offset[look] + place[k];
                price[k] += line.Alternate ? 1.5f * Mathf.Max(0.0f, 0.55f * line.RightEdge[look] - across) : 1.5f * Mathf.Max(0.0f, across - 0.35f * line.Left[look]);
            }
        }

        /// <summary>How fast the line itself moves across the road there, m/s to the right.</summary>
        private static float LineDrift(RacingLine line, int j, float speed)
        {
            return (line.Offset[line.Wrap(j + 2)] - line.Offset[line.Wrap(j - 2)]) / (4.0f * TrackPath.Step) * speed;
        }

        private static float Overlap(float apart, float room)
        {
            return Mathf.Max(0.0f, 1.0f - Mathf.Abs(apart) / room);
        }

        // ----- Sliding, boosting, slipping up and getting going again

        private void Slide(HoverCraft craft, RacingLine line, int i, float speed)
        {
            // Kick into a slide where the pads alone can't hold the turn, let go as the road
            // opens out, or a moment later if that earns the next level of drift boost.
            CraftTuning t = craft.Tuning;
            float bend = 0.0f;
            for (int k = 1; k <= 9; k += 2) bend += Mathf.Abs(line.Bend[line.Wrap(i + k)]);
            float need = bend / 5.0f * speed * speed;
            if (!_drift)
            {
                _drift = need > 0.94f * (t.Grip + t.JetTurnPush) && speed > 18.0f && Mathf.Abs(Steer) > 0.3f;
            }
            else if (need < Settle)
            {
                float charge = craft.BoostCharge;
                bool nearly = Nearly(charge, t.BoostChargeTime1, NearlySmall) || Nearly(charge, t.BoostChargeTime2, NearlyBig);
                _drift = nearly && need > 5.0f && Skill.Corner * _form > 0.9f;
            }

            Drift = _drift;
        }

        // How much of a level's charge time must be done before it's worth holding on for the rest.
        // Shares, not seconds, so they follow charge_time_1 and charge_time_2 in craft.cfg.
        private const float NearlySmall = 0.64f, NearlyBig = 0.8f;

        private static bool Nearly(float charge, float needed, float share)
        {
            return charge > needed * share && charge < needed;
        }

        // Off the road boost only helps a slow car, so above this speed (m/s) it would be energy wasted.
        private const float OffRoadBoostSpeed = 20.0f;

        /// <summary>Spend boost where it counts: straight road for the next second and a half, and nobody in the way.</summary>
        private bool WantsBoost(RacingLine line, int i, float speed)
        {
            int far = Mathf.Max(20, (int)(speed * 0.75f));
            for (int k = 0; k <= far; k += 4)
            {
                if (Mathf.Abs(line.Bend[line.Wrap(i + k)]) > 0.004f) return false;
            }

            return _hold > speed + 6.0f && Mathf.PosMod((float)_time + Who.Form * 3.0f, 8.0f) < 8.0f * Skill.Boost * Mathf.Clamp(0.75f + 0.5f * Who.Form, 0.0f, 1.0f);
        }

        /// <summary>A small mistake now and then, always coming into a corner: braking late, running wide or lifting.</summary>
        private void Slip(RacingLine line, int i, float speed, bool settled)
        {
            if (_slip != 0)
            {
                if (_time > _slipUntil || settled) _slip = 0;
                return;
            }

            if (_time < _nextSlip || settled) return;
            float bend = line.Bend[line.Wrap(i + (int)(speed * 0.4f))];
            if (Mathf.Abs(bend) < 0.007f) return; // wait for the next corner
            _slip = 1 + _random.Next(3);
            _slipSide = -Mathf.Sign(bend) * (2.0f + 2.0f * Roll());
            _slipUntil = _time + (_slip == 3 ? 0.7 : 1.4);
            _nextSlip = _time + NextSlip();
        }

        /// <summary>Nose against something: back off, turning toward the road, and try again.</summary>
        private void BackUp(HoverCraft craft, float speed, float angle, float dt)
        {
            if (_time < _backUntil)
            {
                Throttle = 0.0f;
                Brake = 1.0f;
                Drift = Boost = _drift = false;
                Steer = craft.LinearVelocity.Dot(-craft.GlobalTransform.Basis.Z) < -0.5f ? -Mathf.Sign(angle) : 0.0f; // steering swaps over in reverse
                Doing = "back up";
                return;
            }

            _stuck = speed < 2.5f && _time > _backAgain && craft.GroundedRays > 0 ? _stuck + dt : 0.0;
            if (_stuck > 0.7 && _backed < 3) // after three goes, hold the throttle and let the game put the car back
            {
                _backed++;
                _stuck = 0.0;
                _backUntil = _time + 0.9;
                _backAgain = _time + 2.4;
            }
            else if (speed > 25.0f)
            {
                _backed = 0;
            }
        }
    }
}
