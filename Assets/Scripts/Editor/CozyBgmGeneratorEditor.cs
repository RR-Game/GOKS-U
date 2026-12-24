#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IsometricMobile.Editor
{
    /// <summary>
    /// Generates 2 seamless, lightweight lo-fi/acoustic Cozy BGM tracks (Day & Night) for Android,
    /// creates a crisp gear icon sprite for HP Warung audio settings, binds BGM clips to AudioManager,
    /// and wires DayNightLightingController + warm night lamps into Kios.unity and TownStreetScene.unity.
    /// </summary>
    public static class CozyBgmGeneratorEditor
    {
        private const string BgmFolder = "Assets/Data/Asset/BGM";
        private const string DayBgmPath = BgmFolder + "/BGM_Cozy_Day.wav";
        private const string NightBgmPath = BgmFolder + "/BGM_Cozy_Night.wav";
        private const string SettingsIconPath = "Assets/Art/UI/CozyIcons/Icon_Settings.png";
        private const string KiosScenePath = "Assets/Scenes/Kios.unity";
        private const string TownScenePath = "Assets/Scenes/TownStreetScene.unity";
        private const int SampleRate = 22050;

        [MenuItem("Tools/Isometric Mobile/Generate Cozy BGM & Wire Lighting")]
        public static void GenerateAndWireAllMenu()
        {
            Debug.Log(GenerateAndWireAll());
        }

        public static string GenerateAndWireAll()
        {
            var sb = new StringBuilder();
            EnsureFolder(BgmFolder);

            // 1) Generate seamless lo-fi/acoustic BGM WAVs
            float[] daySamples = SynthesizeDayBgm();
            WriteWav16Mono(DayBgmPath, daySamples, SampleRate);

            float[] nightSamples = SynthesizeNightBgm();
            WriteWav16Mono(NightBgmPath, nightSamples, SampleRate);

            // 2) Generate clean gear icon for HP Warung header
            GenerateSettingsGearIcon(SettingsIconPath);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            OptimizeBgmClip(DayBgmPath);
            OptimizeBgmClip(NightBgmPath);
            ConfigureIconImporter(SettingsIconPath);

            AudioClip dayClip = AssetDatabase.LoadAssetAtPath<AudioClip>(DayBgmPath);
            AudioClip nightClip = AssetDatabase.LoadAssetAtPath<AudioClip>(NightBgmPath);

            sb.AppendLine($"BGM_Day: {(dayClip != null ? $"{dayClip.length:F2}s ({new FileInfo(DayBgmPath).Length / 1024} KB raw)" : "MISSING")}");
            sb.AppendLine($"BGM_Night: {(nightClip != null ? $"{nightClip.length:F2}s ({new FileInfo(NightBgmPath).Length / 1024} KB raw)" : "MISSING")}");
            sb.AppendLine($"Icon_Settings: {(AssetDatabase.LoadAssetAtPath<Sprite>(SettingsIconPath) != null ? "OK" : "MISSING")}");

            // 3) Wire Kios.unity (AudioManager BGM + DayNightLightingController + warm interior lamp)
            string originalScene = SceneManager.GetActiveScene().path;
            sb.AppendLine(WireKiosScene(dayClip, nightClip));

            // 4) Wire TownStreetScene.unity (DayNightLightingController + warm doorway street lamps)
            sb.AppendLine(WireTownScene());

            // Restore original open scene if valid
            if (!string.IsNullOrEmpty(originalScene) && File.Exists(originalScene))
            {
                EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        private static string WireKiosScene(AudioClip dayClip, AudioClip nightClip)
        {
            Scene scene = EditorSceneManager.OpenScene(KiosScenePath, OpenSceneMode.Single);

            // Bind BGM clips onto AudioManager
            AudioManager audioMgr = UnityEngine.Object.FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include);
            bool audioBound = false;
            if (audioMgr != null)
            {
                SerializedObject so = new SerializedObject(audioMgr);
                so.Update();
                SerializedProperty dayProp = so.FindProperty("bgmDay");
                SerializedProperty nightProp = so.FindProperty("bgmNight");
                SerializedProperty baseVolProp = so.FindProperty("bgmBaseVolume");
                if (dayProp != null) dayProp.objectReferenceValue = dayClip;
                if (nightProp != null) nightProp.objectReferenceValue = nightClip;
                if (baseVolProp != null) baseVolProp.floatValue = 0.22f;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(audioMgr);
                audioBound = (dayProp?.objectReferenceValue != null && nightProp?.objectReferenceValue != null);
            }

            // Ensure Directional Light found
            Light dirLight = FindMainDirectionalLight(scene);
            float baseIntensity = dirLight != null ? dirLight.intensity : 2.0f;

            // Create/reuse 1 warm no-shadow interior Point Light for night coziness
            GameObject lampGroup = FindOrCreateRoot(scene, "DayNightLighting");
            DayNightLightingController ctrl = lampGroup.GetComponent<DayNightLightingController>();
            if (ctrl == null) ctrl = lampGroup.AddComponent<DayNightLightingController>();

            Light interiorLamp = EnsureChildPointLight(
                lampGroup.transform,
                "Kios_NightInteriorLight",
                new Vector3(0.0f, 3.6f, 1.4f),
                new Color(1.0f, 0.85f, 0.60f, 1f),
                range: 16.0f,
                peakIntensity: 2.8f);

            Light patioLamp = EnsureChildPointLight(
                lampGroup.transform,
                "Kios_NightPatioLight",
                new Vector3(0.0f, 3.1f, -1.8f),
                new Color(1.0f, 0.80f, 0.48f, 1f),
                range: 12.0f,
                peakIntensity: 2.0f);

            WireLightingControllerSerialized(
                ctrl,
                dirLight,
                baseIntensity,
                new[] { interiorLamp, patioLamp },
                new[] { 2.8f, 2.0f });

            // Default lamps off in daytime edit view so scene looks clean
            interiorLamp.enabled = false;
            patioLamp.enabled = false;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"Kios.unity: audioBound={audioBound}, dirLight={(dirLight != null ? dirLight.name : "null")}, baseInt={baseIntensity:F2}, nightLights=2";
        }

        private static string WireTownScene()
        {
            Scene scene = EditorSceneManager.OpenScene(TownScenePath, OpenSceneMode.Single);
            Light dirLight = FindMainDirectionalLight(scene);
            float baseIntensity = dirLight != null ? dirLight.intensity : 1.1f;

            GameObject lampGroup = FindOrCreateRoot(scene, "DayNightLighting");
            DayNightLightingController ctrl = lampGroup.GetComponent<DayNightLightingController>();
            if (ctrl == null) ctrl = lampGroup.AddComponent<DayNightLightingController>();

            // Keep total unshadowed point lights modest (mobile URP Additional Lights friendly)
            string[] doorNames =
            {
                "Door_BackToKios",
                "Door_WarungKelontong",
                "Door_Sayur24Jam",
                "Door_Minimarket",
                "Door_Kopdes"
            };

            var createdLights = new List<Light>();
            var peakList = new List<float>();

            foreach (string doorName in doorNames)
            {
                Transform door = FindDeepTransform(scene, doorName);
                if (door == null) continue;

                Vector3 lampPos = door.position + new Vector3(0f, 3.2f, 0f) + door.forward * 0.6f;
                Color tint = doorName.Contains("Minimarket")
                    ? new Color(0.92f, 0.96f, 1.0f, 1f)
                    : new Color(1.0f, 0.82f, 0.50f, 1f);

                Light l = EnsureChildPointLight(
                    lampGroup.transform,
                    "TownLamp_" + doorName,
                    lampPos,
                    tint,
                    range: 11.5f,
                    peakIntensity: 2.6f);
                l.enabled = false;
                createdLights.Add(l);
                peakList.Add(2.6f);
            }

            WireLightingControllerSerialized(
                ctrl,
                dirLight,
                baseIntensity,
                createdLights.ToArray(),
                peakList.ToArray());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"TownStreetScene.unity: dirLight={(dirLight != null ? dirLight.name : "null")}, baseInt={baseIntensity:F2}, nightLights={createdLights.Count}";
        }

        private static void WireLightingControllerSerialized(
            DayNightLightingController ctrl,
            Light dirLight,
            float baseIntensity,
            Light[] nightLights,
            float[] peakIntensities)
        {
            SerializedObject so = new SerializedObject(ctrl);
            so.Update();
            so.FindProperty("directionalLight").objectReferenceValue = dirLight;
            so.FindProperty("baseDayIntensity").floatValue = Mathf.Max(0.2f, baseIntensity);

            SerializedProperty lightsProp = so.FindProperty("nightLights");
            lightsProp.ClearArray();
            for (int i = 0; i < nightLights.Length; i++)
            {
                lightsProp.InsertArrayElementAtIndex(i);
                lightsProp.GetArrayElementAtIndex(i).objectReferenceValue = nightLights[i];
            }

            SerializedProperty peaksProp = so.FindProperty("nightLightPeakIntensities");
            peaksProp.ClearArray();
            for (int i = 0; i < peakIntensities.Length; i++)
            {
                peaksProp.InsertArrayElementAtIndex(i);
                peaksProp.GetArrayElementAtIndex(i).floatValue = peakIntensities[i];
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(ctrl);
        }

        private static Light EnsureChildPointLight(
            Transform parent,
            string name,
            Vector3 worldPos,
            Color color,
            float range,
            float peakIntensity)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null)
            {
                go.transform.SetParent(parent, false);
            }
            go.transform.position = worldPos;

            Light l = go.GetComponent<Light>();
            if (l == null) l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = peakIntensity;
            l.shadows = LightShadows.None; // Android performance-friendly
            l.renderMode = LightRenderMode.Auto;
            return l;
        }

        private static GameObject FindOrCreateRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name) return root;
            }
            GameObject go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }

        private static Light FindMainDirectionalLight(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Light[] lights = root.GetComponentsInChildren<Light>(true);
                foreach (Light l in lights)
                {
                    if (l.type == LightType.Directional) return l;
                }
            }
            return null;
        }

        private static Transform FindDeepTransform(Scene scene, string targetName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform[] all = root.GetComponentsInChildren<Transform>(true);
                foreach (Transform t in all)
                {
                    if (t.name == targetName) return t;
                }
            }
            return null;
        }

        // ============================================================
        // BGM SYNTHESIS (Warm Lo-Fi Acoustic, Seamless Circular Loop)
        // ============================================================

        private static float[] SynthesizeDayBgm()
        {
            // 4 bars, 3.2s per chord (~75 BPM) = 12.8s seamless loop
            const float chordDur = 3.2f;
            int totalSamples = Mathf.RoundToInt(chordDur * 4f * SampleRate);
            float[] buf = new float[totalSamples];

            // Warm Cmaj7 - Am7 - Fmaj7 - G6 (MIDI notes)
            int[][] chords =
            {
                new[] { 48, 55, 59, 64, 67 }, // Cmaj7
                new[] { 45, 52, 55, 60, 64 }, // Am7
                new[] { 41, 48, 52, 57, 60 }, // Fmaj7
                new[] { 43, 50, 52, 59, 62 }, // G6
            };

            // Gentle acoustic/kalimba melodic motif per bar (quarter/eighth offsets)
            int[][] melodies =
            {
                new[] { 72, 71, 67, 64, 67, 71 },
                new[] { 69, 67, 64, 60, 64, 67 },
                new[] { 65, 64, 60, 57, 60, 69 },
                new[] { 67, 64, 62, 59, 62, 67 },
            };
            float[] melodyTimes = { 0.0f, 0.4f, 0.8f, 1.6f, 2.0f, 2.6f };

            for (int c = 0; c < chords.Length; c++)
            {
                float barStart = c * chordDur;
                int[] chord = chords[c];

                // Soft Rhodes pad with circular tail wrap for seamless looping
                for (int n = 0; n < chord.Length; n++)
                {
                    float freq = MidiToFreq(chord[n]);
                    float amp = n == 0 ? 0.14f : 0.068f;
                    AddCircularRhodes(buf, barStart + n * 0.035f, chordDur + 0.55f, freq, amp, warmHarmonic: 0.22f);
                }

                // Gentle plucked kalimba/acoustic melody
                int[] mel = melodies[c];
                for (int m = 0; m < mel.Length; m++)
                {
                    float freq = MidiToFreq(mel[m]);
                    AddCircularPluck(buf, barStart + melodyTimes[m], 0.95f, freq, 0.095f);
                }

                // Very soft warm bass pulse on beat 1 & 3
                float bassFreq = MidiToFreq(chord[0] - 12);
                AddCircularSineBass(buf, barStart, 1.4f, bassFreq, 0.11f);
                AddCircularSineBass(buf, barStart + 1.6f, 1.2f, MidiToFreq(chord[0]), 0.06f);
            }

            // Soft low-passed brushed lo-fi shaker (quarter/eighth feel)
            var rng = new System.Random(101);
            int beats = 16;
            float beatDur = (chordDur * 4f) / beats;
            for (int b = 0; b < beats; b++)
            {
                float t = b * beatDur + beatDur * 0.5f;
                AddCircularSoftShaker(buf, t, 0.055f, 0.022f, rng);
            }

            ApplyCircularLowPass(buf, 2600f);
            NormalizeAndSoftLimit(buf, 0.56f);
            return buf;
        }

        private static float[] SynthesizeNightBgm()
        {
            // 4 bars, 4.0s per chord (~60 BPM) = 16.0s seamless loop
            const float chordDur = 4.0f;
            int totalSamples = Mathf.RoundToInt(chordDur * 4f * SampleRate);
            float[] buf = new float[totalSamples];

            // Mellow night progression: Dm9 - G13 - Cmaj9 - Am9
            int[][] chords =
            {
                new[] { 50, 53, 57, 60, 64 }, // Dm9
                new[] { 43, 53, 59, 64, 67 }, // G13
                new[] { 48, 52, 55, 59, 62 }, // Cmaj9
                new[] { 45, 52, 55, 59, 64 }, // Am9
            };

            // Sparse warm music-box lullaby chimes
            int[][] chimes =
            {
                new[] { 76, 72, 69 },
                new[] { 74, 71, 67 },
                new[] { 72, 74, 76 },
                new[] { 71, 67, 64 },
            };
            float[] chimeTimes = { 0.45f, 1.85f, 3.05f };

            for (int c = 0; c < chords.Length; c++)
            {
                float barStart = c * chordDur;
                int[] chord = chords[c];

                for (int n = 0; n < chord.Length; n++)
                {
                    float freq = MidiToFreq(chord[n]);
                    float amp = n == 0 ? 0.12f : 0.055f;
                    AddCircularRhodes(buf, barStart + n * 0.06f, chordDur + 0.9f, freq, amp, warmHarmonic: 0.14f);
                }

                // Soft bass cushion
                AddCircularSineBass(buf, barStart, 2.8f, MidiToFreq(chord[0] - 12), 0.10f);

                // Sparse cozy chime notes
                int[] ch = chimes[c];
                for (int m = 0; m < ch.Length; m++)
                {
                    AddCircularPluck(buf, barStart + chimeTimes[m], 1.55f, MidiToFreq(ch[m]), 0.058f);
                }
            }

            ApplyCircularLowPass(buf, 1950f);
            NormalizeAndSoftLimit(buf, 0.50f);
            return buf;
        }

        private static void AddCircularRhodes(float[] buf, float startSec, float durSec, float freq, float amp, float warmHarmonic)
        {
            int len = buf.Length;
            int startIdx = Mathf.RoundToInt(startSec * SampleRate);
            int count = Mathf.RoundToInt(durSec * SampleRate);
            float twoPiF = 2f * Mathf.PI * freq / SampleRate;
            float tremFreq = 2f * Mathf.PI * 1.8f / SampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                // Smooth swell-in and gentle warm decay
                float attack = Mathf.Clamp01(t / 0.05f);
                float release = Mathf.Clamp01((1f - t) / 0.25f);
                float decay = Mathf.Exp(-t * 1.25f);
                float env = attack * release * decay;
                float tremolo = 0.88f + 0.12f * Mathf.Sin(i * tremFreq);

                float sig = Mathf.Sin(i * twoPiF)
                          + warmHarmonic * Mathf.Sin(i * twoPiF * 2f) * Mathf.Exp(-t * 2.5f)
                          + 0.06f * Mathf.Sin(i * twoPiF * 3f) * Mathf.Exp(-t * 4.0f);

                int idx = (startIdx + i) % len;
                if (idx < 0) idx += len;
                buf[idx] += sig * env * tremolo * amp;
            }
        }

        private static void AddCircularPluck(float[] buf, float startSec, float durSec, float freq, float amp)
        {
            int len = buf.Length;
            int startIdx = Mathf.RoundToInt(startSec * SampleRate);
            int count = Mathf.RoundToInt(durSec * SampleRate);
            float twoPiF = 2f * Mathf.PI * freq / SampleRate;

            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                float attack = Mathf.Clamp01(sec / 0.008f);
                float env = attack * Mathf.Exp(-sec * 3.8f);
                float sig = Mathf.Sin(i * twoPiF) + 0.24f * Mathf.Sin(i * twoPiF * 2f) * Mathf.Exp(-sec * 7.0f);

                int idx = (startIdx + i) % len;
                if (idx < 0) idx += len;
                buf[idx] += sig * env * amp;
            }
        }

        private static void AddCircularSineBass(float[] buf, float startSec, float durSec, float freq, float amp)
        {
            int len = buf.Length;
            int startIdx = Mathf.RoundToInt(startSec * SampleRate);
            int count = Mathf.RoundToInt(durSec * SampleRate);
            float twoPiF = 2f * Mathf.PI * freq / SampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((1f - t) / 0.22f) * Mathf.Exp(-t * 1.1f);
                float sig = Mathf.Sin(i * twoPiF) + 0.15f * Mathf.Sin(i * twoPiF * 2f);

                int idx = (startIdx + i) % len;
                if (idx < 0) idx += len;
                buf[idx] += sig * env * amp;
            }
        }

        private static void AddCircularSoftShaker(float[] buf, float startSec, float durSec, float amp, System.Random rng)
        {
            int len = buf.Length;
            int startIdx = Mathf.RoundToInt(startSec * SampleRate);
            int count = Mathf.RoundToInt(durSec * SampleRate);
            float prev = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Sin(t * Mathf.PI);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Simple gentle smoothing so shaker sounds brushed, not harsh
                prev = prev * 0.72f + noise * 0.28f;
                int idx = (startIdx + i) % len;
                if (idx < 0) idx += len;
                buf[idx] += prev * env * amp;
            }
        }

        private static void ApplyCircularLowPass(float[] buf, float cutoffHz)
        {
            float dt = 1f / SampleRate;
            float rc = 1f / (2f * Mathf.PI * cutoffHz);
            float alpha = dt / (rc + dt);

            // Warm-up pass from end of loop so sample[0] starts seamlessly filtered
            float y = 0f;
            int warmup = Mathf.Min(buf.Length, SampleRate / 4);
            for (int i = buf.Length - warmup; i < buf.Length; i++)
            {
                y += alpha * (buf[i] - y);
            }
            for (int i = 0; i < buf.Length; i++)
            {
                y += alpha * (buf[i] - y);
                buf[i] = y;
            }
        }

        private static void NormalizeAndSoftLimit(float[] buf, float targetPeak)
        {
            float maxAbs = 0.0001f;
            for (int i = 0; i < buf.Length; i++)
            {
                float v = Mathf.Abs(buf[i]);
                if (v > maxAbs) maxAbs = v;
            }

            float scale = targetPeak / maxAbs;
            for (int i = 0; i < buf.Length; i++)
            {
                // Soft tanh warmth
                float x = buf[i] * scale;
                buf[i] = (float)Math.Tanh(x * 1.08) * 0.96f;
            }
        }

        private static float MidiToFreq(int midi)
        {
            return 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        }

        private static void WriteWav16Mono(string assetPath, float[] samples, int sampleRate)
        {
            int byteCount = samples.Length * 2;
            using (FileStream fs = new FileStream(assetPath, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + byteCount);
                bw.Write(Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(Encoding.ASCII.GetBytes("data"));
                bw.Write(byteCount);

                for (int i = 0; i < samples.Length; i++)
                {
                    float clamped = Mathf.Clamp(samples[i], -1f, 1f);
                    bw.Write((short)Mathf.RoundToInt(clamped * 32767f));
                }
            }
        }

        private static void OptimizeBgmClip(string assetPath)
        {
            AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer == null) return;

            importer.forceToMono = true;
            importer.loadInBackground = true;

            AudioImporterSampleSettings settings = new AudioImporterSampleSettings
            {
                loadType = AudioClipLoadType.CompressedInMemory,
                compressionFormat = AudioCompressionFormat.Vorbis,
                quality = 0.55f,
                sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate
            };

            importer.defaultSampleSettings = settings;
            importer.SetOverrideSampleSettings("Android", settings);
            importer.SaveAndReimport();
        }

        // ============================================================
        // Crisp 64x64 Cozy Gear Icon Generator (PNG with Alpha)
        // ============================================================

        private static void GenerateSettingsGearIcon(string assetPath)
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32 woodInk = new Color32(82, 49, 27, 255);     // #52311b
            Color32 clear = new Color32(0, 0, 0, 0);
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);

            const int teeth = 8;
            const float innerHole = 8.5f;
            const float baseOuter = 19.5f;
            const float toothOuter = 26.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center.x;
                    float dy = y - center.y;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float lobe = Mathf.Cos(ang * teeth);
                    float toothMask = Mathf.SmoothStep(0.18f, 0.42f, lobe);
                    float outerR = Mathf.Lerp(baseOuter, toothOuter, toothMask);

                    float outerAlpha = 1f - Mathf.SmoothStep(outerR - 0.8f, outerR + 0.8f, r);
                    float innerAlpha = Mathf.SmoothStep(innerHole - 0.8f, innerHole + 0.8f, r);
                    float a = Mathf.Clamp01(outerAlpha * innerAlpha);

                    if (a > 0.01f)
                    {
                        Color32 c = woodInk;
                        c.a = (byte)Mathf.RoundToInt(a * 255f);
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void ConfigureIconImporter(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 128;
            importer.SaveAndReimport();
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif
