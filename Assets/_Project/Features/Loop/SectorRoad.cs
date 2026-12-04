using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

public class SectorRoad
{
    private readonly SplineContainer _container;
    private readonly float _localLength;

    public SectorRoad(SplineContainer container)
    {
        _container = container;
        _localLength = container.Spline.GetLength();
        Length = container.CalculateLength();
    }

    public float Length { get; }

    public Pose FrameAt(float distance)
    {
        float clamped = Mathf.Clamp(distance, 0f, Length);
        float t = ToNormalized(clamped);
        Vector3 position = _container.EvaluatePosition(t);
        Vector3 forward = ((Vector3)_container.EvaluateTangent(t)).normalized;
        Vector3 up = _container.EvaluateUpVector(t);
        position += forward * (distance - clamped);
        return new Pose(position, Quaternion.LookRotation(forward, up));
    }

    public float DistanceOf(Vector3 worldPoint)
    {
        Vector3 local = _container.transform.InverseTransformPoint(worldPoint);
        SplineUtility.GetNearestPoint(_container.Spline, (float3)local, out float3 _, out float t);
        float distance = _container.Spline.ConvertIndexUnit(t, PathIndexUnit.Distance) * Scale();

        Pose frame = FrameAt(distance);
        if (distance <= 0f || distance >= Length)
            distance += Vector3.Dot(worldPoint - frame.position, frame.forward);

        return distance;
    }

    private float ToNormalized(float distance)
    {
        return _container.Spline.ConvertIndexUnit(distance / Scale(), PathIndexUnit.Distance, PathIndexUnit.Normalized);
    }

    private float Scale() => _localLength > 0f ? Length / _localLength : 1f;
}
