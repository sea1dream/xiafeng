using System;
using UnityEngine;

namespace GalgameFramework
{
    [Serializable]
    public sealed class GalgameCharacterPresentationConfig
    {
        public string configVersion = "1";
        public GalgameStagePortraitLayout[] stagePositions = Array.Empty<GalgameStagePortraitLayout>();
        public GalgameDialoguePortraitLayout dialoguePortraitDefault = GalgameDialoguePortraitLayout.CreateDefault();
        public GalgameCharacterPresentationEntry[] characters = Array.Empty<GalgameCharacterPresentationEntry>();

        public static GalgameCharacterPresentationConfig Load(string resourcePath)
        {
            var path = string.IsNullOrWhiteSpace(resourcePath)
                ? "Galgame/Config/CharacterPortraitConfig"
                : resourcePath.Trim().Replace(".json", string.Empty);
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                Debug.LogWarning($"Missing character presentation config at Resources/{path}.json. Runtime defaults will be used.");
                return CreateDefault();
            }

            try
            {
                var parsed = JsonUtility.FromJson<GalgameCharacterPresentationConfig>(asset.text);
                return parsed != null ? parsed.WithDefaults() : CreateDefault();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Failed to parse character presentation config Resources/{path}.json. {exception.Message}");
                return CreateDefault();
            }
        }

        public GalgameCharacterPresentationEntry FindCharacter(string actor)
        {
            if (string.IsNullOrWhiteSpace(actor) || characters == null)
            {
                return null;
            }

            var actorKey = actor.Trim();
            foreach (var character in characters)
            {
                if (character != null && string.Equals(character.actor, actorKey, StringComparison.OrdinalIgnoreCase))
                {
                    return character;
                }
            }

            return null;
        }

        public string ResolveActorBySpeaker(string speaker)
        {
            if (string.IsNullOrWhiteSpace(speaker) || characters == null)
            {
                return string.Empty;
            }

            var speakerText = speaker.Trim();
            foreach (var character in characters)
            {
                if (character == null)
                {
                    continue;
                }

                if (string.Equals(character.actor, speakerText, StringComparison.OrdinalIgnoreCase))
                {
                    return character.actor;
                }

                var aliases = character.speakerAliases;
                if (aliases == null)
                {
                    continue;
                }

                foreach (var alias in aliases)
                {
                    if (!string.IsNullOrWhiteSpace(alias) && speakerText.Contains(alias.Trim()))
                    {
                        return character.actor;
                    }
                }
            }

            return string.Empty;
        }

        public string ResolveDefaultPortraitKey(string actor)
        {
            var character = FindCharacter(actor);
            return character != null ? character.defaultPortraitKey : string.Empty;
        }

        public bool ShouldShowOnStage(string actor)
        {
            var character = FindCharacter(actor);
            return character == null || character.showOnStage;
        }

        public string ResolveFocusStagePosition(string actor)
        {
            var character = FindCharacter(actor);
            return character == null || string.IsNullOrWhiteSpace(character.focusStagePosition)
                ? "center"
                : character.focusStagePosition;
        }

        public GalgameStagePortraitLayout ResolveStageLayout(string actor, string position, Vector2 fallbackSize, float fallbackYOffset)
        {
            var character = FindCharacter(actor);
            var layout = FindStageLayout(character != null ? character.stageLayouts : null, position)
                ?? FindStageLayout(stagePositions, position)
                ?? FindStageLayout(character != null ? character.stageLayouts : null, "center")
                ?? FindStageLayout(stagePositions, "center");

            return layout != null
                ? layout
                : GalgameStagePortraitLayout.Create("center", 0f, fallbackYOffset, fallbackSize.x, fallbackSize.y);
        }

        public GalgameDialoguePortraitLayout ResolveDialogueLayout(string actor)
        {
            var fallback = dialoguePortraitDefault != null && dialoguePortraitDefault.IsValid()
                ? dialoguePortraitDefault
                : GalgameDialoguePortraitLayout.CreateDefault();
            var character = FindCharacter(actor);
            return character != null && character.dialoguePortrait != null && character.dialoguePortrait.IsValid()
                ? character.dialoguePortrait
                : fallback;
        }

        private GalgameCharacterPresentationConfig WithDefaults()
        {
            if (stagePositions == null || stagePositions.Length == 0)
            {
                stagePositions = CreateDefaultStagePositions();
            }

            if (dialoguePortraitDefault == null || !dialoguePortraitDefault.IsValid())
            {
                dialoguePortraitDefault = GalgameDialoguePortraitLayout.CreateDefault();
            }

            if (characters == null || characters.Length == 0)
            {
                characters = CreateDefaultCharacters();
            }

            foreach (var character in characters)
            {
                if (character != null)
                {
                    character.ApplyDefaults();
                }
            }

            return this;
        }

