using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RoadTripping.EditorTools.TerrainScatter
{
    // Removes scattered trees and detail meshes inside a circle on the terrains.
    public static class TerrainScatterEraser
    {
        public struct Groups
        {
            public bool trees, grass, rocks;
            public bool Any => trees || grass || rocks;
        }

        // Undo is registered once per terrain per stroke: pass the same set for the whole drag.
        public static void Erase(Vector3 center, float radius, TerrainScatterPreset preset, Groups groups,
            IEnumerable<Terrain> terrains, HashSet<TerrainData> registeredForUndo)
        {
            var detailGroups = new List<TerrainScatterer.DetailGroup>();
            if (groups.grass)
                detailGroups.Add(TerrainScatterer.GroupObjects(preset.grass));
            if (groups.rocks)
                detailGroups.Add(TerrainScatterer.GroupObjects(preset.rocks));

            float r2 = radius * radius;
            foreach (Terrain terrain in terrains)
            {
                TerrainData data = terrain.terrainData;
                Vector3 pos = terrain.GetPosition();
                Vector3 size = data.size;
                if (center.x + radius < pos.x || center.x - radius > pos.x + size.x ||
                    center.z + radius < pos.z || center.z - radius > pos.z + size.z)
                    continue;

                if (registeredForUndo.Add(data))
                    Undo.RegisterCompleteObjectUndo(data, "Erase Scatter");

                bool changed = false;
                if (groups.trees)
                    changed |= EraseTrees(data, pos, center, r2);
                if (detailGroups.Count > 0)
                    changed |= EraseDetails(data, pos, center, radius, detailGroups);

                if (changed)
                {
                    terrain.Flush();
                    EditorUtility.SetDirty(data);
                }
            }
        }

        private static bool EraseTrees(TerrainData data, Vector3 pos, Vector3 center, float r2)
        {
            TreeInstance[] trees = data.treeInstances;
            Vector3 size = data.size;
            TreeInstance[] kept = trees.Where(t =>
            {
                float dx = pos.x + t.position.x * size.x - center.x;
                float dz = pos.z + t.position.z * size.z - center.z;
                return dx * dx + dz * dz > r2;
            }).ToArray();
            if (kept.Length == trees.Length)
                return false;
            data.SetTreeInstances(kept, false);
            return true;
        }

        private static bool EraseDetails(TerrainData data, Vector3 pos, Vector3 center, float radius, List<TerrainScatterer.DetailGroup> detailGroups)
        {
            DetailPrototype[] prototypes = data.detailPrototypes;
            int res = data.detailResolution;
            Vector3 size = data.size;
            float cellX = size.x / res, cellZ = size.z / res;

            int x0 = Mathf.Clamp(Mathf.FloorToInt((center.x - radius - pos.x) / cellX), 0, res - 1);
            int x1 = Mathf.Clamp(Mathf.FloorToInt((center.x + radius - pos.x) / cellX), 0, res - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((center.z - radius - pos.z) / cellZ), 0, res - 1);
            int z1 = Mathf.Clamp(Mathf.FloorToInt((center.z + radius - pos.z) / cellZ), 0, res - 1);
            int w = x1 - x0 + 1, h = z1 - z0 + 1;
            float r2 = radius * radius;
            bool changed = false;

            for (int i = 0; i < prototypes.Length; i++)
            {
                if (!detailGroups.Any(g => g.Contains(prototypes[i])))
                    continue;
                int[,] layer = data.GetDetailLayer(x0, z0, w, h, i);
                bool layerChanged = false;
                for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    if (layer[z, x] == 0)
                        continue;
                    float dx = pos.x + (x0 + x + 0.5f) * cellX - center.x;
                    float dz = pos.z + (z0 + z + 0.5f) * cellZ - center.z;
                    if (dx * dx + dz * dz > r2)
                        continue;
                    layer[z, x] = 0;
                    layerChanged = true;
                }
                if (layerChanged)
                {
                    data.SetDetailLayer(x0, z0, i, layer);
                    changed = true;
                }
            }
            return changed;
        }

        // Nearest terrain hit under the mouse, using only terrain colliders.
        public static bool Raycast(Ray ray, IEnumerable<Terrain> terrains, out RaycastHit best)
        {
            best = default;
            float bestDistance = float.MaxValue;
            foreach (Terrain terrain in terrains)
            {
                var collider = terrain.GetComponent<TerrainCollider>();
                if (collider == null || !collider.enabled)
                    continue;
                if (collider.Raycast(ray, out RaycastHit hit, 100000f) && hit.distance < bestDistance)
                {
                    best = hit;
                    bestDistance = hit.distance;
                }
            }
            return bestDistance < float.MaxValue;
        }
    }
}
