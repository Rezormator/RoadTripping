using System.IO;
using System.Linq;
using RoadTripping.EditorTools.TerrainPainting;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using UnityEngine.Splines.ExtrusionShapes;

namespace RoadTripping.EditorTools.WorldGen
{
    public static class WorldBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/World.unity";
        private const string DataFolder = "Assets/_Project/World/Generated";
        private const string RoadMaterialPath = "Assets/_Project/Environment/Road/MAT_Road_Main.mat";
        private const string LegacyBackupFolder = "Assets/_Project/World/Terrain/Backups/Sector01";
        private const string PaintPresetPath = "Assets/_Project/World/Terrain/Presets/LowPoly_Dusk.asset";

        private const float TileSize = 200f;
        private const int Resolution = 65;
        private const float TerrainHeight = 250f;
        private const int BaseMapResolution = 64;
        private const int AlphamapResolution = 128;
        private const int DetailResolution = 128;
        private const int DetailResolutionPerPatch = 16;

        private const float RoadWidth = 9f;
        private const float RoadLift = 0.05f;
        private const float KnotStep = 20f;

        [MenuItem("Tools/RoadTripping/World/Build Sector 1")]
        private static void BuildSector1() => Build(new Sector01Plan());

        [MenuItem("Tools/RoadTripping/World/Build Sector 1 From Heightmaps")]
        private static void BuildSector1FromHeightmaps() => Build(new HeightmapSectorPlan(1));

        private const string TriggerPath = "Temp/RoadTripping_BuildSector.txt";

        [InitializeOnLoadMethod]
        private static void RunPendingBuild()
        {
            if (!File.Exists(TriggerPath))
                return;
            string text = File.ReadAllText(TriggerPath).Trim();
            File.Delete(TriggerPath);
            if (int.TryParse(text, out int sector))
                EditorApplication.delayCall += () => Build(new HeightmapSectorPlan(sector));
        }

        private static void Build(ISectorPlan plan)
        {
            RestoreLegacyTerrainMap();
            if (!OpenWorldScene())
                return;

            GameObject world = GameObject.Find("World") ?? new GameObject("World");
            string sectorName = $"Sector_{plan.Index:00}";
            Transform oldSector = world.transform.Find(sectorName);
            if (oldSector != null)
                Object.DestroyImmediate(oldSector.gameObject);

            var sector = new GameObject(sectorName).transform;
            sector.SetParent(world.transform, false);
            BuildTerrain(plan, sector);
            BuildRoad(plan, sector);
            PaintTerrain();

            Terrain.SetConnectivityDirty();
            Scene scene = world.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeGameObject = sector.gameObject;
            SceneView.lastActiveSceneView?.FrameSelected();
            Debug.Log($"[WorldGen] {sectorName} built into {ScenePath}");
        }

