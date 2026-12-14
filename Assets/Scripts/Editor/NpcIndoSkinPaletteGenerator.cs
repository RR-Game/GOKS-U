using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using IsometricMobile.Kitchen;

namespace IsometricMobile.Editor
{
	/// <summary>
	/// Generates 10 Indonesian NPC palette textures (256x1 Point, Uncompressed)
	/// and matte URP Lit materials under Assets/Data/Asset/Char/NPC_Customers_OBJ/IndoSkins/.
	/// </summary>
	public static class NpcIndoSkinPaletteGenerator
	{
		private const string OutputFolder = "Assets/Data/Asset/Char/NPC_Customers_OBJ/IndoSkins";
		private const string KiosScenePath = "Assets/Scenes/Kios.unity";

		private struct SkinSpec
		{
			public string Id;
			public Color SkinMain;
			public Color SkinAlt;
			public Color HairDark;
			public Color TopPrimary;
			public Color TopAccent;
			public Color TrimDark;
			public Color Bottom;
			public Color Shoes;
			public Color ShoeSole;
		}

		private static readonly SkinSpec[] Skins =
		{
			new SkinSpec
			{
				Id = "01_Karyawan_Kantoran",
				SkinMain = Hex("#D69E74"), SkinAlt = Hex("#E2AE86"), HairDark = Hex("#1F1C1A"),
				TopPrimary = Hex("#F4F6F8"), TopAccent = Hex("#1E3258"), TrimDark = Hex("#242A36"),
				Bottom = Hex("#233454"), Shoes = Hex("#2B221E"), ShoeSole = Hex("#D8DCE2")
			},
			new SkinSpec
			{
				Id = "02_Bapak_Batik",
				SkinMain = Hex("#C68B5E"), SkinAlt = Hex("#D59C6F"), HairDark = Hex("#1C1A18"),
				TopPrimary = Hex("#7A4A28"), TopAccent = Hex("#D4A244"), TrimDark = Hex("#4B2D18"),
				Bottom = Hex("#2B2D33"), Shoes = Hex("#3D281D"), ShoeSole = Hex("#8E7A6B")
			},
			new SkinSpec
			{
				Id = "03_Ibu_Daster_Coral",
				SkinMain = Hex("#D8A078"), SkinAlt = Hex("#E3AE88"), HairDark = Hex("#2B201C"),
				TopPrimary = Hex("#E57C6E"), TopAccent = Hex("#F7D9C4"), TrimDark = Hex("#B85245"),
				Bottom = Hex("#C75E52"), Shoes = Hex("#7C543E"), ShoeSole = Hex("#E6D2C3")
			},
			new SkinSpec
			{
				Id = "04_Ibu_Daster_Kuning",
				SkinMain = Hex("#D39B70"), SkinAlt = Hex("#E0AA80"), HairDark = Hex("#261D19"),
				TopPrimary = Hex("#F2C95D"), TopAccent = Hex("#FAF0C8"), TrimDark = Hex("#C4942C"),
				Bottom = Hex("#D4A43B"), Shoes = Hex("#6D4A36"), ShoeSole = Hex("#EDE0C4")
			},
			new SkinSpec
			{
				Id = "05_Ojol_Hijau",
				SkinMain = Hex("#C98E62"), SkinAlt = Hex("#D89E74"), HairDark = Hex("#1D1E22"),
				TopPrimary = Hex("#24A848"), TopAccent = Hex("#DFF5E1"), TrimDark = Hex("#1E2226"),
				Bottom = Hex("#252B34"), Shoes = Hex("#22242A"), ShoeSole = Hex("#E0E4E8")
			},
			new SkinSpec
			{
				Id = "06_Kurir_Oranye",
				SkinMain = Hex("#CE9368"), SkinAlt = Hex("#DC9F75"), HairDark = Hex("#1E1C1A"),
				TopPrimary = Hex("#F06E1E"), TopAccent = Hex("#F2F4F7"), TrimDark = Hex("#24262B"),
				Bottom = Hex("#2C313A"), Shoes = Hex("#262424"), ShoeSole = Hex("#DCDFE4")
			},
			new SkinSpec
			{
				Id = "07_Pelajar_SMA",
				SkinMain = Hex("#DCA67E"), SkinAlt = Hex("#E8B690"), HairDark = Hex("#1B1918"),
				TopPrimary = Hex("#F5F7FA"), TopAccent = Hex("#4A6E9E"), TrimDark = Hex("#3A475C"),
				Bottom = Hex("#7D8592"), Shoes = Hex("#1F2126"), ShoeSole = Hex("#EAECEF")
			},
			new SkinSpec
			{
				Id = "08_Mba_Pastel_Mint",
				SkinMain = Hex("#E0AD86"), SkinAlt = Hex("#ECC09C"), HairDark = Hex("#2D211B"),
				TopPrimary = Hex("#7FD1B9"), TopAccent = Hex("#F3ECE1"), TrimDark = Hex("#5CA892"),
				Bottom = Hex("#D8C8AE"), Shoes = Hex("#6E4F3A"), ShoeSole = Hex("#EFE7DA")
			},
			new SkinSpec
			{
				Id = "09_Mba_Dusty_Pink",
				SkinMain = Hex("#DEAA82"), SkinAlt = Hex("#EBB994"), HairDark = Hex("#2B1F19"),
				TopPrimary = Hex("#D98A9C"), TopAccent = Hex("#F5DDE2"), TrimDark = Hex("#A96274"),
				Bottom = Hex("#8F6A56"), Shoes = Hex("#5E4032"), ShoeSole = Hex("#ECDAD0")
			},
			new SkinSpec
			{
				Id = "10_Mas_Hoodie_Denim",
				SkinMain = Hex("#C88E63"), SkinAlt = Hex("#D9A177"), HairDark = Hex("#1C1A19"),
				TopPrimary = Hex("#34598A"), TopAccent = Hex("#D8E0EA"), TrimDark = Hex("#233A5C"),
				Bottom = Hex("#284266"), Shoes = Hex("#383C46"), ShoeSole = Hex("#ECEFF4")
			}
		};

