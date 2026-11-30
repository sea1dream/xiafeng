using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GalgameFramework
{
    /// <summary>Transfers one save snapshot between the story, campus and title scenes.</summary>
    public static class GalgameSession
    {
        public const int SaveFormatVersion = 2;
        public const int CurrentScriptRevision = 2;
        public const string StoryScene = "XiafengDirectorCut";
        public const string MapScene = "Decryption";
        public const string TitleScene = "Cover";
        public const string StoryPath = "Galgame/Scripts/xiafeng_director_cut";

        private static GalgameSaveData current;
        private static bool pendingStoryRestore;

        public static GalgameSaveData Current => current ??= NewSnapshot();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
            pendingStoryRestore = false;
        }

        public static GalgameSaveData NewSnapshot()
        {
            return new GalgameSaveData
            {
                formatVersion = SaveFormatVersion,
                scriptRevision = CurrentScriptRevision,
                sceneName = StoryScene,
                scriptResourcePath = StoryPath,
                entryLabel = "start",
                canResumeStory = true
            };
        }

        public static GalgameSaveData Clone(GalgameSaveData data)
        {
            return data == null ? NewSnapshot() : JsonUtility.FromJson<GalgameSaveData>(JsonUtility.ToJson(data));
        }

        public static void Remember(GalgameSaveData data)
        {
            current = Clone(data);
        }

        [Serializable]
        private sealed class LegacyAnchors { public string[] labels = Array.Empty<string>(); }

        public static void MigrateLegacySnapshot(GalgameSaveData data)
        {
            GalgameChapterCatalog.MigrateLegacyProgress(data);
            if (data == null || data.formatVersion >= SaveFormatVersion || data.scriptResourcePath != StoryPath
                || !string.IsNullOrEmpty(data.commandLabel) || !string.IsNullOrEmpty(data.entryLabel)) return;
            var asset = Resources.Load<TextAsset>("Galgame/Config/LegacyDirectorCutAnchors");
            var anchors = asset != null ? JsonUtility.FromJson<LegacyAnchors>(asset.text) : null;
            if (anchors?.labels == null || data.commandIndex >= anchors.labels.Length || data.commandIndex < 0) return;
            data.commandLabel = anchors.labels[data.commandIndex];
            // Legacy saves only have an ordinal. Resume at the owning label instead of guessing a shifted command.
            data.commandOffset = 0;
            data.canResumeStory = true;
        }

        public static bool TryConsumeStoryRestore(out GalgameSaveData data)
        {
            data = null;
            if (!pendingStoryRestore) return false;
            pendingStoryRestore = false;
            data = Clone(Current);
            return true;
        }

        public static void StartNewGame()
        {
            Load(NewSnapshot());
        }

        public static bool ContinueGame()
        {
            if (!GalgameSaveService.TryLoadAutosave(out var data)) return false;
            return Load(data);
        }

        public static bool Load(GalgameSaveData data)
        {
            if (data == null || Resources.Load<TextAsset>(data.scriptResourcePath) == null) return false;
            MigrateLegacySnapshot(data);
            Remember(data);
            current.sceneName = data.sceneName == MapScene ? MapScene : StoryScene;
            pendingStoryRestore = current.sceneName == StoryScene;
            Time.timeScale = 1f;
            GalgameSaveService.SaveAutosave(current);
            SceneManager.LoadScene(current.sceneName);
            return true;
        }

        public static bool EnterChapter(int chapter)
        {
            if (!GalgameChapterCatalog.IsUnlocked(Current, chapter)) return false;
            var data = Clone(Current);
            data.sceneName = StoryScene;
            data.scriptResourcePath = StoryPath;
            data.entryLabel = GalgameChapterCatalog.EntryLabels[chapter];
            data.canResumeStory = true;
            data.backgroundKey = string.Empty;
            data.cgKey = string.Empty;
            data.bgmKey = string.Empty;
            data.characters.Clear();
            data.objectiveText = string.Empty;
            data.progressText = string.Empty;
            return Load(data);
        }

        public static void EnterMap(GalgameSaveData data, bool canResume)
        {
            Remember(data);
            current.sceneName = MapScene;
            current.canResumeStory = canResume;
            pendingStoryRestore = false;
            Time.timeScale = 1f;
            GalgameSaveService.SaveAutosave(current);
            SceneManager.LoadScene(MapScene);
        }

        public static bool ResumeFromMap()
        {
            if (!Current.canResumeStory)
                return EnterChapter(Mathf.Min(GalgameChapterCatalog.CompletedCount(Current), GalgameChapterCatalog.Names.Length - 1));
            var data = Clone(Current);
            data.sceneName = StoryScene;
            return Load(data);
        }

        public static GalgameSaveData CaptureMap()
        {
            var data = Clone(Current);
            data.sceneName = MapScene;
            data.formatVersion = SaveFormatVersion;
            return data;
        }

        public static void ReturnToTitle(GalgameSaveData data)
        {
            if (data != null)
            {
                Remember(data);
                GalgameSaveService.SaveAutosave(current);
            }
            pendingStoryRestore = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(TitleScene);
        }
    }
}
