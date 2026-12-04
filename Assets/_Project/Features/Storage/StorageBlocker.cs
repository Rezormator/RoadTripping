using UnityEngine;

public class StorageBlocker : MonoBehaviour
{
    [SerializeField] private Vector3 center;
    [SerializeField] private Vector3 size = Vector3.one;

    public bool TryEnter(Vector3 origin, Vector3 direction, out Vector3 point)
    {
        Bounds bounds = new(center, size);
        Vector3 localOrigin = transform.InverseTransformPoint(origin);
        Vector3 localDirection = transform.InverseTransformVector(direction).normalized;
        point = origin;

        if (bounds.Contains(localOrigin))
            return true;

        if (!bounds.IntersectRay(new Ray(localOrigin, localDirection), out float distance) || distance < 0f)
            return false;

        point = transform.TransformPoint(localOrigin + localDirection * distance);
        return true;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.8f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(center, size);
    }
}
