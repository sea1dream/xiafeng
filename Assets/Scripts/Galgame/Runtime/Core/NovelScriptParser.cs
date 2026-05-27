using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace GalgameFramework
{
    public static class NovelScriptParser
    {
        public static NovelScript Parse(TextAsset asset)
        {
            if (asset == null)
            {
                Debug.LogError("NovelScriptParser.Parse received a null TextAsset.");
                return new NovelScript("Empty", new List<NovelCommand>());
            }

            return Parse(asset.name, asset.text);
        }

        public static NovelScript Parse(string name, string content)
        {
            var commands = new List<NovelCommand>();
            var expandedContent = ExpandIncludes(content, name, new HashSet<string>());
            var lines = (expandedContent ?? string.Empty).Replace("\r\n", "\n").Split('\n');
            NovelCommand pendingChoice = null;
            NovelCommand pendingHotspot = null;

            for (var i = 0; i < lines.Length; i++)
            {
                var lineNumber = i + 1;
                var line = lines[i].Trim();

                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("//"))
                {
                    continue;
                }

                if (!IsChoiceLine(line))
                {
                    FlushChoice(commands, ref pendingChoice);
                }

                if (!IsHotspotLine(line))
                {
                    FlushHotspot(commands, ref pendingHotspot);
                }

                if (line.StartsWith("#"))
                {
                    var label = line.Substring(1).Trim();
                    if (!string.IsNullOrWhiteSpace(label))
                    {
                        commands.Add(new NovelCommand
                        {
                            type = NovelCommandType.Label,
                            lineNumber = lineNumber,
                            label = label
                        });
                    }

                    continue;
                }

                if (line.StartsWith("@"))
                {
                    ParseCommandLine(line, lineNumber, commands, ref pendingChoice, ref pendingHotspot);
                    continue;
                }

                commands.Add(ParseSayLine(line, lineNumber));
            }

            FlushChoice(commands, ref pendingChoice);
            FlushHotspot(commands, ref pendingHotspot);
            return new NovelScript(name, commands);
        }

        private static void ParseCommandLine(
            string line,
            int lineNumber,
            List<NovelCommand> commands,
            ref NovelCommand pendingChoice,
            ref NovelCommand pendingHotspot)
        {
            var tokens = Tokenize(line);
            if (tokens.Count == 0)
            {
                return;
            }

            var keyword = tokens[0].TrimStart('@').ToLowerInvariant();
            switch (keyword)
            {
                case "label":
                    AddIfEnough(tokens, 2, () => commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.Label,
                        lineNumber = lineNumber,
                        label = tokens[1]
                    }));
                    break;

                case "bg":
                case "background":
                    AddIfEnough(tokens, 2, () => commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.Background,
                        lineNumber = lineNumber,
                        resourceKey = tokens[1],
                        duration = ReadFloat(tokens, 2, 0.25f)
                    }));
                    break;

                case "cg":
                    AddIfEnough(tokens, 2, () => commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.Cg,
                        lineNumber = lineNumber,
                        resourceKey = tokens[1],
                        duration = ReadFloat(tokens, 2, 0.25f)
                    }));
                    break;

                case "char":
                case "character":
                    AddIfEnough(tokens, 4, () => commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.Character,
                        lineNumber = lineNumber,
                        actor = tokens[1],
                        resourceKey = tokens[2],
                        position = tokens[3],
                        duration = ReadFloat(tokens, 4, 0.2f)
                    }));
                    break;

                case "hide":
                    AddIfEnough(tokens, 2, () => commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.HideCharacter,
                        lineNumber = lineNumber,
                        actor = tokens[1],
                        duration = ReadFloat(tokens, 2, 0.2f)
                    }));
                    break;

                case "clear":
                    commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.ClearCharacters,
                        lineNumber = lineNumber
                    });
                    break;

                case "bgm":
                    AddIfEnough(tokens, 2, () => commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.Bgm,
                        lineNumber = lineNumber,
                        resourceKey = tokens[1]
                    }));
                    break;

                case "stopbgm":
                    commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.StopBgm,
                        lineNumber = lineNumber
                    });
                    break;

                case "sfx":
                    AddIfEnough(tokens, 2, () => commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.Sfx,
                        lineNumber = lineNumber,
                        resourceKey = tokens[1]
                    }));
                    break;

                case "choice":
                    AddChoice(tokens, lineNumber, ref pendingChoice);
                    break;

                case "hotspot":
                    AddHotspot(tokens, lineNumber, ref pendingHotspot);
                    break;

                case "jump":
                    AddIfEnough(tokens, 2, () => commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.Jump,
                        lineNumber = lineNumber,
                        targetLabel = tokens[1]
                    }));
                    break;

                case "set":
                    AddIfEnough(tokens, 3, () => commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.SetVariable,
                        lineNumber = lineNumber,
                        variableName = tokens[1],
                        variableValue = tokens[2]
                    }));
                    break;

                case "if":
                    AddIfJump(tokens, lineNumber, commands);
                    break;

                case "input":
                    AddInput(tokens, lineNumber, commands, false);
                    break;

                case "input_inline":
                case "inputinline":
                case "inlineinput":
                    AddInput(tokens, lineNumber, commands, true);
                    break;

                case "objective":
                    AddIfEnough(tokens, 2, () => commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.Objective,
                        lineNumber = lineNumber,
                        text = tokens[1]
                    }));
                    break;

                case "progress":
                    AddIfEnough(tokens, 2, () => commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.Progress,
                        lineNumber = lineNumber,
                        text = tokens[1]
                    }));
                    break;

                case "wait":
                    commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.Wait,
                        lineNumber = lineNumber,
                        duration = ReadFloat(tokens, 1, 0.5f)
                    });
                    break;

                case "loadscene":
                case "scene":
                    AddIfEnough(tokens, 2, () => commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.LoadScene,
                        lineNumber = lineNumber,
                        resourceKey = tokens[1]
                    }));
                    break;

                case "end":
                    commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.End,
                        lineNumber = lineNumber
                    });
                    break;

                default:
                    Debug.LogWarning($"Unknown galgame command at line {lineNumber}: {line}");
                    break;
            }
        }

        private static NovelCommand ParseSayLine(string line, int lineNumber)
        {
            var colonIndex = line.IndexOf(':');
            if (colonIndex > 0)
            {
                return new NovelCommand
                {
                    type = NovelCommandType.Say,
                    lineNumber = lineNumber,
                    speaker = line.Substring(0, colonIndex).Trim(),
                    text = Unquote(line.Substring(colonIndex + 1).Trim())
                };
            }

            return new NovelCommand
            {
                type = NovelCommandType.Say,
                lineNumber = lineNumber,
                text = Unquote(line)
            };
        }

        private static void AddChoice(List<string> tokens, int lineNumber, ref NovelCommand pendingChoice)
        {
            if (tokens.Count < 4)
            {
                Debug.LogWarning($"Invalid choice command at line {lineNumber}. Use: @choice \"Text\" -> label");
                return;
            }

            var arrowIndex = tokens.IndexOf("->");
            if (arrowIndex < 0 || arrowIndex + 1 >= tokens.Count)
            {
                Debug.LogWarning($"Choice command misses target label at line {lineNumber}.");
                return;
            }

            if (pendingChoice == null)
            {
                pendingChoice = new NovelCommand
                {
                    type = NovelCommandType.Choice,
                    lineNumber = lineNumber
                };
            }

            var choice = new NovelChoice
            {
                text = tokens[1],
                targetLabel = tokens[arrowIndex + 1]
            };

            var ifIndex = tokens.IndexOf("if");
            if (ifIndex >= 0 && ifIndex + 3 < tokens.Count)
            {
                choice.conditionVariable = tokens[ifIndex + 1];
                choice.conditionOperator = tokens[ifIndex + 2];
                choice.conditionValue = tokens[ifIndex + 3];
            }

            pendingChoice.choices.Add(choice);
        }

        private static void AddHotspot(List<string> tokens, int lineNumber, ref NovelCommand pendingHotspot)
        {
            if (tokens.Count < 8)
            {
                Debug.LogWarning($"Invalid hotspot command at line {lineNumber}. Use: @hotspot \"Text\" x y width height -> label");
                return;
            }

            var arrowIndex = tokens.IndexOf("->");
            if (arrowIndex < 0 || arrowIndex + 1 >= tokens.Count)
            {
                Debug.LogWarning($"Hotspot command misses target label at line {lineNumber}.");
                return;
            }

            if (pendingHotspot == null)
            {
                pendingHotspot = new NovelCommand
                {
                    type = NovelCommandType.Hotspot,
                    lineNumber = lineNumber
                };
            }

            var hotspot = new NovelHotspot
            {
                text = tokens[1],
                x = ReadFloatInvariant(tokens, 2, 0f),
                y = ReadFloatInvariant(tokens, 3, 0f),
                width = ReadFloatInvariant(tokens, 4, 0f),
                height = ReadFloatInvariant(tokens, 5, 0f),
                targetLabel = tokens[arrowIndex + 1]
            };

            var ifIndex = tokens.IndexOf("if");
            if (ifIndex >= 0 && ifIndex + 3 < tokens.Count)
            {
                hotspot.conditionVariable = tokens[ifIndex + 1];
                hotspot.conditionOperator = tokens[ifIndex + 2];
                hotspot.conditionValue = tokens[ifIndex + 3];
            }

            pendingHotspot.hotspots.Add(hotspot);
        }

        private static void AddIfJump(List<string> tokens, int lineNumber, List<NovelCommand> commands)
        {
            var arrowIndex = tokens.IndexOf("->");
            if (tokens.Count < 6 || arrowIndex < 0 || arrowIndex + 1 >= tokens.Count)
            {
                Debug.LogWarning($"Invalid if command at line {lineNumber}. Use: @if flag == true -> label");
                return;
            }

            commands.Add(new NovelCommand
            {
                type = NovelCommandType.IfJump,
                lineNumber = lineNumber,
                variableName = tokens[1],
                compareOperator = tokens[2],
                compareValue = tokens[3],
                targetLabel = tokens[arrowIndex + 1]
            });
        }

        private static void AddInput(List<string> tokens, int lineNumber, List<NovelCommand> commands, bool inlineInput)
        {
            if (tokens.Count < 5)
            {
                Debug.LogWarning($"Invalid input command at line {lineNumber}. Use: @input \"Prompt\" answer successLabel failureLabel");
                return;
            }

            commands.Add(new NovelCommand
            {
                type = NovelCommandType.Input,
                lineNumber = lineNumber,
                text = tokens[1],
                compareValue = tokens[2],
                targetLabel = tokens[3],
                failureLabel = tokens[4],
                inlineInput = inlineInput
            });
        }

        private static void FlushChoice(List<NovelCommand> commands, ref NovelCommand pendingChoice)
        {
            if (pendingChoice == null)
            {
                return;
            }

            commands.Add(pendingChoice);
            pendingChoice = null;
        }

        private static void FlushHotspot(List<NovelCommand> commands, ref NovelCommand pendingHotspot)
        {
            if (pendingHotspot == null)
            {
                return;
            }

            commands.Add(pendingHotspot);
            pendingHotspot = null;
        }

        private static bool IsChoiceLine(string line)
        {
            return line.StartsWith("@choice") || line.StartsWith("@Choice");
        }

        private static bool IsHotspotLine(string line)
        {
            return line.StartsWith("@hotspot") || line.StartsWith("@Hotspot");
        }

        private static void AddIfEnough(List<string> tokens, int count, System.Action add)
        {
            if (tokens.Count >= count)
            {
                add.Invoke();
            }
        }

        private static float ReadFloat(List<string> tokens, int index, float fallback)
        {
            if (tokens.Count <= index)
            {
                return fallback;
            }

            return float.TryParse(tokens[index], out var value) ? value : fallback;
        }

        private static float ReadFloatInvariant(List<string> tokens, int index, float fallback)
        {
            if (tokens.Count <= index)
            {
                return fallback;
            }

            return float.TryParse(tokens[index], NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
                ? value
                : fallback;
        }

        private static List<string> Tokenize(string line)
        {
            var tokens = new List<string>();
            var current = new StringBuilder();
            var inQuote = false;

            for (var i = 0; i < line.Length; i++)
            {
                var c = line[i];
                if (c == '"')
                {
                    inQuote = !inQuote;
                    continue;
                }

                if (!inQuote && char.IsWhiteSpace(c))
                {
                    AddToken(tokens, current);
                    continue;
                }

                current.Append(c);
            }

            AddToken(tokens, current);
            return tokens;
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

                var tokens = Tokenize(line);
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

        private static void AddToken(List<string> tokens, StringBuilder current)
        {
            if (current.Length == 0)
            {
                return;
            }

            tokens.Add(current.ToString());
            current.Clear();
        }

        private static string Unquote(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"'
                ? value.Substring(1, value.Length - 2)
                : value;
        }
    }
}
