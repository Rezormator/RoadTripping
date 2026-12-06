using UnityEngine;
using Zenject;

public class CarEngineAudio : MonoBehaviour
{
    [SerializeField] private AudioSource loop;
    [SerializeField] private AudioSource start;
    [SerializeField] private AudioSource stop;

    private CarEngineService _engine;
    private CarDrivingService _driving;
    private CarConfig _config;
    private float _revs;
    private float _fade;
    private float _catchTimer;
    private bool _wasRunning;

    [Inject]
    public void Construct(CarEngineService engine, CarDrivingService driving, CarConfig config)
    {
        _engine = engine;
        _driving = driving;
        _config = config;
    }

    private void Update()
    {
        if (_engine == null)
            return;

        bool running = _engine.IsRunning;
        if (running != _wasRunning)
            OnRunningChanged(running);

        _wasRunning = running;
        _catchTimer = Mathf.Max(_catchTimer - Time.deltaTime, 0f);

        bool audible = running && _catchTimer <= 0f;
        float fadeTime = start.isPlaying ? _config.EngineCatchFadeTime : _config.EngineFadeTime;
        float fadeStep = fadeTime > 0f ? Time.deltaTime / fadeTime : 1f;
        _fade = Mathf.MoveTowards(_fade, audible ? 1f : 0f, fadeStep);
        _revs = Mathf.Lerp(_revs, _driving.Revs, 1f - Mathf.Exp(-_config.RevResponse * Time.deltaTime));

        if (_fade <= 0f)
        {
            if (loop.isPlaying)
                loop.Stop();

            return;
        }

        if (!loop.isPlaying)
        {
            loop.time = Random.Range(0f, loop.clip.length);
            loop.Play();
        }

        loop.pitch = Mathf.Lerp(_config.IdlePitch, _config.MaxRevPitch, _revs);
        loop.volume = Mathf.Lerp(_config.IdleVolume, _config.MaxRevVolume, _revs) * _fade;
    }

    private void OnRunningChanged(bool running)
    {
        if (running)
        {
            stop.Stop();
            start.Play();
            _catchTimer = _config.EngineCatchDelay;
            return;
        }

        bool wasCranking = start.isPlaying && _catchTimer > 0f;
        start.Stop();
        _catchTimer = 0f;

        if (!wasCranking)
            stop.Play();
    }
}
