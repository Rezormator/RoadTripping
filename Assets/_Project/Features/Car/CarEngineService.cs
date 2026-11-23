public class CarEngineService
{
    private readonly ICarInput _input;
    private readonly CarFuelTank _tank;

    public CarEngineService(ICarInput input, CarFuelTank tank)
    {
        _input = input;
        _tank = tank;
    }

    public bool IsRunning { get; private set; }

    public void Tick(bool isDriven)
    {
        if (_tank.IsEmpty)
            IsRunning = false;
        else if (isDriven && _input.EnginePressed)
            IsRunning = !IsRunning;
    }
}
