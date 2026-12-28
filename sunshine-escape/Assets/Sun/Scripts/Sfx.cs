using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunEscape
{
    /// <summary>Short mono foley, generated once. No streaming callbacks or audio thread required.</summary>
    public sealed class Sfx
    {
        const int Rate = 24000;
        const int Channels = 4;
        const float Tau = 2f * Mathf.PI;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
        readonly AudioSource[] voices = new AudioSource[Channels];
        readonly float[] started = new float[Channels];
        bool muted;

        public Sfx(GameObject listener)
        {
            for (int i = 0; i < Channels; i++)
            {
                AudioSource a = listener.AddComponent<AudioSource>();
                a.playOnAwake = false;
                a.loop = false;
                a.spatialBlend = 0f;
                a.dopplerLevel = 0;
                voices[i] = a;
            }
            if (!clips.TryGetValue("click", out var clip) || !clip) Generate();
        }

        public void Mute(bool muted)
        {
            this.muted = muted;
            if (muted)
                foreach (var a in voices) if (a) a.Stop();
        }

        public void Play(string id, float volume = 1f)
        {
            if (muted || volume <= 0 || string.IsNullOrEmpty(id) ||
                !clips.TryGetValue(id, out var clip) || !clip) return;
            int index = -1, oldest = -1;
            float now = Time.unscaledTime;
            for (int i = 0; i < Channels; i++)
            {
                var voice = voices[i];
                if (!voice || !voice.isActiveAndEnabled) continue;
                if (voice.clip == clip && now - started[i] < .045f) return;
                if (!voice.isPlaying) index = i;
                if (oldest < 0 || started[i] < started[oldest]) oldest = i;
            }
            if (index < 0)
            {
                if (oldest < 0 || id == "step" || id == "bounce" || id == "click") return;
                index = oldest;
            }
            AudioSource a = voices[index];
            a.Stop();
            a.clip = clip;
            a.volume = Mathf.Clamp01(volume) / Channels;
            started[index] = now;
            a.Play();
        }

        // Phase in cycles lets a falling pitch be integrated without a frame-dependent oscillator.
        static float Wave(float phase) => Mathf.Sin(Tau * phase);
        static float Decay(float t, float speed) => Mathf.Exp(-t * speed);
        static float Puff(float t, float center, float width)
        {
            float u = Mathf.Clamp01(1 - Mathf.Abs(t-center)/width);
            return u*u*(3f-2f*u);
        }

        // Three noise bands are derived from the same deterministic sequence.
        delegate float Sound(float t, float high, float mid, float bass);
        static void Make(string key, float duration, Sound sample)
        {
            int length = Mathf.CeilToInt(duration*Rate);
            float[] data = new float[length];
            var rng = new System.Random(7807 + 31*length);
            float lp = 0, low = 0, peak = .001f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                float white = (float)rng.NextDouble()*2f-1f;
                lp += (white-lp)*.38f;
                low += (lp-low)*.084f;
                float value = sample(t, white-lp, 2f*(lp-low), 4f*low);
                value *= Mathf.Clamp01(t*720f)*Mathf.Clamp01((length-1-i)/(Rate*.014f));
                peak = Mathf.Max(peak, Mathf.Abs(value));
                data[i] = value;
            }
            for (int i = 0; i < length; i++) data[i] *= .94f / peak;
            var clip = AudioClip.Create("Sunshine " + key, length, 1, Rate, false);
            clip.SetData(data, 0);
            clips[key] = clip;
        }

        static void Generate()
        {
            Make("start", .36f, (t,h,m,b) =>
                Puff(t,.119f,.12f)*(b+.4f*m) + Puff(t,.225f,.025f)*(Wave(218*t)+.4f*h)
                + Puff(t,.267f,.049f)*(.37f*m+Wave(102*t)));
            Make("paper", .32f, (t,h,m,b) =>
                (Puff(t,.07f,.07f)+.5f*Puff(t,.15f,.034f)+.8f*Puff(t,.21f,.094f))*(h+.47f*m));
            Make("stamp", .27f, (t,h,m,b) =>
                (Wave(97*t+.8f*(1-Decay(t,54)))+.77f*b)*Decay(t,24)
                +(m+.58f*h)*Decay(t,81) + Puff(t,.073f,.019f)*(.63f*Wave(377*t)+m*.65f));
            Make("mic", .43f, (t,h,m,b) =>
                (m+b)*Decay(t,25)+Puff(t,.15f,.12f)*(.62f*Wave(1600*t+.47f*Wave(10*t))+.25f*h)
                +.37f*m*Puff(t,.298f,.113f));
            Make("bounce", .21f, (t,h,m,b) =>
                (Wave(116*t+1.49f*(1-Decay(t,60)))+.36f*Wave(321*t))*Decay(t,24)+m*Decay(t,104));
            Make("alert", .45f, (t,h,m,b) =>
                (Puff(t,.083f,.081f)+Puff(t,.32f,.09f))*(Wave(t*562)+.26f*Wave(t*1686)+.1f*m));
            Make("hiss", .53f, (t,h,m,b) =>
                (.35f*m+h)*(1+.11f*Wave(57*t))*(Puff(t,.066f,.064f)+.97f*Puff(t,.219f,.28f)));
            Make("moo", .78f, (t,h,m,b) =>
            {
                float phase = t*(118-31*t)+.16f*Wave(4.9f*t);
                return Puff(t,.334f,.45f)*(Wave(phase)+.68f*Wave(2*phase)+.43f*Wave(3*phase)
                    +.22f*Wave(5*phase)+.09f*b);
            });
            Make("bird", .42f, (t,h,m,b) =>
            {
                float phase = 385*t+.43f*Wave(7*t)+.057f*Wave(42*t);
                return (Puff(t,.094f,.086f)+.8f*Puff(t,.288f,.124f))*
                    (.64f*Wave(phase)+Wave(phase*2)+.14f*m);
            });
            Make("bell", .86f, (t,h,m,b) =>
                Wave(838*t)*Decay(t,5.2f)+.49f*Wave(1372*t)*Decay(t,7)+.39f*Wave(2516*t)*Decay(t,13)
                +.44f*h*Decay(t,105));
            Make("bonk", .33f, (t,h,m,b) =>
                (Wave(164*t+1.1f*(1-Decay(t,52)))+.45f*Wave(421*t))*Decay(t,15)+.95f*m*Decay(t,72));
            Make("gate", .73f, (t,h,m,b) =>
                (b+.38f*m)*(.32f+.68f*Mathf.Abs(Wave(15*t)))*Puff(t,.29f,.33f)
                +Puff(t,.589f,.033f)*(1.4f*Wave(87*t)+m)+.36f*Wave(531*t)*Puff(t,.65f,.075f));
            Make("win", .82f, (t,h,m,b) =>
                (1.12f*b+.48f*h)*Decay(t,18)
                +Puff(t,.366f,.44f)*(m+.53f*h)*(.56f+.25f*Wave(16*t)+.19f*Wave(37*t)));
            Make("loss", .61f, (t,h,m,b) =>
                (Wave(t*(216-145*t)+.063f*Wave(23*t))+.34f*b)*Decay(t,3.9f));
            Make("step", .145f, (t,h,m,b) =>
                (Wave(t*81)+1.35f*b)*Decay(t,37)+Puff(t,.068f,.061f)*.48f*m);
            Make("throw", .227f, (t,h,m,b) =>
                Puff(t,.098f,.125f)*(b+.8f*m+2.6f*t*h));
            Make("pickup", .153f, (t,h,m,b) =>
                Wave(t*(310+1400*t))*Decay(t,26)+.7f*m*Decay(t,68));
            Make("click", .066f, (t,h,m,b) =>
                (Wave(t*1060)+.61f*h+.32f*Wave(t*2030))*Decay(t,84));
            Make("whistle", .49f, (t,h,m,b) =>
                Puff(t,.197f,.286f)*(Wave(1884*t+.079f*Wave(39*t))*(.8f+.17f*Wave(52*t))
                +.4f*Wave(1948*t)+.27f*h));
        }
    }
}
