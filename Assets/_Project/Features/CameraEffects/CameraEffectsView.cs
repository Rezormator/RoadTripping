using UnityEngine;

public class CameraEffectsView : MonoBehaviour
{
    public void Apply(Vector3 offset, float roll)
    {
        transform.localPosition = offset;
        transform.localRotation = Quaternion.Euler(0f, 0f, roll);
    }
}
