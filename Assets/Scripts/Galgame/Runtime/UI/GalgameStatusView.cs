using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameStatusView : MonoBehaviour
    {
        public Text objectiveText;
        public Text progressText;

        private bool styleApplied;

        public string CurrentObjective { get; private set; }
        public string CurrentProgress { get; private set; }

        private void Awake()
        {
            ApplyStyle();
        }

        private void OnEnable()
        {
            ApplyStyle();
        }

        public void SetObjective(string objective)
        {
            ApplyStyle();
            CurrentObjective = objective ?? string.Empty;
            if (objectiveText != null)
            {
                objectiveText.text = string.IsNullOrWhiteSpace(CurrentObjective) ? string.Empty : $"目标：{CurrentObjective}";
            }
        }

        public void SetProgress(string progress)
        {
            ApplyStyle();
            CurrentProgress = progress ?? string.Empty;
            if (progressText != null)
            {
                progressText.text = string.IsNullOrWhiteSpace(CurrentProgress) ? string.Empty : CurrentProgress;
            }
        }

        public void Restore(string objective, string progress)
        {
            SetObjective(objective);
            SetProgress(progress);
        }

        public void Clear()
        {
            SetObjective(string.Empty);
            SetProgress(string.Empty);
        }

        private void ApplyStyle()
        {
            var panelImage = GetComponent<Image>();
            if (panelImage != null)
            {
                panelImage.color = new Color(GalgameMenuUi.Paper.r, GalgameMenuUi.Paper.g, GalgameMenuUi.Paper.b, 0.94f);
                GalgameMenuUi.AddInkBorder(gameObject, GalgameMenuUi.BorderInk, 2f);
            }

            if (!styleApplied)
            {
                styleApplied = true;
                var existing = transform.Find("WarmAccentBar");
                if (existing == null)
                {
                    var bar = GalgameMenuUi.Rect("WarmAccentBar", transform);
                    bar.anchorMin = new Vector2(0f, 0f);
                    bar.anchorMax = new Vector2(0f, 1f);
                    bar.pivot = new Vector2(0f, 0.5f);
                    bar.anchoredPosition = Vector2.zero;
                    bar.sizeDelta = new Vector2(7f, 0f);
                    var barImg = bar.gameObject.AddComponent<Image>();
                    barImg.color = GalgameMenuUi.Apricot;
                    barImg.raycastTarget = false;
                }
            }

            if (objectiveText != null)
            {
                objectiveText.color = GalgameMenuUi.Ink;
                GalgameFontUtility.Apply(objectiveText, GalgameFontRole.Bold, 1.15f);
            }

            if (progressText != null)
            {
                progressText.color = GalgameMenuUi.Muted;
                GalgameFontUtility.Apply(progressText, GalgameFontRole.Regular, 1.2f);
            }
        }
    }
}
