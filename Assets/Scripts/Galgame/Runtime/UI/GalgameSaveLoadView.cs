using System;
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
        private Func<GalgameSaveData> capture;
        private Action<GalgameSaveData> restore;
        private GalgameSaveService service;
        private RectTransform journalPanel;
        public event Action Hidden;

        public void Bind(GalgameController boundController)
        {
            controller = boundController;
            capture = controller != null ? controller.CaptureSaveData : (Func<GalgameSaveData>)null;
            restore = controller != null ? controller.ApplySaveData : (Action<GalgameSaveData>)null;
            service = controller != null ? controller.saveService : null;
            InitializeView();
        }

        public void BindSession(Func<GalgameSaveData> captureSnapshot, Action<GalgameSaveData> restoreSnapshot, GalgameSaveService saveService)
        {
            controller = null;
            capture = captureSnapshot;
            restore = restoreSnapshot;
            service = saveService;
            InitializeView();
        }

        private void InitializeView()
        {
            if (root == null)
            {
                root = gameObject;
            }

            LoadBackground();
            BindButtons();
            EnsureSlotVisuals();
            EnsureJournalLayout();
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
            var wasVisible = root != null && root.activeSelf;
            if (root != null)
            {
                root.SetActive(false);
            }
            if (wasVisible) Hidden?.Invoke();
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
                    image.color = GalgameMenuUi.PaperWarm;
                    GalgameMenuUi.AddInkBorder(button.gameObject, GalgameMenuUi.BorderInk, 2f);
                }

                if (slotThumbnailImages[i] == null)
                {
                    slotThumbnailImages[i] = FindOrCreateThumbnail(button.transform);
                }
                PositionThumbnail(slotThumbnailImages[i].rectTransform);
                slotThumbnailImages[i].preserveAspect = true;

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

        private void EnsureJournalLayout()
        {
            if (backgroundImage != null)
            {
                backgroundImage.sprite = null;
                backgroundImage.color = new Color(0.145f, 0.106f, 0.082f, 0.88f);
            }
            if (journalPanel == null)
            {
                journalPanel = GalgameMenuUi.Rect("SaveJournal", transform);
                journalPanel.sizeDelta = new Vector2(1480, 880);
                journalPanel.gameObject.AddComponent<Image>().color = GalgameMenuUi.Paper;
                GalgameMenuUi.AddInkBorder(journalPanel.gameObject, GalgameMenuUi.BorderInk, 3f);
                var band = GalgameMenuUi.Rect("TopBand", journalPanel);
                band.anchorMin = new Vector2(0, 1);
                band.anchorMax = new Vector2(1, 1);
                band.pivot = new Vector2(0.5f, 1);
                band.anchoredPosition = Vector2.zero;
                band.sizeDelta = new Vector2(0, 20);
                band.gameObject.AddComponent<Image>().color = GalgameMenuUi.Apricot;
                GalgameMenuUi.Text("JournalNote", journalPanel,
                    "风会翻过书页，\n手记会替你留住这一刻。\n\n五个手动栏位分别保留，\n自动进度另存一份。",
                    new Vector2(470, -210), new Vector2(380, 230), 25, GalgameMenuUi.Muted);
            }
            if (titleText != null)
            {
                titleText.gameObject.SetActive(true);
                GalgameFontUtility.Apply(titleText, GalgameFontRole.Regular);
                Place(titleText.rectTransform, journalPanel, new Vector2(-180, 350), new Vector2(1000, 65));
                titleText.fontSize = 42;
                titleText.color = GalgameMenuUi.Ink;
                titleText.alignment = TextAnchor.MiddleLeft;
            }
            if (hintText != null)
            {
                hintText.gameObject.SetActive(true);
                GalgameFontUtility.Apply(hintText, GalgameFontRole.Regular);
                Place(hintText.rectTransform, journalPanel, new Vector2(-180, 289), new Vector2(1000, 55));
                hintText.fontSize = 24;
                hintText.color = GalgameMenuUi.Muted;
                hintText.alignment = TextAnchor.MiddleLeft;
            }
            if (closeButton != null)
            {
                Place((RectTransform)closeButton.transform, journalPanel, new Vector2(580, 345), new Vector2(180, 64));
                closeButton.GetComponent<Image>().color = GalgameMenuUi.Ink;
                var label = closeButton.GetComponentInChildren<Text>();
                if (label != null) { label.fontSize = 25; label.color = GalgameMenuUi.Paper; label.text = "返回"; }
            }
            if (slotButtons == null) return;
            for (var i = 0; i < slotButtons.Length; i++)
            {
                var button = slotButtons[i];
                if (button == null) continue;
                Place((RectTransform)button.transform, journalPanel,
                    new Vector2((i % 3 - 1) * 470, 100 - (i / 3) * 310), new Vector2(430, 280));
                var colors = button.colors;
                colors.highlightedColor = new Color(1f, 1f, 0.92f);
                colors.pressedColor = new Color(0.83f, 0.88f, 0.79f);
                colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.65f);
                button.colors = colors;
            }
        }

        private static void Place(RectTransform rect, Transform parent, Vector2 position, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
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
            rect.anchorMin = new Vector2(0f, 0.42f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(14f, 0f);
            rect.offsetMax = new Vector2(-14f, -14f);
        }

        private static void PositionSlotText(Text text)
        {
            text.fontSize = 22;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = GalgameMenuUi.Ink;
            text.rectTransform.anchorMin = new Vector2(0f, 0f);
            text.rectTransform.anchorMax = new Vector2(1f, 0.42f);
            text.rectTransform.offsetMin = new Vector2(8f, 2f);
            text.rectTransform.offsetMax = new Vector2(-8f, -6f);
        }

        public void RefreshSlots()
        {
            if (slotButtons == null)
            {
                return;
            }

            for (var i = 0; i < slotButtons.Length; i++)
            {
                GalgameSaveData data = null;
                var hasSave = service != null && service.TryLoad(i, out data);
                if (slotButtons[i] != null)
                {
                    slotButtons[i].interactable = saveMode || hasSave;
                }

                var thumbnailPath = hasSave ? GalgameSaveDataFactory.ResolveThumbnailResourcePath(data) : string.Empty;
                SetSlotThumbnail(i, string.IsNullOrEmpty(thumbnailPath) ? null : Resources.Load<Sprite>(thumbnailPath));

                if (slotTexts == null || i >= slotTexts.Length || slotTexts[i] == null)
                {
                    continue;
                }

                var location = hasSave ? (data.sceneName == GalgameSession.MapScene ? "校园手记" : "剧情进度") : "空白书页";
                var title = $"存档 {i + 1} · {location}";
                var state = hasSave ? data.savedAt : "尚未记录这一刻";
                var action = saveMode ? (hasSave ? "点击覆盖" : "点击保存") : (hasSave ? "点击读取" : "不可读取");
                slotTexts[i].text = $"{title}\n{state}\n{action}";
            }
        }

        private void HandleSlotClicked(int slot)
        {
            if (service == null)
            {
                return;
            }

            if (saveMode)
            {
                var data = capture?.Invoke();
                var saved = data != null && service.Save(slot, data);
                RefreshSlots();
                if (hintText != null) hintText.text = saved ? $"已保存到栏位 {slot + 1}，可以安心离开。" : "保存没有完成，请检查剩余空间后重试。";
                return;
            }

            if (!service.TryLoad(slot, out var loaded) || restore == null)
            {
                RefreshSlots();
                return;
            }

            Hide();
            restore(loaded);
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
