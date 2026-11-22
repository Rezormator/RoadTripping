public class CarLightsService
{
    private readonly ICarInput _input;
    private readonly CarDrivingService _driving;
    private readonly CarEngineService _engine;
    private readonly CarGearboxService _gearbox;
    private readonly CarConfig _config;

    public CarLightsService(ICarInput input, CarDrivingService driving, CarEngineService engine,
                            CarGearboxService gearbox, CarConfig config)
    {
        _input = input;
        _driving = driving;
        _engine = engine;
        _gearbox = gearbox;
        _config = config;
    }

    public bool HeadlightsOn { get; private set; }

    private bool IsBraking => _driving.IsDriven && _input.Throttle < 0f;

    private bool IsReversing => _driving.IsDriven && _gearbox.CurrentGear == CarGearboxService.Reverse;

    public float FrontLevel => HeadlightsOn ? PowerFactor : 0f;

    public float RearLevel => IsBraking || IsReversing ? PowerFactor : 0f;

    private float PowerFactor => _engine.IsRunning ? 1f : _config.BatteryLightFactor;

    public void Tick()
    {
        if (_driving.IsDriven && _input.HeadlightsPressed)
            HeadlightsOn = !HeadlightsOn;
    }
}
