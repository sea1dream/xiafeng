using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameCollectionView : MonoBehaviour
    {
        public RectTransform panelRoot;
        public Image panelImage;
        public RectTransform itemRoot;
        public Button toggleButton;

        private readonly List<GameObject> itemObjects = new List<GameObject>();
        private GalgameCollectionConfig config;
        private GalgameRuntimeState lastState;
        private Sprite closedPanelSprite;
        private Sprite openPanelSprite;
        private bool isOpen;

        public void Initialize(GalgameCollectionConfig collectionConfig)
        {
            config = collectionConfig ?? new GalgameCollectionConfig();
            closedPanelSprite = GalgameCollectionUiBuilder.LoadSprite(config.closedPanelResourcePath);
            openPanelSprite = GalgameCollectionUiBuilder.LoadSprite(config.openPanelResourcePath);
            isOpen = config.startOpen;
            EnsureView();
            ApplyPanelState();
        }

        public void Refresh(GalgameRuntimeState state)
        {
            lastState = state;
            EnsureView();
            ClearItems();

            if (!isOpen || config == null || itemRoot == null)
            {
                if (itemRoot != null)
                {
                    itemRoot.gameObject.SetActive(false);
                }

                return;
            }

            itemRoot.gameObject.SetActive(true);
            var unlockedItems = config.ResolveUnlockedItems(state);
            var maxItems = Mathf.Min(unlockedItems.Count, config.maxVisibleItems);
            for (var i = 0; i < maxItems; i++)
            {
                var itemObject = GalgameCollectionUiBuilder.CreateItemIcon(itemRoot, config, unlockedItems[i], i);
                if (itemObject != null)
                {
                    itemObjects.Add(itemObject);
                }
            }
        }

        private void ToggleOpen()
        {
            isOpen = !isOpen;
            ApplyPanelState();
            Refresh(lastState);
        }

        private void EnsureView()
        {
            config ??= new GalgameCollectionConfig();
            GalgameCollectionUiBuilder.EnsureView(this, config, ToggleOpen);
        }

        private void ApplyPanelState()
        {
            GalgameCollectionUiBuilder.ApplyPanelState(this, config, isOpen, closedPanelSprite, openPanelSprite);
        }

        private void ClearItems()
        {
            for (var i = itemObjects.Count - 1; i >= 0; i--)
            {
                var itemObject = itemObjects[i];
                if (itemObject == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Destroy(itemObject);
                }
                else
                {
                    DestroyImmediate(itemObject);
                }
            }

            itemObjects.Clear();
        }

    }
}
