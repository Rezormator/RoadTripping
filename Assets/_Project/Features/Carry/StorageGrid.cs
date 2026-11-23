using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class StorageGrid : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Vector2Int cells = new Vector2Int(5, 3);
    [SerializeField] private float cellSize = 0.25f;
    [SerializeField] private OpenablePart[] access;
    [SerializeField] private Material gridMaterial;
    [SerializeField] private float lineWidth = 0.012f;
    [SerializeField] private float cellGap = 0.02f;
    [SerializeField] private Color lineColor = new Color(0.85f, 0.95f, 1f, 0.8f);
    [SerializeField] private Color cellColor = new Color(0.85f, 0.95f, 1f, 0.12f);

    private Carryable[,] _slots;
    private GameObject _lines;
    private Collider[] _hostColliders;

    public bool IsAccessible
    {
        get
        {
            foreach (OpenablePart part in access)
            {
                if (part != null && part.IsOpen)
                    return true;
            }

            return access.Length == 0;
        }
    }

    public Collider[] HostColliders
    {
        get
        {
            if (_hostColliders == null)
            {
                Rigidbody host = GetComponentInParent<Rigidbody>();
                _hostColliders = (host != null ? host.transform : transform).GetComponentsInChildren<Collider>();
            }

            return _hostColliders;
        }
    }

    private void Awake()
    {
        _slots = new Carryable[cells.x, cells.y];

        BoxCollider surface = GetComponent<BoxCollider>();
        surface.size = new Vector3(cells.x * cellSize, 0.02f, cells.y * cellSize);
        surface.center = new Vector3(cells.x * cellSize / 2f, -0.01f, cells.y * cellSize / 2f);

        _lines = CreateLines();
        _lines.SetActive(false);
    }

    public void ShowGrid(bool visible)
    {
        if (_lines.activeSelf != visible)
            _lines.SetActive(visible);
    }

    public StoragePlacement PlacementAt(Vector3 worldPoint, Vector2Int itemSize, bool rotated)
    {
        Vector2Int size = rotated ? new Vector2Int(itemSize.y, itemSize.x) : itemSize;
        Vector3 local = transform.InverseTransformPoint(worldPoint);
        Vector2Int cell = new Vector2Int(
            Mathf.RoundToInt(local.x / cellSize - size.x / 2f),
            Mathf.RoundToInt(local.z / cellSize - size.y / 2f));

        return new StoragePlacement(this, cell, size, rotated, IsFree(cell, size));
    }

    public void Store(Carryable item, StoragePlacement placement)
    {
        SetSlots(placement.Cell, placement.Size, item);

        Vector3 center = new Vector3((placement.Cell.x + placement.Size.x / 2f) * cellSize, 0f,
                                     (placement.Cell.y + placement.Size.y / 2f) * cellSize);
        Quaternion rotation = transform.rotation * Quaternion.Euler(0f, placement.Rotated ? 90f : 0f, 0f);
        item.Store(this, transform.TransformPoint(center), rotation);
    }

    public void Remove(Carryable item)
    {
        for (int x = 0; x < cells.x; x++)
        for (int z = 0; z < cells.y; z++)
        {
            if (_slots[x, z] == item)
                _slots[x, z] = null;
        }
    }

    public Vector3 CenterOf(StoragePlacement placement) =>
        transform.TransformPoint(new Vector3((placement.Cell.x + placement.Size.x / 2f) * cellSize, 0f,
                                             (placement.Cell.y + placement.Size.y / 2f) * cellSize));

    public Vector3 SizeOf(StoragePlacement placement) =>
        new Vector3(placement.Size.x * cellSize, cellSize * 0.1f, placement.Size.y * cellSize);

    private bool IsFree(Vector2Int cell, Vector2Int size)
    {
        if (cell.x < 0 || cell.y < 0 || cell.x + size.x > cells.x || cell.y + size.y > cells.y)
            return false;

        for (int x = cell.x; x < cell.x + size.x; x++)
        for (int z = cell.y; z < cell.y + size.y; z++)
        {
            if (_slots[x, z] != null)
                return false;
        }

        return true;
    }

    private void SetSlots(Vector2Int cell, Vector2Int size, Carryable item)
    {
        for (int x = cell.x; x < cell.x + size.x; x++)
        for (int z = cell.y; z < cell.y + size.y; z++)
            _slots[x, z] = item;
    }

    private GameObject CreateLines()
    {
        GameObject root = new GameObject("GridLines");
        root.transform.SetParent(transform, false);

        for (int x = 0; x <= cells.x; x++)
            CreateLine(root.transform, new Vector3(x * cellSize, 0.005f, 0f), new Vector3(x * cellSize, 0.005f, cells.y * cellSize));

        for (int z = 0; z <= cells.y; z++)
            CreateLine(root.transform, new Vector3(0f, 0.005f, z * cellSize), new Vector3(cells.x * cellSize, 0.005f, z * cellSize));

        for (int x = 0; x < cells.x; x++)
        for (int z = 0; z < cells.y; z++)
            CreateCell(root.transform, new Vector3((x + 0.5f) * cellSize, 0.004f, (z + 0.5f) * cellSize));

        return root;
    }

    private void CreateLine(Transform parent, Vector3 from, Vector3 to)
    {
        LineRenderer line = new GameObject("Line").AddComponent<LineRenderer>();
        line.transform.SetParent(parent, false);
        line.useWorldSpace = false;
        line.positionCount = 2;
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        line.widthMultiplier = lineWidth;
        line.sharedMaterial = gridMaterial;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        Tint(line, lineColor);
    }

    private void CreateCell(Transform parent, Vector3 center)
    {
        GameObject cell = GameObject.CreatePrimitive(PrimitiveType.Quad);
        cell.name = "Cell";
        Destroy(cell.GetComponent<Collider>());
        cell.transform.SetParent(parent, false);
        cell.transform.localPosition = center;
        cell.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        cell.transform.localScale = Vector3.one * (cellSize - cellGap);

        Renderer renderer = cell.GetComponent<Renderer>();
        renderer.sharedMaterial = gridMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Tint(renderer, cellColor);
    }

    private static void Tint(Renderer renderer, Color color)
    {
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetColor(BaseColorId, color);
        renderer.SetPropertyBlock(block);
    }

    private void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.8f);

        for (int x = 0; x <= cells.x; x++)
            Gizmos.DrawLine(new Vector3(x * cellSize, 0f, 0f), new Vector3(x * cellSize, 0f, cells.y * cellSize));

        for (int z = 0; z <= cells.y; z++)
            Gizmos.DrawLine(new Vector3(0f, 0f, z * cellSize), new Vector3(cells.x * cellSize, 0f, z * cellSize));
    }
}
