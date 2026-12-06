using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using RoadTripping.EditorTools.TerrainPainting;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Random = System.Random;

namespace RoadTripping.EditorTools.TerrainScatter
{
    // Places trees (terrain trees) and grass / rocks (terrain detail meshes) from a preset.
    // Trees can turn and scale but stay upright; details follow the slope and Unity turns them randomly.
    public static class TerrainScatterer
    {
        internal const float FallbackRoadHalfWidth = 4f;
        internal const float RoadSampleStep = 2f;
        // Clean copies of prefabs that cannot be used as detail meshes as they are (LODGroup, mesh on a child).
        private const string DetailMeshFolder = "Assets/_Project/World/Terrain/DetailMeshes";

        public static void Scatter(TerrainScatterPreset preset, IList<ScatterKind> kinds, List<Terrain> terrains)
        {
            if (terrains.Count == 0)
            {
                EditorUtility.DisplayDialog("Terrain Scatter", "No terrains in the target.", "OK");
                return;
            }

            var timer = Stopwatch.StartNew();
            var placed = new Dictionary<ScatterKind, int>();
            try
            {
                EditorUtility.DisplayProgressBar("Terrain Scatter", "Collecting the road", 0f);
                float reach = kinds.Select(k => preset.Get(k).roadClearance).DefaultIfEmpty(0f).Max() + 25f;
                if (preset.nearRoadOnly)
                    reach = Mathf.Max(reach, preset.maxRoadDistance + 5f);
                RoadField road = RoadField.FromOpenScenes(reach, FallbackRoadHalfWidth, RoadSampleStep);
                if (preset.nearRoadOnly && road.SegmentCount == 0)
                {
                    EditorUtility.DisplayDialog("Terrain Scatter",
                        "'Near road only' is on, but no road was found in the open scenes " +
                        "(a SplineExtrude, or a SplineContainer with 'Road' in its name).", "OK");
                    return;
                }
                var limit = new RoadLimit(preset);
                EnableInstancing(preset, kinds);

                for (int i = 0; i < terrains.Count; i++)
                {
                    Terrain terrain = terrains[i];
                    EditorUtility.DisplayProgressBar("Terrain Scatter",
                        $"{terrain.name} ({i + 1}/{terrains.Count})", (float)i / terrains.Count);
                    Undo.RegisterCompleteObjectUndo(terrain.terrainData, "Terrain Scatter");
                    var ctx = new TerrainContext(terrain);

                    foreach (ScatterKind kind in kinds)
                    {
                        ScatterRules rules = preset.Get(kind);
                        // Random placement differs per terrain; the clump noise is shared so clumps
                        // continue across terrain borders.
                        int seed = preset.seed + (int)kind * 7919 + i * 104729;
                        int noiseSeed = preset.seed + (int)kind * 31;
                        int count = kind == ScatterKind.Trees
                            ? ScatterTrees(ctx, preset.trees, road, limit, seed, noiseSeed)
                            : ScatterDetails(ctx, (DetailRules)rules, road, limit, seed, noiseSeed);
                        placed[kind] = placed.TryGetValue(kind, out int c) ? c + count : count;
                    }

                    terrain.Flush();
                    EditorUtility.SetDirty(terrain.terrainData);
                }

                AssetDatabase.SaveAssets();
                Debug.Log($"[TerrainScatter] '{preset.name}' on {terrains.Count} terrain(s) in {timer.Elapsed.TotalSeconds:F1}s: " +
                          string.Join(", ", placed.Select(p => $"{p.Key} {p.Value}")) +
                          $". Road: {road.SegmentCount} segments.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        public static void Clear(TerrainScatterPreset preset, ScatterKind kind, List<Terrain> terrains)
        {
            foreach (Terrain terrain in terrains)
            {
                TerrainData data = terrain.terrainData;
                Undo.RegisterCompleteObjectUndo(data, "Terrain Scatter Clear");
                if (kind == ScatterKind.Trees)
                    data.SetTreeInstances(new TreeInstance[0], false);
                else
                    ReplaceDetailGroup(data, GroupObjects(preset.Get(kind)), new List<DetailPrototype>(), new List<int[,]>());
                terrain.Flush();
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[TerrainScatter] Cleared {kind} on {terrains.Count} terrain(s).");
        }

        public static int Count(TerrainScatterPreset preset, ScatterKind kind, List<Terrain> terrains)
        {
            if (kind == ScatterKind.Trees)
                return terrains.Sum(t => t.terrainData.treeInstanceCount);
            DetailGroup group = GroupObjects(preset.Get(kind));
            int total = 0;
            foreach (Terrain terrain in terrains)
            {
                TerrainData data = terrain.terrainData;
                DetailPrototype[] prototypes = data.detailPrototypes;
                int res = data.detailResolution;
                for (int i = 0; i < prototypes.Length; i++)
                {
                    if (!group.Contains(prototypes[i]))
                        continue;
                    foreach (int n in data.GetDetailLayer(0, 0, res, res, i))
                        total += n;
                }
            }
            return total;
        }

        // ------------------------------------------------------------ trees

        private static int ScatterTrees(TerrainContext ctx, TreeRules rules, RoadField road, RoadLimit limit, int seed, int noiseSeed)
        {
            TerrainData data = ctx.Data;
            List<ScatterItem> items = ValidItems(rules).Where(it => it.prefab != null).ToList();
            if (!rules.enabled || items.Count == 0)
            {
                data.SetTreeInstances(new TreeInstance[0], false);
                return 0;
            }

            data.treePrototypes = items.Select(it => new TreePrototype { prefab = it.prefab }).ToArray();
            float[] weights = items.Select(it => it.weight).ToArray();

            var rng = new Random(seed);
            float area = ctx.Size.x * ctx.Size.z;
            int target = Mathf.RoundToInt(rules.density / 100f * area);
            int attempts = target * 4;
            float spacing = Mathf.Max(0.01f, rules.minSpacing);
            var grid = new Dictionary<long, List<Vector2>>();
            var trees = new List<TreeInstance>(target);

            for (int a = 0; a < attempts && trees.Count < target; a++)
            {
                float u = (float)rng.NextDouble(), v = (float)rng.NextDouble();
                float chance = ctx.Suitability(rules, road, limit, u, v, noiseSeed);
                if (chance <= 0f || rng.NextDouble() > chance)
                    continue;

                Vector2 world = ctx.World(u, v);
                if (TooClose(grid, world, spacing))
                    continue;
                AddToGrid(grid, world, spacing);

                float s = Mathf.Lerp(rules.scale.x, rules.scale.y, (float)rng.NextDouble());
                trees.Add(new TreeInstance
                {
                    position = new Vector3(u, data.GetInterpolatedHeight(u, v) / ctx.Size.y, v),
                    prototypeIndex = Pick(weights, rng),
                    widthScale = s,
                    heightScale = s,
                    rotation = (float)rng.NextDouble() * rules.rotationRange * Mathf.Deg2Rad,
                    color = Color.white,
                    lightmapColor = Color.white
                });
            }

            data.SetTreeInstances(trees.ToArray(), true);
            return trees.Count;
        }

        internal static bool TooClose(Dictionary<long, List<Vector2>> grid, Vector2 p, float spacing)
        {
            int cx = Mathf.FloorToInt(p.x / spacing), cz = Mathf.FloorToInt(p.y / spacing);
            float sq = spacing * spacing;
            for (int x = cx - 1; x <= cx + 1; x++)
            for (int z = cz - 1; z <= cz + 1; z++)
            {
                if (!grid.TryGetValue(Key(x, z), out List<Vector2> list))
                    continue;
                foreach (Vector2 q in list)
                    if ((q - p).sqrMagnitude < sq)
                        return true;
            }
            return false;
        }

        internal static void AddToGrid(Dictionary<long, List<Vector2>> grid, Vector2 p, float spacing)
        {
            long key = Key(Mathf.FloorToInt(p.x / spacing), Mathf.FloorToInt(p.y / spacing));
            if (!grid.TryGetValue(key, out List<Vector2> list))
                grid[key] = list = new List<Vector2>();
            list.Add(p);
        }

        private static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

        // ------------------------------------------------------------ grass and rocks

        private static int ScatterDetails(TerrainContext ctx, DetailRules rules, RoadField road, RoadLimit limit, int seed, int noiseSeed)
        {
            TerrainData data = ctx.Data;
            List<ScatterItem> items = ValidItems(rules);
            var prototypes = new List<DetailPrototype>();
            var layers = new List<int[,]>();
            int total = 0;

            if (rules.enabled && items.Count > 0)
            {
                EnsureDetailResolution(data);
                data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
                int res = data.detailResolution;
                var usable = new List<ScatterItem>();
                foreach (ScatterItem it in items)
                {
                    DetailPrototype prototype = it.prefab != null ? MeshPrototype(it, rules) : TexturePrototype(it, rules);
                    if (prototype == null)
                        continue;
                    if (!prototype.Validate(out string error))
                    {
                        Warn($"'{ItemName(it)}' cannot be a terrain detail: {error}");
                        continue;
                    }
                    prototypes.Add(prototype);
                    layers.Add(new int[res, res]);
                    usable.Add(it);
                }

                float[] weights = usable.Select(it => it.weight).ToArray();
                if (weights.Length == 0)
                {
                    ReplaceDetailGroup(data, GroupObjects(rules), prototypes, layers);
                    return 0;
                }
                var rng = new Random(seed);
                float cellArea = ctx.Size.x / res * (ctx.Size.z / res);
                float perCell = rules.density / 100f * cellArea;

                for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                {
                    float u = (x + 0.5f) / res, v = (z + 0.5f) / res;
                    float expected = perCell * ctx.Suitability(rules, road, limit, u, v, noiseSeed);
                    if (expected <= 0f)
                        continue;
                    int n = Mathf.FloorToInt(expected);
                    if (rng.NextDouble() < expected - n)
                        n++;
                    for (int k = 0; k < n; k++)
                        layers[Pick(weights, rng)][z, x]++;
                    total += n;
                }
            }

            ReplaceDetailGroup(data, GroupObjects(rules), prototypes, layers);
            return total;
        }

        internal static void EnsureDetailResolution(TerrainData data)
        {
            if (data.detailResolution > 0)
                return;

            int resolution = Mathf.Clamp(Mathf.ClosestPowerOfTwo(Mathf.RoundToInt(data.size.x * 1.28f)), 32, 1024);
            data.SetDetailResolution(resolution, 16);
            Warn($"'{data.name}' had no detail resolution, set it to {resolution}.");
        }

        internal static DetailPrototype MeshPrototype(ScatterItem it, DetailRules rules)
        {
            GameObject mesh = DetailPrefab(it.prefab);
            if (mesh == null)
                return null;
            return new DetailPrototype
            {
                prototype = mesh,
                usePrototypeMesh = true,
                renderMode = DetailRenderMode.VertexLit,
                useInstancing = true,
                minWidth = rules.scale.x,
                maxWidth = rules.scale.y,
                minHeight = rules.scale.x,
                maxHeight = rules.scale.y,
                noiseSpread = 0.5f,
                alignToGround = rules.alignToSlope,
                positionJitter = rules.positionJitter,
                useDensityScaling = false,
                healthyColor = Color.white,
                dryColor = Color.white
            };
        }

        // Texture grass: a flat card per instance, a few triangles instead of a whole mesh.
        internal static DetailPrototype TexturePrototype(ScatterItem it, DetailRules rules)
        {
            float aspect = it.texture.height > 0 ? (float)it.texture.width / it.texture.height : 1f;
            return new DetailPrototype
            {
                prototypeTexture = it.texture,
                usePrototypeMesh = false,
                renderMode = rules.textureMode == GrassTextureMode.Billboard
                    ? DetailRenderMode.GrassBillboard
                    : DetailRenderMode.Grass,
                useInstancing = false,
                minWidth = rules.scale.x * aspect,
                maxWidth = rules.scale.y * aspect,
                minHeight = rules.scale.x,
                maxHeight = rules.scale.y,
                noiseSpread = 0.3f,
                alignToGround = rules.alignToSlope,
                positionJitter = rules.positionJitter,
                useDensityScaling = false,
                healthyColor = Color.white,
                dryColor = rules.dryTint
            };
        }

        private static string ItemName(ScatterItem it) => it.prefab != null ? it.prefab.name : it.texture.name;

        // The prefab itself when it is a plain mesh; otherwise a cached copy with only the mesh and materials.
        private static GameObject DetailPrefab(GameObject prefab)
        {
            var rootFilter = prefab.GetComponent<MeshFilter>();
            bool plain = rootFilter != null && rootFilter.sharedMesh != null && prefab.GetComponent<MeshRenderer>() != null &&
                         prefab.GetComponent<LODGroup>() == null && prefab.GetComponentsInChildren<MeshFilter>(true).Length == 1;
            if (plain)
                return prefab;

            MeshFilter filter = prefab.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.sharedMesh != null);
            MeshRenderer renderer = filter != null ? filter.GetComponent<MeshRenderer>() : null;
            if (renderer == null)
            {
                Warn($"'{prefab.name}' has no mesh with a MeshRenderer, skipped.");
                return null;
            }

            string path = DetailMeshFolder + "/" + prefab.name + "_Detail.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
            {
                var f = existing.GetComponent<MeshFilter>();
                var r = existing.GetComponent<MeshRenderer>();
                if (f != null && r != null && f.sharedMesh == filter.sharedMesh &&
                    r.sharedMaterials.SequenceEqual(renderer.sharedMaterials))
                    return existing;
            }

            if (!AssetDatabase.IsValidFolder(DetailMeshFolder))
                AssetDatabase.CreateFolder("Assets/_Project/World/Terrain", "DetailMeshes");
            var go = new GameObject(prefab.name + "_Detail");
            go.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return saved;
        }

        // Everything a group may have put on the terrain: its prefabs, textures, their detail copies,
        // and other assets of the same family folder (Grass/Prefabs and Grass/Textures both count as Grass),
        // so switching a group from meshes to textures still clears the old ones.
        public sealed class DetailGroup
        {
            private readonly HashSet<Object> objects = new HashSet<Object>();
            private readonly List<string> folders = new List<string>();

            public DetailGroup(ScatterRules rules)
            {
                foreach (ScatterItem it in rules.items)
                {
                    if (it == null)
                        continue;
                    if (it.prefab != null)
                    {
                        Add(it.prefab);
                        var copy = AssetDatabase.LoadAssetAtPath<GameObject>(DetailMeshFolder + "/" + it.prefab.name + "_Detail.prefab");
                        if (copy != null)
                            objects.Add(copy);
                    }
                    if (it.texture != null)
                        Add(it.texture);
                }
            }

            private void Add(Object asset)
            {
                objects.Add(asset);
                string path = AssetDatabase.GetAssetPath(asset);
                string family = System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(path) ?? "");
                if (string.IsNullOrEmpty(family))
                    return;
                family = family.Replace('\\', '/') + "/";
                if (family.Length > "Assets/".Length && !folders.Contains(family))
                    folders.Add(family);
            }

            public bool Contains(DetailPrototype p)
            {
                Object asset = p.usePrototypeMesh ? (Object)p.prototype : p.prototypeTexture;
                if (asset == null)
                    return false;
                if (objects.Contains(asset))
                    return true;
                string path = AssetDatabase.GetAssetPath(asset);
                if (path.StartsWith(DetailMeshFolder + "/"))
                    path = MeshSourcePath(asset as GameObject) ?? path;
                return folders.Any(f => path.StartsWith(f, System.StringComparison.Ordinal));
            }

            private static string MeshSourcePath(GameObject copy)
            {
                var filter = copy != null ? copy.GetComponent<MeshFilter>() : null;
                return filter != null && filter.sharedMesh != null ? AssetDatabase.GetAssetPath(filter.sharedMesh) : null;
            }
        }

        public static DetailGroup GroupObjects(ScatterRules rules) => new DetailGroup(rules);

        private static readonly HashSet<string> warned = new HashSet<string>();

        internal static void Warn(string message)
        {
            if (warned.Add(message))
                Debug.LogWarning("[TerrainScatter] " + message);
        }

        // Swaps the detail prototypes that belong to one group (matched by prefab), keeping the others.
        private static void ReplaceDetailGroup(TerrainData data, DetailGroup group,
            List<DetailPrototype> newPrototypes, List<int[,]> newLayers)
        {
            int res = data.detailResolution;
            DetailPrototype[] old = data.detailPrototypes;
            var keptPrototypes = new List<DetailPrototype>();
            var keptLayers = new List<int[,]>();
            for (int i = 0; i < old.Length; i++)
            {
                if (group.Contains(old[i]))
                    continue;
                keptPrototypes.Add(old[i]);
                keptLayers.Add(data.GetDetailLayer(0, 0, res, res, i));
            }

            keptPrototypes.AddRange(newPrototypes);
            keptLayers.AddRange(newLayers);
            data.detailPrototypes = keptPrototypes.ToArray();
            for (int i = 0; i < keptLayers.Count; i++)
                data.SetDetailLayer(0, 0, i, keptLayers[i]);
            data.RefreshPrototypes();
        }

        // ------------------------------------------------------------ helpers

        internal static List<ScatterItem> ValidItems(ScatterRules rules) =>
            rules.items.Where(it => it != null && (it.prefab != null || it.texture != null) && it.weight > 0f).ToList();

        internal static int Pick(float[] weights, Random rng)
        {
            float sum = 0f;
            foreach (float w in weights)
                sum += w;
            float r = (float)rng.NextDouble() * sum;
            for (int i = 0; i < weights.Length; i++)
            {
                r -= weights[i];
                if (r <= 0f)
                    return i;
            }
            return weights.Length - 1;
        }

        // Detail meshes are drawn instanced, so their materials need GPU instancing.
        private static void EnableInstancing(TerrainScatterPreset preset, IEnumerable<ScatterKind> kinds)
        {
            var changed = new List<string>();
            foreach (ScatterKind kind in kinds)
            {
                if (kind == ScatterKind.Trees)
                    continue;
                foreach (ScatterItem it in ValidItems(preset.Get(kind)).Where(it => it.prefab != null))
                foreach (Renderer r in it.prefab.GetComponentsInChildren<Renderer>(true))
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null || m.enableInstancing)
                        continue;
                    m.enableInstancing = true;
                    EditorUtility.SetDirty(m);
                    changed.Add(m.name);
                }
            }
            if (changed.Count > 0)
                Debug.Log("[TerrainScatter] GPU instancing turned on for: " + string.Join(", ", changed.Distinct()));
        }

