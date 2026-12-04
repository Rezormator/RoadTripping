using System;
using UnityEngine;
using UnityEngine.Rendering;
using Zenject;

[RequireComponent(typeof(Rigidbody))]
public class Carryable : MonoBehaviour, IInteractable
{
    private const int HeldItemLayer = 10;

    [SerializeField] private Vector3 holdPosition;
    [SerializeField] private Vector3 holdRotation;

    private CarryService _carry;
    private Collider[] _colliders;
    private Renderer[] _renderers;
    private ShadowCastingMode[] _shadows;
    private Transform[] _parts;
    private int[] _layers;
    private Rigidbody _body;
    private RigidbodyInterpolation _interpolation;
    private IPickupBlocker _blocker;

    public event Action Attached;

    private bool Blocked => _blocker != null && _blocker.BlocksPickup;

    public string HintKey => _carry != null && _carry.CanPickUp && !Blocked ? "hint.pickup" : null;

    [Inject]
    public void Construct(CarryService carry)
    {
        _carry = carry;
    }

    private void Awake()
    {
        _colliders = GetComponentsInChildren<Collider>();
        _renderers = GetComponentsInChildren<Renderer>();
        _shadows = new ShadowCastingMode[_renderers.Length];
        for (int i = 0; i < _renderers.Length; i++)
            _shadows[i] = _renderers[i].shadowCastingMode;
        _parts = GetComponentsInChildren<Transform>();
        _layers = new int[_parts.Length];
        for (int i = 0; i < _parts.Length; i++)
            _layers[i] = _parts[i].gameObject.layer;
        _body = GetComponent<Rigidbody>();
        _interpolation = _body.interpolation;
        _blocker = GetComponent<IPickupBlocker>();
    }

    public void Interact()
    {
        if (!Blocked)
            _carry?.PickUp(this);
    }

    public void Attach(Transform hand)
    {
        _body.isKinematic = true;
        _body.interpolation = RigidbodyInterpolation.None;
        SetColliders(false);
        SetHeld(true);
        transform.SetParent(hand, false);
        transform.localPosition = holdPosition;
        transform.localRotation = Quaternion.Euler(holdRotation);
        Attached?.Invoke();
    }

    public void Drop(Vector3 position, Vector3 velocity)
    {
        transform.SetParent(null, true);
        transform.position = position;
        SetColliders(true);
        SetHeld(false);
        _body.interpolation = _interpolation;
        _body.isKinematic = false;
        _body.linearVelocity = velocity;
        _body.angularVelocity = Vector3.zero;
    }

    public void Place(Transform parent, Vector3 position, Quaternion rotation)
    {
        transform.SetParent(parent, true);
        transform.SetPositionAndRotation(position, rotation);
        SetColliders(true);
        SetHeld(false);
        _body.isKinematic = true;
    }

    private void SetHeld(bool held)
    {
        for (int i = 0; i < _renderers.Length; i++)
            _renderers[i].shadowCastingMode = held ? ShadowCastingMode.Off : _shadows[i];

        for (int i = 0; i < _parts.Length; i++)
            _parts[i].gameObject.layer = held ? HeldItemLayer : _layers[i];
    }

    private void SetColliders(bool enabled)
    {
        foreach (Collider target in _colliders)
            target.enabled = enabled;
    }
}
