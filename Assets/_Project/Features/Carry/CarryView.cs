using UnityEngine;
using Zenject;

public class CarryView : MonoBehaviour
{
    [SerializeField] private Transform viewPoint;
    [SerializeField] private float dropDistance = 1.2f;
    [SerializeField] private float wallGap = 0.3f;
    [SerializeField] private float groundSearch = 3f;
    [SerializeField] private LayerMask groundMask = ~0;

    private CarryService _carry;
    private Carryable _attached;

    [Inject]
    public void Construct(CarryService carry)
    {
        _carry = carry;
    }

    private void Update()
    {
        if (_carry == null)
            return;

        if (_carry.Held != null && _carry.Held != _attached)
        {
            _attached = _carry.Held;
            _attached.Attach(transform);
        }

        if (!_carry.WantsDrop || !TryFindDropPoint(_carry.Held, out Vector3 position, out Quaternion rotation))
            return;

        _attached = null;
        _carry.Release().Detach(position, rotation);
    }

    private bool TryFindDropPoint(Carryable item, out Vector3 position, out Quaternion rotation)
    {
        Vector3 forward = Vector3.ProjectOnPlane(viewPoint.forward, Vector3.up).normalized;
        rotation = Quaternion.LookRotation(forward, Vector3.up);
        position = default;

        float distance = dropDistance;
        if (Physics.Raycast(viewPoint.position, forward, out RaycastHit wall, dropDistance + wallGap, groundMask, QueryTriggerInteraction.Ignore))
            distance = wall.distance - wallGap;

        if (distance <= 0f)
            return false;

        Vector3 above = viewPoint.position + forward * distance;
        if (!Physics.Raycast(above, Vector3.down, out RaycastHit ground, groundSearch, groundMask, QueryTriggerInteraction.Ignore))
            return false;

        position = ground.point + Vector3.up * item.HeightAbovePivot();
        return true;
    }
}
