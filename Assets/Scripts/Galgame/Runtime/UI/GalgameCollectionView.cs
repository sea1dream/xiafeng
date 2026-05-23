using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameCollectionView : MonoBehaviour
    {
        public RectTransform panelRoot;
        public Image panelImage;
        public RectTransform itemRoot;
        public Button toggleButton;

        private readonly List<GameObject> itemObjects = new List<GameObject>();
        private GalgameCollectionConfig config;
        private GalgameRuntimeState lastState;
        private Sprite closedPanelSprite;
        private Sprite openPanelSprite;
        private bool isOpen;

        public void Initialize(GalgameCollectionConfig collectionConfig)
        {
            config = collectionConfig ?? new GalgameCollectionConfig();
            closedPanelSprite = LoadSprite(config.closedPanelResourcePath);
            openPanelSprite = LoadSprite(config.openPanelResourcePath);
            isOpen = config.startOpen;
            EnsureView();
            ApplyPanelState();
        }

        public void Refresh(GalgameRuntimeState state)
        {
            lastState = state;
            EnsureView();
            ClearItems();

            if (!isOpen || config == null || itemRoot == null)
            {
                if (itemRoot != null)
                {
                    itemRoot.gameObject.SetActive(false);
                }

                return;
            }

            itemRoot.gameObject.SetActive(true);
            var unlockedItems = config.ResolveUnlockedItems(state);
            var maxItems = Mathf.Min(unlockedItems.Count, config.maxVisibleItems);
            for (var i = 0; i < maxItems; i++)
            {
                CreateItemIcon(unlockedItems[i], i);
            }
        }

        private void ToggleOpen()
        {
            isOpen = !isOpen;
            ApplyPanelState();
            Refresh(lastState);
        }

        private void EnsureView()
        {
            if (panelRoot == null)
            {
                panelRoot = transform as RectTransform;
            }

            if (panelRoot == null)
            {
                return;
            }

            panelRoot.anchorMin = new Vector2(1f, 0.5f);
            panelRoot.anchorMax = new Vector2(1f, 0.5f);
            panelRoot.pivot = new Vector2(1f, 0.5f);
            panelRoot.anchoredPosition = new Vector2(config.panelOffsetX, config.panelOffsetY);

            if (panelImage == null)
            {
                panelImage = GetComponent<Image>();
            }

            if (panelImage == null)
            {
                panelImage = gameObject.AddComponent<Image>();
            }

            panelImage.color = Color.white;
            panelImage.raycastTarget = true;
            panelImage.preserveAspect = false;

            EnsureToggleButton();
            EnsureItemRoot();
        }

        private void EnsureToggleButton()
        {
            if (toggleButton == null)
            {
                var toggleObject = new GameObject("ToggleButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                toggleObject.transform.SetParent(panelRoot, false);
                toggleButton = toggleObject.GetComponent<Button>();

                var toggleImage = toggleObject.GetComponent<Image>();
                toggleImage.color = new Color(1f, 1f, 1f, 0.001f);
                toggleImage.raycastTarget = true;
            }

            var toggleRect = toggleButton.GetComponent<RectTransform>();
            toggleRect.anchorMin = new Vector2(0f, 0.5f);
            toggleRect.anchorMax = new Vector2(0f, 0.5f);
            toggleRect.pivot = new Vector2(0.5f, 0.5f);
            toggleRect.anchoredPosition = new Vector2(config.toggleCenterX, config.toggleCenterY);
            toggleRect.sizeDelta = new Vector2(config.toggleWidth, config.toggleHeight);

            toggleButton.transition = Selectable.Transition.None;
            toggleButton.onClick.RemoveAllListeners();
            toggleButton.onClick.AddListener(ToggleOpen);
        }

        private void EnsureItemRoot()
        {
            if (itemRoot != null)
            {
                return;
            }

            var itemObject = new GameObject("Items", typeof(RectTransform));
            itemObject.transform.SetParent(panelRoot, false);
            itemRoot = itemObject.GetComponent<RectTransform>();
            itemRoot.anchorMin = new Vector2(0f, 1f);
            itemRoot.anchorMax = new Vector2(0f, 1f);
            itemRoot.pivot = new Vector2(0f, 1f);
            itemRoot.anchoredPosition = Vector2.zero;
        }

        private void ApplyPanelState()
        {
            if (panelRoot == null || panelImage == null || config == null)
            {
                return;
            }

            panelRoot.sizeDelta = new Vector2(isOpen ? config.openWidth : config.closedWidth, config.panelHeight);
            panelImage.sprite = isOpen ? openPanelSprite : closedPanelSprite;
            panelImage.type = Image.Type.Simple;

            if (itemRoot != null)
            {
                itemRoot.sizeDelta = panelRoot.sizeDelta;
            }
        }

        private void CreateItemIcon(GalgameCollectionItem item, int index)
        {
            var iconPath = config.ResolveItemIconPath(item);
            var iconSprite = LoadSprite(iconPath);
            if (iconSprite == null)
            {
                Debug.LogWarning($"Missing collection item icon at Resources/{iconPath}.");
                return;
            }

            var iconObject = new GameObject($"Item_{item.displayName}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObject.transform.SetParent(itemRoot, false);
            itemObjects.Add(iconObject);

            var iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 1f);
            iconRect.anchorMax = new Vector2(0f, 1f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = config.ResolveItemIconSize(item);
            var iconOffset = config.ResolveItemIconOffset(item);
            iconRect.anchoredPosition = new Vector2(
                config.iconCenterX + iconOffset.x,
                -config.firstIconTopY - config.iconSpacingY * index + iconOffset.y);

            var iconImage = iconObject.GetComponent<Image>();
            iconImage.sprite = iconSprite;
            iconImage.color = Color.white;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
        }

        private void ClearItems()
        {
            for (var i = itemObjects.Count - 1; i >= 0; i--)
            {
                var itemObject = itemObjects[i];
                if (itemObject == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Destroy(itemObject);
                }
                else
                {
                    DestroyImmediate(itemObject);
                }
            }

            itemObjects.Clear();
        }

        private static Sprite LoadSprite(string resourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                return null;
            }

            var path = resourcePath.Trim().Replace(".png", string.Empty).Replace(".jpg", string.Empty);
            return Resources.Load<Sprite>(path);
        }
    }
}
