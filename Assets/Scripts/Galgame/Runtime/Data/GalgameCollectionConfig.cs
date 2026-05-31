using System;
using System.Collections.Generic;
using UnityEngine;

namespace GalgameFramework
{
    [Serializable]
    public sealed class GalgameCollectionConfig
    {
        public string configVersion = "1";
        public bool startOpen;
        public string closedPanelResourcePath = "Galgame/UI/item_collection_closed";
        public string openPanelResourcePath = "Galgame/UI/item_collection_open";
        public string itemIconResourcePath = "Galgame/Items";
        public float closedWidth = 71f;
        public float openWidth = 223f;
        public float panelHeight = 1056f;
        public float panelOffsetX;
        public float panelOffsetY;
        public float toggleCenterX = 35f;
        public float toggleCenterY;
        public float toggleWidth = 70f;
        public float toggleHeight = 170f;
        public float iconCenterX = 136f;
        public float firstIconTopY = 142f;
        public float iconSpacingY = 142f;
        public float iconSize = 82f;
        public float detailBackdropAlpha = 0.55f;
        public float detailWidth = 1280f;
        public float detailHeight = 720f;
        public int maxVisibleItems = 7;
        public GalgameCollectionItem[] items = Array.Empty<GalgameCollectionItem>();

        public static GalgameCollectionConfig Load(string resourcePath)
        {
            var path = string.IsNullOrWhiteSpace(resourcePath)
                ? "Galgame/Config/CollectionConfig"
                : resourcePath.Trim().Replace(".json", string.Empty);
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                Debug.LogWarning($"Missing collection config at Resources/{path}.json. Runtime defaults will be used.");
                return CreateDefault();
            }

            try
            {
                var parsed = JsonUtility.FromJson<GalgameCollectionConfig>(asset.text);
                return parsed != null ? parsed.WithDefaults() : CreateDefault();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Failed to parse collection config Resources/{path}.json. {exception.Message}");
                return CreateDefault();
            }
        }

        public List<GalgameCollectionItem> ResolveUnlockedItems(GalgameRuntimeState state)
        {
            var unlocked = new List<GalgameCollectionItem>();
            if (items == null)
            {
                return unlocked;
            }

            foreach (var item in items)
            {
                if (item != null && item.IsUnlocked(state))
                {
                    unlocked.Add(item);
                }
            }

            return unlocked;
        }

        public string ResolveItemIconPath(GalgameCollectionItem item)
        {
            if (item == null)
            {
                return string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(item.iconResourcePath))
            {
                return item.iconResourcePath.Trim().Replace(".png", string.Empty).Replace(".jpg", string.Empty);
            }

            if (string.IsNullOrWhiteSpace(item.iconKey))
            {
                return string.Empty;
            }

            var root = string.IsNullOrWhiteSpace(itemIconResourcePath)
                ? "Galgame/Items"
                : itemIconResourcePath.Trim().TrimEnd('/');
            return $"{root}/{item.iconKey.Trim()}";
        }

        public Vector2 ResolveItemIconSize(GalgameCollectionItem item)
        {
            var baseSize = item != null && item.iconSize > 0f ? item.iconSize : iconSize;
            var width = item != null && item.iconWidth > 0f ? item.iconWidth : baseSize;
            var height = item != null && item.iconHeight > 0f ? item.iconHeight : baseSize;
            return new Vector2(width, height);
        }

        public Vector2 ResolveItemIconOffset(GalgameCollectionItem item)
        {
            return item != null ? new Vector2(item.iconOffsetX, item.iconOffsetY) : Vector2.zero;
        }

        public Vector2 ResolveItemIconPosition(GalgameCollectionItem item, int index)
        {
            if (item != null && item.useCustomSlotPosition)
            {
                return new Vector2(item.slotX + item.iconOffsetX, -item.slotTopY + item.iconOffsetY);
            }

            var offset = ResolveItemIconOffset(item);
            return new Vector2(
                iconCenterX + offset.x,
                -firstIconTopY - iconSpacingY * index + offset.y);
        }

