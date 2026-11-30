#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UI;

namespace GalgameFramework.Editor
{
    public sealed partial class GalgameIntegrationProbe
    {
        private void VerifyBackupOnlySlot(GalgameController story, string path, int expectedIndex)
        {
            Check(story.saveService.HasSave(4) && story.saveService.TryLoad(4, out _),
                "backup-only slot is reported as an available save");
            story.TryJumpToLabel("shop_input");
            story.OpenLoadMenu();
            Check(story.saveLoadView.slotButtons[4].interactable && story.GetSaveSlotSummary(4) != "空存档",
                "backup-only slot remains selectable and has a valid summary");
            story.saveLoadView.slotButtons[4].onClick.Invoke();
            Check(story.CurrentCommandIndex == expectedIndex && Current(story).type == NovelCommandType.Hotspot,
                "loading a backup-only slot restores the saved investigation");

            File.WriteAllText(path + ".bak", "{corrupted-json");
            Check(!story.saveService.HasSave(4) && !story.saveService.TryLoad(4, out _),
                "unreadable backup without a primary is not offered as a save");
            File.Delete(path + ".bak");
            Check(!story.saveService.HasSave(4) && !story.saveService.TryLoad(4, out _),
                "slot with neither primary nor backup stays empty");
        }

        private IEnumerator VerifyReadingRegressions(GalgameController story)
        {
            Time.timeScale = 1f;
            var line = Current(story);
            story.dialogueView.ShowLine(line.speaker, line.text, 40f);
            var beforeHide = story.dialogueView.bodyText.text.Length;
            Check(story.dialogueView.IsTyping && beforeHide < line.text.Length,
                "hide-during-typing regression starts on a partially displayed story line");
            story.dialogueView.hideUiButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.15f);
            Check(story.IsUiHidden && story.dialogueView.gameObject.activeInHierarchy
                && !CanHit(story.dialogueView.autoButton),
                "hidden dialogue keeps its typewriter alive without accepting pointer hits");
            story.SetUiHidden(false);
            yield return null;
            Check(story.dialogueView.bodyText.text.Length > beforeHide && CanHit(story.dialogueView.autoButton),
                "restoring mid-typing dialogue preserves progress and restores clickable controls");

            // Exercise a second hide/restore while the same coroutine is still active.
            story.SetUiHidden(true);
            yield return new WaitForSecondsRealtime(0.1f);
            story.SetUiHidden(false);
            var beforeAuto = story.CurrentCommandIndex;
            story.dialogueView.autoButton.onClick.Invoke();
            var deadline = Time.realtimeSinceStartup + 8f;
            while (story.CurrentCommandIndex == beforeAuto && Time.realtimeSinceStartup < deadline)
                yield return null;
            Check(story.CurrentCommandIndex != beforeAuto,
                "auto-play advances naturally after repeated hide/restore during typing");
            story.SetAutoPlay(false);

            // Hiding for longer than a full line must not advance the story by itself.
            story.TryJumpToLabel("shop_enter");
            line = Current(story);
            story.dialogueView.ShowLine(line.speaker, line.text, 1000f);
            story.SetUiHidden(true);
            deadline = Time.realtimeSinceStartup + 4f;
            while (story.dialogueView.IsTyping && Time.realtimeSinceStartup < deadline)
                yield return null;
            Check(!story.dialogueView.IsTyping && story.dialogueView.bodyText.text == line.text
                && Current(story) == line,
                "hidden dialogue finishes typing without advancing the story");
            story.SetUiHidden(false);
            // Let the existing background transition finish before taking visual evidence.
            yield return new WaitForSecondsRealtime(story.stageView.sceneFadeDuration + 0.1f);
            Capture("14-hide-ui-restored.png");
            yield return null;