        // Per-terrain data read once: alphamaps, size, position.
        internal class TerrainContext
        {
            public readonly TerrainData Data;
            public readonly Vector3 Size;
            private readonly Vector3 pos;
            private readonly float[,,] alpha;
            private readonly int alphaRes;
            private readonly TerrainLayer[] layers;

            public TerrainContext(Terrain terrain)
            {
                Data = terrain.terrainData;
                Size = Data.size;
                pos = terrain.GetPosition();
                alphaRes = Data.alphamapResolution;
                layers = Data.terrainLayers;
                alpha = layers.Length > 0 ? Data.GetAlphamaps(0, 0, alphaRes, alphaRes) : null;
            }

            public Vector2 World(float u, float v) => new Vector2(pos.x + u * Size.x, pos.z + v * Size.z);

            public Vector2 Local(Vector3 world) => new Vector2((world.x - pos.x) / Size.x, (world.z - pos.z) / Size.z);

            private readonly Dictionary<ScatterRules, bool[]> masks = new Dictionary<ScatterRules, bool[]>();

            private bool[] AllowedMask(ScatterRules rules)
            {
                if (masks.TryGetValue(rules, out bool[] mask))
                    return mask;
                var names = new HashSet<string>(rules.allowedLayers.Where(a => a != null).Select(a => a.name));
                mask = layers.Select(l => l != null && names.Contains(l.name)).ToArray();
                masks[rules] = mask;
                return mask;
            }

