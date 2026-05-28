using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace GalgameFramework
{
    internal static class NovelScriptIncludeResolver
    {
        public static string ExpandIncludes(string content, string sourceName)
        {
            return ExpandIncludes(content, sourceName, new HashSet<string>());
        }

        private static string ExpandIncludes(string content, string sourceName, HashSet<string> includeStack)
        {
            var builder = new StringBuilder();
            var lines = (content ?? string.Empty).Replace("\r\n", "\n").Split('\n');

            for (var i = 0; i < lines.Length; i++)
            {
                var rawLine = lines[i];
                var line = rawLine.Trim();
                if (!IsIncludeLine(line))
                {
                    builder.AppendLine(rawLine);
                    continue;
                }

                var tokens = NovelScriptTokenizer.Tokenize(line);
                if (tokens.Count < 2)
                {
                    Debug.LogWarning($"Invalid include command in {sourceName} at line {i + 1}. Use: @include \"Galgame/Scripts/Chapters/ChapterName\"");
                    continue;
                }

                var includePath = tokens[1].Replace(".txt", string.Empty);
                if (includeStack.Contains(includePath))
                {
                    Debug.LogError($"Circular galgame include detected: {includePath}");
                    continue;
                }

                var includedAsset = Resources.Load<TextAsset>(includePath);
                if (includedAsset == null)
                {
                    Debug.LogError($"Cannot include galgame script. Expected Resources/{includePath}.txt");
                    continue;
                }

                includeStack.Add(includePath);
                builder.AppendLine($"// begin include: {includePath}");
                builder.AppendLine(ExpandIncludes(includedAsset.text, includePath, includeStack));
                builder.AppendLine($"// end include: {includePath}");
                includeStack.Remove(includePath);
            }

            return builder.ToString();
        }

        private static bool IsIncludeLine(string line)
        {
            return line.StartsWith("@include") || line.StartsWith("@Include");
        }
    }
}
