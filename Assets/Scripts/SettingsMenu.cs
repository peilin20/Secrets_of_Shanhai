using UnityEngine;
using UnityEngine.UI;

// On the SettingsOverlay prefab: the inkstone button opens the panel, the panel switches language and closes.
// Drag the buttons / panel into these slots if you rebuild the layout.
public class SettingsMenu : MonoBehaviour
{
    public Button openButton;       // The inkstone in the corner.
    public GameObject panel;        // The dim backdrop + box; hidden until the button is clicked.
    public Button languageButton;   // 中 / EN switch.
    public Button closeButton;

    void Start()   // Start, not Awake: when built from code the slots are filled right after AddComponent.
    {
        if (panel) panel.SetActive(false);
        if (openButton) openButton.onClick.AddListener(() => panel.SetActive(true));
        if (closeButton) closeButton.onClick.AddListener(() => panel.SetActive(false));
        if (languageButton) languageButton.onClick.AddListener(L.Toggle);
    }
}
