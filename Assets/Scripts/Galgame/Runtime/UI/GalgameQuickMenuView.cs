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
                quickSaveButton.onClick.RemoveAllListeners();
                quickSaveButton.onClick.AddListener(() => controller.SaveToSlot(quickSlot));
            }

            if (quickLoadButton != null)
            {
                quickLoadButton.onClick.RemoveAllListeners();
                quickLoadButton.onClick.AddListener(() => controller.LoadFromSlot(quickSlot));
            }

            if (restartButton != null)
            {
                restartButton.onClick.RemoveAllListeners();
                restartButton.onClick.AddListener(controller.RestartStory);
            }
        }
    }
}
