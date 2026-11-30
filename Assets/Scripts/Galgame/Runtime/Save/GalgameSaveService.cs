using System;
using System.IO;
using UnityEngine;

namespace GalgameFramework
{
    public sealed class GalgameSaveService : MonoBehaviour
    {
        private const string SaveFileName = "galgame_save_slot_{0}.json";
        private const string AutosaveFileName = "galgame_autosave.json";

#if UNITY_EDITOR
        public static string TestSaveDirectory { get; set; }
#endif

        private static string SaveDirectory
        {
            get
            {
#if UNITY_EDITOR
                if (!string.IsNullOrEmpty(TestSaveDirectory)) return TestSaveDirectory;
#endif
                return Application.persistentDataPath;
            }
        }

        public bool HasSave(int slot)
        {
            return TryLoad(slot, out _);
        }

        public bool Save(int slot, GalgameSaveData data)
        {
            return WriteSave(GetSavePath(slot), data);
        }

        public static bool SaveAutosave(GalgameSaveData data) => WriteSave(Path.Combine(SaveDirectory, AutosaveFileName), data);

        public static bool TryLoadAutosave(out GalgameSaveData data) => ReadSave(Path.Combine(SaveDirectory, AutosaveFileName), out data);

        private static bool WriteSave(string path, GalgameSaveData data)
        {
            if (data == null)
            {
                Debug.LogWarning("Tried to save null GalgameSaveData.");
                return false;
            }

            data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            try
            {
                Directory.CreateDirectory(SaveDirectory);
                var temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
                else File.Move(temporary, path);
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
            {
                Debug.LogWarning($"Cannot write galgame save: {exception.Message}");
                return false;
            }
        }

        public bool TryLoad(int slot, out GalgameSaveData data)
        {
            return ReadSave(GetSavePath(slot), out data);
        }

        private static bool ReadSave(string path, out GalgameSaveData data)
        {
            if (TryReadSingleFile(path, out data))
            {
                return true;
            }

            var backupPath = path + ".bak";
            if (File.Exists(backupPath) && TryReadSingleFile(backupPath, out data))
            {
                Debug.LogWarning($"Recovered galgame save from backup: {Path.GetFileName(backupPath)}");
                return true;
            }

            return false;
        }

        private static bool TryReadSingleFile(string path, out GalgameSaveData data)
        {
            data = null;
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                var loaded = JsonUtility.FromJson<GalgameSaveData>(File.ReadAllText(path));
                if (loaded == null || string.IsNullOrWhiteSpace(loaded.scriptResourcePath) || loaded.commandIndex < 0)
                {
                    Debug.LogWarning("Invalid galgame save.");
                    return false;
                }

                loaded.variables ??= new System.Collections.Generic.List<GalgameVariableEntry>();
                loaded.characters ??= new System.Collections.Generic.List<GalgameCharacterState>();
                loaded.unlockedCgs ??= new System.Collections.Generic.List<string>();
                loaded.history ??= new System.Collections.Generic.List<GalgameHistoryLine>();
                GalgameSession.MigrateLegacySnapshot(loaded);
                data = loaded;
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
            {
                Debug.LogWarning($"Cannot read galgame save: {exception.Message}");
                return false;
            }
        }

        private static string GetSavePath(int slot)
        {
            var safeSlot = Mathf.Max(0, slot);
            return Path.Combine(SaveDirectory, string.Format(SaveFileName, safeSlot));
        }
    }

    public static class GalgamePendingLoadRequest
    {
        private static int pendingSlot = -1;

        public static void RequestLoadSlot(int slot)
        {
            pendingSlot = Mathf.Max(0, slot);
        }

        public static bool TryConsumeLoadSlot(out int slot)
        {
            slot = pendingSlot;
            pendingSlot = -1;
            return slot >= 0;
        }
    }
}
