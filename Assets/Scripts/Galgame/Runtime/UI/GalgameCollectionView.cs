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
        public RectTransform confirmRoot;
        public Text confirmText;
        public Button confirmYesButton;
        public Button confirmNoButton;

        private readonly List<GameObject> itemObjects = new List<GameObject>();
        private GalgameCollectionConfig config;
        private GalgameRuntimeState lastState;
        private Sprite closedPanelSprite;
        private Sprite openPanelSprite;
        private Sprite choiceButtonSprite;
        private GalgameCollectionItem pendingConfirmItem;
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

            if (confirmRoot != null && confirmRoot.gameObject.activeSelf)
            {
                confirmRoot.SetAsLastSibling();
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
            if (item == null)
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(item.clickConfirmText))
            {
                ShowConfirm(item);
                return;
            }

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

        private void ShowConfirm(GalgameCollectionItem item)
        {
            EnsureConfirmView();
            if (confirmRoot == null || confirmText == null)
            {
                return;
            }

            pendingConfirmItem = item;
            confirmText.text = item.clickConfirmText;
            SetConfirmButtonText(confirmYesButton, item.clickConfirmYesText);
            SetConfirmButtonText(confirmNoButton, item.clickConfirmNoText);
            confirmRoot.gameObject.SetActive(true);
            BringToFront();
        }

        private void EnsureConfirmView()
        {
            if (confirmRoot != null)
            {
                return;
            }

            var parent = panelRoot != null && panelRoot.parent != null ? panelRoot.parent : transform.parent;
            if (parent == null)
            {
                parent = transform;
            }

            var rootObject = new GameObject("CollectionConfirm", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rootObject.transform.SetParent(parent, false);
            confirmRoot = rootObject.GetComponent<RectTransform>();
            confirmRoot.anchorMin = Vector2.zero;
            confirmRoot.anchorMax = Vector2.one;
            confirmRoot.offsetMin = Vector2.zero;
            confirmRoot.offsetMax = Vector2.zero;
            confirmRoot.gameObject.SetActive(false);

            var backdrop = rootObject.GetComponent<Image>();
            backdrop.color = GalgameMenuUi.Backdrop;
            backdrop.raycastTarget = true;

            var panelObject = new GameObject("ConfirmPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelObject.transform.SetParent(confirmRoot, false);
            var panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(680f, 260f);

            var panelImage = panelObject.GetComponent<Image>();
            panelImage.color = GalgameMenuUi.Paper;
            panelImage.raycastTarget = true;
            GalgameMenuUi.AddInkBorder(panelObject, GalgameMenuUi.BorderInk, 3f);

            var textObject = new GameObject("ConfirmText", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(panelRect, false);
            confirmText = textObject.GetComponent<Text>();
            confirmText.alignment = TextAnchor.MiddleCenter;
            confirmText.color = GalgameMenuUi.Ink;
            confirmText.fontSize = 30;
            confirmText.raycastTarget = false;
            GalgameFontUtility.Apply(confirmText, GalgameFontRole.Bold, 1.15f);

            var textRect = confirmText.rectTransform;
            textRect.anchorMin = new Vector2(0f, 0.42f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.offsetMin = new Vector2(32f, 0f);
            textRect.offsetMax = new Vector2(-32f, -24f);

            confirmYesButton = CreateConfirmButton(panelRect, "ConfirmYes", new Vector2(-150f, -74f), HandleConfirmYes);
            confirmNoButton = CreateConfirmButton(panelRect, "ConfirmNo", new Vector2(150f, -74f), HideConfirm);
        }

        private Button CreateConfirmButton(Transform parent, string name, Vector2 position, UnityEngine.Events.UnityAction clickAction)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);

            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(220f, 58f);

            var image = buttonObject.GetComponent<Image>();
            if (choiceButtonSprite == null)
            {
                choiceButtonSprite = GalgameCollectionUiBuilder.LoadSprite("Galgame/UI/choice_button_warm");
            }

            if (choiceButtonSprite != null)
            {
                image.sprite = choiceButtonSprite;
                image.type = Image.Type.Simple;
                image.color = Color.white;
            }
            else
            {
                image.color = GalgameMenuUi.PaperWarm;
                GalgameMenuUi.AddInkBorder(buttonObject, GalgameMenuUi.BorderInk, 2f);
            }

            image.raycastTarget = true;

            var labelObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(rect, false);
            var label = labelObject.GetComponent<Text>();
            label.alignment = TextAnchor.MiddleCenter;
            label.color = GalgameMenuUi.Ink;
            label.fontSize = 26;
            label.raycastTarget = false;
            GalgameFontUtility.Apply(label, GalgameFontRole.Bold, 1.1f);

            var labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            var button = buttonObject.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(clickAction);
            return button;
        }

        private void SetConfirmButtonText(Button button, string text)
        {
            if (button == null)
            {
                return;
            }

            var label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.text = string.IsNullOrWhiteSpace(text) ? string.Empty : text;
            }
        }

        private void HandleConfirmYes()
        {
            var item = pendingConfirmItem;
            HideConfirm();
            ItemSelected?.Invoke(item);
        }

        private void HideConfirm()
        {
            pendingConfirmItem = null;
            if (confirmRoot != null)
            {
                confirmRoot.gameObject.SetActive(false);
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
