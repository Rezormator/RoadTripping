using UnityEngine;

[CreateAssetMenu(menuName = "RoadTripping/Storage Config", fileName = "StorageConfig")]
public class StorageConfig : ScriptableObject
{
    [field: SerializeField] public LayerMask Mask { get; private set; } = ~0;
    [field: SerializeField] public Material Overlay { get; private set; }
    [field: SerializeField] public float HitTolerance { get; private set; } = 0.02f;
    [field: SerializeField] public float MinUpDot { get; private set; } = 0.7f;
    [field: SerializeField] public float CeilingSampleLift { get; private set; } = 0.005f;
    [field: SerializeField] public float CeilingSampleInset { get; private set; } = 0.01f;
    [field: SerializeField] public float TileGap { get; private set; } = 0.008f;
    [field: SerializeField] public float TileLift { get; private set; } = 0.002f;
    [field: SerializeField] public float FadeTime { get; private set; } = 0.2f;
    [field: SerializeField] public Color DimTile { get; private set; } = new(1f, 1f, 1f, 0.12f);
    [field: SerializeField] public Color ValidTile { get; private set; } = new(1f, 1f, 1f, 0.6f);
    [field: SerializeField] public Color InvalidTile { get; private set; } = new(1f, 0.15f, 0.15f, 0.6f);
    [field: SerializeField] public Color ValidGhost { get; private set; } = new(1f, 1f, 1f, 0.3f);
    [field: SerializeField] public Color InvalidGhost { get; private set; } = new(1f, 0.15f, 0.15f, 0.3f);
}
