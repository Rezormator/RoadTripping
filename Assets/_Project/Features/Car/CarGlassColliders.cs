using UnityEngine;

public class CarGlassColliders : MonoBehaviour
{
    [SerializeField] private string namePrefix = "Glass_Door_";
    [SerializeField] private int layer = 9;

    private void Awake()
    {
        foreach (MeshFilter part in GetComponentsInChildren<MeshFilter>(true))
        {
            if (!part.name.StartsWith(namePrefix) || part.sharedMesh == null || part.GetComponent<Collider>() != null)
                continue;

            part.gameObject.layer = layer;
            MeshCollider glass = part.gameObject.AddComponent<MeshCollider>();
            glass.sharedMesh = part.sharedMesh;
            glass.convex = true;
        }
    }
}
