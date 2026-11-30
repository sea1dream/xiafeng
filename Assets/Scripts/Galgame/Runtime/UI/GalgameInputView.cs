using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameInputView : MonoBehaviour
    {
        public Text promptText;
        public InputField inputField;
        public Button submitButton;

        private Action<string> submitted;
        private Image panelImage;
        private VerticalLayoutGroup layoutGroup;
        private Coroutine focusCoroutine;
        private Text[] inlineDigitTexts;
        private bool inlineModeActive;

        private void Awake()
        {
            ApplyFonts();
            Bind();
        }

        private void OnEnable()
        {
            ApplyFonts();
            Bind();
            if (inputField != null)
            {
                inputField.ActivateInputField();
            }
        }

        public void ShowInput(string prompt, Action<string> onSubmitted, bool inlineMode = false, int expectedLength = 0)
        {
            submitted = onSubmitted;
            gameObject.SetActive(true);
            var useInline = inlineMode && (expectedLength <= 0 || expectedLength == GalgameInlineInputLayout.DigitRects.Length);
            ApplyLayout(useInline);
            inlineModeActive = useInline;

            if (promptText != null)
            {
                promptText.text = prompt ?? string.Empty;
                promptText.gameObject.SetActive(!useInline);
            }

            if (inputField != null)
            {
                inputField.text = string.Empty;
                inputField.onValueChanged.RemoveListener(HandleInputValueChanged);
                inputField.onValueChanged.AddListener(HandleInputValueChanged);
                UpdateInlineDigits(inputField.text);
                FocusInputField();
            }
        }

        public void DeactivateFocus()
        {
            if (focusCoroutine != null)
            {
                StopCoroutine(focusCoroutine);
                focusCoroutine = null;
            }

            if (inputField != null)
            {
                inputField.DeactivateInputField();
            }

            if (EventSystem.current != null && inputField != null && EventSystem.current.currentSelectedGameObject == inputField.gameObject)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            submitted = null;
            inlineModeActive = false;
            SetInlineDigitsVisible(false);
            if (focusCoroutine != null)
            {
                StopCoroutine(focusCoroutine);
                focusCoroutine = null;
            }
        }

        private void Bind()
        {
            if (submitButton != null)
            {
                submitButton.gameObject.SetActive(true);
                submitButton.onClick.RemoveListener(HandleSubmit);
                submitButton.onClick.AddListener(HandleSubmit);
            }

            if (inputField != null)
            {
                inputField.onEndEdit.RemoveListener(HandleEndEdit);
                inputField.onEndEdit.AddListener(HandleEndEdit);
                inputField.onValueChanged.RemoveListener(HandleInputValueChanged);
                inputField.onValueChanged.AddListener(HandleInputValueChanged);
            }
        }

        private void LateUpdate()
        {
            if (inlineModeActive)
            {
                ApplyInlineElementRects();
            }
        }

        private void ApplyLayout(bool inlineMode)
        {
            if (panelImage == null)
            {
                panelImage = GetComponent<Image>();
            }

            if (layoutGroup == null)
            {
                layoutGroup = GetComponent<VerticalLayoutGroup>();
            }

            if (inlineMode)
            {
                ApplyInlineLayout();
                return;
            }

            ApplyPanelLayout();
        }

        private void ApplyPanelLayout()
        {
            var rect = transform as RectTransform;
            if (rect != null)
            {
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(720f, 300f);
            }

            if (panelImage != null)
            {
                panelImage.color = GalgameMenuUi.Paper;
                panelImage.raycastTarget = true;
                GalgameMenuUi.AddInkBorder(gameObject, GalgameMenuUi.BorderInk, 3f);
            }

            if (promptText != null)
            {
                promptText.color = GalgameMenuUi.Ink;
            }

            if (layoutGroup != null)
            {
                layoutGroup.enabled = true;
            }

            if (inputField != null)
            {
                inputField.characterLimit = 0;
                inputField.contentType = InputField.ContentType.Standard;
                var fieldRect = inputField.transform as RectTransform;
                if (fieldRect != null)
                {
                    fieldRect.anchorMin = new Vector2(0f, 0f);
                    fieldRect.anchorMax = new Vector2(1f, 0f);
                    fieldRect.pivot = new Vector2(0.5f, 0f);
                    fieldRect.sizeDelta = new Vector2(0f, 62f);
                }

                var fieldImage = inputField.GetComponent<Image>();
                if (fieldImage != null)
                {
                    fieldImage.color = Color.white;
                    fieldImage.raycastTarget = true;
                    GalgameMenuUi.AddInkBorder(inputField.gameObject, GalgameMenuUi.BorderInk, 2f);
                }

                if (inputField.textComponent != null)
                {
                    inputField.textComponent.fontSize = 26;
                    inputField.textComponent.alignment = TextAnchor.MiddleLeft;
                    inputField.textComponent.color = GalgameMenuUi.Ink;
                }

                if (inputField.placeholder is Text placeholder)
                {
                    placeholder.text = "输入答案";
                    placeholder.color = GalgameMenuUi.Muted;
                }
            }

            SetInlineDigitsVisible(false);

            if (submitButton != null)
            {
                var buttonImage = submitButton.GetComponent<Image>();
                if (buttonImage != null)
                {
                    buttonImage.color = GalgameMenuUi.Ink;
                    buttonImage.raycastTarget = true;
                    GalgameMenuUi.AddInkBorder(submitButton.gameObject, GalgameMenuUi.BorderInk, 2f);
                }

                var label = submitButton.GetComponentInChildren<Text>();
                if (label != null)
                {
                    label.text = "确认";
                    label.color = GalgameMenuUi.Paper;
                }
            }
        }

        private void ApplyInlineLayout()
        {
            var rect = transform as RectTransform;
            if (rect != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }

            if (panelImage != null)
            {
                panelImage.color = new Color(0f, 0f, 0f, 0f);
                panelImage.raycastTarget = false;
            }

            if (layoutGroup != null)
            {
                layoutGroup.enabled = false;
            }

            if (inputField != null)
            {
                inputField.characterLimit = 4;
                inputField.contentType = InputField.ContentType.IntegerNumber;

                var fieldImage = inputField.GetComponent<Image>();
                if (fieldImage != null)
                {
                    fieldImage.color = new Color(1f, 1f, 1f, 0f);
                    fieldImage.raycastTarget = true;
                }

                if (inputField.textComponent != null)
                {
                    inputField.textComponent.fontSize = 1;
                    inputField.textComponent.alignment = TextAnchor.MiddleCenter;
                    inputField.textComponent.color = Color.clear;
                }

                if (inputField.placeholder is Text placeholder)
                {
                    placeholder.text = string.Empty;
                }
            }

            if (submitButton != null)
            {
                var buttonImage = submitButton.GetComponent<Image>();
                if (buttonImage != null)
                {
                    buttonImage.color = new Color(1f, 1f, 1f, 0.001f);
                    buttonImage.raycastTarget = true;
                }

                var label = submitButton.GetComponentInChildren<Text>();
                if (label != null)
                {
                    label.text = string.Empty;
                    label.color = Color.clear;
                }
            }

            EnsureInlineDigitTexts();
            SetInlineDigitsVisible(true);
            ApplyInlineElementRects();
            UpdateInlineDigits(inputField != null ? inputField.text : string.Empty);
        }

        private void ApplyInlineElementRects()
        {
            if (inputField != null)
            {
                ApplyInlineRect(inputField.transform as RectTransform, GalgameInlineInputLayout.InputRect);
            }

            if (submitButton != null)
            {
                ApplyInlineRect(submitButton.transform as RectTransform, GalgameInlineInputLayout.SubmitRect);
            }

            if (inlineDigitTexts == null)
            {
                return;
            }

            for (var i = 0; i < inlineDigitTexts.Length && i < GalgameInlineInputLayout.DigitRects.Length; i++)
            {
                if (inlineDigitTexts[i] != null)
                {
                    ApplyInlineRect(inlineDigitTexts[i].rectTransform, GalgameInlineInputLayout.DigitRects[i]);
                }
            }
        }

        private void ApplyInlineRect(RectTransform target, Rect normalizedRect)
        {
            var root = transform as RectTransform;
            if (target == null || root == null)
            {
                return;
            }

            var rootRect = root.rect;
            var rootWidth = Mathf.Max(1f, rootRect.width);
            var rootHeight = Mathf.Max(1f, rootRect.height);
            var rootAspect = rootWidth / rootHeight;

            var imageWidth = rootWidth;
            var imageHeight = rootHeight;
            var imageX = 0f;
            var imageY = 0f;

            if (rootAspect > GalgameInlineInputLayout.ImageAspect)
            {
                imageWidth = imageHeight * GalgameInlineInputLayout.ImageAspect;
                imageX = (rootWidth - imageWidth) * 0.5f;
            }
            else
            {
                imageHeight = imageWidth / GalgameInlineInputLayout.ImageAspect;
                imageY = (rootHeight - imageHeight) * 0.5f;
            }

            target.anchorMin = Vector2.zero;
            target.anchorMax = Vector2.zero;
            target.pivot = Vector2.zero;
            target.anchoredPosition = new Vector2(
                imageX + normalizedRect.x * imageWidth,
                imageY + normalizedRect.y * imageHeight);
            target.sizeDelta = new Vector2(normalizedRect.width * imageWidth, normalizedRect.height * imageHeight);
        }

        private void EnsureInlineDigitTexts()
        {
            if (inlineDigitTexts != null && inlineDigitTexts.Length == GalgameInlineInputLayout.DigitRects.Length)
            {
                return;
            }

            inlineDigitTexts = new Text[GalgameInlineInputLayout.DigitRects.Length];
            for (var i = 0; i < inlineDigitTexts.Length; i++)
            {
                var digitObject = new GameObject($"InlineDigit_{i + 1}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                digitObject.transform.SetParent(transform, false);

                var digitText = digitObject.GetComponent<Text>();
                digitText.alignment = TextAnchor.MiddleCenter;
                digitText.fontSize = 84;
                digitText.color = new Color(0.02f, 0.02f, 0.02f, 1f);
                digitText.raycastTarget = false;
                digitText.supportRichText = false;
                GalgameFontUtility.Apply(digitText, GalgameFontRole.Regular, 1f);
                inlineDigitTexts[i] = digitText;
            }
        }

        private void SetInlineDigitsVisible(bool visible)
        {
            if (inlineDigitTexts == null)
            {
                return;
            }

            foreach (var digitText in inlineDigitTexts)
            {
                if (digitText != null)
                {
                    digitText.gameObject.SetActive(visible);
                }
            }
        }

        private void UpdateInlineDigits(string value)
        {
            if (inlineDigitTexts == null)
            {
                return;
            }

            value = value ?? string.Empty;
            for (var i = 0; i < inlineDigitTexts.Length; i++)
            {
                inlineDigitTexts[i].text = i < value.Length ? value[i].ToString() : string.Empty;
            }
        }

        private void FocusInputField()
        {
            if (inputField == null)
            {
                return;
            }

            inputField.Select();
            inputField.ActivateInputField();

            if (focusCoroutine != null)
            {
                StopCoroutine(focusCoroutine);
            }

            if (isActiveAndEnabled)
            {
                focusCoroutine = StartCoroutine(FocusInputFieldNextFrame());
            }
        }

        private IEnumerator FocusInputFieldNextFrame()
        {
            yield return null;

            if (inputField != null)
            {
                if (EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(inputField.gameObject);
                }

                inputField.Select();
                inputField.ActivateInputField();
            }

            focusCoroutine = null;
        }

        private void ApplyFonts()
        {
            GalgameFontUtility.Apply(promptText, GalgameFontRole.Heavy, 1.15f);

            if (inputField != null)
            {
                GalgameFontUtility.Apply(inputField.textComponent, GalgameFontRole.Regular, 1.2f);
                GalgameFontUtility.Apply(inputField.placeholder as Text, GalgameFontRole.Regular, 1.2f);
            }

            if (submitButton != null)
            {
                GalgameFontUtility.Apply(submitButton.GetComponentInChildren<Text>(), GalgameFontRole.Bold, 1.2f);
            }
        }

        private void HandleEndEdit(string value)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                HandleSubmit();
            }
        }

        private void HandleInputValueChanged(string value)
        {
            UpdateInlineDigits(value);
        }

        private void HandleSubmit()
        {
            submitted?.Invoke(inputField != null ? inputField.text : string.Empty);
        }
    }
}
