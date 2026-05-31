using System.Collections.Generic;
using System;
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
        public RectTransform detailRoot;
        public Image detailImage;
        public Button detailDismissButton;

        private readonly List<GameObject> itemObjects = new List<GameObject>();
        private GalgameCollectionConfig config;
        private GalgameRuntimeState lastState;
        private Sprite closedPanelSprite;
        private Sprite openPanelSprite;
        private bool isOpen;

        public event Action<GalgameCollectionItem> ItemSelected;

        public void Initialize(GalgameCollectionConfig collectionConfig)
        {
            config = collectionConfig ?? new GalgameCollectionConfig();
            closedPanelSprite = GalgameCollectionUiBuilder.LoadSprite(config.closedPanelResourcePath);
            openPanelSprite = GalgameCollectionUiBuilder.LoadSprite(config.openPanelResourcePath);
            isOpen = config.startOpen;
            EnsureView();
            ApplyPanelState();
            BringToFront();
        }

        public void Refresh(GalgameRuntimeState state)
        {
            lastState = state;
            EnsureView();
            BringToFront();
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
                var item = unlockedItems[i];
                var itemObject = GalgameCollectionUiBuilder.CreateItemIcon(itemRoot, config, item, i, () => HandleItemSelected(item));
                if (itemObject != null)
                {
                    itemObjects.Add(itemObject);
                }
            }
        }

        public void ShowItemDetail(GalgameCollectionItem item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.detailResourcePath))
            {
                return;
            }

            EnsureDetailView();
            if (detailRoot == null || detailImage == null)
            {
                return;
            }

            var sprite = GalgameCollectionUiBuilder.LoadSprite(item.detailResourcePath);
            if (sprite == null)
            {
                Debug.LogWarning($"Missing collection detail sprite at Resources/{item.detailResourcePath}.");
                return;
            }

            var detailWidth = item.detailWidth > 0f ? item.detailWidth : config.detailWidth;
            var detailHeight = item.detailHeight > 0f ? item.detailHeight : config.detailHeight;
            detailImage.sprite = sprite;
            detailImage.preserveAspect = true;
            detailImage.rectTransform.sizeDelta = new Vector2(detailWidth, detailHeight);
            detailRoot.gameObject.SetActive(true);
            detailRoot.SetAsLastSibling();
        }

        public void BringToFront()
        {
            transform.SetAsLastSibling();

            if (detailRoot != null && detailRoot.gameObject.activeSelf)
            {
                detailRoot.SetAsLastSibling();
            }
        }

        private void ToggleOpen()
        {
            isOpen = !isOpen;
            ApplyPanelState();
            Refresh(lastState);
        }

        private void HandleItemSelected(GalgameCollectionItem item)
        {
            ItemSelected?.Invoke(item);
        }

        private void EnsureView()
        {
            config ??= new GalgameCollectionConfig();
            GalgameCollectionUiBuilder.EnsureView(this, config, ToggleOpen);
        }

        private void ApplyPanelState()
        {
            GalgameCollectionUiBuilder.ApplyPanelState(this, config, isOpen, closedPanelSprite, openPanelSprite);
        }

        private void EnsureDetailView()
        {
            config ??= new GalgameCollectionConfig();
            if (detailRoot != null)
            {
                return;
            }

            var parent = panelRoot != null && panelRoot.parent != null ? panelRoot.parent : transform.parent;
            if (parent == null)
            {
                parent = transform;
            }

            var rootObject = new GameObject("CollectionItemDetail", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            rootObject.transform.SetParent(parent, false);
            detailRoot = rootObject.GetComponent<RectTransform>();
            detailRoot.anchorMin = Vector2.zero;
            detailRoot.anchorMax = Vector2.one;
            detailRoot.offsetMin = Vector2.zero;
            detailRoot.offsetMax = Vector2.zero;
            detailRoot.gameObject.SetActive(false);

            var backdrop = rootObject.GetComponent<Image>();
            backdrop.color = new Color(0f, 0f, 0f, config.detailBackdropAlpha);
            backdrop.raycastTarget = true;

            detailDismissButton = rootObject.GetComponent<Button>();
            detailDismissButton.transition = Selectable.Transition.None;
            detailDismissButton.onClick.RemoveAllListeners();
            detailDismissButton.onClick.AddListener(HideItemDetail);

            var imageObject = new GameObject("DetailImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(detailRoot, false);
            detailImage = imageObject.GetComponent<Image>();
            detailImage.color = Color.white;
            detailImage.raycastTarget = false;
            detailImage.preserveAspect = true;

            var imageRect = detailImage.rectTransform;
            imageRect.anchorMin = new Vector2(0.5f, 0.5f);
            imageRect.anchorMax = new Vector2(0.5f, 0.5f);
            imageRect.pivot = new Vector2(0.5f, 0.5f);
            imageRect.anchoredPosition = Vector2.zero;
        }

        private void HideItemDetail()
        {
            if (detailRoot != null)
            {
                detailRoot.gameObject.SetActive(false);
            }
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

    }
}
