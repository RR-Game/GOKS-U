#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace IsometricMobile.Editor
{
    /// <summary>
    /// Generates crisp, cozy warung-themed 9-slice panels, tactile buttons, analog joystick sprites,
    /// and UI icons as PNG assets with proper Sprite import settings.
    /// </summary>
    public static class CozyUiSpriteGenerator
    {
        public const string OutputDir = "Assets/Art/UI/CozyIcons";

        private static readonly Color OutlineDark = new Color32(82, 49, 27, 255);    // #52311B
        private static readonly Color OutlineWarm = new Color32(107, 66, 38, 255);   // #6B4226
        private static readonly Color CreamFill = new Color32(253, 246, 231, 255);   // #FDF6E7
        private static readonly Color CreamWarm = new Color32(255, 250, 240, 255);   // #FFFAF0

        [MenuItem("Tools/Isometric Mobile/Generate Cozy UI Sprites")]
        public static void GenerateAll()
        {
            EnsureFolder();

            CreateRoundedPanel("Cozy_CardPanel", 64, 14, 3, 1, CreamFill, OutlineWarm, OutlineDark, new Vector4(18, 18, 18, 18));
            CreateRoundedPanel("Cozy_Button", 64, 14, 3, 1, Color.white, OutlineDark, OutlineDark, new Vector4(18, 18, 18, 18));
            CreateRoundedPanel("Cozy_PillBar", 48, 20, 2, 0, Color.white, OutlineWarm, OutlineDark, new Vector4(22, 22, 22, 22));
            CreateRoundedPanel("Cozy_BarTrack", 32, 4, 2, 0, Color.white, OutlineWarm, OutlineDark, new Vector4(6, 6, 6, 6));
            CreateSolidRectSprite("Cozy_BarFill", 16);
            CreateCircleSprite("Cozy_Circle", 128, Color.white, Color.clear, 0);
            CreateJoystickRing("Cozy_JoystickRing", 128);
            CreateJoystickKnob("Cozy_JoystickKnob", 128);

            // HUD & App Icons (96x96)
            CreatePhoneIcon("Icon_Phone", 96);
            CreateStoreIcon("Icon_Store", 96);
            CreateMoonIcon("Icon_Moon", 96);
            CreateActionIcon("Icon_Action", 96);
            CreateCookIcon("Icon_Cook", 96);
            CreateDoorIcon("Icon_Door", 96);
            CreateCoinIcon("Icon_Coin", 96);
            CreateStarIcon("Icon_Star", 96);
            CreateLayoutIcon("Icon_App_Layout", 96);
            CreatePriceIcon("Icon_App_Price", 96);
            CreateUpgradeIcon("Icon_App_Upgrade", 96);
            CreateStockIcon("Icon_App_Stock", 96);
            CreateStatsIcon("Icon_App_Stats", 96);
            CreateBankIcon("Icon_App_Bank", 96);
            CreateRecipeIcon("Icon_App_Recipe", 96);

            AssetDatabase.Refresh();
        }

        public static Sprite LoadSprite(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{OutputDir}/{name}.png");
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder("Assets/Art/UI")) AssetDatabase.CreateFolder("Assets/Art", "UI");
            if (!AssetDatabase.IsValidFolder(OutputDir)) AssetDatabase.CreateFolder("Assets/Art/UI", "CozyIcons");
        }

        private static void CreateRoundedPanel(
            string name, int size, int radius, int border, int bottomLip,
            Color fill, Color borderCol, Color lipCol, Vector4 sliceBorder)
        {
            Texture2D tex = NewTex(size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dOuter = RoundedRectSdf(x + 0.5f, y + 0.5f, size, size, radius);
                    if (dOuter > 0.5f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Bottom tactile lip (y near 0 in Unity Texture2D)
                    bool inLip = y < bottomLip + border;
                    float dInner = RoundedRectSdf(
                        x + 0.5f - border,
                        y + 0.5f - (border + bottomLip),
                        size - border * 2,
                        size - border * 2 - bottomLip,
                        Mathf.Max(2, radius - border));

                    Color c = dInner <= 0f ? fill : (inLip ? lipCol : borderCol);
                    if (dOuter > -0.5f)
                    {
                        c.a *= Mathf.Clamp01(0.5f - dOuter);
                    }
                    tex.SetPixel(x, y, c);
                }
            }

            SaveSprite(tex, name, sliceBorder);
        }

        private static void CreateSolidRectSprite(string name, int size)
        {
            Texture2D tex = NewTex(size);
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateCircleSprite(string name, int size, Color fill, Color borderCol, int border)
        {
            Texture2D tex = NewTex(size);
            float c = size * 0.5f;
            float r = size * 0.47f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c));
                    if (dist > r + 0.5f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col = (border > 0 && dist > r - border) ? borderCol : fill;
                    col.a *= Mathf.Clamp01(r + 0.5f - dist);
                    tex.SetPixel(x, y, col);
                }
            }
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateJoystickRing(string name, int size)
        {
            Texture2D tex = NewTex(size);
            float c = size * 0.5f;
            float r = size * 0.47f;
            Color ringFill = new Color(0.99f, 0.96f, 0.90f, 0.45f);
            Color ringBorder = new Color(0.42f, 0.26f, 0.15f, 0.70f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c));
                    if (dist > r + 0.5f) { tex.SetPixel(x, y, Color.clear); continue; }
                    Color col = dist > r - 5f ? ringBorder : ringFill;
                    col.a *= Mathf.Clamp01(r + 0.5f - dist);
                    tex.SetPixel(x, y, col);
                }
            }
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateJoystickKnob(string name, int size)
        {
            Texture2D tex = NewTex(size);
            float c = size * 0.5f;
            float r = size * 0.45f;
            Color dot = new Color32(214, 165, 110, 255);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c));
                    if (dist > r + 0.5f) { tex.SetPixel(x, y, Color.clear); continue; }
                    Color col = dist > r - 5f ? OutlineDark : (dist < r * 0.30f ? dot : CreamWarm);
                    col.a *= Mathf.Clamp01(r + 0.5f - dist);
                    tex.SetPixel(x, y, col);
                }
            }
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreatePhoneIcon(string name, int s)
        {
            Texture2D tex = NewTex(s);
            Clear(tex);
            FillRounded(tex, 26, 12, 44, 72, 8, CreamWarm);
            FillRect(tex, 32, 24, 32, 50, new Color32(168, 218, 220, 255));
            FillCircle(tex, 48, 18, 3, OutlineDark);
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateStoreIcon(string name, int s)
        {
            Texture2D tex = NewTex(s);
            Clear(tex);
            FillRect(tex, 18, 16, 60, 38, CreamWarm);
            FillRect(tex, 38, 16, 20, 24, OutlineWarm);
            FillRounded(tex, 12, 52, 72, 22, 6, new Color32(255, 224, 148, 255));
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateMoonIcon(string name, int s)
        {
            Texture2D tex = NewTex(s);
            Clear(tex);
            FillCircle(tex, 46, 48, 28, CreamWarm);
            FillCircle(tex, 58, 56, 23, Color.clear);
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateActionIcon(string name, int s)
        {
            Texture2D tex = NewTex(s);
            Clear(tex);
            // Cozy open hand icon
            FillRounded(tex, 28, 16, 40, 34, 12, CreamWarm);
            FillRounded(tex, 28, 42, 8, 28, 4, CreamWarm);
            FillRounded(tex, 38, 44, 8, 34, 4, CreamWarm);
            FillRounded(tex, 48, 44, 8, 34, 4, CreamWarm);
            FillRounded(tex, 58, 40, 8, 28, 4, CreamWarm);
            FillRounded(tex, 16, 28, 14, 20, 6, CreamWarm);
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateCookIcon(string name, int s)
        {
            Texture2D tex = NewTex(s);
            Clear(tex);
            // Cozy flame icon
            FillCircle(tex, 48, 36, 22, CreamWarm);
            FillRounded(tex, 34, 34, 28, 28, 10, CreamWarm);
            FillCircle(tex, 48, 62, 13, CreamWarm);
            FillCircle(tex, 48, 72, 7, CreamWarm);
            FillCircle(tex, 48, 34, 10, new Color32(255, 224, 148, 255));
            FillCircle(tex, 48, 44, 6, new Color32(255, 224, 148, 255));
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateDoorIcon(string name, int s)
        {
            Texture2D tex = NewTex(s);
            Clear(tex);
            // Cozy door frame + knob
            FillRounded(tex, 24, 14, 48, 68, 6, CreamWarm);
            FillRect(tex, 31, 14, 34, 60, Color.clear);
            FillRounded(tex, 35, 16, 26, 54, 4, CreamWarm);
            FillCircle(tex, 55, 42, 4, OutlineDark);
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateCoinIcon(string name, int s)
        {
            Texture2D tex = NewTex(s);
            Clear(tex);
            FillCircle(tex, 48, 48, 36, OutlineDark);
            FillCircle(tex, 48, 48, 30, new Color32(242, 183, 73, 255));
            FillCircle(tex, 48, 48, 22, new Color32(255, 214, 112, 255));
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateStarIcon(string name, int s)
        {
            Texture2D tex = NewTex(s);
            Clear(tex);
            Vector2 c = new Vector2(48, 48);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - c.x, y - c.y);
                    float ang = Mathf.Atan2(p.y, p.x);
                    float rMax = 20f + 16f * Mathf.Cos(5f * (ang + Mathf.PI * 0.5f));
                    if (p.magnitude <= rMax)
                    {
                        tex.SetPixel(x, y, new Color32(242, 183, 73, 255));
                    }
                }
            }
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateLayoutIcon(string name, int s)
        {
            Texture2D tex = NewTex(s);
            Clear(tex);
            FillRounded(tex, 16, 52, 28, 28, 5, CreamWarm);
            FillRounded(tex, 52, 52, 28, 28, 5, CreamWarm);
            FillRounded(tex, 16, 16, 28, 28, 5, CreamWarm);
            FillRounded(tex, 52, 16, 28, 28, 5, new Color32(255, 231, 163, 255));
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreatePriceIcon(string name, int s)
        {
            Texture2D tex = NewTex(s);
            Clear(tex);
            FillRounded(tex, 20, 22, 56, 52, 10, CreamWarm);
            FillCircle(tex, 32, 60, 5, OutlineDark);
            FillRect(tex, 32, 42, 34, 6, OutlineWarm);
            FillRect(tex, 32, 30, 24, 6, OutlineWarm);
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateUpgradeIcon(string name, int s)
        {
            Texture2D tex = NewTex(s);
            Clear(tex);
            FillRect(tex, 40, 16, 16, 38, CreamWarm);
            for (int y = 44; y < 80; y++)
            {
                int half = Mathf.Max(0, 78 - y);
                FillRect(tex, 48 - half, y, half * 2, 1, CreamWarm);
            }
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateStockIcon(string name, int s)
        {
            Texture2D tex = NewTex(s);
            Clear(tex);
            FillRounded(tex, 18, 18, 60, 52, 6, CreamWarm);
            FillRect(tex, 18, 52, 60, 5, OutlineWarm);
            FillRect(tex, 40, 38, 16, 8, OutlineWarm);
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateRecipeIcon(string name, int s)
        {
            Texture2D tex = NewTex(s);
            Clear(tex);
            // Cozy cookbook icon
            FillRounded(tex, 20, 14, 56, 68, 7, CreamWarm);
            FillRect(tex, 20, 14, 10, 68, OutlineWarm);
            FillRounded(tex, 38, 50, 28, 18, 4, new Color32(232, 148, 86, 255));
            FillRect(tex, 38, 36, 28, 6, OutlineWarm);
            FillRect(tex, 38, 24, 20, 6, OutlineWarm);
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateStatsIcon(string name, int s)
        {
            Texture2D tex = NewTex(s);
            Clear(tex);
            FillRounded(tex, 18, 16, 14, 34, 4, CreamWarm);
            FillRounded(tex, 41, 16, 14, 60, 4, CreamWarm);
            FillRounded(tex, 64, 16, 14, 46, 4, CreamWarm);
            SaveSprite(tex, name, Vector4.zero);
        }

        private static void CreateBankIcon(string name, int s)
        {
            Texture2D tex = NewTex(s);
            Clear(tex);
            FillRect(tex, 16, 16, 64, 10, CreamWarm);
            FillRect(tex, 22, 26, 10, 32, CreamWarm);
            FillRect(tex, 43, 26, 10, 32, CreamWarm);
            FillRect(tex, 64, 26, 10, 32, CreamWarm);
            for (int y = 58; y < 80; y++)
            {
                int half = Mathf.Max(0, (80 - y) * 34 / 22);
                FillRect(tex, 48 - half, y, half * 2, 1, CreamWarm);
            }
            SaveSprite(tex, name, Vector4.zero);
        }

        private static Texture2D NewTex(int size) => new Texture2D(size, size, TextureFormat.RGBA32, false);

        private static void Clear(Texture2D tex)
        {
            Color[] blank = new Color[tex.width * tex.height];
            tex.SetPixels(blank);
        }

        private static void FillRect(Texture2D tex, int rx, int ry, int rw, int rh, Color col)
        {
            for (int y = Mathf.Max(0, ry); y < Mathf.Min(tex.height, ry + rh); y++)
            {
                for (int x = Mathf.Max(0, rx); x < Mathf.Min(tex.width, rx + rw); x++)
                {
                    tex.SetPixel(x, y, col);
                }
            }
        }

        private static void FillRounded(Texture2D tex, int rx, int ry, int rw, int rh, int r, Color col)
        {
            for (int y = Mathf.Max(0, ry); y < Mathf.Min(tex.height, ry + rh); y++)
            {
                for (int x = Mathf.Max(0, rx); x < Mathf.Min(tex.width, rx + rw); x++)
                {
                    if (RoundedRectSdf(x - rx + 0.5f, y - ry + 0.5f, rw, rh, r) <= 0f)
                    {
                        tex.SetPixel(x, y, col);
                    }
                }
            }
        }

        private static void FillCircle(Texture2D tex, int cx, int cy, int r, Color col)
        {
            for (int y = Mathf.Max(0, cy - r); y <= Mathf.Min(tex.height - 1, cy + r); y++)
            {
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(tex.width - 1, cx + r); x++)
                {
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                    {
                        tex.SetPixel(x, y, col);
                    }
                }
            }
        }

        private static float RoundedRectSdf(float x, float y, float w, float h, float r)
        {
            float qx = Mathf.Abs(x - w * 0.5f) - (w * 0.5f - r);
            float qy = Mathf.Abs(y - h * 0.5f) - (h * 0.5f - r);
            return Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                   + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        private static void SaveSprite(Texture2D tex, string name, Vector4 sliceBorder)
        {
            tex.Apply();
            string path = $"{OutputDir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.spriteBorder = sliceBorder;
                importer.spritePixelsPerUnit = 100f;
                importer.SaveAndReimport();
            }
        }
    }
}
#endif
