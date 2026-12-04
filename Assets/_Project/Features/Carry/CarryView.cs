using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class CarryView : MonoBehaviour
{
    [SerializeField] private Transform viewPoint;
    [SerializeField] private Transform leftHand;
    [SerializeField] private Transform rightHand;
    [SerializeField] private Transform bothHands;
    [SerializeField] private float dropAhead = 0.5f;
    [SerializeField] private float wallGap = 0.15f;
    [SerializeField] private float tapTime = 0.2f;
    [SerializeField] private float chargeTime = 1f;
    [SerializeField] private float minThrowSpeed = 3f;
    [SerializeField] private float maxThrowSpeed = 12f;
    [SerializeField] private float pullBack = 0.15f;
    [SerializeField] private LayerMask mask = ~0;

    private readonly Dictionary<Carryable, Transform> _attached = new();
    private readonly List<Carryable> _released = new();
    private CarryService _carry;
    private IPlayerSeating _seating;
    private Transform[] _anchors;
    private Vector3[] _rests;

    [Inject]
    public void Construct(CarryService carry, IPlayerSeating seating)
    {
        _carry = carry;
        _seating = seating;
    }

    private void Awake()
    {
        _anchors = new[] { leftHand, rightHand, bothHands };
        _rests = new Vector3[_anchors.Length];
        for (int i = 0; i < _anchors.Length; i++)
            _rests[i] = _anchors[i].localPosition;
    }

    private void Update()
    {
        if (_carry == null)
            return;

        SyncHands();
        SetItemsVisible(!_seating.IsSeated);
        _carry.Tick(Time.deltaTime);
        PullBack(Charge());

        if (!_carry.DropReleased)
            return;

        float charge = Charge();
        Carryable item = _carry.Release();
        _attached.Remove(item);
        Vector3 velocity = charge > 0f ? viewPoint.forward * Mathf.Lerp(minThrowSpeed, maxThrowSpeed, charge) : Vector3.zero;
        item.Drop(DropPosition(item.transform.position + FlatForward() * dropAhead), velocity);
        PullBack(0f);
    }

    private void SyncHands()
    {
        _released.Clear();
        foreach (Carryable item in _attached.Keys)
            if (_carry.Get(Hand.Left) != item && _carry.Get(Hand.Right) != item)
                _released.Add(item);

        foreach (Carryable item in _released)
            _attached.Remove(item);

        if (_carry.HasLargeItem)
        {
            Attach(_carry.Get(Hand.Left), bothHands, false);
            return;
        }

        Attach(_carry.Get(Hand.Left), leftHand, true);
        Attach(_carry.Get(Hand.Right), rightHand, false);
    }

    private void PullBack(float charge)
    {
        Transform active = _carry.HasLargeItem ? bothHands : _carry.Active == Hand.Left ? leftHand : rightHand;
        for (int i = 0; i < _anchors.Length; i++)
            _anchors[i].localPosition = _rests[i] + (_anchors[i] == active ? Vector3.back * (pullBack * charge) : Vector3.zero);
    }

    private void SetItemsVisible(bool visible)
    {
        foreach (Carryable item in _attached.Keys)
            if (item.gameObject.activeSelf != visible)
                item.gameObject.SetActive(visible);
    }

    private void Attach(Carryable item, Transform anchor, bool mirrored)
    {
        if (item == null || (_attached.TryGetValue(item, out Transform current) && current == anchor))
            return;

        _attached[item] = anchor;
        item.Attach(anchor, mirrored);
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
