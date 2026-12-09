using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RoadTripping.EditorTools.TerrainScatter
{
    // Builds the default preset from the project's environment prefabs and the Terrain Auto Paint layers.
    public static class TerrainScatterDefaults
    {
        public const string PresetFolder = "Assets/Global/Editor/Presets";
        private const string DefaultName = "Scatter_LowPoly_Forest";

        private const string TreesFolder = "Assets/Global/Prefabs/Trees";
        private const string GrassFolder = "Assets/Global/Prefabs/Grass";
        private const string RocksFolder = "Assets/Global/Prefabs/Rocks";

        public static TerrainScatterPreset EnsureDefault()
        {
            string path = PresetFolder + "/" + DefaultName + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<TerrainScatterPreset>(path);
            if (existing != null)
                return existing;

            Directory.CreateDirectory(PresetFolder);
            TerrainScatterPreset preset = Create();
            AssetDatabase.CreateAsset(preset, path);
            AssetDatabase.SaveAssets();
            return preset;
        }

        public static TerrainScatterPreset Create()
        {
            var p = ScriptableObject.CreateInstance<TerrainScatterPreset>();
            p.description = "Low-poly conifer forest: trees on grass in clumps, grass tufts on grass, rocks on dirt and rock slopes. " +
                            "Keeps clear of the road.";

            p.trees = new TreeRules
            {
                items = Items(TreesFolder),
                density = 0.4f,
                scale = new Vector2(0.8f, 1.3f),
                allowedLayers = Layers("TL_GrassMain", "TL_GrassLight", "TL_GrassDark", "TL_Needles"),
                minLayerWeight = 0.5f,
                maxSlope = 32f,
                roadClearance = 6f,
                clumpScale = 40f,
                clumping = 0.6f,
                minSpacing = 4f,
                rotationRange = 360f
            };
            p.grass = new DetailRules
            {
                items = Items(GrassFolder),
                density = 60f,
                scale = new Vector2(0.7f, 1.3f),
                textureMode = GrassTextureMode.Billboard,
                allowedLayers = Layers("TL_GrassMain", "TL_GrassLight", "TL_GrassDark"),
                minLayerWeight = 0.5f,
                maxSlope = 40f,
                roadClearance = 1f,
                clumpScale = 15f,
                clumping = 0.4f,
                alignToSlope = 1f,
                positionJitter = 1f
            };
            p.rocks = new DetailRules
            {
                items = Items(RocksFolder),
                density = 1f,
                scale = new Vector2(0.5f, 1.5f),
                allowedLayers = Layers("TL_Dirt", "TL_Rock"),
                minLayerWeight = 0.3f,
                maxSlope = 60f,
                roadClearance = 2f,
                clumpScale = 20f,
                clumping = 0.5f,
                alignToSlope = 1f,
                positionJitter = 1f
            };
            return p;
        }

        private static List<ScatterItem> Items(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder))
                return new List<ScatterItem>();
            return AssetDatabase.FindAssets("t:Prefab", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetDirectoryName(p).Replace('\\', '/') == folder) // direct children only
                .OrderBy(p => p)
                .Select(p => new ScatterItem { prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p), weight = 1f })
                .Where(it => it.prefab != null)
                .ToList();
        }

        private static List<ScatterItem> TextureItems(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder))
                return new List<ScatterItem>();
            return AssetDatabase.FindAssets("t:Texture2D", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p)
                .Select(p => new ScatterItem { texture = AssetDatabase.LoadAssetAtPath<Texture2D>(p), weight = 1f })
                .Where(it => it.texture != null)
                .ToList();
        }

        private static List<TerrainLayer> Layers(params string[] names)
        {
            var result = new List<TerrainLayer>();
            foreach (string name in names)
            {
                TerrainLayer layer = AssetDatabase.FindAssets(name + " t:TerrainLayer")
                    .Select(g => AssetDatabase.LoadAssetAtPath<TerrainLayer>(AssetDatabase.GUIDToAssetPath(g)))
                    .FirstOrDefault(l => l != null && l.name == name);
                if (layer != null)
                    result.Add(layer);
            }
            return result;
        }
    }
}
