using UnityEngine;
using UnityEngine.UI;
using Zenject;

[RequireComponent(typeof(Image))]
public class InteractionDotView : MonoBehaviour
{
    [SerializeField] private float idleSize = 4f;
    [SerializeField] private float activeSize = 9f;
    [SerializeField, Range(0f, 1f)] private float idleAlpha = 0.35f;
    [SerializeField, Range(0f, 1f)] private float activeAlpha = 0.9f;
    [SerializeField] private float blendSpeed = 12f;

    private InteractionService _interaction;
    private RectTransform _rect;
    private Image _image;
    private float _blend;

    [Inject]
    public void Construct(InteractionService interaction)
    {
        _interaction = interaction;
    }

    private void Awake()
    {
        _rect = (RectTransform)transform;
        _image = GetComponent<Image>();
    }

    private void LateUpdate()
    {
        float target = _interaction != null && _interaction.HasTarget ? 1f : 0f;
        _blend = Mathf.MoveTowards(_blend, target, blendSpeed * Time.deltaTime);

        float size = Mathf.Lerp(idleSize, activeSize, _blend);
        _rect.sizeDelta = new Vector2(size, size);

        Color color = _image.color;
        color.a = Mathf.Lerp(idleAlpha, activeAlpha, _blend);
        _image.color = color;
    }
}
