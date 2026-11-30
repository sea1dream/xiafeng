using System;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameSessionMenu : MonoBehaviour
    {
        private GalgameController controller;
        private GalgameSaveLoadView saves;
        private GameObject overlay;
        private GameObject mainPanel;
        private GameObject settingsPanel;
        private GalgameGalleryView galleryView;
        private RectTransform safeArea;
        private Text description;
        private Text footer;
        private Button saveButton;
        private Button mapButton;
        private Button triggerButton;
        private Action openChapterJournal;
        private bool open;
        private bool closing;
        private float previousTimeScale = 1f;
        private Rect lastSafeArea;
        private int lastWidth;
        private int lastHeight;

        public bool IsOpen => open;
        public GalgameGalleryView GalleryView => galleryView;

        public void SetTriggerVisible(bool visible)
        {
            if (triggerButton != null)
            {
                triggerButton.gameObject.SetActive(visible);
            }
        }

        public static GalgameSessionMenu Create(GalgameController story, GalgameSaveLoadView saveView, GalgameSaveService service)
        {
            var go = new GameObject("JourneyMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var menu = go.AddComponent<GalgameSessionMenu>();
            menu.controller = story;
            menu.saves = saveView;
            menu.Build();
            if (saveView != null)
            {
                saveView.transform.SetParent(go.transform, false);
                var rect = (RectTransform)saveView.transform;
                GalgameMenuUi.Stretch(rect);
                if (story != null) saveView.Bind(story);
                else saveView.BindSession(GalgameSession.CaptureMap, data => GalgameSession.Load(data), service);
                saveView.Hidden += menu.Close;
            }
            return menu;
        }

        public void BindMap(Action chapterJournal)
        {
            openChapterJournal = chapterJournal;
            mapButton.GetComponentInChildren<Text>().text = "章节目录";
        }

        public void SetPuzzleMode(bool active)
        {
            if (triggerButton == null) return;
            var rect = (RectTransform)triggerButton.transform;
            rect.anchorMin = rect.anchorMax = active ? Vector2.one : new Vector2(0, 1);
            rect.anchoredPosition = active ? new Vector2(-130, -62)
                : new Vector2(110, controller == null ? -58 : -166);
        }

        private void Build()
        {
            safeArea = GalgameMenuUi.Rect("SafeArea", transform);
            GalgameMenuUi.Stretch(safeArea);
            var trigger = GalgameMenuUi.Button("JourneyMenuButton", safeArea, "手记 / 菜单",
                new Vector2(110, controller == null ? -58 : -166), new Vector2(160, 60), Open);
            triggerButton = trigger;
            var triggerRect = (RectTransform)trigger.transform;
            triggerRect.anchorMin = triggerRect.anchorMax = new Vector2(0, 1);

            var backdrop = GalgameMenuUi.Rect("MenuBackdrop", transform);
            GalgameMenuUi.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = GalgameMenuUi.Backdrop;
            overlay = backdrop.gameObject;
            mainPanel = CreateCard("JourneyMenu", backdrop);
            GalgameMenuUi.Text("Eyebrow", mainPanel.transform, "夏 风 手 记  ·  夏 风 里 的 我 们", new Vector2(0, 268), new Vector2(800, 34), 19, GalgameMenuUi.Muted);
            GalgameMenuUi.Text("Title", mainPanel.transform, "把这一刻，留在手记里", new Vector2(0, 214), new Vector2(800, 66), 40, GalgameMenuUi.Ink);
            description = GalgameMenuUi.Text("Description", mainPanel.transform, "风会等你，记忆也是。", new Vector2(0, 157), new Vector2(800, 45), 22, GalgameMenuUi.Muted);

            GalgameMenuUi.Button("Resume", mainPanel.transform, "继续探索", new Vector2(-180, 78), new Vector2(330, 64), Close);
            saveButton = GalgameMenuUi.Button("Save", mainPanel.transform, "保存进度", new Vector2(180, 78), new Vector2(330, 64), OpenSave);
            GalgameMenuUi.Button("Load", mainPanel.transform, "读取进度", new Vector2(-180, -10), new Vector2(330, 64), OpenLoad);
            mapButton = GalgameMenuUi.Button("Campus", mainPanel.transform, "校园地图", new Vector2(180, -10), new Vector2(330, 64), GoToMap);
            GalgameMenuUi.Button("Settings", mainPanel.transform, "声音设置", new Vector2(-180, -98), new Vector2(330, 64), OpenSettings);
            GalgameMenuUi.Button("TitleScreen", mainPanel.transform, "保存并返回封面", new Vector2(180, -98), new Vector2(330, 64), ReturnToTitle);
            GalgameMenuUi.SoftButton("Gallery", mainPanel.transform, "记忆画廊与双结局", new Vector2(0, -176), new Vector2(690, 54), OpenGallery);
            footer = GalgameMenuUi.Text("Footer", mainPanel.transform, "手动存档保留在五个栏位中；离开校园时会另存一份自动进度。", new Vector2(0, -248), new Vector2(760, 62), 19, GalgameMenuUi.Muted);

            settingsPanel = CreateCard("SoundSettings", backdrop);
            GalgameMenuUi.Text("Title", settingsPanel.transform, "听见夏天", new Vector2(0, 210), new Vector2(760, 70), 44, GalgameMenuUi.Ink);
            GalgameMenuUi.Text("Subtitle", settingsPanel.transform, "音乐与音效设置会保留到下一次相遇。", new Vector2(0, 150), new Vector2(760, 45), 22, GalgameMenuUi.Muted);
            CreateVolumeSlider("Music", "背景音乐", 55, () => DataManager.Instance.SoundVolume, value => DataManager.Instance.SoundVolume = value);
            CreateVolumeSlider("Effects", "环境与交互音效", -75, () => DataManager.Instance.SfxVolume, value => DataManager.Instance.SfxVolume = value);
            GalgameMenuUi.Button("Back", settingsPanel.transform, "返回手记", new Vector2(0, -230), new Vector2(330, 64), Open);
            galleryView = GalgameGalleryView.Create(backdrop, Open);
            overlay.SetActive(false);
            settingsPanel.SetActive(false);
            RefreshSafeArea();
        }

        private static GameObject CreateCard(string name, Transform parent)
        {
            var card = GalgameMenuUi.Rect(name, parent);
            card.sizeDelta = new Vector2(920, 680);
            card.gameObject.AddComponent<Image>().color = GalgameMenuUi.Paper;
            GalgameMenuUi.AddInkBorder(card.gameObject, GalgameMenuUi.BorderInk, 3f);
            var band = GalgameMenuUi.Rect("TopBand", card);
            band.anchorMin = new Vector2(0, 1);
            band.anchorMax = new Vector2(1, 1);
            band.pivot = new Vector2(0.5f, 1);
            band.anchoredPosition = Vector2.zero;
            band.sizeDelta = new Vector2(0, 18);
            band.gameObject.AddComponent<Image>().color = GalgameMenuUi.Apricot;
            var line = GalgameMenuUi.Rect("TopRule", card);
            line.anchoredPosition = new Vector2(0, 318);
            line.sizeDelta = new Vector2(840, 2);
            line.gameObject.AddComponent<Image>().color = GalgameMenuUi.Gold;
            return card.gameObject;
        }

        private void CreateVolumeSlider(string name, string label, float y, Func<float> read, Action<float> write)
        {
            GalgameMenuUi.Text(name + "Label", settingsPanel.transform, label, new Vector2(-200, y + 36), new Vector2(300, 45), 26, GalgameMenuUi.Ink, TextAnchor.MiddleLeft);
            var valueText = GalgameMenuUi.Text(name + "Value", settingsPanel.transform, "", new Vector2(315, y + 36), new Vector2(100, 45), 24, GalgameMenuUi.Ink);
            var rect = GalgameMenuUi.Rect(name + "Slider", settingsPanel.transform);
            rect.anchoredPosition = new Vector2(0, y - 10);
            rect.sizeDelta = new Vector2(680, 32);
            var track = GalgameMenuUi.Rect("Track", rect);
            GalgameMenuUi.Stretch(track);
            track.offsetMin = new Vector2(0, 12);
            track.offsetMax = new Vector2(0, -12);
            track.gameObject.AddComponent<Image>().color = new Color(0.84f, 0.74f, 0.63f);
            var handle = GalgameMenuUi.Rect("Handle", rect);
            handle.sizeDelta = new Vector2(30, 40);
            var image = handle.gameObject.AddComponent<Image>();
            image.color = GalgameMenuUi.Accent;
            GalgameMenuUi.AddInkBorder(handle.gameObject, GalgameMenuUi.Ink, 2f);
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.handleRect = handle;
            slider.targetGraphic = image;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.SetValueWithoutNotify(read());
            valueText.text = Mathf.RoundToInt(read() * 100) + "%";
            slider.onValueChanged.AddListener(value => { write(value); valueText.text = Mathf.RoundToInt(value * 100) + "%"; });
        }

        private void Pause()
        {
            if (open) return;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0;
            open = true;
            controller?.SetSessionPaused(true);
        }

        public void Open()
        {
            Pause();
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
            mainPanel.SetActive(true);
            settingsPanel.SetActive(false);
            galleryView?.Hide();
            var canSave = controller == null || controller.CanSaveGame;
            saveButton.interactable = canSave;
            mapButton.interactable = controller == null || canSave;
            description.text = controller == null ? GalgameChapterCatalog.NextChapterName(GalgameSession.Current) : "故事已暂停。回来时，从这一刻继续。";
            footer.text = canSave ? "手动存档与自动进度分别保留。地图、收藏和调查线索都会一起保存。" : "过场结束后可以保存或前往地图；现在仍可调整声音。";
        }

        public void OpenSave()
        {
            if (controller != null && !controller.CanSaveGame) return;
            Pause();
            overlay.SetActive(false);
            saves?.OpenSave();
        }

        public void OpenLoad()
        {
            Pause();
            overlay.SetActive(false);
            saves?.OpenLoad();
        }

        public void Close()
        {
            if (closing) return;
            closing = true;
            overlay.SetActive(false);
            galleryView?.Hide();
            saves?.Hide();
            if (open) Time.timeScale = previousTimeScale;
            open = false;
            controller?.SetSessionPaused(false);
            closing = false;
        }

        private void OpenSettings()
        {
            mainPanel.SetActive(false);
            galleryView?.Hide();
            settingsPanel.SetActive(true);
        }

        public void OpenGallery()
        {
            Pause();
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
            mainPanel.SetActive(false);
            settingsPanel.SetActive(false);
            galleryView?.Open(controller != null ? controller.State : null, GalgameSession.Current);
        }

        private void GoToMap()
        {
            Close();
            if (controller != null) controller.OpenCampusMap();
            else openChapterJournal?.Invoke();
        }

        private void ReturnToTitle()
        {
            var snapshot = controller == null ? GalgameSession.CaptureMap()
                : controller.CanSaveGame ? controller.CaptureSaveData() : GalgameSession.Clone(GalgameSession.Current);
            if (!GalgameSaveService.SaveAutosave(snapshot))
            {
                footer.text = "自动保存没有完成，请检查存储空间。进度仍保留在当前画面。";
                return;
            }
            Close();
            GalgameSession.ReturnToTitle(snapshot);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandleEscapePressed();
            }
            if (Screen.safeArea != lastSafeArea || Screen.width != lastWidth || Screen.height != lastHeight) RefreshSafeArea();
        }

        public void HandleEscapePressed()
        {
            if (controller != null && (controller.IsUiHidden || controller.IsBacklogOpen || controller.ConsumedEscapeThisFrame))
            {
                return;
            }

            if (!open)
            {
                Open();
                return;
            }

            if (galleryView != null && galleryView.TryCloseLightbox())
            {
                return;
            }

            if (galleryView != null && galleryView.IsOpen)
            {
                Open();
                return;
            }

            if (settingsPanel != null && settingsPanel.activeSelf)
            {
                Open();
                return;
            }

            Close();
        }

        private void RefreshSafeArea()
        {
            lastSafeArea = Screen.safeArea;
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            if (safeArea == null || lastWidth == 0 || lastHeight == 0) return;
            safeArea.anchorMin = new Vector2(lastSafeArea.xMin / lastWidth, lastSafeArea.yMin / lastHeight);
            safeArea.anchorMax = new Vector2(lastSafeArea.xMax / lastWidth, lastSafeArea.yMax / lastHeight);
        }

        private void OnDestroy()
        {
            if (saves != null) saves.Hidden -= Close;
            if (open) Time.timeScale = previousTimeScale;
        }
    }

    public static class GalgameMenuUi
    {
        // Warm hand-drawn stationery palette unified with the original campus art (游戏界面（日）, save_screen, memory_popup).
        public static readonly Color Paper = new Color(0.988f, 0.957f, 0.898f);
        public static readonly Color PaperWarm = new Color(0.961f, 0.898f, 0.808f);
        public static readonly Color Apricot = new Color(0.945f, 0.769f, 0.678f);
        public static readonly Color Ink = new Color(0.286f, 0.196f, 0.145f);
        public static readonly Color BorderInk = new Color(0.365f, 0.251f, 0.184f, 0.92f);
        public static readonly Color Muted = new Color(0.494f, 0.376f, 0.302f);
        public static readonly Color Gold = new Color(0.804f, 0.569f, 0.322f);
        public static readonly Color Accent = new Color(0.788f, 0.467f, 0.365f);
        public static readonly Color Backdrop = new Color(0.145f, 0.106f, 0.082f, 0.74f);

        public static void AddInkBorder(GameObject target, Color color, float thickness = 2f)
        {
            if (target == null) return;
            var outline = target.GetComponent<Outline>() ?? target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(thickness, -thickness);
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            return rect;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public static Text Text(string name, Transform parent, string value, Vector2 position, Vector2 size, int fontSize, Color color, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var rect = Rect(name, parent);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = rect.gameObject.AddComponent<Text>();
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            GalgameFontUtility.Apply(text, GalgameFontRole.Regular);
            return text;
        }

        public static Button Button(string name, Transform parent, string label, Vector2 position, Vector2 size, Action action)
        {
            var rect = Rect(name, parent);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Ink;
            AddInkBorder(rect.gameObject, new Color(0.22f, 0.14f, 0.10f, 0.85f), 2f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.16f, 1.08f, 1.00f);
            colors.pressedColor = new Color(0.84f, 0.76f, 0.68f);
            colors.disabledColor = new Color(0.68f, 0.63f, 0.58f, 0.52f);
            button.colors = colors;
            button.onClick.AddListener(() => action?.Invoke());
            Text("Label", rect, label, Vector2.zero, size - new Vector2(20, 6), 25, Paper);
            return button;
        }

        public static Button SoftButton(string name, Transform parent, string label, Vector2 position, Vector2 size, Action action)
        {
            var button = Button(name, parent, label, position, size, action);
            button.image.color = PaperWarm;
            AddInkBorder(button.gameObject, BorderInk, 2f);
            var labelText = button.GetComponentInChildren<Text>();
            if (labelText != null) labelText.color = Ink;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.03f, 0.99f, 0.93f);
            colors.pressedColor = new Color(0.90f, 0.82f, 0.72f);
            colors.disabledColor = new Color(0.86f, 0.82f, 0.77f, 0.55f);
            button.colors = colors;
            return button;
        }
    }
}