            // 0..1: how likely an instance is at this spot under the rules.
            public float Suitability(ScatterRules rules, RoadField road, RoadLimit limit, float u, float v, int noiseSeed)
            {
                if (Data.GetSteepness(u, v) > rules.maxSlope)
                    return 0f;

                Vector2 w = World(u, v);
                float roadFactor = 1f;
                if (road.SegmentCount > 0 && (rules.roadClearance > 0f || limit.Enabled))
                {
                    float d = road.DistanceToEdge(w.x, w.y);
                    if (d < rules.roadClearance)
                        return 0f;
                    roadFactor = limit.Factor(d);
                    if (roadFactor <= 0f)
                        return 0f;
                }

                if (rules.allowedLayers.Count > 0)
                {
                    if (alpha == null)
                        return 0f;
                    int ax = Mathf.Clamp((int)(u * alphaRes), 0, alphaRes - 1);
                    int az = Mathf.Clamp((int)(v * alphaRes), 0, alphaRes - 1);
                    bool[] allowed = AllowedMask(rules);
                    float weight = 0f;
                    for (int l = 0; l < layers.Length; l++)
                        if (allowed[l])
                            weight += alpha[az, ax, l];
                    if (weight < rules.minLayerWeight)
                        return 0f;
                }

                if (rules.clumping <= 0f)
                    return roadFactor;
                float n = PaintNoise.Fbm(w.x / rules.clumpScale, w.y / rules.clumpScale, noiseSeed, 2);
                float t = Mathf.Clamp01((n - 0.4f) / 0.2f);
                return roadFactor * (1f - rules.clumping * (1f - t * t * (3f - 2f * t)));
            }
        }

        // "Near road only": full density close to the road, fading out over the last metres.
        internal readonly struct RoadLimit
        {
            public readonly bool Enabled;
            private readonly float max;
            private readonly float fade;

            public RoadLimit(TerrainScatterPreset preset)
            {
                Enabled = preset.nearRoadOnly;
                max = preset.maxRoadDistance;
                fade = Mathf.Clamp(preset.roadFade, 0f, preset.maxRoadDistance);
            }

            public float Factor(float distanceToEdge)
            {
                if (!Enabled)
                    return 1f;
                if (float.IsInfinity(distanceToEdge) || distanceToEdge >= max)
                    return 0f;
                if (fade <= 0f || distanceToEdge <= max - fade)
                    return 1f;
                float t = (max - distanceToEdge) / fade;
                return t * t * (3f - 2f * t);
            }
        }
    }
}
