using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace GalgameFramework
{
    /// <summary>
    /// Strictly opt-in standalone player verification harness. Inactive during normal play;
    /// activates only when launched with --xiafeng-standalone-check=&lt;outputDir&gt;.
    /// Runs real normal-speed (Time.timeScale = 1.0) reading, save/load, .bak, Escape,
    /// gallery 0/1/2, puzzle, dual-ending, and Profiler memory checks inside the built Windows player.
    /// </summary>
    public sealed class GalgameStandaloneVerifier : MonoBehaviour
    {
        private const string ArgPrefix = "--xiafeng-standalone-check=";
        private readonly List<string> checks = new List<string>();
        private readonly List<string> telemetry = new List<string>();
        private string outputDir;
        private bool finished;
        private float originalMusic;
        private float originalSfx;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoAttachIfRequested()
        {
            var args = Environment.GetCommandLineArgs();
            string targetDir = null;
            foreach (var arg in args)
            {
                if (arg != null && arg.StartsWith(ArgPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    targetDir = arg.Substring(ArgPrefix.Length).Trim('"');
                    break;
                }
            }

            if (string.IsNullOrWhiteSpace(targetDir)) return;
            var go = new GameObject("GalgameStandaloneVerifier");
            DontDestroyOnLoad(go);
            var verifier = go.AddComponent<GalgameStandaloneVerifier>();
            verifier.outputDir = targetDir;
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(outputDir);
            GalgameSaveService.TestSaveDirectory = Path.Combine(outputDir, "saves");
            GalgameGalleryCatalog.PersistToPlayerPrefs = false;
            GalgameGalleryCatalog.ClearRuntimeOnlyUnlocks();
            originalMusic = DataManager.Instance.SoundVolume;
            originalSfx = DataManager.Instance.SfxVolume;
            Application.logMessageReceived += HandleLog;
            Time.timeScale = 1f;

            yield return null;
            yield return null;

            Check(SceneManager.GetActiveScene().name == GalgameSession.TitleScene, "standalone boots cleanly to Cover scene");
            RecordTelemetry("1_Cover_Standalone");
            Capture("standalone_01_cover.png");
            yield return null;

            // Start new game and run REAL normal-speed reading, hide-UI, auto-play, backlog, Escape, gallery 0/2
            GalgameSession.StartNewGame();
            yield return new WaitForSecondsRealtime(0.45f);
            var story = FindAnyObjectByType<GalgameController>();
            Check(story != null && SceneManager.GetActiveScene().name == GalgameSession.StoryScene, "standalone transitions Cover -> Story cleanly");

            // Normal-speed hide-during-typing + auto-play test at Time.timeScale = 1.0
            story.TryJumpToLabel("shop_enter");
            yield return new WaitForSecondsRealtime(0.55f);
            var line = Current(story);
            story.dialogueView.ShowLine(line.speaker, line.text, 35f);
            var beforeHide = story.dialogueView.bodyText.text.Length;
            Check(story.dialogueView.IsTyping && beforeHide < line.text.Length, "standalone normal-speed typing starts cleanly");
            story.dialogueView.hideUiButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.25f);
            Check(story.IsUiHidden && !CanHit(story.dialogueView.autoButton), "standalone hide-UI conceals dialogue and blocks clicks");
            story.TryConsumeEscape();
            story.SessionMenu.HandleEscapePressed();
            Check(!story.IsUiHidden && !story.SessionMenu.IsOpen && story.dialogueView.bodyText.text.Length > beforeHide,
                "standalone Escape restores typing without opening pause menu on same frame");

            var beforeAutoIdx = story.CurrentCommandIndex;
            story.dialogueView.autoButton.onClick.Invoke();
            var deadline = Time.realtimeSinceStartup + 8f;
            while (story.CurrentCommandIndex == beforeAutoIdx && Time.realtimeSinceStartup < deadline)
                yield return null;
            Check(story.CurrentCommandIndex != beforeAutoIdx, "standalone normal-speed auto-play advances after hide/restore");
            story.SetAutoPlay(false);
            story.dialogueView.CompleteTyping();
            yield return null;
            Capture("standalone_02_shop_dialogue.png");
            yield return new WaitForEndOfFrame();
            yield return null;

            // Locked 0/2 gallery spoiler check in standalone
            story.SessionMenu.OpenGallery();
            yield return null;
            var gallery = story.SessionMenu.GalleryView;
            Check(gallery != null && gallery.IsOpen
                && gallery.GetEndingStatusText(0) == "未解锁" && gallery.GetEndingStatusText(1) == "未解锁"
                && !gallery.GetEndingTitleText(0).Contains("遗忘") && !gallery.GetEndingTitleText(1).Contains("极光"),
                "standalone locked gallery hides ending spoilers at 0/2");
            Capture("standalone_03_gallery_locked.png");
            yield return null;
            story.SessionMenu.Close();

            // Backlog + save/load + backup-only restore + map roundtrip
            var snap = story.CaptureSaveData();
            story.SaveToSlot(0);
            story.SaveToSlot(0);
            var slot0 = Path.Combine(GalgameSaveService.TestSaveDirectory, "galgame_save_slot_0.json");
            File.Delete(slot0);
            Check(story.saveService.HasSave(0) && story.saveService.TryLoad(0, out var bakLoaded)
                && bakLoaded.history.Count == snap.history.Count,
                "standalone backup-only slot loads with intact dialogue history");
            story.LoadFromSlot(0);
            Check(story.State.History.Count == snap.history.Count, "standalone load does not duplicate resumed dialogue line");

            // Escape closing backlog same-frame check
            story.OpenBacklog();
            yield return null;
            Check(story.IsBacklogOpen, "standalone backlog opens cleanly");
            story.TryConsumeEscape();
            story.SessionMenu.HandleEscapePressed();
            Check(!story.IsBacklogOpen && !story.SessionMenu.IsOpen, "standalone Escape closes backlog without opening pause menu");

            // Verify both puzzles, both endings, and single/dual gallery unlocks in standalone!
            story.TryJumpToLabel("basement_input");
            yield return null;
            Check(story.PuzzleView != null && story.PuzzleView.gameObject.activeSelf && story.PuzzleView.PuzzleId == "lamps",
                "standalone opens Memory Lamps visual puzzle");
            foreach (var lamp in new[] { 2, 4, 1, 5, 3, 0 }) story.PuzzleView.CellButtons[lamp].onClick.Invoke();
            Check(story.PuzzleView.IsSolved, "standalone solves Memory Lamps puzzle");
            Capture("standalone_04_lamps_solved.png");
            yield return null;
            story.PuzzleView.ConfirmButton.onClick.Invoke();

            story.TryJumpToLabel("corridor_input");
            yield return null;
            Check(story.PuzzleView.gameObject.activeSelf && story.PuzzleView.PuzzleId == "timeline",
                "standalone opens Photo Timeline visual puzzle");
            var order = new MemoryTimelinePuzzle(story.PuzzleView.SerializedProgress).Order;
            for (var s = 0; s < 9; s++)
            {
                order = new MemoryTimelinePuzzle(story.PuzzleView.SerializedProgress).Order;
                if (order[s] == s) continue;
                var m = 0;
                while (order[m] != s) m++;
                story.PuzzleView.CellButtons[s].onClick.Invoke();
                story.PuzzleView.CellButtons[m].onClick.Invoke();
            }
            Check(story.PuzzleView.IsSolved, "standalone solves Photo Timeline puzzle");
            Capture("standalone_05_timeline_solved.png");
            yield return null;
            story.PuzzleView.ConfirmButton.onClick.Invoke();

            // Run True Ending cleanly in standalone (at normal speed for key CG display)
            story.TryJumpToLabel("true_end");
            var endDeadline = Time.realtimeSinceStartup + 15f;
            while (SceneManager.GetActiveScene().name == GalgameSession.StoryScene && Time.realtimeSinceStartup < endDeadline)
            {
                if (story.State.CurrentCgKey == "ending_aurora_reunion" && Current(story).type == NovelCommandType.Say)
                {
                    yield return new WaitForSecondsRealtime(0.45f);
                    story.dialogueView.CompleteTyping();
                    yield return null;
                    Capture("standalone_06_true_end.png");
                    yield return new WaitForEndOfFrame();
                    yield return null;
                    break;
                }
                if (story.CanSaveGame && Current(story).type == NovelCommandType.Say)
                {
                    story.dialogueView.CompleteTyping();
                    Invoke(story, "HandleAdvanceRequested");
                }
                yield return null;
            }
            Check(story.State.CurrentCgKey == "ending_aurora_reunion", "standalone displays True Ending aurora CG");
            // Complete true_end to Decryption map
            Time.timeScale = 20f;
            endDeadline = Time.realtimeSinceStartup + 15f;
            while (SceneManager.GetActiveScene().name != GalgameSession.MapScene && Time.realtimeSinceStartup < endDeadline)
            {
                var c = FindAnyObjectByType<GalgameController>();
                if (c != null && c.CanSaveGame && Current(c).type == NovelCommandType.Say)
                {
                    c.dialogueView.CompleteTyping();
                    Invoke(c, "HandleAdvanceRequested");
                }
                yield return null;
            }
            Time.timeScale = 1f;
            yield return null;
            Check(SceneManager.GetActiveScene().name == GalgameSession.MapScene
                && GalgameChapterCatalog.HasFlag(GalgameSession.Current, "ending_true"),
                "standalone True Ending returns to Campus Map with ending_true recorded");

            // Check 1/2 gallery state on Map
            var mapMenu = FindAnyObjectByType<GalgameSessionMenu>();
            mapMenu.OpenGallery();
            yield return null;
            Check(mapMenu.GalleryView.GetEndingStatusText(1) == "已达成" && mapMenu.GalleryView.GetEndingStatusText(0) == "未解锁",
                "standalone single-ending gallery shows true ending and keeps forget ending locked");
            mapMenu.Close();

            // Run Forget Ending cleanly in standalone (unlock all 6 preceding chapters to revisit chapter 7)
            for (var ch = 1; ch <= 6; ch++)
            {
                GalgameChapterCatalog.SetFlag(GalgameSession.Current, $"chapter_{ch}_complete");
            }
            Check(GalgameSession.EnterChapter(6), "standalone revisits final chapter from Campus Map");
            var loadDeadline = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != GalgameSession.StoryScene && Time.realtimeSinceStartup < loadDeadline)
            {
                yield return null;
            }
            yield return null;
            story = FindAnyObjectByType<GalgameController>();
            Check(story != null, "standalone loads Story controller for Forget Ending revisit");
            story.TryJumpToLabel("forget_end");
            endDeadline = Time.realtimeSinceStartup + 15f;
            while (SceneManager.GetActiveScene().name == GalgameSession.StoryScene && Time.realtimeSinceStartup < endDeadline)
            {
                if (story.State.CurrentCgKey == "ending_summer_gate" && Current(story).type == NovelCommandType.Say)
                {
                    yield return new WaitForSecondsRealtime(0.45f);
                    story.dialogueView.CompleteTyping();
                    yield return null;
                    Capture("standalone_07_forget_end.png");
                    yield return new WaitForEndOfFrame();
                    yield return null;
                    break;
                }
                if (story.CanSaveGame && Current(story).type == NovelCommandType.Say)
                {
                    story.dialogueView.CompleteTyping();
                    Invoke(story, "HandleAdvanceRequested");
                }
                yield return null;
            }
            Check(story.State.CurrentCgKey == "ending_summer_gate", "standalone displays Forget Ending summer gate CG");
            Time.timeScale = 20f;
            endDeadline = Time.realtimeSinceStartup + 15f;
            while (SceneManager.GetActiveScene().name != GalgameSession.MapScene && Time.realtimeSinceStartup < endDeadline)
            {
                var c = FindAnyObjectByType<GalgameController>();
                if (c != null && c.CanSaveGame && Current(c).type == NovelCommandType.Say)
                {
                    c.dialogueView.CompleteTyping();
                    Invoke(c, "HandleAdvanceRequested");
                }
                yield return null;
            }
            Time.timeScale = 1f;
            yield return null;
            Check(SceneManager.GetActiveScene().name == GalgameSession.MapScene
                && GalgameChapterCatalog.HasFlag(GalgameSession.Current, "ending_forget")
                && GalgameChapterCatalog.HasFlag(GalgameSession.Current, "ending_true"),
                "standalone preserves both endings on Campus Map");

            RecordTelemetry("2_CompletedMap_Standalone_Peak");
            var op = Resources.UnloadUnusedAssets();
            while (!op.isDone) yield return null;
            GC.Collect();
            yield return null;
            RecordTelemetry("3_CompletedMap_Standalone_AfterUnload");
            var topTextures = Resources.FindObjectsOfTypeAll<Texture2D>()
                .Select(t => new { t.name, t.width, t.height, fmt = t.format.ToString(), pixels = (long)t.width * t.height })
                .OrderByDescending(x => x.pixels)
                .Take(8);
            telemetry.Add("Top 8 Largest Standalone Textures Loaded After Unload (by resolution):");
            foreach (var item in topTextures)
            {
                telemetry.Add($"  {item.width,4}x{item.height,-4} | {item.fmt,-10} | {item.name}");
            }

            var finalMenu = FindAnyObjectByType<GalgameSessionMenu>();
            finalMenu.OpenGallery();
            yield return null;
            Capture("standalone_08_gallery_unlocked.png");
            yield return new WaitForEndOfFrame();
            yield return null;
            finalMenu.Close();

            Finish(null);
        }

        private void RecordTelemetry(string label)
        {
            var alloc = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
            var res = Profiler.GetTotalReservedMemoryLong() / (1024f * 1024f);
            var mono = Profiler.GetMonoUsedSizeLong() / (1024f * 1024f);
            var texObjs = Resources.FindObjectsOfTypeAll<Texture2D>();
            var audioObjs = Resources.FindObjectsOfTypeAll<AudioClip>();
            telemetry.Add($"[{label}] UnityAlloc={alloc:F1}MiB UnityReserved={res:F1}MiB Mono={mono:F1}MiB LoadedTexCount={texObjs.Length} LoadedAudioCount={audioObjs.Length}");
        }

        private static NovelCommand Current(GalgameController controller)
        {
            var script = (NovelScript)typeof(GalgameController).GetField("script", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(controller);
            return script[controller.CurrentCommandIndex];
        }

        private static bool CanHit(UnityEngine.UI.Button button)
        {
            if (button == null || !button.gameObject.activeInHierarchy) return false;
            var rect = (RectTransform)button.transform;
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            if (point.x < 0 || point.x > Screen.width || point.y < 0 || point.y > Screen.height) return false;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            return hits.Count > 0 && hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>() == button;
        }

        private static void Invoke(object target, string method, params object[] args)
        {
            target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(target, args);
        }

        private void Check(bool cond, string desc)
        {
            if (!cond) Finish("FAILED: " + desc);
            checks.Add(desc);
        }

        private void Capture(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(outputDir, name));

        private void HandleLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error) Finish(message + "\n" + stack);
        }

        private void Finish(string error)
        {
            if (finished) return;
            finished = true;
            Application.logMessageReceived -= HandleLog;
            GalgameGalleryCatalog.ClearRuntimeOnlyUnlocks();
            GalgameGalleryCatalog.PersistToPlayerPrefs = true;
            GalgameSaveService.TestSaveDirectory = null;
            DataManager.Instance.SoundVolume = originalMusic;
            DataManager.Instance.SfxVolume = originalSfx;
            Time.timeScale = 1f;
            var lines = new List<string>
            {
                "Xiafeng Standalone Windows Player Verification",
                "Timestamp: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                "Resolution: " + Screen.width + "x" + Screen.height + " | Graphics: " + SystemInfo.graphicsDeviceName,
                "",
                "--- Memory Telemetry ---"
            };
            lines.AddRange(telemetry);
            lines.Add("");
            lines.Add("--- Checks (" + checks.Count + ") ---");
            lines.AddRange(checks);
            lines.Add("");
            lines.Add(error == null ? "PASS" : "FAIL\n" + error);
            File.WriteAllText(Path.Combine(outputDir, "standalone_verification.txt"), string.Join("\n", lines));
            Application.Quit(error == null ? 0 : 1);
        }
    }
}
