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
            if (speakerPortraitImage == null)
            {
                return;
            }

            var hasPortrait = portrait != null;
            speakerPortraitImage.sprite = portrait;
            speakerPortraitImage.color = hasPortrait ? Color.white : Color.clear;
            speakerPortraitImage.gameObject.SetActive(hasPortrait);
            ApplyDialogueTextLayout(hasPortrait);
        }

        private IEnumerator TypeText(float lettersPerSecond)
        {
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
            if (speakerPortraitImage != null)
            {
                return;
            }

            var existing = transform.Find("SpeakerPortrait");
            if (existing != null && existing.TryGetComponent(out speakerPortraitImage))
            {
                return;
            }

            var portraitObject = new GameObject("SpeakerPortrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            portraitObject.transform.SetParent(transform, false);
            portraitObject.transform.SetAsFirstSibling();

            var rect = portraitObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(36f, 10f);
            rect.sizeDelta = new Vector2(190f, 210f);

            speakerPortraitImage = portraitObject.GetComponent<Image>();
            speakerPortraitImage.preserveAspect = true;
            speakerPortraitImage.raycastTarget = false;
            speakerPortraitImage.color = Color.clear;
            speakerPortraitImage.gameObject.SetActive(false);
        }

        private void ApplyFonts()
        {
            GalgameFontUtility.Apply(speakerText, GalgameFontRole.Heavy, 1.15f);
            GalgameFontUtility.Apply(bodyText, GalgameFontRole.Regular, 1.2f);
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
