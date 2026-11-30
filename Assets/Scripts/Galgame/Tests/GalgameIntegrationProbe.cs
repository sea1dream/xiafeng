#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UI;

namespace GalgameFramework.Editor
{
    /// <summary>Runs the real scenes against an isolated save directory, including a complete story route.</summary>
    public sealed partial class GalgameIntegrationProbe : MonoBehaviour
    {
        private const string ArmedKey = "Xiafeng.Verification.Armed";
        private const string OutputKey = "Xiafeng.Verification.Output";
        private const string PreviewKey = "Xiafeng.Verification.Preview";
        private readonly List<string> checks = new List<string>();
        private float originalMusic;
        private float originalSfx;
        private bool finished;
        private string output;
        private bool forgetEnding;
        private EditorWindow verificationGameView;
        private PropertyInfo sizeSelection;
        private object sizeGroup;
        private int originalSizeIndex = -1;
        private readonly List<int> addedSizeIndices = new List<int>();

        [MenuItem("Galgame/Verify Full Story")]
        public static void RunBatch()
        {
            var folder = Environment.GetEnvironmentVariable("XIAFENG_VERIFICATION_OUTPUT");
            if (string.IsNullOrEmpty(folder)) folder = Path.Combine(Path.GetTempPath(), "XiafengVerification-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            SessionState.SetString(OutputKey, folder);
            SessionState.SetBool(ArmedKey, true);
            EditorSceneManager.OpenScene("Assets/Scenes/Cover.unity");
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Register()
        {
            EditorApplication.update += TryStart;
        }

        private static void TryStart()
        {
            if (SessionState.GetBool(PreviewKey, false) && EditorApplication.isPlaying)
            {
                SessionState.SetBool(PreviewKey, false);
                GalgameSaveService.TestSaveDirectory = Path.Combine(SessionState.GetString(OutputKey, ""), "preview-saves");
                var preview = SessionState.GetString("Xiafeng.Verification.PreviewPuzzle", "");
                var snapshot = GalgameSession.NewSnapshot();
                snapshot.sceneName = string.IsNullOrEmpty(preview) ? GalgameSession.MapScene : GalgameSession.StoryScene;
                if (!string.IsNullOrEmpty(preview))
                {
                    snapshot.entryLabel = preview == "lamps" ? "basement_input" : "corridor_input";
                    snapshot.backgroundKey = preview == "lamps" ? "basement_archive" : "corridor";
                    snapshot.bgmKey = preview == "lamps" ? "bgm_basement" : "bgm_truth_theme";
                }
                snapshot.canResumeStory = false;
                GalgameChapterCatalog.SetFlag(snapshot, "chapter_1_complete");
                GalgameChapterCatalog.SetFlag(snapshot, "chapter_2_complete");
                GalgameChapterCatalog.SetFlag(snapshot, "map_collection_Rabbit1");
                GalgameSession.Load(snapshot);
                var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                var gameView = EditorWindow.GetWindow(gameViewType);
                gameView.maximized = true;
                gameView.Focus();
                return;
            }
            if (!SessionState.GetBool(ArmedKey, false) || !EditorApplication.isPlaying) return;
            SessionState.SetBool(ArmedKey, false);
            var go = new GameObject("FullStoryVerification");
            DontDestroyOnLoad(go);
            go.AddComponent<GalgameIntegrationProbe>();
        }

        [MenuItem("Galgame/Preview Phase One Map")]
        public static void PreviewMap()
        {
            Preview("");
        }

        [MenuItem("Galgame/Preview Memory Lamps")]
        public static void PreviewLamps() => Preview("lamps");

        [MenuItem("Galgame/Preview Photo Timeline")]
        public static void PreviewTimeline() => Preview("timeline");

        private static void Preview(string puzzle)
        {
            var folder = Environment.GetEnvironmentVariable("XIAFENG_VERIFICATION_OUTPUT") ?? Path.Combine(Path.GetTempPath(), "XiafengPreview");
            Directory.CreateDirectory(folder);
            SessionState.SetString(OutputKey, folder);
            SessionState.SetBool(PreviewKey, true);
            SessionState.SetString("Xiafeng.Verification.PreviewPuzzle", puzzle);
            EditorSceneManager.OpenScene("Assets/Scenes/Cover.unity");
            EditorApplication.EnterPlaymode();
        }

        private IEnumerator Start()
        {
            output = SessionState.GetString(OutputKey, "");
            GalgameSaveService.TestSaveDirectory = Path.Combine(output, "saves");
            GalgameGalleryCatalog.PersistToPlayerPrefs = false;
            GalgameGalleryCatalog.ClearRuntimeOnlyUnlocks();
            originalMusic = DataManager.Instance.SoundVolume;
            originalSfx = DataManager.Instance.SfxVolume;
            Application.logMessageReceived += OnLog;
            SetVerificationResolution(1920, 1080);
            yield return null;
            VerifyScript();
            VerifyPuzzleModels();
            GalgameSession.StartNewGame();
            yield return null;
            yield return null;
            Time.timeScale = 60;
            var frames = 0;
            while (SceneManager.GetActiveScene().name == GalgameSession.StoryScene)
            {
                var story = FindAnyObjectByType<GalgameController>();
                if (story != null && story.CanSaveGame && Current(story).type == NovelCommandType.Hotspot) break;
                if (story != null) Advance(story);
                Check(++frames < 3000, "new game reaches classroom exploration", false);
                yield return null;
            }

            var controller = FindAnyObjectByType<GalgameController>();
            Check(controller != null && Current(controller).type == NovelCommandType.Hotspot, "new game reaches classroom exploration");
            var originalIndex = controller.CurrentCommandIndex;
            controller.OpenSaveMenu();
            Check(controller.saveLoadView.root.activeInHierarchy && Time.timeScale == 0 && !controller.dialogueView.gameObject.activeSelf, "exploration menu saves while dialogue is hidden and time is paused");
            controller.saveLoadView.slotButtons[0].onClick.Invoke();
            Check(controller.saveService.TryLoad(0, out var saved) && saved.commandLabel == "classroom_investigate", "manual save stores a stable exploration anchor");
            Capture("01-exploration-save.png");
            yield return null;
            controller.saveLoadView.closeButton.onClick.Invoke();
            Check(Time.timeScale > 0, "closing save menu resumes time");
            controller.TryJumpToLabel("c1_password_input");
            controller.OpenLoadMenu();
            controller.saveLoadView.slotButtons[0].onClick.Invoke();
            Check(controller.CurrentCommandIndex == originalIndex && Current(controller).type == NovelCommandType.Hotspot, "manual load restores the exact hotspot group");
            Time.timeScale = 1;
            controller.TryJumpToLabel("basement_enter");
            controller.ApplySaveData(saved);
            yield return new WaitForSecondsRealtime(0.35f);
            Check(controller.CurrentCommandIndex == originalIndex, "loading during a wait cancels its stale continuation");

            var backupSlotPath = Path.Combine(GalgameSaveService.TestSaveDirectory, "galgame_save_slot_4.json");
            controller.SaveToSlot(4);
            controller.SaveToSlot(4);
            File.WriteAllText(backupSlotPath, "{corrupted-json");
            Check(controller.saveService.TryLoad(4, out var recoveredFromBackup) && recoveredFromBackup.commandLabel == "classroom_investigate",
                "corrupted primary save recovers automatically from .bak backup");
            File.Delete(backupSlotPath);
            VerifyBackupOnlySlot(controller, backupSlotPath, originalIndex);

            controller.TryJumpToLabel("shop_input");
            Check(controller.inputView != null && controller.inputView.inputField != null
                && (controller.inputView.inputField.characterLimit == 0 || controller.inputView.inputField.characterLimit >= 5),
                "chapter 5 five-digit password input is not truncated by inline 4-char limit");
            yield return new WaitForEndOfFrame();
            Capture("01b-shop-input.png");
            yield return null;
            var shopIndex = controller.CurrentCommandIndex;
            controller.OpenSaveMenu();
            controller.inputView.inputField.text = "12717";
            controller.inputView.submitButton.onClick.Invoke();
            Check(controller.CurrentCommandIndex == shopIndex, "pause menu blocks password submission while paused");
            controller.saveLoadView.closeButton.onClick.Invoke();
            controller.ApplySaveData(saved);

            yield return VerifyPuzzleInteractions(controller, saved);
            controller = FindAnyObjectByType<GalgameController>();

            controller.OpenCampusMap();
            yield return null;
            yield return null;
            Check(SceneManager.GetActiveScene().name == GalgameSession.MapScene && GalgameSession.Current.canResumeStory, "map preserves a suspended investigation");
            var map = FindAnyObjectByType<SceneMapController>();
            Invoke(map, "EnableCollectionAddMode");
            map.OnRabbit1Hotspot();
            Invoke(map, "ConfirmCollectionAdd");
            Check(GalgameChapterCatalog.HasFlag(GalgameSession.Current, "map_collection_Rabbit1"), "map collectible enters the shared snapshot");
            var mapMenu = FindAnyObjectByType<GalgameSessionMenu>();
            mapMenu.OpenSave();
            var mapSaves = FindAnyObjectByType<GalgameSaveLoadView>(FindObjectsInactive.Include);
            mapSaves.slotButtons[1].onClick.Invoke();
            var reader = map.GetComponent<GalgameSaveService>();
            Check(reader.TryLoad(1, out var mapSave) && mapSave.sceneName == GalgameSession.MapScene, "map manual save records its destination scene");
            mapSaves.closeButton.onClick.Invoke();
            DataManager.Instance.SoundVolume = 0;
            Check(FindObjectsByType<AudioSource>().All(source => Mathf.Approximately(source.volume, 0)), "map music obeys mute");
            Capture("02-campus-map.png");
            GalgameSession.ReturnToTitle(GalgameSession.CaptureMap());
            yield return null;
            yield return null;
            var titleAudio = FindAnyObjectByType<GalgameAudioService>();
            Check(titleAudio != null && Mathf.Approximately(titleAudio.bgmSource.volume, 0), "title music obeys the same mute setting");
            Check(GameObject.Find("ContinueJourney") != null, "title exposes automatic continuation");
            FindAnyObjectByType<CoverController>().OpenLoadPanel();
            FindAnyObjectByType<GalgameSaveLoadView>(FindObjectsInactive.Include).slotButtons[1].onClick.Invoke();
            yield return null;
            yield return null;
            Check(SceneManager.GetActiveScene().name == GalgameSession.MapScene && GalgameChapterCatalog.HasFlag(GalgameSession.Current, "map_collection_Rabbit1"), "title manual load restores map and collectible");
            map = FindAnyObjectByType<SceneMapController>();
            var count = ((ICollection)typeof(SceneMapController).GetField("collectedItemOrder", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(map)).Count;
            Check(count == 1, "restored collectible appears in the map model");
            GalgameSession.ReturnToTitle(GalgameSession.CaptureMap());
            yield return null;
            yield return null;
            Check(GalgameSession.ContinueGame(), "automatic continuation can be read");
            yield return null;
            yield return null;
            Check(SceneManager.GetActiveScene().name == GalgameSession.MapScene, "automatic continuation returns to the saved map scene");
            GalgameSession.ResumeFromMap();
            yield return null;
            yield return null;
            controller = FindAnyObjectByType<GalgameController>();
            Check(controller != null && controller.CurrentCommandIndex == originalIndex, "continue investigation resumes at the original hotspot");
            Check(Mathf.Approximately(controller.audioService.bgmSource.volume, 0), "story music inherits mute after scene changes");
            var menu = FindAnyObjectByType<GalgameSessionMenu>();
            menu.Open();
            Capture("03-journey-menu.png");
            yield return null;
            menu.Close();

            frames = 0;
            while (SceneManager.GetActiveScene().name != GalgameSession.MapScene)
            {
                Time.timeScale = 60;
                controller = FindAnyObjectByType<GalgameController>();
                if (controller != null) Advance(controller);
                Check(++frames < 3000, "classroom and library route terminates", false);
                yield return null;
            }
            yield return null;
            Check(GalgameChapterCatalog.CompletedCount(GalgameSession.Current) == 2, "first two chapters unlock the basement");
            Check(!GalgameSession.EnterChapter(3), "unearned chapters cannot be entered");
            Check(GalgameSession.EnterChapter(2), "map launches the newly unlocked basement");
            yield return null;
            yield return null;
            frames = 0;
            while (SceneManager.GetActiveScene().name != GalgameSession.MapScene)
            {
                Time.timeScale = 60;
                controller = FindAnyObjectByType<GalgameController>();
                if (controller != null) Advance(controller);
                Check(++frames < 5000, "remaining main story route terminates", false);
                yield return null;
            }
            yield return null;
            Check(GalgameChapterCatalog.CompletedCount(GalgameSession.Current) == 7 && GalgameChapterCatalog.HasFlag(GalgameSession.Current, "ending_true"), "all seven chapters and true ending return to map");
            // Verify single-ending gallery state: true ending revealed, forget ending still hidden without spoilers
            var singleMenu = FindAnyObjectByType<GalgameSessionMenu>();
            singleMenu.OpenGallery();
            yield return null;
            var singleGallery = singleMenu.GalleryView;
            Check(singleGallery != null && singleGallery.IsOpen
                && singleGallery.GetEndingStatusText(0) == "未解锁"
                && !singleGallery.GetEndingTitleText(0).Contains("遗忘")
                && !singleGallery.GetEndingSubtitleText(0).Contains("遗忘")
                && singleGallery.GetEndingStatusText(1) == "已达成"
                && singleGallery.GetEndingTitleText(1).Contains("夏风里的我们"),
                "single-ending gallery reveals unlocked true ending while keeping locked forget ending spoiler-free");
            singleMenu.Close();
            yield return null;
            forgetEnding = true;
            GalgameSession.EnterChapter(6);
            yield return null;
            yield return null;
            frames = 0;
            while (SceneManager.GetActiveScene().name != GalgameSession.MapScene)
            {
                Time.timeScale = 60;
                controller = FindAnyObjectByType<GalgameController>();
                if (controller != null) Advance(controller);
                Check(++frames < 3000, "alternate ending route terminates", false);
                yield return null;
            }
            yield return null;
            Check(GalgameChapterCatalog.HasFlag(GalgameSession.Current, "ending_forget") && GalgameChapterCatalog.HasFlag(GalgameSession.Current, "ending_true"), "revisiting final chapter preserves both endings");
            Capture("04-completed-map.png");
            yield return null;
            var completedMenu = FindAnyObjectByType<GalgameSessionMenu>();
            completedMenu.OpenGallery();
            yield return null;
            Check(completedMenu.GalleryView != null && completedMenu.GalleryView.IsOpen
                && GalgameGalleryCatalog.UnlockedEndingCount(null, GalgameSession.Current) == 2
                && GalgameGalleryCatalog.IsCgUnlocked("ending_aurora_reunion", null, GalgameSession.Current)
                && GalgameGalleryCatalog.IsCgUnlocked("ending_summer_gate", null, GalgameSession.Current),
                "memory gallery opens on completed map with both endings and ending CGs unlocked");
            Capture("13-memory-gallery.png");
            yield return null;
            completedMenu.Close();
            yield return null;
            Finish(null);
        }

        private void VerifyScript()
        {
            var script = NovelScriptParser.Parse(Resources.Load<TextAsset>(GalgameSession.StoryPath));
            var targets = new List<string>();
            foreach (var command in script.Commands)
            {
                if (command.type == NovelCommandType.Jump || command.type == NovelCommandType.IfJump) targets.Add(command.targetLabel);
                if (command.type == NovelCommandType.Input) { targets.Add(command.targetLabel); targets.Add(command.failureLabel); }
                if (command.type == NovelCommandType.Puzzle)
                {
                    targets.Add(command.targetLabel);
                    Check(command.resourceKey == "lamps" || command.resourceKey == "timeline", "known visual puzzle", false);
                }
                targets.AddRange(command.choices.Select(choice => choice.targetLabel));
                targets.AddRange(command.hotspots.Select(hotspot => hotspot.targetLabel));
                string root = null;
                switch (command.type)
                {
                    case NovelCommandType.Background: root = "Backgrounds"; break;
                    case NovelCommandType.Character: root = "Characters"; break;
                    case NovelCommandType.Cg: root = "CG"; break;
                    case NovelCommandType.Bgm: root = "Audio/BGM"; break;
                    case NovelCommandType.Sfx:
                    case NovelCommandType.Ambience: root = "Audio/SFX"; break;
                }
                if (root != null) Check(Resources.Load("Galgame/" + root + "/" + command.resourceKey) != null, "resource exists: " + command.resourceKey, false);
            }
            Check(targets.All(target => script.TryGetLabelIndex(target, out _)), "every script jump resolves");
            Check(GalgameChapterCatalog.EntryLabels.All(label => script.TryGetLabelIndex(label, out _)), "every chapter has a script entry");
            Check(true, "every story image and audio reference loads in Unity");
            Check(MemoryPuzzleContent.TimelinePhotos.All(path => Resources.Load<Sprite>("Galgame/" + path) != null)
                && MemoryPuzzleContent.TimelinePhotos.Distinct().Count() == 9
                && MemoryPuzzleContent.LampIcons.All(path => Resources.Load<Sprite>("Galgame/" + path) != null)
                && Resources.Load<Sprite>("Galgame/" + MemoryPuzzleContent.LampsStageArt) != null
                && Resources.Load<Sprite>("Galgame/" + MemoryPuzzleContent.TimelineStageArt) != null
                && Resources.Load<Sprite>("Galgame/Backgrounds/basement_archive") != null
                && Resources.Load<Sprite>("Galgame/Backgrounds/playground_summer") != null
                && Resources.Load<Sprite>("Galgame/Backgrounds/old_shop") != null
                && Resources.Load<Sprite>("Galgame/CG/ending_aurora_reunion") != null
                && Resources.Load<Sprite>("Galgame/CG/ending_summer_gate") != null,
                "puzzle photographs, icons, stages, shop background, ending CGs, and regenerated backgrounds load distinctly");
            var surprised = Resources.Load<Sprite>("Galgame/Characters/xiaoyu_surprised");
            var unhappy = Resources.Load<Sprite>("Galgame/Characters/xiaoyu_unhappy");
            Check(surprised != null && unhappy != null
                && GraphicsFormatHasAlpha(surprised.texture) && GraphicsFormatHasAlpha(unhappy.texture),
                "xiaoyu_surprised and xiaoyu_unhappy portraits carry transparent alpha channel");
            var legacy = new GalgameSaveData { scriptResourcePath = GalgameSession.StoryPath, commandIndex = 100 };
            GalgameSession.MigrateLegacySnapshot(legacy);
            Check(!string.IsNullOrEmpty(legacy.commandLabel) && script.TryGetLabelIndex(legacy.commandLabel, out _), "legacy ordinal save migrates to a valid label");
        }

        private void VerifyPuzzleModels()
        {
            Check(new MemoryLampPuzzle("2,4,1").Count == 3, "lamp prefix deserializes");
            Check(new MemoryLampPuzzle("2,2").Count == 0 && new MemoryLampPuzzle("garbled").Count == 0,
                "invalid lamp progress recovers safely");
            var lamps = new MemoryLampPuzzle("");
            Check(lamps.Select(0) == LampSelection.Wrong && lamps.Count == 0, "wrong first lamp cannot advance");
            lamps.Select(2);
            Check(lamps.Select(2) == LampSelection.AlreadyLit && lamps.Count == 1, "same lamp cannot count twice");
            foreach (var id in new[] { 4, 1, 5, 3, 0 }) lamps.Select(id);
            Check(lamps.IsSolved && lamps.Serialize() == "2,4,1,5,3,0", "six correct memories solve the lamp model");
            lamps.Undo();
            Check(!lamps.IsSolved && lamps.Count == 5, "undo reopens a completed lamp puzzle");
            var timeline = new MemoryTimelinePuzzle("0,0,0,0,0,0,0,0,0");
            Check(timeline.Order.Distinct().Count() == 9 && !timeline.IsSolved, "invalid photo layout recovers to a complete unsolved board");
            var original = timeline.Serialize();
            Check(!timeline.Swap(-1, 8) && !timeline.Swap(0, 9) && timeline.Serialize() == original, "out-of-range photo swaps do not corrupt the board");
            timeline = new MemoryTimelinePuzzle("0,1,2,3,4,5,6,7,8");
            Check(timeline.IsSolved, "chronological photo order is accepted");
            timeline.Swap(0, 1);
            Check(!timeline.IsSolved && timeline.CorrectCount == 7, "a swapped pair is detected by the timeline model");
        }

        private IEnumerator VerifyPuzzleInteractions(GalgameController story, GalgameSaveData returnPoint)
        {
            story.TryJumpToLabel("basement_input");
            var puzzle = story.PuzzleView;
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();
            Capture("05a-lamps-default.png");
            yield return null;
            Check(puzzle.CurrentStageSprite != null && puzzle.CurrentStageSprite.name == "lamps_box_stage",
                "lamp puzzle uses the dedicated keepsake box stage backdrop");
            Check(puzzle.LampIconImages.Length == 6
                && puzzle.LampIconImages.All(icon => icon != null && icon.sprite != null && icon.gameObject.activeInHierarchy)
                && puzzle.CellButtons.All(button => button.GetComponentInChildren<UnityEngine.UI.Text>().canvasRenderer.GetMesh().vertexCount > 0),
                "all six hand-drawn lamp emblem sprites and captions render visibly");
            Check(puzzle.CellButtons.All(CanHit), "all six lamp cards receive pointer hits at their visible centers");
            Check(puzzle != null && puzzle.gameObject.activeInHierarchy && story.CanSaveGame && !story.dialogueView.gameObject.activeSelf,
                "lamp puzzle replaces dialogue with a saveable interactive board");
            ClickThroughPointer(puzzle.CellButtons[0]);
            Check(puzzle.SerializedProgress == "", "wrong lamp UI click keeps the board at its current step");
            puzzle.CellButtons[2].onClick.Invoke();
            puzzle.CellButtons[1].onClick.Invoke();
            Check(puzzle.SerializedProgress == "2", "a wrong later lamp preserves the correct prefix");
            puzzle.CellButtons[2].onClick.Invoke();
            Check(puzzle.SerializedProgress == "2", "duplicate lamp UI click cannot duplicate progress");
            puzzle.UndoButton.onClick.Invoke();
            Check(puzzle.SerializedProgress == "", "lamp undo button restores the previous step");
            puzzle.CellButtons[2].onClick.Invoke();
            puzzle.ResetButton.onClick.Invoke();
            Check(puzzle.SerializedProgress == "", "lamp reset button resets the board");
            puzzle.CellButtons[2].onClick.Invoke();
            puzzle.CellButtons[4].onClick.Invoke();
            puzzle.HintButton.onClick.Invoke();
            Check(!puzzle.ConfirmButton.interactable, "unfinished lamps cannot bypass the puzzle");
            Time.timeScale = 1;
            story.OpenSaveMenu();
            yield return null;
            Canvas.ForceUpdateCanvases();
            Check(puzzle.CellButtons.All(button => !CanHit(button)), "save menu intercepts pointer hits above the puzzle");
            puzzle.CellButtons[1].onClick.Invoke();
            Check(puzzle.SerializedProgress == "2,4" && Time.timeScale == 0, "the pause menu blocks puzzle input");
            story.saveLoadView.slotButtons[2].onClick.Invoke();
            Check(story.saveService.TryLoad(2, out var lampSave) && lampSave.commandLabel == "basement_input", "lamp manual save anchors to the visual puzzle");
            story.saveLoadView.closeButton.onClick.Invoke();
            puzzle.ResetButton.onClick.Invoke();
            story.OpenLoadMenu();
            story.saveLoadView.slotButtons[2].onClick.Invoke();
            puzzle = story.PuzzleView;
            Check(puzzle.SerializedProgress == "2,4" && story.State.GetVariable(MemoryPuzzleContent.LampsKey + "_hint") == "1",
                "lamp manual load restores lit lamps and hint state");
            Capture("05-lamps-in-progress.png");
            yield return null;
            SetVerificationResolution(1024, 768);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            Check(Screen.width == 1024 && Screen.height == 768 && puzzle.CellButtons.All(CanHit)
                && CanHit(puzzle.HintButton) && CanHit(puzzle.ResetButton), "lamp board and controls remain reachable at 1024 x 768");
            Capture("09-lamps-4x3.png");
            yield return null;
            SetVerificationResolution(1920, 1080);
            yield return null;
            yield return null;
            story.OpenCampusMap();
            yield return null;
            yield return null;
            GalgameSession.ResumeFromMap();
            yield return null;
            yield return null;
            story = FindAnyObjectByType<GalgameController>();
            puzzle = story.PuzzleView;
            Check(puzzle != null && puzzle.SerializedProgress == "2,4", "map roundtrip restores the unfinished lamp board");
            DataManager.Instance.SfxVolume = 0;
            foreach (var lamp in new[] { 1, 5, 3, 0 }) puzzle.CellButtons[lamp].onClick.Invoke();
            Check(Mathf.Approximately(story.audioService.sfxSource.volume, 0), "puzzle feedback obeys the shared effects mute");
            DataManager.Instance.SfxVolume = originalSfx;
            Check(puzzle.IsSolved && puzzle.ConfirmButton.interactable, "lamp UI unlocks continuation only after all six memories");
            var solvedLamps = story.CaptureSaveData();
            story.ApplySaveData(solvedLamps);
            Check(story.PuzzleView.IsSolved, "completed lamps remain ready to continue after a load");
            Capture("06-lamps-complete.png");
            yield return null;
            puzzle.ConfirmButton.onClick.Invoke();
            Check(!puzzle.gameObject.activeSelf && story.State.VariableMatches("memory_3", "==", "true"), "lamp completion resumes the basement reveal once");
            var afterPuzzle = story.CurrentCommandIndex;
            puzzle.ConfirmButton.onClick.Invoke();
            Check(story.CurrentCommandIndex == afterPuzzle, "stale puzzle completion cannot advance a second time");

            story.TryJumpToLabel("corridor_input");
            puzzle = story.PuzzleView;
            var initialOrder = puzzle.SerializedProgress;
            yield return null;
            Canvas.ForceUpdateCanvases();
            Capture("07a-timeline-default.png");
            yield return null;
            Check(puzzle.CurrentStageSprite != null && puzzle.CurrentStageSprite.name == "timeline_board_stage",
                "timeline puzzle uses the dedicated corridor bulletin board backdrop");
            Check(puzzle.PhotoImages.Length == 9 && puzzle.PhotoImages.Select(img => img.sprite).Distinct().Count() == 9,
                "all nine timeline photographs display distinct sprites");
            Check(puzzle.CellButtons.All(CanHit), "all nine photograph cards receive pointer hits at their visible centers");
            Check(puzzle.PuzzleId == "timeline" && puzzle.CellButtons.Length == 9 && !puzzle.IsSolved, "timeline opens as nine shuffled photo buttons");
            puzzle.ConfirmButton.onClick.Invoke();
            Check(Current(story).type == NovelCommandType.Puzzle && !story.State.VariableMatches("memory_6", "==", "true"), "incorrect timeline check cannot advance the story");
            ClickThroughPointer(puzzle.CellButtons[0]);
            ClickThroughPointer(puzzle.CellButtons[1]);
            var swapped = puzzle.SerializedProgress;
            Check(swapped != initialOrder && new MemoryTimelinePuzzle(swapped).Order.Distinct().Count() == 9,
                "two photo clicks swap cards without losing any photograph");
            puzzle.UndoButton.onClick.Invoke();
            Check(puzzle.SerializedProgress == initialOrder, "timeline undo restores the previous arrangement");
            puzzle.CellButtons[0].onClick.Invoke();
            puzzle.CellButtons[1].onClick.Invoke();
            puzzle.CellButtons[2].onClick.Invoke();
            puzzle.HintButton.onClick.Invoke();
            story.OpenSaveMenu();
            story.saveLoadView.slotButtons[3].onClick.Invoke();
            story.saveLoadView.closeButton.onClick.Invoke();
            puzzle.ResetButton.onClick.Invoke();
            story.OpenLoadMenu();
            story.saveLoadView.slotButtons[3].onClick.Invoke();
            Check(story.PuzzleView.SerializedProgress == swapped && story.State.GetVariable(MemoryPuzzleContent.TimelineKey + "_selected") == "2",
                "timeline load preserves arrangement and selected photograph");
            puzzle = story.PuzzleView;
            var expectedSwap = new MemoryTimelinePuzzle(swapped);
            expectedSwap.Swap(2, 3);
            puzzle.CellButtons[3].onClick.Invoke();
            Check(puzzle.SerializedProgress == expectedSwap.Serialize(), "restored selection completes the intended swap");
            puzzle.HintButton.onClick.Invoke();
            puzzle.HintButton.onClick.Invoke();
            Check(story.State.GetVariable(MemoryPuzzleContent.TimelineKey + "_hint") == "3", "timeline offers progressive clues without silently solving");
            Capture("07-timeline-in-progress.png");
            yield return null;
            puzzle.ConfirmButton.onClick.Invoke();
            yield return null;
            Capture("07c-timeline-errors.png");
            yield return null;
            puzzle.CellButtons[2].onClick.Invoke();
            yield return null;
            Capture("07b-timeline-selected.png");
            yield return null;
            puzzle.CellButtons[2].onClick.Invoke();
            yield return null;
            SetVerificationResolution(1024, 768);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            Check(Screen.width == 1024 && Screen.height == 768 && puzzle.CellButtons.All(CanHit)
                && CanHit(puzzle.ConfirmButton), "nine-photo board and confirmation remain reachable at 1024 x 768");
            Capture("10-timeline-4x3.png");
            yield return null;
            SetVerificationResolution(1920, 1080);
            yield return null;
            yield return null;
            var beforeTitle = puzzle.SerializedProgress;
            GalgameSession.ReturnToTitle(story.CaptureSaveData());
            yield return null;
            yield return null;
            GameObject.Find("ContinueJourney").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            yield return null;
            story = FindAnyObjectByType<GalgameController>();
            puzzle = story.PuzzleView;
            Check(puzzle != null && puzzle.SerializedProgress == beforeTitle, "title auto-continue restores an unfinished photo puzzle");
            var timelineSave = story.CaptureSaveData();
            story.ApplySaveData(returnPoint);
            Check(!story.PuzzleView.gameObject.activeSelf && Current(story).type == NovelCommandType.Hotspot,
                "loading an older exploration save closes the puzzle cleanly");
            story.ApplySaveData(timelineSave);
            puzzle = story.PuzzleView;
            var steps = 0;
            while (!puzzle.IsSolved)
            {
                SolvePuzzleStep(puzzle);
                Check(++steps < 12, "timeline solves through visible button interactions", false);
            }
            Check(puzzle.IsSolved && puzzle.SerializedProgress == "0,1,2,3,4,5,6,7,8", "all nine photos can be assembled through the UI");
            Capture("08-timeline-complete.png");
            yield return null;
            puzzle.ConfirmButton.onClick.Invoke();
            Check(!puzzle.gameObject.activeSelf && story.State.VariableMatches("memory_6", "==", "true"), "timeline completion resumes the corridor reveal");
            story.ApplySaveData(returnPoint);
            Check(story.State.GetVariable(MemoryPuzzleContent.LampsKey) == "" && story.State.GetVariable(MemoryPuzzleContent.TimelineKey) == "",
                "loading an earlier save rolls back later puzzle progress");
            foreach (var legacyLabel in new[] { "basement_input", "corridor_input" })
            {
                var oldInputSave = JsonUtility.FromJson<GalgameSaveData>(JsonUtility.ToJson(returnPoint));
                oldInputSave.commandLabel = legacyLabel;
                oldInputSave.commandOffset = 1;
                story.ApplySaveData(oldInputSave);
                Check(story.PuzzleView.gameObject.activeSelf && Current(story).type == NovelCommandType.Puzzle && !story.PuzzleView.IsSolved,
                    "phase-one input save opens the visual puzzle at " + legacyLabel);
            }
            story.ApplySaveData(returnPoint);
            Time.timeScale = 1;
            foreach (var presentation in new[] { "basement_enter", "playground_enter", "shop_enter", "corridor_enter" })
            {
                story.TryJumpToLabel(presentation);
                yield return new WaitForSecondsRealtime(0.65f);
                story.dialogueView.CompleteTyping();
                Capture("11-story-" + presentation + ".png");
                yield return null;
            }
            // Verify ambient audio, Backlog, Auto-Play, and Hide-UI mode on shop_enter dialogue
            story.TryJumpToLabel("shop_enter");
            yield return new WaitForSecondsRealtime(0.45f);
            story.dialogueView.CompleteTyping();
            Check(story.State.CurrentAmbienceKey == "amb_cicadas" && story.audioService != null && story.audioService.CurrentAmbienceKey == "amb_cicadas",
                "chapter ambient soundscape loads and syncs with audio service");
            story.OpenBacklog();
            yield return null;
            Check(story.IsBacklogOpen && story.BacklogView != null && story.BacklogView.IsOpen && story.State.History.Count > 0,
                "dialogue backlog opens with recorded history");
            Capture("12-dialogue-backlog.png");
            yield return null;
            story.CloseBacklog();
            Check(!story.IsBacklogOpen, "dialogue backlog closes cleanly");
            story.ToggleAutoPlay();
            Check(story.IsAutoPlayMode, "auto-play mode toggles on");
            story.ToggleAutoPlay();
            Check(!story.IsAutoPlayMode, "auto-play mode toggles off");
            story.SetUiHidden(true);
            var dialogueVisibility = story.dialogueView.GetComponent<CanvasGroup>();
            Check(story.IsUiHidden && dialogueVisibility.alpha == 0f && !dialogueVisibility.blocksRaycasts,
                "hide-UI mode conceals dialogue chrome and disables its pointer targets");
            story.SetUiHidden(false);
            Check(!story.IsUiHidden && dialogueVisibility.alpha == 1f && dialogueVisibility.blocksRaycasts,
                "exiting hide-UI restores dialogue chrome and pointer targets");

            yield return VerifyReadingRegressions(story);
            story = FindAnyObjectByType<GalgameController>();

            // Capture both ending CGs in real Play Mode (advancing cleanly past epilogue transition waits)
            story.TryJumpToLabel("true_end");
            Time.timeScale = 60f;
            for (var step = 0; step < 60 && story.State.CurrentCgKey != "ending_aurora_reunion"; step++)
            {
                Advance(story);
                yield return null;
            }
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(0.45f);
            story.dialogueView.CompleteTyping();
            Check(story.State.CurrentCgKey == "ending_aurora_reunion", "true ending displays aurora reunion CG");
            Capture("11-story-true_end.png");
            yield return null;

            story.TryJumpToLabel("forget_end");
            Time.timeScale = 60f;
            for (var step = 0; step < 40 && story.State.CurrentCgKey != "ending_summer_gate"; step++)
            {
                Advance(story);
                yield return null;
            }
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(0.45f);
            story.dialogueView.CompleteTyping();
            Check(story.State.CurrentCgKey == "ending_summer_gate", "forget ending displays summer gate sunset CG");
            Capture("11-story-forget_end.png");
            yield return null;
            story.ApplySaveData(returnPoint);
            GalgameGalleryCatalog.ClearRuntimeOnlyUnlocks();
        }

        private static bool CanHit(UnityEngine.UI.Button button)
        {
            var rect = (RectTransform)button.transform;
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            if (point.x < 0 || point.x > Screen.width || point.y < 0 || point.y > Screen.height) return false;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            return hits.Count > 0 && hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>() == button;
        }

        private void ClickThroughPointer(UnityEngine.UI.Button button)
        {
            Check(CanHit(button), "visible puzzle button accepts pointer input", false);
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
        }

        // Unity exposes fixed Game View sizes through editor internals only. Keep added sizes temporary.
        private void SetVerificationResolution(int width, int height)
        {
            var assembly = typeof(EditorWindow).Assembly;
            verificationGameView = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
            sizeSelection = verificationGameView.GetType().GetProperty("selectedSizeIndex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (originalSizeIndex < 0) originalSizeIndex = (int)sizeSelection.GetValue(verificationGameView);
            var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes = singleton.GetProperty("instance").GetValue(null);
            var groupType = assembly.GetType("UnityEditor.GameViewSizeGroupType");
            sizeGroup = sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(groupType, "Standalone") });
            var fixedType = assembly.GetType("UnityEditor.GameViewSizeType");
            var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"), new[] { Enum.Parse(fixedType, "FixedResolution"), width, height, (object)("Xiafeng " + width + "x" + height) });
            var addedIndex = (int)sizeGroup.GetType().GetMethod("GetTotalCount").Invoke(sizeGroup, null);
            sizeGroup.GetType().GetMethod("AddCustomSize").Invoke(sizeGroup, new[] { size });
            addedSizeIndices.Add(addedIndex);
            sizeSelection.SetValue(verificationGameView, addedIndex);
            verificationGameView.Repaint();
        }

        private void RestoreVerificationResolution()
        {
            if (addedSizeIndices.Count == 0) return;
            if (originalSizeIndex >= 0) sizeSelection.SetValue(verificationGameView, originalSizeIndex);
            for (var i = addedSizeIndices.Count - 1; i >= 0; i--)
            {
                sizeGroup.GetType().GetMethod("RemoveCustomSize").Invoke(sizeGroup, new object[] { addedSizeIndices[i] });
            }
            addedSizeIndices.Clear();
            originalSizeIndex = -1;
            verificationGameView.Repaint();
        }

        private static void SolvePuzzleStep(GalgamePuzzleView puzzle)
        {
            if (puzzle.IsSolved) { puzzle.ConfirmButton.onClick.Invoke(); return; }
            if (puzzle.PuzzleId == "lamps")
            {
                var prefix = new MemoryLampPuzzle(puzzle.SerializedProgress).Count;
                puzzle.CellButtons[new[] { 2, 4, 1, 5, 3, 0 }[prefix]].onClick.Invoke();
                return;
            }
            var order = new MemoryTimelinePuzzle(puzzle.SerializedProgress).Order;
            for (var slot = 0; slot < 9; slot++)
            {
                if (order[slot] == slot) continue;
                var matching = 0;
                while (order[matching] != slot) matching++;
                puzzle.CellButtons[slot].onClick.Invoke();
                puzzle.CellButtons[matching].onClick.Invoke();
                return;
            }
        }

        private static NovelCommand Current(GalgameController controller)
        {
            var script = (NovelScript)typeof(GalgameController).GetField("script", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(controller);
            return script[controller.CurrentCommandIndex];
        }

        private void Advance(GalgameController controller)
        {
            if (!controller.CanSaveGame) return;
            var command = Current(controller);
            switch (command.type)
            {
                case NovelCommandType.Puzzle:
                    SolvePuzzleStep(controller.PuzzleView);
                    break;
                case NovelCommandType.Say:
                    controller.dialogueView.CompleteTyping();
                    Invoke(controller, "HandleAdvanceRequested");
                    break;
                case NovelCommandType.Input:
                    var inputView = controller.inputView;
                    Check(inputView != null && inputView.inputField != null && inputView.submitButton != null, "input command exposes active input UI", false);
                    var limit = inputView.inputField.characterLimit;
                    Check(limit == 0 || limit >= command.compareValue.Length, "input field characterLimit accepts expected password: " + command.compareValue, false);
                    inputView.inputField.text = command.compareValue;
                    Check(inputView.inputField.text == command.compareValue, "input field retains full password text: " + command.compareValue, false);
                    inputView.submitButton.onClick.Invoke();
                    break;
                case NovelCommandType.Choice:
                    var choices = command.choices.Where(choice => choice.IsAvailable(controller.State)).ToList();
                    var preference = new[] { "prologue_who", "classroom_enter", "classmate_car", "library_enter", "library_to_be_continued", "basement_input", "playground_truth", "playground_real", "shop_input", "corridor_input", "gate_enter", "gate_left", forgetEnding ? "forget_end" : "true_end", "playground_enter", "shop_enter", "corridor_enter" };
                    var selected = preference.Select(target => choices.FirstOrDefault(choice => choice.targetLabel == target)).FirstOrDefault(choice => choice != null) ?? choices[0];
                    Invoke(controller, "HandleChoiceSelected", selected);
                    break;
                case NovelCommandType.Hotspot:
                    var hotspots = command.hotspots.Where(hotspot => hotspot.IsAvailable(controller.State)).ToList();
                    var route = new[] { "classroom_safe_down", "c1_password_input", "c1_box_sketchbook", "c1_box_note", "c1_box_fragment", "library_entry_to_3", "library_3_to_4", "library_4_to_5", "lib_password", "library_7_get_key", "playground_truth", "shop_input" };
                    var hotspot = route.Select(target => hotspots.FirstOrDefault(item => item.targetLabel == target)).FirstOrDefault(item => item != null) ?? hotspots[0];
                    Invoke(controller, "HandleHotspotSelected", hotspot);
                    break;
            }
        }

        private static bool GraphicsFormatHasAlpha(Texture2D texture)
        {
            return texture != null && UnityEngine.Experimental.Rendering.GraphicsFormatUtility.HasAlphaChannel(texture.graphicsFormat);
        }

        [MenuItem("Galgame/Build Windows Player")]
        public static void BuildWindowsPlayer()
        {
            var outDir = Environment.GetEnvironmentVariable("XIAFENG_BUILD_OUTPUT");
            if (string.IsNullOrEmpty(outDir)) outDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Windows64");
            Directory.CreateDirectory(outDir);
            var exePath = Path.Combine(outDir, "Xiafeng.exe");
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"BUILD RESULT: {summary.result} size={summary.totalSize} errors={summary.totalErrors} warnings={summary.totalWarnings} path={exePath}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
            }
        }

        private static void Invoke(object target, string method, params object[] arguments)
        {
            target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, arguments);
        }

        private void Check(bool condition, string description, bool record = true)
        {
            if (!condition) throw new InvalidOperationException(description);
            if (record) { checks.Add(description); Debug.Log("STORY PASS: " + description); }
        }

        private void Capture(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(output, name));

        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error) Finish(message + "\n" + stack);
        }

        private void Finish(string error)
        {
            if (finished) return;
            finished = true;
            Application.logMessageReceived -= OnLog;
            RestoreVerificationResolution();
            GalgameGalleryCatalog.ClearRuntimeOnlyUnlocks();
            GalgameGalleryCatalog.PersistToPlayerPrefs = true;
            DataManager.Instance.SoundVolume = originalMusic;
            DataManager.Instance.SfxVolume = originalSfx;
            Time.timeScale = 1;
            var text = string.Join("\n", checks) + "\n\n" + (error == null ? "PASS" : "FAIL\n" + error);
            File.WriteAllText(Path.Combine(output, "verification.txt"), text);
            Debug.Log("STORY RESULT: " + (error == null ? "PASS" : "FAIL") + " " + output);
            if (Application.isBatchMode || Environment.GetEnvironmentVariable("XIAFENG_EXIT_AFTER_VERIFICATION") == "1") EditorApplication.Exit(error == null ? 0 : 1);
            else EditorApplication.isPlaying = false;
        }
    }
}
#endif
