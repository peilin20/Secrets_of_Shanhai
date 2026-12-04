using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The main-element step of character creation: a landscape with the sun in the middle, the five element tokens
// around the sun (each token is the button; it grows on hover), and 占卜 underneath.
// It can sit in the CharacterCreation scene (menu 山海秘闻 → 角色创建 → 把主元素页面放进场景) so it can be moved and
// resized in the Scene window. If the scene has none, the game builds one with the default layout.
// Art: Assets/Resources/UI/ElementBackground.png (background) and Assets/Resources/UI/Tokens/<Element>.png.
public class ElementPage : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        public Element element;
        public Button button;   // The token itself.
        public Image image;
    }

    public Image background;
    public RectTransform sun;           // The ring of tokens is centred here.
    public Text title;                  // "小明：选择主属性"
    public Text intro;                  // The introduction to the five elements.
    public List<Entry> entries = new List<Entry>();
    public Button divineButton;         // 占卜
    public Text divineText;
    public Text divineHint;             // Shown under 占卜 while the mouse is over it.
    public GameObject descPanel;        // The short description of the element under the mouse / picked.
    public Text descText;
    public Button confirmButton;        // Shown once an element is picked: goes on to the next step.
    public Text confirmText;

    // --- Default layout (used once to build the page; after that, edit the page itself) ---
    static readonly Vector2 SunAnchor = new Vector2(0.4995f, 0.543f);   // The sun's centre in the background picture.
    const float Orbit = 290f, TokenSize = 150f;
    // Clockwise from the top in the order of 相生: 火 → 土 → 金 → 水 → 木.
    static readonly Element[] Ring = { Element.Fire, Element.Earth, Element.Metal, Element.Water, Element.Wood };

    public static ElementPage Build(Transform parent, Font font)
    {
        if (!font) font = GameFont.Get();
        var ink = new Color(0.15f, 0.12f, 0.1f);
        var paper = new Color(0.96f, 0.92f, 0.82f);

        var go = new GameObject("ElementPage", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        Stretch(rt);
        var page = go.AddComponent<ElementPage>();
        page.background = go.GetComponent<Image>();
        page.background.sprite = Resources.Load<Sprite>("UI/ElementBackground");
        page.background.color = page.background.sprite ? Color.white : new Color(0.93f, 0.87f, 0.75f);

        var sun = new GameObject("Sun", typeof(RectTransform)).GetComponent<RectTransform>();
        sun.SetParent(rt, false);
        sun.anchorMin = sun.anchorMax = SunAnchor;
        sun.sizeDelta = new Vector2(TokenSize, TokenSize);
        page.sun = sun;

        for (int i = 0; i < Ring.Length; i++)
        {
            float angle = (90f - i * 72f) * Mathf.Deg2Rad;
            var token = new GameObject("Token_" + Ring[i], typeof(RectTransform), typeof(Image), typeof(Button), typeof(HoverGrow));
            var trt = (RectTransform)token.transform;
            trt.SetParent(sun, false);
            trt.sizeDelta = new Vector2(TokenSize, TokenSize);
            trt.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Orbit;
            var image = token.GetComponent<Image>();
            image.preserveAspect = true;
            ElementToken.ApplyLook(image, Ring[i]);
            var button = token.GetComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            page.entries.Add(new Entry { element = Ring[i], button = button, image = image });
        }

        page.title = MakeText(rt, "Title", font, 52, ink, new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(1200f, 80f));
        page.title.fontStyle = FontStyle.Bold;
        page.title.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.97f, 0.9f, 0.8f);

        // The introduction on a paper panel on the left.
        var panel = new GameObject("IntroPanel", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        panel.SetParent(rt, false);
        panel.anchorMin = panel.anchorMax = new Vector2(0f, 0.5f);
        panel.pivot = new Vector2(0f, 0.5f);
        panel.anchoredPosition = new Vector2(40f, 0f);
        panel.sizeDelta = new Vector2(440f, 640f);
        panel.GetComponent<Image>().color = new Color(paper.r, paper.g, paper.b, 0.82f);
        page.intro = MakeText(panel, "Intro", font, 21, ink, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var irt = page.intro.rectTransform;
        irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
        irt.offsetMin = new Vector2(24f, 20f); irt.offsetMax = new Vector2(-24f, -20f);
        page.intro.alignment = TextAnchor.UpperLeft;
        page.intro.lineSpacing = 1.15f;

        // 占卜 at the bottom.
        var divine = new GameObject("DivineButton", typeof(RectTransform), typeof(Image), typeof(Button));
        var drt = (RectTransform)divine.transform;
        drt.SetParent(rt, false);
        drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 0f);
        drt.anchoredPosition = new Vector2(0f, 95f);
        drt.sizeDelta = new Vector2(260f, 76f);
        divine.GetComponent<Image>().color = new Color(0.62f, 0.2f, 0.16f);
        divine.AddComponent<HoverGrow>().hoverScale = 1.08f;
        page.divineButton = divine.GetComponent<Button>();
        page.divineText = MakeText(drt, "Label", font, 34, paper, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var lrt = page.divineText.rectTransform;
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = lrt.offsetMax = Vector2.zero;
        page.divineHint = MakeText(rt, "DivineHint", font, 22, ink, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(1100f, 40f));
        page.divineHint.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.97f, 0.9f, 0.8f);

        // The picked / hovered element's description on a panel on the right, with the confirm button under it.
        var desc = new GameObject("DescPanel", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        desc.SetParent(rt, false);
        desc.anchorMin = desc.anchorMax = new Vector2(1f, 0.5f);
        desc.pivot = new Vector2(1f, 0.5f);
        desc.anchoredPosition = new Vector2(-40f, 40f);
        desc.sizeDelta = new Vector2(440f, 380f);
        desc.GetComponent<Image>().color = new Color(paper.r, paper.g, paper.b, 0.88f);
        page.descPanel = desc.gameObject;
        page.descText = MakeText(desc, "Desc", font, 24, ink, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var dtr = page.descText.rectTransform;
        dtr.anchorMin = Vector2.zero; dtr.anchorMax = Vector2.one;
        dtr.offsetMin = new Vector2(26f, 22f); dtr.offsetMax = new Vector2(-26f, -22f);
        page.descText.alignment = TextAnchor.UpperLeft;
        page.descText.lineSpacing = 1.15f;
        page.descText.supportRichText = true;

        var confirm = new GameObject("ConfirmButton", typeof(RectTransform), typeof(Image), typeof(Button));
        var crt = (RectTransform)confirm.transform;
        crt.SetParent(rt, false);
        crt.anchorMin = crt.anchorMax = new Vector2(1f, 0.5f);
        crt.pivot = new Vector2(0.5f, 1f);
        crt.anchoredPosition = new Vector2(-40f - 220f, 40f - 190f - 24f);
        crt.sizeDelta = new Vector2(280f, 76f);
        confirm.GetComponent<Image>().color = new Color(0.62f, 0.2f, 0.16f);
        confirm.AddComponent<HoverGrow>().hoverScale = 1.08f;
        page.confirmButton = confirm.GetComponent<Button>();
        page.confirmText = MakeText(crt, "Label", font, 32, paper, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var ctr = page.confirmText.rectTransform;
        ctr.anchorMin = Vector2.zero; ctr.anchorMax = Vector2.one; ctr.offsetMin = ctr.offsetMax = Vector2.zero;

        go.SetActive(false);
        return page;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static Text MakeText(RectTransform parent, string name, Font font, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        var t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }
}
