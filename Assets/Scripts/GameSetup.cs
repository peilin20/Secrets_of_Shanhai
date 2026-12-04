using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// Character creation (its own scene). One player at a time:
// 1. Pick a species from the portraits (hover = full colour; click = its description and a confirm).
// 2. Type a name, then 3. an age (in the middle of the screen, no card yet).
// 4. The character card appears on the left with that species. Pick a primary element
//    (its token comes when the game starts and the first main story card is dealt).
// 5. Pick a background (its starting items / 负伤 are given).
// 6. Pick a class and get its weapon cards; the first one is equipped automatically.
// 上一步 (next to 随机角色) goes back one step within the current player; a finished player can't be changed.
// The 随机角色 button (bottom right) makes the current player at random instead.
// All text follows the language setting, and switches right away when it changes.
// When every player is done, the choices go to Party and the game scene loads.
public class GameSetup : MonoBehaviour
{
    [System.Serializable]
    public class SpeciesOption
    {
        public Species species;
        public string displayName;
        public Sprite portrait;
        [TextArea(3, 10)] public string description;
        [TextArea(3, 10)] public string descriptionEnglish;
        public string Description => L.Current == Language.English && !string.IsNullOrEmpty(descriptionEnglish) ? descriptionEnglish : description;
    }

    public bool runOnStart = true;
    public int playerCount = 3;
    public string nextScene = "SampleScene";
    public List<SpeciesOption> speciesOptions = new List<SpeciesOption>();
    public List<BackgroundData> backgrounds = new List<BackgroundData>();
    public List<ClassData> classes = new List<ClassData>();
    public List<ItemData> pileCards = new List<ItemData>();   // The game's item pile, for backgrounds that take cards from it.
    public ElementToken tokenPrefab;

    [Header("UI")]
    public GameObject screen;            // The setup screen.
    public CharacterCard displayCard;    // The card that shows the player being made (left side).
    public RectTransform cardHolder;     // Where the card sits.
    // The screen's layouts are objects in the scene (edit them in the Scene window); the game only fills them in.
    public SetupLayout layoutNoCard;     // Name and age: centred, no character card.
    public SetupLayout layoutWithCard;   // Element, background, class…: with the card on the left.
    public SpeciesPage speciesPage;      // The species step.
    public ElementPage elementPage;
    public DivinationPage divinationPage;   // The 占卜 paper (menu 山海秘闻 → 角色创建 → 把占卜页面放进场景); built by the game if empty.      // The main-element step (built with the default layout if empty).
    public Button randomCharacterButton; // 随机角色, bottom right.
    public Button choiceTemplate;        // Inactive; copied once per choice (the layout's grid sets the size).
    public RectTransform weaponRow;      // Shows the weapon cards a player just got (scale the row to size them).
    public ItemCard itemCardPrefab;
    public float cardScale = 0.9f;
    public float bigTokenSize = 130f;  // Size of the token shown with the 占卜 / 随机 result.

    static readonly Color PlainButton = new Color(0.93f, 0.89f, 0.8f);
    static readonly Color Ink = new Color(0.15f, 0.12f, 0.1f);

    int picked = -1;
    string[] lastInputs = new string[0];
    readonly List<ItemData> pile = new List<ItemData>();
    readonly List<ItemData> takenThisPlayer = new List<ItemData>();

    int languageVersion;
    Coroutine playerRoutine;
    bool playerDone;
    int currentPlayer;
    bool nameEntered;
    int currentAge = -1;   // -1: not entered (e.g. a random character).
    SetupLayout layout;   // The layout in use.
    Text stepText => layout.stepText;
    RectTransform choiceRow => layout.choiceRow;
    Text detailText => layout.detailText;
    GameObject bigToken;
    Button randomButton;

    void OnEnable() { L.Changed += OnLanguageChanged; }
    void OnDisable() { L.Changed -= OnLanguageChanged; }
    void OnLanguageChanged() { languageVersion++; }

    void Awake()
    {
        layout = layoutNoCard;
        if (speciesPage) speciesPage.gameObject.SetActive(false);
        if (randomCharacterButton) randomCharacterButton.gameObject.SetActive(false);
    }

    void Start()
    {
        if (runOnStart) StartCoroutine(RunSetup());
        else screen.SetActive(false);
    }

    IEnumerator RunSetup()
    {
        screen.SetActive(true);
        screen.transform.SetAsLastSibling();
        PaperBackground.Apply(screen.GetComponent<Image>());
        BuildPile();
        Party.Clear();
        MakeRandomButton();

        var card = displayCard.transform;
        card.SetParent(cardHolder, false);
        ((RectTransform)card).anchoredPosition = Vector2.zero;
        card.localScale = Vector3.one * cardScale;

        for (int n = 0; n < playerCount; n++)
        {
            currentPlayer = n;
            nameEntered = false;
            currentAge = -1;
            displayCard.playerName = L.T("setup.defaultName", n + 1);
            playerDone = false;
            playerRoutine = StartCoroutine(CreatePlayer());
            while (!playerDone) yield return null;
        }

        GiveStartingConsumables();
        UnityEngine.SceneManagement.SceneManager.LoadScene(nextScene);
    }

