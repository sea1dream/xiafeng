using System;
using System.IO;
using UnityEngine;

namespace GalgameFramework
{
    public sealed class GalgameSaveService : MonoBehaviour
    {
        private const string SaveFileName = "galgame_save_slot_{0}.json";

        public bool HasSave(int slot)
        {
            return File.Exists(GetSavePath(slot));
        }

        public void Save(int slot, GalgameSaveData data)
        {
            if (data == null)
            {
                Debug.LogWarning("Tried to save null GalgameSaveData.");
                return;
            }

            data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var json = JsonUtility.ToJson(data, true);
            File.WriteAllText(GetSavePath(slot), json);
            Debug.Log($"Galgame saved to slot {slot}: {GetSavePath(slot)}");
        }

        public bool TryLoad(int slot, out GalgameSaveData data)
        {
            data = null;
            var path = GetSavePath(slot);
            if (!File.Exists(path))
            {
                Debug.LogWarning($"No galgame save exists at slot {slot}.");
                return false;
            }

            data = JsonUtility.FromJson<GalgameSaveData>(File.ReadAllText(path));
            return data != null;
        }

        private static string GetSavePath(int slot)
        {
            var safeSlot = Mathf.Max(0, slot);
            return Path.Combine(Application.persistentDataPath, string.Format(SaveFileName, safeSlot));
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
