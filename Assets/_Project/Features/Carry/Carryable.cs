using UnityEngine;
using Zenject;

public class Carryable : MonoBehaviour, IInteractable
{
    [SerializeField] private Vector3 holdPosition;
    [SerializeField] private Vector3 holdRotation;
    [SerializeField] private float attachSpeed = 10f;

    private CarryService _carry;
    private Collider[] _colliders;
    private Rigidbody _body;
    private bool _wasKinematic;
    private bool _held;

    public string HintKey => _carry != null && _carry.CanPickUp ? "hint.pickup" : null;

    [Inject]
    public void Construct(CarryService carry)
    {
        _carry = carry;
    }

    private void Awake()
    {
        _colliders = GetComponentsInChildren<Collider>();
        _body = GetComponent<Rigidbody>();
    }

    public void Interact()
    {
        _carry?.PickUp(this);
    }

    public void Attach(Transform hand)
    {
        _held = true;
        SetPhysics(false);
        transform.SetParent(hand, true);
    }

    public void Detach(Vector3 position, Quaternion rotation)
    {
        _held = false;
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(position, rotation);
        SetPhysics(true);
    }

    public float HeightAbovePivot()
    {
        float bottom = transform.position.y;
        foreach (Renderer target in GetComponentsInChildren<Renderer>())
            bottom = Mathf.Min(bottom, target.bounds.min.y);

        return transform.position.y - bottom;
    }

    private void SetPhysics(bool enabled)
    {
        foreach (Collider target in _colliders)
            target.enabled = enabled;

        if (_body == null)
            return;

        if (!enabled)
            _wasKinematic = _body.isKinematic;

        _body.isKinematic = !enabled || _wasKinematic;
    }

    private void LateUpdate()
    {
        if (!_held)
            return;

        float t = 1f - Mathf.Exp(-attachSpeed * Time.deltaTime);
        transform.localPosition = Vector3.Lerp(transform.localPosition, holdPosition, t);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(holdRotation), t);
    }
}
