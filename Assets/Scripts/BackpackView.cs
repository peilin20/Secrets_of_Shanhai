using UnityEngine;

// The bottom row of the combat / social window shows every player's backpack as a pile (see HandPiles).
public static class BackpackView
{
    // Each pile has its player's name under it, so the old "背包：" label above the row is hidden.
    public static void HideLabel(RectTransform itemRow)
    {
        var label = itemRow.parent.Find("ItemsLabel");
        if (label) label.gameObject.SetActive(false);
    }
}
