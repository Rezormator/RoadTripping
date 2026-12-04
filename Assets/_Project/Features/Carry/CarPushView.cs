using UnityEngine;
using Zenject;

public class CarPushView : MonoBehaviour
{
    [SerializeField] private Transform viewPoint;
    [SerializeField] private float reach = 1.5f;
    [SerializeField] private LayerMask mask = ~0;

    private CarPushService _push;

    [Inject]
    public void Construct(CarPushService push)
    {
        _push = push;
    }

    private void Update()
    {
        if (_push == null)
            return;

        _push.Target = Physics.Raycast(viewPoint.position, viewPoint.forward, out RaycastHit hit, reach, mask, QueryTriggerInteraction.Ignore)
            ? hit.collider.GetComponentInParent<CarPushable>()
            : null;

        if (_push.PushPressed)
            _push.Target.Push(Vector3.ProjectOnPlane(viewPoint.forward, Vector3.up).normalized);
    }
}