    // A clean card for the current player (the name they typed stays).
    void ResetPlayer()
    {
        var player = displayCard;
        // Cards a background took from the pile for this player go back.
        foreach (var item in takenThisPlayer)
        {
            pile.Add(item);
            Party.takenFromPile.Remove(item);
        }
        takenThisPlayer.Clear();
        player.items.Clear();
        player.EnsureSlots();
        player.equippedSlot = -1;
        if (player.tokenArea) foreach (Transform t in player.tokenArea) { t.gameObject.SetActive(false); Destroy(t.gameObject); }
        player.injuries.Clear();
        player.background = null;
        player.characterClass = null;
        player.elementChosen = false;
        player.bodyType = BodyType.Type1;
        player.Refresh();
        ClearStepUI();
        ShowCard(false);
    }

    // Removes whatever the interrupted step had on screen.
    void ClearStepUI()
    {
        if (speciesPage && speciesPage.gameObject.activeSelf)
        {
            speciesPage.gameObject.SetActive(false);
            layout.gameObject.SetActive(true);
        }
        if (elementPage && elementPage.gameObject.activeSelf)
        {
            elementPage.gameObject.SetActive(false);
            layout.gameObject.SetActive(true);
        }
        if (bigToken) Destroy(bigToken);
        ShowWeapons(null);
        Clear(choiceRow, choiceTemplate.transform);
        detailText.text = "";
    }

    // The steps of making one player. 上一步 (next to 随机角色) goes back one step within this player;
    // once a player is finished, the next one starts and the finished one can't be changed.
    const int StepSpecies = 0, StepName = 1, StepAge = 2, StepElement = 3, StepBackground = 4, StepClass = 5;

    IEnumerator CreatePlayer()
    {
        var player = displayCard;
        ResetPlayer();
        var tokens = new List<Element>();
        int step = StepSpecies;
        while (step <= StepClass)
        {
            goBack = false;
            bool stay = false;   // 上一步 inside a step's follow-up screen: back to the start of this step.
            ShowBackButton(step > StepSpecies);
            UndoFrom(step);
            int number = currentPlayer + 1;
            switch (step)
            {
                case StepSpecies:
                    // 1. Species first.
                    ShowCard(false);
                    yield return ChooseSpecies(player);
                    break;

                case StepName:
                    // 2. The player's name (left empty: keeps the default).
                    ShowCard(false);
                    yield return Choose(() => L.T("setup.enterName"), () => new List<string> { L.T("setup.ok") },
                        i => PlainButton, i => "", () => new[] { L.T("setup.defaultName", number) }, false);
                    if (goBack) break;
                    player.playerName = lastInputs.Length > 0 && !string.IsNullOrWhiteSpace(lastInputs[0])
                        ? lastInputs[0].Trim() : L.T("setup.defaultName", number);
                    nameEntered = true;
                    break;

                case StepAge:
                    // 3. Age (any whole number; 占卜 works out the birth year from it).
                    ShowCard(false);
                    string ageKey = "setup.enterAge";
                    while (true)
                    {
                        yield return Choose(() => L.T(ageKey, player.playerName), () => new List<string> { L.T("setup.ok") },
                            i => PlainButton, i => "", () => new[] { L.T("setup.age") });
                        if (goBack) break;
                        if (int.TryParse(lastInputs.Length > 0 ? lastInputs[0] : "", out int age) && age >= 0 && age < System.DateTime.Today.Year)
                        {
                            currentAge = age;
                            break;
                        }
                        ageKey = "setup.badAge";
                    }
                    break;

                case StepElement:
                {
                    // 4. Primary element: the tokens around the sun on the element page, or 占卜.
                    var elements = (Element[])System.Enum.GetValues(typeof(Element));
                    Element primary = elements[0];
                    string resultKey = null;
                    bool decided = false;
                    int preselect = -1;   // After 占卜: the divined element is picked on the page, ready to confirm.
                    while (!decided && !goBack)
                    {
                        int choice = -2;
                        yield return ChooseElementOnPage(player, c => choice = c, preselect);
                        player.Refresh();
                        ShowCard(true);
                        if (goBack) break;
                        if (choice >= 0)
                        {
                            primary = (Element)choice;
                            decided = true;
                        }
                        else
                        {
                            // 占卜: the divination paper (month and day; the result shows as soon as the date is real).
                            bool divined = false;
                            System.DateTime birth = default;
                            yield return DivineOnPage(b => { divined = true; birth = b; });
                            if (goBack) goBack = false;   // 上一步 here: back to the element list.
                            else if (divined)
                                preselect = (int)Divination.DayMaster(birth);   // Back to the page with it picked.
                        }
                    }
                    if (goBack) break;
                    if (resultKey != null)
                    {
                        // Two empty rows for the token, then 继续 under it.
                        bigToken = ShowBigToken(primary);
                        yield return Choose(() => L.T(resultKey, player.playerName, L.ElementName(primary)),
                            () => new List<string> { null, null, null, null, null, null, L.T("setup.continue") }, i => PlainButton, i => "");
                        Destroy(bigToken);
                        if (goBack) { stay = true; break; }
                    }
                    tokens = GivePrimary(player, primary);
                    break;
                }

                case StepBackground:
                    // 5. Background (its starting items / 负伤 are given).
                    ShowCard(true);
                    yield return Choose(() => L.T("setup.chooseBackground", player.playerName), BackgroundLabels,
                        i => PlainButton, i => backgrounds[i].Description);
                    if (goBack) break;
                    player.background = backgrounds[picked];
                    player.Refresh();
                    yield return GiveBackgroundStart(player, player.background, false);
                    if (goBack) stay = true;   // From the "获得…" screens: pick the background again.
                    break;

                case StepClass:
                {
                    // 6. Class, and its weapon cards. The class's weapon is equipped for the player
                    // (the first one they can equip); no extra step.
                    ShowCard(true);
                    yield return Choose(() => L.T("setup.chooseClass", player.playerName), ClassLabels,
                        i => PlainButton, i => classes[i].Description + "\n\n" + L.T("setup.weapons", WeaponNames(classes[i])));
                    if (goBack) break;
                    var slots = GiveClass(player, classes[picked]);
                    foreach (var slot in slots)
                        if (slot >= 0 && slot < player.items.Count && player.CanEquip(player.items[slot]))
                        {
                            player.ToggleEquip(slot);
                            break;
                        }
                    player.Refresh();
                    break;
                }
            }
            if (goBack)
            {
                ClearStepUI();
                if (!stay) step--;
            }
            else step++;
        }
        ShowBackButton(false);
        SavePlayer(tokens);
    }

