using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameBacklogView : MonoBehaviour
    {
        private GameObject overlay;
        private RectTransform contentRoot;
        private ScrollRect scrollRect;
        private Text countText;
        private Action onClose;

        public bool IsOpen => overlay != null && overlay.activeSelf;

        public static GalgameBacklogView Create(Action closeCallback)
        {
            var go = new GameObject("DialogueBacklogCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 190;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var view = go.AddComponent<GalgameBacklogView>();
            view.onClose = closeCallback;
            view.Build();
            return view;
        }

        private void Build()
        {
            var backdrop = GalgameMenuUi.Rect("BacklogBackdrop", transform);
            GalgameMenuUi.Stretch(backdrop);
            var backdropImg = backdrop.gameObject.AddComponent<Image>();
            backdropImg.color = GalgameMenuUi.Backdrop;
            var backdropBtn = backdrop.gameObject.AddComponent<Button>();
            backdropBtn.targetGraphic = backdropImg;
            backdropBtn.onClick.AddListener(Close);
            overlay = backdrop.gameObject;

            var card = GalgameMenuUi.Rect("BacklogCard", backdrop);
            card.sizeDelta = new Vector2(1180f, 820f);
            var cardImg = card.gameObject.AddComponent<Image>();
            cardImg.color = GalgameMenuUi.Paper;
            cardImg.raycastTarget = true;
            GalgameMenuUi.AddInkBorder(card.gameObject, GalgameMenuUi.BorderInk, 3f);

            var band = GalgameMenuUi.Rect("TopBand", card);
            band.anchorMin = new Vector2(0f, 1f);
            band.anchorMax = new Vector2(1f, 1f);
            band.pivot = new Vector2(0.5f, 1f);
            band.anchoredPosition = Vector2.zero;
            band.sizeDelta = new Vector2(0f, 16f);
            band.gameObject.AddComponent<Image>().color = GalgameMenuUi.Apricot;

            GalgameMenuUi.Text("Eyebrow", card, "对 话 手 记  ·  记 忆 回 看", new Vector2(0f, 368f), new Vector2(840f, 34f), 19, GalgameMenuUi.Muted);
            GalgameMenuUi.Text("Title", card, "夏风留下的每一句话", new Vector2(0f, 322f), new Vector2(840f, 66f), 34, GalgameMenuUi.Ink);
            countText = GalgameMenuUi.Text("Count", card, "", new Vector2(0f, 276f), new Vector2(960f, 34f), 19, GalgameMenuUi.Muted);

            var viewportHolder = GalgameMenuUi.Rect("ScrollViewport", card);
            viewportHolder.anchoredPosition = new Vector2(0f, -14f);
            viewportHolder.sizeDelta = new Vector2(1060f, 520f);
            var vpImg = viewportHolder.gameObject.AddComponent<Image>();
            vpImg.color = new Color(GalgameMenuUi.PaperWarm.r, GalgameMenuUi.PaperWarm.g, GalgameMenuUi.PaperWarm.b, 0.72f);
            GalgameMenuUi.AddInkBorder(viewportHolder.gameObject, new Color(GalgameMenuUi.BorderInk.r, GalgameMenuUi.BorderInk.g, GalgameMenuUi.BorderInk.b, 0.55f), 2f);
            viewportHolder.gameObject.AddComponent<RectMask2D>();

            contentRoot = GalgameMenuUi.Rect("Content", viewportHolder);
            contentRoot.anchorMin = new Vector2(0f, 1f);
            contentRoot.anchorMax = new Vector2(1f, 1f);
            contentRoot.pivot = new Vector2(0.5f, 1f);
            contentRoot.anchoredPosition = Vector2.zero;
            contentRoot.sizeDelta = new Vector2(0f, 0f);

            var layout = contentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 22, 22);
            layout.spacing = 14f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = contentRoot.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect = viewportHolder.gameObject.AddComponent<ScrollRect>();
            scrollRect.viewport = viewportHolder;
            scrollRect.content = contentRoot;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 36f;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;

            GalgameMenuUi.Button("CloseBacklog", card, "合上手记", new Vector2(0f, -342f), new Vector2(280f, 58f), Close);
            overlay.SetActive(false);
        }

        public void Open(IReadOnlyList<GalgameHistoryLine> history)
        {
            if (overlay == null) return;
            RebuildRows(history);
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
            scrollRect.verticalNormalizedPosition = 0f;
        }

        public void Close()
        {
            if (overlay == null || !overlay.activeSelf) return;
            overlay.SetActive(false);
            onClose?.Invoke();
        }

        private void RebuildRows(IReadOnlyList<GalgameHistoryLine> history)
        {
            for (var i = contentRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(contentRoot.GetChild(i).gameObject);
            }

            if (history == null || history.Count == 0)
            {
                countText.text = "当前暂无对话记录";
                AddRow("手记提示", "推进剧情后，每一句旁白与对白都会留在这里。");
                return;
            }

            countText.text = $"共记录 {history.Count} 条对话  ·  滚轮上下浏览，按 L 或点击空白处返回";
            foreach (var line in history)
            {
                if (line == null || string.IsNullOrWhiteSpace(line.text)) continue;
                var speaker = string.IsNullOrWhiteSpace(line.speaker) || line.speaker.Trim() == "系统" ? "旁白" : line.speaker.Trim();
                AddRow(speaker, line.text);
            }
        }

        private void AddRow(string speaker, string body)
        {
            var row = GalgameMenuUi.Rect("Row", contentRoot);
            var rowBg = row.gameObject.AddComponent<Image>();
            rowBg.color = new Color(GalgameMenuUi.Paper.r, GalgameMenuUi.Paper.g, GalgameMenuUi.Paper.b, 0.94f);
            rowBg.raycastTarget = false;
            GalgameMenuUi.AddInkBorder(row.gameObject, new Color(GalgameMenuUi.BorderInk.r, GalgameMenuUi.BorderInk.g, GalgameMenuUi.BorderInk.b, 0.35f), 1.5f);

            var v = row.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(22, 22, 14, 14);
            v.spacing = 6f;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            var speakerRect = GalgameMenuUi.Rect("Speaker", row);
            var speakerText = speakerRect.gameObject.AddComponent<Text>();
            speakerText.text = speaker;
            speakerText.fontSize = 21;
            speakerText.color = speaker == "旁白" ? GalgameMenuUi.Muted : GalgameMenuUi.Accent;
            speakerText.alignment = TextAnchor.MiddleLeft;
            speakerText.raycastTarget = false;
            GalgameFontUtility.Apply(speakerText, GalgameFontRole.Bold, 1.1f);

            var bodyRect = GalgameMenuUi.Rect("Body", row);
            var bodyText = bodyRect.gameObject.AddComponent<Text>();
            bodyText.text = body;
            bodyText.fontSize = 23;
            bodyText.color = GalgameMenuUi.Ink;
            bodyText.alignment = TextAnchor.UpperLeft;
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            bodyText.raycastTarget = false;
            GalgameFontUtility.Apply(bodyText, GalgameFontRole.Regular, 1.3f);
        }
    }
}
