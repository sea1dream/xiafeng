using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameQuickMenuView : MonoBehaviour
    {
        public Button quickSaveButton;
        public Button quickLoadButton;
        public Button restartButton;
        public int quickSlot = 0;

        public void Bind(GalgameController controller)
        {
            if (controller == null)
            {
                return;
            }

            if (quickSaveButton != null)
            {
                ApplyButtonFont(quickSaveButton);
                quickSaveButton.onClick.RemoveAllListeners();
                quickSaveButton.onClick.AddListener(controller.OpenSaveMenu);
            }

            if (quickLoadButton != null)
            {
                ApplyButtonFont(quickLoadButton);
                quickLoadButton.onClick.RemoveAllListeners();
                quickLoadButton.onClick.AddListener(controller.OpenLoadMenu);
            }

            if (restartButton != null)
            {
                ApplyButtonFont(restartButton);
                restartButton.onClick.RemoveAllListeners();
                restartButton.onClick.AddListener(controller.RestartStory);
            }
        }

        private static void ApplyButtonFont(Button button)
        {
            if (button != null)
            {
                GalgameFontUtility.Apply(button.GetComponentInChildren<Text>(), GalgameFontRole.Bold, 1.2f);
            }
        }
    }
}