    // Takes back what this player got from `step` on, so that step can be done again.
    void UndoFrom(int step)
    {
        var player = displayCard;
        if (step <= StepBackground)
        {
            // Background and class: their cards (pile cards go back to the pile), 负伤, equipment.
            foreach (var item in takenThisPlayer)
            {
                pile.Add(item);
                Party.takenFromPile.Remove(item);
            }
            takenThisPlayer.Clear();
            player.items.Clear();
            player.EnsureSlots();
            player.equippedSlot = -1;
            player.injuries.Clear();
            player.background = null;
            player.characterClass = null;
        }
        if (step <= StepElement) player.elementChosen = false;
        player.Refresh();
    }

    bool goBack;          // 上一步 was clicked: the step on screen ends and the one before it starts again.
    [Tooltip("上一步. Leave empty: a copy of 随机角色 is made just to its left. Or drag a button from the scene here to place it yourself.")]
    public Button backButton;
    bool backButtonHooked;

    void ShowBackButton(bool show)
    {
        if (!backButton && randomCharacterButton)
        {
            // Same look as 随机角色, just to its left (the bottom left corner has 设置).
            backButton = Instantiate(randomCharacterButton, randomCharacterButton.transform.parent);
            backButton.name = "BackButton";
            var src = (RectTransform)randomCharacterButton.transform;
            var rt = (RectTransform)backButton.transform;
            rt.anchoredPosition = src.anchoredPosition - new Vector2(src.rect.width + 24f, 0f);
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(OnBackClicked);
            backButtonHooked = true;
            var label = backButton.GetComponentInChildren<Text>();
            if (label)
            {
                var loc = label.GetComponent<LocalizedText>();
                if (!loc) loc = label.gameObject.AddComponent<LocalizedText>();
                loc.key = "setup.prevStep";
                loc.Apply();
            }
        }
        if (backButton && !backButtonHooked)
        {
            // A button placed in the scene: it goes back one step too.
            backButtonHooked = true;
            backButton.onClick.RemoveListener(OnBackClicked);
            backButton.onClick.AddListener(OnBackClicked);
        }
        if (backButton) backButton.gameObject.SetActive(show);
    }

    void OnBackClicked() { if (!playerDone) goBack = true; }

    // 随机角色: the rest of this player is picked at random, then shown with 继续.
    IEnumerator RandomPlayer()
    {
        var player = displayCard;
        ResetPlayer();
        var option = speciesOptions[Random.Range(0, speciesOptions.Count)];
        player.species = option.species;
        player.portrait = option.portrait;
        player.bodyType = Random.value < 0.5f ? BodyType.Type1 : BodyType.Type2;
        // A name typed earlier stays; otherwise a name of that species and body type (see SpeciesNames),
        // not one already in the party.
        if (!nameEntered)
        {
            var taken = new List<string>();
            foreach (var p in Party.players) taken.Add(p.name);
            string name = SpeciesNames.Pick(option.species, player.bodyType, taken);
            if (name != null) player.playerName = name;
        }
        ShowCard(true);   // Tokens need the card active to be placed.
        var elements = (Element[])System.Enum.GetValues(typeof(Element));
        var tokens = GivePrimary(player, elements[Random.Range(0, elements.Length)]);
        player.background = backgrounds[Random.Range(0, backgrounds.Count)];
        yield return GiveBackgroundStart(player, player.background, true);
        var slots = GiveClass(player, classes[Random.Range(0, classes.Count)]);
        if (slots.Count > 0 && slots[0] >= 0) player.ToggleEquip(slots[0]);
        player.Refresh();
        yield return Choose(() => L.T("setup.randomDone", player.playerName), () => new List<string> { L.T("setup.continue") },
            i => PlainButton, i => "");
        SavePlayer(tokens);
    }

    void OnRandomClicked()
    {
        if (playerDone) return;
        if (playerRoutine != null) StopCoroutine(playerRoutine);
        ShowBackButton(false);
        goBack = false;
        if (!nameEntered) displayCard.playerName = L.T("setup.defaultName", currentPlayer + 1);
        playerRoutine = StartCoroutine(RandomPlayer());
    }

