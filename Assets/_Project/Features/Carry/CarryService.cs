using System.Collections.Generic;

public class CarryService : IInputHintSource
{
    private readonly IPlayerInput _input;
    private readonly IPlayerSeating _seating;
    private readonly Carryable[] _hands = new Carryable[2];

    public CarryService(IPlayerInput input, IPlayerSeating seating)
    {
        _input = input;
        _seating = seating;
    }

    public Hand Active { get; private set; } = Hand.Right;
    public Carryable Held => _hands[(int)Active];
    public bool HasLargeItem => _hands[0] != null && _hands[0] == _hands[1];
    public bool IsEmpty => _hands[0] == null && _hands[1] == null;
    public float DropHoldTime { get; private set; }
    public bool DropReleased { get; private set; }

    public bool CanUseHands => Held != null && !_seating.IsSeated;

    public Carryable Get(Hand hand) => _hands[(int)hand];

    public bool CanPickUp(Carryable item)
    {
        if (item == null || _seating.IsSeated || _hands[0] == item || _hands[1] == item)
            return false;

        return item.Size == CarrySize.Large ? IsEmpty : _hands[0] == null || _hands[1] == null;
    }

    public bool TryGetPickupHand(Carryable item, out Hand hand)
    {
        hand = Active;
        if (!CanPickUp(item))
            return false;

        if (item.Size == CarrySize.Small && Held != null)
            hand = Other(Active);

        return true;
    }

    public void PickUp(Carryable item)
    {
        if (!CanPickUp(item))
            return;

        if (item.Size == CarrySize.Large)
        {
            _hands[0] = item;
            _hands[1] = item;
        }
        else
        {
            _hands[(int)(Held == null ? Active : Other(Active))] = item;
        }

        DropHoldTime = 0f;
    }

    public void Tick(float deltaTime)
    {
        DropReleased = false;
        SelectHand();

        if (!CanUseHands)
        {
            DropHoldTime = 0f;
            return;
        }

        if (_input.UsePressed)
            Held.Usable?.Use();

        if (_input.DropHeld)
            DropHoldTime += deltaTime;
        else if (_input.DropReleased && DropHoldTime > 0f)
            DropReleased = true;
        else
            DropHoldTime = 0f;
    }

    public Carryable Release()
    {
        Carryable released = Held ?? _hands[(int)Other(Active)];
        if (released == null)
            return null;

        for (int i = 0; i < _hands.Length; i++)
            if (_hands[i] == released)
                _hands[i] = null;

        DropHoldTime = 0f;
        DropReleased = false;
        return released;
    }

    public void CollectHints(List<InputHint> hints)
    {
        if (!CanUseHands)
            return;

        string useKey = Held.Usable?.UseHintKey;
        if (!string.IsNullOrEmpty(useKey))
            hints.Add(new InputHint("Attack", useKey));

        hints.Add(new InputHint("Drop", "hint.drop"));
    }

    private void SelectHand()
    {
        if (_seating.IsSeated || HasLargeItem)
            return;

        if (_input.LeftHandPressed)
            Active = Hand.Left;
        else if (_input.RightHandPressed)
            Active = Hand.Right;
        else if (_input.SwitchHandPressed)
            Active = Other(Active);
    }

    private static Hand Other(Hand hand) => hand == Hand.Left ? Hand.Right : Hand.Left;
}
