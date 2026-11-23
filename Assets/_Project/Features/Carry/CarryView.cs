using UnityEngine;
using Zenject;

public class CarryView : MonoBehaviour
{
    [SerializeField] private Transform viewPoint;
    [SerializeField] private float dropAhead = 0.5f;
    [SerializeField] private float wallGap = 0.15f;
    [SerializeField] private float seatDropHeight = 0.3f;
    [SerializeField] private float tapTime = 0.2f;
    [SerializeField] private float chargeTime = 1f;
    [SerializeField] private float minThrowSpeed = 3f;
    [SerializeField] private float maxThrowSpeed = 12f;
    [SerializeField] private float pullBack = 0.15f;
    [SerializeField] private LayerMask mask = ~0;

    private CarryService _carry;
    private Carryable _attached;
    private Vector3 _holdPosition;
    private Transform _body;
    private Vector3 _standPosition;

    [Inject]
    public void Construct(CarryService carry)
    {
        _carry = carry;
    }

    private void Awake()
    {
        _holdPosition = transform.localPosition;
        _body = transform.root;
    }

    private void Update()
    {
        if (_carry == null)
            return;

        if (_carry.MustDrop)
        {
            _attached = null;
            _carry.Release().Drop(_standPosition + Vector3.up * seatDropHeight, Vector3.zero);
            return;
        }

        if (_carry.CanUseHands)
            _standPosition = _body.position;

        if (_carry.Held != null && _carry.Held != _attached)
        {
            _attached = _carry.Held;
            _attached.Attach(transform);
        }

        _carry.Tick(Time.deltaTime);
        transform.localPosition = _holdPosition + Vector3.back * (pullBack * Charge());

        if (!_carry.DropReleased)
            return;

        float charge = Charge();
        Carryable item = _carry.Release();
        Vector3 velocity = charge > 0f ? viewPoint.forward * Mathf.Lerp(minThrowSpeed, maxThrowSpeed, charge) : Vector3.zero;
        item.Drop(DropPosition(item.transform.position + FlatForward() * dropAhead), velocity);
        _attached = null;
        transform.localPosition = _holdPosition;
    }

    private float Charge()
    {
        if (_carry.DropHoldTime < tapTime)
            return 0f;

        return Mathf.Clamp01((_carry.DropHoldTime - tapTime) / Mathf.Max(chargeTime - tapTime, 0.01f));
    }

    private Vector3 FlatForward() => Vector3.ProjectOnPlane(viewPoint.forward, Vector3.up).normalized;

    private Vector3 DropPosition(Vector3 target)
    {
        if (Physics.Linecast(viewPoint.position, target, out RaycastHit hit, mask, QueryTriggerInteraction.Ignore))
            return hit.point + hit.normal * wallGap;

        return target;
    }
}
