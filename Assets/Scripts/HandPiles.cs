using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One card in a player's pile at the bottom of the combat / social window.
public class HandEntry
{
    public ItemData item;
    public InjuryData injury;
    public string tag;                  // Shown beside the card when it's pulled out but has no 出 button (装备中, 负伤…).
    public System.Func<bool> canPlay;   // Null: no 出 button for this card.
    public System.Action play;
    public System.Func<string> whyNot;  // Why the 出 button is grey right now (null: it isn't).
    public bool stays;                  // Not used up (the equipped weapon): it drops back into the fan instead of flying off.
    public string Name => item ? item.Name : injury ? injury.Title : "";
    public Object Key => item ? (Object)item : injury;
}

// The bottom row of the combat / social window: every player's backpack as a pile, left / middle / right,
// with the player's name under it. One pile is open at a time, fanned out sideways; the others are closed
// stacks, greyed. Hovering a card in the open fan lifts it; clicking pulls it up with a "出xxx" button beside
// it (clicking a pulled-up card again shows it big).
public class HandPiles : MonoBehaviour
{
    class Pile
    {
        public CharacterCard player;
        public RectTransform zone;
        public Text name;
        public readonly List<HandCard> cards = new List<HandCard>();
        public bool hovered;
    }

    readonly List<Pile> piles = new List<Pile>();
    CharacterCard expanded, lastExpanded;
    CharacterCard selectedOwner;
    Object selectedKey;
    HandCard hoveredCard;
    bool dealNext = true;
    Button playButton;
    Text tagText;
    RectTransform tagBox;   // A small paper label behind tagText, so it reads over the cards.
    Font font;

    System.Action<CharacterCard> onExpand;
    System.Action<HandEntry> onZoom;
    float cardScale;
    float cardW, cardH;

    static readonly Color Ink = new Color(0.2f, 0.16f, 0.12f);
    static readonly Color Muted = new Color(0.42f, 0.37f, 0.3f);
    static readonly Color Gold = new Color(0.95f, 0.75f, 0.35f);

    public static HandPiles For(RectTransform row)
    {
        var hand = row.GetComponent<HandPiles>();
        if (!hand)
        {
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            if (layout) layout.enabled = false;   // Cards are placed by hand.
            hand = row.gameObject.AddComponent<HandPiles>();
        }
        return hand;
    }

    // The next Build deals the cards in from below (a new combat / social).
    public void DealNext() { dealNext = true; selectedKey = null; selectedOwner = null; lastExpanded = null; }

