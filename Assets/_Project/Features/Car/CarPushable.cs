using UnityEngine;
using Zenject;

[RequireComponent(typeof(Rigidbody))]
public class CarPushable : MonoBehaviour
{
    private const float MinAlignment = 0.3f;

    private CarDrivingService _driving;
    private CarConfig _config;
    private Rigidbody _body;

    public bool CanBePushed => _driving != null && _driving.CanBePushed;

    [Inject]
    public void Construct(CarDrivingService driving, CarConfig config)
    {
        _driving = driving;
        _config = config;
    }

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        if (!CanBePushed)
            return;

        Vector3 velocity = Vector3.ProjectOnPlane(_body.linearVelocity, Vector3.up);
        float speed = velocity.magnitude;
        if (speed <= 0f)
            return;

        float slowdown = Mathf.Min(speed, _config.RollingDeceleration * Time.fixedDeltaTime);
        _body.AddForce(-velocity / speed * slowdown, ForceMode.VelocityChange);
    }

    public void Push(Vector3 direction)
    {
        if (!CanBePushed)
            return;

        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        float alignment = Vector3.Dot(direction, forward);
        if (Mathf.Abs(alignment) < MinAlignment)
            return;

        Vector3 axis = forward * Mathf.Sign(alignment);
        float speed = Vector3.Dot(_body.linearVelocity, axis);
        if (speed >= _config.PushSpeed)
            return;

        _body.WakeUp();
        _body.AddForce(axis * (_config.PushSpeed - speed), ForceMode.VelocityChange);
    }
}
