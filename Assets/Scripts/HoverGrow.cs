using UnityEngine;
using UnityEngine.EventSystems;

// Grows smoothly while the mouse is over it (e.g. the element tokens on the main-element page).
public class HoverGrow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public float hoverScale = 1.3f;   // Size while hovered (1 = normal).
    public float speed = 12f;         // How fast it grows / shrinks.

    public bool selected;             // Stays big while selected (e.g. the picked element).
    public System.Action onEnter;
    public System.Action onExit;

    bool over;

    void OnEnable() { over = false; transform.localScale = Vector3.one; }
    public void OnPointerEnter(PointerEventData eventData) { over = true; transform.SetAsLastSibling(); onEnter?.Invoke(); }
    public void OnPointerExit(PointerEventData eventData) { over = false; onExit?.Invoke(); }

    void Update()
    {
        float target = over || selected ? hoverScale : 1f;
        float s = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
        transform.localScale = new Vector3(s, s, 1f);
    }
}
