using UnityEngine;
using Zenject;

[RequireComponent(typeof(Rigidbody))]
public class Carryable : MonoBehaviour, IInteractable
{
    [SerializeField] private Vector3 holdPosition;
    [SerializeField] private Vector3 holdRotation;

    private CarryService _carry;
    private Collider[] _colliders;
    private Rigidbody _body;
    private RigidbodyInterpolation _interpolation;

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

    private void SetColliders(bool enabled)
    {
        foreach (Collider target in _colliders)
            target.enabled = enabled;
    }
}
