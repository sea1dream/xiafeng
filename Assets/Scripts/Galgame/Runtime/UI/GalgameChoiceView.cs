using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameChoiceView : MonoBehaviour
    {
        public Transform buttonRoot;
        public Button choiceButtonPrefab;

        private Action<NovelChoice> onChoiceSelected;

        public void ShowChoices(IReadOnlyList<NovelChoice> choices, GalgameRuntimeState state, Action<NovelChoice> onSelected)
        {
            onChoiceSelected = onSelected;
            gameObject.SetActive(true);
            ClearChoices();

            var visibleCount = 0;
            foreach (var choice in choices)
            {
                if (!choice.IsAvailable(state))
                {
                    continue;
                }

                visibleCount++;
                CreateChoiceButton(choice, false);
            }

            if (visibleCount == 0)
            {
                CreateChoiceButton(new NovelChoice { text = "没有可用选项", targetLabel = string.Empty }, true);
            }
        }

        public void Hide()
        {
            ClearChoices();
            gameObject.SetActive(false);
        }

        private void CreateChoiceButton(NovelChoice choice, bool disabled)
        {
            if (buttonRoot == null || choiceButtonPrefab == null)
            {
                return;
            }

            var button = Instantiate(choiceButtonPrefab, buttonRoot);
            button.gameObject.SetActive(true);
            button.interactable = !disabled;

            var label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.text = choice.text;
                GalgameFontUtility.Apply(label, GalgameFontRole.Bold, 1.2f);
            }

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onChoiceSelected?.Invoke(choice));
        }

        private void ClearChoices()
        {
            if (buttonRoot == null)
            {
                return;
            }

            for (var i = buttonRoot.childCount - 1; i >= 0; i--)
            {
                var child = buttonRoot.GetChild(i).gameObject;
                if (choiceButtonPrefab != null && child == choiceButtonPrefab.gameObject)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
        }
    }
}
