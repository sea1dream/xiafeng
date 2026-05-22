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

        public void ShowInput(string prompt, Action<string> onSubmitted, bool inlineMode = false)
        {
            submitted = onSubmitted;
            gameObject.SetActive(true);
            ApplyLayout(inlineMode);

            if (promptText != null)
            {
                promptText.text = prompt ?? string.Empty;
                promptText.gameObject.SetActive(!inlineMode);
            }

            if (inputField != null)
            {
                inputField.text = string.Empty;
                FocusInputField();
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            submitted = null;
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
                panelImage.color = new Color(0f, 0f, 0f, 0.72f);
                panelImage.raycastTarget = true;
            }

            if (layoutGroup != null)
            {
                layoutGroup.enabled = true;
            }

            if (inputField != null)
            {
                inputField.characterLimit = 0;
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
                }

                if (inputField.textComponent != null)
                {
                    inputField.textComponent.fontSize = 26;
                    inputField.textComponent.alignment = TextAnchor.MiddleLeft;
                    inputField.textComponent.color = new Color(0.06f, 0.06f, 0.06f, 1f);
                }

                if (inputField.placeholder is Text placeholder)
                {
                    placeholder.text = "输入答案";
                    placeholder.color = new Color(0.45f, 0.45f, 0.45f, 0.8f);
                }
            }

            if (submitButton != null)
            {
                var buttonImage = submitButton.GetComponent<Image>();
                if (buttonImage != null)
                {
                    buttonImage.color = new Color(1f, 1f, 1f, 0.88f);
                    buttonImage.raycastTarget = true;
                }

                var label = submitButton.GetComponentInChildren<Text>();
                if (label != null)
                {
                    label.text = "确认";
                    label.color = new Color(0.08f, 0.08f, 0.1f, 1f);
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
                inputField.characterLimit = 8;
                var fieldRect = inputField.transform as RectTransform;
                if (fieldRect != null)
                {
                    fieldRect.anchorMin = new Vector2(0.08f, 0.55f);
                    fieldRect.anchorMax = new Vector2(0.76f, 0.90f);
                    fieldRect.offsetMin = Vector2.zero;
                    fieldRect.offsetMax = Vector2.zero;
                }

                var fieldImage = inputField.GetComponent<Image>();
                if (fieldImage != null)
                {
                    fieldImage.color = new Color(1f, 1f, 1f, 0f);
                    fieldImage.raycastTarget = true;
                }

                if (inputField.textComponent != null)
                {
                    inputField.textComponent.fontSize = 86;
                    inputField.textComponent.alignment = TextAnchor.MiddleCenter;
                    inputField.textComponent.color = new Color(0.02f, 0.02f, 0.02f, 1f);
                }

                if (inputField.placeholder is Text placeholder)
                {
                    placeholder.text = string.Empty;
                }
            }

            if (submitButton != null)
            {
                var buttonRect = submitButton.transform as RectTransform;
                if (buttonRect != null)
                {
                    buttonRect.anchorMin = new Vector2(0.72f, 0.54f);
                    buttonRect.anchorMax = new Vector2(0.94f, 0.76f);
                    buttonRect.offsetMin = Vector2.zero;
                    buttonRect.offsetMax = Vector2.zero;
                }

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

        private void HandleSubmit()
        {
            submitted?.Invoke(inputField != null ? inputField.text : string.Empty);
        }
    }
}
