using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameDialogueView : MonoBehaviour
    {
        public Text speakerText;
        public Text bodyText;
        public RectTransform speakerPortraitRoot;
        public Image speakerPortraitImage;
        public Button advanceButton;

        private Coroutine typingCoroutine;
        private string fullText;

        public event Action AdvanceRequested;
        public bool IsTyping { get; private set; }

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
            fullText = text ?? string.Empty;

            if (speakerText != null)
            {
                speakerText.text = speaker ?? string.Empty;
                speakerText.gameObject.SetActive(!string.IsNullOrWhiteSpace(speaker));
            }

            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
            }

            if (lettersPerSecond <= 0f)
            {
                CompleteTyping();
                return;
            }

            typingCoroutine = StartCoroutine(TypeText(lettersPerSecond));
        }

        public void CompleteTyping()
        {
            ApplyFonts();
            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
            }

            IsTyping = false;
            if (bodyText != null)
            {
                bodyText.text = fullText;
            }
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
            EnsureVisualSetup();
            if (speakerPortraitRoot == null || speakerPortraitImage == null)
            {
                return;
            }

            var hasPortrait = portrait != null;
            speakerPortraitImage.sprite = portrait;
            speakerPortraitImage.color = hasPortrait ? Color.white : Color.clear;
            speakerPortraitRoot.gameObject.SetActive(hasPortrait);
            speakerPortraitImage.gameObject.SetActive(hasPortrait);
            ApplyDialogueTextLayout(hasPortrait);
        }

        private IEnumerator TypeText(float lettersPerSecond)
        {
            ApplyFonts();
            IsTyping = true;
            if (bodyText != null)
            {
                bodyText.text = string.Empty;
            }

            var delay = 1f / Mathf.Max(1f, lettersPerSecond);
            for (var i = 0; i < fullText.Length; i++)
            {
                if (bodyText != null)
                {
                    bodyText.text = fullText.Substring(0, i + 1);
                }

                yield return new WaitForSeconds(delay);
            }

            typingCoroutine = null;
            IsTyping = false;
        }

        private void BindButton()
        {
            if (advanceButton == null)
            {
                return;
            }

            advanceButton.onClick.RemoveListener(HandleAdvanceClicked);
            advanceButton.onClick.AddListener(HandleAdvanceClicked);
        }

        private void HandleAdvanceClicked()
        {
            AdvanceRequested?.Invoke();
        }

        private void EnsureVisualSetup()
        {
            EnsureSpeakerPortrait();
            ApplyFonts();
            ApplyDialogueTextLayout(speakerPortraitImage != null && speakerPortraitImage.gameObject.activeSelf);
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
            speakerPortraitRoot.anchorMin = new Vector2(0f, 0f);
            speakerPortraitRoot.anchorMax = new Vector2(0f, 0f);
            speakerPortraitRoot.pivot = new Vector2(0f, 0f);
            speakerPortraitRoot.anchoredPosition = new Vector2(24f, 0f);
            speakerPortraitRoot.sizeDelta = new Vector2(230f, 230f);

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

            var imageRect = speakerPortraitImage.rectTransform;
            imageRect.anchorMin = new Vector2(0.5f, 0f);
            imageRect.anchorMax = new Vector2(0.5f, 0f);
            imageRect.pivot = new Vector2(0.5f, 0f);
            imageRect.anchoredPosition = new Vector2(0f, -190f);
            imageRect.sizeDelta = new Vector2(360f, 560f);
            speakerPortraitImage.preserveAspect = true;
            speakerPortraitImage.raycastTarget = false;
            speakerPortraitImage.color = Color.clear;
            speakerPortraitRoot.gameObject.SetActive(false);
            speakerPortraitImage.gameObject.SetActive(false);
        }

        private void ApplyFonts()
        {
            GalgameFontUtility.Apply(speakerText, GalgameFontRole.Heavy, 1.15f);
            GalgameFontUtility.Apply(bodyText, GalgameFontRole.Bold, 1.2f);
        }

        private void ApplyDialogueTextLayout(bool hasPortrait)
        {
            var left = hasPortrait ? 250f : 80f;
            if (speakerText != null)
            {
                var rect = speakerText.rectTransform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.offsetMin = new Vector2(left, -66f);
                rect.offsetMax = new Vector2(-80f, -20f);
            }

            if (bodyText != null)
            {
                var rect = bodyText.rectTransform;
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.offsetMin = new Vector2(left, 28f);
                rect.offsetMax = new Vector2(-80f, -76f);
            }
        }
    }
}
