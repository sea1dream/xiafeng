using System;
using System.Collections.Generic;

namespace GalgameFramework
{
    public static class GalgameChapterCatalog
    {
        public static readonly string[] Names =
        {
            "第一章 · 教室", "第二章 · 图书馆", "第三章 · 地下室",
            "第四章 · 操场", "第五章 · 小卖部", "第六章 · 走廊", "第七章 · 校门口"
        };

        public static readonly string[] EntryLabels =
        {
            "classroom_enter", "library_enter", "basement_enter", "playground_enter",
            "shop_enter", "corridor_enter", "gate_enter"
        };

        public static bool HasFlag(GalgameSaveData data, string key)
        {
            if (data?.variables == null) return false;
            foreach (var entry in data.variables)
                if (entry != null && entry.key == key)
                    return string.Equals(entry.value, "true", StringComparison.OrdinalIgnoreCase);
            return false;
        }

        public static void SetFlag(GalgameSaveData data, string key, bool value = true)
        {
            if (data == null) return;
            data.variables ??= new List<GalgameVariableEntry>();
            foreach (var entry in data.variables)
            {
                if (entry == null || entry.key != key) continue;
                entry.value = value ? "true" : "false";
                return;
            }
            data.variables.Add(new GalgameVariableEntry { key = key, value = value ? "true" : "false" });
        }

        public static int CompletedCount(GalgameSaveData data)
        {
            var count = 0;
            while (count < Names.Length && HasFlag(data, $"chapter_{count + 1}_complete")) count++;
            return count;
        }

        public static bool IsUnlocked(GalgameSaveData data, int chapter)
        {
            return chapter >= 0 && chapter < Names.Length && chapter <= CompletedCount(data);
        }

        public static string NextChapterName(GalgameSaveData data)
        {
            var completed = CompletedCount(data);
            return completed == Names.Length ? "所有校园记忆已归位" : Names[completed];
        }

        public static void MigrateLegacyProgress(GalgameSaveData data)
        {
            if (data == null || data.formatVersion >= GalgameSession.SaveFormatVersion) return;
            if (HasFlag(data, "c1_box_sketchbook") && HasFlag(data, "c1_box_note") && HasFlag(data, "c1_box_fragment"))
                SetFlag(data, "chapter_1_complete");
            for (var i = 2; i <= 6; i++)
            {
                if (!HasFlag(data, $"memory_{i}")) continue;
                for (var chapter = 1; chapter <= i; chapter++) SetFlag(data, $"chapter_{chapter}_complete");
            }
        }
    }
}