    public void Build(List<CharacterCard> players, System.Func<CharacterCard, List<HandEntry>> entriesOf, CharacterCard open,
                      System.Action<CharacterCard> expand, System.Action<HandEntry> zoom, ItemCard prefab, float scale, Button template, Transform keep)
    {
        onExpand = expand;
        onZoom = zoom;
        cardScale = scale;
        var prt = (RectTransform)prefab.transform;
        cardW = prt.rect.width * scale;
        cardH = prt.rect.height * scale;
        if (!font) font = template.GetComponentInChildren<Text>().font;

        foreach (Transform child in transform)
        {
            if (child == keep || (playButton && child == playButton.transform) || (tagBox && child == tagBox)) continue;
            var flying = child.GetComponent<HandCard>();
            if (flying && flying.played) continue;   // A played card finishes flying off, then hides itself.

            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        piles.Clear();
        hoveredCard = null;
        EnsureButton(template);
        if (selectedOwner != open) { selectedKey = null; selectedOwner = null; }

        var row = (RectTransform)transform;
        float width = row.rect.width, height = row.rect.height;
        int m = Mathf.Max(1, players.Count);
        for (int k = 0; k < players.Count; k++)
        {
            var pile = new Pile { player = players[k] };
            var zgo = new GameObject("Pile " + players[k].playerName, typeof(RectTransform));
            pile.zone = (RectTransform)zgo.transform;
            pile.zone.SetParent(row, false);
            pile.zone.anchorMin = pile.zone.anchorMax = pile.zone.pivot = new Vector2(0.5f, 0.5f);
            pile.zone.sizeDelta = new Vector2(width / m, height);
            pile.zone.anchoredPosition = new Vector2((k - (m - 1) / 2f) * width / m, 0f);

            var entries = entriesOf(players[k]);
            for (int i = 0; i < entries.Count; i++) pile.cards.Add(MakeCard(pile, entries[i], prefab));
            if (entries.Count == 0) MakeEmpty(pile);
            pile.name = MakeName(pile, height);
            piles.Add(pile);
        }

        // Cards start where they were (or in the closed stack, or below the window when dealt) and spring to their new place.
        CharacterCard before = dealNext ? null : lastExpanded;
        foreach (var pile in piles)
            for (int i = 0; i < pile.cards.Count; i++)
            {
                var c = pile.cards[i];
                Target(pile, i, before, out var pos, out var rot, out var sc, out var grey);
                if (dealNext) { pos += new Vector2(0f, -height - cardH); rot += (i % 2 == 0 ? -12f : 12f); c.delay = 0.05f * i + 0.08f * piles.IndexOf(pile); }
                c.Snap(pos, rot, sc, grey);
            }
        expanded = open;
        lastExpanded = open;
        dealNext = false;
        Layout();
    }

    // Whether the 出 button can be pressed (busy, wrong round…): called whenever the panel refreshes its buttons.
    public void Refresh()
    {
        var sel = Selected();
        if (playButton && sel != null && sel.entry.canPlay != null) ShowReason(sel);
    }

    HandCard Selected()
    {
        if (!selectedKey) return null;
        foreach (var p in piles)
            if (p.player == selectedOwner)
                foreach (var c in p.cards) if (c.entry.Key == selectedKey && !c.played) return c;
        return null;
    }

    // --- Building ---

    HandCard MakeCard(Pile pile, HandEntry entry, ItemCard prefab)
    {
        var go = new GameObject("HandCard", typeof(RectTransform), typeof(CanvasGroup));
        var rt = (RectTransform)go.transform;
        rt.SetParent(pile.zone, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(cardW, cardH);

        // Below the card: keeps the hover while the card is lifted off the cursor.
        var skirt = new GameObject("Skirt", typeof(RectTransform), typeof(Image));
        var srt = (RectTransform)skirt.transform;
        srt.SetParent(rt, false);
        srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(1f, 0f); srt.pivot = new Vector2(0.5f, 1f);
        srt.sizeDelta = new Vector2(0f, 90f);
        srt.anchoredPosition = Vector2.zero;
        skirt.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        skirt.SetActive(false);

        var card = Instantiate(prefab, rt);
        if (entry.item) card.SetItem(entry.item); else card.SetInjury(entry.injury);
        card.draggable = false;
        CombatPanel.Place(card.transform, cardScale);

        // The grey of a closed pile, in the card's own shape.
        var shade = new GameObject("Shade", typeof(RectTransform), typeof(Image));
        var shrt = (RectTransform)shade.transform;
        shrt.SetParent(rt, false);
        shrt.anchorMin = Vector2.zero; shrt.anchorMax = Vector2.one; shrt.offsetMin = shrt.offsetMax = Vector2.zero;
        var shadeImage = shade.GetComponent<Image>();
        var cardImage = card.GetComponent<Image>();
        if (cardImage && cardImage.sprite) { shadeImage.sprite = cardImage.sprite; shadeImage.type = cardImage.type; }
        shadeImage.raycastTarget = false;

        var view = go.AddComponent<HandCard>();
        view.Init(this, entry, shadeImage, skirt);
        card.onClick = _ => Clicked(view);
        view.pile = pile.player;
        return view;
    }

    void MakeEmpty(Pile pile)
    {
        var go = new GameObject("Empty", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(pile.zone, false);
        rt.sizeDelta = new Vector2(cardW, cardH);
        rt.anchoredPosition = new Vector2(0f, CardY());
        go.GetComponent<Image>().color = new Color(0.2f, 0.16f, 0.12f, 0.1f);
        go.AddComponent<HandClick>().onClick = () => Expand(pile.player);
        var t = MakeText(rt, L.T("items.emptyBackpack"), 16, Muted);
        ((RectTransform)t.transform).sizeDelta = new Vector2(cardW - 10f, 60f);
        t.raycastTarget = false;
    }

    Text MakeName(Pile pile, float height)
    {
        var t = MakeText(pile.zone, "", 22, Muted);
        var rt = (RectTransform)t.transform;
        rt.sizeDelta = new Vector2(pile.zone.sizeDelta.x - 20f, 30f);
        rt.anchoredPosition = new Vector2(0f, -height / 2f + 12f);
        t.gameObject.AddComponent<HandClick>().onClick = () => Expand(pile.player);
        var shadow = t.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
        return t;
    }

    Text MakeText(RectTransform parent, string text, int size, Color color)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        var t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.text = text;
        return t;
    }

    void EnsureButton(Button template)
    {
        if (!playButton)
        {
            playButton = Instantiate(template, transform);
            playButton.name = "PlayButton";
            playButton.onClick.RemoveAllListeners();
            playButton.onClick.AddListener(Play);
            ((RectTransform)playButton.transform).sizeDelta = new Vector2(150f, 48f);
            playButton.GetComponent<Image>().color = Gold;
            var label = playButton.GetComponentInChildren<Text>();
            label.fontSize = 20;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = 20;

            var box = new GameObject("PlayTag", typeof(RectTransform), typeof(Image), typeof(Shadow));
            tagBox = (RectTransform)box.transform;
            tagBox.SetParent(transform, false);
            tagBox.anchorMin = tagBox.anchorMax = tagBox.pivot = new Vector2(0.5f, 0.5f);
            var boxImage = box.GetComponent<Image>();
            boxImage.color = new Color(0.97f, 0.93f, 0.82f, 0.97f);
            boxImage.raycastTarget = false;
            box.GetComponent<Shadow>().effectDistance = new Vector2(2f, -3f);
            tagText = MakeText(tagBox, "", 18, Ink);
            var trt = (RectTransform)tagText.transform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(8f, 4f); trt.offsetMax = new Vector2(-8f, -4f);
            tagText.raycastTarget = false;
        }
        playButton.gameObject.SetActive(false);
        tagBox.gameObject.SetActive(false);
    }

    // --- Layout ---

    float CardY() => ((RectTransform)transform).rect.height / 2f - cardH / 2f - 8f;   // Top of the row; the name sits under it.

    // Where card i of a pile sits when `open` is the open pile.
    void Target(Pile pile, int i, CharacterCard open, out Vector2 pos, out float rot, out float scale, out float grey)
    {
        int n = pile.cards.Count;
        float y = CardY();
        if (pile.player != open)
        {
            // A closed stack, slightly messy, greyed.
            pos = new Vector2(i * 1.5f - (n - 1) * 0.75f, y + i * 2.5f - (n - 1) * 1.25f + (pile.hovered ? 10f : 0f));
            rot = i == n - 1 ? 0f : ((i * 37) % 7 - 3) * 1.3f;   // The top card lies straight; the ones under it peek out a little crooked.
            scale = 0.9f * (pile.hovered ? 1.04f : 1f);
            grey = pile.hovered ? 0.3f : 0.55f;
            return;
        }
        // An open fan: the more cards, the more they overlap and the wider the fan.
        float room = pile.zone.sizeDelta.x - 20f;
        float step = n > 1 ? Mathf.Min(cardW * 0.82f, (room - cardW) / (n - 1)) : 0f;
        float spread = Mathf.Min(5f * (n - 1), 22f);
        float t = n > 1 ? (i / (float)(n - 1)) * 2f - 1f : 0f;
        pos = new Vector2((i - (n - 1) / 2f) * step, y - t * t * spread * 0.6f);
        rot = -t * spread / 2f;
        scale = 1f;
        grey = 0f;

        var sel = Selected();
        var me = pile.cards[i];
        if (me == sel)
        {
            pos.y += 55f; rot = 0f; scale = 1.12f;
        }
        else if (me == hoveredCard)
        {
            pos.y += 30f; rot *= 0.3f; scale = 1.12f;
        }
        else if (hoveredCard && hoveredCard.pile == pile.player && hoveredCard != sel)
        {
            // Neighbours lean away from the hovered card.
            int h = pile.cards.IndexOf(hoveredCard);
            int d = i - h;
            if (d != 0) pos.x += Mathf.Sign(d) * 22f / Mathf.Abs(d);
        }
    }

    void Layout()
    {
        var sel = Selected();
        foreach (var pile in piles)
        {
            bool open = pile.player == expanded;
            pile.name.text = pile.player.playerName + (pile.cards.Count > 0 ? "  (" + pile.cards.Count + ")" : "");
            pile.name.color = open ? new Color(1f, 0.93f, 0.72f) : new Color(0.85f, 0.8f, 0.7f);
            pile.name.fontStyle = open ? FontStyle.Bold : FontStyle.Normal;
            pile.name.fontSize = open ? 24 : 21;
            for (int i = 0; i < pile.cards.Count; i++)
            {
                var c = pile.cards[i];
                if (c.played) continue;
                Target(pile, i, expanded, out var pos, out var rot, out var sc, out var grey);
                c.SetTarget(pos, rot, sc, grey);
                c.transform.SetSiblingIndex(i);
                c.SetSkirt(open && (c == hoveredCard || c == sel));
            }
            if (hoveredCard && hoveredCard.pile == pile.player) hoveredCard.transform.SetAsLastSibling();
            if (sel && sel.pile == pile.player) sel.transform.SetAsLastSibling();
            pile.name.transform.SetAsLastSibling();
        }
        // The piles never overlap, but the open one draws on top (its lifted card may lean over a neighbour).
        foreach (var pile in piles) if (pile.player == expanded) pile.zone.SetAsLastSibling();
        ShowButton(sel);
    }

    void ShowButton(HandCard sel)
    {
        if (!playButton) return;
        bool had = playButton.gameObject.activeSelf || tagBox.gameObject.activeSelf;
        playButton.gameObject.SetActive(false);
        tagBox.gameObject.SetActive(false);
        if (!sel) return;

        Target(PileOf(sel), PileOf(sel).cards.IndexOf(sel), expanded, out var pos, out _, out _, out _);
        var zone = PileOf(sel).zone;
        float half = ((RectTransform)transform).rect.width / 2f;
        float x = zone.anchoredPosition.x + pos.x + cardW * 1.12f / 2f + 85f;
        if (x + 75f > half) x = zone.anchoredPosition.x + pos.x - cardW * 1.12f / 2f - 85f;
        var at = new Vector2(x, pos.y - 10f);

        Graphic shown;
        if (sel.entry.canPlay != null)
        {
            playButton.GetComponentInChildren<Text>().text = L.T("hand.play", sel.entry.Name);
            shown = playButton.targetGraphic;
            playButton.gameObject.SetActive(true);
            ((RectTransform)playButton.transform).anchoredPosition = at;
            playButton.transform.SetAsLastSibling();
            tagBox.anchoredPosition = at + new Vector2(0f, -58f);
            tagBox.SetAsLastSibling();
            ShowReason(sel);
        }
        else
        {
            tagText.text = sel.entry.tag ?? "";
            tagText.fontSize = 18;
            tagBox.sizeDelta = new Vector2(140f, 60f);
            tagBox.gameObject.SetActive(!string.IsNullOrEmpty(tagText.text));
            tagBox.anchoredPosition = at;
            tagBox.SetAsLastSibling();
            FitTag(140f);
            shown = tagBox.GetComponent<Image>();
        }
        if (!had || popFor != sel)
        {
            popFor = sel;
            if (popping != null) StopCoroutine(popping);
            popping = StartCoroutine(Pop(shown.transform));
        }
    }

    // A grey 出 button says why under it.
    void ShowReason(HandCard sel)
    {
        bool can = sel.entry.canPlay();
        playButton.interactable = can;
        string why = can || sel.entry.whyNot == null ? null : sel.entry.whyNot();
        tagText.text = why ?? "";
        tagText.fontSize = 15;
        FitTag(230f);
        tagBox.gameObject.SetActive(!string.IsNullOrEmpty(why));
    }

    // The label's box hugs its text.
    void FitTag(float width)
    {
        float textWidth = Mathf.Min(width - 16f, tagText.preferredWidth + 2f);
        tagBox.sizeDelta = new Vector2(textWidth + 16f, 60f);
        var settings = tagText.GetGenerationSettings(new Vector2(textWidth, 0f));
        float h = tagText.cachedTextGeneratorForLayout.GetPreferredHeight(tagText.text, settings) / tagText.pixelsPerUnit;
        tagBox.sizeDelta = new Vector2(textWidth + 16f, Mathf.Max(30f, h + 10f));
    }

    HandCard popFor;
    Coroutine popping;

    // The button pops in: small, a little too big, settles.
    IEnumerator Pop(Transform t)
    {
        float time = 0f;
        while (time < 0.28f)
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / 0.28f);
            float s = k < 0.6f ? Mathf.Lerp(0.3f, 1.15f, k / 0.6f) : Mathf.Lerp(1.15f, 1f, (k - 0.6f) / 0.4f);
            if (t) t.localScale = Vector3.one * s;
            yield return null;
        }
        if (t) t.localScale = Vector3.one;
    }

