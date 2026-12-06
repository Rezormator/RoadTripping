using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

public class CursorService : ICursorService, IInitializable, ITickable, IDisposable
{
    private readonly InputAction _toggle;
    private readonly IPauseService _pause;
    private bool _wantLocked;

    public CursorService(IPauseService pause)
    {
        _pause = pause;
        _toggle = InputSystem.actions.FindAction("ToggleCursor");
    }

    public bool IsLocked => Cursor.lockState == CursorLockMode.Locked;

    public void Initialize()
    {
        _pause.Changed += OnPauseChanged;
        SetLocked(true);
    }

    public void Dispose()
    {
        _pause.Changed -= OnPauseChanged;
    }

    public void Tick()
    {
        if (!_pause.IsPaused && _toggle.WasPressedThisFrame())
            SetLocked(!_wantLocked);

        if (IsLocked != _wantLocked)
            Apply();
    }

    private void OnPauseChanged(bool paused)
    {
        SetLocked(!paused);
    }

    private void SetLocked(bool locked)
    {
        _wantLocked = locked;
        Apply();
    }

    private void Apply()
    {
        Cursor.lockState = _wantLocked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !_wantLocked;
    }
}
