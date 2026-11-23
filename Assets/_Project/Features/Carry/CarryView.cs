using UnityEngine;
using Zenject;

public class CarryView : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Transform viewPoint;
    [SerializeField] private float reach = 2.5f;
    [SerializeField] private float dropDistance = 1.2f;
    [SerializeField] private float wallGap = 0.3f;
    [SerializeField] private float groundSearch = 3f;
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
        else if (_carry.WantsDrop && TryFindDropPoint(out Vector3 position, out Quaternion rotation))
        {
            _attached = null;
            _carry.Release().Detach(position, rotation);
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

    private bool TryFindDropPoint(out Vector3 position, out Quaternion rotation)
    {
        Vector3 forward = Vector3.ProjectOnPlane(viewPoint.forward, Vector3.up).normalized;
        rotation = Quaternion.LookRotation(forward, Vector3.up);
        position = default;

        float distance = dropDistance;
        if (Physics.Raycast(viewPoint.position, forward, out RaycastHit wall, dropDistance + wallGap, mask, QueryTriggerInteraction.Ignore))
            distance = wall.distance - wallGap;

        if (distance <= 0f)
            return false;

        Vector3 above = viewPoint.position + forward * distance;
        if (!Physics.Raycast(above, Vector3.down, out RaycastHit ground, groundSearch, mask, QueryTriggerInteraction.Ignore))
            return false;

        if (ground.rigidbody != null && !ground.rigidbody.isKinematic)
            return false;

        position = ground.point;
        return true;
    }
}
