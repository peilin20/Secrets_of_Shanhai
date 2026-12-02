using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Every time a scene loads: hooks up the scene's fixed labels so they follow the language setting, and makes sure the
// "设置 / Settings" button is there.
//
// The settings button + panel is the prefab Assets/Resources/UI/SettingsOverlay.prefab (built by Editor/SettingsButtonSetup.cs).
// Edit it in Prefab Mode (size, position, colours, font): every scene uses it. Scenes that have an instance of it placed
// in them use that one; a scene without one gets it added when the game starts.
public static class LanguageSetting
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Setup();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Setup();
    }

    static void Setup()
    {
        foreach (var text in Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (text.GetComponent<LocalizedText>()) continue;
            string key = L.SceneLabelKey(text.text);
            if (key == null) continue;
            var localized = text.gameObject.AddComponent<LocalizedText>();
            localized.key = key;
            localized.Apply();   // Its OnEnable ran before the key was set: show the current language now.
        }
        if (Object.FindAnyObjectByType<SettingsMenu>(FindObjectsInactive.Include) || GameObject.Find("SettingsOverlay")) return;
        var prefab = Resources.Load<GameObject>("UI/SettingsOverlay");
        var overlay = prefab ? Object.Instantiate(prefab) : Build();
        overlay.name = "SettingsOverlay";   // TitleMenu finds it by this name.
    }

    // Builds the settings overlay from scratch. Used once by the editor to make the prefab, and as a fallback if the
    // prefab is missing. To change the look, edit the prefab, not this code.
    public static GameObject Build()
    {
        var canvasGo = new GameObject("SettingsOverlay", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var open = MakeIconButton(canvasGo.transform);

        // The panel: a dim backdrop over the whole screen, a parchment box in the middle.
        var backdrop = new GameObject("SettingsPanel", typeof(RectTransform), typeof(Image));
        backdrop.transform.SetParent(canvasGo.transform, false);
        var brt = (RectTransform)backdrop.transform;
        brt.anchorMin = Vector2.zero;
        brt.anchorMax = Vector2.one;
        brt.offsetMin = brt.offsetMax = Vector2.zero;
        backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);

        var box = new GameObject("Box", typeof(RectTransform), typeof(Image));
        box.transform.SetParent(backdrop.transform, false);
        ((RectTransform)box.transform).sizeDelta = new Vector2(640f, 420f);
        box.GetComponent<Image>().color = new Color(0.93f, 0.89f, 0.8f);
        var ink = new Color(0.15f, 0.12f, 0.1f);
        var title = MakeLabel(box.transform, "settings.title", 44, ink);
        var trt = (RectTransform)title.transform;
        trt.anchorMin = new Vector2(0f, 1f);
        trt.anchorMax = Vector2.one;
        trt.pivot = new Vector2(0.5f, 1f);
        trt.sizeDelta = new Vector2(0f, 90f);
        trt.anchoredPosition = new Vector2(0f, -20f);
        var paper = new Color(0.82f, 0.76f, 0.62f);
        var language = MakeButton(box.transform, "LanguageButton", "settings.language", new Vector2(0.5f, 0.5f), new Vector2(0f, 10f),
            new Vector2(380f, 80f), paper, ink, 32);
        var close = MakeButton(box.transform, "CloseButton", "settings.close", new Vector2(0.5f, 0.5f), new Vector2(0f, -130f),
            new Vector2(240f, 70f), paper, ink, 30);

        var menu = canvasGo.AddComponent<SettingsMenu>();
        menu.openButton = open;
        menu.panel = backdrop;
        menu.languageButton = language;
        menu.closeButton = close;
        backdrop.SetActive(false);
        return canvasGo;
    }

    // The inkstone in the bottom-left corner, with "设置 / Settings" written over it. Small, so it stays clear of the cards.
    static Button MakeIconButton(Transform parent)
    {
        var go = new GameObject("SettingsButton", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
        rt.anchoredPosition = new Vector2(16f, 12f);
        rt.sizeDelta = new Vector2(96f, 96f);
        var image = go.GetComponent<Image>();
        var icon = Resources.Load<Sprite>("UI/Settings");
        if (icon) { image.sprite = icon; image.preserveAspect = true; }
        else image.color = new Color(0.15f, 0.12f, 0.1f, 0.75f);   // No picture: a plain dark square.

        // Hover / press darken the inkstone clearly.
        var button = go.GetComponent<Button>();
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.6f, 0.6f, 0.6f);
        colors.selectedColor = Color.white;   // Not stuck dark after a click.
        colors.pressedColor = new Color(0.45f, 0.45f, 0.45f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        // "设置 / Settings" in white, written over the inkstone, with a dark outline so it reads on the green rim too.
        var label = MakeLabel(go.transform, "settings.title", 20, Color.white);
        var lrt = (RectTransform)label.transform;
        lrt.offsetMin = new Vector2(-10f, 0f);   // A little wider than the icon, so "Settings" fits on one line.
        lrt.offsetMax = new Vector2(10f, 0f);
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.fontStyle = FontStyle.Bold;
        label.raycastTarget = false;
        var outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        return go.GetComponent<Button>();
    }

    static Button MakeButton(Transform parent, string name, string key, Vector2 anchor, Vector2 position, Vector2 size,
        Color color, Color textColor, int fontSize)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        MakeLabel(go.transform, key, fontSize, textColor);
        return go.GetComponent<Button>();
    }

    static Text MakeLabel(Transform parent, string key, int fontSize, Color color)
    {
        var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
        label.transform.SetParent(parent, false);
        var lrt = (RectTransform)label.transform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = lrt.offsetMax = Vector2.zero;
        var t = label.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = fontSize;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = color;
        t.text = L.T(key);
        label.AddComponent<LocalizedText>().key = key;
        return t;
    }
}
