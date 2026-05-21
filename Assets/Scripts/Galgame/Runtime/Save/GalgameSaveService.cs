using System;
using System.IO;
using UnityEngine;

namespace GalgameFramework
{
    public sealed class GalgameSaveService : MonoBehaviour
    {
        private const string SaveFileName = "galgame_save_slot_{0}.json";
        private const string SaveThumbnailFileName = "galgame_save_slot_{0}.png";

        public bool HasSave(int slot)
        {
            return File.Exists(GetSavePath(slot));
        }

        public void Save(int slot, GalgameSaveData data)
        {
            Save(slot, data, null);
        }

        public void Save(int slot, GalgameSaveData data, Texture2D thumbnail)
        {
            if (data == null)
            {
                Debug.LogWarning("Tried to save null GalgameSaveData.");
                return;
            }

            data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            if (thumbnail != null)
            {
                var thumbnailPath = GetThumbnailPath(slot);
                File.WriteAllBytes(thumbnailPath, thumbnail.EncodeToPNG());
                data.thumbnailPath = thumbnailPath;
            }
            else if (string.IsNullOrWhiteSpace(data.thumbnailPath) && File.Exists(GetThumbnailPath(slot)))
            {
                data.thumbnailPath = GetThumbnailPath(slot);
            }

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

        public bool TryLoadThumbnail(int slot, out Texture2D thumbnail)
        {
            thumbnail = null;
            var fallbackPath = GetThumbnailPath(slot);
            var path = fallbackPath;
            if (TryLoad(slot, out var data) && !string.IsNullOrWhiteSpace(data.thumbnailPath) && File.Exists(data.thumbnailPath))
            {
                path = data.thumbnailPath;
            }

            if (!File.Exists(path))
            {
                return false;
            }

            var bytes = File.ReadAllBytes(path);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(bytes))
            {
                Destroy(texture);
                return false;
            }

            thumbnail = texture;
            return true;
        }

        private static string GetSavePath(int slot)
        {
            var safeSlot = Mathf.Max(0, slot);
            return Path.Combine(Application.persistentDataPath, string.Format(SaveFileName, safeSlot));
        }

        private static string GetThumbnailPath(int slot)
        {
            var safeSlot = Mathf.Max(0, slot);
            return Path.Combine(Application.persistentDataPath, string.Format(SaveThumbnailFileName, safeSlot));
        }
    }
}
