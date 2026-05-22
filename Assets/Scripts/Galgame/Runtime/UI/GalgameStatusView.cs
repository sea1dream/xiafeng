using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameStatusView : MonoBehaviour
    {
        public Text objectiveText;
        public Text progressText;

        public string CurrentObjective { get; private set; }
        public string CurrentProgress { get; private set; }

        private void Awake()
        {
            ApplyFonts();
        }

        private void OnEnable()
        {
            ApplyFonts();
        }

        public void SetObjective(string objective)
        {
            ApplyFonts();
            CurrentObjective = objective ?? string.Empty;
            if (objectiveText != null)
            {
                objectiveText.text = string.IsNullOrWhiteSpace(CurrentObjective) ? string.Empty : $"目标：{CurrentObjective}";
            }
        }

        public void SetProgress(string progress)
        {
            ApplyFonts();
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

        private void ApplyFonts()
        {
            GalgameFontUtility.Apply(objectiveText, GalgameFontRole.Bold, 1.15f);
            GalgameFontUtility.Apply(progressText, GalgameFontRole.Regular, 1.2f);
        }
    }
}
