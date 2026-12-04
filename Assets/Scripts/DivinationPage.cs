using UnityEngine;
using UnityEngine.UI;

// The 占卜 (divination) paper of character creation: title, hint, month and day boxes,
// the result (shown as soon as the date is real) and 确定.
// It can sit in the CharacterCreation scene (menu 山海秘闻 → 角色创建 → 把占卜页面放进场景) so it can be moved and
// resized in the Scene window. If the scene has none, the game builds one with the default layout.
// Art: Assets/Resources/UI/DivinationPaper.png.
public class DivinationPage : MonoBehaviour
{
    public RectTransform paper;
    public Text title;          // 占卜主属性
    public Text hint;           // 输入生日（公历月、日）…
    public InputField month;
    public Text monthUnit;      // 月 (Chinese only)
    public InputField day;
    public Text dayUnit;        // 日 (Chinese only)
    public Text result;         // 占卜结果：木
    public Button confirmButton;
    public Text confirmText;

    // Colours from the Figma design.
    public static readonly Color Ink = new Color32(0x1B, 0x16, 0x12, 0xFF);
    public static readonly Color Grey = new Color32(0x7A, 0x6A, 0x55, 0xFF);
    public static readonly Color BoxColor = new Color(1f, 253f / 255f, 246f / 255f, 0.7f);
    public static readonly Color ButtonColor = new Color32(0x9E, 0x4A, 0x35, 0xFF);
    public static readonly Color ButtonText = new Color32(0xFF, 0xF4, 0xE0, 0xFF);

    // The result line takes the element's colour (木 is the design's green).
    public static Color ResultColor(Element e)
    {
        if (e == Element.Wood) return new Color32(0x4E, 0x7D, 0x4A, 0xFF);
        return Color.Lerp(ElementToken.ColorFor(e), Color.black, 0.3f);
    }

    public static DivinationPage Build(Transform parent)
    {
        var regular = GameFont.Get();
        var bold = GameFont.Bold();

        // Full screen: dims what's behind and blocks clicks on it.
        var go = new GameObject("DivinationPage", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.3f);
        var page = go.AddComponent<DivinationPage>();

        // The paper: 800 x 560 in the middle of the screen, with a soft shadow.
        var paperGo = new GameObject("Paper", typeof(RectTransform), typeof(Image), typeof(Shadow));
        var p = (RectTransform)paperGo.transform;
        p.SetParent(rt, false);
        p.anchorMin = p.anchorMax = new Vector2(0.5f, 0.5f);
        p.sizeDelta = new Vector2(800f, 560f);
        var paperImage = paperGo.GetComponent<Image>();
        paperImage.sprite = Resources.Load<Sprite>("UI/DivinationPaper");
        paperImage.color = paperImage.sprite ? Color.white : new Color(0.94f, 0.88f, 0.76f);
        var shadow = paperGo.GetComponent<Shadow>();
        shadow.effectColor = new Color(51f / 255f, 36f / 255f, 20f / 255f, 0.22f);
        shadow.effectDistance = new Vector2(2f, -5f);
        page.paper = p;

        // Positions are the Figma ones: (left, top, width, height) inside the paper.
        page.title = MakeText(p, "Title", bold, 44, Ink, 20, 50, 760, 63);
        page.hint = MakeText(p, "Hint", regular, 24, Grey, 20, 112, 760, 76);   // Room for two lines in English.
        page.hint.resizeTextForBestFit = true;
        page.hint.resizeTextMinSize = 16;
        page.hint.resizeTextMaxSize = 24;

        page.month = MakeBox(p, "Month", bold, 190, 210, out page.monthUnit);
        page.day = MakeBox(p, "Day", bold, 430, 210, out page.dayUnit);

        page.result = MakeText(p, "Result", bold, 34, ResultColor(Element.Wood), 0, 330, 800, 49);

        var buttonGo = new GameObject("ConfirmButton", typeof(RectTransform), typeof(Image), typeof(Button));
        var b = (RectTransform)buttonGo.transform;
        b.SetParent(p, false);
        Place(b, 250, 420, 300, 80);
        buttonGo.GetComponent<Image>().color = ButtonColor;
        page.confirmButton = buttonGo.GetComponent<Button>();
        var colors = page.confirmButton.colors;
        colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
        page.confirmButton.colors = colors;
        page.confirmText = MakeText(b, "Label", bold, 30, ButtonText, 0, 0, 300, 80);

        go.SetActive(false);
        return page;
    }

    // Figma coordinates (from the top-left corner of the parent) to a RectTransform.
    static void Place(RectTransform rt, float left, float top, float width, float height)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(left + width / 2f, -(top + height / 2f));
    }

    static Text MakeText(RectTransform parent, string name, Font font, int size, Color color, float left, float top, float width, float height)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        Place(rt, left, top, width, height);
        var t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    // A 180 x 80 number box with its unit (月 / 日) to the right of the number.
    static InputField MakeBox(RectTransform parent, string name, Font font, float left, float top, out Text unit)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        Place(rt, left, top, 180, 80);
        go.GetComponent<Image>().color = BoxColor;

        var text = MakeText(rt, "Text", font, 34, Ink, 0, 0, 180, 80);
        text.supportRichText = false;
        var placeholder = MakeText(rt, "Placeholder", GameFont.Get(), 26, new Color(Grey.r, Grey.g, Grey.b, 0.6f), 0, 0, 180, 80);
        unit = MakeText(rt, "Unit", font, 34, Ink, 110, 0, 50, 80);

        var field = go.GetComponent<InputField>();
        field.textComponent = text;
        field.placeholder = placeholder;
        field.contentType = InputField.ContentType.IntegerNumber;
        field.characterLimit = 2;
        var colors = field.colors;
        colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f);
        field.colors = colors;
        return field;
    }
}
