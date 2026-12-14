using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace KosucuOyunu.EditorTools
{
    /// <summary>
    /// Synthesises the music loop and all sound effects (sine / square / triangle oscillators,
    /// noise and envelopes) and writes them as 16-bit mono WAV files. No third-party audio.
    /// </summary>
    public static class ProceduralAudio
    {
        public const string Folder = "Assets/KosucuOyunu/Audio";
        const int Rate = 22050;

        [MenuItem("Kosucu/2 Generate Audio")]
        public static void GenerateAll()
        {
            Directory.CreateDirectory(Folder);
            Write("Music_Loop", Music());
            Write("Sfx_Coin", Tone(0.18f, t => t < 0.07f ? 988f : 1319f, Wave.Square, 0.35f));
            Write("Sfx_Jump", Tone(0.22f, t => 300f + 900f * t / 0.22f, Wave.Triangle, 0.6f));
            Write("Sfx_Shoot", Tone(0.16f, t => 1400f - 1100f * t / 0.16f, Wave.Square, 0.3f));
            Write("Sfx_Hit", Hit());
            Write("Sfx_Thud", Thud());
            Write("Sfx_Finish", Arpeggio(new[] { 523f, 659f, 784f, 1047f, 1319f }, 0.11f));
            Write("Sfx_Click", Tone(0.04f, _ => 1800f, Wave.Sine, 0.4f));
            AssetDatabase.Refresh();
        }

        public static AudioClip Load(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Folder}/{name}.wav");

        enum Wave { Sine, Square, Triangle }

        static float Osc(Wave wave, float phase)
        {
            float p = phase - Mathf.Floor(phase);
            switch (wave)
            {
                case Wave.Square: return p < 0.5f ? 1f : -1f;
                case Wave.Triangle: return 4f * Mathf.Abs(p - 0.5f) - 1f;
                default: return Mathf.Sin(p * Mathf.PI * 2f);
            }
        }

        /// <summary>One voice with a frequency that may change over time and a linear fade-out.</summary>
        static float[] Tone(float seconds, Func<float, float> frequency, Wave wave, float volume)
        {
            var s = new float[(int)(seconds * Rate)];
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = (float)i / Rate;
                phase += frequency(t) / Rate;
                float env = Mathf.Min(1f, t * 200f) * (1f - t / seconds);
                s[i] = Osc(wave, phase) * env * volume;
            }
            return s;
        }

        static float[] Arpeggio(float[] notes, float noteLength)
        {
            var s = new float[(int)((notes.Length + 2) * noteLength * Rate)];
            for (int n = 0; n < notes.Length; n++)
            {
                float[] note = Tone(noteLength * 3f, _ => notes[n], Wave.Triangle, 0.45f);
                Mix(s, note, (int)(n * noteLength * Rate));
            }
            return s;
        }

        static float[] Hit()
        {
            var rng = new System.Random(7);
            var s = new float[(int)(0.5f * Rate)];
            for (int i = 0; i < s.Length; i++)
            {
                float t = (float)i / Rate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                s[i] = (noise * 0.6f + Mathf.Sin(t * 2f * Mathf.PI * 70f) * 0.6f) * Mathf.Exp(-t * 9f);
            }
            return s;
        }

        static float[] Thud()
        {
            var rng = new System.Random(3);
            var s = new float[(int)(0.25f * Rate)];
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = (float)i / Rate;
                phase += (120f - 260f * t) / Rate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 40f);
                s[i] = (Osc(Wave.Sine, phase) * 0.8f + noise * 0.3f) * Mathf.Exp(-t * 14f);
            }
            return s;
        }

        /// <summary>16 s loop at 120 BPM in A minor: Am - F - C - G, bass + arpeggio + kick + hi-hat.</summary>
        static float[] Music()
        {
            const float bpm = 120f;
            float beat = 60f / bpm;
            float[] roots = { 110f, 87.31f, 130.81f, 98f };                 // A2, F2, C3, G2
            int[][] chords = { new[] { 0, 3, 7 }, new[] { 0, 4, 7 }, new[] { 0, 4, 7 }, new[] { 0, 4, 7 } };
            int bars = 8;
            var s = new float[(int)(bars * 4 * beat * Rate)];
            var rng = new System.Random(11);

            for (int bar = 0; bar < bars; bar++)
            {
                int c = (bar / 2) % 4;
                float root = roots[c];
                for (int step = 0; step < 16; step++)   // 16th notes
                {
                    int start = (int)(((bar * 4) + step * 0.25f) * beat * Rate);
                    // Arpeggio: chord tones two octaves up, cycling up the chord.
                    int interval = chords[c][step % 3] + (step % 6 >= 3 ? 12 : 0);
                    float freq = root * 4f * Mathf.Pow(2f, interval / 12f);
                    Mix(s, Tone(beat * 0.25f, _ => freq, Wave.Triangle, 0.12f), start);
                    // Bass on every 8th note.
                    if (step % 2 == 0) Mix(s, Tone(beat * 0.45f, _ => root, Wave.Square, 0.08f), start);
                    // Kick on every beat, hi-hat on the off-beats.
                    if (step % 4 == 0) Mix(s, Tone(0.15f, t => 120f - 500f * t, Wave.Sine, 0.5f), start);
                    if (step % 4 == 2)
                    {
                        var hat = new float[(int)(0.04f * Rate)];
                        for (int i = 0; i < hat.Length; i++)
                            hat[i] = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.08f * (1f - (float)i / hat.Length);
                        Mix(s, hat, start);
                    }
                }
            }
            return s;
        }

        static void Mix(float[] target, float[] source, int offset)
        {
            for (int i = 0; i < source.Length; i++)
            {
                int j = offset + i;
                if (j >= target.Length) j -= target.Length;   // wrap so the loop point stays seamless
                target[j] += source[i];
            }
        }

        static void Write(string name, float[] samples)
        {
            float peak = 0.0001f;
            foreach (float v in samples) peak = Mathf.Max(peak, Mathf.Abs(v));
            float gain = Mathf.Min(1f, 0.85f / peak);

            string path = $"{Folder}/{name}.wav";
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int dataBytes = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + dataBytes);
                w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16);              // fmt chunk size
                w.Write((short)1);        // PCM
                w.Write((short)1);        // mono
                w.Write(Rate);
                w.Write(Rate * 2);        // byte rate
                w.Write((short)2);        // block align
                w.Write((short)16);       // bits per sample
                w.Write(new[] { 'd', 'a', 't', 'a' });
                w.Write(dataBytes);
                foreach (float v in samples) w.Write((short)(Mathf.Clamp(v * gain, -1f, 1f) * short.MaxValue));
            }
            AssetDatabase.ImportAsset(path);
        }
    }
}
