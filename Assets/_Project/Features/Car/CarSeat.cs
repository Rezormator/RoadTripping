using UnityEngine;
using Zenject;

[RequireComponent(typeof(Collider))]
public class CarSeat : MonoBehaviour, IInteractable, IHandsInteractable
{
    [SerializeField] private Transform sitPoint;
    [SerializeField] private OpenablePart door;
    [SerializeField] private CarSeatExit exit;
    [SerializeField] private bool isDriverSeat;
    [SerializeField] private StorageArea[] blockingAreas = System.Array.Empty<StorageArea>();

    private IPlayerSeating _seating;
    private CarDrivingService _driving;
    private Collider _collider;

    public string HintKey => IsDoorOpen() && !IsBlocked() ? "hint.sit" : null;
    public bool CanLeave => IsDoorOpen();
    public bool NeedsHands => true;

    [Inject]
    public void Construct(IPlayerSeating seating, CarDrivingService driving)
    {
        _seating = seating;
        _driving = driving;
    }

    private void Awake()
    {
        _collider = GetComponent<Collider>();
    }

    public void Interact()
    {
        if (_seating == null || _seating.IsSeated || !IsDoorOpen() || IsBlocked())
            return;

        _seating.SitIn(sitPoint);
        _collider.enabled = false;
        exit.SetAvailable(true);
        SetDriving(true);
    }

    public void Leave(Transform exitPoint)
    {
        if (!IsDoorOpen())
            return;

        SetDriving(false);
        _seating.StandUp(exitPoint.position, exitPoint.eulerAngles.y);
        _collider.enabled = true;
        exit.SetAvailable(false);
    }

    private void SetDriving(bool driving)
    {
        if (isDriverSeat)
            _driving.IsDriven = driving;
    }

    private bool IsBlocked()
    {
        foreach (StorageArea area in blockingAreas)
            if (area != null && area.enabled && !area.IsEmpty)
                return true;

        return false;
    }

    private bool IsDoorOpen()
    {
        return door == null || door.IsOpen;
    }
}
