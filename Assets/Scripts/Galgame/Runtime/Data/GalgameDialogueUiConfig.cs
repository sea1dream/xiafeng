using System;
using UnityEngine;

namespace GalgameFramework
{
    [Serializable]
    public sealed class GalgameDialogueUiConfig
    {
        public string configVersion = "1";
        public string dialogueFrameResourcePath = "Galgame/UI/dialogue_frame";
        public string namePlateResourcePath = "Galgame/UI/name_plate";
        public float dialoguePanelHeight = 300f;
        public float dialoguePanelHorizontalInset = 120f;
        public float fallbackPanelAlpha = 0.62f;
        public float namePlateX = 340f;
        public float namePlateY = -32f;
        public float namePlateWidth = 190f;
        public float namePlateHeight = 54f;
        public float namePlateTextInsetX = 16f;
        public float namePlateTextInsetY = 4f;
        public int speakerFontSize = 28;
        public float bodyLeftWithPortrait = 430f;
        public float bodyLeftWithoutPortrait = 220f;
        public float bodyBottom = 88f;
        public float bodyRight = 120f;
        public float bodyTop = 112f;
        public float actionRootY = 20f;
        public float actionRootHeight = 46f;
        public int actionPaddingLeft = 260;
        public int actionPaddingRight = 90;
        public float actionSpacing = 110f;

        public static GalgameDialogueUiConfig Load(string resourcePath)
        {
            var path = string.IsNullOrWhiteSpace(resourcePath)
                ? "Galgame/Config/DialogueUiConfig"
                : resourcePath.Trim().Replace(".json", string.Empty);
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                Debug.LogWarning($"Missing dialogue UI config at Resources/{path}.json. Runtime defaults will be used.");
                return CreateDefault();
            }

            try
            {
                var parsed = JsonUtility.FromJson<GalgameDialogueUiConfig>(asset.text);
                return parsed != null ? parsed.WithDefaults() : CreateDefault();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Failed to parse dialogue UI config Resources/{path}.json. {exception.Message}");
                return CreateDefault();
            }
        }

        public static GalgameDialogueUiConfig CreateDefault()
        {
            return new GalgameDialogueUiConfig();
        }

        private GalgameDialogueUiConfig WithDefaults()
        {
            if (string.IsNullOrWhiteSpace(dialogueFrameResourcePath))
            {
                dialogueFrameResourcePath = "Galgame/UI/dialogue_frame";
            }

            if (string.IsNullOrWhiteSpace(namePlateResourcePath))
            {
                namePlateResourcePath = "Galgame/UI/name_plate";
            }

            if (dialoguePanelHeight <= 0f)
            {
                dialoguePanelHeight = 300f;
            }

            if (dialoguePanelHorizontalInset < 0f)
            {
                dialoguePanelHorizontalInset = 120f;
            }

            fallbackPanelAlpha = Mathf.Clamp01(fallbackPanelAlpha);

            if (namePlateWidth <= 0f)
            {
                namePlateWidth = 190f;
            }

            if (namePlateHeight <= 0f)
            {
                namePlateHeight = 54f;
            }

            if (speakerFontSize <= 0)
            {
                speakerFontSize = 28;
            }

            if (actionRootHeight <= 0f)
            {
                actionRootHeight = 46f;
            }

            actionPaddingLeft = Mathf.Max(0, actionPaddingLeft);
            actionPaddingRight = Mathf.Max(0, actionPaddingRight);
            return this;
        }
    }
}
