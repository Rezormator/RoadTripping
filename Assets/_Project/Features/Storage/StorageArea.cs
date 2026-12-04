using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class StorageArea : MonoBehaviour
{
    public const float TileSize = 0.1f;
    private const float Gap = 0.008f;
    private const float Lift = 0.002f;
    private const float HitTolerance = 0.02f;
    private const float HeightTolerance = 0.001f;
    private const float MinUpDot = 0.7f;

    public static readonly List<StorageArea> All = new();

    [SerializeField] private Transform floor;
    [SerializeField] private Transform ceiling;
    [SerializeField] private Vector2Int tiles = new(15, 5);

    private readonly List<Vector3> _vertices = new();
    private readonly List<Color> _colors = new();
    private List<StorableItem>[,] _stacks;
    private Mesh _mesh;

    private float Ceiling => Vector3.Dot(ceiling.position - floor.position, floor.up);

    private void Awake()
    {
        _stacks = new List<StorableItem>[tiles.x, tiles.y];
        for (int x = 0; x < tiles.x; x++)
            for (int y = 0; y < tiles.y; y++)
                _stacks[x, y] = new List<StorableItem>();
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

    public bool TryGetCell(Vector3 worldPoint, Vector3 normal, out Vector2 point, out int level)
    {
        Vector3 local = floor.InverseTransformPoint(worldPoint);
        point = new Vector2(local.x / TileSize + tiles.x * 0.5f, local.z / TileSize + tiles.y * 0.5f);
        level = 0;

        int x = Mathf.FloorToInt(point.x);
        int y = Mathf.FloorToInt(point.y);
        if (Vector3.Dot(normal, floor.up) < MinUpDot || x < 0 || y < 0 || x >= tiles.x || y >= tiles.y)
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

    public bool CanPlace(RectInt rect, int level, int height)
    {
        if (rect.xMin < 0 || rect.yMin < 0 || rect.xMax > tiles.x || rect.yMax > tiles.y)
            return false;

        if ((level + height) * TileSize > Ceiling + HeightTolerance)
            return false;

        for (int x = rect.xMin; x < rect.xMax; x++)
            for (int y = rect.yMin; y < rect.yMax; y++)
                if (LevelAt(x, y) != level || !CanStackAt(x, y))
                    return false;

        return true;
    }

    public Pose PoseOf(RectInt rect, int level, int quarterTurns)
    {
        Vector3 local = new((rect.center.x - tiles.x * 0.5f) * TileSize, level * TileSize,
                            (rect.center.y - tiles.y * 0.5f) * TileSize);
        return new Pose(floor.TransformPoint(local), floor.rotation * Quaternion.Euler(0f, 90f * quarterTurns, 0f));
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

    public void Draw(Material material, MaterialPropertyBlock block, float heldHeight, RectInt highlight, bool highlighted,
                     Color dim, Color lit)
    {
        EnsureMesh();
        _vertices.Clear();
        _colors.Clear();
        float ceilingHeight = Ceiling;

        for (int y = 0; y < tiles.y; y++)
            for (int x = 0; x < tiles.x; x++)
            {
                float height = LevelAt(x, y) * TileSize;
                bool stackable = CanStackAt(x, y);
                bool lighted = highlighted && highlight.Contains(new Vector2Int(x, y));
                Color color = !stackable ? Color.clear
                    : lighted ? lit
                    : ceilingHeight - height + HeightTolerance >= heldHeight ? dim
                    : Color.clear;

                float minX = (x - tiles.x * 0.5f) * TileSize + Gap;
                float minZ = (y - tiles.y * 0.5f) * TileSize + Gap;
                float maxX = minX + TileSize - Gap * 2f;
                float maxZ = minZ + TileSize - Gap * 2f;
                float top = height + Lift;
                _vertices.Add(new Vector3(minX, top, minZ));
                _vertices.Add(new Vector3(minX, top, maxZ));
                _vertices.Add(new Vector3(maxX, top, maxZ));
                _vertices.Add(new Vector3(maxX, top, minZ));
                for (int i = 0; i < 4; i++)
                    _colors.Add(color);
            }

        _mesh.SetVertices(_vertices);
        _mesh.SetColors(_colors);
        _mesh.RecalculateBounds();

        RenderParams parameters = new(material)
        {
            matProps = block,
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false
        };
        Graphics.RenderMesh(parameters, _mesh, 0, floor.localToWorldMatrix);
    }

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
        Vector3[] vertices = new Vector3[count * 4];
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
        _mesh.vertices = vertices;
        _mesh.triangles = indices;
    }
}
