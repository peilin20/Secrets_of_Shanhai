using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Item card pile: click to draw a card, then click a character card to give it to that player.
// The drawn card shrinks and flies to the character card, then joins their items.
public class ItemDeck : MonoBehaviour
{
    public List<ItemData> cards = new List<ItemData>();

    [Header("UI")]
    public Button pileButton;
    public Text countText;
    public Text promptText;
    public ItemCard itemCardPrefab;
    public RectTransform drawArea;  // Where the drawn card is shown (the canvas).

    [Header("Animation")]
    public float flyTime = 0.5f;
    public float endScale = 0.1f;

    readonly List<ItemData> pile = new List<ItemData>();
    ItemCard drawnCard;
    public bool CardWaiting => drawnCard != null;   // A drawn item waits for a character card to be clicked.
    bool flying;

    void Awake()
    {
        if (pileButton) pileButton.onClick.AddListener(Draw);
    }

    void OnEnable() { L.Changed += UpdateCount; }
    void OnDisable() { L.Changed -= UpdateCount; }

    void Start()
    {
        // Each card goes into the pile as many times as its 总量 says.
        foreach (var card in cards)
            if (card) for (int c = 0; c < card.copiesInPile; c++) pile.Add(card);
        // Cards the players' backgrounds already took in the character creation scene.
        foreach (var taken in Party.takenFromPile) pile.Remove(taken);
        for (int i = pile.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (pile[i], pile[j]) = (pile[j], pile[i]);
        }
        if (promptText) promptText.gameObject.SetActive(false);
        UpdateCount();
    }

    // Takes the top consumable (消耗品) out of the pile, e.g. for 行脚商人's starting items. Null if none is left.
    public ItemData TakeConsumable()
    {
        for (int i = pile.Count - 1; i >= 0; i--)
        {
            if (!pile[i] || pile[i].kind != ItemKind.Consumable) continue;
            var item = pile[i];
            pile.RemoveAt(i);
            UpdateCount();
            return item;
        }
        return null;
    }

    // Takes one copy of this card out of the pile. Null if none is left.
    public ItemData Take(ItemData card)
    {
        int i = pile.LastIndexOf(card);
        if (i < 0) return null;
        pile.RemoveAt(i);
        UpdateCount();
        return card;
    }

    public void Draw()
    {
        // A drawn card nobody may take (e.g. 专属 to a class no one plays): clicking the pile discards it.
        if (drawnCard && !flying && !AnyoneCanTake(drawnCard.item))
        {
            Discard();
            return;
        }
        if (drawnCard || flying || pile.Count == 0) return;

        var item = pile[pile.Count - 1];
        pile.RemoveAt(pile.Count - 1);
        UpdateCount();

        drawnCard = Instantiate(itemCardPrefab, drawArea);
        drawnCard.SetItem(item);
        var rt = (RectTransform)drawnCard.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 170f);
        drawnCard.transform.SetAsLastSibling();

        if (!AnyoneCanTake(item)) AddDiscardButton(drawnCard);

        if (promptText)
        {
            bool anyone = AnyoneCanTake(item);
            LiveText.Set(promptText, L.Live(() => anyone ? L.T("items.givePrompt")
                : L.T("deck.nobody", item.IsExclusive ? L.T("deck.exclusiveOf", item.Name, item.ExclusiveName) : L.T("deck.allFull"))));
            promptText.gameObject.SetActive(true);
            promptText.transform.SetAsLastSibling();
        }
    }

    // Throws away the drawn card (only offered when no player may take it).
    public void Discard()
    {
        if (!drawnCard || flying) return;
        Destroy(drawnCard.gameObject);
        drawnCard = null;
        if (promptText) promptText.gameObject.SetActive(false);
    }

    // A "弃掉 / Discard" button under the drawn card, shown when nobody can take it
    // (专属 to a class or species no one plays, or everyone's backpack is full).
    void AddDiscardButton(ItemCard card)
    {
        var go = new GameObject("DiscardButton", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(card.transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -14f);
        rt.sizeDelta = new Vector2(200f, 60f);
        go.GetComponent<Image>().color = new Color(0.62f, 0.2f, 0.16f);
        go.GetComponent<Button>().onClick.AddListener(Discard);

        var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
        label.transform.SetParent(go.transform, false);
        var lrt = (RectTransform)label.transform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = lrt.offsetMax = Vector2.zero;
        var text = label.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 28;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
        label.AddComponent<LocalizedText>().key = "deck.discard";
        text.text = L.T("deck.discard");
    }

    // Draws a card and sends it straight to this player. If they can't take it, it waits for a click
    // like a normal draw. Returns false if no card could be drawn (one is already waiting, or the pile is empty).
    public bool DrawFor(CharacterCard character)
    {
        if (drawnCard || flying || pile.Count == 0) return false;
        Draw();
        if (drawnCard && character.CanHold(drawnCard.item) && character.HasRoomFor(drawnCard.item)) StartCoroutine(FlyTo(character));
        return true;
    }

    // Someone at the table has a free slot and may hold this card (专属 cards only go to that class).
    static bool AnyoneCanTake(ItemData item)
    {
        foreach (var c in FindObjectsByType<CharacterCard>(FindObjectsInactive.Exclude))
            if (c.HasRoomFor(item) && c.CanHold(item)) return true;
        return false;
    }

    // Called when a character card is clicked.
    public void GiveTo(CharacterCard character)
    {
        if (!drawnCard || flying) return;
        var item = drawnCard.item;
        if (!character.CanHold(item) && item.IsExclusive)
        {
            // 专属: only a player of that class may have it.
            if (promptText) LiveText.Set(promptText, L.Live(() => L.T("deck.onlyFor", item.Name, item.ExclusiveName)));
            return;
        }
        if (!character.HasRoomFor(item))
        {
            // Full: the card stays out so it can go to someone else.
            if (promptText) LiveText.Set(promptText, L.Live(() => L.T("deck.full", character.playerName, CharacterCard.ItemSlots)));
            return;
        }
        StartCoroutine(FlyTo(character));
    }

    IEnumerator FlyTo(CharacterCard character)
    {
        flying = true;
        if (promptText) promptText.gameObject.SetActive(false);

        var card = drawnCard.transform;
        Vector3 startPos = card.position;
        Vector3 startScale = card.localScale;
        for (float t = 0f; t < flyTime; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / flyTime);
            card.position = Vector3.Lerp(startPos, character.transform.position, k);
            card.localScale = Vector3.Lerp(startScale, startScale * endScale, k);
            yield return null;
        }

        character.TryAddItem(drawnCard.item);
        Destroy(drawnCard.gameObject);
        drawnCard = null;
        flying = false;
    }

    void UpdateCount()
    {
        if (countText) countText.text = pile.Count > 0 ? L.T("pile.left", pile.Count) : L.T("pile.empty");
    }
}
