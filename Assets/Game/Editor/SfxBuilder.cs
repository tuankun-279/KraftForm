using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace KraftForm.EditorTools
{
    /// <summary>
    /// Writes the reference's sound cues as WAV assets (Assets/Game/Audio): the HTML5 v9.1 sfx() plays short sine notes,
    /// 70 ms apart, each rising to 0.06 in 10 ms and falling exponentially to silence by 220 ms. Same notes here, so the
    /// game ships audio files instead of synthesising sound at runtime. <c>Tools/KraftForm/Build/Sounds</c>.
    /// </summary>
    public static class SfxBuilder
    {
        public const string Folder = "Assets/Game/Audio";
        const int Rate = 44100;

        public static readonly (string name, float[] notes)[] Cues =
        {
            ("tap", new[] { 660f }), ("pick", new[] { 520f }), ("place", new[] { 587f }), ("back", new[] { 392f }),
            ("swap", new[] { 440f, 330f }), ("shape", new[] { 523f, 659f, 784f }), ("win", new[] { 523f, 659f, 784f, 1047f }),
        };

        [MenuItem("Tools/KraftForm/Build/Sounds")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            foreach (var (name, notes) in Cues)
            {
                float length = (notes.Length - 1) * 0.07f + 0.25f;
                var data = new float[(int)(length * Rate)];
                for (int n = 0; n < notes.Length; n++)
                {
                    int start = (int)(n * 0.07f * Rate);
                    for (int i = 0; start + i < data.Length && i < 0.25f * Rate; i++)
                    {
                        float t = i / (float)Rate;
                        float env = t < 0.01f ? 0.06f * t / 0.01f : 0.06f * Mathf.Pow(0.0001f / 0.06f, (t - 0.01f) / 0.21f);
                        if (t > 0.22f) env = 0;
                        // the Web Audio gain of 0.06 is quiet on a phone speaker; 8x keeps the same shape at a usable level
                        data[start + i] += 8f * env * Mathf.Sin(2 * Mathf.PI * notes[n] * t);
                    }
                }
                File.WriteAllBytes(Folder + "/sfx_" + name + ".wav", Wav(data));
            }
            AssetDatabase.Refresh();
        }

        static byte[] Wav(float[] samples)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                int bytes = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes); w.Write(new[] { 'W', 'A', 'V', 'E' });
                w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
                foreach (var s in samples) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(s * 32767f), -32768, 32767));
                return ms.ToArray();
            }
        }
    }
}
