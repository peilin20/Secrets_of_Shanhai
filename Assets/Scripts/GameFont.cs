using UnityEngine;

// The game's font (Noto Serif SC, in Resources/Fonts). Text made in code uses this.
// To change the font, replace Resources/Fonts/NotoSerifSC-Regular.otf (keep the name), or change the path here.
public static class GameFont
{
    static Font font, bold;

    public static Font Get()
    {
        if (!font) font = Resources.Load<Font>("Fonts/NotoSerifSC-Regular");
        if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");   // Fallback if the file is missing.
        return font;
    }

    // The Bold weight (Resources/Fonts/NotoSerifSC-Bold.otf); the regular one if it's missing.
    public static Font Bold()
    {
        if (!bold) bold = Resources.Load<Font>("Fonts/NotoSerifSC-Bold");
        return bold ? bold : Get();
    }
}