    Pile PileOf(HandCard c)
    {
        foreach (var p in piles) if (p.player == c.pile) return p;
        return null;
    }

    // --- Input ---

    void Expand(CharacterCard p)
    {
        if (p == expanded) return;
        onExpand?.Invoke(p);   // The panel rebuilds with this pile open.
    }

    public void Clicked(HandCard c)
    {
        if (c.pile != expanded) { Expand(c.pile); return; }
        if (Selected() == c)
        {
            onZoom?.Invoke(c.entry);
            return;
        }
        selectedOwner = c.pile;
        selectedKey = c.entry.Key;
        c.Punch();
        Layout();
    }

    public void Hover(HandCard c, bool on)
    {
        var pile = PileOf(c);
        if (pile == null) return;
        if (c.pile != expanded)
        {
            pile.hovered = on;
            Layout();
            return;
        }
        if (on) hoveredCard = c;
        else if (hoveredCard == c) hoveredCard = null;
        Layout();
    }

    void Play()
    {
        var sel = Selected();
        if (sel == null || sel.entry.canPlay == null || !sel.entry.canPlay()) return;
        // The card flies up and fades; the panel rebuilds the piles once the item is settled.
        // A weapon isn't used up: it gives a little jump and drops back into the fan.
        if (sel.entry.stays) sel.Punch();
        else
        {
            sel.played = true;
            sel.Fly(transform);
        }
        selectedKey = null;
        selectedOwner = null;
        hoveredCard = null;
        Layout();
        sel.entry.play?.Invoke();
    }
}

