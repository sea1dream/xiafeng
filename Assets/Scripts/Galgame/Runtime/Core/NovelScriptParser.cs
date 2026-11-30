using System.Collections.Generic;
using System.Globalization;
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
            var expandedContent = NovelScriptIncludeResolver.ExpandIncludes(content, name);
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
            var tokens = NovelScriptTokenizer.Tokenize(line);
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

                case "opening":
                case "openinganimation":
                    commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.OpeningAnimation,
                        lineNumber = lineNumber,
                        resourceKey = tokens.Count > 1 ? tokens[1] : "Galgame/OpeningAnimation"
                    });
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

                case "amb":
                case "ambience":
                    AddIfEnough(tokens, 2, () => commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.Ambience,
                        lineNumber = lineNumber,
                        resourceKey = tokens[1]
                    }));
                    break;

                case "stopamb":
                case "stopambience":
                    commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.StopAmbience,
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

                case "puzzle":
                    AddIfEnough(tokens, 3, () => commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.Puzzle,
                        lineNumber = lineNumber,
                        resourceKey = tokens[1],
                        targetLabel = tokens[2]
                    }));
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

                case "endingcard":
                case "titlecard":
                    AddIfEnough(tokens, 2, () => commands.Add(new NovelCommand
                    {
                        type = NovelCommandType.EndingCard,
                        lineNumber = lineNumber,
                        text = tokens[1],
                        duration = ReadFloat(tokens, 2, 3f),
                        resourceKey = tokens.Count > 3 ? tokens[3] : "Cover"
                    }));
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
                    text = NovelScriptTokenizer.Unquote(line.Substring(colonIndex + 1).Trim())
                };
            }

            return new NovelCommand
            {
                type = NovelCommandType.Say,
                lineNumber = lineNumber,
                text = NovelScriptTokenizer.Unquote(line)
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

            return float.TryParse(tokens[index], NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : fallback;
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

    }
}
