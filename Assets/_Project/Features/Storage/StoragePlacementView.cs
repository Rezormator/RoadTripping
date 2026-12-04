using UnityEngine;
using UnityEngine.Rendering;
using Zenject;

[DefaultExecutionOrder(100)]
public class StoragePlacementView : MonoBehaviour
{
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int VertexColorId = Shader.PropertyToID("_VertexColor");

    [SerializeField] private Transform viewPoint;
    [SerializeField] private Material overlay;
    [SerializeField] private LayerMask mask = ~0;
    [SerializeField] private Color dimTile = new(1f, 1f, 1f, 0.12f);
    [SerializeField] private Color validTile = new(1f, 1f, 1f, 0.6f);
    [SerializeField] private Color invalidTile = new(1f, 0.15f, 0.15f, 0.6f);
    [SerializeField] private Color validGhost = new(1f, 1f, 1f, 0.3f);
    [SerializeField] private Color invalidGhost = new(1f, 0.15f, 0.15f, 0.3f);
    [SerializeField] private float fadeTime = 0.2f;

    private CarryService _carry;
    private IPlayerInput _input;
    private InteractionConfig _config;
    private StoragePlacementService _placement;
    private MaterialPropertyBlock _tileBlock;
    private MaterialPropertyBlock _ghostBlock;
    private Carryable _previousHeld;
    private Carryable _rotatedItem;
    private MeshFilter[] _ghostParts;
    private int _quarterTurns;

    [Inject]
    public void Construct(CarryService carry, IPlayerInput input, InteractionConfig config, StoragePlacementService placement)
    {
        _carry = carry;
        _input = input;
        _config = config;
        _placement = placement;
    }

    private void Awake()
    {
        _tileBlock = new MaterialPropertyBlock();
        _tileBlock.SetColor(ColorId, Color.white);
        _tileBlock.SetFloat(VertexColorId, 1f);
        _ghostBlock = new MaterialPropertyBlock();
        _ghostBlock.SetFloat(VertexColorId, 0f);
    }

    private void Update()
    {
        if (_placement == null)
            return;

        _placement.HasPreview = false;
        _placement.CanPlace = false;

        bool justTaken = _carry.Held != _previousHeld;
        _previousHeld = _carry.Held;

        StorableItem item = _carry.CanUseHands ? _carry.Held.GetComponent<StorableItem>() : null;
        if (item == null)
        {
            foreach (StorageArea area in StorageArea.All)
                area.Draw(overlay, _tileBlock, false, 0f, default, false, dimTile, validTile, fadeTime);
            return;
        }

        if (_carry.Held != _rotatedItem)
        {
            _rotatedItem = _carry.Held;
            _ghostParts = item.GetComponentsInChildren<MeshFilter>();
            _quarterTurns = 0;
        }

        StorageArea target = FindArea(out Vector2 point, out int level);
        if (target != null && _input.RotatePressed)
            _quarterTurns = (_quarterTurns + 1) % 4;

        RectInt rect = default;
        bool valid = false;
        if (target != null)
        {
            rect = target.Fit(point, item.Footprint(_quarterTurns), out bool fits);
            valid = fits && target.CanPlace(rect, level, item.Size.y);
        }

        foreach (StorageArea area in StorageArea.All)
            area.Draw(overlay, _tileBlock, true, item.Height, rect, area == target, dimTile, valid ? validTile : invalidTile,
                      fadeTime);

        if (target == null)
            return;

        _placement.HasPreview = true;
        _placement.CanPlace = valid;
        DrawGhost(item, target.PoseOf(rect, level, _quarterTurns), valid);

        if (!valid || justTaken || !_input.InteractPressed)
            return;

        _carry.Release();
        item.Place(target, rect, level, _quarterTurns);
    }

    private StorageArea FindArea(out Vector2 point, out int level)
    {
        point = default;
        level = 0;
        if (!Physics.Raycast(viewPoint.position, viewPoint.forward, out RaycastHit hit, _config.Distance, mask,
                             QueryTriggerInteraction.Ignore))
            return null;

        return StorageArea.Find(hit, out point, out level);
    }

    private void DrawGhost(StorableItem item, Pose pose, bool valid)
    {
        _ghostBlock.SetColor(ColorId, valid ? validGhost : invalidGhost);
        RenderParams parameters = new(overlay)
        {
            matProps = _ghostBlock,
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false
        };

        Matrix4x4 root = Matrix4x4.TRS(pose.position, pose.rotation, item.transform.lossyScale) * item.transform.worldToLocalMatrix;
        foreach (MeshFilter part in _ghostParts)
            if (part.sharedMesh != null)
                Graphics.RenderMesh(parameters, part.sharedMesh, 0, root * part.transform.localToWorldMatrix);
    }
}
