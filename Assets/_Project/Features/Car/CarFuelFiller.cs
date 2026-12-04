using UnityEngine;
using Zenject;

[RequireComponent(typeof(Collider))]
public class CarFuelFiller : MonoBehaviour, IFallbackInteractable, IHoldInteractable
{
    [SerializeField] private OpenablePart lid;

    private CarFuelTank _tank;
    private CarryService _carry;
    private CarConfig _config;
    private Collider _collider;

    public CarFuelTank Tank => _tank;
    public string HintKey => PouringCan() != null ? "hint.pour" : null;

    [Inject]
    public void Construct(CarFuelTank tank, CarryService carry, CarConfig config)
    {
        _tank = tank;
        _carry = carry;
        _config = config;
    }

    private void Awake()
    {
        _collider = GetComponent<Collider>();
        transform.SetParent(lid.transform.parent, true);
    }

    private void Update()
    {
        _collider.enabled = lid.IsOpen;
    }

    public void Interact()
    {
    }

    public void InteractHeld(float deltaTime)
    {
        Jerrycan can = PouringCan();
        if (can == null)
            return;

        float added = _tank.Refuel(Mathf.Min(_config.FuelPourRate * deltaTime, can.Liters));
        can.Drain(added);
    }

    private Jerrycan PouringCan()
    {
        if (_tank == null || !lid.IsOpen || _tank.Liters >= _tank.Capacity || _carry.Held == null)
            return null;

        Jerrycan can = _carry.Held.GetComponent<Jerrycan>();
        return can != null && !can.IsEmpty ? can : null;
    }
}
