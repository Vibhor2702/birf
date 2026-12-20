using System;
using UnityEngine;

namespace SantaLost
{
    public enum Sfx { Blip, Confirm, Jump, Land, Punch, Smash, Web, Shoot, Dash, Pickup, Hurt, Honk, Bell }

    /// <summary>
    /// Renders every placeholder sound effect into an AudioClip once, at load. Clips are written with SetData
    /// instead of a live audio callback because Unity does not support OnAudioFilterRead in a browser.
    /// </summary>
    public static class SfxSynth
    {
        const int Rate = 22050;

        public static AudioClip Render(Sfx id)
        {
            switch (id)
            {
                case Sfx.Blip: return Tone(id, 0.06f, 880, 880, 0.35f, 0f, Square);
                case Sfx.Confirm: return Tone(id, 0.16f, 520, 1040, 0.35f, 0f, Square);
                case Sfx.Jump: return Tone(id, 0.18f, 240, 620, 0.4f, 0f, Square);
                case Sfx.Land: return Tone(id, 0.14f, 130, 50, 0.7f, 0.35f, Sine);
                case Sfx.Punch: return Tone(id, 0.12f, 190, 60, 0.8f, 0.5f, Sine);
                case Sfx.Smash: return Tone(id, 0.45f, 110, 35, 0.9f, 0.7f, Sine);
                case Sfx.Web: return Tone(id, 0.22f, 1500, 350, 0.3f, 0.6f, Saw);
                case Sfx.Shoot: return Tone(id, 0.16f, 1300, 160, 0.4f, 0.15f, Saw);
                case Sfx.Dash: return Tone(id, 0.25f, 300, 900, 0.3f, 0.8f, Sine);
                case Sfx.Pickup: return Tone(id, 0.28f, 660, 1320, 0.35f, 0f, Sine);
                case Sfx.Hurt: return Tone(id, 0.25f, 420, 130, 0.45f, 0.2f, Saw);
                case Sfx.Honk: return Tone(id, 0.4f, 330, 325, 0.4f, 0f, Square);
                default: return Bell(id);
            }
        }

        static float Sine(float p) => Mathf.Sin(p * Mathf.PI * 2f);
        static float Square(float p) => p < 0.5f ? 1f : -1f;
        static float Saw(float p) => 2f * p - 1f;

        /// <summary>Pitch sweep in Hz, mixed with filtered noise, with a short attack and a decay.</summary>
        static AudioClip Tone(Sfx id, float seconds, float from, float to, float gain, float noise, Func<float, float> wave)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            var rng = new System.Random(1000 + (int)id);
            float phase = 0f, filtered = 0f;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                phase = Mathf.Repeat(phase + Mathf.Lerp(from, to, k) / Rate, 1f);
                filtered += 0.35f * ((float)rng.NextDouble() * 2f - 1f - filtered);
                float envelope = Mathf.Min(1f, i / (0.004f * Rate)) * (1f - k) * (1f - k);
                data[i] = Mathf.Lerp(wave(phase), filtered * 2f, noise) * envelope * gain;
            }
            return Make(id, data);
        }

        /// <summary>Struck metal: a few decaying sines whose ratios are not harmonic.</summary>
        static AudioClip Bell(Sfx id)
        {
            float[] ratio = { 1f, 2.41f, 3.9f, 5.3f };
            var data = new float[Rate];
            for (int i = 0; i < data.Length; i++)
            {
                float time = i / (float)Rate, v = 0f;
                for (int p = 0; p < ratio.Length; p++)
                    v += Mathf.Sin(time * 520f * ratio[p] * Mathf.PI * 2f) * Mathf.Exp(-time * (3f + p * 2.5f)) / (p + 1);
                data[i] = v * 0.3f;
            }
            return Make(id, data);
        }

        static AudioClip Make(Sfx id, float[] data)
        {
            var clip = AudioClip.Create("sfx_" + id, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