// Springs a card toward where its pile wants it.
public class HandCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public HandEntry entry;
    public CharacterCard pile;
    public bool played;
    public float delay;

    HandPiles owner;
    Image shade;
    GameObject skirt;
    CanvasGroup group;
    RectTransform rt;

    Vector2 pos, vel, targetPos;
    float rot, rotVel, targetRot;
    float scale = 1f, scaleVel, targetScale = 1f;
    float grey, targetGrey;
    bool flying;

    const float Stiffness = 240f, Damping = 17f;

    public void Init(HandPiles o, HandEntry e, Image shadeImage, GameObject skirtObject)
    {
        owner = o; entry = e; shade = shadeImage; skirt = skirtObject;
        rt = (RectTransform)transform;
        group = GetComponent<CanvasGroup>();
    }

    public void Snap(Vector2 p, float r, float s, float g)
    {
        pos = targetPos = p; rot = targetRot = r; scale = targetScale = s; grey = targetGrey = g;
        vel = Vector2.zero; rotVel = scaleVel = 0f;
        Apply();
    }

    public void SetTarget(Vector2 p, float r, float s, float g)
    {
        targetPos = p; targetRot = r; targetScale = s; targetGrey = g;
    }

    public void SetSkirt(bool on) { if (skirt) skirt.SetActive(on); }

    // A quick squash when picked.
    public void Punch() { scaleVel += 4f; rotVel += Random.value < 0.5f ? -60f : 60f; }

    public void Fly(Transform row)
    {
        // Out of its pile, so it keeps flying when the panel rebuilds the piles.
        rt.SetParent(row, true);
        pos = rt.anchoredPosition;
        flying = true;
        group.blocksRaycasts = false;
        targetPos = pos + new Vector2(0f, 260f);
        targetScale = 1.45f;
        targetRot = 0f;
        vel += new Vector2(0f, 900f);
        transform.SetAsLastSibling();
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (delay > 0f) { delay -= dt; return; }
        vel += (targetPos - pos) * Stiffness * dt;
        vel *= Mathf.Exp(-Damping * dt);
        pos += vel * dt;
        rotVel += (targetRot - rot) * Stiffness * dt;
        rotVel *= Mathf.Exp(-Damping * dt);
        rot += rotVel * dt;
        scaleVel += (targetScale - scale) * Stiffness * dt;
        scaleVel *= Mathf.Exp(-Damping * dt);
        scale += scaleVel * dt;
        grey = Mathf.MoveTowards(grey, targetGrey, dt * 3f);
        if (flying)
        {
            group.alpha = Mathf.MoveTowards(group.alpha, 0f, dt * 3.5f);
            if (group.alpha <= 0f) Destroy(gameObject);
        }
        Apply();
    }

    void Apply()
    {
        rt.anchoredPosition = pos;
        rt.localEulerAngles = new Vector3(0f, 0f, rot);
        rt.localScale = Vector3.one * scale;
        if (shade) shade.color = new Color(0.22f, 0.2f, 0.18f, grey);
    }

    public void OnPointerEnter(PointerEventData e) { if (!played) owner.Hover(this, true); }
    public void OnPointerExit(PointerEventData e) { if (!played) owner.Hover(this, false); }
    // Clicks on the card itself go through ItemCard.onClick; this catches the area under a lifted card.
    public void OnPointerClick(PointerEventData e) { if (!played) owner.Clicked(this); }
}

public class HandClick : MonoBehaviour, IPointerClickHandler
{
    public System.Action onClick;
    public void OnPointerClick(PointerEventData e) => onClick?.Invoke();
}
