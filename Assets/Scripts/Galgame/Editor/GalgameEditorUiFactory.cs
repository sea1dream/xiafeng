using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework.Editor
{
    internal static class GalgameEditorUiFactory
    {
        public static Button CreateButton(string name, Transform parent, string label, int fontSize)
        {
            var rect = CreateRect(name, parent);
            rect.sizeDelta = new Vector2(240f, 72f);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.88f);
            var button = rect.gameObject.AddComponent<Button>();

            var text = CreateText("Label", rect, fontSize, FontStyle.Normal, TextAnchor.MiddleCenter, GalgameFontRole.Bold);
            Stretch(text.rectTransform);
            text.text = label;
            text.color = new Color(0.08f, 0.08f, 0.1f, 1f);
            return button;
        }

        public static (Button button, Text label) CreateDialogueActionButton(string name, Transform parent, string label)
        {
            var rect = CreateRect(name, parent);
            rect.sizeDelta = new Vector2(160f, 42f);

            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.01f);

            var button = rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;

            var text = CreateText("Label", rect, 24, FontStyle.Bold, TextAnchor.MiddleCenter, GalgameFontRole.Bold);
            Stretch(text.rectTransform);
            text.text = label;
            text.color = Color.white;
            text.raycastTarget = false;
            return (button, text);
        }

        public static InputField CreateInputField(Transform parent)
        {
            var rect = CreateRect("InputField", parent);
            rect.sizeDelta = new Vector2(560f, 70f);

            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.92f);

            var input = rect.gameObject.AddComponent<InputField>();
            input.characterLimit = 12;
            input.contentType = InputField.ContentType.Standard;
            input.lineType = InputField.LineType.SingleLine;

            var text = CreateText("Text", rect, 30, FontStyle.Normal, TextAnchor.MiddleCenter);
            text.color = new Color(0.08f, 0.08f, 0.1f, 1f);
            text.supportRichText = false;
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(24f, 6f);
            text.rectTransform.offsetMax = new Vector2(-24f, -6f);

            var placeholder = CreateText("Placeholder", rect, 24, FontStyle.Italic, TextAnchor.MiddleCenter);
            placeholder.text = "输入密码";
            placeholder.color = new Color(0.2f, 0.2f, 0.2f, 0.55f);
            Stretch(placeholder.rectTransform);
            placeholder.rectTransform.offsetMin = new Vector2(24f, 6f);
            placeholder.rectTransform.offsetMax = new Vector2(-24f, -6f);

            input.textComponent = text;
            input.placeholder = placeholder;

            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 70f;
            return input;
        }

        public static Text CreateText(
            string name,
            Transform parent,
            int fontSize,
            FontStyle style,
            TextAnchor anchor,
            GalgameFontRole fontRole = GalgameFontRole.Regular)
        {
            var rect = CreateRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = LoadFontForRole(fontRole);
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Normal;
            text.alignment = anchor;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.lineSpacing = 1.2f;
            text.raycastTarget = false;
            return text;
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Font LoadFontForRole(GalgameFontRole role)
        {
            var path = "Assets/Resources/Galgame/Fonts/dialogue_regular.otf";
            if (role == GalgameFontRole.Bold)
            {
                path = "Assets/Resources/Galgame/Fonts/dialogue_bold.otf";
            }
            else if (role == GalgameFontRole.Heavy)
            {
                path = "Assets/Resources/Galgame/Fonts/dialogue_heavy.otf";
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(path);
            return font != null ? font : GalgameFontUtility.GetFont(role);
        }
    }
}
