#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace IsometricMobile.Editor
{
    /// <summary>
    /// Editor utility to polish all existing SFX WAVs (low-pass smoothing, soft fades, -3 dBFS peak)
    /// into Cozy Pastel-Wood character, re-synthesize harsh clips, and generate 6 new soft SFX.
    /// </summary>
    public static class CozySfxPolisherEditor
    {
        private const string SfxFolder = "Assets/Data/Asset/SFX/goks_u_sfx_pack";
        private const int SampleRate = 44100;
        private const float TargetPeak = 0.70f; // ~ -3.1 dBFS

        private static readonly HashSet<string> ResynthesizedHarshFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "SFX_Wok_Burner_Loop.wav",
            "SFX_Wok_Flare_Burst.wav",
            "SFX_Burn_Warning.wav",
            "SFX_UI_Error.wav",
            "SFX_Customer_Angry.wav",
            "SFX_Trash_Dump.wav"
        };

        private static readonly string[] PolishExistingFiles =
        {
            "SFX_Cash_Register.wav",
            "SFX_Customer_Bell.wav",
            "SFX_Customer_Happy.wav",
            "SFX_Dish_Burned.wav",
            "SFX_Dish_Ready.wav",
            "SFX_Door_Transition.wav",
            "SFX_Edit_Place.wav",
            "SFX_Prep_Combine.wav",
            "SFX_RiceCooker_Done.wav",
            "SFX_Storage_Open.wav",
            "SFX_UI_Click.wav",
            "SFX_UI_PageFlip.wav",
            "SFX_Upgrade_Chime.wav",
            "SFX_Wok_Ignite_Whoosh.wav"
        };

        [MenuItem("Tools/Isometric Mobile/Polish & Generate Cozy SFX")]
        public static void PolishAndGenerateAll()
        {
            if (!Directory.Exists(SfxFolder))
            {
                Directory.CreateDirectory(SfxFolder);
            }

            int polishedCount = 0;
            for (int i = 0; i < PolishExistingFiles.Length; i++)
            {
                string filePath = Path.Combine(SfxFolder, PolishExistingFiles[i]);
                if (!File.Exists(filePath))
                {
                    Debug.LogWarning($"[CozySfxPolisher] File tidak ditemukan untuk polish: {filePath}");
                    continue;
                }

                if (PolishExistingWav(filePath))
                {
                    polishedCount++;
                }
            }

            // Re-synthesize 6 previously harsh clips with warm Cozy Pastel-Wood character
            SaveMonoWav(Path.Combine(SfxFolder, "SFX_Wok_Burner_Loop.wav"), SynthWokBurnerLoop(), applyEdgeFades: false, targetPeak: 0.58f);
            SaveMonoWav(Path.Combine(SfxFolder, "SFX_Wok_Flare_Burst.wav"), SynthWokFlareBurst());
            SaveMonoWav(Path.Combine(SfxFolder, "SFX_Burn_Warning.wav"), SynthBurnWarning());
            SaveMonoWav(Path.Combine(SfxFolder, "SFX_UI_Error.wav"), SynthUiError());
            SaveMonoWav(Path.Combine(SfxFolder, "SFX_Customer_Angry.wav"), SynthCustomerAngry());
            SaveMonoWav(Path.Combine(SfxFolder, "SFX_Trash_Dump.wav"), SynthTrashDump());

            // Generate 6 new soft Cozy SFX
            SaveMonoWav(Path.Combine(SfxFolder, "SFX_Item_Pickup.wav"), SynthItemPickup());
            SaveMonoWav(Path.Combine(SfxFolder, "SFX_Item_Place.wav"), SynthItemPlace());
            SaveMonoWav(Path.Combine(SfxFolder, "SFX_Eat_Bite.wav"), SynthEatBite());
            SaveMonoWav(Path.Combine(SfxFolder, "SFX_Store_OpenClose.wav"), SynthStoreOpenClose());
            SaveMonoWav(Path.Combine(SfxFolder, "SFX_RiceCooker_Start.wav"), SynthRiceCookerStart());
            SaveMonoWav(Path.Combine(SfxFolder, "SFX_Footstep_Soft.wav"), SynthFootstepSoft());

            AssetDatabase.Refresh();
            AudioSetupEditor.SetupAll();

            Debug.Log($"[CozySfxPolisher] Selesai! Polished={polishedCount}, Re-synthesized={ResynthesizedHarshFiles.Count}, GeneratedNew=6 (Total=26).");
        }

        private static bool PolishExistingWav(string filePath)
        {
            if (!TryReadWavMono(filePath, out float[] samples, out int srcRate))
            {
                return false;
            }

            if (samples.Length == 0)
            {
                return false;
            }

            if (srcRate != SampleRate)
            {
                samples = ResampleLinear(samples, srcRate, SampleRate);
            }

            ApplyBiquadLowPass(samples, SampleRate, 4800f, 0.707f);
            ApplySoftEnvelopeFades(samples, SampleRate, 0.009f, 0.014f);
            NormalizePeak(samples, TargetPeak);
            WritePcm16MonoWav(filePath, samples, SampleRate);
            return true;
        }

        // ==================== COZY RE-SYNTHESIS (HARSH CLIPS) ====================

        private static float[] SynthWokBurnerLoop()
        {
            const float loopSec = 2.6f;
            const float crossfadeSec = 0.25f;
            int loopLen = Mathf.RoundToInt(loopSec * SampleRate);
            int fadeLen = Mathf.RoundToInt(crossfadeSec * SampleRate);
            float[] raw = new float[loopLen + fadeLen];

            System.Random rng = new System.Random(101);
            float brown = 0f;
            float hpPrevX = 0f;
            float hpPrevY = 0f;

            for (int i = 0; i < raw.Length; i++)
            {
                float t = (float)i / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.985f + white * 0.06f, -1f, 1f);

                // Gentle DC-block/high-pass (~70 Hz)
                float hp = 0.99f * (hpPrevY + brown - hpPrevX);
                hpPrevX = brown;
                hpPrevY = hp;

                float mod = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 2.3f * t);
                float warmRumble = Mathf.Sin(2f * Mathf.PI * 95f * t) * 0.09f;
                float softSizzle = hp * 1.8f * mod;
                raw[i] = softSizzle + warmRumble;
            }

            ApplyBiquadLowPass(raw, SampleRate, 1350f, 0.65f);

            // Seamless equal-angle crossfade from tail into head
            float[] loop = new float[loopLen];
            for (int i = 0; i < loopLen; i++)
            {
                loop[i] = raw[i];
            }
            for (int i = 0; i < fadeLen; i++)
            {
                float k = (float)i / fadeLen;
                float wHead = Mathf.Sin(k * Mathf.PI * 0.5f);
                float wTail = Mathf.Cos(k * Mathf.PI * 0.5f);
                loop[i] = raw[i] * wHead + raw[loopLen + i] * wTail;
            }
            return loop;
        }

        private static float[] SynthWokFlareBurst()
        {
            int len = Mathf.RoundToInt(0.48f * SampleRate);
            float[] buf = new float[len];
            System.Random rng = new System.Random(202);
            float brown = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float nt = (float)i / len;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.94f + white * 0.14f, -1f, 1f);

                float attack = Mathf.Clamp01(t / 0.035f);
                float decay = Mathf.Exp(-t * 6.5f);
                float whoosh = brown * attack * decay;
                float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(130f, 68f, nt) * t) * Mathf.Exp(-t * 14f) * 0.45f;
                buf[i] = whoosh * 1.4f + thump;
            }

            ApplyBiquadLowPass(buf, SampleRate, 2200f, 0.707f);
            return buf;
        }

        private static float[] SynthBurnWarning()
        {
            int len = Mathf.RoundToInt(0.42f * SampleRate);
            float[] buf = new float[len];
            AddMarimbaNote(buf, 0.00f, 587.33f, 0.16f, 0.85f); // D5
            AddMarimbaNote(buf, 0.16f, 493.88f, 0.22f, 0.78f); // B4 gentle reminder
            ApplyBiquadLowPass(buf, SampleRate, 3600f, 0.707f);
            return buf;
        }

        private static float[] SynthUiError()
        {
            int len = Mathf.RoundToInt(0.24f * SampleRate);
            float[] buf = new float[len];
            AddMarimbaNote(buf, 0.00f, 311.13f, 0.10f, 0.82f); // Eb4
            AddMarimbaNote(buf, 0.085f, 233.08f, 0.14f, 0.78f); // Bb3
            ApplyBiquadLowPass(buf, SampleRate, 3000f, 0.707f);
            return buf;
        }

        private static float[] SynthCustomerAngry()
        {
            int len = Mathf.RoundToInt(0.40f * SampleRate);
            float[] buf = new float[len];
            AddWoodSighNote(buf, 0.00f, 293.66f, 246.94f, 0.16f, 0.85f);
            AddWoodSighNote(buf, 0.14f, 246.94f, 185.00f, 0.24f, 0.80f);
            ApplyBiquadLowPass(buf, SampleRate, 2600f, 0.707f);
            return buf;
        }

        private static float[] SynthTrashDump()
        {
            int len = Mathf.RoundToInt(0.28f * SampleRate);
            float[] buf = new float[len];
            System.Random rng = new System.Random(303);
            float lpNoise = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float nt = (float)i / len;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise = lpNoise * 0.88f + white * 0.12f;

                float thumpFreq = Mathf.Lerp(150f, 62f, Mathf.Clamp01(t / 0.12f));
                float thump = Mathf.Sin(2f * Mathf.PI * thumpFreq * t) * Mathf.Exp(-t * 19f) * 0.65f;
                float rustleEnv = Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-t * 11f);
                float rustle = lpNoise * rustleEnv * 0.75f;
                buf[i] = thump + rustle * (1f - nt * 0.3f);
            }

            ApplyBiquadLowPass(buf, SampleRate, 1750f, 0.707f);
            return buf;
        }

        // ==================== 6 NEW COZY & SOFT SFX ====================

        private static float[] SynthItemPickup()
        {
            int len = Mathf.RoundToInt(0.115f * SampleRate);
            float[] buf = new float[len];
            float phase = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float glide = 1f - Mathf.Exp(-t * 36f);
                float freq = Mathf.Lerp(410f, 680f, glide);
                phase += 2f * Mathf.PI * freq / SampleRate;

                float env = Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * 28f);
                float tone = Mathf.Sin(phase) + 0.18f * Mathf.Sin(phase * 2f) * Mathf.Exp(-t * 45f);
                buf[i] = tone * env;
            }

            ApplyBiquadLowPass(buf, SampleRate, 4200f, 0.707f);
            return buf;
        }

        private static float[] SynthItemPlace()
        {
            int len = Mathf.RoundToInt(0.125f * SampleRate);
            float[] buf = new float[len];
            float phase = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float freq = Mathf.Lerp(260f, 125f, Mathf.Clamp01(t / 0.055f));
                phase += 2f * Mathf.PI * freq / SampleRate;

                float woodThud = Mathf.Sin(phase) * Mathf.Clamp01(t / 0.006f) * Mathf.Exp(-t * 32f);
                float ceramicClink = Mathf.Sin(2f * Mathf.PI * 1120f * t) * Mathf.Exp(-t * 62f) * 0.22f;
                buf[i] = woodThud + ceramicClink;
            }

            ApplyBiquadLowPass(buf, SampleRate, 3800f, 0.707f);
            return buf;
        }

        private static float[] SynthEatBite()
        {
            int len = Mathf.RoundToInt(0.35f * SampleRate);
            float[] buf = new float[len];
            System.Random rng = new System.Random(404);
            float prev = 0f;

            // Two light cozy munch bursts
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = prev * 0.80f + white * 0.20f;

                float b1 = EnvelopeBell(t, 0.015f, 0.048f) * 0.55f;
                float b2 = EnvelopeBell(t, 0.095f, 0.048f) * 0.50f;
                buf[i] = prev * (b1 + b2);
            }

            // Followed by a warm cozy satisfaction ding
            AddMarimbaNote(buf, 0.165f, 523.25f, 0.09f, 0.48f); // C5
            AddMarimbaNote(buf, 0.220f, 659.25f, 0.12f, 0.55f); // E5
            ApplyBiquadLowPass(buf, SampleRate, 3400f, 0.707f);
            return buf;
        }

        private static float[] SynthStoreOpenClose()
        {
            int len = Mathf.RoundToInt(0.48f * SampleRate);
            float[] buf = new float[len];

            // Soft wooden door knock/latch
            AddMarimbaNote(buf, 0.00f, 280f, 0.05f, 0.35f);
            // Warm cozy shopkeeper bell (E5 -> B5)
            AddSoftBellNote(buf, 0.03f, 659.25f, 0.32f, 0.62f);
            AddSoftBellNote(buf, 0.135f, 987.77f, 0.34f, 0.54f);
            ApplyBiquadLowPass(buf, SampleRate, 4600f, 0.707f);
            return buf;
        }

        private static float[] SynthRiceCookerStart()
        {
            int len = Mathf.RoundToInt(0.18f * SampleRate);
            float[] buf = new float[len];

            // Soft tactile lever click at start
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                if (t < 0.045f)
                {
                    float clickEnv = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 75f);
                    buf[i] += Mathf.Sin(2f * Mathf.PI * 240f * t) * clickEnv * 0.70f;
                }
            }

            // Warm ready ping (D5)
            AddMarimbaNote(buf, 0.045f, 587.33f, 0.13f, 0.72f);
            ApplyBiquadLowPass(buf, SampleRate, 4000f, 0.707f);
            return buf;
        }

        private static float[] SynthFootstepSoft()
        {
            int len = Mathf.RoundToInt(0.095f * SampleRate);
            float[] buf = new float[len];
            System.Random rng = new System.Random(505);
            float lp = 0f;
            float phase = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.93f + white * 0.07f;

                float freq = Mathf.Lerp(120f, 58f, Mathf.Clamp01(t / 0.05f));
                phase += 2f * Mathf.PI * freq / SampleRate;

                float env = Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * 40f);
                buf[i] = (Mathf.Sin(phase) * 0.85f + lp * 0.45f) * env;
            }

            ApplyBiquadLowPass(buf, SampleRate, 900f, 0.707f);
            return buf;
        }

        // ==================== SYNTHESIS & DSP HELPERS ====================

        private static void AddMarimbaNote(float[] buf, float startSec, float freq, float durSec, float amp)
        {
            int start = Mathf.RoundToInt(startSec * SampleRate);
            int len = Mathf.RoundToInt(durSec * SampleRate);
            int end = Mathf.Min(buf.Length, start + len);
            float invDur = 1f / Mathf.Max(0.01f, durSec);

            for (int i = start; i < end; i++)
            {
                float lt = (float)(i - start) / SampleRate;
                float env = Mathf.Clamp01(lt / 0.008f) * Mathf.Exp(-lt * (5.2f * invDur + 8f));
                float s = Mathf.Sin(2f * Mathf.PI * freq * lt)
                        + 0.22f * Mathf.Sin(2f * Mathf.PI * freq * 2f * lt) * Mathf.Exp(-lt * 32f);
                buf[i] += s * env * amp;
            }
        }

        private static void AddSoftBellNote(float[] buf, float startSec, float freq, float durSec, float amp)
        {
            int start = Mathf.RoundToInt(startSec * SampleRate);
            int len = Mathf.RoundToInt(durSec * SampleRate);
            int end = Mathf.Min(buf.Length, start + len);

            for (int i = start; i < end; i++)
            {
                float lt = (float)(i - start) / SampleRate;
                float env = Mathf.Clamp01(lt / 0.010f) * Mathf.Exp(-lt * 8.5f);
                float s = Mathf.Sin(2f * Mathf.PI * freq * lt)
                        + 0.16f * Mathf.Sin(2f * Mathf.PI * freq * 2f * lt) * Mathf.Exp(-lt * 16f);
                buf[i] += s * env * amp;
            }
        }

        private static void AddWoodSighNote(float[] buf, float startSec, float freqStart, float freqEnd, float durSec, float amp)
        {
            int start = Mathf.RoundToInt(startSec * SampleRate);
            int len = Mathf.RoundToInt(durSec * SampleRate);
            int end = Mathf.Min(buf.Length, start + len);
            float phase = 0f;

            for (int i = start; i < end; i++)
            {
                float lt = (float)(i - start) / SampleRate;
                float nt = Mathf.Clamp01(lt / Mathf.Max(0.01f, durSec));
                float freq = Mathf.Lerp(freqStart, freqEnd, nt);
                phase += 2f * Mathf.PI * freq / SampleRate;

                float env = Mathf.Clamp01(lt / 0.012f) * Mathf.Exp(-lt * 12f);
                float s = Mathf.Sin(phase) + 0.15f * Mathf.Sin(phase * 2f) * Mathf.Exp(-lt * 24f);
                buf[i] += s * env * amp;
            }
        }

        private static float EnvelopeBell(float t, float center, float halfWidth)
        {
            float d = (t - center) / Mathf.Max(0.005f, halfWidth);
            if (Mathf.Abs(d) >= 1f) return 0f;
            return 0.5f * (1f + Mathf.Cos(Mathf.PI * d));
        }

        private static void ApplyBiquadLowPass(float[] samples, int sampleRate, float cutoffHz, float q)
        {
            float omega = 2f * Mathf.PI * Mathf.Clamp(cutoffHz, 100f, sampleRate * 0.45f) / sampleRate;
            float sinW = Mathf.Sin(omega);
            float cosW = Mathf.Cos(omega);
            float alpha = sinW / (2f * Mathf.Max(0.1f, q));

            float b0 = (1f - cosW) * 0.5f;
            float b1 = 1f - cosW;
            float b2 = b0;
            float a0 = 1f + alpha;
            float a1 = -2f * cosW;
            float a2 = 1f - alpha;

            b0 /= a0;
            b1 /= a0;
            b2 /= a0;
            a1 /= a0;
            a2 /= a0;

            float x1 = 0f, x2 = 0f, y1 = 0f, y2 = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float x0 = samples[i];
                float y0 = b0 * x0 + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1;
                x1 = x0;
                y2 = y1;
                y1 = y0;
                samples[i] = y0;
            }
        }

        private static void ApplySoftEnvelopeFades(float[] samples, int sampleRate, float fadeInSec, float fadeOutSec)
        {
            int n = samples.Length;
            int inSamples = Mathf.Min(n / 3, Mathf.RoundToInt(fadeInSec * sampleRate));
            int outSamples = Mathf.Min(n / 2, Mathf.RoundToInt(fadeOutSec * sampleRate));

            for (int i = 0; i < inSamples; i++)
            {
                float k = (float)(i + 1) / inSamples;
                samples[i] *= 0.5f * (1f - Mathf.Cos(Mathf.PI * k));
            }

            for (int i = 0; i < outSamples; i++)
            {
                float k = (float)(i + 1) / outSamples;
                int idx = n - 1 - i;
                samples[idx] *= 0.5f * (1f - Mathf.Cos(Mathf.PI * k));
            }
        }

        private static void NormalizePeak(float[] samples, float targetPeak)
        {
            float maxAbs = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float a = Mathf.Abs(samples[i]);
                if (a > maxAbs) maxAbs = a;
            }

            if (maxAbs < 1e-5f) return;
            float gain = targetPeak / maxAbs;
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = Mathf.Clamp(samples[i] * gain, -0.99f, 0.99f);
            }
        }

        private static void SaveMonoWav(string filePath, float[] samples, bool applyEdgeFades = true, float targetPeak = TargetPeak)
        {
            if (applyEdgeFades)
            {
                ApplySoftEnvelopeFades(samples, SampleRate, 0.009f, 0.014f);
            }
            NormalizePeak(samples, targetPeak);
            WritePcm16MonoWav(filePath, samples, SampleRate);
        }

        private static float[] ResampleLinear(float[] src, int srcRate, int dstRate)
        {
            if (srcRate <= 0 || src.Length == 0 || srcRate == dstRate) return src;
            int dstLen = Mathf.Max(1, (int)Math.Round((double)src.Length * dstRate / srcRate));
            float[] dst = new float[dstLen];
            double step = (double)(src.Length - 1) / Mathf.Max(1, dstLen - 1);

            for (int i = 0; i < dstLen; i++)
            {
                double pos = i * step;
                int idx = (int)pos;
                float frac = (float)(pos - idx);
                int next = Mathf.Min(src.Length - 1, idx + 1);
                dst[i] = Mathf.Lerp(src[idx], src[next], frac);
            }
            return dst;
        }

        private static bool TryReadWavMono(string filePath, out float[] monoSamples, out int sampleRate)
        {
            monoSamples = Array.Empty<float>();
            sampleRate = SampleRate;

            using FileStream fs = File.OpenRead(filePath);
            using BinaryReader br = new BinaryReader(fs);

            if (fs.Length < 44) return false;
            string riff = new string(br.ReadChars(4));
            br.ReadInt32(); // file size
            string wave = new string(br.ReadChars(4));
            if (riff != "RIFF" || wave != "WAVE") return false;

            ushort audioFormat = 1;
            ushort channels = 1;
            ushort bitsPerSample = 16;
            byte[] rawData = null;

            while (fs.Position + 8 <= fs.Length)
            {
                string chunkId = new string(br.ReadChars(4));
                int chunkSize = br.ReadInt32();
                if (chunkSize < 0 || fs.Position + chunkSize > fs.Length) break;

                if (chunkId == "fmt ")
                {
                    long nextPos = fs.Position + chunkSize;
                    audioFormat = br.ReadUInt16();
                    channels = br.ReadUInt16();
                    sampleRate = br.ReadInt32();
                    br.ReadInt32(); // byteRate
                    br.ReadUInt16(); // blockAlign
                    bitsPerSample = br.ReadUInt16();
                    fs.Position = nextPos;
                }
                else if (chunkId == "data")
                {
                    rawData = br.ReadBytes(chunkSize);
                }
                else
                {
                    fs.Position += chunkSize;
                }

                if ((chunkSize & 1) == 1 && fs.Position < fs.Length)
                {
                    fs.Position += 1;
                }
            }

            if (rawData == null || channels == 0 || bitsPerSample == 0) return false;
            int bytesPerSample = bitsPerSample / 8;
            int frameBytes = bytesPerSample * channels;
            if (frameBytes <= 0) return false;

            int frameCount = rawData.Length / frameBytes;
            monoSamples = new float[frameCount];
            int offset = 0;

            for (int f = 0; f < frameCount; f++)
            {
                float sum = 0f;
                for (int c = 0; c < channels; c++)
                {
                    float s = 0f;
                    if (audioFormat == 3 && bitsPerSample == 32)
                    {
                        s = BitConverter.ToSingle(rawData, offset);
                    }
                    else if (bitsPerSample == 16)
                    {
                        s = BitConverter.ToInt16(rawData, offset) / 32768f;
                    }
                    else if (bitsPerSample == 8)
                    {
                        s = (rawData[offset] - 128) / 128f;
                    }
                    else if (bitsPerSample == 24)
                    {
                        int val = rawData[offset] | (rawData[offset + 1] << 8) | ((sbyte)rawData[offset + 2] << 16);
                        s = val / 8388608f;
                    }
                    else if (bitsPerSample == 32)
                    {
                        s = BitConverter.ToInt32(rawData, offset) / 2147483648f;
                    }
                    sum += s;
                    offset += bytesPerSample;
                }
                monoSamples[f] = sum / channels;
            }

            return true;
        }

        private static void WritePcm16MonoWav(string filePath, float[] samples, int sampleRate)
        {
            int dataBytes = samples.Length * 2;
            using FileStream fs = File.Create(filePath);
            using BinaryWriter bw = new BinaryWriter(fs);

            bw.Write(new[] { 'R', 'I', 'F', 'F' });
            bw.Write(36 + dataBytes);
            bw.Write(new[] { 'W', 'A', 'V', 'E' });

            bw.Write(new[] { 'f', 'm', 't', ' ' });
            bw.Write(16);
            bw.Write((ushort)1); // PCM
            bw.Write((ushort)1); // Mono
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((ushort)2);
            bw.Write((ushort)16);

            bw.Write(new[] { 'd', 'a', 't', 'a' });
            bw.Write(dataBytes);

            for (int i = 0; i < samples.Length; i++)
            {
                short pcm = (short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
                bw.Write(pcm);
            }
        }
    }
}
#endif
