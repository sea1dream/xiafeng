using System;
using System.Collections.Generic;

namespace GalgameFramework
{
    [Serializable]
    public sealed class GalgameVariableEntry
    {
        public string key;
        public string value;
    }

    [Serializable]
    public sealed class GalgameSaveData
    {
        public int formatVersion;
        public int scriptRevision;
        public string sceneName;
        public string commandLabel;
        public int commandOffset;
        public string anchorCommandType;
        public string anchorKey;
        public string entryLabel;
        public bool canResumeStory;
        public string scriptResourcePath;
        public int commandIndex;
        public string backgroundKey;
        public string cgKey;
        public string bgmKey;
        public string ambienceKey;
        public string objectiveText;
        public string progressText;
        public string savedAt;
        public string thumbnailResourcePath;
        public List<GalgameVariableEntry> variables = new List<GalgameVariableEntry>();
        public List<GalgameCharacterState> characters = new List<GalgameCharacterState>();
        public List<string> unlockedCgs = new List<string>();
        public List<GalgameHistoryLine> history = new List<GalgameHistoryLine>();
    }
}