        private static bool OpenWorldScene()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.path == ScenePath)
                return true;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return false;
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return true;
            }
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            return true;
        }

        private static void BuildTerrain(ISectorPlan plan, Transform sector)
        {
            string folder = $"{DataFolder}/Sector{plan.Index:00}";
            EnsureFolder(folder);
            foreach (string old in AssetDatabase.FindAssets("t:TerrainData", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).ToArray())
                AssetDatabase.DeleteAsset(old);

            var tilesRoot = new GameObject("Terrain").transform;
            tilesRoot.SetParent(sector, false);
            var tiles = plan.Tiles(TileSize).OrderBy(t => t.y).ThenBy(t => t.x).ToList();
            try
            {
                for (int n = 0; n < tiles.Count; n++)
                {
                    Vector2Int t = tiles[n];
                    string name = $"tile_x{t.x:+000;-000}_z{t.y:+000;-000}";
                    if (EditorUtility.DisplayCancelableProgressBar("World generation", name, n / (float)tiles.Count))
                        break;

                    float ox = t.x * TileSize, oz = t.y * TileSize;
                    var heights = new float[Resolution, Resolution];
                    for (int zi = 0; zi < Resolution; zi++)
                    for (int xi = 0; xi < Resolution; xi++)
                    {
                        float x = ox + xi / (float)(Resolution - 1) * TileSize;
                        float z = oz + zi / (float)(Resolution - 1) * TileSize;
                        heights[zi, xi] = Mathf.Clamp01(plan.Height(x, z) / TerrainHeight);
                    }

                    var data = new TerrainData { heightmapResolution = Resolution };
                    data.size = new Vector3(TileSize, TerrainHeight, TileSize);
                    data.baseMapResolution = BaseMapResolution;
                    data.alphamapResolution = AlphamapResolution;
                    data.SetDetailResolution(DetailResolution, DetailResolutionPerPatch);
                    data.SetHeights(0, 0, heights);

                    int hr = data.holesResolution;
                    var solid = new bool[hr, hr];
                    bool anyHole = false;
                    for (int zi = 0; zi < hr; zi++)
                    for (int xi = 0; xi < hr; xi++)
                    {
                        float x = ox + (xi + 0.5f) / hr * TileSize;
                        float z = oz + (zi + 0.5f) / hr * TileSize;
                        solid[zi, xi] = plan.IsSolid(x, z);
                        anyHole |= !solid[zi, xi];
                    }
                    if (anyHole)
                        data.SetHoles(0, 0, solid);

                    AssetDatabase.CreateAsset(data, $"{folder}/{name}.asset");
                    GameObject go = Terrain.CreateTerrainGameObject(data);
                    go.name = name;
                    go.transform.SetParent(tilesRoot, false);
                    go.transform.position = new Vector3(ox, 0f, oz);
                    Terrain terrain = go.GetComponent<Terrain>();
                    terrain.drawInstanced = true;
                    terrain.allowAutoConnect = true;
                    terrain.groupingID = 0;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            AssetDatabase.SaveAssets();
        }

        private static void BuildRoad(ISectorPlan plan, Transform sector)
        {
            var go = new GameObject("Road");
            go.transform.SetParent(sector, false);
            var container = go.AddComponent<SplineContainer>();
            Spline spline = container.Spline;
            spline.Clear();
            foreach (Vector3 k in plan.Road.Knots(plan.RoadFromS, plan.RoadToS, KnotStep, RoadLift))
                spline.Add(new BezierKnot(new float3(k.x, k.y, k.z)), TangentMode.AutoSmooth);

            go.AddComponent<MeshFilter>();
            go.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(RoadMaterialPath);
            go.AddComponent<MeshCollider>();
            var extrude = go.AddComponent<SplineExtrude>();
            var so = new SerializedObject(extrude);
            so.FindProperty("m_Container").objectReferenceValue = container;
            so.FindProperty("m_Shape").managedReferenceValue = new Road();
            so.FindProperty("m_Radius").floatValue = RoadWidth;
            so.FindProperty("m_SegmentsPerUnit").floatValue = 0.5f;
            so.FindProperty("m_Capped").boolValue = false;
            so.FindProperty("m_UpdateColliders").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            extrude.Rebuild();
        }

        private static void PaintTerrain()
        {
            var preset = AssetDatabase.LoadAssetAtPath<TerrainPaintPreset>(PaintPresetPath);
            if (preset != null)
                TerrainAutoPainter.Apply(preset, new TerrainAutoPainter.Options { backup = false });
        }

        private static void RestoreLegacyTerrainMap()
        {
            if (!AssetDatabase.IsValidFolder(LegacyBackupFolder))
                return;
            foreach (string backupPath in AssetDatabase.FindAssets("t:TerrainData", new[] { LegacyBackupFolder }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var backup = AssetDatabase.LoadAssetAtPath<TerrainData>(backupPath);
                var original = AssetDatabase.LoadAssetAtPath<TerrainData>($"Assets/_Project/World/Terrain/Data/{Path.GetFileName(backupPath)}");
                if (backup == null || original == null)
                    continue;
                int res = backup.heightmapResolution;
                original.SetHeights(0, 0, backup.GetHeights(0, 0, res, res));
                int hr = backup.holesResolution;
                original.SetHoles(0, 0, backup.GetHoles(0, 0, hr, hr));
                EditorUtility.SetDirty(original);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.DeleteAsset(LegacyBackupFolder);

            GameObject legacy = GameObject.Find("Terrain_RoadTripping");
            Transform layout = legacy != null ? legacy.transform.Find("Sector_01/Layout") : null;
            if (layout != null)
                Object.DestroyImmediate(layout.gameObject);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
