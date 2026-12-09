using UnityEngine;

public enum DoorHandleMotion
{
    None,
    // A lever that is pressed down and springs back.
    Lever,
    // A bar or knob that gets a short tug along the door normal.
    Pull
}

// A door that swings around its own pivot (the hinge) when the player interacts with it.
// The sign of openAngle picks the side the door swings to.
// The handle is pressed before the door opens and jiggles again when the door latches shut.
public class HingedDoor : MonoBehaviour, IInteractable, IHandsInteractable
{
    [SerializeField] private bool needsHands = true;
    [Header("Door")]
    [Tooltip("Swing angle in degrees around the world up axis; the sign picks the side")]
    [SerializeField] private float openAngle = 95f;
    [SerializeField] private float duration = 0.9f;

    [Header("Handle")]
    [SerializeField] private Transform handle;
    [SerializeField] private DoorHandleMotion handleMotion = DoorHandleMotion.Lever;
    [SerializeField] private float leverAngle = 35f;
    [SerializeField] private float pullDistance = 0.015f;
    [SerializeField] private float handlePressTime = 0.1f;
    [SerializeField] private float handleReleaseTime = 0.18f;
    [Tooltip("The door waits this long after the handle is pressed before it starts to swing")]
    [SerializeField] private float openDelay = 0.08f;

    private Quaternion _closedRotation;
    private Vector3 _hingeAxisLocal;
    private float _progress;
    private float _delay;
    private bool _latchPending;

    private Quaternion _handleRestRotation;
    private Vector3 _handleRestPosition;
    private Vector3 _leverAxisLocal;
    private Vector3 _pullOffsetLocal;
    private float _handleTime = -1f;

    public bool IsOpen { get; private set; }

    public bool NeedsHands => needsHands;
    public string HintKey => IsOpen ? "hint.close" : "hint.open";

    public float OpenAngle => openAngle;

    private void Awake()
    {
        _closedRotation = transform.localRotation;
        _hingeAxisLocal = Quaternion.Inverse(transform.rotation) * Vector3.up;

        if (handle != null)
            SetupHandle();
    }

    private void SetupHandle()
    {
        _handleRestRotation = handle.localRotation;
        _handleRestPosition = handle.localPosition;

        if (handleMotion == DoorHandleMotion.Lever)
        {
            // Rotate so that the lever tip moves down.
            Vector3 leverDir = HandleExtent();
            leverDir.y = 0f;
            Vector3 axisWorld = leverDir.sqrMagnitude > 1e-6f
                ? Vector3.Cross(leverDir.normalized, Vector3.down)
                : transform.forward;
            _leverAxisLocal = Quaternion.Inverse(handle.rotation) * axisWorld.normalized;
        }
        else if (handleMotion == DoorHandleMotion.Pull)
        {
            // Tug towards the side the door swings to.
            Vector3 swingDir = Vector3.Cross(Vector3.up, FreeEdgeDirection()) * Mathf.Sign(openAngle);
            Transform parent = handle.parent != null ? handle.parent : transform;
            _pullOffsetLocal = parent.InverseTransformVector(swingDir.normalized * pullDistance);
        }
    }

    public void Interact()
    {
        IsOpen = !IsOpen;
        if (IsOpen)
        {
            PlayHandle();
            _delay = handle != null ? openDelay : 0f;
            _latchPending = false;
        }
        else
        {
            _delay = 0f;
            _latchPending = true;
        }
    }

    private void Update()
    {
        UpdateDoor();
        UpdateHandle();
    }

    private void UpdateDoor()
    {
        if (_delay > 0f)
        {
            _delay -= Time.deltaTime;
            return;
        }

        float target = IsOpen ? 1f : 0f;
        if (Mathf.Approximately(_progress, target))
            return;

        _progress = Mathf.MoveTowards(_progress, target, Time.deltaTime / Mathf.Max(duration, 0.01f));
        float eased = Mathf.SmoothStep(0f, 1f, _progress);
        transform.localRotation = _closedRotation * Quaternion.AngleAxis(openAngle * eased, _hingeAxisLocal);

        if (_latchPending && _progress <= 0f)
        {
            _latchPending = false;
            PlayHandle();
        }
    }

    private void PlayHandle()
    {
        if (handle != null && handleMotion != DoorHandleMotion.None)
            _handleTime = 0f;
    }

    private void UpdateHandle()
    {
        if (_handleTime < 0f || handle == null)
            return;

        _handleTime += Time.deltaTime;
        float press = Mathf.Max(handlePressTime, 0.01f);
        float release = Mathf.Max(handleReleaseTime, 0.01f);

        float amount;
        if (_handleTime < press)
        {
            amount = Mathf.SmoothStep(0f, 1f, _handleTime / press);
        }
        else if (_handleTime < press + release)
        {
            // Spring back with a small overshoot.
            float t = (_handleTime - press) / release;
            amount = Mathf.Cos(t * Mathf.PI * 1.5f) * (1f - t);
        }
        else
        {
            amount = 0f;
            _handleTime = -1f;
        }

        if (handleMotion == DoorHandleMotion.Lever)
            handle.localRotation = _handleRestRotation * Quaternion.AngleAxis(leverAngle * amount, _leverAxisLocal);
        else if (handleMotion == DoorHandleMotion.Pull)
            handle.localPosition = _handleRestPosition + _pullOffsetLocal * amount;
    }

    // Horizontal direction from the hinge to the free edge of the door.
    private Vector3 FreeEdgeDirection()
    {
        var doorRenderer = GetComponent<Renderer>();
        Vector3 dir = doorRenderer != null ? doorRenderer.bounds.center - transform.position : transform.right;
        dir.y = 0f;
        return dir.sqrMagnitude > 1e-6f ? dir.normalized : transform.right;
    }

    private Vector3 HandleExtent()
    {
        var handleRenderer = handle.GetComponent<Renderer>();
        return handleRenderer != null ? handleRenderer.bounds.center - handle.position : Vector3.zero;
    }
}
