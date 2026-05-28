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
        public bool showQuickMenu;

        private void Awake()
        {
            if (!showQuickMenu)
            {
                HideQuickMenu();
            }
        }

        public void Bind(GalgameController controller)
        {
            if (!showQuickMenu)
            {
                HideQuickMenu();
                return;
            }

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

        private void HideQuickMenu()
        {
            RemoveButtonListeners(quickSaveButton);
            RemoveButtonListeners(quickLoadButton);
            RemoveButtonListeners(restartButton);
            gameObject.SetActive(false);
        }

        private static void RemoveButtonListeners(Button button)
        {
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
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
