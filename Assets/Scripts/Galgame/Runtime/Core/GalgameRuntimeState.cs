using System;
using System.Collections.Generic;
using System.Globalization;

namespace GalgameFramework
{
    [Serializable]
    public sealed class GalgameHistoryLine
    {
        public string speaker;
        public string text;
    }

    [Serializable]
    public sealed class GalgameCharacterState
    {
        public string actor;
        public string resourceKey;
        public string position;
    }

    public sealed class GalgameRuntimeState
    {
        private readonly Dictionary<string, string> variables = new Dictionary<string, string>();
        private readonly Dictionary<string, GalgameCharacterState> characters = new Dictionary<string, GalgameCharacterState>();
        private readonly HashSet<string> unlockedCgs = new HashSet<string>();
        private readonly List<GalgameHistoryLine> history = new List<GalgameHistoryLine>();

        public string CurrentBackgroundKey { get; set; }
        public string CurrentCgKey { get; set; }
        public string CurrentBgmKey { get; set; }
        public string CurrentAmbienceKey { get; set; }
        public IReadOnlyDictionary<string, string> Variables => variables;
        public IReadOnlyDictionary<string, GalgameCharacterState> Characters => characters;
        public IReadOnlyCollection<string> UnlockedCgs => unlockedCgs;
        public IReadOnlyList<GalgameHistoryLine> History => history;

        public void SetVariable(string key, string value)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            variables[key.Trim()] = value ?? string.Empty;
        }

        public string GetVariable(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return string.Empty;
            }

            return variables.TryGetValue(key.Trim(), out var value) ? value : string.Empty;
        }

        public bool VariableMatches(string key, string op, string expected)
        {
            var actual = GetVariable(key);
            op = string.IsNullOrWhiteSpace(op) ? "==" : op.Trim();
            expected = expected ?? string.Empty;

            if (float.TryParse(actual, NumberStyles.Float, CultureInfo.InvariantCulture, out var actualNumber)
                && float.TryParse(expected, NumberStyles.Float, CultureInfo.InvariantCulture, out var expectedNumber))
            {
                switch (op)
                {
                    case "==":
                        return Math.Abs(actualNumber - expectedNumber) < 0.0001f;
                    case "!=":
                        return Math.Abs(actualNumber - expectedNumber) >= 0.0001f;
                    case ">":
                        return actualNumber > expectedNumber;
                    case ">=":
                        return actualNumber >= expectedNumber;
                    case "<":
                        return actualNumber < expectedNumber;
                    case "<=":
                        return actualNumber <= expectedNumber;
                    default:
                        return false;
                }
            }

            var comparison = string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
            switch (op)
            {
                case "==":
                    return comparison;
                case "!=":
                    return !comparison;
                default:
                    return false;
            }
        }

        public void SetCharacter(string actor, string resourceKey, string position)
        {
            if (string.IsNullOrWhiteSpace(actor))
            {
                return;
            }

            characters[actor] = new GalgameCharacterState
            {
                actor = actor,
                resourceKey = resourceKey,
                position = position
            };
        }

        public void RemoveCharacter(string actor)
        {
            if (!string.IsNullOrWhiteSpace(actor))
            {
                characters.Remove(actor);
            }
        }

        public void ClearCharacters()
        {
            characters.Clear();
        }

        public void UnlockCg(string key)
        {
            if (!string.IsNullOrWhiteSpace(key))
            {
                unlockedCgs.Add(key);
            }
        }

        public void AddHistory(string speaker, string text, int maxLines)
        {
            history.Add(new GalgameHistoryLine
            {
                speaker = speaker,
                text = text
            });

            while (history.Count > Math.Max(1, maxLines))
            {
                history.RemoveAt(0);
            }
        }

        public void Clear()
        {
            variables.Clear();
            characters.Clear();
            unlockedCgs.Clear();
            history.Clear();
            CurrentBackgroundKey = string.Empty;
            CurrentCgKey = string.Empty;
            CurrentBgmKey = string.Empty;
            CurrentAmbienceKey = string.Empty;
        }

        public void LoadFromSave(GalgameSaveData data, int maxHistoryLines = 120)
        {
            Clear();
            if (data == null)
            {
                return;
            }

            CurrentBackgroundKey = data.backgroundKey;
            CurrentCgKey = data.cgKey;
            CurrentBgmKey = data.bgmKey;
            CurrentAmbienceKey = data.ambienceKey;

            if (data.history != null)
            {
                var first = Math.Max(0, data.history.Count - Math.Max(1, maxHistoryLines));
                for (var i = first; i < data.history.Count; i++)
                {
                    var line = data.history[i];
                    if (line != null) AddHistory(line.speaker, line.text, maxHistoryLines);
                }
            }

            if (data.variables != null)
            {
                foreach (var entry in data.variables)
                {
                    if (entry != null)
                    {
                        SetVariable(entry.key, entry.value);
                    }
                }
            }

            if (data.characters != null)
            {
                foreach (var character in data.characters)
                {
                    if (character != null)
                    {
                        SetCharacter(character.actor, character.resourceKey, character.position);
                    }
                }
            }

            if (data.unlockedCgs != null)
            {
                foreach (var cg in data.unlockedCgs)
                {
                    UnlockCg(cg);
                }
            }
        }
    }
}
