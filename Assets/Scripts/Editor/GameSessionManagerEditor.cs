using UnityEditor;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
	[CustomEditor(typeof(GameSessionManager))]
	public class GameSessionManagerEditor : UnityEditor.Editor
	{
		public override void OnInspectorGUI()
		{
			DrawDefaultInspector();

			GameSessionManager session = (GameSessionManager)target;

			EditorGUILayout.Space(10);
			EditorGUILayout.LabelField("Save Data Tools", EditorStyles.boldLabel);

			bool hasSave = SaveLoadManager.HasSaveFile();
			EditorGUILayout.HelpBox(
				hasSave
				? $"Save ditemukan:\n{SaveLoadManager.SaveFilePath}"
				: "Belum ada file save.",
				hasSave ? MessageType.Info : MessageType.None);

			using (new EditorGUILayout.HorizontalScope())
			{
				if (GUILayout.Button("Simpan Sekarang", GUILayout.Height(28)))
				{
					if (Application.isPlaying)
					{
						session.SaveNow();
					}
					else
					{
						Debug.LogWarning("[GameSessionManager] Tombol 'Simpan Sekarang' hanya aktif saat Play Mode.");
					}
				}

				if (GUILayout.Button("Buka Folder Save", GUILayout.Height(28)))
				{
					EditorUtility.RevealInFinder(Application.persistentDataPath);
				}
			}

			EditorGUILayout.Space(4);

			GUI.backgroundColor = new Color(0.95f, 0.35f, 0.35f);
			if (GUILayout.Button("Hapus Save Data", GUILayout.Height(30)))
			{
				if (EditorUtility.DisplayDialog(
					"Hapus Save Data",
					"Yakin ingin menghapus file warung_save.json? Progres akan kembali dari awal.",
					"Ya, Hapus",
					"Batal"))
				{
					session.ResetSaveAndStartFresh();
				}
			}
			GUI.backgroundColor = Color.white;
		}
	}
}