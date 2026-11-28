using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class MainMenuButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    private RectTransform buttonRect;
    private bool hover;
    private bool selected;
    private bool pressed;

    private void Awake() => buttonRect = (RectTransform)transform;

    private void Update()
    {
        float target = pressed ? .972f : hover || selected ? 1.021f : 1f;
        float blend = 1f - Mathf.Exp(-24f * Time.unscaledDeltaTime);
        buttonRect.localScale = Vector3.Lerp(buttonRect.localScale, Vector3.one * target, blend);
        buttonRect.anchoredPosition = Vector2.Lerp(buttonRect.anchoredPosition, pressed ? new Vector2(0f,-3f) : Vector2.zero, blend);
    }

    public void OnPointerEnter(PointerEventData eventData) => hover = true;
    public void OnPointerExit(PointerEventData eventData) { hover = false; pressed = false; }
    public void OnPointerDown(PointerEventData eventData) { if (eventData.button == PointerEventData.InputButton.Left) pressed = true; }
    public void OnPointerUp(PointerEventData eventData) => pressed = false;
    public void OnSelect(BaseEventData eventData) => selected = true;
    public void OnDeselect(BaseEventData eventData) { selected = false; pressed = false; }
    private void OnDisable() { hover = selected = pressed = false; }
}
