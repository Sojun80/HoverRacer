using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Drives a car in a race by itself. This is a plain stand-in that follows the middle of
    /// the road, slows for bends and keeps off cars ahead, so races can be built and tested.
    /// </summary>
    public sealed class ComputerDriver : CarControls
    {
        private readonly Race _race;
        private readonly Racer _me;

        public ComputerDriver(Race race, Racer me)
        {
            _race = race;
            _me = me;
        }

        public override void Update(HoverCraft craft, double delta)
        {
            TrackPath road = _me.Laps.OnAlternateRoute ? _race.Track.Branch : _race.Track;
            int at = _me.Laps.OnAlternateRoute ? _me.Laps.BranchIndex : _me.Laps.Index;
            float speed = craft.LinearVelocity.Length();
            int ahead = road.Wrap(at + 6 + (int)(speed * 0.2f));
            float lane = (_me.Index % 2 == 0 ? -1.0f : 1.0f) * Mathf.Min(3.5f, road.HalfWidth(ahead) * 0.35f);
            Vector3 to = road.Points[ahead] + road.Rights[ahead] * lane - craft.GlobalPosition;
            Vector3 nose = -craft.GlobalTransform.Basis.Z;
            to.Y = nose.Y = 0.0f;
            Steer = Mathf.Clamp(-nose.SignedAngleTo(to, Vector3.Up) * 3.5f, -1.0f, 1.0f);

            // Slow enough for the sharpest bend within braking distance.
            float safe = 200.0f;
            for (int k = 0; k <= 10 + (int)(speed * speed / 120.0f); k += 3)
            {
                int i = road.Wrap(at + k), j = road.Wrap(at + k + 6);
                float bend = road.Tangents[i].AngleTo(road.Tangents[j]) / (6 * TrackPath.Step);
                float corner = Mathf.Sqrt(26.0f / Mathf.Max(bend, 0.0001f));
                safe = Mathf.Min(safe, Mathf.Sqrt(corner * corner + 2.0f * 28.0f * k * TrackPath.Step));
            }

            Throttle = speed < safe ? 1.0f : 0.0f;
            Brake = speed > safe + 2.0f ? Mathf.Clamp((speed - safe) / 8.0f, 0.2f, 1.0f) : 0.0f;
        }
    }
}
