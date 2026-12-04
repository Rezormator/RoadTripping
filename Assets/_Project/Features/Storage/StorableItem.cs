using UnityEngine;

[RequireComponent(typeof(Carryable))]
public class StorableItem : MonoBehaviour, IPickupBlocker
{
    [SerializeField] private Vector3Int size = new(3, 3, 3);
    [SerializeField] private bool stackable = true;

    private Carryable _carryable;
    private StorageArea _area;
    private RectInt _rect;

    public Vector3Int Size => size;
    public bool Stackable => stackable;
    public int Level { get; private set; }
    public float Height => size.y * StorageArea.TileSize;
    public bool BlocksPickup => _area != null && _area.Supports(this, _rect);

    public Vector2Int Footprint(int quarterTurns) =>
        quarterTurns % 2 == 0 ? new Vector2Int(size.x, size.z) : new Vector2Int(size.z, size.x);

    private void Awake()
    {
        _carryable = GetComponent<Carryable>();
        _carryable.Attached += Remove;
    }

    private void OnDestroy()
    {
        if (_carryable != null)
            _carryable.Attached -= Remove;
    }

    public void Place(StorageArea area, RectInt rect, int level, int quarterTurns)
    {
        Pose pose = area.PoseOf(rect, level, quarterTurns);
        _carryable.Place(area.transform, pose.position, pose.rotation);
        Level = level;
        _rect = rect;
        _area = area;
        area.Add(this, rect);
    }

    private void Remove()
    {
        if (_area == null)
            return;

        _area.Remove(this, _rect);
        _area = null;
    }
}
