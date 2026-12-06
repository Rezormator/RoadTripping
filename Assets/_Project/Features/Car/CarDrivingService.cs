using UnityEngine;

public class CarDrivingService
{
    private const float DirectionChangeSpeed = 0.5f;
    private const float LuggingSpeedFraction = 0.5f;

    private readonly ICarInput _input;
    private readonly CarConfig _config;
    private readonly CarGearboxService _gearbox;
    private readonly CarEngineService _engine;
    private readonly GearboxConfig _gearboxConfig;
    private float _steer;

    public CarDrivingService(ICarInput input, CarConfig config, CarGearboxService gearbox, CarEngineService engine, GearboxConfig gearboxConfig)
    {
        _input = input;
        _config = config;
        _gearbox = gearbox;
        _engine = engine;
        _gearboxConfig = gearboxConfig;
    }

    public bool IsDriven { get; set; }
    public float SpeedKmh { get; private set; }
    public float Revs { get; private set; }
    public bool HandbrakeEngaged { get; private set; } = true;
    public bool CanBePushed => !IsDriven && !HandbrakeEngaged;

    public float SpeedometerKmh =>
        Mathf.Clamp(SpeedKmh, 0f, Mathf.Min(_config.SpeedometerMaxKmh, _gearboxConfig.TopSpeedKmh));

    public void UpdateHandbrake()
    {
        if (IsDriven && _input.HandbrakePressed)
            HandbrakeEngaged = !HandbrakeEngaged;
    }

    public CarCommand Tick(float forwardSpeed, float deltaTime)
    {
        float throttle = IsDriven ? _input.Throttle : 0f;
        if (!_engine.IsRunning)
            throttle = Mathf.Min(throttle, 0f);

        float steerInput = IsDriven ? _input.Steer : 0f;
        float signedKmh = forwardSpeed * 3.6f;
        float speedKmh = Mathf.Abs(signedKmh);
        SpeedKmh = speedKmh;

        int gear = _gearbox.CurrentGear;
        float motor = 0f;
        float brake = 0f;

        if (!IsDriven)
        {
            brake = HandbrakeEngaged ? _config.ParkingBrakeTorque : 0f;
        }
        else if (throttle < 0f)
        {
            brake = -throttle * _config.BrakeTorque;
        }
        else if (gear == CarGearboxService.Reverse)
        {
            if (throttle > 0f && forwardSpeed > DirectionChangeSpeed)
                brake = throttle * _config.BrakeTorque;
            else if (throttle > 0f && -signedKmh < _gearboxConfig.ReverseMaxSpeedKmh)
                motor = -throttle * _config.MotorTorque * _gearboxConfig.ReverseTorqueFactor;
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

        Revs = _engine.IsRunning ? TargetRevs(gear, speedKmh, Mathf.Max(throttle, 0f)) : 0f;

        if (IsDriven && HandbrakeEngaged)
        {
            motor = 0f;
            brake = _config.HandbrakeTorque;
        }

        float speedFactor = Mathf.Clamp01(speedKmh / _gearboxConfig.TopSpeedKmh);
        float steerLimit = Mathf.Lerp(_config.MaxSteerAngle, _config.HighSpeedSteerAngle, speedFactor);
        _steer = Mathf.MoveTowards(_steer, steerInput * steerLimit, _config.SteerSpeed * deltaTime);

        return new CarCommand(motor, brake, _steer);
    }

    private float TargetRevs(int gear, float speedKmh, float throttle)
    {
        if (gear == CarGearboxService.Neutral || HandbrakeEngaged)
            return throttle;

        float maxKmh = gear == CarGearboxService.Reverse ? _gearboxConfig.ReverseMaxSpeedKmh : GearMaxKmh(gear);
        return Mathf.Max(Mathf.Clamp01(speedKmh / maxKmh), throttle * _config.LaunchRevs);
    }

    private float GearMaxKmh(int gear) =>
        _gearboxConfig.Gears[gear - 1].MaxSpeedKmh;

    private float GearTorque(int gear, float signedKmh)
    {
        float factor = _gearboxConfig.Gears[gear - 1].TorqueFactor;

        if (gear > 1 && signedKmh < GearMaxKmh(gear - 1) * LuggingSpeedFraction)
            factor *= _gearboxConfig.LuggingTorqueFactor;

        return factor;
    }
}
