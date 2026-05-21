using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameStatusView : MonoBehaviour
    {
        public Text objectiveText;
        public Text progressText;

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
            if (objectiveText != null)
            {
                objectiveText.text = string.IsNullOrWhiteSpace(objective) ? string.Empty : $"目标：{objective}";
            }
        }

        public void SetProgress(string progress)
        {
            ApplyFonts();
            if (progressText != null)
            {
                progressText.text = string.IsNullOrWhiteSpace(progress) ? string.Empty : progress;
            }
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