            var expected = story.CaptureSaveData();
            Check(expected.history.Count > 1 && HistoryMatches(story.State.History, expected.history),
                "story snapshot captures the complete bounded dialogue history");
            var last = expected.history.Count - 1;
            var originalText = expected.history[last].text;
            expected.history[last].text = "snapshot mutation must not change live history";
            Check(story.State.History[last].text == originalText,
                "captured dialogue history does not share mutable lines with live state");
            expected.history[last].text = originalText;

            story.OpenSaveMenu();
            story.saveLoadView.slotButtons[3].onClick.Invoke();
            story.saveLoadView.closeButton.onClick.Invoke();
            story.TryJumpToLabel("playground_enter");
            story.OpenLoadMenu();
            story.saveLoadView.slotButtons[3].onClick.Invoke();
            Check(HistoryMatches(story.State.History, expected.history),
                "manual save and load preserve dialogue history without duplicating the current line");
            for (var i = 0; i < 3; i++) story.ApplySaveData(story.CaptureSaveData());
            Check(HistoryMatches(story.State.History, expected.history),
                "repeated save restores do not grow the dialogue backlog");

            story.TryJumpToLabel("shop_enter");
            var repeated = story.State.History;
            Check(repeated.Count == Mathf.Min(story.config.maxHistoryLines, expected.history.Count + 1)
                && repeated[repeated.Count - 1].text == originalText
                && repeated[repeated.Count - 2].text == originalText,
                "ordinary revisits still record consecutive identical dialogue lines");
            expected = story.CaptureSaveData();

            var bounded = new GalgameRuntimeState();
            bounded.LoadFromSave(expected, 2);
            Check(bounded.History.Count == 2
                && bounded.History[0].text == expected.history[expected.history.Count - 2].text
                && bounded.History[1].text == expected.history[expected.history.Count - 1].text,
                "restored dialogue history keeps the newest entries within its configured limit");
            var independent = GalgameSession.Clone(expected);
            bounded.LoadFromSave(independent, 2);
            independent.history[independent.history.Count - 1].text = "loaded snapshot mutation";
            Check(bounded.History[1].text == originalText,
                "restored dialogue history does not share mutable lines with its save data");

            // Exercise real scene transfers, manual backup recovery and disk autosave continuation.
            story.OpenCampusMap();
            yield return null;
            yield return null;
            Check(SceneManager.GetActiveScene().name == GalgameSession.MapScene
                && HistoryMatches(GalgameSession.Current.history, expected.history),
                "campus map snapshot retains dialogue history");
            var map = FindAnyObjectByType<SceneMapController>();
            var reader = map.GetComponent<GalgameSaveService>();
            var mapSave = GalgameSession.CaptureMap();
            Check(reader.Save(3, mapSave) && reader.Save(3, mapSave), "map dialogue history writes to primary and backup saves");
            File.Delete(Path.Combine(GalgameSaveService.TestSaveDirectory, "galgame_save_slot_3.json"));
            GalgameSession.ReturnToTitle(mapSave);
            yield return null;
            yield return null;
            FindAnyObjectByType<CoverController>().LoadSaveSlot(3);
            yield return null;
            yield return null;
            Check(SceneManager.GetActiveScene().name == GalgameSession.MapScene
                && HistoryMatches(GalgameSession.Current.history, expected.history),
                "cover slot loader restores a backup-only map save with dialogue history");
            GalgameSession.ReturnToTitle(GalgameSession.CaptureMap());
            yield return null;
            yield return null;
            Check(GalgameSession.ContinueGame(), "automatic continuation reads the saved dialogue history");
            yield return null;
            yield return null;
            Check(SceneManager.GetActiveScene().name == GalgameSession.MapScene
                && HistoryMatches(GalgameSession.Current.history, expected.history),
                "title auto-continue preserves map dialogue history");
            GalgameSession.ResumeFromMap();
            yield return null;
            yield return null;
            story = FindAnyObjectByType<GalgameController>();
            Check(story != null && story.CurrentCommandIndex == expected.commandIndex
                && HistoryMatches(story.State.History, expected.history),
                "returning from the map restores dialogue and backlog without an extra entry");
            yield return new WaitForSecondsRealtime(story.stageView.sceneFadeDuration + 0.1f);
            story.OpenBacklog();
            Capture("15-backlog-after-continue.png");
            yield return null;
            story.CloseBacklog();

