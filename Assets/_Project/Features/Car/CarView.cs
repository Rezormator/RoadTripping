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

    [SerializeField] private Wheel[] wheels;
    [SerializeField] private string steeringWheelName = "SteeringWheel";
    [SerializeField] private string speedometerNeedleName = "Needle_Speedometer";
    [SerializeField] private string shiftKnobName = "ShiftKnob";

    private Rigidbody _body;
    private CarDrivingService _driving;
    private CarGearboxService _gearbox;
    private CarConfig _config;
    private GearboxConfig _gearboxConfig;
    private float _steerAngle;
    private Transform _steeringWheel;
    private Quaternion _steeringWheelRest;
    private Transform _speedometerNeedle;
    private Quaternion _speedometerNeedleRest;
    private Transform _shiftKnob;
    private Vector3 _shiftKnobRestPosition;
    private Quaternion _shiftKnobRestRotation;
    private Vector3 _shiftKnobPivot;

    [Inject]
    public void Construct(CarDrivingService driving, CarGearboxService gearbox, CarConfig config, GearboxConfig gearboxConfig)
    {
        _driving = driving;
        _gearbox = gearbox;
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

        _shiftKnob = FindChild(transform, shiftKnobName);
        if (_shiftKnob != null)
            BindShiftKnob();
    }

    private void Update()
    {
        if (_gearbox != null)
            _gearbox.Tick(_driving.IsDriven);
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

        if (_shiftKnob != null && _gearbox != null)
            UpdateShiftKnob();
    }

    private void BindShiftKnob()
    {
        Bounds bounds = _shiftKnob.GetComponentInChildren<Renderer>().bounds;
        Vector3 basePoint = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

        _shiftKnobPivot = transform.InverseTransformPoint(basePoint);
        _shiftKnobRestPosition = transform.InverseTransformPoint(_shiftKnob.position);
        _shiftKnobRestRotation = Quaternion.Inverse(transform.rotation) * _shiftKnob.rotation;
    }

    private void UpdateShiftKnob()
    {
        Vector2 knob = _gearbox.KnobPosition * _gearboxConfig.ShiftKnobTiltAngle;
        Quaternion tilt = Quaternion.Euler(knob.y, 0f, -knob.x);
        Vector3 position = _shiftKnobPivot + tilt * (_shiftKnobRestPosition - _shiftKnobPivot);

        _shiftKnob.SetPositionAndRotation(transform.TransformPoint(position),
                                          transform.rotation * tilt * _shiftKnobRestRotation);
    }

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
