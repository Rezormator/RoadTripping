using System.Globalization;
using TMPro;
using UnityEngine;
using Zenject;

[RequireComponent(typeof(TMP_Text))]
public class JerrycanReadoutView : MonoBehaviour
{
    private CarryService _carry;
    private InteractionService _interaction;
    private ILocalizationService _localization;
    private TMP_Text _text;
    private Carryable _held;
    private Jerrycan _can;
    private float _canLiters = -1f;
    private float _tankLiters = -1f;

    [Inject]
    public void Construct(CarryService carry, InteractionService interaction, ILocalizationService localization)
    {
        _carry = carry;
        _interaction = interaction;
        _localization = localization;
    }

    private void Awake()
    {
        _text = GetComponent<TMP_Text>();
        _text.enabled = false;
    }

    private void LateUpdate()
    {
        if (_carry == null)
            return;

        if (_carry.Held != _held)
        {
            _held = _carry.Held;
            _can = _held != null ? _held.GetComponent<Jerrycan>() : null;
        }

        _text.enabled = _can != null;
        if (_can == null)
            return;

        CarFuelTank tank = (_interaction.Target as CarFuelFiller)?.Tank;
        float canLiters = Mathf.Round(_can.Liters * 10f) / 10f;
        float tankLiters = tank != null ? Mathf.Round(tank.Liters * 10f) / 10f : -1f;
        if (canLiters == _canLiters && tankLiters == _tankLiters)
            return;

        _canLiters = canLiters;
        _tankLiters = tankLiters;

        string text = string.Format(CultureInfo.InvariantCulture, "{0} {1:0.0} / {2:0} L", _localization.Get("readout.jerrycan"), canLiters, _can.Capacity);
        if (tank != null)
            text += string.Format(CultureInfo.InvariantCulture, "\n{0} {1:0.0} / {2:0} L", _localization.Get("readout.tank"), tankLiters, tank.Capacity);

        _text.text = text;
    }
}
