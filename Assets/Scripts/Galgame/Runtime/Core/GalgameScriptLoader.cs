using System.Collections.Generic;
using UnityEngine;

namespace GalgameFramework
{
    internal static class GalgameScriptLoader
    {
        public static NovelScript Load(
            TextAsset currentText,
            string currentResourcePath,
            GalgameConfig config,
            out TextAsset resolvedText,
            out string resolvedResourcePath)
        {
            resolvedText = currentText;
            resolvedResourcePath = currentResourcePath;

            if (resolvedText == null)
            {
                var defaultPath = config != null ? config.defaultScriptResourcePath : string.Empty;
                var path = string.IsNullOrWhiteSpace(resolvedResourcePath)
                    ? defaultPath
                    : resolvedResourcePath;
                resolvedText = Resources.Load<TextAsset>(path);
                resolvedResourcePath = path;
            }

            if (resolvedText == null)
            {
                Debug.LogError($"Cannot load galgame script. Expected Resources/{resolvedResourcePath}.txt");
                return new NovelScript("Empty", new List<NovelCommand>());
            }

            return NovelScriptParser.Parse(resolvedText);
        }

        public static int ResolveStartIndex(NovelScript loadedScript, GalgameConfig config)
        {
            if (loadedScript != null && config != null && loadedScript.TryGetLabelIndex(config.startLabel, out var index))
            {
                return index;
            }

            return 0;
        }
    }
}
