public class CarFuelService
{
    private readonly CarFuelTank _tank;
    private readonly CarEngineService _engine;
    private readonly CarDrivingService _driving;
    private readonly CarConfig _config;

    public CarFuelService(CarFuelTank tank, CarEngineService engine, CarDrivingService driving, CarConfig config)
    {
        _tank = tank;
        _engine = engine;
        _driving = driving;
        _config = config;
    }

    public void Tick(float deltaTime)
    {
        if (!_engine.IsRunning)
            return;

        float hours = deltaTime / 3600f;
        float scale = _config.FuelConsumptionScale;
        float distanceKm = _driving.SpeedKmh * hours;
        _tank.Consume((_config.IdleFuelPerHour * hours + _config.FuelPer100Km * distanceKm / 100f) * scale);
    }
}
