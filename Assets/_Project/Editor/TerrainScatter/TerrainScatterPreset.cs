using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoadTripping.EditorTools.TerrainScatter
{
    public enum ScatterKind
    {
        Trees,
        Grass,
        Rocks
    }

    // Draws a Vector2 as a min/max slider, like the size range of the terrain brushes.
    public class MinMaxRangeAttribute : PropertyAttribute
    {
        public readonly float Min;
        public readonly float Max;

        public MinMaxRangeAttribute(float min, float max)
        {
            Min = min;
            Max = max;
        }
    }

    public enum GrassTextureMode
    {
        // Always turned to the camera.
        Billboard,
        // Flat quads turned randomly, like crossed cards.
        Quads
    }

    [Serializable]
    public class ScatterItem
    {
        public GameObject prefab;
        [Tooltip("Grass and rocks only: a texture drawn as a flat quad instead of a prefab mesh")]
        public Texture2D texture;
        [Tooltip("How often this prefab is picked compared to the others")]
        [Min(0f)] public float weight = 1f;
    }

    // Rules shared by trees, grass and rocks.
    [Serializable]
    public class ScatterRules
    {
        public bool enabled = true;
        public List<ScatterItem> items = new List<ScatterItem>();

        [Tooltip("Instances per 100 m² of suitable ground")]
        [Min(0f)] public float density = 1f;
        [Tooltip("Random size, min and max")]
        [MinMaxRange(0.1f, 3f)] public Vector2 scale = new Vector2(0.8f, 1.2f);

        [Header("Where")]
        [Tooltip("Only on these terrain layers. Empty = everywhere")]
        public List<TerrainLayer> allowedLayers = new List<TerrainLayer>();
        [Tooltip("How strongly an allowed layer must be painted at the spot")]
        [Range(0f, 1f)] public float minLayerWeight = 0.5f;
        [Tooltip("Steepest ground in degrees")]
        [Range(0f, 90f)] public float maxSlope = 35f;
        [Tooltip("Distance kept from the asphalt edge, metres")]
        [Min(0f)] public float roadClearance = 3f;

        [Header("Clumps")]
        [Tooltip("Size of clumps and clearings, metres")]
        [Min(1f)] public float clumpScale = 30f;
        [Tooltip("0 = even everywhere, 1 = only in clumps")]
        [Range(0f, 1f)] public float clumping = 0.5f;
    }

    [Serializable]
    public class TreeRules : ScatterRules
    {
        [Header("Trees")]
        [Tooltip("Smallest distance between two trees, metres")]
        [Min(0f)] public float minSpacing = 4f;
        [Tooltip("Random turn around the vertical axis, degrees")]
        [Range(0f, 360f)] public float rotationRange = 360f;
    }

    [Serializable]
    public class DetailRules : ScatterRules
    {
        [Header("Details")]
        [Tooltip("0 = stand upright, 1 = lie along the slope")]
        [Range(0f, 1f)] public float alignToSlope = 1f;
        [Tooltip("Random offset inside a detail cell, 0..1")]
        [Range(0f, 1f)] public float positionJitter = 1f;

        [Header("Texture items (scale = size in metres)")]
        public GrassTextureMode textureMode = GrassTextureMode.Billboard;
        [Tooltip("Colour of the 'dry' patches Unity mixes into texture grass")]
        public Color dryTint = new Color(0.86f, 0.86f, 0.7f);
    }

    [CreateAssetMenu(menuName = "RoadTripping/Terrain Scatter Preset", fileName = "TerrainScatterPreset")]
    public class TerrainScatterPreset : ScriptableObject
    {
        [TextArea(2, 4)] public string description;
        public int seed = 4321;

        [Header("Near the road only")]
        [Tooltip("Place nothing farther than Max Road Distance from the road edge")]
        public bool nearRoadOnly;
        [Tooltip("Metres from the asphalt edge")]
        [Min(1f)] public float maxRoadDistance = 80f;
        [Tooltip("Outer part of that distance where the density fades out, metres")]
        [Min(0f)] public float roadFade = 15f;

        public TreeRules trees = new TreeRules();
        public DetailRules grass = new DetailRules();
        public DetailRules rocks = new DetailRules();

        public ScatterRules Get(ScatterKind kind)
        {
            switch (kind)
            {
                case ScatterKind.Trees: return trees;
                case ScatterKind.Grass: return grass;
                default: return rocks;
            }
        }
    }
}
