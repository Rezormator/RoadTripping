using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RoadTripping.EditorTools.TerrainPainting
{
    public enum TerrainTargetMode
    {
        Scene,
        Selected,
        Group
    }

    public static class TerrainPaintTarget
    {
        public static List<Terrain> Collect(TerrainTargetMode mode, GameObject group)
        {
            IEnumerable<Terrain> source;
            switch (mode)
            {
                case TerrainTargetMode.Selected:
                    source = Selection.gameObjects.SelectMany(g => g.GetComponentsInChildren<Terrain>());
                    break;
                case TerrainTargetMode.Group:
                    source = group != null ? group.GetComponentsInChildren<Terrain>() : Enumerable.Empty<Terrain>();
                    break;
                default:
                    source = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Exclude);
                    break;
            }
            return source.Where(t => t != null && t.terrainData != null).Distinct().ToList();
        }
    }
}
