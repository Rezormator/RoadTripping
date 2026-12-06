using System;
using UnityEngine;
using Zenject;

public class WorldService : ITickable
{
    private readonly WorldConfig _config;
    private readonly LightFlickerService _flicker;
    private float _shiftTimer = -1f;

    public WorldService(WorldConfig config, LightFlickerService flicker)
    {
        _config = config;
        _flicker = flicker;
        Current = config.StartState;
    }

    public event Action<WorldState> Changed;

    public WorldState Current { get; private set; }
    public bool IsShifting => _shiftTimer >= 0f;

    public void RequestShift()
    {
        if (IsShifting)
            return;

        FlickerPattern pattern = _config.Pattern;
        if (pattern != null)
            _flicker.Play(pattern, _config.Lights, LightTargetFilter.Lit, Vector3.zero, 0f, true);

        if (_config.SkyPattern != null)
            _flicker.Play(_config.SkyPattern, _config.SkyLights, LightTargetFilter.Lit, Vector3.zero, 0f, true);

        _shiftTimer = pattern != null ? pattern.TeleportAt : 0f;
    }

    public void Tick()
    {
        if (!IsShifting)
            return;

        _shiftTimer -= Time.deltaTime;
        if (_shiftTimer < 0f)
            Set(Current == WorldState.Reality ? WorldState.Liminal : WorldState.Reality);
    }

    public void Set(WorldState state)
    {
        _shiftTimer = -1f;
        if (state == Current)
            return;

        Current = state;
        Changed?.Invoke(state);
        Physics.SyncTransforms();
    }
}
