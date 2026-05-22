using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameChoiceView : MonoBehaviour
    {
        private const string ChoiceButtonResourcePath = "Galgame/UI/choice_button";
        private const string ChoiceFrameResourcePath = "Galgame/UI/choice_frame";
        private static readonly Vector2 ChoiceButtonSize = new Vector2(556f, 64f);
        private static readonly Vector2 ChoiceFrameSize = new Vector2(556f, 300f);

        public Transform buttonRoot;
        public Button choiceButtonPrefab;

        private Action<NovelChoice> onChoiceSelected;
        private Sprite choiceButtonSprite;
        private Sprite choiceFrameSprite;

        public void ShowChoices(IReadOnlyList<NovelChoice> choices, GalgameRuntimeState state, Action<NovelChoice> onSelected)
        {
            onChoiceSelected = onSelected;
            gameObject.SetActive(true);
            EnsureChoiceLayout();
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
            ApplyChoiceButtonStyle(button);

            var label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.text = choice.text;
                label.fontSize = 28;
                label.alignment = TextAnchor.MiddleCenter;
                label.color = new Color(0.08f, 0.08f, 0.08f, disabled ? 0.45f : 1f);
                label.raycastTarget = false;
                GalgameFontUtility.Apply(label, GalgameFontRole.Bold, 1.2f);
            }

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onChoiceSelected?.Invoke(choice));
        }

        private void EnsureChoiceLayout()
        {
            if (buttonRoot == null)
            {
                return;
            }

            var rootRect = buttonRoot as RectTransform;
            if (rootRect != null)
            {
                rootRect.anchorMin = new Vector2(0.5f, 0.5f);
                rootRect.anchorMax = new Vector2(0.5f, 0.5f);
                rootRect.pivot = new Vector2(0.5f, 0.5f);
                rootRect.sizeDelta = new Vector2(ChoiceFrameSize.x, 360f);
            }

            ApplyChoiceFrame();

            var fitter = buttonRoot.GetComponent<ContentSizeFitter>();
            if (fitter != null)
            {
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            }

            var layout = buttonRoot.GetComponent<VerticalLayoutGroup>();
            if (layout == null)
            {
                layout = buttonRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            }

            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        private void ApplyChoiceFrame()
        {
            if (buttonRoot == null)
            {
                return;
            }

            var image = buttonRoot.GetComponent<Image>();
            if (image == null)
            {
                image = buttonRoot.gameObject.AddComponent<Image>();
            }

            if (choiceFrameSprite == null)
            {
                choiceFrameSprite = Resources.Load<Sprite>(ChoiceFrameResourcePath);
            }

            if (choiceFrameSprite != null)
            {
                image.sprite = choiceFrameSprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = false;
                image.color = Color.white;
                image.raycastTarget = false;
            }
            else
            {
                image.color = Color.clear;
                image.raycastTarget = false;
            }
        }

        private void ApplyChoiceButtonStyle(Button button)
        {
            var rect = button.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.sizeDelta = ChoiceButtonSize;
            }

            var layoutElement = button.GetComponent<LayoutElement>();
            if (layoutElement == null)
            {
                layoutElement = button.gameObject.AddComponent<LayoutElement>();
            }

            layoutElement.preferredWidth = ChoiceButtonSize.x;
            layoutElement.preferredHeight = ChoiceButtonSize.y;
            layoutElement.minWidth = ChoiceButtonSize.x;
            layoutElement.minHeight = ChoiceButtonSize.y;
            layoutElement.flexibleWidth = 0f;
            layoutElement.flexibleHeight = 0f;

            var image = button.GetComponent<Image>();
            if (image == null)
            {
                return;
            }

            if (choiceButtonSprite == null)
            {
                choiceButtonSprite = Resources.Load<Sprite>(ChoiceButtonResourcePath);
            }

            if (choiceButtonSprite != null)
            {
                image.sprite = choiceButtonSprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = false;
                image.color = Color.white;
            }
            else
            {
                image.color = new Color(1f, 1f, 1f, 0.82f);
            }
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
