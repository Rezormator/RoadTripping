using UnityEngine;

public class InteriorLampSwitch : MonoBehaviour, IInteractable, IHandsInteractable
{
    [SerializeField] private bool needsHands = true;
    public enum Mode
    {
        Off,
        Dim,
        Bright
    }

    [SerializeField] private Mode mode = Mode.Dim;

    public Mode Current => mode;

    public bool NeedsHands => needsHands;
    public string HintKey
    {
        get
        {
            switch (mode)
            {
                case Mode.Off:
                    return "hint.lamp.on";
                case Mode.Dim:
                    return "hint.lamp.bright";
                default:
                    return "hint.lamp.off";
            }
        }
    }

    public void Interact()
    {
        mode = mode == Mode.Bright ? Mode.Off : mode + 1;
    }
}
