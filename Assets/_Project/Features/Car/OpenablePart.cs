using UnityEngine;
using Zenject;

public class OpenablePart : MonoBehaviour, IInteractable, IHandsInteractable
{
    [SerializeField] private bool needsHands = true;
    [SerializeField] private Vector3 hingeAxis = Vector3.up;
    [SerializeField] private float openAngle = 70f;
    [SerializeField] private float duration = 0.6f;
    [SerializeField] private bool usableWhileSeated = true;

    private IPlayerSeating _seating;
    private Quaternion _closedRotation;
    private float _progress;

    public bool IsOpen { get; private set; }

    public bool NeedsHands => needsHands;
    public string HintKey => IsUsable() ? (IsOpen ? "hint.close" : "hint.open") : null;

    [Inject]
    public void Construct(IPlayerSeating seating)
    {
        _seating = seating;
    }

    private void Awake()
    {
        _closedRotation = transform.localRotation;
    }

    public void Interact()
    {
        if (IsUsable())
            IsOpen = !IsOpen;
    }

    private bool IsUsable()
    {
        return usableWhileSeated || _seating == null || !_seating.IsSeated;
    }

    private void Update()
    {
        float target = IsOpen ? 1f : 0f;
        if (Mathf.Approximately(_progress, target))
            return;

        _progress = Mathf.MoveTowards(_progress, target, Time.deltaTime / Mathf.Max(duration, 0.01f));
        float eased = Mathf.SmoothStep(0f, 1f, _progress);
        transform.localRotation = _closedRotation * Quaternion.AngleAxis(openAngle * eased, hingeAxis);
    }
}
