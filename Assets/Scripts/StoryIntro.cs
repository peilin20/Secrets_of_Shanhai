using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// When a main story card turns up: its picture fills the screen, the chapter and title fade in at the top,
// and the story text comes up paragraph by paragraph along the bottom like subtitles (bold).
// Click to bring up the next paragraph; after the last one, a click goes back to the table
// (where 抽取事件卡 can then be pressed).
public class StoryIntro : MonoBehaviour
{
    public static float fadeTime = 0.5f;

    Image picture;
    Text heading;
    Text subtitle;
    Text hint;
    CanvasGroup group;
    bool clicked;

    public static IEnumerator Play(StoryData story, Canvas canvas, string chapter)
    {
        if (!story || !canvas) yield break;
        var intro = Build(canvas.rootCanvas.transform);
        yield return intro.Run(story, chapter);
        Destroy(intro.gameObject);
    }

    IEnumerator Run(StoryData story, string chapter)
    {
        picture.sprite = story.image;
        picture.enabled = story.image != null;
        var fitter = picture.GetComponent<AspectRatioFitter>();
        if (story.image) fitter.aspectRatio = story.image.rect.width / story.image.rect.height;

        // Fade the whole thing in.
        for (float t = 0f; t < fadeTime; t += Time.deltaTime) { group.alpha = t / fadeTime; yield return null; }
        group.alpha = 1f;

        int index = 0;
        float shownAt = Time.time;
        clicked = false;
        while (true)
        {
            // Re-read every frame so a language switch shows at once.
            var paragraphs = Paragraphs(story.Body);
            heading.text = chapter + "  " + story.Title;
            if (index >= paragraphs.Count) break;
            subtitle.text = paragraphs[index];
            float k = Mathf.Clamp01((Time.time - shownAt) / fadeTime);
            subtitle.color = new Color(1f, 0.97f, 0.9f, k);
            bool last = index == paragraphs.Count - 1;
            hint.text = last ? L.T("story.introDone") : L.T("story.introNext");
            hint.color = new Color(1f, 0.95f, 0.85f, 0.75f * k);

            if (clicked)
            {
                clicked = false;
                if (k < 1f) shownAt = Time.time - fadeTime;   // Still fading in: show it fully first.
                else { index++; shownAt = Time.time; }
            }
            yield return null;
        }

        for (float t = 0f; t < fadeTime; t += Time.deltaTime) { group.alpha = 1f - t / fadeTime; yield return null; }
    }

    // The story text split into paragraphs (blank lines and line breaks both start a new one).
    static List<string> Paragraphs(string body)
    {
        var list = new List<string>();
        if (string.IsNullOrEmpty(body)) return list;
        foreach (var line in body.Replace("\r", "").Split('\n'))
        {
            var p = line.Trim();
            if (p.Length > 0) list.Add(p);
        }
        return list;
    }

    static StoryIntro Build(Transform parent)
    {
        var go = new GameObject("StoryIntro", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CanvasGroup), typeof(Canvas), typeof(GraphicRaycaster));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        Stretch(rt);
        go.GetComponent<Canvas>().overrideSorting = true;
        go.GetComponent<Canvas>().sortingOrder = 100;   // Above everything on the table.
        go.GetComponent<Image>().color = Color.black;
        var intro = go.AddComponent<StoryIntro>();
        intro.group = go.GetComponent<CanvasGroup>();
        intro.group.alpha = 0f;
        var button = go.GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => intro.clicked = true);

        // The picture covers the whole screen (cropped, never stretched).
        var pic = new GameObject("Picture", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
        var prt = (RectTransform)pic.transform;
        prt.SetParent(rt, false);
        Stretch(prt);
        intro.picture = pic.GetComponent<Image>();
        intro.picture.raycastTarget = false;
        var fitter = pic.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

        // Dark bands at the top and bottom so the text reads over any picture.
        Band(rt, "TopShade", new Vector2(0f, 0.9f), Vector2.one, 0.5f);
        Band(rt, "BottomShade", Vector2.zero, new Vector2(1f, 0.2f), 0.6f);

        var bold = GameFont.Bold();
        intro.heading = MakeText(rt, "Heading", bold, 38, new Vector2(0.08f, 0.905f), new Vector2(0.92f, 0.995f));
        intro.subtitle = MakeText(rt, "Subtitle", bold, 28, new Vector2(0.14f, 0.055f), new Vector2(0.86f, 0.19f));
        intro.subtitle.lineSpacing = 1.15f;
        intro.hint = MakeText(rt, "Hint", GameFont.Get(), 20, new Vector2(0.7f, 0.008f), new Vector2(0.97f, 0.05f));
        intro.hint.alignment = TextAnchor.MiddleRight;
        return intro;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void Band(RectTransform parent, string name, Vector2 min, Vector2 max, float alpha)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var image = go.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, alpha);
        image.raycastTarget = false;
    }

    static Text MakeText(RectTransform parent, string name, Font font, int size, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.color = new Color(1f, 0.97f, 0.9f);
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var shadow = go.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        shadow.effectDistance = new Vector2(2f, -2f);
        return t;
    }
}
