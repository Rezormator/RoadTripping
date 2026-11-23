using UnityEngine;
using Zenject;

public class CarryView : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Transform viewPoint;
    [SerializeField] private float reach = 2.5f;
    [SerializeField] private float wallGap = 0.15f;
    [SerializeField] private LayerMask mask = ~0;
    [SerializeField] private Material previewMaterial;
    [SerializeField] private Color freeColor = new Color(0.3f, 1f, 0.4f, 0.35f);
    [SerializeField] private Color blockedColor = new Color(1f, 0.3f, 0.3f, 0.35f);

    private CarryService _carry;
    private Carryable _attached;
    private StorageGrid _shownGrid;
    private Renderer _preview;
    private MaterialPropertyBlock _block;

    [Inject]
    public void Construct(CarryService carry)
    {
        _carry = carry;
    }

    private void Awake()
    {
        _block = new MaterialPropertyBlock();
        GameObject preview = GameObject.CreatePrimitive(PrimitiveType.Cube);
        preview.name = "StoragePreview";
        Destroy(preview.GetComponent<Collider>());
        _preview = preview.GetComponent<Renderer>();
        _preview.sharedMaterial = previewMaterial;
        _preview.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        preview.SetActive(false);
    }

    private void Update()
    {
        if (_carry == null)
            return;

        if (_carry.Held != null && _carry.Held != _attached)
        {
            _attached = _carry.Held;
            _attached.Attach(transform);
        }

        StoragePlacement? placement = FindPlacement();
        _carry.Tick(placement);
        if (placement != null)
            placement = FindPlacement();

        ShowPlacement(placement);

        if (_carry.WantsStore && placement != null)
        {
            _attached = null;
            placement.Value.Grid.Store(_carry.Release(), placement.Value);
            ShowPlacement(null);
        }
        else if (_carry.WantsDrop)
        {
            _attached = null;
            Carryable item = _carry.Release();
            item.Drop(DropPosition(item.transform.position));
        }
    }

    private StoragePlacement? FindPlacement()
    {
        if (!_carry.CanUseHands)
            return null;

        if (!Physics.Raycast(viewPoint.position, viewPoint.forward, out RaycastHit hit, reach, mask, QueryTriggerInteraction.Ignore))
            return null;

        StorageGrid grid = hit.collider.GetComponentInParent<StorageGrid>();
        if (grid == null || !grid.IsAccessible)
            return null;

        return grid.PlacementAt(hit.point, _carry.Held.Size, _carry.Rotated);
    }

    private void ShowPlacement(StoragePlacement? placement)
    {
        StorageGrid grid = placement?.Grid;
        if (_shownGrid != grid)
        {
            if (_shownGrid != null)
                _shownGrid.ShowGrid(false);

            _shownGrid = grid;

            if (_shownGrid != null)
                _shownGrid.ShowGrid(true);
        }

        _preview.gameObject.SetActive(placement != null);
        if (placement == null)
            return;

        StoragePlacement value = placement.Value;
        _preview.transform.SetPositionAndRotation(grid.CenterOf(value), grid.transform.rotation);
        _preview.transform.localScale = grid.SizeOf(value);

        _block.SetColor(BaseColorId, value.IsFree ? freeColor : blockedColor);
        _preview.SetPropertyBlock(_block);
    }

    private Vector3 DropPosition(Vector3 held)
    {
        Vector3 origin = viewPoint.position;
        if (Physics.Linecast(origin, held, out RaycastHit hit, mask, QueryTriggerInteraction.Ignore))
            return hit.point + hit.normal * wallGap;

        return held;
    }
}
