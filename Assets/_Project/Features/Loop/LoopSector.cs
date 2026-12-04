using UnityEngine;
using UnityEngine.Splines;
using Zenject;

public class LoopSector : MonoBehaviour
{
    [SerializeField] private SplineContainer road;
    [SerializeField] private bool exitConditionMet;

    [Header("Layout")]
    [SerializeField, Min(0f)] private float startOffset = 150f;
    [SerializeField] private Vector2 backTriggerDistance = new(50f, 100f);
    [SerializeField] private Vector2 endTriggerDistance = new(100f, 300f);

    private LoopService _loop;

    public SectorRoad Road { get; private set; }
    public bool ExitConditionMet => exitConditionMet;
    public float StartPoint => startOffset;

    public float RollBackTrigger() => startOffset - Random.Range(backTriggerDistance.x, backTriggerDistance.y);

    public float RollEndTrigger() => Road.Length - Random.Range(endTriggerDistance.x, endTriggerDistance.y);

    [Inject]
    public void Construct(LoopService loop)
    {
        _loop = loop;
        Road = new SectorRoad(road);
        if (isActiveAndEnabled)
            _loop.Register(this);
    }

    private void OnEnable()
    {
        if (Road != null)
            _loop.Register(this);
    }

    private void OnDisable()
    {
        _loop?.Unregister(this);
    }

    private void OnValidate()
    {
        backTriggerDistance = Ordered(backTriggerDistance);
        endTriggerDistance = Ordered(endTriggerDistance);
        backTriggerDistance.y = Mathf.Min(backTriggerDistance.y, startOffset);
        backTriggerDistance.x = Mathf.Min(backTriggerDistance.x, backTriggerDistance.y);
    }

    private void OnDrawGizmos()
    {
        if (road == null || road.Spline == null || road.Spline.Count < 2)
            return;

        SectorRoad sectorRoad = Road ?? new SectorRoad(road);
        float length = sectorRoad.Length;

        DrawRange(sectorRoad, startOffset - backTriggerDistance.y, startOffset - backTriggerDistance.x, new Color(1f, 0.6f, 0.1f));
        DrawRange(sectorRoad, length - endTriggerDistance.y, length - endTriggerDistance.x, new Color(1f, 0.2f, 0.2f));
        DrawMarker(sectorRoad, startOffset, new Color(0.2f, 1f, 0.3f), 2f);

        if (_loop == null || _loop.Active != this)
            return;

        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(sectorRoad.FrameAt(_loop.BackTrigger).position, _loop.ActivationRadius);
        Gizmos.DrawWireSphere(sectorRoad.FrameAt(_loop.EndTrigger).position, _loop.ActivationRadius);
    }

    private static void DrawRange(SectorRoad sectorRoad, float from, float to, Color color)
    {
        Gizmos.color = color;
        Vector3 previous = sectorRoad.FrameAt(from).position;
        for (float distance = from + 5f; distance < to + 5f; distance += 5f)
        {
            Vector3 next = sectorRoad.FrameAt(Mathf.Min(distance, to)).position;
            Gizmos.DrawLine(previous + Vector3.up, next + Vector3.up);
            previous = next;
        }

        DrawMarker(sectorRoad, from, color, 1f);
        DrawMarker(sectorRoad, to, color, 1f);
    }

    private static void DrawMarker(SectorRoad sectorRoad, float distance, Color color, float height)
    {
        Pose frame = sectorRoad.FrameAt(distance);
        Gizmos.color = color;
        Gizmos.DrawLine(frame.position - frame.right * 5f, frame.position + frame.right * 5f);
        Gizmos.DrawLine(frame.position, frame.position + frame.up * (height * 3f));
        Gizmos.DrawSphere(frame.position + frame.up * (height * 3f), 0.5f);
    }

    private static Vector2 Ordered(Vector2 range) => new(Mathf.Max(0f, Mathf.Min(range.x, range.y)), Mathf.Max(range.x, range.y, 0f));
}
