using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    internal static class GalgameDialogueUiBuilder
    {
        public static Image EnsureImageChild(Transform parent, string name, Image current, bool allowParentImage = true)
        {
            if (parent == null)
            {
                return current;
            }

            if (current != null && (allowParentImage || current.transform != parent))
            {
                if (current.transform.parent != parent)
                {
                    current.transform.SetParent(parent, false);
                }

                return current;
            }

            var existing = parent.Find(name);
            if (existing == null)
            {
                existing = CreateChild(parent, name, typeof(CanvasRenderer), typeof(Image));
            }

            var image = existing.GetComponent<Image>();
            return image != null ? image : existing.gameObject.AddComponent<Image>();
        }

        public static Text EnsureTextChild(Transform parent, string name, Text current)
        {
            if (parent == null)
            {
                return current;
            }

            if (current != null)
            {
                if (current.transform.parent != parent)
                {
                    current.transform.SetParent(parent, false);
                }

                return current;
            }

            var existing = parent.Find(name);
            if (existing == null)
            {
                existing = CreateChild(parent, name, typeof(CanvasRenderer), typeof(Text));
            }

            var text = existing.GetComponent<Text>();
            return text != null ? text : existing.gameObject.AddComponent<Text>();
        }

        public static RectTransform EnsureMaskRoot(Transform parent, string name, RectTransform current)
        {
            if (parent == null)
            {
                return current;
            }

            if (current == null)
            {
                var existing = parent.Find(name);
                if (existing == null)
                {
                    existing = CreateChild(parent, name, typeof(RectMask2D));
                }

                current = existing.GetComponent<RectTransform>();
            }

            if (current != null && current.GetComponent<RectMask2D>() == null)
            {
                current.gameObject.AddComponent<RectMask2D>();
            }

            return current;
        }

        public static RectTransform EnsureActionRoot(Transform parent, RectTransform current)
        {
            if (parent == null)
            {
                return current;
            }

            if (current == null)
            {
                var existing = parent.Find("DialogueActions");
                if (existing == null)
                {
                    existing = CreateChild(parent, "DialogueActions", typeof(HorizontalLayoutGroup));
                }

                current = existing.GetComponent<RectTransform>();
            }

            if (current != null && current.GetComponent<HorizontalLayoutGroup>() == null)
            {
                current.gameObject.AddComponent<HorizontalLayoutGroup>();
            }

            return current;
        }

        public static Button EnsureActionButton(RectTransform actionRoot, string name, Button current)
        {
            if (actionRoot == null)
            {
                return current;
            }

            if (current == null)
            {
                var existing = actionRoot.Find(name);
                if (existing == null)
                {
                    existing = CreateChild(actionRoot, name, typeof(CanvasRenderer), typeof(Image), typeof(Button));
                }

                current = existing.GetComponent<Button>();
            }

            if (current != null && current.GetComponent<Image>() == null)
            {
                current.gameObject.AddComponent<Image>();
            }

            return current;
        }

        private static Transform CreateChild(Transform parent, string name, params System.Type[] extraComponents)
        {
            var components = new System.Type[extraComponents.Length + 1];
            components[0] = typeof(RectTransform);
            for (var i = 0; i < extraComponents.Length; i++)
            {
                components[i + 1] = extraComponents[i];
            }

            var child = new GameObject(name, components);
            child.transform.SetParent(parent, false);
            return child.transform;
        }
    }
}
