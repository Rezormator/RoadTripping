using UnityEngine;

public class Jerrycan : MonoBehaviour
{
    [SerializeField] private float liters = 10f;

    public float Liters => liters;
    public bool IsEmpty => liters <= 0f;

    public void Drain(float amount)
    {
        liters = Mathf.Max(liters - amount, 0f);
    }
}
