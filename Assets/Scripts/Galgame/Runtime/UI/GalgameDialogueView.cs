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
        public Button saveButton;
        public Button loadButton;
        public Button skipButton;
        public Text speedButtonText;
        public Text saveButtonText;
        public Text loadButtonText;
        public Text skipButtonText;

        private Image dialoguePanelImage;
        private Sprite dialogueFrameSprite;
        private Sprite namePlateSprite;
        private string currentSpeakerName;
        private GalgameDialogueUiConfig uiConfig;
        private readonly GalgameTextTypewriter typewriter = new GalgameTextTypewriter();

        public event Action AdvanceRequested;
        public event Action SpeedRequested;
        public event Action SaveRequested;
        public event Action LoadRequested;
        public event Action SkipRequested;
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
                dialoguePanelImage.color = new Color(0f, 0f, 0f, config.fallbackPanelAlpha);
            }
        }

        private void EnsureSpeakerNamePlate()
        {
            var config = ResolveUiConfig();
            var existingPlate = transform.Find("SpeakerNamePlate");
            if (speakerNamePlateImage == null)
            {
                if (existingPlate != null)
                {
                    speakerNamePlateImage = existingPlate.GetComponent<Image>();
                }

                if (speakerNamePlateImage == null)
                {
                    var plateObject = new GameObject("SpeakerNamePlate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    plateObject.transform.SetParent(transform, false);
                    speakerNamePlateImage = plateObject.GetComponent<Image>();
                }
            }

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
                speakerNamePlateImage.color = new Color(0.16f, 0.16f, 0.16f, 0.72f);
            }

            speakerNamePlateImage.raycastTarget = false;

            if (speakerText == null)
            {
                var textObject = new GameObject("Speaker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                textObject.transform.SetParent(plateRect, false);
                speakerText = textObject.GetComponent<Text>();
            }
            else if (speakerText.transform.parent != plateRect)
            {
                speakerText.transform.SetParent(plateRect, false);
            }

            var textRect = speakerText.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(config.namePlateTextInsetX, config.namePlateTextInsetY);
            textRect.offsetMax = new Vector2(-config.namePlateTextInsetX, -config.namePlateTextInsetY);
            speakerText.fontSize = config.speakerFontSize;
            speakerText.alignment = TextAnchor.MiddleCenter;
            speakerText.raycastTarget = false;
        }

        private void EnsureSpeakerPortrait()
        {
            var existing = transform.Find("SpeakerPortrait");
            if (speakerPortraitRoot == null)
            {
                if (existing != null)
                {
                    speakerPortraitRoot = existing.GetComponent<RectTransform>();
                }

                if (speakerPortraitRoot == null)
                {
                    var portraitObject = new GameObject("SpeakerPortrait", typeof(RectTransform), typeof(RectMask2D));
                    portraitObject.transform.SetParent(transform, false);
                    portraitObject.transform.SetAsFirstSibling();
                    speakerPortraitRoot = portraitObject.GetComponent<RectTransform>();
                }
            }

            speakerPortraitRoot.SetAsFirstSibling();

            if (speakerPortraitRoot.GetComponent<RectMask2D>() == null)
            {
                speakerPortraitRoot.gameObject.AddComponent<RectMask2D>();
            }

            var rootImage = speakerPortraitRoot.GetComponent<Image>();
            if (rootImage != null)
            {
                rootImage.enabled = false;
            }

            var imageTransform = speakerPortraitRoot.Find("PortraitImage");
            if (speakerPortraitImage == null || speakerPortraitImage.transform == speakerPortraitRoot)
            {
                if (imageTransform == null)
                {
                    var imageObject = new GameObject("PortraitImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    imageObject.transform.SetParent(speakerPortraitRoot, false);
                    imageTransform = imageObject.transform;
                }

                speakerPortraitImage = imageTransform.GetComponent<Image>();
                if (speakerPortraitImage == null)
                {
                    speakerPortraitImage = imageTransform.gameObject.AddComponent<Image>();
                }
            }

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
            GalgameFontUtility.Apply(speakerText, GalgameFontRole.Heavy, 1.15f);
            GalgameFontUtility.Apply(bodyText, GalgameFontRole.Bold, 1.2f);
            GalgameFontUtility.Apply(speedButtonText, GalgameFontRole.Bold, 1.2f);
            GalgameFontUtility.Apply(saveButtonText, GalgameFontRole.Bold, 1.2f);
            GalgameFontUtility.Apply(loadButtonText, GalgameFontRole.Bold, 1.2f);
            GalgameFontUtility.Apply(skipButtonText, GalgameFontRole.Bold, 1.2f);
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
            if (actionButtonRoot == null)
            {
                var existing = transform.Find("DialogueActions");
                if (existing != null)
                {
                    actionButtonRoot = existing.GetComponent<RectTransform>();
                }

                if (actionButtonRoot == null)
                {
                    var rootObject = new GameObject("DialogueActions", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                    rootObject.transform.SetParent(transform, false);
                    actionButtonRoot = rootObject.GetComponent<RectTransform>();
                }
            }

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

            layout.padding = new RectOffset(config.actionPaddingLeft, config.actionPaddingRight, 0, 0);
            layout.spacing = config.actionSpacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            speedButton = EnsureActionButton("SpeedButton", "【倍速】", speedButton, ref speedButtonText);
            saveButton = EnsureActionButton("SaveButton", "【存档】", saveButton, ref saveButtonText);
            loadButton = EnsureActionButton("LoadButton", "【读取】", loadButton, ref loadButtonText);
            skipButton = EnsureActionButton("SkipButton", "【跳过】", skipButton, ref skipButtonText);
        }

        private Button EnsureActionButton(string name, string label, Button current, ref Text labelText)
        {
            if (current == null)
            {
                var existing = actionButtonRoot.Find(name);
                if (existing != null)
                {
                    current = existing.GetComponent<Button>();
                }

                if (current == null)
                {
                    var buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                    buttonObject.transform.SetParent(actionButtonRoot, false);
                    current = buttonObject.GetComponent<Button>();
                }
            }

            var image = current.GetComponent<Image>();
            if (image != null)
            {
                image.color = new Color(1f, 1f, 1f, 0.01f);
            }

            current.transition = Selectable.Transition.ColorTint;

            if (labelText == null)
            {
                labelText = current.GetComponentInChildren<Text>();
                if (labelText == null)
                {
                    var textObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                    textObject.transform.SetParent(current.transform, false);
                    labelText = textObject.GetComponent<Text>();
                }
            }

            var textRect = labelText.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.color = Color.white;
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
            BindActionButton(saveButton, () => SaveRequested?.Invoke());
            BindActionButton(loadButton, () => LoadRequested?.Invoke());
            BindActionButton(skipButton, () => SkipRequested?.Invoke());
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