		[MenuItem("Tools/Isometric Mobile/Generate Indo NPC Skins")]
		public static void GenerateSkinsMenu()
		{
			Material[] mats = GenerateAllSkins();
			AssignToKiosScene(mats);
		}

		public static Material[] GenerateAllSkins()
		{
			EnsureFolder(OutputFolder);
			Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
			var generatedMats = new List<Material>(Skins.Length);

			for (int i = 0; i < Skins.Length; i++)
			{
				SkinSpec spec = Skins[i];
				string texPath = $"{OutputFolder}/NPC_Palette_{spec.Id}.png";
				string matPath = $"{OutputFolder}/Mat_NPC_{spec.Id}.mat";

				CreateOrUpdatePaletteTexture(texPath, spec);
				Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

				Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
				if (mat == null)
				{
					mat = new Material(litShader) { name = $"Mat_NPC_{spec.Id}" };
					AssetDatabase.CreateAsset(mat, matPath);
				}
				else
				{
					mat.shader = litShader;
				}

				if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
				if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
				if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
				if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
				if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
				if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.08f);
				if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);

				EditorUtility.SetDirty(mat);
				generatedMats.Add(mat);
			}

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log($"[NpcIndoSkinPaletteGenerator] Generated {generatedMats.Count} Indo NPC skins at {OutputFolder}.");
			return generatedMats.ToArray();
		}

		public static int AssignToKiosScene(Material[] materials)
		{
			if (materials == null || materials.Length == 0) return 0;

			Scene scene = EditorSceneManager.GetActiveScene();
			if (!string.Equals(scene.path, KiosScenePath, System.StringComparison.OrdinalIgnoreCase))
			{
				scene = EditorSceneManager.OpenScene(KiosScenePath, OpenSceneMode.Single);
			}

			int assigned = 0;
			foreach (CustomerQueueManager qm in Object.FindObjectsByType<CustomerQueueManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
			{
				var so = new SerializedObject(qm);
				var prop = so.FindProperty("npcSkinMaterials");
				if (prop != null)
				{
					prop.arraySize = materials.Length;
					for (int i = 0; i < materials.Length; i++)
					{
						prop.GetArrayElementAtIndex(i).objectReferenceValue = materials[i];
					}
					so.ApplyModifiedPropertiesWithoutUndo();
					EditorUtility.SetDirty(qm);
					assigned++;
				}
			}

			if (assigned > 0)
			{
				EditorSceneManager.MarkSceneDirty(scene);
				EditorSceneManager.SaveScene(scene);
			}

			return assigned;
		}

		private static void CreateOrUpdatePaletteTexture(string assetPath, SkinSpec s)
		{
			Texture2D tex = new Texture2D(256, 1, TextureFormat.RGBA32, false);
			Color32[] pixels = new Color32[256];
			for (int x = 0; x < 256; x++) pixels[x] = new Color32(0, 0, 0, 255);

			// Exact UV swatch mapping matching NPC_Palette.png (indices 0..18)
			pixels[0] = s.SkinMain;
			pixels[1] = s.SkinAlt;
			pixels[2] = s.HairDark;
			pixels[3] = new Color32(248, 248, 248, 255); // Eye white
			pixels[4] = new Color32(26, 28, 34, 255);    // Eye dark

			// Karyawan UVs [5..8]
			pixels[5] = s.TopPrimary;
			pixels[6] = s.TopAccent;
			pixels[7] = s.Bottom;
			pixels[8] = s.Shoes;

			// Ojol UVs [9..13]
			pixels[9] = s.TopPrimary;
			pixels[10] = s.TrimDark;
			pixels[11] = s.TopAccent;
			pixels[12] = s.Bottom;
			pixels[13] = s.ShoeSole;

			// MbaKasual UVs [14..18]
			pixels[14] = s.TopAccent;
			pixels[15] = s.HairDark;
			pixels[16] = s.TopPrimary;
			pixels[17] = s.Bottom;
			pixels[18] = s.Shoes;

			tex.SetPixels32(pixels);
			tex.Apply();

			string fullPath = Path.GetFullPath(assetPath);
			File.WriteAllBytes(fullPath, tex.EncodeToPNG());
			Object.DestroyImmediate(tex);

			AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
			var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
			if (importer != null)
			{
				importer.textureType = TextureImporterType.Default;
				importer.sRGBTexture = true;
				importer.mipmapEnabled = false;
				importer.filterMode = FilterMode.Point;
				importer.wrapMode = TextureWrapMode.Clamp;
				importer.npotScale = TextureImporterNPOTScale.None;
				importer.textureCompression = TextureImporterCompression.Uncompressed;
				importer.SaveAndReimport();
			}
		}

		private static Color Hex(string hex)
		{
			ColorUtility.TryParseHtmlString(hex, out Color c);
			return c;
		}

		private static void EnsureFolder(string folder)
		{
			if (AssetDatabase.IsValidFolder(folder)) return;
			string[] parts = folder.Split('/');
			string cur = parts[0];
			for (int i = 1; i < parts.Length; i++)
			{
				string next = cur + "/" + parts[i];
				if (!AssetDatabase.IsValidFolder(next))
				{
					AssetDatabase.CreateFolder(cur, parts[i]);
				}
				cur = next;
			}
		}
	}
}
