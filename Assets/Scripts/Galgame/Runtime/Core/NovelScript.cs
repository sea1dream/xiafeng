using System.Collections.Generic;
using UnityEngine;

namespace GalgameFramework
{
    public sealed class NovelScript
    {
        private readonly List<NovelCommand> commands;
        private readonly Dictionary<string, int> labelIndices;

        public NovelScript(string name, List<NovelCommand> commands)
        {
            Name = name;
            this.commands = commands ?? new List<NovelCommand>();
            labelIndices = BuildLabelIndex(this.commands);
        }

        public string Name { get; }
        public IReadOnlyList<NovelCommand> Commands => commands;
        public int Count => commands.Count;

        public NovelCommand this[int index] => commands[index];

        public bool TryGetLabelIndex(string label, out int index)
        {
            if (string.IsNullOrWhiteSpace(label))
            {
                index = -1;
                return false;
            }

            return labelIndices.TryGetValue(label.Trim(), out index);
        }

        private static Dictionary<string, int> BuildLabelIndex(List<NovelCommand> commands)
        {
            var result = new Dictionary<string, int>();
            for (var i = 0; i < commands.Count; i++)
            {
                var command = commands[i];
                if (command.type != NovelCommandType.Label || string.IsNullOrWhiteSpace(command.label))
                {
                    continue;
                }

                if (result.ContainsKey(command.label))
                {
                    Debug.LogWarning($"Duplicate galgame label ignored: {command.label}");
                    continue;
                }

                result.Add(command.label, i);
            }

            return result;
        }
    }
}
