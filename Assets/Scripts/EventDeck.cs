using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The event card pile. Players can't draw from it directly: a story card's draw button calls Draw().
// Drawn cards fly from the pile into the first empty event slots.
public class EventDeck : MonoBehaviour
{
    public List<EventData> cards = new List<EventData>();

    [Header("UI")]
    public EventCard eventCardPrefab;
    public RectTransform[] slots;
    public Text countText;

    [Header("Animation")]
    public float flyTime = 0.5f;
    public float delayBetweenCards = 0.15f;
    [Header("Pile tucked away at the left edge")]
    public bool tuckAway = true;                              // Off: the pile always sits where it's placed in the scene.
    public Vector2 hiddenOffset = new Vector2(-220f, -20f);   // Where it waits, relative to its place in the scene (only a corner shows).
    public float hiddenAngle = -15f;                          // Its tilt while waiting.
    public float slideTime = 0.3f;                            // How quickly it slides out and back (smaller = faster).
    public float holdTime = 0.35f;                            // How long it stays out after the last card lands.
    public float cardScale = 0.5f;   // Only used if a slot has no size: cards normally fill their slot (resize the slot to resize them).

    readonly List<EventData> pile = new List<EventData>();

    int totalDrawn;

    // The pile's place in the scene is where it comes out to; it waits tucked away at hiddenOffset.
    RectTransform rect;
    Vector2 homePosition;
    float homeAngle;
    float shown, shownTarget, shownVelocity;
    int dealing;

    public int CardsLeft => pile.Count;
    public int EventsOnTable => slots.Length - FreeSlots;

    public int FreeSlots
    {
        get
        {
            int free = 0;
            foreach (var slot in slots) if (slot.childCount == 0) free++;
            return free;
        }
    }

    void OnEnable() { L.Changed += UpdateCount; }
    void OnDisable() { L.Changed -= UpdateCount; }

    void Awake()
    {
        rect = (RectTransform)transform;
        homePosition = rect.anchoredPosition;
        homeAngle = rect.localEulerAngles.z;
        shown = shownTarget = tuckAway ? 0f : 1f;
        ApplyPose();
    }

    void Update()
    {
        if (Mathf.Approximately(shown, shownTarget) && shownVelocity == 0f) return;
        shown = Mathf.SmoothDamp(shown, shownTarget, ref shownVelocity, slideTime);
        if (Mathf.Abs(shown - shownTarget) < 0.001f) { shown = shownTarget; shownVelocity = 0f; }
        ApplyPose();
    }

    void ApplyPose()
    {
        rect.anchoredPosition = homePosition + hiddenOffset * (1f - shown);
        rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(homeAngle + hiddenAngle, homeAngle, shown));
    }

    // Slides the pile out, deals the new cards into their slots one by one, then tucks the pile away again.
    IEnumerator Deal(List<Transform> newCards)
    {
        foreach (var c in newCards) c.gameObject.SetActive(false);   // Hidden until they leave the pile.
        dealing++;
        shownTarget = 1f;
        while (shown < 0.97f) yield return null;
        for (int i = 0; i < newCards.Count; i++)
            if (newCards[i]) StartCoroutine(FlyIn(newCards[i], i * delayBetweenCards));
        yield return new WaitForSeconds((newCards.Count - 1) * delayBetweenCards + flyTime + holdTime);
        dealing--;
        if (dealing == 0 && tuckAway) shownTarget = 0f;
    }

    void Start()
    {
        pile.AddRange(cards);
        for (int i = pile.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (pile[i], pile[j]) = (pile[j], pile[i]);
        }
        UpdateCount();
    }

    // Draws up to `count` cards into empty slots. Returns how many were drawn.
    public int Draw(int count)
    {
        int drawn = 0;
        var newCards = new List<Transform>();
        foreach (var slot in slots)
        {
            if (drawn >= count || pile.Count == 0) break;
            if (slot.childCount > 0) continue;

            // Take the top card, except that the game's very first event can't be one marked notFirstEvent.
            int index = pile.Count - 1;
            if (totalDrawn == 0)
                while (index > 0 && pile[index].notFirstEvent) index--;
            var data = pile[index];
            pile.RemoveAt(index);
            totalDrawn++;

            // The card belongs to its slot right away, so the slot counts as taken while it flies.
            var card = Instantiate(eventCardPrefab, slot);
            card.SetEvent(data);
            card.SetFaceDown(true);   // Turned over with a click.
            newCards.Add(card.transform);
            drawn++;
        }
        UpdateCount();
        if (newCards.Count > 0) StartCoroutine(Deal(newCards));
        return drawn;
    }

    // Draws these exact cards (e.g. a story card's own events) into empty slots, taking them out of the pile if they're in it.
    public int DrawSpecific(List<EventData> wanted)
    {
        int drawn = 0;
        int next = 0;
        var newCards = new List<Transform>();
        foreach (var slot in slots)
        {
            while (next < wanted.Count && !wanted[next]) next++;
            if (next >= wanted.Count) break;
            if (slot.childCount > 0) continue;
            var data = wanted[next++];
            pile.Remove(data);
            totalDrawn++;
            var card = Instantiate(eventCardPrefab, slot);
            card.SetEvent(data);
            card.SetFaceDown(true);   // Turned over with a click.
            newCards.Add(card.transform);
            drawn++;
        }
        UpdateCount();
        if (newCards.Count > 0) StartCoroutine(Deal(newCards));
        return drawn;
    }

    IEnumerator FlyIn(Transform card, float delay)
    {
        var rt = (RectTransform)card;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        if (delay > 0f) yield return new WaitForSeconds(delay);
        if (!card) yield break;
        Vector3 start = transform.position;
        float scale = ScaleFor(rt);
        Vector3 startScale = Vector3.one * scale * 0.9f;   // Leaves the pile at about full size.
        Quaternion startRotation = transform.rotation;
        card.position = start;
        card.localScale = startScale;
        card.gameObject.SetActive(true);
        // Drawn above everything (the pile included) while it flies.
        var onTop = card.gameObject.AddComponent<Canvas>();
        onTop.overrideSorting = true;
        onTop.sortingOrder = 50;

        for (float t = 0f; t < flyTime; t += Time.deltaTime)
        {
            float x = t / flyTime;
            float k = 1f - Mathf.Pow(1f - x, 3f);   // Fast off the pile, gently settling into the slot.
            card.position = Vector3.Lerp(start, card.parent.position, k);
            card.localScale = Vector3.Lerp(startScale, Vector3.one * scale, k);
            card.rotation = Quaternion.Slerp(startRotation, card.parent.rotation, k);
            yield return null;
        }
        rt.anchoredPosition = Vector2.zero;
        card.localRotation = Quaternion.identity;
        card.localScale = Vector3.one * scale;
        if (onTop) Destroy(onTop);
    }

    // The card is shrunk to fill its slot, so resizing a slot in the scene resizes the cards in it.
    // Falls back to cardScale if the slot has no size.
    float ScaleFor(RectTransform card)
    {
        var slot = card.parent as RectTransform;
        if (!slot || card.rect.width <= 0f || slot.rect.width <= 0f) return cardScale;
        return Mathf.Min(slot.rect.width / card.rect.width, slot.rect.height / card.rect.height);
    }

    void UpdateCount()
    {
        if (countText) countText.text = pile.Count > 0 ? L.T("pile.left", pile.Count) : L.T("pile.empty");
    }
}
