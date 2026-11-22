using UnityEngine;

public class InteriorLampSwitch : MonoBehaviour, IInteractable
{
    [SerializeField] private bool glowOn = true;

    public bool GlowOn => glowOn;

    public string HintKey => glowOn ? "hint.lamp.off" : "hint.lamp.on";

    public void Interact()
    {
        glowOn = !glowOn;
    }
}
