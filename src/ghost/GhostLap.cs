using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// One recorded lap: where the car was at each moment of the lap clock. It is
    /// recorded and read by lap time, never by frame, so the frame rate can't change it.
    /// </summary>
    public sealed class GhostLap
    {
        public const int Stride = 8;                 // floats per sample: time, position, rotation
        public const float JumpDistance = 3.0f;      // further than this between two samples is a put-back, not driving
        private const double Interval = 1.0 / 60.0;  // seconds between samples
        private const double LongestLap = 600.0;     // stop recording here: nobody races a ten minute ghost

        private readonly List<float> _data;
        private int _at; // where the last read was, so the next one is found at once

        /// <summary>The finished lap's time in seconds, or -1 while it is being recorded.</summary>
        public double LapTime { get; private set; } = -1.0;
        public int Count => _data.Count / Stride;
        /// <summary>False for a lap that ran too long to keep.</summary>
        public bool Complete => LapTime > 0.0 && Count >= 2;
        public List<float> Data => _data;

        public GhostLap()
        {
            _data = new List<float>(Stride * 60 * 90);
        }

        public GhostLap(double lapTime, float[] data)
        {
            LapTime = lapTime;
            _data = new List<float>(data);
        }

        /// <summary>Note where the car is at this lap time. Call every physics tick.</summary>
        public void Record(double time, Transform3D car)
        {
            if (Count > 0 && time - Time(Count - 1) < Interval - 0.001)
            {
                return;
            }

            if (time <= LongestLap)
            {
                Add(time, car);
            }
        }

        /// <summary>Close the lap with the car's place as it crossed the line.</summary>
        public void Finish(double lapTime, Transform3D car)
        {
            if (lapTime > LongestLap)
            {
                return;
            }

            if (Count == 0 || lapTime > Time(Count - 1))
            {
                Add(lapTime, car);
            }

            LapTime = lapTime;
        }

        /// <summary>Where the car was at a lap time. Past the end it carries straight on over the line.</summary>
        public Transform3D At(double time)
        {
            int last = Count - 1;
            if (time >= Time(last))
            {
                Transform3D end = Sample(last);
                int before = Mathf.Max(0, last - 3);
                float span = Time(last) - Time(before);
                Vector3 moved = end.Origin - Sample(before).Origin;
                if (span > 0.0f && moved.Length() < JumpDistance * 3.0f)
                {
                    end.Origin += moved / span * (float)(time - Time(last));
                }

                return end;
            }

            if (_at >= last || Time(_at) > time)
            {
                _at = 0;
            }

            while (_at < last - 1 && Time(_at + 1) <= time)
            {
                _at++;
            }

            float from = Time(_at), to = Time(_at + 1);
            Transform3D a = Sample(_at);
            Transform3D b = Sample(_at + 1);
            float f = to > from ? Mathf.Clamp((float)(time - from) / (to - from), 0.0f, 1.0f) : 0.0f;
            if (a.Origin.DistanceTo(b.Origin) > JumpDistance)
            {
                return f < 1.0f ? a : b; // put back on the track: no gliding across the map
            }

            Quaternion turn = a.Basis.GetRotationQuaternion().Slerp(b.Basis.GetRotationQuaternion(), f);
            return new Transform3D(new Basis(turn), a.Origin.Lerp(b.Origin, f));
        }

        private float Time(int i) => _data[i * Stride];

        private Transform3D Sample(int i)
        {
            int k = i * Stride;
            var turn = new Quaternion(_data[k + 4], _data[k + 5], _data[k + 6], _data[k + 7]);
            return new Transform3D(new Basis(turn.Normalized()), new Vector3(_data[k + 1], _data[k + 2], _data[k + 3]));
        }

        private void Add(double time, Transform3D car)
        {
            Quaternion q = car.Basis.Orthonormalized().GetRotationQuaternion();
            _data.Add((float)time);
            _data.Add(car.Origin.X);
            _data.Add(car.Origin.Y);
            _data.Add(car.Origin.Z);
            _data.Add(q.X);
            _data.Add(q.Y);
            _data.Add(q.Z);
            _data.Add(q.W);
        }
    }
}
