using System.Text;
using UnityEngine;
using UnityEngine.UI;

// Shows one SocialData on a card: NPC name, its candidate tokens under the name, picture,
// then 初始好感度 / outcomes / 失败 / 特殊.
public class SocialCard : MonoBehaviour
{
    public SocialData data;

    [Header("UI")]
    public Text titleText;
    public RectTransform poolRow;     // One circle per candidate token.
    public Image circleTemplate;      // Inactive; copied per token.
    public Image socialImage;
    public Text bodyText;

    // Switching language redraws the card in the new language.
    void OnEnable() { L.Changed += Refresh; }
    void OnDisable() { L.Changed -= Refresh; }

    void Start()
    {
        Refresh();
        if (Application.isPlaying) ImageZoom.Enable(socialImage);   // Click the picture: full screen.
    }

    public void SetSocial(SocialData social)
    {
        data = social;
        Refresh();
    }

    public void Refresh()
    {
        if (!data) return;
        if (titleText) titleText.text = data.Title;
        if (poolRow && circleTemplate)
        {
            foreach (Transform child in poolRow)
                if (child != circleTemplate.transform) Destroy(child.gameObject);
            foreach (var e in data.pool)
            {
                var circle = Instantiate(circleTemplate, poolRow);
                circle.gameObject.SetActive(true);
                ElementToken.ApplyLook(circle, e);
                var label = circle.GetComponentInChildren<Text>();
                label.text = CombatCard.ElementChar(e);
                label.enabled = !ElementToken.SpriteFor(e);   // The art already shows the element.
            }
        }
        if (socialImage)
        {
            // Crops to fill the frame instead of stretching.
            socialImage.sprite = data.image;
            socialImage.enabled = data.image != null;
            var fitter = socialImage.GetComponent<AspectRatioFitter>();
            if (fitter && data.image) fitter.aspectRatio = data.image.rect.width / data.image.rect.height;
        }
        if (bodyText)
        {
            // No space after a label: Unity's text wraps at spaces, which would push Chinese text to the next line.
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(data.Description)) sb.Append(data.Description).Append("\n\n");
            sb.Append("<b>").Append(L.T("sc.start")).Append("</b>").Append(data.startingFavor);
            foreach (var outcome in data.outcomes)
                sb.Append("\n\n<b>").Append(outcome.Label).Append(L.T("sc.need", outcome.favorNeeded)).Append("</b>").Append(outcome.Reward);
            sb.Append("\n\n<b>").Append(L.T("cc.fail")).Append("</b>").Append(data.FailureResult);
            if (!string.IsNullOrEmpty(data.Special)) sb.Append("\n\n<b>").Append(L.T("cc.special")).Append("</b>").Append(data.Special);
            bodyText.text = sb.ToString();
        }
    }
}
