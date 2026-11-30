namespace GalgameFramework
{
    internal static class GalgameSaveDataFactory
    {
        public static GalgameSaveData Create(
            string scriptResourcePath,
            GalgameConfig config,
            int commandIndex,
            GalgameRuntimeState state,
            string objectiveText,
            string progressText)
        {
            var data = new GalgameSaveData
            {
                scriptResourcePath = string.IsNullOrWhiteSpace(scriptResourcePath)
                    ? (config != null ? config.defaultScriptResourcePath : string.Empty)
                    : scriptResourcePath,
                commandIndex = commandIndex,
                backgroundKey = state.CurrentBackgroundKey,
                cgKey = state.CurrentCgKey,
                bgmKey = state.CurrentBgmKey,
                ambienceKey = state.CurrentAmbienceKey,
                objectiveText = objectiveText ?? string.Empty,
                progressText = progressText ?? string.Empty
            };
            data.thumbnailResourcePath = ResolveThumbnailResourcePath(data);

            foreach (var pair in state.Variables)
            {
                data.variables.Add(new GalgameVariableEntry
                {
                    key = pair.Key,
                    value = pair.Value
                });
            }

            foreach (var character in state.Characters.Values)
            {
                data.characters.Add(character);
            }

            foreach (var cg in state.UnlockedCgs)
            {
                data.unlockedCgs.Add(cg);
            }

            foreach (var line in state.History)
            {
                data.history.Add(new GalgameHistoryLine { speaker = line.speaker, text = line.text });
            }

            return data;
        }

        public static string ResolveThumbnailResourcePath(GalgameSaveData data)
        {
            if (data == null)
            {
                return string.Empty;
            }

            if (data.sceneName == GalgameSession.MapScene)
            {
                return "Galgame/UI/Decryption/campus_journal";
            }

            if (!string.IsNullOrWhiteSpace(data.thumbnailResourcePath))
            {
                return data.thumbnailResourcePath;
            }

            if (!string.IsNullOrWhiteSpace(data.cgKey))
            {
                return $"Galgame/CG/{data.cgKey}";
            }

            if (!string.IsNullOrWhiteSpace(data.backgroundKey))
            {
                return $"Galgame/Backgrounds/{data.backgroundKey}";
            }

            return string.Empty;
        }
    }
}
