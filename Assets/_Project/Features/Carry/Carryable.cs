using UnityEngine;
using Zenject;

[RequireComponent(typeof(Rigidbody))]
public class Carryable : MonoBehaviour, IInteractable
{
    [SerializeField] private Vector2Int size = Vector2Int.one;
    [SerializeField] private Vector3 holdPosition;
    [SerializeField] private Vector3 holdRotation;

    private CarryService _carry;
    private Collider[] _colliders;
    private Rigidbody _body;
    private StorageGrid _storage;
    private RigidbodyInterpolation _interpolation;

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
        _interpolation = _body.interpolation;
    }

    public void Interact()
    {
        _carry?.PickUp(this);
    }

    public void Attach(Transform hand)
    {
        if (_storage != null)
        {
            IgnoreHost(_storage, false);
            _storage.Remove(this);
            _storage = null;
        }

        _body.isKinematic = true;
        _body.interpolation = RigidbodyInterpolation.None;
        SetColliders(false);
        transform.SetParent(hand, false);
        transform.localPosition = holdPosition;
        transform.localRotation = Quaternion.Euler(holdRotation);
    }

    public void Drop(Vector3 position, Vector3 velocity)
    {
        transform.SetParent(null, true);
        transform.position = position;
        SetColliders(true);
        _body.interpolation = _interpolation;
        _body.isKinematic = false;
        _body.linearVelocity = velocity;
        _body.angularVelocity = Vector3.zero;
    }

    public void Store(StorageGrid storage, Vector3 position, Quaternion rotation)
    {
        _storage = storage;
        transform.SetParent(storage.transform, true);
        transform.SetPositionAndRotation(position, rotation);

        float bottom = transform.position.y;
        foreach (Renderer target in GetComponentsInChildren<Renderer>())
            bottom = Mathf.Min(bottom, target.bounds.min.y);

        transform.position += Vector3.up * (position.y - bottom);
        IgnoreHost(storage, true);
        SetColliders(true);
    }

    private void IgnoreHost(StorageGrid storage, bool ignore)
    {
        foreach (Collider own in _colliders)
        foreach (Collider host in storage.HostColliders)
            Physics.IgnoreCollision(own, host, ignore);
    }

    private void SetColliders(bool enabled)
    {
        foreach (Collider target in _colliders)
            target.enabled = enabled;
    }
}
