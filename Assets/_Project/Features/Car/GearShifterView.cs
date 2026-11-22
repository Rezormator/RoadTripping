using UnityEngine;
using Zenject;

public class GearShifterView : UIView
{
    [SerializeField] private RectTransform knob;
    [SerializeField] private float gateSize = 60f;

    private CarGearboxService _gearbox;

    [Inject]
    public void Construct(CarGearboxService gearbox)
    {
        _gearbox = gearbox;
    }

    private void LateUpdate()
    {
        SetVisible(_gearbox.IsShifting);
        if (IsVisible)
            knob.anchoredPosition = _gearbox.KnobPosition * gateSize;
    }
}
