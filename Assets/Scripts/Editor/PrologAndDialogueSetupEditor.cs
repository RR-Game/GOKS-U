#if UNITY_EDITOR
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace IsometricMobile.Editor
{
    /// <summary>
    /// Creates dedicated PanelSettings assets & Resources/UI prefabs for CozyDialogueUI
    /// and PrologObjectiveManager so they instantiate cleanly across all scenes on Android.
    /// </summary>
    public static class PrologAndDialogueSetupEditor
    {
        private const string BasePanelSettingsPath = "Assets/UI/Toolkit/SmartphoneWarungPanelSettings.asset";
        private const string DialoguePanelSettingsPath = "Assets/UI/Toolkit/CozyDialoguePanelSettings.asset";
        private const string ObjectivePanelSettingsPath = "Assets/UI/Toolkit/PrologObjectivePanelSettings.asset";

        private const string DialogueUxmlPath = "Assets/UI/Toolkit/CozyDialogue.uxml";
        private const string ObjectiveUxmlPath = "Assets/UI/Toolkit/PrologObjectiveHud.uxml";

        private const string DialoguePrefabPath = "Assets/Resources/UI/CozyDialogue.prefab";
        private const string ObjectivePrefabPath = "Assets/Resources/UI/PrologObjectiveHud.prefab";

        [MenuItem("Tools/Isometric Mobile/Setup Prolog, Dialogue & Bank Prefabs")]
        public static void SetupMenu()
        {
            Debug.Log(SetupAll());
        }

        public static string SetupAll()
        {
            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/UI");

            PanelSettings dlgPs = CreateOrUpdatePanelSettings(DialoguePanelSettingsPath, sortingOrder: 550);
            PanelSettings objPs = CreateOrUpdatePanelSettings(ObjectivePanelSettingsPath, sortingOrder: 120);

            VisualTreeAsset dlgUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(DialogueUxmlPath);
            VisualTreeAsset objUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ObjectiveUxmlPath);

            bool dlgOk = BuildDialoguePrefab(dlgPs, dlgUxml);
            bool objOk = BuildObjectivePrefab(objPs, objUxml);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return $"CozyDialoguePrefab={dlgOk} (ps={dlgPs != null}, uxml={dlgUxml != null}) | PrologObjectivePrefab={objOk} (ps={objPs != null}, uxml={objUxml != null})";
        }

        private static PanelSettings CreateOrUpdatePanelSettings(string targetPath, float sortingOrder)
        {
            PanelSettings ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(targetPath);
            if (ps == null)
            {
                PanelSettings source = AssetDatabase.LoadAssetAtPath<PanelSettings>(BasePanelSettingsPath);
                if (source != null)
                {
                    AssetDatabase.CopyAsset(BasePanelSettingsPath, targetPath);
                    ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(targetPath);
                }
                else
                {
                    ps = ScriptableObject.CreateInstance<PanelSettings>();
                    ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                    ps.referenceResolution = new Vector2Int(1920, 1080);
                    ps.match = 0.5f;
                    AssetDatabase.CreateAsset(ps, targetPath);
                }
            }

            if (ps != null)
            {
                ps.sortingOrder = sortingOrder;
                EditorUtility.SetDirty(ps);
            }
            return ps;
        }

        private static bool BuildDialoguePrefab(PanelSettings ps, VisualTreeAsset uxml)
        {
            GameObject temp = new GameObject("CozyDialogueUI");
            try
            {
                UIDocument doc = temp.AddComponent<UIDocument>();
                doc.panelSettings = ps;
                doc.visualTreeAsset = uxml;
                doc.sortingOrder = 550;

                CozyDialogueUI ui = temp.AddComponent<CozyDialogueUI>();
                SerializedObject so = new SerializedObject(ui);
                so.Update();
                so.FindProperty("uiDocument").objectReferenceValue = doc;
                so.FindProperty("panelSettingsAsset").objectReferenceValue = ps;
                so.FindProperty("dialogueUxml").objectReferenceValue = uxml;
                so.ApplyModifiedProperties();

                PrefabUtility.SaveAsPrefabAsset(temp, DialoguePrefabPath, out bool success);
                return success;
            }
            finally
            {
                Object.DestroyImmediate(temp);
            }
        }

        private static bool BuildObjectivePrefab(PanelSettings ps, VisualTreeAsset uxml)
        {
            GameObject temp = new GameObject("PrologObjectiveHud");
            try
            {
                UIDocument doc = temp.AddComponent<UIDocument>();
                doc.panelSettings = ps;
                doc.visualTreeAsset = uxml;
                doc.sortingOrder = 120;

                PrologObjectiveManager mgr = temp.AddComponent<PrologObjectiveManager>();
                SerializedObject so = new SerializedObject(mgr);
                so.Update();
                so.FindProperty("uiDocument").objectReferenceValue = doc;
                so.FindProperty("panelSettingsAsset").objectReferenceValue = ps;
                so.FindProperty("hudUxml").objectReferenceValue = uxml;
                so.ApplyModifiedProperties();

                PrefabUtility.SaveAsPrefabAsset(temp, ObjectivePrefabPath, out bool success);
                return success;
            }
            finally
            {
                Object.DestroyImmediate(temp);
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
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
#endif