    // Sets the primary element. No tokens here: each player gets 1 primary token when a main story card
    // is turned, the first one as the game starts. (Returns the starting tokens, none.)
    List<Element> GivePrimary(CharacterCard player, Element primary)
    {
        player.primaryElement = primary;
        player.elementChosen = true;
        player.Refresh();
        return new List<Element>();
    }

    // The class and its weapon cards; returns the slots they went into.
    List<int> GiveClass(CharacterCard player, ClassData chosen)
    {
        player.characterClass = chosen;
        var slots = new List<int>();
        foreach (var weapon in chosen.weapons)
        {
            player.TryAddItem(weapon);
            slots.Add(player.items.IndexOf(weapon));
        }
        player.Refresh();
        return slots;
    }

    void SavePlayer(List<Element> tokens)
    {
        var player = displayCard;
        Party.players.Add(new PlayerSetup
        {
            name = player.playerName,
            age = currentAge,
            species = player.species,
            bodyType = player.bodyType,
            portrait = player.portrait,
            primaryElement = player.primaryElement,
            tokens = tokens,
            background = player.background,
            characterClass = player.characterClass,
            items = new List<ItemData>(player.items),
            equippedSlot = player.equippedSlot,
            injuries = new List<InjuryData>(player.injuries),
        });
        takenThisPlayer.Clear();
        playerDone = true;
    }

    List<string> BackgroundLabels()
    {
        var labels = new List<string>();
        foreach (var b in backgrounds) labels.Add(b.Name);
        return labels;
    }

    List<string> ClassLabels()
    {
        var labels = new List<string>();
        foreach (var c in classes) labels.Add(c.Name);
        return labels;
    }

    // The 随机角色 button in the bottom right corner (placed in the scene).
    void MakeRandomButton()
    {
        var button = randomCharacterButton;
        if (!button) return;
        button.gameObject.SetActive(true);
        var label = button.GetComponentInChildren<Text>();
        if (label)
        {
            label.text = L.T("setup.randomCharacter");
            var loc = label.GetComponent<LocalizedText>();
            if (!loc) loc = label.gameObject.AddComponent<LocalizedText>();
            loc.key = "setup.randomCharacter";
        }
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(OnRandomClicked);
        randomButton = button;
    }

    // The card is hidden for the name and species steps, which use the centred layout; the rest use the layout
    // with the card. Both layouts are in the scene.
    void ShowCard(bool show)
    {
        cardHolder.gameObject.SetActive(show);
        if (show) displayCard.gameObject.SetActive(true);   // Even if it was switched off in the scene.
        var next = show ? layoutWithCard : layoutNoCard;
        if (layout != next)
        {
            Clear(layout.choiceRow, choiceTemplate.transform);
            layout.stepText.text = "";
            layout.detailText.text = "";
        }
        layoutNoCard.gameObject.SetActive(!show);
        layoutWithCard.gameObject.SetActive(show);
        layout = next;
    }

    // The main-element page: click a token to pick that element (its description shows on the right), then the
    // confirm button (choice = its Element value); or 占卜 (choice = -1). 上一步 leaves with goBack set.
    IEnumerator ChooseElementOnPage(CharacterCard player, System.Action<int> done, int preselect = -1)
    {
        ShowCard(false);
        Clear(choiceRow, choiceTemplate.transform);
        detailText.text = "";
        if (!elementPage) elementPage = ElementPage.Build(screen.transform, speciesPage && speciesPage.title ? speciesPage.title.font : null);
        var page = elementPage;
        layout.gameObject.SetActive(false);
        page.gameObject.SetActive(true);
        page.transform.SetAsLastSibling();
        // No 随机角色 on this page; 上一步 stays on top of it.
        bool randomWasShown = randomCharacterButton && randomCharacterButton.gameObject.activeSelf;
        if (randomCharacterButton) randomCharacterButton.gameObject.SetActive(false);
        if (backButton && backButton.transform.parent == page.transform.parent) backButton.transform.SetAsLastSibling();

        int chosen = -2, selected = -1, hovered = -1;
        bool overDivine = false;
        foreach (var entry in page.entries)
        {
            if (!entry.button) continue;
            int e = (int)entry.element;
            if (entry.image) ElementToken.ApplyLook(entry.image, entry.element);
            var grow = entry.button.GetComponent<HoverGrow>();
            if (grow)
            {
                grow.selected = false;
                grow.onEnter = () => hovered = e;
                grow.onExit = () => { if (hovered == e) hovered = -1; };
            }
            entry.button.onClick.RemoveAllListeners();
            entry.button.onClick.AddListener(() =>
            {
                selected = e;
                foreach (var other in page.entries)
                {
                    var g = other.button ? other.button.GetComponent<HoverGrow>() : null;
                    if (g) g.selected = (int)other.element == e;
                }
            });
        }
        if (page.confirmButton)
        {
            page.confirmButton.onClick.RemoveAllListeners();
            page.confirmButton.onClick.AddListener(() => { if (selected >= 0) chosen = selected; });
        }
        if (preselect >= 0)
        {
            // Coming back from 占卜: its element is already picked, with its description showing.
            selected = preselect;
            foreach (var other in page.entries)
            {
                var g = other.button ? other.button.GetComponent<HoverGrow>() : null;
                if (g) g.selected = (int)other.element == preselect;
            }
        }
        if (page.divineButton)
        {
            page.divineButton.onClick.RemoveAllListeners();
            page.divineButton.onClick.AddListener(() => chosen = -1);
            var hover = page.divineButton.GetComponent<HoverTint>();
            if (!hover) hover = page.divineButton.gameObject.AddComponent<HoverTint>();
            hover.target = null;
            hover.onEnter = () => overDivine = true;
            hover.onExit = () => overDivine = false;
        }

        // Texts follow the mouse, the pick and the language every frame.
        while (chosen == -2 && !goBack)
        {
            if (page.title) page.title.text = L.T("setup.chooseElement", player.playerName);
            if (page.intro) page.intro.text = L.T("setup.elementIntro");
            if (page.divineText) page.divineText.text = L.T("setup.divine");
            if (page.divineHint) page.divineHint.text = overDivine ? L.T("setup.divineHint") : "";
            int shown = hovered >= 0 ? hovered : selected;
            if (page.descPanel) page.descPanel.SetActive(shown >= 0);
            if (page.descText && shown >= 0) page.descText.text = L.T("element.desc." + (Element)shown);
            if (page.confirmButton) page.confirmButton.gameObject.SetActive(selected >= 0);
            if (page.confirmText && selected >= 0) page.confirmText.text = L.T("setup.pickElement", L.ElementName((Element)selected));
            yield return null;
        }
        page.gameObject.SetActive(false);
        layout.gameObject.SetActive(true);
        if (randomCharacterButton) randomCharacterButton.gameObject.SetActive(randomWasShown);
        done(chosen);
    }

