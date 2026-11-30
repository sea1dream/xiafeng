using System;
using System.Collections.Generic;

namespace GalgameFramework
{
    public enum NovelCommandType
    {
        Label,
        Say,
        Background,
        Character,
        HideCharacter,
        ClearCharacters,
        Cg,
        OpeningAnimation,
        Bgm,
        StopBgm,
        Ambience,
        StopAmbience,
        Sfx,
        Choice,
        Hotspot,
        Jump,
        SetVariable,
        IfJump,
        Input,
        Objective,
        Progress,
        Wait,
        EndingCard,
        LoadScene,
        End,
        Puzzle
    }

    [Serializable]
    public sealed class NovelChoice
    {
        public string text;
        public string targetLabel;
        public string conditionVariable;
        public string conditionOperator = "==";
        public string conditionValue;

        public bool IsAvailable(GalgameRuntimeState state)
        {
            if (string.IsNullOrWhiteSpace(conditionVariable))
            {
                return true;
            }

            return state != null && state.VariableMatches(conditionVariable, conditionOperator, conditionValue);
        }
    }

    [Serializable]
    public sealed class NovelHotspot
    {
        public string text;
        public string targetLabel;
        public float x;
        public float y;
        public float width;
        public float height;
        public string spriteResourcePath;
        public float buttonAlpha = -1f;
        public bool preserveSpriteAspect = true;
        public float rotationZ;
        public string conditionVariable;
        public string conditionOperator = "==";
        public string conditionValue;

        public bool IsAvailable(GalgameRuntimeState state)
        {
            if (string.IsNullOrWhiteSpace(conditionVariable))
            {
                return true;
            }

            return state != null && state.VariableMatches(conditionVariable, conditionOperator, conditionValue);
        }
    }

    [Serializable]
    public sealed class NovelCommand
    {
        public NovelCommandType type;
        public int lineNumber;

        public string label;
        public string speaker;
        public string text;
        public string resourceKey;
        public string actor;
        public string position;
        public string variableName;
        public string variableValue;
        public string compareOperator;
        public string compareValue;
        public string targetLabel;
        public string failureLabel;
        public bool inlineInput;
        public float duration;
        public readonly List<NovelChoice> choices = new List<NovelChoice>();
        public readonly List<NovelHotspot> hotspots = new List<NovelHotspot>();

        public override string ToString()
        {
            return $"{lineNumber}: {type} {speaker} {text} {targetLabel}";
        }
    }
}
