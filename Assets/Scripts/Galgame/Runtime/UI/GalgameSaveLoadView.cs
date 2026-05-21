using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameSaveLoadView : MonoBehaviour
    {
        public GameObject root;
        public Image backgroundImage;
        public Text titleText;
        public Text hintText;
        public Button closeButton;
        public Button[] slotButtons;
        public Image[] slotThumbnailImages;
        public Text[] slotTexts;
        public string backgroundResourcePath = "Galgame/UI/save_screen";

        private GalgameController controller;
        private bool saveMode;

        public void Bind(GalgameController boundController)
        {
            controller = boundController;
            if (root == null)
            {
                root = gameObject;
            }

            LoadBackground();
            BindButtons();
            EnsureSlotVisuals();
            Hide();
        }

        public void OpenSave()
        {
            saveMode = true;
            Show("保存进度", "选择一个栏位写入当前剧情进度");
        }

        public void OpenLoad()
        {
            saveMode = false;
            Show("读取进度", "选择已有栏位继续剧情");
        }

        public void Hide()
        {
            if (root != null)
            {
                root.SetActive(false);
            }
        }

        private void Show(string title, string hint)
        {
            if (root == null)
            {
                root = gameObject;
            }

            root.SetActive(true);
            transform.SetAsLastSibling();

            if (titleText != null)
            {
                titleText.text = title;
            }

            if (hintText != null)
            {
                hintText.text = hint;
            }

            RefreshSlots();
        }

        private void LoadBackground()
        {
            if (backgroundImage == null || backgroundImage.sprite != null || string.IsNullOrWhiteSpace(backgroundResourcePath))
            {
                return;
            }

            backgroundImage.sprite = Resources.Load<Sprite>(backgroundResourcePath);
        }

        private void BindButtons()
        {
            EnsureSlotButtonReferences();
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Hide);
            }

            if (slotButtons == null)
            {
                return;
            }

            for (var i = 0; i < slotButtons.Length; i++)
            {
                var slot = i;
                var button = slotButtons[i];
                if (button == null)
                {
                    continue;
                }

                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => HandleSlotClicked(slot));
            }
        }

        private void EnsureSlotButtonReferences()
        {
            if (slotButtons != null && slotButtons.Length > 0)
            {
                return;
            }

            var buttons = GetComponentsInChildren<Button>(true);
            var slots = new List<Button>();
            foreach (var button in buttons)
            {
                if (button == null || button == closeButton)
                {
                    continue;
                }

                if (button.name.StartsWith("SaveSlot"))
                {
                    slots.Add(button);
                }
            }

            slotButtons = slots.ToArray();
        }

        private void EnsureSlotVisuals()
        {
            if (slotButtons == null)
            {
                return;
            }

            if (slotThumbnailImages == null || slotThumbnailImages.Length != slotButtons.Length)
            {
                slotThumbnailImages = new Image[slotButtons.Length];
            }

            if (slotTexts == null || slotTexts.Length != slotButtons.Length)
            {
                slotTexts = new Text[slotButtons.Length];
            }

            for (var i = 0; i < slotButtons.Length; i++)
            {
                var button = slotButtons[i];
                if (button == null)
                {
                    continue;
                }

                var image = button.GetComponent<Image>();
                if (image != null)
                {
                    image.color = new Color(1f, 0.92f, 0.78f, 0.08f);
                }

                if (slotThumbnailImages[i] == null)
                {
                    slotThumbnailImages[i] = FindOrCreateThumbnail(button.transform);
                }

                if (slotTexts[i] == null)
                {
                    slotTexts[i] = button.GetComponentInChildren<Text>();
                }

                if (slotTexts[i] != null)
                {
                    PositionSlotText(slotTexts[i]);
                }
            }
        }

        private static Image FindOrCreateThumbnail(Transform parent)
        {
            var existing = parent.Find("Thumbnail");
            Image thumbnail;
            if (existing != null && existing.TryGetComponent(out thumbnail))
            {
                PositionThumbnail(thumbnail.rectTransform);
                thumbnail.color = new Color(1f, 0.96f, 0.86f, 0.16f);
                thumbnail.preserveAspect = true;
                thumbnail.raycastTarget = false;
                return thumbnail;
            }

            var thumbnailObject = new GameObject("Thumbnail", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            thumbnailObject.transform.SetParent(parent, false);
            thumbnail = thumbnailObject.GetComponent<Image>();
            PositionThumbnail(thumbnail.rectTransform);
            thumbnail.color = new Color(1f, 0.96f, 0.86f, 0.16f);
            thumbnail.preserveAspect = true;
            thumbnail.raycastTarget = false;
            return thumbnail;
        }

        private static void PositionThumbnail(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0f, 0.34f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(10f, 6f);
            rect.offsetMax = new Vector2(-10f, -8f);
        }

        private static void PositionSlotText(Text text)
        {
            text.fontSize = 14;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.36f, 0.2f, 0.14f, 1f);
            text.rectTransform.anchorMin = new Vector2(0f, 0f);
            text.rectTransform.anchorMax = new Vector2(1f, 0.34f);
            text.rectTransform.offsetMin = new Vector2(8f, 2f);
            text.rectTransform.offsetMax = new Vector2(-8f, -10f);
        }

        public void RefreshSlots()
        {
            if (slotButtons == null)
            {
                return;
            }

            for (var i = 0; i < slotButtons.Length; i++)
            {
                var hasSave = controller != null && controller.HasSaveSlot(i);
                if (slotButtons[i] != null)
                {
                    slotButtons[i].interactable = saveMode || hasSave;
                }

                SetSlotThumbnail(i, hasSave && controller != null ? controller.LoadSaveSlotThumbnail(i) : null);

                if (slotTexts == null || i >= slotTexts.Length || slotTexts[i] == null)
                {
                    continue;
                }

                var title = $"存档 {i + 1}";
                var state = hasSave && controller != null ? controller.GetSaveSlotSummary(i) : "空存档";
                var action = saveMode ? (hasSave ? "点击覆盖" : "点击保存") : (hasSave ? "点击读取" : "不可读取");
                slotTexts[i].text = $"{title}\n{state}\n{action}";
            }
        }

        private void HandleSlotClicked(int slot)
        {
            if (controller == null)
            {
                return;
            }

            if (saveMode)
            {
                controller.SaveToSlot(slot);
                return;
            }

            if (!controller.HasSaveSlot(slot))
            {
                RefreshSlots();
                return;
            }

            Hide();
            controller.LoadFromSlot(slot);
        }

        private void SetSlotThumbnail(int slot, Sprite sprite)
        {
            if (slotThumbnailImages == null || slot >= slotThumbnailImages.Length || slotThumbnailImages[slot] == null)
            {
                return;
            }

            if (sprite == null)
            {
                slotThumbnailImages[slot].sprite = null;
                slotThumbnailImages[slot].color = new Color(1f, 0.96f, 0.86f, 0.16f);
                return;
            }

            slotThumbnailImages[slot].sprite = sprite;
            slotThumbnailImages[slot].color = Color.white;
            slotThumbnailImages[slot].preserveAspect = true;
        }
    }
}
