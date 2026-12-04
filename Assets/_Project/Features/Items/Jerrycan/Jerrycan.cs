using UnityEngine;

public class Jerrycan : MonoBehaviour
{
    [SerializeField, Min(0f)] private float capacity = 20f;
    [SerializeField, Min(0f)] private float liters = 10f;

    public float Capacity => capacity;
    public float Liters => liters;
    public bool IsEmpty => liters <= 0f;

    public void Drain(float amount)
    {
        liters = Mathf.Max(liters - amount, 0f);
    }

    private void OnValidate()
    {
        liters = Mathf.Clamp(liters, 0f, capacity);
    }
}
