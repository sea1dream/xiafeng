using UnityEngine;

namespace GalgameFramework
{
    [CreateAssetMenu(menuName = "Galgame/Galgame Config", fileName = "GalgameConfig")]
    public sealed class GalgameConfig : ScriptableObject
    {
        [Header("Story")]
        public string defaultScriptResourcePath = "Galgame/Scripts/demo";
        public string startLabel = "start";

        [Header("Resources")]
        public string backgroundResourcePath = "Galgame/Backgrounds";
        public string characterResourcePath = "Galgame/Characters";
        public string cgResourcePath = "Galgame/CG";
        public string characterPresentationConfigPath = "Galgame/Config/CharacterPortraitConfig";
        public string hotspotPresentationConfigPath = "Galgame/Config/HotspotConfig";
        public string collectionConfigPath = "Galgame/Config/CollectionConfig";
        public string dialogueUiConfigPath = "Galgame/Config/DialogueUiConfig";
        public string bgmResourcePath = "Galgame/Audio/BGM";
        public string sfxResourcePath = "Galgame/Audio/SFX";

        [Header("Opening")]
        public GalgameOpeningAnimationManifest openingAnimationManifest;

        [Header("Text")]
        [Min(0f)] public float defaultLettersPerSecond = 45f;
        [Min(1)] public int maxHistoryLines = 120;

        [Header("Save")]
        [Min(1)] public int maxSaveSlots = 12;

        [Header("UI")]
        public Color dialoguePanelColor = new Color(0f, 0f, 0f, 0.72f);
        public Color choiceButtonColor = new Color(1f, 1f, 1f, 0.92f);

        public static GalgameConfig CreateRuntimeDefault()
        {
            return CreateInstance<GalgameConfig>();
        }
    }
}
