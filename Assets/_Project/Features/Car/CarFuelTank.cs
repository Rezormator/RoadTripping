using UnityEngine;

public class CarFuelTank
{
    public CarFuelTank(CarConfig config)
    {
        Capacity = config.FuelTankCapacity;
        Liters = Mathf.Clamp(config.StartFuel, 0f, Capacity);
    }

    public float Capacity { get; }
    public float Liters { get; private set; }
    public float Level => Capacity > 0f ? Liters / Capacity : 0f;
    public bool IsEmpty => Liters <= 0f;

    public void Consume(float liters)
    {
        Liters = Mathf.Max(Liters - liters, 0f);
    }

    public float Refuel(float liters)
    {
        float added = Mathf.Min(liters, Capacity - Liters);
        Liters += added;
        return added;
    }
}
