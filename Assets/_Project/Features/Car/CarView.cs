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
        public Transform visual;
        public bool steer;
        public bool drive;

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
    [SerializeField] private Transform steeringWheel;
    [SerializeField] private Transform speedometerNeedle;
    [SerializeField] private Transform fuelNeedle;
    [SerializeField] private Transform shiftKnob;
    [SerializeField] private Transform handbrakeLever;
    [SerializeField] private Transform ignitionKey;

    private Rigidbody _body;
    private CarDrivingService _driving;
    private CarGearboxService _gearbox;
    private CarEngineService _engine;
    private CarFuelService _fuel;
    private CarFuelTank _fuelTank;
    private CarConfig _config;
    private GearboxConfig _gearboxConfig;
    private float _steerAngle;
    private Quaternion _steeringWheelRest;
    private Quaternion _speedometerNeedleRest;
    private Quaternion _fuelNeedleRest;
    private PivotPart _shiftKnob;
    private PivotPart _handbrakeLever;
    private float _handbrakeAngle;
    private PivotPart _ignitionKey;
    private float _keyAngle;
    private float _keyStartTimer;
    private bool _wasRunning;

    [Inject]
    public void Construct(CarDrivingService driving, CarGearboxService gearbox, CarEngineService engine,
                          CarFuelService fuel, CarFuelTank fuelTank, CarConfig config, GearboxConfig gearboxConfig)
    {
        _driving = driving;
        _gearbox = gearbox;
        _engine = engine;
        _fuel = fuel;
        _fuelTank = fuelTank;
        _config = config;
        _gearboxConfig = gearboxConfig;
    }

    private void Start()
    {
        _body = GetComponent<Rigidbody>();
        _body.centerOfMass = WheelbaseCenter() + _config.CenterOfMass;

        foreach (Wheel wheel in wheels)
            BindVisual(wheel);

        if (steeringWheel != null)
            _steeringWheelRest = steeringWheel.localRotation;

        if (speedometerNeedle != null)
            _speedometerNeedleRest = speedometerNeedle.localRotation;

        if (fuelNeedle != null)
            _fuelNeedleRest = fuelNeedle.localRotation;

        _shiftKnob = BindPivotPart(shiftKnob, BottomCenterInCarSpace);
        _handbrakeLever = BindPivotPart(handbrakeLever, part => transform.InverseTransformPoint(part.position));
        _handbrakeAngle = _driving.HandbrakeEngaged ? _config.HandbrakeLeverAngle : 0f;
        _ignitionKey = BindPivotPart(ignitionKey, part => RendererBounds.InSpace(transform, part.GetComponentInChildren<Renderer>()).center);
        _wasRunning = _engine.IsRunning;
        _keyAngle = _wasRunning ? _config.KeyOnAngle : 0f;
    }

    private void Update()
    {
        if (_gearbox == null)
            return;

        _gearbox.Tick(_driving.IsDriven);
        _engine.Tick(_driving.IsDriven);
        _fuel.Tick(Time.deltaTime);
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

        if (steeringWheel != null)
            steeringWheel.localRotation = _steeringWheelRest *
                Quaternion.AngleAxis(-_steerAngle * _config.SteeringWheelRatio, Vector3.forward);

        if (speedometerNeedle != null && _driving != null)
        {
            float needleAngle = (_driving.SpeedometerKmh - _config.SpeedometerModelKmh) * _config.SpeedometerDegreesPerKmh;
            speedometerNeedle.localRotation = _speedometerNeedleRest * Quaternion.AngleAxis(needleAngle, Vector3.forward);
        }

        if (fuelNeedle != null && _fuelTank != null)
        {
            float fuelAngle = (_fuelTank.Level - _config.FuelNeedleModelLevel) * _config.FuelNeedleSweep;
            fuelNeedle.localRotation = _fuelNeedleRest * Quaternion.AngleAxis(fuelAngle, Vector3.forward);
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

        if (_ignitionKey != null)
            UpdateIgnitionKey();
    }

    private void UpdateIgnitionKey()
    {
        bool running = _engine.IsRunning;
        if (running && !_wasRunning)
            _keyStartTimer = _config.KeyStartHold;

        _wasRunning = running;
        _keyStartTimer = Mathf.Max(_keyStartTimer - Time.deltaTime, 0f);

        float target = _keyStartTimer > 0f ? _config.KeyStartAngle : running ? _config.KeyOnAngle : 0f;
        _keyAngle = Mathf.MoveTowards(_keyAngle, target, _config.KeySpeed * Time.deltaTime);
        ApplyPivotPart(_ignitionKey, Quaternion.AngleAxis(_keyAngle, Vector3.forward));
    }

    private PivotPart BindPivotPart(Transform part, Func<Transform, Vector3> pivotOf)
    {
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
        Bounds bounds = RendererBounds.InSpace(transform, part.GetComponentInChildren<Renderer>());
        return new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
    }

    public Vector3 Position => transform.position;
    public Quaternion Rotation => transform.rotation;
    public Vector3 Velocity => Body.linearVelocity;

    public void Teleport(Vector3 position, Quaternion rotation, Vector3 velocity)
    {
        Rigidbody body = Body;
        Quaternion turn = rotation * Quaternion.Inverse(transform.rotation);
        body.position = position;
        body.rotation = rotation;
        transform.SetPositionAndRotation(position, rotation);
        body.linearVelocity = velocity;
        body.angularVelocity = turn * body.angularVelocity;
    }

    private Rigidbody Body => _body != null ? _body : GetComponent<Rigidbody>();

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
        if (wheel.visual == null)
            return;

        Quaternion toWheelSpace = Quaternion.Inverse(wheel.collider.transform.rotation);
        Vector3 meshCenter = wheel.visual.GetComponentInChildren<Renderer>().bounds.center;

        wheel.rotationOffset = toWheelSpace * wheel.visual.rotation;
        wheel.pivotOffset = toWheelSpace * (wheel.visual.position - meshCenter);
    }
}
