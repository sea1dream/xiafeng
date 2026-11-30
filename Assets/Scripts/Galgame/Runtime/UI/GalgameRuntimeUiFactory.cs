using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    internal static class GalgameRuntimeUiFactory
    {
        public static Image EnsureModalInputBlocker(Image current, Transform preferredParent)
        {
            if (current != null)
            {
                return current;
            }

            var parent = preferredParent != null ? preferredParent : FindCanvasTransform();
            if (parent == null)
            {
                return null;
            }

            var existing = parent.Find("ModalInputBlocker");
            if (existing != null && existing.TryGetComponent(out Image existingImage))
            {
                ConfigureModalInputBlocker(existingImage);
                return existingImage;
            }

            var blockerObject = new GameObject("ModalInputBlocker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            blockerObject.transform.SetParent(parent, false);
            Stretch(blockerObject.GetComponent<RectTransform>());

            var image = blockerObject.GetComponent<Image>();
            ConfigureModalInputBlocker(image);
            return image;
        }

        public static GalgameHotspotView EnsureHotspotView(GalgameHotspotView current)
        {
            if (current != null)
            {
                return current;
            }

            current = Object.FindAnyObjectByType<GalgameHotspotView>(FindObjectsInactive.Include);
            if (current != null)
            {
                return current;
            }

            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("GalgameController cannot create hotspots without a Canvas.");
                return null;
            }

            var rootObject = new GameObject("Hotspots", typeof(RectTransform));
            rootObject.transform.SetParent(canvas.transform, false);
            var rootRect = rootObject.GetComponent<RectTransform>();
            Stretch(rootRect);

            current = rootObject.AddComponent<GalgameHotspotView>();
            current.hotspotRoot = rootRect;
            rootObject.SetActive(false);
            return current;
        }

        public static GalgameCollectionView EnsureCollectionView(GalgameCollectionView current)
        {
            if (current != null)
            {
                return current;
            }

            current = Object.FindAnyObjectByType<GalgameCollectionView>(FindObjectsInactive.Include);
            if (current != null)
            {
                return current;
            }

            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("GalgameController cannot create collection view without a Canvas.");
                return null;
            }

            var rootObject = new GameObject("CollectionPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rootObject.transform.SetParent(canvas.transform, false);
            rootObject.transform.SetAsLastSibling();
            return rootObject.AddComponent<GalgameCollectionView>();
        }

        public static GalgameOpeningAnimationView EnsureOpeningAnimationView(GalgameOpeningAnimationView current)
        {
            if (current != null)
            {
                return current;
            }

            current = Object.FindAnyObjectByType<GalgameOpeningAnimationView>(FindObjectsInactive.Include);
            if (current != null)
            {
                return current;
            }

            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("GalgameController cannot create opening animation without a Canvas.");
                return null;
            }

            var rootObject = new GameObject("OpeningAnimation", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            rootObject.transform.SetParent(canvas.transform, false);
            rootObject.transform.SetAsLastSibling();
            Stretch(rootObject.GetComponent<RectTransform>());
            rootObject.SetActive(false);
            return rootObject.AddComponent<GalgameOpeningAnimationView>();
        }

        public static GalgameSaveLoadView EnsureSaveLoadView(GalgameSaveLoadView current, GalgameController controller)
        {
            if (current != null)
            {
                return current;
            }

            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                return null;
            }

            var rootObject = new GameObject("SaveLoadPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rootObject.transform.SetParent(canvas.transform, false);
            var rootRect = rootObject.GetComponent<RectTransform>();
            Stretch(rootRect);

            var background = rootObject.GetComponent<Image>();
            background.sprite = Resources.Load<Sprite>("Galgame/UI/save_screen");
            background.color = Color.white;
            background.raycastTarget = true;

            var title = CreateText("Title", rootRect, 46, FontStyle.Bold, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -66f);
            title.rectTransform.sizeDelta = new Vector2(520f, 72f);
            title.color = new Color(0.52f, 0.28f, 0.18f, 1f);

            var hint = CreateText("Hint", rootRect, 24, FontStyle.Normal, TextAnchor.MiddleCenter);
            hint.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            hint.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            hint.rectTransform.pivot = new Vector2(0.5f, 1f);
            hint.rectTransform.anchoredPosition = new Vector2(0f, -126f);
            hint.rectTransform.sizeDelta = new Vector2(760f, 48f);
            hint.color = new Color(0.42f, 0.24f, 0.17f, 0.9f);

            var close = CreateButton("Close", rootRect, "关闭", 22);
            var closeRect = close.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-60f, -58f);
            closeRect.sizeDelta = new Vector2(140f, 52f);
            close.GetComponent<Image>().color = new Color(1f, 0.96f, 0.88f, 0.88f);

            var slotLayoutObject = new GameObject("SaveSlotLayout", typeof(RectTransform));
            slotLayoutObject.transform.SetParent(rootRect, false);
            var slotLayout = slotLayoutObject.GetComponent<RectTransform>();
            Stretch(slotLayout);

            var positions = new[]
            {
                new Vector2(-425f, 185f),
                new Vector2(-40f, 220f),
                new Vector2(360f, 250f),
                new Vector2(-405f, -75f),
                new Vector2(25f, -25f)
            };
            var sizes = new[]
            {
                new Vector2(300f, 150f),
                new Vector2(310f, 150f),
                new Vector2(320f, 150f),
                new Vector2(310f, 150f),
                new Vector2(330f, 150f)
            };
            var buttons = new Button[positions.Length];
            var thumbnails = new Image[positions.Length];
            var labels = new Text[positions.Length];

            for (var i = 0; i < positions.Length; i++)
            {
                var button = CreateButton($"SaveSlot{i + 1}", slotLayout, $"存档 {i + 1}\n空存档", 16);
                var rect = button.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = positions[i];
                rect.sizeDelta = sizes[i];
                rect.localEulerAngles = new Vector3(0f, 0f, 5f);
                button.GetComponent<Image>().color = new Color(1f, 0.92f, 0.78f, 0.08f);

                var thumbnailObject = new GameObject("Thumbnail", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                thumbnailObject.transform.SetParent(rect, false);
                var thumbnailRect = thumbnailObject.GetComponent<RectTransform>();
                thumbnailRect.anchorMin = new Vector2(0f, 0.34f);
                thumbnailRect.anchorMax = new Vector2(1f, 1f);
                thumbnailRect.offsetMin = new Vector2(10f, 6f);
                thumbnailRect.offsetMax = new Vector2(-10f, -8f);

                var thumbnail = thumbnailObject.GetComponent<Image>();
                thumbnail.color = new Color(1f, 0.96f, 0.86f, 0.16f);
                thumbnail.preserveAspect = true;
                thumbnail.raycastTarget = false;

                var label = button.GetComponentInChildren<Text>();
                label.color = new Color(0.36f, 0.2f, 0.14f, 1f);
                label.rectTransform.anchorMin = new Vector2(0f, 0f);
                label.rectTransform.anchorMax = new Vector2(1f, 0.34f);
                label.rectTransform.offsetMin = new Vector2(8f, 2f);
                label.rectTransform.offsetMax = new Vector2(-8f, -2f);
                labels[i] = label;
                buttons[i] = button;
                thumbnails[i] = thumbnail;
            }

            var view = rootObject.AddComponent<GalgameSaveLoadView>();
            view.root = rootObject;
            view.backgroundImage = background;
            view.titleText = title;
            view.hintText = hint;
            view.closeButton = close;
            view.slotButtons = buttons;
            view.slotThumbnailImages = thumbnails;
            view.slotTexts = labels;
            view.backgroundResourcePath = "Galgame/UI/save_screen";
            view.Bind(controller);
            return view;
        }

        private static Transform FindCanvasTransform()
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
            return canvas != null ? canvas.transform : null;
        }

        private static void ConfigureModalInputBlocker(Image image)
        {
            if (image == null)
            {
                return;
            }

            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = false;
            image.gameObject.SetActive(false);
        }

        private static Text CreateText(string name, Transform parent, int fontSize, FontStyle style, TextAnchor anchor)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textObject.transform.SetParent(parent, false);
            var text = textObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = anchor;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(string name, Transform parent, string label, int fontSize)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var image = buttonObject.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.88f);

            var text = CreateText("Label", buttonObject.transform, fontSize, FontStyle.Normal, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            text.text = label;
            text.color = new Color(0.08f, 0.08f, 0.1f, 1f);

            return buttonObject.GetComponent<Button>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