            // Write an actual old-format JSON file: no history field at all.
            var legacy = GalgameSession.Clone(expected);
            legacy.history.Clear();
            var legacyJson = JsonUtility.ToJson(legacy).Replace(",\"history\":[]", "");
            Check(!legacyJson.Contains("\"history\""), "legacy fixture omits dialogue history", false);
            File.WriteAllText(Path.Combine(GalgameSaveService.TestSaveDirectory, "galgame_save_slot_3.json"), legacyJson);
            story.LoadFromSlot(3);
            Check(story.State.History.Count == 1 && story.State.History[0].text == originalText
                && story.CurrentCommandIndex == expected.commandIndex,
                "older saves without dialogue history still load and record the resumed line");
            story.ApplySaveData(expected);
            yield return VerifyFollowupRegressions(story, expected);
        }

        private IEnumerator VerifyFollowupRegressions(GalgameController story, GalgameSaveData baseline)
        {
            // 1. Escape same-frame sequencing: closing Backlog or Hide-UI must NEVER open pause menu on the same frame
            story.TryJumpToLabel("shop_enter");
            yield return null;
            story.OpenBacklog();
            Check(story.IsBacklogOpen && !story.SessionMenu.IsOpen, "backlog opens while pause menu stays closed");
            // Case A: menu checks Escape while backlog is still open
            story.SessionMenu.HandleEscapePressed();
            Check(!story.SessionMenu.IsOpen, "Escape does not open pause menu before backlog closes");
            // Case B: controller consumes Escape to close backlog, then menu receives Escape on the SAME frame
            Check(story.TryConsumeEscape() && !story.IsBacklogOpen, "Escape closes dialogue backlog cleanly");
            story.SessionMenu.HandleEscapePressed();
            Check(!story.SessionMenu.IsOpen, "same-frame Escape after closing backlog does not open pause menu");

            story.SetUiHidden(true);
            Check(story.IsUiHidden && !story.SessionMenu.IsOpen, "hide-UI activates while pause menu stays closed");
            Check(story.TryConsumeEscape() && !story.IsUiHidden, "Escape exits hide-UI cleanly");
            story.SessionMenu.HandleEscapePressed();
            Check(!story.SessionMenu.IsOpen, "same-frame Escape after exiting hide-UI does not open pause menu");

            // 2. Gallery spoiler-free state at 0/2 endings and 0/7 CGs
            GalgameGalleryCatalog.ClearRuntimeOnlyUnlocks();
            var freshSession = GalgameSession.NewSnapshot();
            var savedSession = GalgameSession.Clone(GalgameSession.Current);
            GalgameSession.Remember(freshSession);
            story.State.Clear();
            story.SessionMenu.OpenGallery();
            yield return null;
            var gallery = story.SessionMenu.GalleryView;
            Check(gallery != null && gallery.IsOpen, "memory gallery opens cleanly on fresh progress");
            var spoilerTerms = new[] { "遗忘", "极光", "重逢", "空白平安", "真结局" };
            var leaked = false;
            for (var i = 0; i < GalgameGalleryCatalog.Endings.Length; i++)
            {
                var combined = gallery.GetEndingTitleText(i) + " " + gallery.GetEndingSubtitleText(i);
                foreach (var term in spoilerTerms)
                {
                    if (combined.Contains(term)) leaked = true;
                }
            }
            for (var i = 0; i < GalgameGalleryCatalog.CuratedCgs.Length; i++)
            {
                var cgLabel = gallery.GetCgTitleText(i);
                foreach (var term in spoilerTerms)
                {
                    if (cgLabel.Contains(term)) leaked = true;
                }
            }
            Check(!leaked && gallery.GetEndingStatusText(0) == "未解锁" && gallery.GetEndingStatusText(1) == "未解锁",
                "locked memory gallery hides ending names, subtitles, and spoiler CG hints on fresh progress");
            Capture("16-gallery-locked.png");
            yield return null;
            story.SessionMenu.Close();
            GalgameSession.Remember(savedSession);

            // 3. Old-revision v2 save migration (scriptRevision = 0 before story expansion)
            GalgameSaveData MakeOldRevSave(string label, int offset)
            {
                var copy = GalgameSession.Clone(baseline);
                copy.formatVersion = GalgameSession.SaveFormatVersion;
                copy.scriptRevision = 0;
                copy.entryLabel = string.Empty;
                copy.commandLabel = label;
                copy.commandOffset = offset;
                copy.anchorCommandType = string.Empty;
                copy.anchorKey = string.Empty;
                copy.variables.Add(new GalgameVariableEntry { key = "migration_marker", value = "kept" });
                return copy;
            }

            story.ApplySaveData(MakeOldRevSave("playground_real", 1));
            Check(Current(story).type == NovelCommandType.Input && Current(story).compareValue == "1112222"
                && story.State.GetVariable("migration_marker") == "kept" && story.State.History.Count > 0,
                "old-revision playground_real offset 1 migrates directly to shadow password input while preserving state");

            story.ApplySaveData(MakeOldRevSave("playground_enter", 7));
            Check(Current(story).type == NovelCommandType.Hotspot,
                "old-revision playground_enter choice offset migrates to playground_explore hotspots");

            story.ApplySaveData(MakeOldRevSave("shop_enter", 7));
            Check(Current(story).type == NovelCommandType.Hotspot,
                "old-revision shop_enter choice offset migrates to shop_explore hotspots");

            story.ApplySaveData(MakeOldRevSave("shop_input", 2));
            Check(Current(story).type == NovelCommandType.Input && Current(story).compareValue == "12717",
                "old-revision shop_input offset migrates directly to five-digit password input");

            story.ApplySaveData(MakeOldRevSave("final_contract", 10));
            Check(Current(story).type == NovelCommandType.Choice,
                "old-revision final_contract offset migrates directly to the final ending choice");

            story.ApplySaveData(MakeOldRevSave("basement_unlock", 8));
            Check(Current(story).type == NovelCommandType.Say && story.State.GetVariable("migration_marker") == "kept",
                "old-revision expanded prose label safely restarts from label start without losing variables");

            // 4. Unified warm stationery story UI at 1024x768 with clickable action buttons
            story.ApplySaveData(baseline);
            story.TryJumpToLabel("shop_enter");
            yield return new WaitForSecondsRealtime(story.stageView.sceneFadeDuration + 0.1f);
            story.dialogueView.CompleteTyping();
            SetVerificationResolution(1024, 768);
            yield return null;
            yield return null;
            Check(CanHit(story.dialogueView.speedButton) && CanHit(story.dialogueView.autoButton)
                && CanHit(story.dialogueView.backlogButton) && CanHit(story.dialogueView.hideUiButton),
                "unified warm dialogue action buttons remain clickable at 1024 x 768");
            Capture("17-story-4x3.png");
            yield return null;
            SetVerificationResolution(1920, 1080);
            yield return null;
            story.ApplySaveData(baseline);
        }

        private static bool HistoryMatches(IReadOnlyList<GalgameHistoryLine> actual, IReadOnlyList<GalgameHistoryLine> expected)
        {
            if (actual == null || expected == null || actual.Count != expected.Count) return false;
            for (var i = 0; i < actual.Count; i++)
            {
                if (actual[i].speaker != expected[i].speaker || actual[i].text != expected[i].text) return false;
            }
            return true;
        }
    }
}
#endif
