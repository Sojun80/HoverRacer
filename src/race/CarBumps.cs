using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Cars bumping each other. They have no hard contact in the physics: two that touch
    /// are pushed apart along the road, a bit bouncily, by their weights. So they
    /// can't lock together, climb each other, spin or be thrown in the air. A push
    /// toward an open edge fades out close to it, and the car that pushed gets it instead.
    /// Each car's half is worked out from its own side only, so over a network each
    /// PC can do the cars it runs and both agree.
    /// </summary>
    public static class CarBumps
    {
        // A car is a rounded bar: this far either way from its middle, and this thick.
        private const float HalfBar = 0.75f, Radius = 1.45f;
        private const float Level = 1.5f;        // metres of height apart that count as passing over
        private const float Bounce = 0.35f;
        private const float PushApart = 45.0f;   // m/s^2 for each metre they overlap
        private const float MostSideways = 6.0f; // m/s across the road from one knock
        private const float EdgeCare = 5.0f;     // metres from an open edge where the push starts to fade

        /// <summary>Called for each knock (not for leaning on each other), with how hard in m/s and where.</summary>
        public delegate void Knock(Racer a, Racer b, float speed, Vector3 at);

        public static void Tick(TrackPath track, IReadOnlyList<Racer> racers, float dt, Knock knock)
        {
            for (int i = 0; i < racers.Count; i++)
            {
                for (int j = i + 1; j < racers.Count; j++)
                {
                    Racer a = racers[i], b = racers[j];
                    if (a.Solid && b.Solid && (a.RunHere || b.RunHere))
                    {
                        Pair(track, a, b, dt, knock);
                    }
                }
            }
        }

        private static void Pair(TrackPath track, Racer a, Racer b, float dt, Knock knock)
        {
            Transform3D ta = a.Craft.GlobalTransform, tb = b.Craft.GlobalTransform;
            Vector3 gap = tb.Origin - ta.Origin;
            if (gap.LengthSquared() > 36.0f)
            {
                return;
            }

            Vector3 up = (ta.Basis.Y + tb.Basis.Y).Normalized();
            if (Mathf.Abs(gap.Dot(up)) > Level)
            {
                return;
            }

            // Closest points of the two bars, looking straight down on them.
            Vector3 Flat(Vector3 v) => v - up * v.Dot(up);
            Vector3 fa = Flat(ta.Basis.Z).Normalized() * HalfBar, fb = Flat(tb.Basis.Z).Normalized() * HalfBar;
            Vector3 pa = Flat(ta.Origin), pb = Flat(tb.Origin);
            Vector3[] near = Geometry3D.GetClosestPointsBetweenSegments(pa - fa, pa + fa, pb - fb, pb + fb);
            Vector3 apart = near[1] - near[0];
            float distance = apart.Length(), overlap = 2.0f * Radius - distance;
            if (overlap <= 0.0f)
            {
                return;
            }

            Vector3 n = distance > 0.05f ? apart / distance : (Flat(gap).Length() > 0.05f ? Flat(gap).Normalized() : ta.Basis.X);
            float closing = (a.Craft.LinearVelocity - b.Craft.LinearVelocity).Dot(n);
            float ma = a.Craft.Mass, mb = b.Craft.Mass, shareA = mb / (ma + mb), shareB = ma / (ma + mb);
            float part = PushApart * overlap * dt; // speed apart, shared by weight
            if (closing > 0.0f)
            {
                part += closing * (1.0f + Bounce);
                if (closing > 1.0f)
                {
                    knock?.Invoke(a, b, closing, (ta.Origin + tb.Origin) * 0.5f);
                }
            }

            Vector3 pushA = -n * part * shareA, pushB = n * part * shareB;
            Vector3 lostA = Gentle(track, a, ref pushA), lostB = Gentle(track, b, ref pushB);
            if (a.RunHere) a.Craft.Shove(pushA - lostB);
            if (b.RunHere) b.Craft.Shove(pushB - lostA);
        }

        /// <summary>
        /// Limits a push across the road, more so toward an open edge close by.
        /// Returns what was held back near an edge, for the other car to take.
        /// </summary>
        private static Vector3 Gentle(TrackPath track, Racer racer, ref Vector3 push)
        {
            LapTimer laps = racer.Laps;
            TrackPath road = laps.OnAlternateRoute ? track.Branch : track;
            int i = road.Wrap(laps.OnAlternateRoute ? laps.BranchIndex : laps.Index);
            Vector3 right = road.Rights[i];
            float side = push.Dot(right), kept = Mathf.Clamp(side, -MostSideways, MostSideways), held = 0.0f;
            bool open = (side < 0.0f ? road.LeftWalls[i] : road.RightWalls[i]) <= 0.0f;
            if (open)
            {
                float at = (racer.Craft.GlobalPosition - road.Points[i]).Dot(right) * Mathf.Sign(side);
                float room = road.HalfWidth(i) - 1.5f - at;
                float care = room < -1.5f ? 1.0f : Mathf.Clamp(room / EdgeCare, 0.0f, 1.0f); // already off the road: nothing to protect
                held = kept * (1.0f - care);
                kept -= held;
            }

            push += right * (kept - side);
            return right * held;
        }
    }
}
