using UnityEngine;
using UnityEngine.Rendering;
using Zenject;

[DefaultExecutionOrder(100)]
public class StoragePlacementView : MonoBehaviour
{
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int VertexColorId = Shader.PropertyToID("_VertexColor");

    [SerializeField] private Transform viewPoint;

    private StoragePlacementService _placement;
    private InteractionConfig _interaction;
    private StorageConfig _config;
    private MaterialPropertyBlock _tileBlock;
    private MaterialPropertyBlock _ghostBlock;
    private StorableItem _ghostItem;
    private MeshFilter[] _ghostParts;

    [Inject]
    public void Construct(StoragePlacementService placement, InteractionConfig interaction, StorageConfig config)
    {
        _placement = placement;
        _interaction = interaction;
        _config = config;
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

        _placement.Tick(Raycast());

        StorableItem item = _placement.Item;
        StorageArea target = _placement.Target;
        Color lit = _placement.CanPlace ? _config.ValidTile : _config.InvalidTile;
        foreach (StorageArea area in _placement.Areas)
            area.DrawTiles(_tileBlock, item != null, item != null ? item.Height : 0f, _placement.Rect, area == target, lit,
                           Time.deltaTime);

        if (target != null)
            DrawGhost(item, target.PoseOf(_placement.Rect, _placement.Level, _placement.QuarterTurns), _placement.CanPlace);
    }

    private RaycastHit? Raycast()
    {
        if (Physics.Raycast(viewPoint.position, viewPoint.forward, out RaycastHit hit, _interaction.Distance, _config.Mask,
                            QueryTriggerInteraction.Ignore))
            return hit;

        return null;
    }

    private void DrawGhost(StorableItem item, Pose pose, bool valid)
    {
        if (item != _ghostItem)
        {
            _ghostItem = item;
            _ghostParts = item.GetComponentsInChildren<MeshFilter>();
        }

        _ghostBlock.SetColor(ColorId, valid ? _config.ValidGhost : _config.InvalidGhost);
        RenderParams parameters = new(_config.Overlay)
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