        private static GalgameStagePortraitLayout FindStageLayout(GalgameStagePortraitLayout[] layouts, string position)
        {
            if (layouts == null || layouts.Length == 0)
            {
                return null;
            }

            var positionKey = string.IsNullOrWhiteSpace(position) ? "center" : position.Trim();
            foreach (var layout in layouts)
            {
                if (layout != null && layout.IsValid() && string.Equals(layout.id, positionKey, StringComparison.OrdinalIgnoreCase))
                {
                    return layout;
                }
            }

            return null;
        }

        private static GalgameCharacterPresentationConfig CreateDefault()
        {
            return new GalgameCharacterPresentationConfig
            {
                stagePositions = CreateDefaultStagePositions(),
                dialoguePortraitDefault = GalgameDialoguePortraitLayout.CreateDefault(),
                characters = CreateDefaultCharacters()
            };
        }

        private static GalgameStagePortraitLayout[] CreateDefaultStagePositions()
        {
            return new[]
            {
                GalgameStagePortraitLayout.Create("farleft", -620f, -260f, 728f, 1260f),
                GalgameStagePortraitLayout.Create("left", -360f, -260f, 728f, 1260f),
                GalgameStagePortraitLayout.Create("center", 0f, -260f, 728f, 1260f),
                GalgameStagePortraitLayout.Create("right", 360f, -260f, 728f, 1260f),
                GalgameStagePortraitLayout.Create("farright", 620f, -260f, 728f, 1260f)
            };
        }

        private static GalgameCharacterPresentationEntry[] CreateDefaultCharacters()
        {
            return new[]
            {
                GalgameCharacterPresentationEntry.Create("xiaoman", "xiaoman_talk", false, "center", new[] { "小满", "林小满" }),
                GalgameCharacterPresentationEntry.Create("xiaoyu", "xiaoyu_neutral", true, "center", new[] { "晓语", "苏晓语" }),
                GalgameCharacterPresentationEntry.Create("classmate", "classmate_girl", true, "center", new[] { "同学", "女同学" }),
                GalgameCharacterPresentationEntry.Create("librarian", "library_admin", true, "center", new[] { "管理员", "图书馆管理员" }),
                GalgameCharacterPresentationEntry.Create("doctor", "doctor", true, "center", new[] { "校医" }),
                GalgameCharacterPresentationEntry.Create("watchman", "watchman_cold", true, "center", new[] { "守夜人", "记忆守夜人" })
            };
        }
    }

    [Serializable]
    public sealed class GalgameCharacterPresentationEntry
    {
        public string actor;
        public string[] speakerAliases = Array.Empty<string>();
        public string defaultPortraitKey;
        public bool showOnStage = true;
        public string focusStagePosition = "center";
        public GalgameStagePortraitLayout[] stageLayouts = Array.Empty<GalgameStagePortraitLayout>();
        public GalgameDialoguePortraitLayout dialoguePortrait;

        public static GalgameCharacterPresentationEntry Create(
            string actor,
            string defaultPortraitKey,
            bool showOnStage,
            string focusStagePosition,
            string[] speakerAliases)
        {
            return new GalgameCharacterPresentationEntry
            {
                actor = actor,
                defaultPortraitKey = defaultPortraitKey,
                showOnStage = showOnStage,
                focusStagePosition = focusStagePosition,
                speakerAliases = speakerAliases
            };
        }

        public void ApplyDefaults()
        {
            if (speakerAliases == null)
            {
                speakerAliases = Array.Empty<string>();
            }

            if (stageLayouts == null)
            {
                stageLayouts = Array.Empty<GalgameStagePortraitLayout>();
            }

            if (string.IsNullOrWhiteSpace(focusStagePosition))
            {
                focusStagePosition = "center";
            }
        }
    }

    [Serializable]
    public sealed class GalgameStagePortraitLayout
    {
        public string id;
        public float x;
        public float y;
        public float width;
        public float height;

        public static GalgameStagePortraitLayout Create(string id, float x, float y, float width, float height)
        {
            return new GalgameStagePortraitLayout
            {
                id = id,
                x = x,
                y = y,
                width = width,
                height = height
            };
        }

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(id) && width > 0f && height > 0f;
        }
    }

    [Serializable]
    public sealed class GalgameDialoguePortraitLayout
    {
        public float rootX;
        public float rootY;
        public float rootWidth;
        public float rootHeight;
        public float imageX;
        public float imageY;
        public float imageWidth;
        public float imageHeight;

        public static GalgameDialoguePortraitLayout CreateDefault()
        {
            return new GalgameDialoguePortraitLayout
            {
                rootX = 60f,
                rootY = 6f,
                rootWidth = 330f,
                rootHeight = 300f,
                imageX = 0f,
                imageY = 16f,
                imageWidth = 500f,
                imageHeight = 790f
            };
        }

        public bool IsValid()
        {
            return rootWidth > 0f && rootHeight > 0f && imageWidth > 0f && imageHeight > 0f;
        }
    }
}
