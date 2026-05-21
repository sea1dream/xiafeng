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
        public Button advanceButton;

        private Coroutine typingCoroutine;
        private string fullText;

        public event Action AdvanceRequested;
        public bool IsTyping { get; private set; }

        private void Awake()
        {
            BindButton();
        }

        private void OnEnable()
        {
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
    }
}
