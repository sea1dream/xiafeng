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
