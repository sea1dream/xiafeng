using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameSaveLoadView : MonoBehaviour
    {
        public GameObject root;
        public Image backgroundImage;
        public Text titleText;
        public Text hintText;
        public Button closeButton;
        public Button[] slotButtons;
        public Text[] slotTexts;
        public string backgroundResourcePath = "Galgame/UI/save_screen";

        private GalgameController controller;
        private bool saveMode;

        public void Bind(GalgameController boundController)
        {
            controller = boundController;
            if (root == null)
            {
                root = gameObject;
            }

            LoadBackground();
            BindButtons();
            Hide();
        }

        public void OpenSave()
        {
            saveMode = true;
            Show("保存进度", "选择一个栏位写入当前剧情进度");
        }

        public void OpenLoad()
        {
            saveMode = false;
            Show("读取进度", "选择已有栏位继续剧情");
        }

        public void Hide()
        {
            if (root != null)
            {
                root.SetActive(false);
            }
        }

        private void Show(string title, string hint)
        {
            if (root == null)
            {
                root = gameObject;
            }

            root.SetActive(true);
            transform.SetAsLastSibling();

            if (titleText != null)
            {
                titleText.text = title;
            }

            if (hintText != null)
            {
                hintText.text = hint;
            }

            RefreshSlots();
        }

        private void LoadBackground()
        {
            if (backgroundImage == null || backgroundImage.sprite != null || string.IsNullOrWhiteSpace(backgroundResourcePath))
            {
                return;
            }

            backgroundImage.sprite = Resources.Load<Sprite>(backgroundResourcePath);
        }

        private void BindButtons()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Hide);
            }

            if (slotButtons == null)
            {
                return;
            }

            for (var i = 0; i < slotButtons.Length; i++)
            {
                var slot = i;
                var button = slotButtons[i];
                if (button == null)
                {
                    continue;
                }

                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => HandleSlotClicked(slot));
            }
        }

        private void RefreshSlots()
        {
            if (slotButtons == null)
            {
                return;
            }

            for (var i = 0; i < slotButtons.Length; i++)
            {
                var hasSave = controller != null && controller.HasSaveSlot(i);
                if (slotButtons[i] != null)
                {
                    slotButtons[i].interactable = saveMode || hasSave;
                }

                if (slotTexts == null || i >= slotTexts.Length || slotTexts[i] == null)
                {
                    continue;
                }

                var title = $"存档 {i + 1}";
                var state = hasSave && controller != null ? controller.GetSaveSlotSummary(i) : "空存档";
                var action = saveMode ? (hasSave ? "点击覆盖" : "点击保存") : (hasSave ? "点击读取" : "不可读取");
                slotTexts[i].text = $"{title}\n{state}\n{action}";
            }
        }

        private void HandleSlotClicked(int slot)
        {
            if (controller == null)
            {
                return;
            }

            if (saveMode)
            {
                controller.SaveToSlot(slot);
                RefreshSlots();
                return;
            }

            if (!controller.HasSaveSlot(slot))
            {
                RefreshSlots();
                return;
            }

            Hide();
            controller.LoadFromSlot(slot);
        }
    }
}
