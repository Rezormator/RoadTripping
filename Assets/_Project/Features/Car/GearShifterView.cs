using TMPro;
using UnityEngine;
using Zenject;

public class GearShifterView : UIView
{
    [SerializeField] private GameObject gate;
    [SerializeField] private RectTransform knob;
    [SerializeField] private TMP_Text gearLabel;
    [SerializeField] private float gateSize = 60f;

    private CarGearboxService _gearbox;
    private CarDrivingService _driving;

    [Inject]
    public void Construct(CarGearboxService gearbox, CarDrivingService driving)
    {
        _gearbox = gearbox;
        _driving = driving;
    }

    private void LateUpdate()
    {
        SetVisible(_driving.IsDriven);
        if (!IsVisible)
            return;

        gate.SetActive(_gearbox.IsShifting);
        knob.anchoredPosition = _gearbox.KnobPosition * gateSize;
        gearLabel.text = GearName(_gearbox.CurrentGear);
    }

    private static string GearName(int gear)
    {
        if (gear == CarGearboxService.Reverse)
            return "R";

        return gear == CarGearboxService.Neutral ? "N" : gear.ToString();
    }
}
