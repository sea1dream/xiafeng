using System;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameDialogueView : MonoBehaviour
    {
        public string dialogueUiConfigResourcePath = "Galgame/Config/DialogueUiConfig";
        public Text speakerText;
        public Text bodyText;
        public Image speakerNamePlateImage;
        public RectTransform speakerPortraitRoot;
        public Image speakerPortraitImage;
        public Button advanceButton;
        public RectTransform actionButtonRoot;
        public Button speedButton;
        public Button autoButton;
        public Button backlogButton;
        public Button saveButton;
        public Button loadButton;
        public Button skipButton;
        public Button hideUiButton;
        public Text speedButtonText;
        public Text autoButtonText;
        public Text backlogButtonText;
        public Text saveButtonText;
        public Text loadButtonText;
        public Text skipButtonText;
        public Text hideUiButtonText;

        private Image dialoguePanelImage;
        private CanvasGroup visibilityGroup;
        private Sprite dialogueFrameSprite;
        private Sprite namePlateSprite;
        private string currentSpeakerName;
        private GalgameDialogueUiConfig uiConfig;
        private readonly GalgameTextTypewriter typewriter = new GalgameTextTypewriter();

        public event Action AdvanceRequested;
        public event Action SpeedRequested;
        public event Action AutoRequested;
        public event Action BacklogRequested;
        public event Action SaveRequested;
        public event Action LoadRequested;
        public event Action SkipRequested;
        public event Action HideUiRequested;
        public bool IsTyping => typewriter.IsTyping;

        public void Initialize(GalgameDialogueUiConfig config)
        {
            uiConfig = config ?? GalgameDialogueUiConfig.CreateDefault();
            dialogueFrameSprite = null;
            namePlateSprite = null;
            EnsureVisualSetup();
        }

        private void Awake()
        {
            EnsureVisualSetup();
            BindButton();
        }

        private void OnEnable()
        {
            EnsureVisualSetup();
            BindButton();
        }

        public void ShowLine(string speaker, string text, float lettersPerSecond)
        {
            EnsureVisualSetup();
            gameObject.SetActive(true);
            SetUiHidden(false);
            currentSpeakerName = NormalizeSpeakerName(speaker);
            ApplySpeakerNameState();
            typewriter.Start(this, bodyText, text, lettersPerSecond);
        }

        public void CompleteTyping()
        {
            ApplyFonts();
            typewriter.Complete(this, bodyText);
        }

        public void Hide()
        {
            typewriter.Stop(this);
            gameObject.SetActive(false);
        }

        public void SetUiHidden(bool hidden)
        {
            // Keep the typewriter's coroutine owner alive while viewing the artwork.
            if (visibilityGroup == null)
                visibilityGroup = GetComponent<CanvasGroup>();
            if (visibilityGroup == null)
                visibilityGroup = gameObject.AddComponent<CanvasGroup>();
            visibilityGroup.alpha = hidden ? 0f : 1f;
            visibilityGroup.interactable = !hidden;
            visibilityGroup.blocksRaycasts = !hidden;
        }

        public void SetAdvanceInteractable(bool interactable)
        {
            if (advanceButton != null)
            {
                advanceButton.interactable = interactable;
            }
        }

        public void SetSpeakerPortrait(Sprite portrait)
        {
            SetSpeakerPortrait(portrait, null);
        }

        public void SetSpeakerPortrait(Sprite portrait, GalgameDialoguePortraitLayout layout)
        {
            EnsureVisualSetup();
            if (speakerPortraitRoot == null || speakerPortraitImage == null)
            {
                return;
            }

            var hasPortrait = portrait != null;
            speakerPortraitImage.sprite = portrait;
            ApplySpeakerPortraitLayout(layout);
            speakerPortraitImage.color = hasPortrait ? Color.white : Color.clear;
            speakerPortraitRoot.gameObject.SetActive(hasPortrait);
            speakerPortraitImage.gameObject.SetActive(hasPortrait);
            ApplyDialogueTextLayout(hasPortrait);
        }

        public void SetSpeedMode(bool enabled)
        {
            EnsureVisualSetup();
            if (speedButtonText != null)
            {
                speedButtonText.text = enabled ? "【倍速×2】" : "【倍速】";
                speedButtonText.color = enabled ? GalgameMenuUi.Accent : GalgameMenuUi.Muted;
            }
        }

        public void SetAutoMode(bool enabled)
        {
            EnsureVisualSetup();
            if (autoButtonText != null)
            {
                autoButtonText.text = enabled ? "【自动·开】" : "【自动】";
                autoButtonText.color = enabled ? GalgameMenuUi.Accent : GalgameMenuUi.Muted;
            }
        }

        private void BindButton()
        {
            if (advanceButton == null)
            {
                BindActionButtons();
                return;
            }

            advanceButton.onClick.RemoveListener(HandleAdvanceClicked);
            advanceButton.onClick.AddListener(HandleAdvanceClicked);
            BindActionButtons();
        }

        private void HandleAdvanceClicked()
        {
            AdvanceRequested?.Invoke();
        }

        private void EnsureVisualSetup()
        {
            EnsureDialoguePanelStyle();
            EnsureSpeakerPortrait();
            EnsureSpeakerNamePlate();
            EnsureActionButtons();
            ApplyFonts();
            ApplySpeakerNameState();
            ApplyDialogueTextLayout(speakerPortraitImage != null && speakerPortraitImage.gameObject.activeSelf);
        }

        private void EnsureDialoguePanelStyle()
        {
            var config = ResolveUiConfig();
            var rect = transform as RectTransform;
            if (rect != null)
            {
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(1f, 0f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(-config.dialoguePanelHorizontalInset * 2f, config.dialoguePanelHeight);
            }

            if (dialoguePanelImage == null)
            {
                dialoguePanelImage = GetComponent<Image>();
            }

            if (dialoguePanelImage == null)
            {
                return;
            }

            if (dialogueFrameSprite == null)
            {
                dialogueFrameSprite = Resources.Load<Sprite>(config.dialogueFrameResourcePath);
            }

            if (dialogueFrameSprite != null)
            {
                dialoguePanelImage.sprite = dialogueFrameSprite;
                dialoguePanelImage.type = Image.Type.Simple;
                dialoguePanelImage.preserveAspect = false;
                dialoguePanelImage.color = Color.white;
            }
            else
            {
                dialoguePanelImage.color = new Color(GalgameMenuUi.Paper.r, GalgameMenuUi.Paper.g, GalgameMenuUi.Paper.b, config.fallbackPanelAlpha);
            }
        }

        private void EnsureSpeakerNamePlate()
        {
            var config = ResolveUiConfig();
            speakerNamePlateImage = GalgameDialogueUiBuilder.EnsureImageChild(transform, "SpeakerNamePlate", speakerNamePlateImage);

            var plateRect = speakerNamePlateImage.rectTransform;
            plateRect.SetAsLastSibling();
            plateRect.anchorMin = new Vector2(0f, 1f);
            plateRect.anchorMax = new Vector2(0f, 1f);
            plateRect.pivot = new Vector2(0f, 0f);
            plateRect.anchoredPosition = new Vector2(config.namePlateX, config.namePlateY);
            plateRect.sizeDelta = new Vector2(config.namePlateWidth, config.namePlateHeight);
            if (namePlateSprite == null)
            {
                namePlateSprite = Resources.Load<Sprite>(config.namePlateResourcePath);
            }

            if (namePlateSprite != null)
            {
                speakerNamePlateImage.sprite = namePlateSprite;
                speakerNamePlateImage.type = Image.Type.Simple;
                speakerNamePlateImage.preserveAspect = false;
                speakerNamePlateImage.color = Color.white;
            }
            else
            {
                speakerNamePlateImage.color = GalgameMenuUi.Ink;
            }

            speakerNamePlateImage.raycastTarget = false;

            speakerText = GalgameDialogueUiBuilder.EnsureTextChild(plateRect, "Speaker", speakerText);

            var textRect = speakerText.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(config.namePlateTextInsetX, config.namePlateTextInsetY);
            textRect.offsetMax = new Vector2(-config.namePlateTextInsetX, -config.namePlateTextInsetY);
            speakerText.fontSize = config.speakerFontSize;
            speakerText.color = GalgameMenuUi.Paper;
            speakerText.alignment = TextAnchor.MiddleCenter;
            speakerText.raycastTarget = false;
        }

        private void EnsureSpeakerPortrait()
        {
            speakerPortraitRoot = GalgameDialogueUiBuilder.EnsureMaskRoot(transform, "SpeakerPortrait", speakerPortraitRoot);
            speakerPortraitRoot.SetAsFirstSibling();

            var rootImage = speakerPortraitRoot.GetComponent<Image>();
            if (rootImage != null)
            {
                rootImage.enabled = false;
            }

            speakerPortraitImage = GalgameDialogueUiBuilder.EnsureImageChild(
                speakerPortraitRoot,
                "PortraitImage",
                speakerPortraitImage,
                false);

            ApplySpeakerPortraitLayout(GalgameDialoguePortraitLayout.CreateDefault());
            speakerPortraitImage.preserveAspect = true;
            speakerPortraitImage.raycastTarget = false;

            var hasPortrait = speakerPortraitImage.sprite != null;
            speakerPortraitImage.color = hasPortrait ? Color.white : Color.clear;
            speakerPortraitRoot.gameObject.SetActive(hasPortrait);
            speakerPortraitImage.gameObject.SetActive(hasPortrait);
        }

        private void ApplySpeakerPortraitLayout(GalgameDialoguePortraitLayout layout)
        {
            if (speakerPortraitRoot == null || speakerPortraitImage == null)
            {
                return;
            }

            var resolved = layout != null && layout.IsValid()
                ? layout
                : GalgameDialoguePortraitLayout.CreateDefault();

            speakerPortraitRoot.anchorMin = new Vector2(0f, 0f);
            speakerPortraitRoot.anchorMax = new Vector2(0f, 0f);
            speakerPortraitRoot.pivot = new Vector2(0f, 0f);
            speakerPortraitRoot.anchoredPosition = new Vector2(resolved.rootX, resolved.rootY);
            speakerPortraitRoot.sizeDelta = new Vector2(Mathf.Max(1f, resolved.rootWidth), Mathf.Max(1f, resolved.rootHeight));

            var imageRect = speakerPortraitImage.rectTransform;
            imageRect.anchorMin = new Vector2(0.5f, 1f);
            imageRect.anchorMax = new Vector2(0.5f, 1f);
            imageRect.pivot = new Vector2(0.5f, 1f);
            imageRect.anchoredPosition = new Vector2(resolved.imageX, resolved.imageY);
            imageRect.sizeDelta = new Vector2(Mathf.Max(1f, resolved.imageWidth), Mathf.Max(1f, resolved.imageHeight));
        }

        private void ApplyFonts()
        {
            GalgameFontUtility.Apply(speakerText, GalgameFontRole.Bold, 1.15f);
            GalgameFontUtility.Apply(bodyText, GalgameFontRole.Regular, 1.32f);
            if (bodyText != null)
            {
                bodyText.color = GalgameMenuUi.Ink;
                bodyText.fontSize = 30;
            }
            if (speakerText != null)
            {
                speakerText.color = GalgameMenuUi.Paper;
            }
            GalgameFontUtility.Apply(speedButtonText, GalgameFontRole.Bold, 1.2f);
            GalgameFontUtility.Apply(autoButtonText, GalgameFontRole.Bold, 1.2f);
            GalgameFontUtility.Apply(backlogButtonText, GalgameFontRole.Bold, 1.2f);
            GalgameFontUtility.Apply(saveButtonText, GalgameFontRole.Bold, 1.2f);
            GalgameFontUtility.Apply(loadButtonText, GalgameFontRole.Bold, 1.2f);
            GalgameFontUtility.Apply(skipButtonText, GalgameFontRole.Bold, 1.2f);
            GalgameFontUtility.Apply(hideUiButtonText, GalgameFontRole.Bold, 1.2f);
        }

        private void ApplyDialogueTextLayout(bool hasPortrait)
        {
            var config = ResolveUiConfig();
            var left = hasPortrait ? config.bodyLeftWithPortrait : config.bodyLeftWithoutPortrait;
            if (bodyText != null)
            {
                var rect = bodyText.rectTransform;
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.offsetMin = new Vector2(left, config.bodyBottom);
                rect.offsetMax = new Vector2(-config.bodyRight, -config.bodyTop);
            }
        }

        private void EnsureActionButtons()
        {
            var config = ResolveUiConfig();
            actionButtonRoot = GalgameDialogueUiBuilder.EnsureActionRoot(transform, actionButtonRoot);

            actionButtonRoot.SetAsLastSibling();
            actionButtonRoot.anchorMin = new Vector2(0f, 0f);
            actionButtonRoot.anchorMax = new Vector2(1f, 0f);
            actionButtonRoot.pivot = new Vector2(0.5f, 0f);
            actionButtonRoot.anchoredPosition = new Vector2(0f, config.actionRootY);
            actionButtonRoot.sizeDelta = new Vector2(0f, config.actionRootHeight);

            var layout = actionButtonRoot.GetComponent<HorizontalLayoutGroup>();
            if (layout == null)
            {
                layout = actionButtonRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            }

            layout.padding = new RectOffset(Mathf.Min(config.actionPaddingLeft, 200), Mathf.Min(config.actionPaddingRight, 60), 0, 0);
            layout.spacing = Mathf.Min(config.actionSpacing, 24f);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            speedButton = EnsureActionButton("SpeedButton", "【倍速】", speedButton, ref speedButtonText);
            autoButton = EnsureActionButton("AutoButton", "【自动】", autoButton, ref autoButtonText);
            backlogButton = EnsureActionButton("BacklogButton", "【记录】", backlogButton, ref backlogButtonText);
            saveButton = EnsureActionButton("SaveButton", "【存档】", saveButton, ref saveButtonText);
            loadButton = EnsureActionButton("LoadButton", "【读取】", loadButton, ref loadButtonText);
            skipButton = EnsureActionButton("SkipButton", "【跳过】", skipButton, ref skipButtonText);
            hideUiButton = EnsureActionButton("HideUiButton", "【隐藏】", hideUiButton, ref hideUiButtonText);
        }

        private Button EnsureActionButton(string name, string label, Button current, ref Text labelText)
        {
            if (current == null)
            {
                current = GalgameDialogueUiBuilder.EnsureActionButton(actionButtonRoot, name, current);
            }

            var image = current.GetComponent<Image>();
            if (image != null)
            {
                image.color = new Color(GalgameMenuUi.Apricot.r, GalgameMenuUi.Apricot.g, GalgameMenuUi.Apricot.b, 0.01f);
            }

            current.transition = Selectable.Transition.ColorTint;
            var colors = current.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0.01f);
            colors.highlightedColor = new Color(GalgameMenuUi.Apricot.r, GalgameMenuUi.Apricot.g, GalgameMenuUi.Apricot.b, 0.42f);
            colors.pressedColor = new Color(GalgameMenuUi.Apricot.r, GalgameMenuUi.Apricot.g, GalgameMenuUi.Apricot.b, 0.65f);
            current.colors = colors;

            if (labelText == null)
            {
                labelText = GalgameDialogueUiBuilder.EnsureTextChild(current.transform, "Label", labelText);
            }

            var textRect = labelText.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.color = GalgameMenuUi.Muted;
            labelText.fontSize = 22;
            labelText.resizeTextForBestFit = true;
            labelText.resizeTextMinSize = 15;
            labelText.resizeTextMaxSize = 22;
            labelText.raycastTarget = false;
            if (string.IsNullOrWhiteSpace(labelText.text))
            {
                labelText.text = label;
            }

            return current;
        }

        private GalgameDialogueUiConfig ResolveUiConfig()
        {
            if (uiConfig != null)
            {
                return uiConfig;
            }

            uiConfig = GalgameDialogueUiConfig.Load(dialogueUiConfigResourcePath);
            return uiConfig;
        }

        private void BindActionButtons()
        {
            EnsureActionButtons();
            BindActionButton(speedButton, () => SpeedRequested?.Invoke());
            BindActionButton(autoButton, () => AutoRequested?.Invoke());
            BindActionButton(backlogButton, () => BacklogRequested?.Invoke());
            BindActionButton(saveButton, () => SaveRequested?.Invoke());
            BindActionButton(loadButton, () => LoadRequested?.Invoke());
            BindActionButton(skipButton, () => SkipRequested?.Invoke());
            BindActionButton(hideUiButton, () => HideUiRequested?.Invoke());
        }

        private static void BindActionButton(Button button, Action action)
        {
            if (button == null)
            {
                return;
            }

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => action?.Invoke());
        }

        private void ApplySpeakerNameState()
        {
            var showSpeakerName = !string.IsNullOrWhiteSpace(currentSpeakerName);
            if (speakerText != null)
            {
                speakerText.text = showSpeakerName ? currentSpeakerName : string.Empty;
                speakerText.gameObject.SetActive(showSpeakerName);
            }

            if (speakerNamePlateImage != null)
            {
                speakerNamePlateImage.gameObject.SetActive(showSpeakerName);
            }
        }

        private static string NormalizeSpeakerName(string speaker)
        {
            if (string.IsNullOrWhiteSpace(speaker))
            {
                return string.Empty;
            }

            var trimmed = speaker.Trim();
            return trimmed == "系统" ? string.Empty : trimmed;
        }
    }
}
