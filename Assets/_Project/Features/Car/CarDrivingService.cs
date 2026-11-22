using UnityEngine;

public class CarDrivingService
{
    private const float DirectionChangeSpeed = 0.5f;
    private const float LuggingSpeedFraction = 0.5f;

    private readonly ICarInput _input;
    private readonly CarConfig _config;
    private readonly CarGearboxService _gearbox;
    private float _steer;

    public CarDrivingService(ICarInput input, CarConfig config, CarGearboxService gearbox)
    {
        _input = input;
        _config = config;
        _gearbox = gearbox;
    }

    public bool IsDriven { get; set; }
    public float SpeedKmh { get; private set; }

    public float SpeedometerKmh =>
        Mathf.Clamp(SpeedKmh, 0f, Mathf.Min(_config.SpeedometerMaxKmh, _config.MaxSpeedKmh));

    public CarCommand Tick(float forwardSpeed, float deltaTime)
    {
        float throttle = IsDriven ? _input.Throttle : 0f;
        float steerInput = IsDriven ? _input.Steer : 0f;
        float signedKmh = forwardSpeed * 3.6f;
        float speedKmh = Mathf.Abs(signedKmh);
        SpeedKmh = speedKmh;

        int gear = _gearbox.CurrentGear;
        float motor = 0f;
        float brake = 0f;

        if (!IsDriven)
        {
            brake = _config.ParkingBrakeTorque;
        }
        else if (throttle < 0f)
        {
            brake = -throttle * _config.BrakeTorque;
        }
        else if (gear == CarGearboxService.Reverse)
        {
            if (throttle > 0f && forwardSpeed > DirectionChangeSpeed)
                brake = throttle * _config.BrakeTorque;
            else if (throttle > 0f && -signedKmh < _config.MaxReverseSpeedKmh)
                motor = -throttle * _config.MotorTorque * _config.ReverseTorqueFactor;
            else
                brake = _config.EngineBrakeTorque;
        }
        else if (gear > 0)
        {
            float gearMaxKmh = GearMaxKmh(gear);

            if (throttle > 0f && forwardSpeed < -DirectionChangeSpeed)
                brake = throttle * _config.BrakeTorque;
            else if (throttle > 0f && signedKmh < gearMaxKmh)
                motor = throttle * _config.MotorTorque * GearTorque(gear, signedKmh);
            else
                brake = _config.EngineBrakeTorque;
        }

        if (IsDriven && _input.HandbrakeHeld)
        {
            motor = 0f;
            brake = _config.HandbrakeTorque;
        }

        float speedFactor = Mathf.Clamp01(speedKmh / _config.MaxSpeedKmh);
        float steerLimit = Mathf.Lerp(_config.MaxSteerAngle, _config.HighSpeedSteerAngle, speedFactor);
        _steer = Mathf.MoveTowards(_steer, steerInput * steerLimit, _config.SteerSpeed * deltaTime);

        return new CarCommand(motor, brake, _steer);
    }

    private float GearMaxKmh(int gear) =>
        _config.MaxSpeedKmh * _config.GearSpeedFractions[gear - 1];

    private float GearTorque(int gear, float signedKmh)
    {
        float factor = _config.GearTorqueFactors[gear - 1];

        if (gear > 1 && signedKmh < GearMaxKmh(gear - 1) * LuggingSpeedFraction)
            factor *= _config.LuggingTorqueFactor;

        return factor;
    }
}
