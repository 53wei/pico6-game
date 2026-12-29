using UnityEngine;

namespace SunEscape
{
    // One short, in-memory take. Only world-space poses are recorded, never camera images or audio.
    public sealed class EchoTake
    {
        public const float Window = 7f;
        const int Rate = 30, Capacity = Rate * 7 + 3;

        public struct Pose
        {
            public Vector3 point;
            public float yaw;
            public Pose(Vector3 p, float y){point = p; yaw = y;}
            public static Pose Between(Pose a, Pose b, float t) =>
                new Pose(Vector3.Lerp(a.point,b.point,t),Mathf.LerpAngle(a.yaw,b.yaw,t));
        }

        readonly Pose[] samples = new Pose[Capacity];
        Pose last;
        int ticks;
        float elapsed;
        public float Duration => Mathf.Min(Window,elapsed);
        public bool Saved { get; private set; }

        public void Reset(Vector3 point, float yaw)
        {
            elapsed = 0;
            ticks = 0;
            Saved = false;
            samples[0] = last = new Pose(point,yaw);
        }

        public void Append(float dt, Vector3 point, float yaw)
        {
            if(dt <= 0) return;
            Pose now = new Pose(point,yaw);
            float end = elapsed + dt;
            // Resample irregular headsets and desktop frames onto the same timeline.
            while((ticks+1)/(float)Rate <= end)
            {
                ++ticks;
                float fraction = (ticks/(float)Rate-elapsed)/dt;
                samples[ticks % Capacity] = Pose.Between(last,now,fraction);
            }
            last = now;
            elapsed = end;
        }

        public void Save(EchoTake live)
        {
            live.samples.CopyTo(samples,0);
            last = live.last;
            ticks = live.ticks;
            elapsed = live.elapsed;
            Saved = true;
        }

        public Pose At(float seconds)
        {
            if(seconds >= Duration) return last;
            float absolute = elapsed-Duration+Mathf.Max(0,seconds);
            int i = Mathf.Min(ticks,Mathf.FloorToInt(absolute*Rate));
            var a = samples[i % Capacity];
            if(i == ticks)
                return Pose.Between(a,last,Mathf.InverseLerp(i/(float)Rate,elapsed,absolute));
            return Pose.Between(a,samples[(i+1)%Capacity],absolute*Rate-i);
        }
    }
}
