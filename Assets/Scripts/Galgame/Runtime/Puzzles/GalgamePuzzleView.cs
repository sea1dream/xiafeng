using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    /// <summary>
    /// Two diegetic memory puzzles styled in the original hand-drawn campus aesthetic:
    /// - Chapter 3: Keepsake memory lamp box on the sunlit library basement archive desk.
    /// - Chapter 6: Polaroid photo timeline pinned to the sunlit school corridor bulletin board.
    /// </summary>
    public sealed class GalgamePuzzleView : MonoBehaviour
    {
        private static readonly Color WoodBackdrop = new Color(0.76f, 0.59f, 0.42f);
        private static readonly Color CorridorBackdrop = new Color(0.95f, 0.90f, 0.80f);
        private static readonly Color LampPlaqueIdle = new Color(0.957f, 0.902f, 0.796f, 0.96f);
        private static readonly Color LampPlaqueLit = new Color(1.000f, 0.949f, 0.804f, 0.99f);
        private static readonly Color LampBorderIdle = new Color(0.455f, 0.318f, 0.227f, 0.92f);
        private static readonly Color LampBorderLit = new Color(0.855f, 0.545f, 0.184f, 1f);
        private static readonly Color LampError = new Color(0.835f, 0.427f, 0.337f, 1f);
        private static readonly Color LampIconUnlitTint = new Color(0.78f, 0.72f, 0.65f, 0.84f);
        private static readonly Color PhotoCardPaper = new Color(0.996f, 0.984f, 0.953f, 1f);
        private static readonly Color PhotoBorderIdle = new Color(0.365f, 0.251f, 0.184f, 0.82f);
        private static readonly Color PhotoBorderSelected = new Color(0.875f, 0.541f, 0.173f, 1f);
        private static readonly Color PhotoBorderSolved = new Color(0.424f, 0.612f, 0.376f, 1f);
        private static readonly Color PhotoTapeWarm = new Color(0.957f, 0.839f, 0.678f, 0.82f);
        private static readonly Color PhotoTapePink = new Color(0.953f, 0.784f, 0.761f, 0.82f);
        private static readonly Color PhotoTapeBlue = new Color(0.773f, 0.878f, 0.941f, 0.82f);
        private static readonly Color BadgeIdleBg = new Color(0.882f, 0.812f, 0.706f, 0.92f);
        private static readonly Color BadgeLitBg = new Color(0.855f, 0.545f, 0.184f, 0.96f);
        private static readonly Color BadgeErrorBg = new Color(0.788f, 0.376f, 0.302f, 0.96f);
        private static readonly Color BadgeOkBg = new Color(0.388f, 0.576f, 0.365f, 0.95f);
        private static readonly string[] StepNumerals = { "①", "②", "③", "④", "⑤", "⑥" };
        private static readonly float[] PhotoTilts = { -1.3f, 0.8f, -0.9f, 1.1f, -0.6f, 1.2f, -1.0f, 0.7f, -1.1f };

        private GalgameController controller;
        private GalgameRuntimeState state;
        private Action completed;
        private Action changed;
        private bool lamps;
        private MemoryLampPuzzle lampState;
        private MemoryTimelinePuzzle timelineState;
        private int selected = -1;
        private int hintLevel;
        private string undoOrder;

        private Image outerBackdrop;
        private RectTransform safeArea;
        private RectTransform stageFrame;
        private Image stageArt;
        private GameObject lampBoard;
        private GameObject photoBoard;
        private RectTransform headerRect;
        private Text headerTitle;
        private Text headerSub;
        private RectTransform noteRect;
        private Text noteEyebrow;
        private Text detailTitle;
        private Text detail;
        private Text counter;
        private RectTransform feedbackPill;
        private Text feedback;

        private readonly Button[] lampButtons = new Button[6];
        private readonly Image[] lampFrames = new Image[6];
        private readonly Image[] lampIcons = new Image[6];
        private readonly Image[] lampBadgeBgs = new Image[6];
        private readonly Text[] lampBadges = new Text[6];
        private readonly Text[] lampCaptions = new Text[6];
        private readonly Image[] sequencePips = new Image[6];
        private readonly Text[] sequenceLabels = new Text[6];

        private readonly RectTransform[] photoCards = new RectTransform[9];
        private readonly Vector2[] photoBasePositions = new Vector2[9];
        private readonly Button[] photoButtons = new Button[9];
        private readonly Image[] photos = new Image[9];
        private readonly Image[] photoBorders = new Image[9];
        private readonly Text[] photoNames = new Text[9];
        private readonly Image[] photoStatusBgs = new Image[9];
        private readonly Text[] photoStatusLabels = new Text[9];

        private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private float flashTime;
        private int flashingLamp = -1;
        private bool showErrors;
        private Rect lastSafeArea;
        private int lastWidth;
        private int lastHeight;
        private Vector2 lastCanvasSize;

        private string Key => lamps ? MemoryPuzzleContent.LampsKey : MemoryPuzzleContent.TimelineKey;
        private bool CanInteract => gameObject.activeInHierarchy && controller != null && !controller.IsSessionPaused;

        public string PuzzleId { get; private set; }
        public bool IsSolved => lamps ? lampState != null && lampState.IsSolved : timelineState != null && timelineState.IsSolved;
        public string SerializedProgress => lamps ? lampState.Serialize() : timelineState.Serialize();
        public Button[] CellButtons => lamps ? lampButtons : photoButtons;
        public Image[] LampIconImages => lampIcons;
        public Image[] PhotoImages => photos;
        public Sprite CurrentStageSprite => stageArt != null ? stageArt.sprite : null;
        public Button ConfirmButton { get; private set; }
        public Button UndoButton { get; private set; }
        public Button ResetButton { get; private set; }
        public Button HintButton { get; private set; }

        public static GalgamePuzzleView Create(GalgameController owner)
        {
            var go = new GameObject("MemoryPuzzleCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var view = go.AddComponent<GalgamePuzzleView>();
            view.controller = owner;
            view.Build();
            go.SetActive(false);
            return view;
        }

        public void Show(string id, GalgameRuntimeState runtimeState, Action onCompleted, Action onChanged)
        {
            if (id != "lamps" && id != "timeline") throw new ArgumentException("Unknown memory puzzle: " + id);
            PuzzleId = id;
            lamps = id == "lamps";
            state = runtimeState;
            completed = onCompleted;
            changed = onChanged;
            lampState = new MemoryLampPuzzle(state.GetVariable(MemoryPuzzleContent.LampsKey));
            timelineState = new MemoryTimelinePuzzle(state.GetVariable(MemoryPuzzleContent.TimelineKey));
            hintLevel = Mathf.Clamp(ReadInt(Key + "_hint", 0), 0, 3);
            selected = lamps ? -1 : Mathf.Clamp(ReadInt(Key + "_selected", -1), -1, 8);
            undoOrder = state.GetVariable(Key + "_undo");
            flashingLamp = -1;
            showErrors = false;
            flashTime = 0;

            gameObject.SetActive(true);
            ApplyScenePresentation();
            lampBoard.SetActive(lamps);
            photoBoard.SetActive(!lamps);

            headerTitle.text = lamps ? "图书馆地下室 · 记忆灯阵" : "教学楼走廊 · 照片时间线";
            headerSub.text = lamps
                ? "按共同经历的先后，依次点亮铁盒里的六枚灯牌"
                : "点选两张照片交换位置，从左到右、从上到下排回那个夏天";
            noteEyebrow.text = lamps ? "铁 盒 刻 字" : "照 片 背 面";
            detailTitle.text = lamps ? "共同走过的顺序" : "线索手记";
            detail.text = lamps
                ? "画笔让我们相遇，蝴蝶陪在身旁。\n酸奶是日常，星星是约定。\n胶囊收好秘密，夏风替你等待。"
                : MemoryPuzzleContent.TimelineHints[0];
            if (!lamps && selected >= 0) DescribePhoto(timelineState.Order[selected]);
            feedback.text = IsSolved ? SuccessText() : lamps
                ? (lampState.Count == 0 ? "第一盏灯，留给最初的相遇。" : "记忆亮起了。接下来，是「" + MemoryLampPuzzle.Stages[lampState.Count] + "」。")
                : "点击任意照片可阅读背面的字，再点另一张即可交换位置。";

            Refresh();
            Remember();
            FitLayout(true);
        }

        public void Hide()
        {
            completed = null;
            changed = null;
            gameObject.SetActive(false);
        }

        private void ApplyScenePresentation()
        {
            outerBackdrop.color = lamps ? WoodBackdrop : CorridorBackdrop;
            var stageSprite = LoadCachedSprite(lamps ? MemoryPuzzleContent.LampsStageArt : MemoryPuzzleContent.TimelineStageArt)
                ?? LoadCachedSprite(lamps ? "Backgrounds/basement_archive" : "Backgrounds/corridor");
            stageArt.sprite = stageSprite;
            stageArt.color = Color.white;

            if (lamps)
            {
                // Align cleanly with lamps_box_stage.png: keep top-left ivy leaves and bottom-right brass key unobstructed.
                headerRect.anchoredPosition = new Vector2(-286, 466);
                headerRect.sizeDelta = new Vector2(880, 96);
                noteRect.anchoredPosition = new Vector2(565, -18);
                noteRect.sizeDelta = new Vector2(536, 748);
                feedbackPill.anchoredPosition = new Vector2(-372, -464);
                feedbackPill.sizeDelta = new Vector2(870, 52);
                LayoutNoteControls(true);
            }
            else
            {
                // Align cleanly with timeline_board_stage.png: corridor corkboard + right pinned memo sheet.
                headerRect.anchoredPosition = new Vector2(-281, 424);
                headerRect.sizeDelta = new Vector2(948, 96);
                noteRect.anchoredPosition = new Vector2(530, 2);
                noteRect.sizeDelta = new Vector2(464, 620);
                feedbackPill.anchoredPosition = new Vector2(-281, -386);
                feedbackPill.sizeDelta = new Vector2(948, 52);
                LayoutNoteControls(false);
            }
        }

        private void LayoutNoteControls(bool tallSheet)
        {
            var innerW = tallSheet ? 446f : 392f;
            var halfW = (innerW - 18f) * 0.5f;
            var halfOffset = (halfW + 18f) * 0.5f;
            var btnH = tallSheet ? 54f : 48f;

            PositionRect(noteEyebrow.rectTransform, new Vector2(0, tallSheet ? 324 : 268), new Vector2(innerW, 30));
            PositionRect(detailTitle.rectTransform, new Vector2(0, tallSheet ? 270 : 222), new Vector2(innerW, 54));
            PositionRect(detail.rectTransform, new Vector2(0, tallSheet ? 112 : 84), new Vector2(innerW, tallSheet ? 236 : 196));
            detail.fontSize = tallSheet ? 24 : 22;
            PositionRect(counter.rectTransform, new Vector2(0, tallSheet ? -44 : -42), new Vector2(innerW, 36));
            PositionRect((RectTransform)HintButton.transform, new Vector2(0, tallSheet ? -108 : -96), new Vector2(innerW, btnH));
            PositionRect((RectTransform)UndoButton.transform, new Vector2(-halfOffset, tallSheet ? -176 : -156), new Vector2(halfW, btnH));
            PositionRect((RectTransform)ResetButton.transform, new Vector2(halfOffset, tallSheet ? -176 : -156), new Vector2(halfW, btnH));
            PositionRect((RectTransform)ConfirmButton.transform, new Vector2(0, tallSheet ? -248 : -220), new Vector2(innerW, btnH + 4f));
        }

        private void Build()
        {
            var backdrop = GalgameMenuUi.Rect("Backdrop", transform);
            GalgameMenuUi.Stretch(backdrop);
            outerBackdrop = backdrop.gameObject.AddComponent<Image>();
            outerBackdrop.color = WoodBackdrop;

            safeArea = GalgameMenuUi.Rect("SafeArea", transform);
            GalgameMenuUi.Stretch(safeArea);

            // Both the 1920x1080 illustrated stage and interactive controls live inside stageFrame so
            // plaques and Polaroids stay locked to the brass box / corkboard across 16:9 and 4:3 displays.
            stageFrame = GalgameMenuUi.Rect("PuzzleStageFrame", safeArea);
            stageFrame.sizeDelta = new Vector2(1920, 1080);

            var artRect = GalgameMenuUi.Rect("StageArt", stageFrame);
            GalgameMenuUi.Stretch(artRect);
            stageArt = artRect.gameObject.AddComponent<Image>();
            stageArt.raycastTarget = false;
            stageArt.preserveAspect = false;

            headerRect = CreateFramedCard("HeaderPlaque", stageFrame, new Vector2(880, 96),
                new Color(GalgameMenuUi.Paper.r, GalgameMenuUi.Paper.g, GalgameMenuUi.Paper.b, 0.92f), GalgameMenuUi.BorderInk, 2f);
            headerTitle = GalgameMenuUi.Text("Title", headerRect, "", new Vector2(0, 18), new Vector2(840, 52), 30, GalgameMenuUi.Ink);
            headerTitle.verticalOverflow = VerticalWrapMode.Overflow;
            GalgameFontUtility.Apply(headerTitle, GalgameFontRole.Heavy, 1.05f);
            headerSub = GalgameMenuUi.Text("Sub", headerRect, "", new Vector2(0, -24), new Vector2(840, 36), 20, GalgameMenuUi.Muted);
            headerSub.verticalOverflow = VerticalWrapMode.Overflow;

            BuildLampBoard();
            BuildPhotoBoard();
            BuildNoteSheet();

            feedbackPill = CreateFramedCard("FeedbackPill", stageFrame, new Vector2(870, 52),
                new Color(GalgameMenuUi.Paper.r, GalgameMenuUi.Paper.g, GalgameMenuUi.Paper.b, 0.94f), GalgameMenuUi.BorderInk, 2f);
            feedback = GalgameMenuUi.Text("Feedback", feedbackPill, "", Vector2.zero, new Vector2(840, 44), 21, GalgameMenuUi.Ink);
            feedback.verticalOverflow = VerticalWrapMode.Overflow;
            GalgameFontUtility.Apply(feedback, GalgameFontRole.Bold, 1.05f);
        }

        private void BuildLampBoard()
        {
            lampBoard = GalgameMenuUi.Rect("LampBoard", stageFrame).gameObject;
            ((RectTransform)lampBoard.transform).sizeDelta = new Vector2(1920, 1080);

            // Compact 6-stage sequence ribbon along the upper inner tray of lamps_box_stage.png.
            for (var i = 0; i < 6; i++)
            {
                var pipRect = GalgameMenuUi.Rect("SequencePip" + i, lampBoard.transform);
                pipRect.anchoredPosition = new Vector2(-680 + i * 138, 258);
                pipRect.sizeDelta = new Vector2(126, 38);
                var pipBg = pipRect.gameObject.AddComponent<Image>();
                pipBg.color = BadgeIdleBg;
                pipBg.raycastTarget = false;
                GalgameMenuUi.AddInkBorder(pipRect.gameObject, LampBorderIdle, 1.5f);
                sequencePips[i] = pipBg;
                sequenceLabels[i] = GalgameMenuUi.Text("Label", pipRect, StepNumerals[i] + " " + MemoryLampPuzzle.Stages[i], Vector2.zero, new Vector2(118, 32), 19, GalgameMenuUi.Ink);
                GalgameFontUtility.Apply(sequenceLabels[i], GalgameFontRole.Bold, 1f);
            }

            // 3x2 hand-drawn brass-rimmed keepsake lamp plaques centered inside the recessed tray.
            for (var i = 0; i < 6; i++)
            {
                var index = i;
                var pos = new Vector2(-618 + i % 3 * 284, 94 - i / 3 * 264);
                var frameRect = GalgameMenuUi.Rect("LampFrame" + i, lampBoard.transform);
                frameRect.anchoredPosition = pos;
                frameRect.sizeDelta = new Vector2(268, 246);
                var frameImg = frameRect.gameObject.AddComponent<Image>();
                frameImg.color = LampBorderIdle;
                frameImg.raycastTarget = false;
                lampFrames[i] = frameImg;

                var buttonRect = GalgameMenuUi.Rect("Lamp" + i, frameRect);
                buttonRect.anchoredPosition = Vector2.zero;
                buttonRect.sizeDelta = new Vector2(256, 234);
                var buttonImg = buttonRect.gameObject.AddComponent<Image>();
                buttonImg.color = LampPlaqueIdle;
                var button = buttonRect.gameObject.AddComponent<Button>();
                button.targetGraphic = buttonImg;
                var colors = button.colors;
                colors.highlightedColor = new Color(1.03f, 1.01f, 0.96f);
                colors.pressedColor = new Color(0.93f, 0.87f, 0.78f);
                button.colors = colors;
                button.onClick.AddListener(() => SelectLamp(index));
                lampButtons[i] = button;

                var badgeRect = GalgameMenuUi.Rect("StepBadge", buttonRect);
                badgeRect.anchoredPosition = new Vector2(0, 92);
                badgeRect.sizeDelta = new Vector2(194, 30);
                var badgeBg = badgeRect.gameObject.AddComponent<Image>();
                badgeBg.color = BadgeIdleBg;
                badgeBg.raycastTarget = false;
                lampBadgeBgs[i] = badgeBg;
                lampBadges[i] = GalgameMenuUi.Text("Step", badgeRect, "未点亮", Vector2.zero, new Vector2(186, 28), 18, GalgameMenuUi.Ink);
                GalgameFontUtility.Apply(lampBadges[i], GalgameFontRole.Bold, 1f);

                var iconRect = GalgameMenuUi.Rect("LampIcon", buttonRect);
                iconRect.anchoredPosition = new Vector2(0, 8);
                iconRect.sizeDelta = new Vector2(144, 144);
                var iconImage = iconRect.gameObject.AddComponent<Image>();
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                iconImage.sprite = LoadCachedSprite(MemoryPuzzleContent.LampIcons[i]);
                lampIcons[i] = iconImage;

                var caption = GalgameMenuUi.Text("Caption", buttonRect, MemoryLampPuzzle.Names[i], new Vector2(0, -88), new Vector2(236, 48), 28, GalgameMenuUi.Ink);
                caption.verticalOverflow = VerticalWrapMode.Overflow;
                GalgameFontUtility.Apply(caption, GalgameFontRole.Heavy, 1f);
                lampCaptions[i] = caption;
            }
        }

        private void BuildPhotoBoard()
        {
            photoBoard = GalgameMenuUi.Rect("PhotoBoard", stageFrame).gameObject;
            ((RectTransform)photoBoard.transform).sizeDelta = new Vector2(1920, 1080);
            var tapes = new[] { PhotoTapeWarm, PhotoTapePink, PhotoTapeBlue };

            // 3x3 Polaroid photo cards pinned inside the wooden corkboard of timeline_board_stage.png.
            for (var i = 0; i < 9; i++)
            {
                var slot = i;
                var pos = new Vector2(-565 + i % 3 * 284, 206 - i / 3 * 190);
                photoBasePositions[i] = pos;

                var border = GalgameMenuUi.Rect("PhotoBorder" + i, photoBoard.transform);
                border.anchoredPosition = pos;
                border.sizeDelta = new Vector2(268, 180);
                var borderImg = border.gameObject.AddComponent<Image>();
                borderImg.color = PhotoBorderIdle;
                borderImg.raycastTarget = false;
                photoBorders[i] = borderImg;
                photoCards[i] = border;

                var buttonRect = GalgameMenuUi.Rect("Photo" + i, border);
                buttonRect.anchoredPosition = Vector2.zero;
                buttonRect.sizeDelta = new Vector2(258, 170);
                var cardImg = buttonRect.gameObject.AddComponent<Image>();
                cardImg.color = PhotoCardPaper;
                var button = buttonRect.gameObject.AddComponent<Button>();
                button.targetGraphic = cardImg;
                var colors = button.colors;
                colors.highlightedColor = new Color(1.02f, 1.00f, 0.96f);
                colors.pressedColor = new Color(0.94f, 0.89f, 0.82f);
                button.colors = colors;
                button.onClick.AddListener(() => SelectPhoto(slot));
                photoButtons[i] = button;

                // Exact 16:9 photo window (222x125) inside the Polaroid card.
                var photoRect = GalgameMenuUi.Rect("Photograph", buttonRect);
                photoRect.anchoredPosition = new Vector2(0, 14);
                photoRect.sizeDelta = new Vector2(222, 124);
                var photoImg = photoRect.gameObject.AddComponent<Image>();
                photoImg.preserveAspect = false;
                photoImg.raycastTarget = false;
                photoImg.color = Color.white;
                GalgameMenuUi.AddInkBorder(photoRect.gameObject, new Color(0.36f, 0.25f, 0.18f, 0.45f), 1f);
                photos[i] = photoImg;

                // Subtle hand-drawn masking tape accent at top center (non-raycast).
                var tapeRect = GalgameMenuUi.Rect("MaskingTape", buttonRect);
                tapeRect.anchoredPosition = new Vector2(0, 81);
                tapeRect.sizeDelta = new Vector2(58, 15);
                var tapeImg = tapeRect.gameObject.AddComponent<Image>();
                tapeImg.color = tapes[i % tapes.Length];
                tapeImg.raycastTarget = false;

                var tag = GalgameMenuUi.Rect("PositionTag", buttonRect);
                tag.anchoredPosition = new Vector2(-100, 66);
                tag.sizeDelta = new Vector2(36, 26);
                var tagImg = tag.gameObject.AddComponent<Image>();
                tagImg.color = GalgameMenuUi.Ink;
                tagImg.raycastTarget = false;
                var tagLabel = GalgameMenuUi.Text("Position", tag, (i + 1).ToString("00"), Vector2.zero, new Vector2(36, 26), 16, GalgameMenuUi.Paper);
                GalgameFontUtility.Apply(tagLabel, GalgameFontRole.Bold, 1f);

                var statusRect = GalgameMenuUi.Rect("StatusTag", buttonRect);
                statusRect.anchoredPosition = new Vector2(76, 66);
                statusRect.sizeDelta = new Vector2(72, 26);
                var statusBg = statusRect.gameObject.AddComponent<Image>();
                statusBg.color = BadgeLitBg;
                statusBg.raycastTarget = false;
                photoStatusBgs[i] = statusBg;
                photoStatusLabels[i] = GalgameMenuUi.Text("StatusText", statusRect, "", Vector2.zero, new Vector2(70, 24), 15, GalgameMenuUi.Paper);
                GalgameFontUtility.Apply(photoStatusLabels[i], GalgameFontRole.Bold, 1f);
                statusRect.gameObject.SetActive(false);

                photoNames[i] = GalgameMenuUi.Text("Caption", buttonRect, "", new Vector2(0, -64), new Vector2(240, 34), 20, GalgameMenuUi.Ink);
                GalgameFontUtility.Apply(photoNames[i], GalgameFontRole.Bold, 1f);
            }
        }

        private void BuildNoteSheet()
        {
            // Sits directly over the illustrated cream paper sheet on the right of each stage backdrop.
            noteRect = GalgameMenuUi.Rect("ClueCard", stageFrame);
            noteRect.anchoredPosition = new Vector2(565, -18);
            noteRect.sizeDelta = new Vector2(536, 748);
            var scrim = noteRect.gameObject.AddComponent<Image>();
            scrim.color = new Color(GalgameMenuUi.Paper.r, GalgameMenuUi.Paper.g, GalgameMenuUi.Paper.b, 0.32f);
            scrim.raycastTarget = false;

            noteEyebrow = GalgameMenuUi.Text("NoteEyebrow", noteRect, "", new Vector2(0, 324), new Vector2(440, 34), 19, GalgameMenuUi.Muted);
            noteEyebrow.verticalOverflow = VerticalWrapMode.Overflow;
            GalgameFontUtility.Apply(noteEyebrow, GalgameFontRole.Bold, 1f);
            detailTitle = GalgameMenuUi.Text("DetailTitle", noteRect, "", new Vector2(0, 270), new Vector2(440, 56), 29, GalgameMenuUi.Ink);
            detailTitle.verticalOverflow = VerticalWrapMode.Overflow;
            GalgameFontUtility.Apply(detailTitle, GalgameFontRole.Heavy, 1.05f);
            detail = GalgameMenuUi.Text("Detail", noteRect, "", new Vector2(0, 112), new Vector2(440, 236), 24, GalgameMenuUi.Ink, TextAnchor.MiddleLeft);
            GalgameFontUtility.Apply(detail, GalgameFontRole.Regular, 1.28f);
            counter = GalgameMenuUi.Text("Progress", noteRect, "", new Vector2(0, -44), new Vector2(440, 38), 20, GalgameMenuUi.Muted);
            counter.verticalOverflow = VerticalWrapMode.Overflow;
            GalgameFontUtility.Apply(counter, GalgameFontRole.Bold, 1f);

            HintButton = GalgameMenuUi.SoftButton("Hint", noteRect, "读一条提示", new Vector2(0, -108), new Vector2(446, 54), ShowHint);
            UndoButton = GalgameMenuUi.SoftButton("Undo", noteRect, "退回一步", new Vector2(-116, -176), new Vector2(214, 54), Undo);
            ResetButton = GalgameMenuUi.SoftButton("Reset", noteRect, "重新整理", new Vector2(116, -176), new Vector2(214, 54), ResetPuzzle);
            ConfirmButton = GalgameMenuUi.Button("ConfirmPuzzle", noteRect, "", new Vector2(0, -248), new Vector2(446, 58), Confirm);
        }

        private void SelectLamp(int index)
        {
            if (!CanInteract || !lamps || IsSolved) return;
            var result = lampState.Select(index);
            if (result == LampSelection.AlreadyLit)
            {
                feedback.text = "这段记忆已经亮起。接着往前走吧。";
                return;
            }
            if (result == LampSelection.Wrong)
            {
                flashingLamp = index;
                flashTime = 0.7f;
                feedback.text = "这段记忆还没到来。已经亮起的灯，会等你。";
                detailTitle.text = "接下来，想一想「" + MemoryLampPuzzle.Stages[lampState.Count] + "」";
                detail.text = MemoryPuzzleContent.LampMemories[lampState.Count];
                controller.audioService?.PlaySfx("page_turn");
            }
            else
            {
                flashingLamp = -1;
                flashTime = 0;
                detailTitle.text = MemoryLampPuzzle.Stages[Mathf.Max(0, lampState.Count - 1)] + " · " + MemoryLampPuzzle.Names[index];
                detail.text = MemoryPuzzleContent.LampMemories[Mathf.Max(0, lampState.Count - 1)];
                feedback.text = IsSolved ? SuccessText() : "记忆亮起了。下一段，是「" + MemoryLampPuzzle.Stages[lampState.Count] + "」。";
                controller.audioService?.PlaySfx(IsSolved ? "collect" : "ui_click");
            }
            Refresh();
            Remember();
        }

        private void SelectPhoto(int slot)
        {
            if (!CanInteract || lamps) return;
            showErrors = false;
            if (selected == slot)
            {
                selected = -1;
                feedback.text = "已取消选中。点选照片阅读背面，再点另一张交换。";
            }
            else if (selected < 0)
            {
                selected = slot;
                DescribePhoto(timelineState.Order[slot]);
                feedback.text = "已选中第 " + (slot + 1) + " 张照片；再点另一张交换，再点自己取消。";
            }
            else
            {
                undoOrder = timelineState.Serialize();
                timelineState.Swap(selected, slot);
                selected = -1;
                feedback.text = IsSolved ? SuccessText() : "照片换好了位置。读读背面的字，让前因后果连起来。";
                controller.audioService?.PlaySfx(IsSolved ? "collect" : "page_turn");
            }
            Refresh();
            Remember();
        }

        private void DescribePhoto(int tile)
        {
            detailTitle.text = MemoryPuzzleContent.TimelineTitles[tile];
            detail.text = MemoryPuzzleContent.TimelineNotes[tile];
        }

        private void ShowHint()
        {
            if (!CanInteract) return;
            hintLevel = Mathf.Min(3, hintLevel + 1);
            detailTitle.text = IsSolved ? "可以继续往前走了" : "给记忆一点时间";
            detail.text = lamps ? MemoryPuzzleContent.LampMemories[Mathf.Min(5, lampState.Count)] : MemoryPuzzleContent.TimelineHints[hintLevel];
            feedback.text = lamps ? "灯牌上的物件，和你们的经历一一对应。" : "提示只帮助整理线索；照片仍由你亲手放好。";
            Remember();
        }

        private void Undo()
        {
            if (!CanInteract) return;
            flashingLamp = -1;
            flashTime = 0;
            if (lamps) lampState.Undo();
            else if (!string.IsNullOrEmpty(undoOrder)) { timelineState = new MemoryTimelinePuzzle(undoOrder); undoOrder = ""; }
            selected = -1;
            showErrors = false;
            feedback.text = "已退回上一步。慢慢来，夏天还很长。";
            Refresh();
            Remember();
        }

        private void ResetPuzzle()
        {
            if (!CanInteract) return;
            flashingLamp = -1;
            flashTime = 0;
            if (lamps) lampState.Reset();
            else { undoOrder = timelineState.Serialize(); timelineState.Reset(); }
            selected = -1;
            showErrors = false;
            feedback.text = lamps ? "灯阵已复原。先找到最初的相遇。" : "照片已重新铺开，刚才的排列可以退回。";
            Refresh();
            Remember();
        }

        private void Confirm()
        {
            if (!CanInteract) return;
            if (!IsSolved)
            {
                if (lamps) return;
                showErrors = true;
                selected = -1;
                feedback.text = "有 " + (9 - timelineState.CorrectCount) + " 张照片还没归位；已标出「待调」的位置。";
                detailTitle.text = "再读一遍背面的字";
                detail.text = MemoryPuzzleContent.TimelineHints[Mathf.Max(1, hintLevel)];
                Refresh();
                Remember();
                return;
            }
            var callback = completed;
            completed = null;
            callback?.Invoke();
        }

        private string SuccessText() => lamps
            ? "六盏灯连成了路。铁盒里，传来轻轻的一声响。"
            : "九张照片终于连成同一个夏天。原来，失忆不是从车祸开始。";

        private void Refresh()
        {
            if (lamps)
            {
                for (var i = 0; i < 6; i++)
                {
                    var step = -1;
                    for (var j = 0; j < lampState.Count; j++) if (lampState.Lit[j] == i) step = j;
                    var isLit = step >= 0;
                    lampFrames[i].color = isLit ? LampBorderLit : LampBorderIdle;
                    lampButtons[i].image.color = isLit ? LampPlaqueLit : LampPlaqueIdle;
                    lampIcons[i].color = isLit ? Color.white : LampIconUnlitTint;
                    lampBadgeBgs[i].color = isLit ? BadgeLitBg : BadgeIdleBg;
                    lampBadges[i].color = isLit ? GalgameMenuUi.Paper : GalgameMenuUi.Muted;
                    lampBadges[i].text = isLit ? StepNumerals[step] + " " + MemoryLampPuzzle.Stages[step] : "未点亮";
                    lampCaptions[i].color = isLit ? GalgameMenuUi.Ink : GalgameMenuUi.Muted;

                    var reached = i < lampState.Count;
                    sequencePips[i].color = reached ? BadgeLitBg : BadgeIdleBg;
                    sequenceLabels[i].color = reached ? GalgameMenuUi.Paper : GalgameMenuUi.Muted;
                }
                counter.text = "已点亮 " + lampState.Count + " / 6 段记忆";
                UndoButton.interactable = lampState.Count > 0;
            }
            else
            {
                for (var i = 0; i < 9; i++)
                {
                    var tile = timelineState.Order[i];
                    photos[i].sprite = LoadCachedSprite(MemoryPuzzleContent.TimelinePhotos[tile]);
                    photoNames[i].text = MemoryPuzzleContent.TimelineTitles[tile];

                    var isSelected = selected == i;
                    var isCorrect = tile == i;
                    photoCards[i].anchoredPosition = photoBasePositions[i] + (isSelected ? new Vector2(0, 6) : Vector2.zero);
                    photoCards[i].localScale = isSelected ? Vector3.one * 1.03f : Vector3.one;
                    photoCards[i].localEulerAngles = new Vector3(0, 0, IsSolved || isSelected ? 0f : PhotoTilts[i]);
                    if (isSelected) photoCards[i].SetAsLastSibling();

                    if (IsSolved)
                    {
                        photoBorders[i].color = PhotoBorderSolved;
                        SetPhotoStatus(i, true, "已归位", BadgeOkBg);
                    }
                    else if (isSelected)
                    {
                        photoBorders[i].color = PhotoBorderSelected;
                        SetPhotoStatus(i, true, "已选中", BadgeLitBg);
                    }
                    else if (showErrors)
                    {
                        photoBorders[i].color = isCorrect ? PhotoBorderSolved : LampError;
                        SetPhotoStatus(i, true, isCorrect ? "已归位" : "待调整", isCorrect ? BadgeOkBg : BadgeErrorBg);
                    }
                    else
                    {
                        photoBorders[i].color = PhotoBorderIdle;
                        SetPhotoStatus(i, false, "", BadgeIdleBg);
                    }
                }
                counter.text = IsSolved ? "九段记忆，已经归位" : "阅读背面 · 交换照片 · 检查顺序";
                UndoButton.interactable = !string.IsNullOrEmpty(undoOrder);
            }

            ConfirmButton.interactable = !lamps || IsSolved;
            ConfirmButton.image.color = IsSolved ? GalgameMenuUi.Accent : GalgameMenuUi.Ink;
            ConfirmButton.GetComponentInChildren<Text>().text = IsSolved ? "收好记忆，继续" : lamps ? "等待六盏灯亮起" : "检查时间线";
        }

        private void SetPhotoStatus(int slot, bool visible, string label, Color background)
        {
            var statusObject = photoStatusBgs[slot].gameObject;
            statusObject.SetActive(visible);
            if (!visible) return;
            photoStatusBgs[slot].color = background;
            photoStatusLabels[slot].text = label;
        }

        private Sprite LoadCachedSprite(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return null;
            if (spriteCache.TryGetValue(relativePath, out var cached) && cached != null) return cached;
            var loaded = Resources.Load<Sprite>("Galgame/" + relativePath);
            if (loaded != null) spriteCache[relativePath] = loaded;
            return loaded;
        }

        private void Remember()
        {
            state.SetVariable(Key, SerializedProgress);
            state.SetVariable(Key + "_selected", selected.ToString());
            state.SetVariable(Key + "_hint", hintLevel.ToString());
            state.SetVariable(Key + "_undo", undoOrder ?? "");
            changed?.Invoke();
        }

        private int ReadInt(string key, int fallback) => int.TryParse(state.GetVariable(key), out var value) ? value : fallback;

        private void Update()
        {
            var canvasSize = ((RectTransform)transform).rect.size;
            if (Screen.safeArea != lastSafeArea || Screen.width != lastWidth || Screen.height != lastHeight || canvasSize != lastCanvasSize)
            {
                FitLayout(false);
            }

            if (flashTime <= 0 || flashingLamp < 0) return;
            flashTime -= Time.deltaTime;
            var t = Mathf.Clamp01(flashTime / 0.7f);
            if (lamps)
            {
                lampFrames[flashingLamp].color = Color.Lerp(LampBorderIdle, LampError, t);
                lampButtons[flashingLamp].image.color = Color.Lerp(LampPlaqueIdle, new Color(0.98f, 0.84f, 0.80f), t);
            }
            if (flashTime <= 0)
            {
                flashingLamp = -1;
                Refresh();
            }
        }

        private void FitLayout(bool force)
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var canvasRect = (RectTransform)transform;
            var canvasSize = canvasRect.rect.size;
            if (!force && Screen.safeArea == lastSafeArea && Screen.width == lastWidth && Screen.height == lastHeight && canvasSize == lastCanvasSize) return;
            lastSafeArea = Screen.safeArea;
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            lastCanvasSize = canvasSize;
            safeArea.anchorMin = new Vector2(lastSafeArea.xMin / lastWidth, lastSafeArea.yMin / lastHeight);
            safeArea.anchorMax = new Vector2(lastSafeArea.xMax / lastWidth, lastSafeArea.yMax / lastHeight);
            LayoutRebuilder.ForceRebuildLayoutImmediate(safeArea);
            var safeW = safeArea.rect.width > 0f ? safeArea.rect.width : canvasSize.x;
            var safeH = safeArea.rect.height > 0f ? safeArea.rect.height : canvasSize.y;
            var scale = Mathf.Min(1f, safeW / 1920f, safeH / 1080f);
            stageFrame.localScale = Vector3.one * Mathf.Max(0.1f, scale);
        }

        private static RectTransform CreateFramedCard(string name, Transform parent, Vector2 size, Color fill, Color border, float borderThickness)
        {
            var outer = GalgameMenuUi.Rect(name, parent);
            outer.sizeDelta = size;
            var outerImg = outer.gameObject.AddComponent<Image>();
            outerImg.color = border;
            outerImg.raycastTarget = false;

            var inner = GalgameMenuUi.Rect("Fill", outer);
            GalgameMenuUi.Stretch(inner);
            inner.offsetMin = new Vector2(borderThickness, borderThickness);
            inner.offsetMax = new Vector2(-borderThickness, -borderThickness);
            var innerImg = inner.gameObject.AddComponent<Image>();
            innerImg.color = fill;
            innerImg.raycastTarget = false;
            return outer;
        }

        private static void PositionRect(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
