using UnityEngine;

public class CarStorageZones : MonoBehaviour
{
    [SerializeField] private bool trunk = true;
    [SerializeField] private bool rearFloor = true;
    [SerializeField] private bool rearSeats = true;
    [SerializeField] private bool frontFloor = true;
    [SerializeField] private StorageArea trunkArea;
    [SerializeField] private StorageArea rearFloorArea;
    [SerializeField] private StorageArea rearSeatsArea;
    [SerializeField] private StorageArea frontFloorArea;

    private void Awake()
    {
        Apply();
    }

    private void OnValidate()
    {
        Apply();
    }

    private void Apply()
    {
        Set(trunkArea, trunk);
        Set(rearFloorArea, rearFloor);
        Set(rearSeatsArea, rearSeats);
        Set(frontFloorArea, frontFloor);
    }

    private static void Set(StorageArea area, bool active)
    {
        if (area != null && area.enabled != active)
            area.enabled = active;
    }
}
