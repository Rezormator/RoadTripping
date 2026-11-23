using UnityEngine;
using Zenject;

public class Carryable : MonoBehaviour, IInteractable
{
    [SerializeField] private Vector2Int size = Vector2Int.one;
    [SerializeField] private Vector3 holdPosition;
    [SerializeField] private Vector3 holdRotation;
    [SerializeField] private float attachSpeed = 10f;

    private CarryService _carry;
    private Collider[] _colliders;
    private Rigidbody _body;
    private StorageGrid _storage;
    private bool _wasKinematic;
    private bool _held;

    public Vector2Int Size => size;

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
        if (_body != null)
            _wasKinematic = _body.isKinematic;
    }

    public void Interact()
    {
        _carry?.PickUp(this);
    }

    public void Attach(Transform hand)
    {
        if (_storage != null)
        {
            _storage.Remove(this);
            _storage = null;
        }

        _held = true;
        SetColliders(false);
        SetKinematic(true);
        transform.SetParent(hand, true);
    }

    public void Detach(Vector3 position, Quaternion rotation)
    {
        _held = false;
        transform.SetParent(null, true);
        PlaceOnSurface(position, rotation);
        SetColliders(true);
        SetKinematic(_wasKinematic);
    }

    public void Store(StorageGrid storage, Vector3 position, Quaternion rotation)
    {
        _held = false;
        _storage = storage;
        transform.SetParent(storage.transform, true);
        PlaceOnSurface(position, rotation);
        SetColliders(true);
        SetKinematic(true);
    }

    private void PlaceOnSurface(Vector3 surfacePoint, Quaternion rotation)
    {
        transform.SetPositionAndRotation(surfacePoint, rotation);

        float bottom = transform.position.y;
        foreach (Renderer target in GetComponentsInChildren<Renderer>())
            bottom = Mathf.Min(bottom, target.bounds.min.y);

        transform.position += Vector3.up * (surfacePoint.y - bottom);
    }

    private void SetColliders(bool enabled)
    {
        foreach (Collider target in _colliders)
            target.enabled = enabled;
    }

    private void SetKinematic(bool kinematic)
    {
        if (_body != null)
            _body.isKinematic = kinematic;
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
