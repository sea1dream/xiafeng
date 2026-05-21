using System;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameInputView : MonoBehaviour
    {
        public Text promptText;
        public InputField inputField;
        public Button submitButton;

        private Action<string> submitted;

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

        public void ShowInput(string prompt, Action<string> onSubmitted)
        {
            submitted = onSubmitted;
            gameObject.SetActive(true);

            if (promptText != null)
            {
                promptText.text = prompt ?? string.Empty;
            }

            if (inputField != null)
            {
                inputField.text = string.Empty;
                inputField.ActivateInputField();
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            submitted = null;
        }

        private void Bind()
        {
            if (submitButton != null)
            {
                submitButton.onClick.RemoveListener(HandleSubmit);
                submitButton.onClick.AddListener(HandleSubmit);
            }

            if (inputField != null)
            {
                inputField.onEndEdit.RemoveListener(HandleEndEdit);
                inputField.onEndEdit.AddListener(HandleEndEdit);
            }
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
