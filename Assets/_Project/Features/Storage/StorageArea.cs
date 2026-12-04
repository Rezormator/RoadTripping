using System;
using UnityEngine;
using Zenject;

public class StorageArea : MonoBehaviour
{
    [SerializeField] private Vector2Int tiles = new(15, 5);
    [SerializeField] private float height = 1f;

    private StoragePlacementService _placement;
    private StorageConfig _config;
    private StorageTiles _tiles;

    public StorageGrid Grid { get; private set; }
    public Collider[] HostColliders { get; private set; } = Array.Empty<Collider>();
    public bool IsEmpty => Grid == null || Grid.IsEmpty;

    [Inject]
    public void Construct(StoragePlacementService placement, StorageConfig config)
    {
        _placement = placement;
        _config = config;
        Grid = new StorageGrid(tiles, BakeCeilings());
        _tiles = new StorageTiles(Grid, config);

        Rigidbody host = GetComponentInParent<Rigidbody>();
        if (host != null)
            HostColliders = host.GetComponentsInChildren<Collider>();

        if (isActiveAndEnabled)
            _placement.Register(this);
    }

    private void OnEnable()
    {
        _placement?.Register(this);
    }

    private void OnDisable()
    {
        _placement?.Unregister(this);
    }

    private void OnDestroy()
    {
        _tiles?.Dispose();
    }

    public bool TryGetCell(Vector3 worldPoint, Vector3 normal, out Vector2 point, out int level)
    {
        Vector3 local = ToLocal(worldPoint);
        float tile = StorageGrid.TileSize;
        point = new Vector2(local.x / tile + tiles.x * 0.5f, local.z / tile + tiles.y * 0.5f);
        level = 0;

        int x = Mathf.FloorToInt(point.x);
        int y = Mathf.FloorToInt(point.y);
        if (Vector3.Dot(normal, transform.up) < _config.MinUpDot || !Grid.Contains(x, y))
            return false;

        level = Grid.LevelAt(x, y);
        return Grid.CanStackAt(x, y) && Mathf.Abs(local.y - level * tile) < _config.HitTolerance;
    }

    public Pose PoseOf(RectInt rect, int level, int quarterTurns)
    {
        float tile = StorageGrid.TileSize;
        Vector3 local = new((rect.center.x - tiles.x * 0.5f) * tile, level * tile, (rect.center.y - tiles.y * 0.5f) * tile);
        return new Pose(ToWorld(local), transform.rotation * Quaternion.Euler(0f, 90f * quarterTurns, 0f));
    }

    public void DrawTiles(MaterialPropertyBlock block, bool active, float heldHeight, RectInt highlight, bool highlighted,
                          Color lit, float deltaTime)
    {
        _tiles?.Draw(Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one), block, active, heldHeight,
                     highlight, highlighted, lit, deltaTime);
    }

    private float[,] BakeCeilings()
    {
        float[,] ceilings = new float[tiles.x, tiles.y];
        StorageBlocker[] blockers = GetComponentsInChildren<StorageBlocker>();
        float tile = StorageGrid.TileSize;
        float half = tile * 0.5f - _config.CeilingSampleInset;
        Vector2[] samples = { Vector2.zero, new(-half, -half), new(-half, half), new(half, half), new(half, -half) };

        for (int x = 0; x < tiles.x; x++)
            for (int y = 0; y < tiles.y; y++)
            {
                float ceiling = height;
                float centerX = (x + 0.5f - tiles.x * 0.5f) * tile;
                float centerZ = (y + 0.5f - tiles.y * 0.5f) * tile;
                foreach (Vector2 sample in samples)
                {
                    Vector3 origin = ToWorld(new Vector3(centerX + sample.x, _config.CeilingSampleLift, centerZ + sample.y));
                    foreach (StorageBlocker blocker in blockers)
                        if (blocker.TryEnter(origin, transform.up, out Vector3 hit))
                            ceiling = Mathf.Min(ceiling, Vector3.Dot(hit - transform.position, transform.up));
                }

                ceilings[x, y] = ceiling;
            }

        return ceilings;
    }

    private Vector3 ToLocal(Vector3 world) => Quaternion.Inverse(transform.rotation) * (world - transform.position);

    private Vector3 ToWorld(Vector3 local) => transform.position + transform.rotation * local;

    private void OnDrawGizmosSelected()
    {
        float tile = StorageGrid.TileSize;
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Vector3 size = new(tiles.x * tile, height, tiles.y * tile);
        Gizmos.DrawWireCube(Vector3.up * height * 0.5f, size);
        for (int x = 0; x <= tiles.x; x++)
            Gizmos.DrawLine(new Vector3((x - tiles.x * 0.5f) * tile, 0f, -size.z * 0.5f),
                            new Vector3((x - tiles.x * 0.5f) * tile, 0f, size.z * 0.5f));
        for (int y = 0; y <= tiles.y; y++)
            Gizmos.DrawLine(new Vector3(-size.x * 0.5f, 0f, (y - tiles.y * 0.5f) * tile),
                            new Vector3(size.x * 0.5f, 0f, (y - tiles.y * 0.5f) * tile));
    }
}
