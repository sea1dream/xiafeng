using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameStatusView : MonoBehaviour
    {
        public Text objectiveText;
        public Text progressText;

        public void SetObjective(string objective)
        {
            if (objectiveText != null)
            {
                objectiveText.text = string.IsNullOrWhiteSpace(objective) ? string.Empty : $"目标：{objective}";
            }
        }

        public void SetProgress(string progress)
        {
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
    }
}
