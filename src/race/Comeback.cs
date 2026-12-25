using Godot;

namespace HoverRacer
{
    /// <summary>
    /// What happens after a car is put back on the road in a race. It comes back stopped, as a
    /// ghost: see-through, and nobody can bump it, nor it them. It turns solid once it is up to
    /// speed and has room round it. The PC that runs a car decides this, and tells the others.
    /// </summary>
    public static class Comeback
    {
        private const float TopShare = 0.8f;        // up to speed: this share of the car's top speed before momentum,
        private const float RoadShare = 0.85f;      // or of the speed this bit of road is taken at, if that is less
        private const double Longest = 8.0;         // seconds as a ghost for a car that never gets up to speed
        private const double WaitForRoom = 4.0;     // and at most this much longer if it is on top of another car
        private const float LookAhead = 1.0f;       // seconds of room it needs, so it doesn't turn solid in front of someone's nose
        private const float Beside = 3.2f, InLine = 5.2f, Above = 2.5f; // metres between two cars that leave room

        /// <summary>One tick as a ghost. True once the car is solid again.</summary>
        public static bool Done(Race race, Racer racer, double delta)
        {
            racer.GhostTime += delta;
            if (racer.GhostTime > Longest + WaitForRoom)
            {
                return true;
            }

            return (racer.GhostTime > Longest || UpToSpeed(race, racer)) && HasRoom(race, racer);
        }

        private static bool UpToSpeed(Race race, Racer racer)
        {
            (RacingLine line, int i) = On(race, racer);
            float enough = Mathf.Min(racer.Craft.BaseTopSpeed * TopShare, line.Speed[i] * RoadShare);
            return racer.Craft.LinearVelocity.Dot(line.Along[i]) >= enough;
        }

        /// <summary>No solid car touching it now or, at the speeds they're both going, in the next moment.</summary>
        private static bool HasRoom(Race race, Racer racer)
        {
            Basis basis = racer.Craft.GlobalBasis;
            foreach (Racer other in race.Racers)
            {
                if (other == racer || !other.Solid)
                {
                    continue; // two ghosts: whoever turns solid second waits for the first
                }

                Vector3 gap = other.Craft.GlobalPosition - racer.Craft.GlobalPosition;
                Vector3 closing = other.Craft.LinearVelocity - racer.Craft.LinearVelocity;
                for (float t = 0.0f; t <= LookAhead; t += 0.05f)
                {
                    Vector3 then = gap + closing * t;
                    if (Mathf.Abs(then.Dot(basis.X)) < Beside && Mathf.Abs(then.Dot(basis.Z)) < InLine && Mathf.Abs(then.Dot(basis.Y)) < Above)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// The put-back spot, moved across the road if another car is on it. Being a ghost it can
        /// come back inside one, but side by side looks better and it's sooner solid again.
        /// </summary>
        public static Transform3D Spot(Race race, Racer racer, Transform3D spot)
        {
            (RacingLine line, int i) = On(race, racer);
            foreach (float across in new[] { 0.0f, 4.5f, -4.5f, 7.0f, -7.0f })
            {
                if (across < line.Left[i] || across > line.RightEdge[i])
                {
                    continue; // not off the edge of a narrow road
                }

                Vector3 at = spot.Origin + spot.Basis.X * across;
                bool free = true;
                foreach (Racer other in race.Racers)
                {
                    free &= other == racer || other.Left || other.Craft.GlobalPosition.DistanceTo(at) > (across == 0.0f ? 9.0f : 4.0f);
                }

                if (free)
                {
                    return new Transform3D(spot.Basis, at);
                }
            }

            return spot;
        }

        /// <summary>The line for the road the car is on, and its place along it.</summary>
        private static (RacingLine line, int at) On(Race race, Racer racer)
        {
            (RacingLine main, RacingLine alternate) = race.Computers.LinesFor(racer.Craft);
            LapTimer laps = racer.Laps;
            return laps.OnAlternateRoute && alternate != null
                ? (alternate, alternate.Wrap(race.Track.BranchFrom + laps.BranchIndex))
                : (main, main.Wrap(laps.Index));
        }
    }
}
