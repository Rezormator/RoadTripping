using UnityEngine;
using Zenject;

public class OpenablePart : MonoBehaviour, IInteractable, IHandsInteractable
{
    [SerializeField] private bool needsHands = true;
    [SerializeField] private Vector3 hingeAxis = Vector3.up;
    [SerializeField] private float openAngle = 70f;
    [SerializeField] private float duration = 0.6f;
    [SerializeField] private bool usableWhileSeated = true;

    [Header("Sound")]
    [SerializeField] private AudioClip openClip;
    [SerializeField] private AudioClip closeClip;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [SerializeField] private float soundMinDistance = 1f;
    [SerializeField] private float soundMaxDistance = 25f;

    private IPlayerSeating _seating;
    private AudioConfig _audioConfig;
    private AudioSource _audio;
    private Quaternion _closedRotation;
    private float _progress;
    private bool _slamPending;

    public bool IsOpen { get; private set; }

    public bool NeedsHands => needsHands;
    public string HintKey => IsUsable() ? (IsOpen ? "hint.close" : "hint.open") : null;

    [Inject]
    public void Construct(IPlayerSeating seating, AudioConfig audioConfig)
    {
        _seating = seating;
        _audioConfig = audioConfig;
    }

    private void Awake()
    {
        _closedRotation = transform.localRotation;
    }

    private void Start()
    {
        if (openClip != null || closeClip != null)
            _audio = CreateAudioSource();
    }

    public void Interact()
    {
        if (!IsUsable())
            return;

        IsOpen = !IsOpen;
        _slamPending = !IsOpen;

        if (IsOpen)
            Play(openClip);
    }

    private bool IsUsable()
    {
        return usableWhileSeated || _seating == null || !_seating.IsSeated;
    }

    private void Update()
    {
        float target = IsOpen ? 1f : 0f;
        if (Mathf.Approximately(_progress, target))
            return;

        _progress = Mathf.MoveTowards(_progress, target, Time.deltaTime / Mathf.Max(duration, 0.01f));
        float eased = Mathf.SmoothStep(0f, 1f, _progress);
        transform.localRotation = _closedRotation * Quaternion.AngleAxis(openAngle * eased, hingeAxis);

        if (_slamPending && _progress <= 0f)
        {
            _slamPending = false;
            Play(closeClip);
        }
    }

    private void Play(AudioClip clip)
    {
        if (_audio != null && clip != null)
            _audio.PlayOneShot(clip, volume);
    }

    private AudioSource CreateAudioSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.dopplerLevel = 0f;
        source.minDistance = soundMinDistance;
        source.maxDistance = soundMaxDistance;
        source.outputAudioMixerGroup = _audioConfig != null ? _audioConfig.EffectsGroup : null;
        return source;
    }
}
