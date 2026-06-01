using GalgameFramework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace UI
{
    public class CoverController : MonoBehaviour
    {
        [SerializeField] private string startSceneName = "XiafengDirectorCut";
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject loadHintPanel;
        [SerializeField] private GalgameSaveLoadView loadPanelPrefab;

        private Canvas canvas;
        private Slider soundVolumeSlider;
        private Slider sfxVolumeSlider;
        private Text soundVolumeValueText;
        private Text sfxVolumeValueText;
        private DataManager dataManager;
        private GalgameSaveLoadView coverLoadView;
        private GalgameSaveService coverSaveService;

        private readonly Color panelColor = new Color(0.13f, 0.10f, 0.09f, 0.94f);
        private readonly Color borderColor = new Color(0.78f, 0.58f, 0.40f, 0.95f);
        private readonly Color textColor = new Color(1f, 0.92f, 0.82f, 1f);
        private readonly Color secondaryTextColor = new Color(0.82f, 0.70f, 0.58f, 1f);

        private void Awake()
        {
            dataManager = DataManager.Instance;
            canvas = FindObjectOfType<Canvas>();
            EnsureSettingsPanel();
            RefreshSettingsUi();
        }

        public void StartGame()
        {
            SceneManager.LoadScene(startSceneName);
        }

        public void OpenMainMenu()
        {
            CloseSettings();
            CloseLoadPanel();
        }

        public void OpenLoadPanel()
        {
            EnsureCoverLoadView();
            if (coverLoadView != null)
            {
                coverLoadView.OpenLoad();
                RefreshCoverLoadSlots();
                return;
            }

            if (loadHintPanel != null) loadHintPanel.SetActive(true);
        }

        public void CloseLoadPanel()
        {
            if (coverLoadView != null)
            {
                coverLoadView.Hide();
            }

            if (loadHintPanel != null) loadHintPanel.SetActive(false);
        }

        public void ShowLoadPanel()
        {
            OpenLoadPanel();
        }

        public void LoadSaveSlotNumber(int slotNumber)
        {
            LoadSaveSlot(slotNumber - 1);
        }

        public void LoadSaveSlot1()
        {
            LoadSaveSlot(0);
        }

        public void LoadSaveSlot2()
        {
            LoadSaveSlot(1);
        }

        public void LoadSaveSlot3()
        {
            LoadSaveSlot(2);
        }

        public void LoadSaveSlot4()
        {
            LoadSaveSlot(3);
        }

        public void LoadSaveSlot5()
        {
            LoadSaveSlot(4);
        }

        public void LoadSaveSlot(int slot)
        {
            var safeSlot = Mathf.Max(0, slot);
            var saveReader = EnsureCoverSaveService();
            if (saveReader == null || !saveReader.HasSave(safeSlot))
            {
                RefreshCoverLoadSlots();
                return;
            }

            if (string.IsNullOrWhiteSpace(startSceneName))
            {
                Debug.LogWarning("CoverController cannot load a save because startSceneName is empty.");
                return;
            }

            GalgamePendingLoadRequest.RequestLoadSlot(safeSlot);
            SceneManager.LoadScene(startSceneName);
        }

        public void OpenSettings()
        {
            EnsureSettingsPanel();
            RefreshSettingsUi();
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void CloseSettings()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        private void OnSoundVolumeChanged(float value)
        {
            GetDataManager().SoundVolume = value;
            RefreshVolumeLabel(soundVolumeValueText, value);
        }

        private void OnSfxVolumeChanged(float value)
        {
            GetDataManager().SfxVolume = value;
            RefreshVolumeLabel(sfxVolumeValueText, value);
        }

        private void RefreshSettingsUi()
        {
            var manager = GetDataManager();
            if (soundVolumeSlider != null)
            {
                soundVolumeSlider.SetValueWithoutNotify(manager.SoundVolume);
                RefreshVolumeLabel(soundVolumeValueText, manager.SoundVolume);
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.SetValueWithoutNotify(manager.SfxVolume);
                RefreshVolumeLabel(sfxVolumeValueText, manager.SfxVolume);
            }
        }

        private DataManager GetDataManager()
        {
            if (dataManager == null)
            {
                dataManager = DataManager.Instance;
            }

            return dataManager;
        }

        private void EnsureCoverLoadView()
        {
            if (coverLoadView != null)
            {
                BindCoverLoadSlots();
                return;
            }

            coverLoadView = FindObjectOfType<GalgameSaveLoadView>(true);
            if (coverLoadView == null)
            {
                coverLoadView = CreateCoverLoadViewFromPrefab();
            }

            if (coverLoadView == null)
            {
                coverLoadView = GalgameRuntimeUiFactory.EnsureSaveLoadView(null, null);
            }

            if (coverLoadView == null)
            {
                return;
            }

            coverLoadView.Bind(null);
            BindCoverLoadSlots();
        }

        private GalgameSaveLoadView CreateCoverLoadViewFromPrefab()
        {
            if (loadPanelPrefab == null)
            {
                return null;
            }

            if (canvas == null)
            {
                canvas = FindObjectOfType<Canvas>();
            }

            if (canvas == null)
            {
                Debug.LogWarning("CoverController cannot create load UI without a Canvas.");
                return null;
            }

            var view = Instantiate(loadPanelPrefab, canvas.transform, false);
            view.name = loadPanelPrefab.name;
            return view;
        }

        private void BindCoverLoadSlots()
        {
            if (coverLoadView == null || coverLoadView.slotButtons == null)
            {
                return;
            }

            for (var i = 0; i < coverLoadView.slotButtons.Length; i++)
            {
                var slot = i;
                var button = coverLoadView.slotButtons[i];
                if (button == null)
                {
                    continue;
                }

                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => LoadSaveSlot(slot));
            }
        }

        private void RefreshCoverLoadSlots()
        {
            if (coverLoadView == null || coverLoadView.slotButtons == null)
            {
                return;
            }

            var saveReader = EnsureCoverSaveService();
            for (var i = 0; i < coverLoadView.slotButtons.Length; i++)
            {
                var hasSave = saveReader != null && saveReader.HasSave(i);
                var button = coverLoadView.slotButtons[i];
                if (button != null)
                {
                    button.interactable = hasSave;
                }

                if (coverLoadView.slotTexts != null && i < coverLoadView.slotTexts.Length && coverLoadView.slotTexts[i] != null)
                {
                    var state = GetCoverSaveSlotSummary(saveReader, i);
                    var action = hasSave ? "点击读取" : "不可读取";
                    coverLoadView.slotTexts[i].text = $"存档 {i + 1}\n{state}\n{action}";
                }

                if (coverLoadView.slotThumbnailImages != null && i < coverLoadView.slotThumbnailImages.Length && coverLoadView.slotThumbnailImages[i] != null)
                {
                    ApplyCoverSaveThumbnail(coverLoadView.slotThumbnailImages[i], LoadCoverSaveSlotThumbnail(saveReader, i));
                }
            }
        }

        private GalgameSaveService EnsureCoverSaveService()
        {
            if (coverSaveService == null)
            {
                coverSaveService = GetComponent<GalgameSaveService>();
            }

            if (coverSaveService == null)
            {
                coverSaveService = gameObject.AddComponent<GalgameSaveService>();
            }

            return coverSaveService;
        }

        private static string GetCoverSaveSlotSummary(GalgameSaveService saveReader, int slot)
        {
            if (saveReader == null || !saveReader.HasSave(slot) || !saveReader.TryLoad(slot, out var data))
            {
                return "空存档";
            }

            return string.IsNullOrWhiteSpace(data.savedAt) ? "已有存档" : data.savedAt;
        }

        private static Sprite LoadCoverSaveSlotThumbnail(GalgameSaveService saveReader, int slot)
        {
            if (saveReader == null || !saveReader.HasSave(slot) || !saveReader.TryLoad(slot, out var data))
            {
                return null;
            }

            var path = GalgameSaveDataFactory.ResolveThumbnailResourcePath(data);
            return string.IsNullOrWhiteSpace(path) ? null : Resources.Load<Sprite>(path);
        }

        private static void ApplyCoverSaveThumbnail(Image thumbnail, Sprite sprite)
        {
            if (thumbnail == null)
            {
                return;
            }

            thumbnail.sprite = sprite;
            thumbnail.color = sprite == null ? new Color(1f, 0.96f, 0.86f, 0.16f) : Color.white;
            thumbnail.preserveAspect = true;
        }

        private void EnsureSettingsPanel()
        {
            if (settingsPanel != null)
            {
                return;
            }

            if (canvas == null)
            {
                canvas = FindObjectOfType<Canvas>();
            }

            if (canvas == null)
            {
                Debug.LogWarning("CoverController cannot create settings UI without a Canvas.");
                return;
            }

            var root = CreateUiObject("SettingsPanel", canvas.transform);
            settingsPanel = root;
            Stretch(root.GetComponent<RectTransform>());

            var backdrop = root.AddComponent<Image>();
            backdrop.color = new Color(0f, 0f, 0f, 0.48f);
            backdrop.raycastTarget = true;

            var closeBackdropButton = root.AddComponent<Button>();
            closeBackdropButton.transition = Selectable.Transition.None;
            closeBackdropButton.targetGraphic = backdrop;
            closeBackdropButton.onClick.AddListener(CloseSettings);

            var panel = CreateUiObject("SettingsCard", root.transform);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(760f, 520f);
            panelRect.anchoredPosition = Vector2.zero;

            var panelImage = panel.AddComponent<Image>();
            panelImage.color = panelColor;
            panelImage.raycastTarget = true;

            var outline = panel.AddComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(2f, -2f);

            var blocker = panel.AddComponent<Button>();
            blocker.transition = Selectable.Transition.None;
            blocker.targetGraphic = panelImage;

            CreateText("Title", panel.transform, "游戏设置", 42, FontStyle.Bold, TextAnchor.MiddleCenter, GalgameFontRole.Heavy, textColor,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(0f, 72f));

            CreateText("Subtitle", panel.transform, "调整后会自动保存，并在剧情场景中生效", 22, FontStyle.Normal, TextAnchor.MiddleCenter, GalgameFontRole.Regular, secondaryTextColor,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(0f, 42f));

            soundVolumeSlider = CreateVolumeRow(panel.transform, "SoundVolume", "声音音量", new Vector2(0f, 28f), out soundVolumeValueText);
            sfxVolumeSlider = CreateVolumeRow(panel.transform, "SfxVolume", "音效音量", new Vector2(0f, -96f), out sfxVolumeValueText);

            soundVolumeSlider.onValueChanged.AddListener(OnSoundVolumeChanged);
            sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);

            var closeButton = CreateButton("CloseButton", panel.transform, "关闭");
            var closeRect = closeButton.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(0.5f, 0f);
            closeRect.anchorMax = new Vector2(0.5f, 0f);
            closeRect.pivot = new Vector2(0.5f, 0f);
            closeRect.anchoredPosition = new Vector2(0f, 42f);
            closeRect.sizeDelta = new Vector2(220f, 62f);
            closeButton.onClick.AddListener(CloseSettings);

            settingsPanel.SetActive(false);
        }

        private Slider CreateVolumeRow(Transform parent, string name, string label, Vector2 center, out Text valueText)
        {
            var row = CreateUiObject(name, parent);
            var rowRect = row.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0.5f, 0.5f);
            rowRect.anchorMax = new Vector2(0.5f, 0.5f);
            rowRect.pivot = new Vector2(0.5f, 0.5f);
            rowRect.anchoredPosition = center;
            rowRect.sizeDelta = new Vector2(600f, 92f);

            CreateText($"{name}Label", row.transform, label, 28, FontStyle.Bold, TextAnchor.MiddleLeft, GalgameFontRole.Bold, textColor,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(150f, 54f));

            valueText = CreateText($"{name}Value", row.transform, "80%", 24, FontStyle.Normal, TextAnchor.MiddleRight, GalgameFontRole.Regular, secondaryTextColor,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0f), new Vector2(76f, 48f));

            var sliderObject = CreateUiObject($"{name}Slider", row.transform);
            var sliderRect = sliderObject.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0f, 0.5f);
            sliderRect.anchorMax = new Vector2(1f, 0.5f);
            sliderRect.pivot = new Vector2(0.5f, 0.5f);
            sliderRect.offsetMin = new Vector2(168f, -13f);
            sliderRect.offsetMax = new Vector2(-94f, 13f);

            var slider = sliderObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;

            var background = CreateUiObject("Background", sliderObject.transform);
            Stretch(background.GetComponent<RectTransform>());
            var backgroundImage = background.AddComponent<Image>();
            backgroundImage.color = new Color(0.36f, 0.28f, 0.24f, 1f);
            backgroundImage.raycastTarget = true;

            var fillArea = CreateUiObject("Fill Area", sliderObject.transform);
            var fillAreaRect = fillArea.GetComponent<RectTransform>();
            Stretch(fillAreaRect);
            fillAreaRect.offsetMin = new Vector2(0f, 0f);
            fillAreaRect.offsetMax = new Vector2(0f, 0f);

            var fill = CreateUiObject("Fill", fillArea.transform);
            Stretch(fill.GetComponent<RectTransform>());
            var fillImage = fill.AddComponent<Image>();
            fillImage.color = borderColor;
            fillImage.raycastTarget = false;

            var handleArea = CreateUiObject("Handle Slide Area", sliderObject.transform);
            var handleAreaRect = handleArea.GetComponent<RectTransform>();
            Stretch(handleAreaRect);
            handleAreaRect.offsetMin = new Vector2(-12f, -11f);
            handleAreaRect.offsetMax = new Vector2(12f, 11f);

            var handle = CreateUiObject("Handle", handleArea.transform);
            var handleRect = handle.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0f, 0.5f);
            handleRect.anchorMax = new Vector2(0f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(34f, 34f);
            var handleImage = handle.AddComponent<Image>();
            handleImage.color = new Color(1f, 0.90f, 0.76f, 1f);

            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;
            return slider;
        }

        private Button CreateButton(string name, Transform parent, string label)
        {
            var buttonObject = CreateUiObject(name, parent);
            var image = buttonObject.AddComponent<Image>();
            image.color = new Color(0.62f, 0.39f, 0.28f, 0.96f);

            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;

            var colors = button.colors;
            colors.normalColor = image.color;
            colors.highlightedColor = new Color(0.75f, 0.50f, 0.35f, 1f);
            colors.pressedColor = new Color(0.45f, 0.26f, 0.18f, 1f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;

            CreateText($"{name}Text", buttonObject.transform, label, 26, FontStyle.Bold, TextAnchor.MiddleCenter, GalgameFontRole.Bold, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return button;
        }

        private Text CreateText(
            string name,
            Transform parent,
            string text,
            int fontSize,
            FontStyle fontStyle,
            TextAnchor alignment,
            GalgameFontRole fontRole,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 sizeDelta)
        {
            var textObject = CreateUiObject(name, parent);
            var rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;

            var label = textObject.AddComponent<Text>();
            label.text = text;
            label.fontSize = fontSize;
            label.fontStyle = fontStyle;
            label.alignment = alignment;
            label.color = color;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            GalgameFontUtility.Apply(label, fontRole, 1.1f);
            return label;
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            gameObject.transform.SetParent(parent, false);
            return gameObject;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void RefreshVolumeLabel(Text label, float value)
        {
            if (label != null)
            {
                label.text = $"{Mathf.RoundToInt(Mathf.Clamp01(value) * 100f)}%";
            }
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
