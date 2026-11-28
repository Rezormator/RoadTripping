using System;
using UnityEngine;

public interface IPlayerSeating
{
    event Action SittingDown;
    bool IsSeated { get; }
    void SitIn(Transform seat);
    void StandUp(Vector3 position, float yaw);
}
