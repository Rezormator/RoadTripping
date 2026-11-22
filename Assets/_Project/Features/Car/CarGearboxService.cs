using UnityEngine;

public class CarGearboxService : ILookBlocker
{
    public const int Reverse = -1;
    public const int Neutral = 0;

    private const float NeutralBand = 0.15f;
    private const float EngageThreshold = 0.7f;
    private const float ColumnSnap = 0.15f;

    private readonly ICarInput _input;
    private readonly CarConfig _config;
    private bool _isDriven;
    private Vector2 _knob;

    public CarGearboxService(ICarInput input, CarConfig config)
    {
        _input = input;
        _config = config;
    }

    public int CurrentGear { get; private set; } = Neutral;
    public Vector2 KnobPosition => _knob;
    public bool IsShifting => _isDriven && _input.ShifterHeld;
    public bool BlocksLook => IsShifting;
    public int ForwardGearCount => _config.GearSpeedFractions.Length;

    public void Tick(bool isDriven)
    {
        _isDriven = isDriven;

        if (IsShifting)
            MoveKnob(_input.ShifterDelta * _config.ShifterSensitivity);
        else
            SettleKnob();

        CurrentGear = GearAt(_knob);
    }

    private void MoveKnob(Vector2 delta)
    {
        bool inNeutralRail = Mathf.Abs(_knob.y) < NeutralBand;

        if (inNeutralRail)
        {
            _knob.x = Mathf.Clamp(_knob.x + delta.x, -1f, 1f);

            float column = Mathf.Round(_knob.x);
            if (Mathf.Abs(_knob.x - column) < ColumnSnap)
            {
                _knob.y = Mathf.Clamp(_knob.y + delta.y, -1f, 1f);
                if (Mathf.Abs(_knob.y) >= NeutralBand)
                    _knob.x = column;
            }
            else
            {
                _knob.y = 0f;
            }
        }
        else
        {
            _knob.x = Mathf.Round(_knob.x);
            _knob.y = Mathf.Clamp(_knob.y + delta.y, -1f, 1f);
        }
    }

    private void SettleKnob()
    {
        if (Mathf.Abs(_knob.y) >= EngageThreshold)
            _knob = new Vector2(Mathf.Round(_knob.x), Mathf.Sign(_knob.y));
        else
            _knob.y = 0f;
    }

    private int GearAt(Vector2 knob)
    {
        if (Mathf.Abs(knob.y) < EngageThreshold)
            return Neutral;

        int column = Mathf.RoundToInt(knob.x) + 1;
        bool top = knob.y > 0f;

        int gear = column * 2 + (top ? 1 : 2);
        if (gear > ForwardGearCount)
            return top ? Neutral : Reverse;

        return gear;
    }
}