    // The 占卜 paper over the element page: type the birthday's month and day; the result line shows the element
    // as soon as the date is real, and 确定 (or Enter) accepts it. 上一步 goes back to the element page.
    IEnumerator DivineOnPage(System.Action<System.DateTime> done)
    {
        ShowCard(false);
        Clear(choiceRow, choiceTemplate.transform);
        detailText.text = "";
        if (!divinationPage) divinationPage = DivinationPage.Build(screen.transform);
        var page = divinationPage;
        layout.gameObject.SetActive(false);
        if (elementPage) elementPage.gameObject.SetActive(true);   // The landscape stays behind the paper.
        page.gameObject.SetActive(true);
        page.transform.SetAsLastSibling();
        bool randomWasShown = randomCharacterButton && randomCharacterButton.gameObject.activeSelf;
        if (randomCharacterButton) randomCharacterButton.gameObject.SetActive(false);
        if (backButton && backButton.transform.parent == page.transform.parent) backButton.transform.SetAsLastSibling();

        page.month.text = "";
        page.day.text = "";
        page.month.interactable = page.day.interactable = true;
        page.month.ActivateInputField();
        bool clicked = false;
        page.confirmButton.onClick.RemoveAllListeners();
        page.confirmButton.onClick.AddListener(() => clicked = true);

        System.DateTime birth = default;
        bool revealed = false;      // After 确定: the element is shown and the button becomes 继续.
        float revealTime = 0f;
        while (!goBack)
        {
            bool zh = L.Current != Language.English;
            if (page.title) page.title.text = L.T("divine.title");
            if (page.hint) page.hint.text = L.T("setup.divineHint");
            if (page.confirmText) page.confirmText.text = revealed ? L.T("setup.continue") : L.T("setup.ok");
            ((Text)page.month.placeholder).text = L.T("setup.month");
            ((Text)page.day.placeholder).text = L.T("setup.day");
            if (page.monthUnit) page.monthUnit.text = zh && page.month.text != "" ? "月" : "";
            if (page.dayUnit) page.dayUnit.text = zh && page.day.text != "" ? "日" : "";

            bool filled = page.month.text != "" && page.day.text != "";
            bool valid = revealed || (filled && Divination.TryParseWithAge(currentAge, page.month.text, page.day.text, System.DateTime.Today, out birth));
            if (page.result)
            {
                if (revealed)
                {
                    // The element fades in after 确定.
                    var e = Divination.DayMaster(birth);
                    page.result.text = L.T("divine.result", L.ElementName(e));
                    var c = DivinationPage.ResultColor(e);
                    float k = Mathf.Clamp01((Time.time - revealTime) / 0.6f);
                    c.a = k;
                    page.result.color = c;
                    page.result.transform.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, 1f - (1f - k) * (1f - k));
                }
                else
                {
                    // Before 确定 only "占卜结果：……"; a wrong date says so.
                    page.result.text = filled && !valid ? L.T("divine.badDate") : L.T("divine.result", zh ? "……" : "...");
                    page.result.color = DivinationPage.Grey;
                    page.result.transform.localScale = Vector3.one;
                }
            }
            page.confirmButton.interactable = valid;

            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool enter = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            bool press = clicked || enter;
            clicked = false;
            // Enter in the month box moves on to the day box.
            if (!revealed && enter && page.month.isFocused && page.month.text != "") page.day.ActivateInputField();
            else if (press && valid)
            {
                if (revealed) break;   // 继续
                revealed = true;       // 确定: show the result, the date can't be changed any more.
                revealTime = Time.time;
                page.month.interactable = page.day.interactable = false;
            }
            yield return null;
        }
        page.result.transform.localScale = Vector3.one;
        page.gameObject.SetActive(false);
        if (elementPage) elementPage.gameObject.SetActive(false);
        layout.gameObject.SetActive(true);
        if (randomCharacterButton) randomCharacterButton.gameObject.SetActive(randomWasShown);
        if (!goBack) done(birth);
    }

    // The four species as portraits: grey until the mouse is over one (its description shows under the row);
    // clicking one picks it (it stays in colour) and shows a confirm button. The page is laid out in the scene.
    IEnumerator ChooseSpecies(CharacterCard player)
    {
        ShowCard(false);
        Clear(choiceRow, choiceTemplate.transform);
        detailText.text = "";
        layout.gameObject.SetActive(false);
        var page = speciesPage;
        page.gameObject.SetActive(true);
        page.transform.SetAsLastSibling();

        var bodyButtons = BodyTypeButtons(page, player);

        bool confirmed = false;
        page.confirmButton.onClick.RemoveAllListeners();
        page.confirmButton.onClick.AddListener(() => confirmed = true);

        int selected = -1, hovered = -1, lastShown = -2;
        int count = Mathf.Min(page.entries.Count, speciesOptions.Count);
        for (int i = 0; i < page.entries.Count; i++)
        {
            var entry = page.entries[i];
            entry.button.gameObject.SetActive(i < count);
            if (i >= count) continue;
            int index = i;
            if (entry.portrait) entry.portrait.sprite = speciesOptions[i].portrait;
            if (entry.tint)
            {
                if (!entry.tint.target) entry.tint.target = entry.portrait;
                entry.tint.Selected = false;
                entry.tint.onEnter = () => hovered = index;
                entry.tint.onExit = () => { if (hovered == index) hovered = -1; };
            }
            entry.button.onClick.RemoveAllListeners();
            entry.button.onClick.AddListener(() =>
            {
                selected = index;
                for (int k = 0; k < count; k++) if (page.entries[k].tint) page.entries[k].tint.Selected = k == index;
            });
        }

        // Refresh the texts every frame: they follow the mouse, the pick and the language.
        while (!confirmed)
        {
            if (page.title) page.title.text = L.T("setup.chooseSpecies", nameEntered ? player.playerName : L.T("setup.investigator", currentPlayer + 1));
            if (page.subtitle) page.subtitle.text = L.T("setup.speciesSubtitle");
            for (int i = 0; i < count; i++)
                if (page.entries[i].nameText) page.entries[i].nameText.text = L.SpeciesName(speciesOptions[i].species);
            int shown = hovered >= 0 ? hovered : selected;
            // A different text starts from the top.
            if (shown != lastShown && page.descriptionScroll) page.descriptionScroll.verticalNormalizedPosition = 1f;
            lastShown = shown;
            if (page.description)
                page.description.text = shown >= 0
                    ? "<b>" + L.SpeciesName(speciesOptions[shown].species) + "</b>\n" + speciesOptions[shown].Description
                    : L.T("setup.speciesIntro");
            page.confirmButton.gameObject.SetActive(selected >= 0);
            for (int b = 0; b < bodyButtons.Count; b++)
            {
                bodyButtons[b].GetComponent<Image>().color = (int)player.bodyType == b ? BodyPicked : PlainButton;
                bodyButtons[b].GetComponentInChildren<Text>().text = L.T(b == 0 ? "setup.body1" : "setup.body2");
            }
            if (selected >= 0 && page.confirmText)
                page.confirmText.text = L.T("setup.pickSpecies", L.SpeciesName(speciesOptions[selected].species));
            yield return null;
        }

        var choice = speciesOptions[selected];
        page.gameObject.SetActive(false);
        layout.gameObject.SetActive(true);
        Clear(choiceRow, choiceTemplate.transform);
        detailText.text = "";
        player.species = choice.species;
        player.portrait = choice.portrait;
    }

    static readonly Color BodyPicked = new Color(0.95f, 0.75f, 0.35f);
    List<Button> bodyButtons;

    // 体型1 / 体型2 on the species page, left of the confirm button (made once, from it). Clicking one picks it.
    List<Button> BodyTypeButtons(SpeciesPage page, CharacterCard player)
    {
        if (bodyButtons == null)
        {
            bodyButtons = new List<Button>();
            var src = (RectTransform)page.confirmButton.transform;
            for (int b = 0; b < 2; b++)
            {
                var button = Instantiate(page.confirmButton, src.parent);
                button.name = "BodyType" + (b + 1);
                button.gameObject.SetActive(true);
                var rt = (RectTransform)button.transform;
                float w = src.rect.width * 0.5f - 6f;
                rt.sizeDelta = new Vector2(w, src.rect.height);
                // In the confirm button's row, to its left: [体型1][体型2]  [选择…].
                float srcCenterX = src.anchoredPosition.x + (0.5f - src.pivot.x) * src.rect.width;
                float centerX = srcCenterX - src.rect.width * 0.5f - 24f - (1 - b) * (w + 12f) - w * 0.5f;
                rt.anchoredPosition = new Vector2(centerX - (0.5f - rt.pivot.x) * w, src.anchoredPosition.y);
                var label = button.GetComponentInChildren<Text>();
                var loc = label ? label.GetComponent<LocalizedText>() : null;
                if (loc) Destroy(loc);
                bodyButtons.Add(button);
            }
        }
        for (int b = 0; b < bodyButtons.Count; b++)
        {
            var type = (BodyType)b;
            bodyButtons[b].onClick.RemoveAllListeners();
            bodyButtons[b].onClick.AddListener(() => player.bodyType = type);
            bodyButtons[b].gameObject.SetActive(true);
        }
        return bodyButtons;
    }

    static void Clear(Transform row, Transform keep)
    {
        foreach (Transform child in row)
        {
            if (child == keep) continue;
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    // The item pile as it will be at the start of the game, so backgrounds can take cards from it.
    void BuildPile()
    {
        pile.Clear();
        foreach (var card in pileCards)
            if (card) for (int c = 0; c < card.copiesInPile; c++) pile.Add(card);
        for (int i = pile.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (pile[i], pile[j]) = (pile[j], pile[i]);
        }
    }

    // Everyone starts the game (and the tutorial) with one random 消耗品 from the item pile, never a 特殊 one,
    // so the first fights aren't too hard. Skipped for a player whose backpack is already full.
    void GiveStartingConsumables()
    {
        foreach (var p in Party.players)
        {
            if (p.items.FindAll(x => x && !CharacterCard.IsEquipment(x)).Count >= CharacterCard.ItemSlots) continue;
            var item = TakeFromPile(x => x && x.kind == ItemKind.Consumable && !x.special);
            if (item) p.items.Add(item);
        }
        takenThisPlayer.Clear();
    }

    ItemData TakeFromPile(System.Predicate<ItemData> match)
    {
        for (int i = pile.Count - 1; i >= 0; i--)
        {
            if (!match(pile[i])) continue;
            var item = pile[i];
            pile.RemoveAt(i);
            Party.takenFromPile.Add(item);
            takenThisPlayer.Add(item);
            return item;
        }
        return null;
    }

    // Shows the choices as buttons and waits until one is clicked (the index ends up in `picked`).
    // A null label leaves that grid cell empty. Each of `inputPlaceholders` adds a text box before the buttons;
    // their texts end up in `lastInputs`. The title, labels and placeholders are re-read when the language changes.
    IEnumerator Choose(System.Func<string> title, System.Func<List<string>> labels, System.Func<int, Color> color, System.Func<int, string> detail,
        System.Func<string[]> inputPlaceholders = null, bool numbersOnly = true, System.Func<string> fixedDetail = null,
        System.Func<string> defaultDetail = null, System.Func<string> intro = null)
    {
        picked = -1;
        stepText.text = title();
        // A step's introduction sits above the buttons (only the steps that have one show it).
        if (layout.introText) layout.introText.text = intro != null ? intro() : "";
        // `defaultDetail`: shown until a button with its own detail is hovered (e.g. the element introduction).
        detailText.text = fixedDetail != null ? fixedDetail() : defaultDetail != null ? defaultDetail() : "";
        // Hide the previous step's buttons right away (Destroy only happens at the end of the frame).
        Clear(choiceRow, choiceTemplate.transform);

        var inputs = new List<InputField>();
        if (inputPlaceholders != null)
            foreach (var p in inputPlaceholders()) inputs.Add(MakeInput(p, numbersOnly));
        if (inputs.Count > 0) inputs[0].ActivateInputField();

        var list = labels();
        var buttonTexts = new Dictionary<int, Text>();
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == null)
            {
                var spacer = new GameObject("Spacer", typeof(RectTransform));
                spacer.transform.SetParent(choiceRow, false);
                continue;
            }
            var button = Instantiate(choiceTemplate, choiceRow);
            button.gameObject.SetActive(true);
            button.GetComponent<Image>().color = color(i);
            var text = button.GetComponentInChildren<Text>();
            text.text = list[i];
            buttonTexts[i] = text;
            int index = i;
            button.onClick.AddListener(() => picked = index);
            var hover = button.gameObject.AddComponent<SetupHover>();
            hover.onHover = () =>
            {
                if (fixedDetail != null) return;
                string d = detail(index);
                detailText.text = string.IsNullOrEmpty(d) && defaultDetail != null ? defaultDetail() : d;
            };
        }
        int seen = languageVersion;
        while (picked < 0 && !goBack)
        {
            if (seen != languageVersion)
            {
                seen = languageVersion;
                stepText.text = title();
                if (layout.introText) layout.introText.text = intro != null ? intro() : "";
                if (fixedDetail != null) detailText.text = fixedDetail();
                else detailText.text = defaultDetail != null ? defaultDetail() : "";
                list = labels();
                foreach (var kv in buttonTexts) kv.Value.text = list[kv.Key];
                if (inputPlaceholders != null)
                {
                    var hints = inputPlaceholders();
                    for (int i = 0; i < inputs.Count && i < hints.Length; i++) ((Text)inputs[i].placeholder).text = hints[i];
                }
            }
            yield return null;
        }
        lastInputs = new string[inputs.Count];
        for (int i = 0; i < inputs.Count; i++) lastInputs[i] = inputs[i].text;
    }

    // A large token of this element, centered over the first column of the choice grid's top two rows.
    GameObject ShowBigToken(Element e)
    {
        var go = new GameObject("BigToken", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(choiceRow.parent, false);
        rt.anchorMin = choiceRow.anchorMin;
        rt.anchorMax = choiceRow.anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.one * bigTokenSize;
        var grid = choiceRow.GetComponent<GridLayoutGroup>();
        Vector2 topLeft = choiceRow.anchoredPosition
            + new Vector2(-choiceRow.rect.width * choiceRow.pivot.x, choiceRow.rect.height * (1f - choiceRow.pivot.y));
        rt.anchoredPosition = topLeft + new Vector2(grid.cellSize.x * 0.5f, -(grid.cellSize.y + grid.spacing.y * 0.5f));
        var image = go.GetComponent<Image>();
        if (tokenPrefab) image.sprite = tokenPrefab.GetComponent<Image>().sprite;
        image.preserveAspect = true;
        ElementToken.ApplyLook(image, e);
        image.raycastTarget = false;
        return go;
    }

    // A number box in the choice row, using the buttons' font (the grid gives it the button size).
    InputField MakeInput(string placeholder, bool numbersOnly)
    {
        var templateText = choiceTemplate.GetComponentInChildren<Text>();
        var go = new GameObject("BirthInput", typeof(RectTransform), typeof(Image), typeof(InputField));
        var rt = (RectTransform)go.transform;
        rt.SetParent(choiceRow, false);
        go.GetComponent<Image>().color = Color.white;

        Text MakeText(string name, Color c)
        {
            var t = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            var trt = (RectTransform)t.transform;
            trt.SetParent(rt, false);
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10, 4);
            trt.offsetMax = new Vector2(-10, -4);
            t.font = templateText.font;
            t.fontSize = templateText.fontSize;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = c;
            t.supportRichText = false;
            return t;
        }

        var field = go.GetComponent<InputField>();
        var hint = MakeText("Placeholder", new Color(0.5f, 0.5f, 0.5f));
        hint.text = placeholder;
        field.placeholder = hint;
        field.textComponent = MakeText("Text", Color.black);
        field.contentType = numbersOnly ? InputField.ContentType.IntegerNumber : InputField.ContentType.Standard;
        if (!numbersOnly) field.characterLimit = 12;
        return field;
    }

    // What the background card gives at the start: its items, cards from the item pile, a 负伤.
    // Unless `silent`, the new cards are shown with a "获得…" step.
    IEnumerator GiveBackgroundStart(CharacterCard player, BackgroundData bg, bool silent)
    {
        if (!bg) yield break;
        var got = new List<ItemData>();
        foreach (var item in bg.startItems)
            if (item && player.TryAddItem(item)) got.Add(item);
        foreach (var wanted in bg.pileItems)
        {
            var item = TakeFromPile(x => x == wanted);
            if (item && player.TryAddItem(item)) got.Add(item);
        }
        for (int i = 0; i < bg.randomConsumables; i++)
        {
            var item = TakeFromPile(x => x && x.kind == ItemKind.Consumable);
            if (item && player.TryAddItem(item)) got.Add(item);
        }
        player.Refresh();
        if (got.Count > 0 && !silent)
        {
            ShowWeapons(got);
            bool consumables = got.TrueForAll(x => x.kind == ItemKind.Consumable);
            yield return Choose(() =>
                {
                    var names = new StringBuilder();
                    for (int i = 0; i < got.Count; i++)
                        names.Append(i == 0 ? "" : i == got.Count - 1 ? L.T("setup.and") : L.T("setup.listSep")).Append(got[i].Name);
                    return L.T(consumables ? "setup.gotConsumables" : "setup.gotItems", player.playerName, bg.Name, names.ToString());
                },
                () => new List<string> { L.T("setup.continue") }, i => PlainButton, i => "");
            ShowWeapons(null);
            if (goBack) yield break;
        }
        if (bg.startInjury)
        {
            var injuries = InjuryDeck.Find();
            if (injuries) yield return injuries.Give(player, bg.startInjury, false, null);
            else { player.injuries.Add(bg.startInjury); player.Refresh(); }
            if (!silent)
                yield return Choose(() => L.T("setup.startInjury", player.playerName, bg.Name, bg.startInjury.Title, bg.startInjury.EffectText),
                    () => new List<string> { L.T("setup.continue") }, i => PlainButton, i => "");
        }
    }

    void GiveTokens(CharacterCard player, Element[] elements)
    {
        if (!player.tokenArea || !tokenPrefab) return;
        Canvas.ForceUpdateCanvases();
        float width = player.tokenArea.rect.width;
        for (int i = 0; i < elements.Length; i++)
        {
            var token = Instantiate(tokenPrefab, player.tokenArea);
            token.SetElement(elements[i]);
            float x = (i + 1) * width / (elements.Length + 1) - width * 0.5f;
            ((RectTransform)token.transform).anchoredPosition = token.ClampToParent(new Vector2(x, 0f));
        }
    }

    // Shows these weapon cards under the choices (null clears them).
    void ShowWeapons(List<ItemData> weapons)
    {
        foreach (Transform child in weaponRow)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        if (weapons == null) return;
        foreach (var weapon in weapons)
        {
            var card = Instantiate(itemCardPrefab, weaponRow);
            card.SetItem(weapon);
            card.draggable = false;
        }
    }

    static string WeaponNames(ClassData c)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < c.weapons.Count; i++)
        {
            if (i > 0) sb.Append(L.T("setup.listSep"));
            sb.Append(c.weapons[i] ? c.weapons[i].Name : "?");
        }
        return sb.ToString();
    }

}
