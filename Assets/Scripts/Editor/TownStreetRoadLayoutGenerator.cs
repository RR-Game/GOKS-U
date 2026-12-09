using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace IsometricMobile.EditorTools
{
    public static class TownStreetRoadLayoutGenerator
    {
        private const string ScenePath = "Assets/Scenes/TownStreetScene.unity";
        private const string RoadAssetFolder = "Assets/Data/Asset/Jalan";
        private const string RootName = "RoadLayoutGenerated";

        private struct RoadTile
        {
            public float X;
            public float Z;
            public string ObjFile;
            public float RotY;

            public RoadTile(float x, float z, string objFile, float rotY)
            {
                X = x;
                Z = z;
                ObjFile = objFile;
                RotY = rotY;
            }
        }

        [MenuItem("Tools/Isometric Mobile/Layout TownStreet Roads (From Map Spec)")]
        public static void LayoutRoads()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject root = GameObject.Find(RootName);
            if (root == null)
            {
                root = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(root, "Create Road Layout Root");
            }
            else
            {
                Undo.RegisterFullObjectHierarchyUndo(root, "Clear Road Layout");
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                {
                    Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                }
            }

            List<RoadTile> tiles = BuildTileList();
            int spawned = 0;
            List<string> missing = new List<string>();

            foreach (var t in tiles)
            {
                string assetPath = Path.Combine(RoadAssetFolder, t.ObjFile).Replace("\\", "/");
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (prefab == null)
                {
                    missing.Add(assetPath);
                    continue;
                }

                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                inst.name = Path.GetFileNameWithoutExtension(t.ObjFile) + $"_{t.X:0}_{t.Z:0}";
                Undo.RegisterCreatedObjectUndo(inst, "Spawn Road Tile");
                inst.transform.position = new Vector3(t.X, 0f, t.Z);
                inst.transform.rotation = Quaternion.Euler(0f, t.RotY, 0f);
                inst.isStatic = true;
                spawned++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (missing.Count > 0)
            {
                Debug.LogWarning("[TownStreetRoadLayoutGenerator] Missing prefabs/models:\n- " + string.Join("\n- ", missing));
            }

            EditorUtility.DisplayDialog(
                "TownStreet Roads Layout",
                $"Selesai.\nSpawned: {spawned}\nMissing: {missing.Count}\nScene disimpan: {ScenePath}",
                "OK");
        }

        private static List<RoadTile> BuildTileList()
        {
            // Denah sesuai spesifikasi user
            var list = new List<RoadTile>
            {
                // Baris Z = 0
                new RoadTile(30, 0, "Road_01_Straight_5m.obj", 0),

                // Baris Z = 5
                new RoadTile(10, 5, "Road_07_DeadEnd_5m.obj", 180),
                new RoadTile(30, 5, "Road_03_Crosswalk_5m.obj", 0),
                new RoadTile(35, 5, "Road_09_ParkingBay_5m.obj", 90),

                // Baris Z = 10
                new RoadTile(10, 10, "Road_12_Alley_Conblock_5m.obj", 0),
                new RoadTile(30, 10, "Road_01_Straight_5m.obj", 0),
                new RoadTile(35, 10, "Road_09_ParkingBay_5m.obj", 90),

                // Baris Z = 15
                new RoadTile(10, 15, "Road_12_Alley_Conblock_5m.obj", 0),
                new RoadTile(20, 15, "Road_04_Corner_90_5m.obj", 180),
                new RoadTile(25, 15, "Road_10_AlunAlun_Edge_5m.obj", 90),
                new RoadTile(30, 15, "Road_05_TJunction_5m.obj", 270),
                new RoadTile(35, 15, "Road_10_AlunAlun_Edge_5m.obj", 90),
                new RoadTile(40, 15, "Road_04_Corner_90_5m.obj", 90),

                // Baris Z = 20
                new RoadTile(10, 20, "Road_11_SpeedBump_5m.obj", 0),
                new RoadTile(20, 20, "Road_10_AlunAlun_Edge_5m.obj", 180),
                new RoadTile(40, 20, "Road_10_AlunAlun_Edge_5m.obj", 0),

                // Baris Z = 25
                new RoadTile(0, 25, "Road_01_Straight_5m.obj", 90),
                new RoadTile(5, 25, "Road_01_Straight_5m.obj", 90),
                new RoadTile(10, 25, "Road_06_Crossroad_5m.obj", 0),
                new RoadTile(15, 25, "Road_01_Straight_5m.obj", 90),
                new RoadTile(20, 25, "Road_05_TJunction_5m.obj", 0),
                new RoadTile(40, 25, "Road_03_Crosswalk_5m.obj", 0),
                new RoadTile(45, 25, "Road_09_ParkingBay_5m.obj", 90),

                // Baris Z = 30
                new RoadTile(10, 30, "Road_12_Alley_Conblock_5m.obj", 0),
                new RoadTile(20, 30, "Road_10_AlunAlun_Edge_5m.obj", 180),
                new RoadTile(40, 30, "Road_10_AlunAlun_Edge_5m.obj", 0),

                // Baris Z = 35
                new RoadTile(10, 35, "Road_12_Alley_Conblock_5m.obj", 0),
                new RoadTile(20, 35, "Road_04_Corner_90_5m.obj", 270),
                new RoadTile(25, 35, "Road_10_AlunAlun_Edge_5m.obj", 270),
                new RoadTile(30, 35, "Road_03_Crosswalk_5m.obj", 90),
                new RoadTile(35, 35, "Road_10_AlunAlun_Edge_5m.obj", 270),
                new RoadTile(40, 35, "Road_04_Corner_90_5m.obj", 0),

                // Baris Z = 40
                new RoadTile(10, 40, "Road_12_Alley_Conblock_5m.obj", 0),

                // Baris Z = 45
                new RoadTile(10, 45, "Road_07_DeadEnd_5m.obj", 0),
                new RoadTile(15, 45, "Road_09_ParkingBay_5m.obj", 90),
            };

            return list;
        }
    }
}