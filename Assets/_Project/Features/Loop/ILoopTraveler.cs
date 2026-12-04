using UnityEngine;

public interface ILoopTraveler
{
    Vector3 Position { get; }
    Quaternion Rotation { get; }
    Vector3 Velocity { get; }
    void Teleport(Vector3 position, Quaternion rotation, Vector3 velocity);
}
