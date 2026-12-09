using UnityEngine;

[RequireComponent(typeof(Canvas))]
public class UIRoot : MonoBehaviour
{
    [field: SerializeField] public RectTransform Hud { get; private set; }
    [field: SerializeField] public RectTransform Screens { get; private set; }
    [field: SerializeField] public RectTransform Popups { get; private set; }
}
