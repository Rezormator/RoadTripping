using UnityEngine;
using Zenject;

[RequireComponent(typeof(Collider))]
public class FlickerZone : MonoBehaviour
{
    [SerializeField] private FlickerPattern pattern;
    [SerializeField] private LightGroup groups = LightGroup.Street | LightGroup.Car | LightGroup.Flashlight;
    [SerializeField] private LightTargetFilter filter = LightTargetFilter.Lit;
    [SerializeField] private float radius = 30f;
    [SerializeField] private bool synchronized = true;
    [SerializeField] private bool playOnce;

    private LightFlickerService _service;
    private IPlayerEye _eye;
    private Collider _collider;
    private bool _wasInside;
    private bool _played;

    [Inject]
    public void Construct(LightFlickerService service, IPlayerEye eye)
    {
        _eye = eye;
        _service = service;
    }

    private void Awake()
    {
        _collider = GetComponent<Collider>();
        _collider.isTrigger = true;
    }

    private void Update()
    {
        if (_eye == null)
            return;

        Vector3 point = _eye.EyePosition;
        bool inside = (_collider.ClosestPoint(point) - point).sqrMagnitude < 0.0001f;

        if (inside && !_wasInside && (!playOnce || !_played))
            Play();

        _wasInside = inside;
    }

    public void Play()
    {
        if (_service == null)
            return;

        _played = true;
        _service.Play(pattern, groups, filter, transform.position, radius, synchronized);
    }

    private void OnDrawGizmosSelected()
    {
        if (radius <= 0f)
            return;

        Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
