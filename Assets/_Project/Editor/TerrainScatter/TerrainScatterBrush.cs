using System.Collections.Generic;
using System.Linq;
using RoadTripping.EditorTools.TerrainPainting;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace RoadTripping.EditorTools.TerrainScatter
{
    public static class TerrainScatterBrush
    {
        public sealed class Stroke
        {
            internal readonly HashSet<TerrainData> Undone = new HashSet<TerrainData>();
            internal readonly Dictionary<TerrainData, State> States = new Dictionary<TerrainData, State>();
            internal readonly Random Rng = new Random();
            internal RoadField Road;
        }

        internal sealed class State
        {
            public TerrainScatterer.TerrainContext Context;
            public int[] Prototypes;
            public float[] Weights;
        }

        public static Stroke Begin(TerrainScatterPreset preset, ScatterKind kind)
        {
            ScatterRules rules = preset.Get(kind);
            float reach = rules.roadClearance + 25f;
            if (preset.nearRoadOnly)
                reach = Mathf.Max(reach, preset.maxRoadDistance + 5f);
            return new Stroke
            {
                Road = RoadField.FromOpenScenes(reach, TerrainScatterer.FallbackRoadHalfWidth, TerrainScatterer.RoadSampleStep)
            };
        }

        public static void Add(Stroke stroke, Vector3 center, float radius, float strength, TerrainScatterPreset preset,
            ScatterKind kind, IEnumerable<Terrain> terrains)
        {
            ScatterRules rules = preset.Get(kind);
            var limit = new TerrainScatterer.RoadLimit(preset);
            int noiseSeed = preset.seed + (int)kind * 31;
            foreach (Terrain terrain in terrains)
            {
                TerrainData data = terrain.terrainData;
                Vector3 pos = terrain.GetPosition();
                Vector3 size = data.size;
                if (center.x + radius < pos.x || center.x - radius > pos.x + size.x ||
                    center.z + radius < pos.z || center.z - radius > pos.z + size.z)
                    continue;

                if (stroke.Undone.Add(data))
                    Undo.RegisterCompleteObjectUndo(data, "Paint Scatter");
                if (!stroke.States.TryGetValue(data, out State state))
                {
                    state = kind == ScatterKind.Trees ? TreeState(terrain, rules) : DetailState(terrain, (DetailRules)rules);
                    stroke.States[data] = state;
                }
                if (state == null)
                    continue;

                bool changed = kind == ScatterKind.Trees
                    ? AddTrees(state, center, radius, strength, (TreeRules)rules, stroke, limit, noiseSeed)
                    : AddDetails(state, center, radius, strength, rules, stroke, limit, noiseSeed);
                if (changed)
                {
                    terrain.Flush();
                    EditorUtility.SetDirty(data);
                }
            }
        }

        private static State TreeState(Terrain terrain, ScatterRules rules)
        {
            List<ScatterItem> items = TerrainScatterer.ValidItems(rules).Where(it => it.prefab != null).ToList();
            if (items.Count == 0)
                return null;
            TerrainData data = terrain.terrainData;
            var prototypes = data.treePrototypes.ToList();
            var indices = new int[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                int index = prototypes.FindIndex(p => p.prefab == items[i].prefab);
                if (index < 0)
                {
                    prototypes.Add(new TreePrototype { prefab = items[i].prefab });
                    index = prototypes.Count - 1;
                }
                indices[i] = index;
            }
            if (prototypes.Count != data.treePrototypes.Length)
                data.treePrototypes = prototypes.ToArray();
            return new State
            {
                Context = new TerrainScatterer.TerrainContext(terrain),
                Prototypes = indices,
                Weights = items.Select(it => it.weight).ToArray()
            };
        }

        private static State DetailState(Terrain terrain, DetailRules rules)
        {
            List<ScatterItem> items = TerrainScatterer.ValidItems(rules);
            TerrainData data = terrain.terrainData;
            var prototypes = data.detailPrototypes.ToList();
            int oldCount = prototypes.Count;
            var indices = new List<int>();
            var weights = new List<float>();
            foreach (ScatterItem it in items)
            {
                DetailPrototype wanted = it.prefab != null ? TerrainScatterer.MeshPrototype(it, rules) : TerrainScatterer.TexturePrototype(it, rules);
                if (wanted == null || !wanted.Validate(out _))
                    continue;
                int index = prototypes.FindIndex(p => wanted.usePrototypeMesh
                    ? p.usePrototypeMesh && p.prototype == wanted.prototype
                    : !p.usePrototypeMesh && p.prototypeTexture == wanted.prototypeTexture);
                if (index < 0)
                {
                    prototypes.Add(wanted);
                    index = prototypes.Count - 1;
                }
                indices.Add(index);
                weights.Add(it.weight);
            }
            if (indices.Count == 0)
                return null;

            TerrainScatterer.EnsureDetailResolution(data);
            if (prototypes.Count != oldCount)
            {
                int res = data.detailResolution;
                var layers = new List<int[,]>();
                for (int i = 0; i < oldCount; i++)
                    layers.Add(data.GetDetailLayer(0, 0, res, res, i));
                data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
                data.detailPrototypes = prototypes.ToArray();
                for (int i = 0; i < layers.Count; i++)
                    data.SetDetailLayer(0, 0, i, layers[i]);
                data.RefreshPrototypes();
            }
            return new State
            {
                Context = new TerrainScatterer.TerrainContext(terrain),
                Prototypes = indices.ToArray(),
                Weights = weights.ToArray()
            };
        }

        private static bool AddTrees(State state, Vector3 center, float radius, float strength, TreeRules rules,
            Stroke stroke, TerrainScatterer.RoadLimit limit, int noiseSeed)
        {
            TerrainScatterer.TerrainContext ctx = state.Context;
            TerrainData data = ctx.Data;
            float spacing = Mathf.Max(0.01f, rules.minSpacing);
            var grid = new Dictionary<long, List<Vector2>>();
            TreeInstance[] existing = data.treeInstances;
            float reach = radius + spacing;
            foreach (TreeInstance t in existing)
            {
                Vector2 w = ctx.World(t.position.x, t.position.z);
                if ((w - new Vector2(center.x, center.z)).sqrMagnitude <= reach * reach)
                    TerrainScatterer.AddToGrid(grid, w, spacing);
            }

            Random rng = stroke.Rng;
            int attempts = Mathf.CeilToInt(rules.density / 100f * Mathf.PI * radius * radius * strength * 3f);
            int target = Mathf.CeilToInt(rules.density / 100f * Mathf.PI * radius * radius * strength);
            var added = new List<TreeInstance>();
            for (int a = 0; a < attempts && added.Count < target; a++)
            {
                double ang = rng.NextDouble() * Mathf.PI * 2, dist = System.Math.Sqrt(rng.NextDouble()) * radius;
                var world = new Vector3(center.x + (float)(System.Math.Cos(ang) * dist), 0f, center.z + (float)(System.Math.Sin(ang) * dist));
                Vector2 uv = ctx.Local(world);
                if (uv.x < 0f || uv.x > 1f || uv.y < 0f || uv.y > 1f)
                    continue;
                float chance = ctx.Suitability(rules, stroke.Road, limit, uv.x, uv.y, noiseSeed);
                if (chance <= 0f || rng.NextDouble() > chance)
                    continue;
                Vector2 p = new Vector2(world.x, world.z);
                if (TerrainScatterer.TooClose(grid, p, spacing))
                    continue;
                TerrainScatterer.AddToGrid(grid, p, spacing);
                float s = Mathf.Lerp(rules.scale.x, rules.scale.y, (float)rng.NextDouble());
                added.Add(new TreeInstance
                {
                    position = new Vector3(uv.x, data.GetInterpolatedHeight(uv.x, uv.y) / ctx.Size.y, uv.y),
                    prototypeIndex = state.Prototypes[TerrainScatterer.Pick(state.Weights, rng)],
                    widthScale = s,
                    heightScale = s,
                    rotation = (float)rng.NextDouble() * rules.rotationRange * Mathf.Deg2Rad,
                    color = Color.white,
                    lightmapColor = Color.white
                });
            }
            if (added.Count == 0)
                return false;
            data.SetTreeInstances(existing.Concat(added).ToArray(), true);
            return true;
        }

        private static bool AddDetails(State state, Vector3 center, float radius, float strength, ScatterRules rules,
            Stroke stroke, TerrainScatterer.RoadLimit limit, int noiseSeed)
        {
            TerrainScatterer.TerrainContext ctx = state.Context;
            TerrainData data = ctx.Data;
            int res = data.detailResolution;
            float cellX = ctx.Size.x / res, cellZ = ctx.Size.z / res;
            Vector2 c = ctx.Local(center);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(c.x * res - radius / cellX), 0, res - 1);
            int x1 = Mathf.Clamp(Mathf.FloorToInt(c.x * res + radius / cellX), 0, res - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt(c.y * res - radius / cellZ), 0, res - 1);
            int z1 = Mathf.Clamp(Mathf.FloorToInt(c.y * res + radius / cellZ), 0, res - 1);
            int w = x1 - x0 + 1, h = z1 - z0 + 1;
            float perCell = rules.density / 100f * cellX * cellZ * strength;
            float r2 = radius * radius;
            Random rng = stroke.Rng;

            var layers = state.Prototypes.Select(i => data.GetDetailLayer(x0, z0, w, h, i)).ToArray();
            var fresh = new int[layers.Length];
            bool changed = false;
            for (int z = 0; z < h; z++)
            for (int x = 0; x < w; x++)
            {
                float u = (x0 + x + 0.5f) / res, v = (z0 + z + 0.5f) / res;
                Vector2 wp = ctx.World(u, v);
                float dx = wp.x - center.x, dz = wp.y - center.z;
                if (dx * dx + dz * dz > r2)
                    continue;
                float expected = perCell * ctx.Suitability(rules, stroke.Road, limit, u, v, noiseSeed);
                if (expected <= 0f)
                    continue;
                int n = Mathf.FloorToInt(expected);
                if (rng.NextDouble() < expected - n)
                    n++;
                if (n == 0)
                    continue;
                System.Array.Clear(fresh, 0, fresh.Length);
                for (int k = 0; k < n; k++)
                    fresh[TerrainScatterer.Pick(state.Weights, rng)]++;
                for (int i = 0; i < layers.Length; i++)
                {
                    if (fresh[i] <= layers[i][z, x])
                        continue;
                    layers[i][z, x] = fresh[i];
                    changed = true;
                }
            }
            if (!changed)
                return false;
            for (int i = 0; i < layers.Length; i++)
                data.SetDetailLayer(x0, z0, state.Prototypes[i], layers[i]);
            return true;
        }
    }
}
