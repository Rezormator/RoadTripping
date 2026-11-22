using System;
using UnityEngine;
using Zenject;

[RequireComponent(typeof(Rigidbody))]
public class CarView : MonoBehaviour, ILoopTraveler
{
    [Serializable]
    private class Wheel
    {
        public WheelCollider collider;
        public string visualName;
        public bool steer;
        public bool drive;

        [NonSerialized] public Transform visual;
        [NonSerialized] public Quaternion rotationOffset;
        [NonSerialized] public Vector3 pivotOffset;
    }

    private class PivotPart
    {
        public Transform part;
        public Vector3 pivot;
        public Vector3 restPosition;
        public Quaternion restRotation;
    }

    [SerializeField] private Wheel[] wheels;
    [SerializeField] private string steeringWheelName = "SteeringWheel";
    [SerializeField] private string speedometerNeedleName = "Needle_Speedometer";
    [SerializeField] private string shiftKnobName = "ShiftKnob";
    [SerializeField] private string handbrakeLeverName = "Brake";

    private Rigidbody _body;
    private CarDrivingService _driving;
    private CarGearboxService _gearbox;
    private CarEngineService _engine;
    private CarConfig _config;
    private GearboxConfig _gearboxConfig;
    private float _steerAngle;
    private Transform _steeringWheel;
    private Quaternion _steeringWheelRest;
    private Transform _speedometerNeedle;
    private Quaternion _speedometerNeedleRest;
    private PivotPart _shiftKnob;
    private PivotPart _handbrakeLever;
    private float _handbrakeAngle;

    [Inject]
    public void Construct(CarDrivingService driving, CarGearboxService gearbox, CarEngineService engine,
                          CarConfig config, GearboxConfig gearboxConfig)
    {
        _driving = driving;
        _gearbox = gearbox;
        _engine = engine;
        _config = config;
        _gearboxConfig = gearboxConfig;
    }

    private void Start()
    {
        _body = GetComponent<Rigidbody>();
        _body.centerOfMass = WheelbaseCenter() + _config.CenterOfMass;

        foreach (Wheel wheel in wheels)
            BindVisual(wheel);

        _steeringWheel = FindChild(transform, steeringWheelName);
        if (_steeringWheel != null)
            _steeringWheelRest = _steeringWheel.localRotation;

        _speedometerNeedle = FindChild(transform, speedometerNeedleName);
        if (_speedometerNeedle != null)
            _speedometerNeedleRest = _speedometerNeedle.localRotation;

        _shiftKnob = BindPivotPart(shiftKnobName, BottomCenterInCarSpace);
        _handbrakeLever = BindPivotPart(handbrakeLeverName, part => transform.InverseTransformPoint(part.position));
        _handbrakeAngle = _driving.HandbrakeEngaged ? _config.HandbrakeLeverAngle : 0f;
    }

    private void Update()
    {
        if (_gearbox == null)
            return;

        _gearbox.Tick(_driving.IsDriven);
        _engine.Tick(_driving.IsDriven);
        _driving.UpdateHandbrake();
    }

    private void FixedUpdate()
    {
        if (_driving == null || _body == null)
            return;

        float forwardSpeed = Vector3.Dot(_body.linearVelocity, transform.forward);
        CarCommand command = _driving.Tick(forwardSpeed, Time.fixedDeltaTime);
        _steerAngle = command.SteerAngle;

        if (command.MotorTorque != 0f)
            _body.WakeUp();

        foreach (Wheel wheel in wheels)
        {
            wheel.collider.brakeTorque = command.BrakeTorque;
            wheel.collider.motorTorque = wheel.drive ? command.MotorTorque : 0f;

            if (wheel.steer)
                wheel.collider.steerAngle = command.SteerAngle;
        }
    }

