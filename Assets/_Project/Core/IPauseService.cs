using System;

public interface IPauseService
{
    bool IsPaused { get; }
    event Action<bool> Changed;
    void SetPaused(bool paused);
}
