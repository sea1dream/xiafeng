using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public static class GalgameGalleryCatalog
    {
        private const string UnlockedCgsPrefKey = "xiafeng_gallery_unlocked_cgs_v1";
        private const string UnlockedEndingsPrefKey = "xiafeng_gallery_unlocked_endings_v1";

        public sealed class GalleryCgItem
        {
            public string key;
            public string title;
            public string caption;
            public string chapter;
            public string lockedHint;
        }

        public sealed class GalleryEndingItem
        {
            public string variableKey;
            public string title;
            public string subtitle;
            public string cgKey;
        }

        public static bool PersistToPlayerPrefs { get; set; } = true;

        private static readonly HashSet<string> sessionCgs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> sessionEndings = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            PersistToPlayerPrefs = true;
            sessionCgs.Clear();
            sessionEndings.Clear();
        }

        public static readonly GalleryCgItem[] CuratedCgs =
        {
            new GalleryCgItem { key = "sketchbook_page", title = "画室里的素描残页", caption = "教室密码箱中尘封的画作，笔触还留着十二岁夏天的光。", chapter = "第一章 · 教室", lockedHint = "回忆插画 01" },
            new GalleryCgItem { key = "sticky_note_truth", title = "折角便签上的字迹", caption = "被藏在密码箱底层的一句叮嘱，揭开失忆的第一个缺口。", chapter = "第一章 · 教室", lockedHint = "回忆插画 02" },
            new GalleryCgItem { key = "password_box_open", title = "开启的铁皮密码箱", caption = "咔嗒一声落锁解开，五年前的物件静静躺在箱底。", chapter = "第一章 · 教室", lockedHint = "回忆插画 03" },
            new GalleryCgItem { key = "memory_fragment", title = "苏醒的记忆碎片", caption = "微光聚拢的瞬间，夏风与少女的声音重新回到耳畔。", chapter = "主线回忆", lockedHint = "回忆插画 04" },
            new GalleryCgItem { key = "memory_contract_full", title = "记忆代偿契约", caption = "捐献人林小满，背面还有苏晓语后来偷偷补下的字迹。", chapter = "主线关键回忆", lockedHint = "回忆插画 05" },
            new GalleryCgItem { key = "ending_summer_gate", title = "空白平安 · 校门晚风", caption = "有些名字风替你记得。你在晚霞里平安走远，她在原地微笑目送。", chapter = "终章回忆 A", lockedHint = "终章插画 01" },
            new GalleryCgItem { key = "ending_aurora_reunion", title = "夏风里的我们 · 极光之约", caption = "同年深冬，二十二岁的两人带着写满日常的手记本，在雪湖边赴约。", chapter = "终章回忆 B", lockedHint = "终章插画 02" }
        };

        public static readonly GalleryEndingItem[] Endings =
        {
            new GalleryEndingItem
            {
                variableKey = "ending_forget",
                title = "遗忘结局 · 空白平安",
                subtitle = "停下归位，让彼此在夏风里温柔擦肩",
                cgKey = "ending_summer_gate"
            },
            new GalleryEndingItem
            {
                variableKey = "ending_true",
                title = "真结局 · 夏风里的我们",
                subtitle = "共同承担余症，奔赴迟到三年的极光之约",
                cgKey = "ending_aurora_reunion"
            }
        };

        public static void ClearRuntimeOnlyUnlocks()
        {
            sessionCgs.Clear();
            sessionEndings.Clear();
        }

        public static void RecordCg(string cgKey)
        {
            if (string.IsNullOrWhiteSpace(cgKey)) return;
            var clean = cgKey.Trim();
            sessionCgs.Add(clean);
            if (!PersistToPlayerPrefs) return;
            var set = ReadPrefSet(UnlockedCgsPrefKey);
            if (set.Add(clean)) WritePrefSet(UnlockedCgsPrefKey, set);
        }

        public static void RecordEnding(string variableKey)
        {
            if (string.IsNullOrWhiteSpace(variableKey)) return;
            var clean = variableKey.Trim();
            if (!string.Equals(clean, "ending_true", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(clean, "ending_forget", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            sessionEndings.Add(clean);
            if (!PersistToPlayerPrefs) return;
            var set = ReadPrefSet(UnlockedEndingsPrefKey);
            if (set.Add(clean)) WritePrefSet(UnlockedEndingsPrefKey, set);
        }

        public static bool IsCgUnlocked(string cgKey, GalgameRuntimeState liveState, GalgameSaveData sessionSnapshot)
        {
            if (string.IsNullOrWhiteSpace(cgKey)) return false;
            var clean = cgKey.Trim();
            if (sessionCgs.Contains(clean)) return true;
            if (liveState != null)
            {
                foreach (var item in liveState.UnlockedCgs)
                {
                    if (string.Equals(item, clean, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }

            if (sessionSnapshot != null && sessionSnapshot.unlockedCgs != null)
            {
                foreach (var item in sessionSnapshot.unlockedCgs)
                {
                    if (string.Equals(item, clean, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }

            return PersistToPlayerPrefs && ReadPrefSet(UnlockedCgsPrefKey).Contains(clean);
        }

        public static bool IsEndingUnlocked(string variableKey, GalgameRuntimeState liveState, GalgameSaveData sessionSnapshot)
        {
            if (string.IsNullOrWhiteSpace(variableKey)) return false;
            var clean = variableKey.Trim();
            if (sessionEndings.Contains(clean)) return true;
            if (liveState != null && liveState.VariableMatches(clean, "==", "true")) return true;
            if (sessionSnapshot != null && GalgameChapterCatalog.HasFlag(sessionSnapshot, clean)) return true;
            return PersistToPlayerPrefs && ReadPrefSet(UnlockedEndingsPrefKey).Contains(clean);
        }

        public static int UnlockedEndingCount(GalgameRuntimeState liveState, GalgameSaveData sessionSnapshot)
        {
            var count = 0;
            foreach (var ending in Endings)
            {
                if (IsEndingUnlocked(ending.variableKey, liveState, sessionSnapshot)) count++;
            }
            return count;
        }

        private static HashSet<string> ReadPrefSet(string prefKey)
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var raw = PlayerPrefs.GetString(prefKey, string.Empty);
            if (string.IsNullOrWhiteSpace(raw)) return result;
            foreach (var part in raw.Split('|'))
            {
                var trimmed = part.Trim();
                if (!string.IsNullOrEmpty(trimmed)) result.Add(trimmed);
            }
            return result;
        }

        private static void WritePrefSet(string prefKey, HashSet<string> set)
        {
            var list = new List<string>(set);
            PlayerPrefs.SetString(prefKey, string.Join("|", list));
            PlayerPrefs.Save();
        }
    }

    public sealed class GalgameGalleryView : MonoBehaviour
    {
        private GameObject panelRoot;
        private Text summaryText;
        private readonly List<Image> endingBadges = new List<Image>();
        private readonly List<Text> endingTitleTexts = new List<Text>();
        private readonly List<Text> endingSubtitleTexts = new List<Text>();
        private readonly List<Text> endingStatusTexts = new List<Text>();
        private readonly List<Button> cgButtons = new List<Button>();
        private readonly List<Image> cgThumbnails = new List<Image>();
        private readonly List<Text> cgTitles = new List<Text>();
        private readonly List<Text> cgBadges = new List<Text>();
        private GameObject lightboxRoot;
        private Image lightboxImage;
        private Text lightboxTitle;
        private Text lightboxCaption;
        private Action onClose;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;
        public bool IsLightboxOpen => lightboxRoot != null && lightboxRoot.activeSelf;

        public string GetEndingTitleText(int index) => index >= 0 && index < endingTitleTexts.Count ? endingTitleTexts[index].text : string.Empty;
        public string GetEndingSubtitleText(int index) => index >= 0 && index < endingSubtitleTexts.Count ? endingSubtitleTexts[index].text : string.Empty;
        public string GetEndingStatusText(int index) => index >= 0 && index < endingStatusTexts.Count ? endingStatusTexts[index].text : string.Empty;
        public string GetCgTitleText(int index) => index >= 0 && index < cgTitles.Count ? cgTitles[index].text : string.Empty;

        public static GalgameGalleryView Create(Transform parent, Action closeAction)
        {
            var rect = GalgameMenuUi.Rect("MemoryGalleryPanel", parent);
            rect.sizeDelta = new Vector2(1380f, 840f);
            rect.gameObject.AddComponent<Image>().color = GalgameMenuUi.Paper;
            GalgameMenuUi.AddInkBorder(rect.gameObject, GalgameMenuUi.BorderInk, 3f);

            var view = rect.gameObject.AddComponent<GalgameGalleryView>();
            view.panelRoot = rect.gameObject;
            view.onClose = closeAction;
            view.Build(rect);
            rect.gameObject.SetActive(false);
            return view;
        }

        private void Build(RectTransform card)
        {
            var band = GalgameMenuUi.Rect("TopBand", card);
            band.anchorMin = new Vector2(0f, 1f);
            band.anchorMax = new Vector2(1f, 1f);
            band.pivot = new Vector2(0.5f, 1f);
            band.anchoredPosition = Vector2.zero;
            band.sizeDelta = new Vector2(0f, 16f);
            band.gameObject.AddComponent<Image>().color = GalgameMenuUi.Apricot;

            GalgameMenuUi.Text("Eyebrow", card, "记 忆 画 廊  ·  双 结 局 与 珍 藏 瞬 间", new Vector2(0f, 378f), new Vector2(960f, 34f), 19, GalgameMenuUi.Muted);
            GalgameMenuUi.Text("Title", card, "留给夏风的相册", new Vector2(0f, 330f), new Vector2(900f, 66f), 36, GalgameMenuUi.Ink);
            summaryText = GalgameMenuUi.Text("Summary", card, "", new Vector2(0f, 282f), new Vector2(1060f, 36f), 20, GalgameMenuUi.Muted);

            // Dual ending seal cards — initialized with neutral spoiler-free placeholders until Refresh() confirms unlock
            for (var i = 0; i < GalgameGalleryCatalog.Endings.Length; i++)
            {
                var x = i == 0 ? -315f : 315f;
                var seal = GalgameMenuUi.Rect("EndingSeal_" + i, card);
                seal.anchoredPosition = new Vector2(x, 212f);
                seal.sizeDelta = new Vector2(600f, 92f);
                var sealImg = seal.gameObject.AddComponent<Image>();
                sealImg.color = GalgameMenuUi.PaperWarm;
                GalgameMenuUi.AddInkBorder(seal.gameObject, GalgameMenuUi.BorderInk, 2f);
                endingBadges.Add(sealImg);

                var titleText = GalgameMenuUi.Text("Title", seal, $"未解锁结局 {i + 1}", new Vector2(-58f, 18f), new Vector2(440f, 34f), 23, GalgameMenuUi.Muted, TextAnchor.MiddleLeft);
                var subText = GalgameMenuUi.Text("Sub", seal, "沿着夏风走完旅程，即可点亮这枚结局印章", new Vector2(-58f, -18f), new Vector2(440f, 28f), 17, GalgameMenuUi.Muted, TextAnchor.MiddleLeft);
                var status = GalgameMenuUi.Text("Status", seal, "未解锁", new Vector2(226f, 0f), new Vector2(124f, 38f), 19, GalgameMenuUi.Muted, TextAnchor.MiddleCenter);
                endingTitleTexts.Add(titleText);
                endingSubtitleTexts.Add(subText);
                endingStatusTexts.Add(status);
            }

            // 7 curated CG cards arranged in a clean 4 + 3 warm polaroid grid
            var count = GalgameGalleryCatalog.CuratedCgs.Length;
            const float cardW = 296f;
            const float cardH = 212f;
            const float gapX = 24f;
            const float row1Y = 36f;
            const float row2Y = -196f;

            for (var i = 0; i < count; i++)
            {
                var item = GalgameGalleryCatalog.CuratedCgs[i];
                var row = i < 4 ? 0 : 1;
                var colsInRow = row == 0 ? 4 : (count - 4);
                var col = row == 0 ? i : (i - 4);
                var totalW = colsInRow * cardW + (colsInRow - 1) * gapX;
                var cx = -totalW * 0.5f + cardW * 0.5f + col * (cardW + gapX);
                var cy = row == 0 ? row1Y : row2Y;

                var slot = GalgameMenuUi.Rect("CgCard_" + i, card);
                slot.anchoredPosition = new Vector2(cx, cy);
                slot.sizeDelta = new Vector2(cardW, cardH);
                var bg = slot.gameObject.AddComponent<Image>();
                bg.color = GalgameMenuUi.PaperWarm;
                GalgameMenuUi.AddInkBorder(slot.gameObject, GalgameMenuUi.BorderInk, 2f);

                var btn = slot.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;
                var idx = i;
                btn.onClick.AddListener(() => OpenLightbox(idx));
                cgButtons.Add(btn);

                var thumbFrame = GalgameMenuUi.Rect("ThumbFrame", slot);
                thumbFrame.anchoredPosition = new Vector2(0f, 22f);
                thumbFrame.sizeDelta = new Vector2(cardW - 22f, 146f);
                thumbFrame.gameObject.AddComponent<Image>().color = new Color(0.24f, 0.19f, 0.16f, 0.25f);
                GalgameMenuUi.AddInkBorder(thumbFrame.gameObject, new Color(0.36f, 0.25f, 0.18f, 0.55f), 1.5f);

                var thumbRect = GalgameMenuUi.Rect("Thumb", thumbFrame);
                GalgameMenuUi.Stretch(thumbRect);
                var thumbImg = thumbRect.gameObject.AddComponent<Image>();
                thumbImg.preserveAspect = true;
                thumbImg.raycastTarget = false;
                cgThumbnails.Add(thumbImg);

                var lockBadge = GalgameMenuUi.Text("Badge", thumbFrame, "尚未唤醒", Vector2.zero, new Vector2(220f, 40f), 20, GalgameMenuUi.Muted);
                cgBadges.Add(lockBadge);

                var title = GalgameMenuUi.Text("Label", slot, "？？？ · " + item.lockedHint, new Vector2(0f, -78f), new Vector2(cardW - 18f, 36f), 19, GalgameMenuUi.Muted);
                cgTitles.Add(title);
            }

            GalgameMenuUi.Button("BackFromGallery", card, "返回手记", new Vector2(0f, -356f), new Vector2(280f, 58f), Close);

            BuildLightbox(card.parent);
        }

        private void BuildLightbox(Transform overlayParent)
        {
            var lb = GalgameMenuUi.Rect("GalleryLightbox", overlayParent);
            GalgameMenuUi.Stretch(lb);
            var scrim = lb.gameObject.AddComponent<Image>();
            scrim.color = new Color(0.08f, 0.06f, 0.05f, 0.92f);
            var dismiss = lb.gameObject.AddComponent<Button>();
            dismiss.targetGraphic = scrim;
            dismiss.onClick.AddListener(CloseLightbox);

            var imgRect = GalgameMenuUi.Rect("FullCgImage", lb);
            imgRect.anchorMin = new Vector2(0.07f, 0.16f);
            imgRect.anchorMax = new Vector2(0.93f, 0.90f);
            imgRect.offsetMin = Vector2.zero;
            imgRect.offsetMax = Vector2.zero;
            lightboxImage = imgRect.gameObject.AddComponent<Image>();
            lightboxImage.preserveAspect = true;
            lightboxImage.raycastTarget = false;

            var captionCard = GalgameMenuUi.Rect("CaptionCard", lb);
            captionCard.anchorMin = new Vector2(0.14f, 0.03f);
            captionCard.anchorMax = new Vector2(0.86f, 0.14f);
            captionCard.offsetMin = Vector2.zero;
            captionCard.offsetMax = Vector2.zero;
            captionCard.gameObject.AddComponent<Image>().color = new Color(GalgameMenuUi.Paper.r, GalgameMenuUi.Paper.g, GalgameMenuUi.Paper.b, 0.95f);
            GalgameMenuUi.AddInkBorder(captionCard.gameObject, GalgameMenuUi.BorderInk, 2f);

            lightboxTitle = GalgameMenuUi.Text("Title", captionCard, "", new Vector2(0f, 22f), new Vector2(1180f, 40f), 26, GalgameMenuUi.Ink);
            lightboxCaption = GalgameMenuUi.Text("Caption", captionCard, "", new Vector2(0f, -18f), new Vector2(1240f, 38f), 20, GalgameMenuUi.Muted);

            lightboxRoot = lb.gameObject;
            lightboxRoot.SetActive(false);
        }

        public void Open(GalgameRuntimeState liveState, GalgameSaveData sessionSnapshot)
        {
            Refresh(liveState, sessionSnapshot);
            panelRoot.SetActive(true);
            panelRoot.transform.SetAsLastSibling();
            if (lightboxRoot != null) lightboxRoot.SetActive(false);
        }

        public void Hide()
        {
            CloseLightbox();
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public bool TryCloseLightbox()
        {
            if (!IsLightboxOpen) return false;
            CloseLightbox();
            return true;
        }

        private void Close()
        {
            Hide();
            onClose?.Invoke();
        }

        private void Refresh(GalgameRuntimeState liveState, GalgameSaveData sessionSnapshot)
        {
            var unlockedEndings = 0;
            for (var i = 0; i < GalgameGalleryCatalog.Endings.Length; i++)
            {
                var ending = GalgameGalleryCatalog.Endings[i];
                var unlocked = GalgameGalleryCatalog.IsEndingUnlocked(ending.variableKey, liveState, sessionSnapshot);
                if (unlocked) unlockedEndings++;
                endingBadges[i].color = unlocked ? new Color(0.98f, 0.91f, 0.78f) : GalgameMenuUi.PaperWarm;
                endingTitleTexts[i].text = unlocked ? ending.title : $"未解锁结局 {i + 1}";
                endingTitleTexts[i].color = unlocked ? GalgameMenuUi.Ink : GalgameMenuUi.Muted;
                endingSubtitleTexts[i].text = unlocked ? ending.subtitle : "沿着夏风走完旅程，即可点亮这枚结局印章";
                endingStatusTexts[i].text = unlocked ? "已达成" : "未解锁";
                endingStatusTexts[i].color = unlocked ? new Color(0.68f, 0.30f, 0.22f) : GalgameMenuUi.Muted;
            }

            var unlockedCgs = 0;
            for (var i = 0; i < GalgameGalleryCatalog.CuratedCgs.Length; i++)
            {
                var item = GalgameGalleryCatalog.CuratedCgs[i];
                var unlocked = GalgameGalleryCatalog.IsCgUnlocked(item.key, liveState, sessionSnapshot);
                if (unlocked) unlockedCgs++;
                var sprite = unlocked ? Resources.Load<Sprite>("Galgame/CG/" + item.key) : null;
                cgThumbnails[i].sprite = sprite;
                cgThumbnails[i].color = sprite != null ? Color.white : Color.clear;
                cgBadges[i].gameObject.SetActive(sprite == null);
                cgTitles[i].text = unlocked ? item.title : "？？？ · " + item.lockedHint;
                cgTitles[i].color = unlocked ? GalgameMenuUi.Ink : GalgameMenuUi.Muted;
                cgButtons[i].interactable = unlocked && sprite != null;
            }

            summaryText.text = $"结局收集 {unlockedEndings} / {GalgameGalleryCatalog.Endings.Length}   ·   珍藏画面 {unlockedCgs} / {GalgameGalleryCatalog.CuratedCgs.Length}   （点击已解锁画面可全屏鉴赏）";
        }

        private void OpenLightbox(int index)
        {
            if (index < 0 || index >= GalgameGalleryCatalog.CuratedCgs.Length || lightboxRoot == null) return;
            var item = GalgameGalleryCatalog.CuratedCgs[index];
            var sprite = Resources.Load<Sprite>("Galgame/CG/" + item.key);
            if (sprite == null) return;
            lightboxImage.sprite = sprite;
            lightboxTitle.text = item.title + "  ·  " + item.chapter;
            lightboxCaption.text = item.caption + "  （点击任意位置或按 Esc 返回画廊）";
            lightboxRoot.SetActive(true);
            lightboxRoot.transform.SetAsLastSibling();
        }

        private void CloseLightbox()
        {
            if (lightboxRoot != null) lightboxRoot.SetActive(false);
        }
    }
}