    private void LateUpdate()
    {
        if (_config == null)
            return;

        foreach (Wheel wheel in wheels)
        {
            if (wheel.visual == null)
                continue;

            wheel.collider.GetWorldPose(out Vector3 position, out Quaternion rotation);
            wheel.visual.SetPositionAndRotation(position + rotation * wheel.pivotOffset,
                                                rotation * wheel.rotationOffset);
        }

        if (_steeringWheel != null)
            _steeringWheel.localRotation = _steeringWheelRest *
                Quaternion.AngleAxis(-_steerAngle * _config.SteeringWheelRatio, Vector3.forward);

        if (_speedometerNeedle != null && _driving != null)
        {
            float needleAngle = (_driving.SpeedometerKmh - _config.SpeedometerModelKmh) * _config.SpeedometerDegreesPerKmh;
            _speedometerNeedle.localRotation = _speedometerNeedleRest * Quaternion.AngleAxis(needleAngle, Vector3.forward);
        }

        if (_shiftKnob != null)
        {
            Vector2 knob = _gearbox.KnobPosition * _gearboxConfig.ShiftKnobTiltAngle;
            ApplyPivotPart(_shiftKnob, Quaternion.Euler(knob.y, 0f, -knob.x));
        }

        if (_handbrakeLever != null)
        {
            float target = _driving.HandbrakeEngaged ? _config.HandbrakeLeverAngle : 0f;
            _handbrakeAngle = Mathf.MoveTowards(_handbrakeAngle, target, _config.HandbrakeLeverSpeed * Time.deltaTime);
            ApplyPivotPart(_handbrakeLever, Quaternion.Euler(-_handbrakeAngle, 0f, 0f));
        }
    }

    private PivotPart BindPivotPart(string partName, Func<Transform, Vector3> pivotOf)
    {
        Transform part = FindChild(transform, partName);
        if (part == null)
            return null;

        return new PivotPart
        {
            part = part,
            pivot = pivotOf(part),
            restPosition = transform.InverseTransformPoint(part.position),
            restRotation = Quaternion.Inverse(transform.rotation) * part.rotation
        };
    }

    private void ApplyPivotPart(PivotPart pivotPart, Quaternion tilt)
    {
        Vector3 position = pivotPart.pivot + tilt * (pivotPart.restPosition - pivotPart.pivot);
        pivotPart.part.SetPositionAndRotation(transform.TransformPoint(position),
                                              transform.rotation * tilt * pivotPart.restRotation);
    }

    private Vector3 BottomCenterInCarSpace(Transform part)
    {
        Bounds bounds = BoundsInCarSpace(part);
        return new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
    }

    private Bounds BoundsInCarSpace(Transform part)
    {
        Renderer renderer = part.GetComponentInChildren<Renderer>();
        Bounds local = renderer.localBounds;
        Bounds result = new Bounds(ToCarSpace(renderer.transform, local.center), Vector3.zero);

        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
            result.Encapsulate(ToCarSpace(renderer.transform, local.center + Vector3.Scale(local.extents, corner)));
        }

        return result;
    }

    private Vector3 ToCarSpace(Transform space, Vector3 point) =>
        transform.InverseTransformPoint(space.TransformPoint(point));

    public Vector3 Position => transform.position;

    public void Shift(Vector3 offset)
    {
        Rigidbody body = _body != null ? _body : GetComponent<Rigidbody>();
        body.position += offset;
        transform.position += offset;
    }

    private Vector3 WheelbaseCenter()
    {
        if (wheels.Length == 0)
            return Vector3.zero;

        Vector3 sum = Vector3.zero;
        foreach (Wheel wheel in wheels)
            sum += transform.InverseTransformPoint(wheel.collider.transform.position);

        Vector3 center = sum / wheels.Length;
        return new Vector3(center.x, 0f, center.z);
    }

    private void BindVisual(Wheel wheel)
    {
        wheel.visual = FindChild(transform, wheel.visualName);
        if (wheel.visual == null)
            return;

        Quaternion toWheelSpace = Quaternion.Inverse(wheel.collider.transform.rotation);
        Vector3 meshCenter = wheel.visual.GetComponentInChildren<Renderer>().bounds.center;

        wheel.rotationOffset = toWheelSpace * wheel.visual.rotation;
        wheel.pivotOffset = toWheelSpace * (wheel.visual.position - meshCenter);
    }

    private static Transform FindChild(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name.Trim() == name)
                return child;

            Transform found = FindChild(child, name);
            if (found != null)
                return found;
        }

        return null;
    }
}
