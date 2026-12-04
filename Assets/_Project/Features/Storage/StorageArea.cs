using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class StorageArea : MonoBehaviour
{
    public const float TileSize = 0.1f;
    private const float Gap = 0.008f;
    private const float Lift = 0.002f;
    private const float SampleLift = 0.005f;
    private const float SampleInset = 0.01f;
    private const float HitTolerance = 0.02f;
    private const float HeightTolerance = 0.001f;
    private const float MinUpDot = 0.7f;
    private const float MinAlpha = 0.005f;

    public static readonly List<StorageArea> All = new();

    [SerializeField] private Vector2Int tiles = new(15, 5);
    [SerializeField] private float height = 1f;

    private readonly List<Vector3> _vertices = new();
    private readonly List<Color> _colors = new();
    private List<StorableItem>[,] _stacks;
    private float[,] _ceilings;
    private Color[,] _shown;
    private Mesh _mesh;

    public Collider[] HostColliders { get; private set; } = Array.Empty<Collider>();

    public bool IsEmpty
    {
        get
        {
            foreach (List<StorableItem> stack in _stacks)
                if (stack.Count > 0)
                    return false;

            return true;
        }
    }

    private void Awake()
    {
        _stacks = new List<StorableItem>[tiles.x, tiles.y];
        _shown = new Color[tiles.x, tiles.y];
        for (int x = 0; x < tiles.x; x++)
            for (int y = 0; y < tiles.y; y++)
                _stacks[x, y] = new List<StorableItem>();

        Rigidbody host = GetComponentInParent<Rigidbody>();
        if (host != null)
            HostColliders = host.GetComponentsInChildren<Collider>();

        BakeCeilings();
    }

    private void OnEnable()
    {
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    private void OnDestroy()
    {
        if (_mesh != null)
            Destroy(_mesh);
    }

    public static StorageArea Find(RaycastHit hit, out Vector2 point, out int level)
    {
        foreach (StorageArea area in All)
            if (area.TryGetCell(hit.point, hit.normal, out point, out level))
                return area;

        point = default;
        level = 0;
        return null;
    }

    public bool TryGetCell(Vector3 worldPoint, Vector3 normal, out Vector2 point, out int level)
    {
        Vector3 local = ToLocal(worldPoint);
        point = new Vector2(local.x / TileSize + tiles.x * 0.5f, local.z / TileSize + tiles.y * 0.5f);
        level = 0;

        int x = Mathf.FloorToInt(point.x);
        int y = Mathf.FloorToInt(point.y);
        if (Vector3.Dot(normal, transform.up) < MinUpDot || x < 0 || y < 0 || x >= tiles.x || y >= tiles.y)
            return false;

        level = LevelAt(x, y);
        return CanStackAt(x, y) && Mathf.Abs(local.y - level * TileSize) < HitTolerance;
    }

    public RectInt Fit(Vector2 point, Vector2Int size, out bool fits)
    {
        fits = size.x <= tiles.x && size.y <= tiles.y;
        int x = Mathf.Clamp(Mathf.RoundToInt(point.x - size.x * 0.5f), 0, Mathf.Max(tiles.x - size.x, 0));
        int y = Mathf.Clamp(Mathf.RoundToInt(point.y - size.y * 0.5f), 0, Mathf.Max(tiles.y - size.y, 0));
        return new RectInt(x, y, size.x, size.y);
    }

    public bool CanPlace(RectInt rect, int level, int itemHeight)
    {
        if (rect.xMin < 0 || rect.yMin < 0 || rect.xMax > tiles.x || rect.yMax > tiles.y)
            return false;

        float top = (level + itemHeight) * TileSize;
        for (int x = rect.xMin; x < rect.xMax; x++)
            for (int y = rect.yMin; y < rect.yMax; y++)
                if (LevelAt(x, y) != level || !CanStackAt(x, y) || top > _ceilings[x, y] + HeightTolerance)
                    return false;

        return true;
    }

    public Pose PoseOf(RectInt rect, int level, int quarterTurns)
    {
        Vector3 local = new((rect.center.x - tiles.x * 0.5f) * TileSize, level * TileSize,
                            (rect.center.y - tiles.y * 0.5f) * TileSize);
        return new Pose(ToWorld(local), transform.rotation * Quaternion.Euler(0f, 90f * quarterTurns, 0f));
    }

    public void Add(StorableItem item, RectInt rect)
    {
        for (int x = rect.xMin; x < rect.xMax; x++)
            for (int y = rect.yMin; y < rect.yMax; y++)
                _stacks[x, y].Add(item);
    }

    public void Remove(StorableItem item, RectInt rect)
    {
        for (int x = rect.xMin; x < rect.xMax; x++)
            for (int y = rect.yMin; y < rect.yMax; y++)
                _stacks[x, y].Remove(item);
    }

    public bool Supports(StorableItem item, RectInt rect)
    {
        for (int x = rect.xMin; x < rect.xMax; x++)
            for (int y = rect.yMin; y < rect.yMax; y++)
            {
                List<StorableItem> stack = _stacks[x, y];
                if (stack.Count > 0 && stack[^1] != item)
                    return true;
            }

        return false;
    }

    public void Draw(Material material, MaterialPropertyBlock block, bool active, float heldHeight, RectInt highlight,
                     bool highlighted, Color dim, Color lit, float fadeTime)
    {
        EnsureMesh();
        _vertices.Clear();
        _colors.Clear();
        float blend = 1f - Mathf.Exp(-3f * Time.deltaTime / Mathf.Max(fadeTime, 0.01f));
        bool visible = false;

        for (int y = 0; y < tiles.y; y++)
            for (int x = 0; x < tiles.x; x++)
            {
                float level = LevelAt(x, y) * TileSize;
                bool fits = _ceilings[x, y] - level + HeightTolerance >= heldHeight;
                bool lighted = highlighted && highlight.Contains(new Vector2Int(x, y));
                Color target = !active || !CanStackAt(x, y) ? Color.clear
                    : lighted ? lit
                    : fits ? dim
                    : Color.clear;

                Color shown = _shown[x, y];
                if (target.a <= 0f)
                    target = new Color(shown.r, shown.g, shown.b, 0f);
                else if (shown.a <= 0f)
                    shown = new Color(target.r, target.g, target.b, 0f);

                shown = Color.Lerp(shown, target, blend);
                if (target.a <= 0f && shown.a < MinAlpha)
                    shown.a = 0f;
                _shown[x, y] = shown;
                visible |= shown.a > 0f;

                float minX = (x - tiles.x * 0.5f) * TileSize + Gap;
                float minZ = (y - tiles.y * 0.5f) * TileSize + Gap;
                float maxX = minX + TileSize - Gap * 2f;
                float maxZ = minZ + TileSize - Gap * 2f;
                float top = level + Lift;
                _vertices.Add(new Vector3(minX, top, minZ));
                _vertices.Add(new Vector3(minX, top, maxZ));
                _vertices.Add(new Vector3(maxX, top, maxZ));
                _vertices.Add(new Vector3(maxX, top, minZ));
                for (int i = 0; i < 4; i++)
                    _colors.Add(shown);
            }

        if (!visible)
            return;

        _mesh.SetVertices(_vertices);
        _mesh.SetColors(_colors);
        _mesh.RecalculateBounds();

        RenderParams parameters = new(material)
        {
            matProps = block,
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false
        };
        Graphics.RenderMesh(parameters, _mesh, 0, Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one));
    }

    private void BakeCeilings()
    {
        _ceilings = new float[tiles.x, tiles.y];
        StorageBlocker[] blockers = GetComponentsInChildren<StorageBlocker>();
        float half = TileSize * 0.5f - SampleInset;
        Vector2[] samples = { Vector2.zero, new(-half, -half), new(-half, half), new(half, half), new(half, -half) };

        for (int x = 0; x < tiles.x; x++)
            for (int y = 0; y < tiles.y; y++)
            {
                float ceiling = height;
                float centerX = (x + 0.5f - tiles.x * 0.5f) * TileSize;
                float centerZ = (y + 0.5f - tiles.y * 0.5f) * TileSize;
                foreach (Vector2 sample in samples)
                {
                    Vector3 origin = ToWorld(new Vector3(centerX + sample.x, SampleLift, centerZ + sample.y));
                    foreach (StorageBlocker blocker in blockers)
                        if (blocker.TryEnter(origin, transform.up, out Vector3 hit))
                            ceiling = Mathf.Min(ceiling, Vector3.Dot(hit - transform.position, transform.up));
                }

                _ceilings[x, y] = ceiling;
            }
    }

    private Vector3 ToLocal(Vector3 world) => Quaternion.Inverse(transform.rotation) * (world - transform.position);

    private Vector3 ToWorld(Vector3 local) => transform.position + transform.rotation * local;

    private int LevelAt(int x, int y)
    {
        List<StorableItem> stack = _stacks[x, y];
        return stack.Count == 0 ? 0 : stack[^1].Level + stack[^1].Size.y;
    }

    private bool CanStackAt(int x, int y)
    {
        List<StorableItem> stack = _stacks[x, y];
        return stack.Count == 0 || stack[^1].Stackable;
    }

    private void EnsureMesh()
    {
        if (_mesh != null)
            return;

        int count = tiles.x * tiles.y;
        int[] indices = new int[count * 6];
        for (int tile = 0; tile < count; tile++)
        {
            indices[tile * 6] = tile * 4;
            indices[tile * 6 + 1] = tile * 4 + 1;
            indices[tile * 6 + 2] = tile * 4 + 2;
            indices[tile * 6 + 3] = tile * 4;
            indices[tile * 6 + 4] = tile * 4 + 2;
            indices[tile * 6 + 5] = tile * 4 + 3;
        }

        _mesh = new Mesh { name = "Tiles" };
        _mesh.MarkDynamic();
        _mesh.vertices = new Vector3[count * 4];
        _mesh.triangles = indices;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Vector3 size = new(tiles.x * TileSize, height, tiles.y * TileSize);
        Gizmos.DrawWireCube(Vector3.up * height * 0.5f, size);
        for (int x = 0; x <= tiles.x; x++)
            Gizmos.DrawLine(new Vector3((x - tiles.x * 0.5f) * TileSize, 0f, -size.z * 0.5f),
                            new Vector3((x - tiles.x * 0.5f) * TileSize, 0f, size.z * 0.5f));
        for (int y = 0; y <= tiles.y; y++)
            Gizmos.DrawLine(new Vector3(-size.x * 0.5f, 0f, (y - tiles.y * 0.5f) * TileSize),
                            new Vector3(size.x * 0.5f, 0f, (y - tiles.y * 0.5f) * TileSize));
    }
}
