using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GalgameFramework
{
    internal static class GalgameCollectionUiBuilder
    {
        public static void EnsureView(GalgameCollectionView view, GalgameCollectionConfig config, UnityAction toggleAction)
        {
            if (view == null || config == null)
            {
                return;
            }

            if (view.panelRoot == null)
            {
                view.panelRoot = view.transform as RectTransform;
            }

            if (view.panelRoot == null)
            {
                return;
            }

            view.panelRoot.anchorMin = new Vector2(1f, 0.5f);
            view.panelRoot.anchorMax = new Vector2(1f, 0.5f);
            view.panelRoot.pivot = new Vector2(1f, 0.5f);
            view.panelRoot.anchoredPosition = new Vector2(config.panelOffsetX, config.panelOffsetY);

            if (view.panelImage == null)
            {
                view.panelImage = view.GetComponent<Image>();
            }

            if (view.panelImage == null)
            {
                view.panelImage = view.gameObject.AddComponent<Image>();
            }

            view.panelImage.color = Color.white;
            view.panelImage.raycastTarget = true;
            view.panelImage.preserveAspect = false;

            EnsureToggleButton(view, config, toggleAction);
            EnsureItemRoot(view);
        }

        public static void ApplyPanelState(
            GalgameCollectionView view,
            GalgameCollectionConfig config,
            bool isOpen,
            Sprite closedPanelSprite,
            Sprite openPanelSprite)
        {
            if (view == null || view.panelRoot == null || view.panelImage == null || config == null)
            {
                return;
            }

            view.panelRoot.sizeDelta = new Vector2(isOpen ? config.openWidth : config.closedWidth, config.panelHeight);
            view.panelImage.sprite = isOpen ? openPanelSprite : closedPanelSprite;
            view.panelImage.type = Image.Type.Simple;

            if (view.itemRoot != null)
            {
                view.itemRoot.sizeDelta = view.panelRoot.sizeDelta;
            }
        }

        public static GameObject CreateItemIcon(
            RectTransform itemRoot,
            GalgameCollectionConfig config,
            GalgameCollectionItem item,
            int index,
            UnityAction clickAction)
        {
            if (itemRoot == null || config == null || item == null)
            {
                return null;
            }

            var iconPath = config.ResolveItemIconPath(item);
            var iconSprite = LoadSprite(iconPath);
            if (iconSprite == null)
            {
                Debug.LogWarning($"Missing collection item icon at Resources/{iconPath}.");
                return null;
            }

            var iconObject = new GameObject($"Item_{item.displayName}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            iconObject.transform.SetParent(itemRoot, false);

            var iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 1f);
            iconRect.anchorMax = new Vector2(0f, 1f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = config.ResolveItemIconSize(item);
            iconRect.anchoredPosition = config.ResolveItemIconPosition(item, index);

            var iconImage = iconObject.GetComponent<Image>();
            iconImage.sprite = iconSprite;
            iconImage.color = Color.white;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = true;

            var button = iconObject.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.RemoveAllListeners();
            if (clickAction != null)
            {
                button.onClick.AddListener(clickAction);
            }

            return iconObject;
        }

        public static Sprite LoadSprite(string resourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                return null;
            }

            var path = resourcePath.Trim().Replace(".png", string.Empty).Replace(".jpg", string.Empty);
            return Resources.Load<Sprite>(path);
        }

        private static void EnsureToggleButton(GalgameCollectionView view, GalgameCollectionConfig config, UnityAction toggleAction)
        {
            if (view.toggleButton == null)
            {
                var toggleObject = new GameObject("ToggleButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                toggleObject.transform.SetParent(view.panelRoot, false);
                view.toggleButton = toggleObject.GetComponent<Button>();

                var toggleImage = toggleObject.GetComponent<Image>();
                toggleImage.color = new Color(1f, 1f, 1f, 0.001f);
                toggleImage.raycastTarget = true;
            }

            var toggleRect = view.toggleButton.GetComponent<RectTransform>();
            toggleRect.anchorMin = new Vector2(0f, 0.5f);
            toggleRect.anchorMax = new Vector2(0f, 0.5f);
            toggleRect.pivot = new Vector2(0.5f, 0.5f);
            toggleRect.anchoredPosition = new Vector2(config.toggleCenterX, config.toggleCenterY);
            toggleRect.sizeDelta = new Vector2(config.toggleWidth, config.toggleHeight);

            view.toggleButton.transition = Selectable.Transition.None;
            view.toggleButton.onClick.RemoveAllListeners();
            view.toggleButton.onClick.AddListener(toggleAction);
        }

        private static void EnsureItemRoot(GalgameCollectionView view)
        {
            if (view.itemRoot != null)
            {
                return;
            }

            var itemObject = new GameObject("Items", typeof(RectTransform));
            itemObject.transform.SetParent(view.panelRoot, false);
            view.itemRoot = itemObject.GetComponent<RectTransform>();
            view.itemRoot.anchorMin = new Vector2(0f, 1f);
            view.itemRoot.anchorMax = new Vector2(0f, 1f);
            view.itemRoot.pivot = new Vector2(0f, 1f);
            view.itemRoot.anchoredPosition = Vector2.zero;
        }
    }
}