        private GalgameCollectionConfig WithDefaults()
        {
            if (string.IsNullOrWhiteSpace(closedPanelResourcePath))
            {
                closedPanelResourcePath = "Galgame/UI/item_collection_closed";
            }

            if (string.IsNullOrWhiteSpace(openPanelResourcePath))
            {
                openPanelResourcePath = "Galgame/UI/item_collection_open";
            }

            if (string.IsNullOrWhiteSpace(itemIconResourcePath))
            {
                itemIconResourcePath = "Galgame/Items";
            }

            if (closedWidth <= 0f)
            {
                closedWidth = 71f;
            }

            if (openWidth <= 0f)
            {
                openWidth = 223f;
            }

            if (panelHeight <= 0f)
            {
                panelHeight = 1056f;
            }

            if (toggleWidth <= 0f)
            {
                toggleWidth = 70f;
            }

            if (toggleHeight <= 0f)
            {
                toggleHeight = 170f;
            }

            if (iconSize <= 0f)
            {
                iconSize = 82f;
            }

            if (iconSpacingY <= 0f)
            {
                iconSpacingY = 142f;
            }

            if (detailWidth <= 0f)
            {
                detailWidth = 1280f;
            }

            if (detailHeight <= 0f)
            {
                detailHeight = 720f;
            }

            detailBackdropAlpha = Mathf.Clamp01(detailBackdropAlpha);

            if (maxVisibleItems <= 0)
            {
                maxVisibleItems = 7;
            }

            if (items == null)
            {
                items = Array.Empty<GalgameCollectionItem>();
            }

            foreach (var item in items)
            {
                item?.ApplyDefaults();
            }

            return this;
        }

        private static GalgameCollectionConfig CreateDefault()
        {
            return new GalgameCollectionConfig
            {
                items = Array.Empty<GalgameCollectionItem>()
            };
        }
    }

    [Serializable]
    public sealed class GalgameCollectionItem
    {
        public string id;
        public string displayName;
        public string variableName;
        public string compareOperator = "==";
        public string compareValue = "true";
        public string hideWhenVariableName;
        public string hideWhenCompareOperator = "==";
        public string hideWhenCompareValue = "true";
        public string iconKey;
        public string iconResourcePath;
        public float iconSize;
        public float iconWidth;
        public float iconHeight;
        public float iconOffsetX;
        public float iconOffsetY;
        public bool useCustomSlotPosition;
        public float slotX;
        public float slotTopY;
        public string clickSetVariableName;
        public string clickSetVariableValue = "true";
        public string clickConsumeVariableName;
        public string clickConsumeVariableValue = "true";
        public string clickConfirmText;
        public string clickConfirmYesText = "是";
        public string clickConfirmNoText = "否";
        public string detailResourcePath;
        public float detailWidth;
        public float detailHeight;

        public bool IsUnlocked(GalgameRuntimeState state)
        {
            if (!string.IsNullOrWhiteSpace(hideWhenVariableName)
                && state != null
                && state.VariableMatches(hideWhenVariableName, hideWhenCompareOperator, hideWhenCompareValue))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(variableName))
            {
                return true;
            }

            return state != null && state.VariableMatches(variableName, compareOperator, compareValue);
        }

        public void ApplyDefaults()
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = id;
            }

            if (string.IsNullOrWhiteSpace(compareOperator))
            {
                compareOperator = "==";
            }

            if (compareValue == null)
            {
                compareValue = "true";
            }

            if (string.IsNullOrWhiteSpace(hideWhenCompareOperator))
            {
                hideWhenCompareOperator = "==";
            }

            if (hideWhenCompareValue == null)
            {
                hideWhenCompareValue = "true";
            }

            if (string.IsNullOrWhiteSpace(iconKey))
            {
                iconKey = id;
            }

            if (clickSetVariableValue == null)
            {
                clickSetVariableValue = "true";
            }

            if (clickConsumeVariableValue == null)
            {
                clickConsumeVariableValue = "true";
            }

            if (string.IsNullOrWhiteSpace(clickConfirmYesText))
            {
                clickConfirmYesText = "是";
            }

            if (string.IsNullOrWhiteSpace(clickConfirmNoText))
            {
                clickConfirmNoText = "否";
            }
        }
    }
}
