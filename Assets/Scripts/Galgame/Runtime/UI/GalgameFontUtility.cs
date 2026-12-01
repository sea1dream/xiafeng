using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public enum GalgameFontRole
    {
        Regular,
        Bold,
        Heavy
    }

    public static class GalgameFontUtility
    {
        private const string RegularFontPath = "Galgame/Fonts/dialogue_regular";
        private const string BoldFontPath = "Galgame/Fonts/dialogue_bold";

        private static Font regularFont;
        private static Font boldFont;

        public static Font GetFont(GalgameFontRole role)
        {
            switch (role)
            {
                case GalgameFontRole.Heavy:
                case GalgameFontRole.Bold:
                    return boldFont != null ? boldFont : boldFont = LoadFont(BoldFontPath);
                default:
                    return regularFont != null ? regularFont : regularFont = LoadFont(RegularFontPath);
            }
        }

        public static void Apply(Text text, GalgameFontRole role, float lineSpacing = 1.2f)
        {
            if (text == null)
            {
                return;
            }

            var font = GetFont(role);
            if (font != null)
            {
                text.font = font;
            }

            text.fontStyle = FontStyle.Normal;
            text.lineSpacing = lineSpacing;
        }

        private static Font LoadFont(string path)
        {
            var font = Resources.Load<Font>(path);
            if (font == null)
            {
                Debug.LogWarning($"Missing galgame font Resources/{path}. Falling back to LegacyRuntime.ttf.");
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            return font;
        }
    }
}
