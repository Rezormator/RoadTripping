using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

public class PauseService : IPauseService, ITickable
{
    private readonly InputAction _pause;
    private readonly InputActionMap _gameplay;

    public PauseService()
    {
        _pause = InputSystem.actions.FindAction("UI/Pause");
        _gameplay = InputSystem.actions.FindActionMap("Player");
    }

    public bool IsPaused { get; private set; }

    public event Action<bool> Changed;

    public void Tick()
    {
        if (_pause.WasPressedThisFrame())
            SetPaused(!IsPaused);
    }

    public void SetPaused(bool paused)
    {
        if (IsPaused == paused)
            return;

        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;

        if (paused)
            _gameplay.Disable();
        else
            _gameplay.Enable();

        Changed?.Invoke(paused);
    }
}
