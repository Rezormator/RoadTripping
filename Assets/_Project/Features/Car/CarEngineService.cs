public class CarEngineService
{
    private readonly ICarInput _input;

    public CarEngineService(ICarInput input)
    {
        _input = input;
    }

    public bool IsRunning { get; private set; }

    public void Tick(bool isDriven)
    {
        if (isDriven && _input.EnginePressed)
            IsRunning = !IsRunning;
    }
}
