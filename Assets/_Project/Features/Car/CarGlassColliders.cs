using UnityEngine;

public class CarGlassColliders : MonoBehaviour
{
    [SerializeField] private MeshFilter[] glass;
    [SerializeField] private int layer = 9;

    private void Awake()
    {
        foreach (MeshFilter part in glass)
        {
            if (part == null || part.sharedMesh == null || part.GetComponent<Collider>() != null)
                continue;

            part.gameObject.layer = layer;
            MeshCollider glassCollider = part.gameObject.AddComponent<MeshCollider>();
            glassCollider.sharedMesh = part.sharedMesh;
            glassCollider.convex = true;
        }
    }
}
