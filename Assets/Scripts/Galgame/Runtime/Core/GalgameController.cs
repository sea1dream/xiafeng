using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed partial class GalgameController : MonoBehaviour
    {
        [Header("Config")]
        public GalgameConfig config;
        public TextAsset scriptText;
        public string scriptResourcePath;

        [Header("Views")]
        public GalgameDialogueView dialogueView;
        public GalgameChoiceView choiceView;
        public GalgameHotspotView hotspotView;
        public GalgameInputView inputView;
        public GalgameStatusView statusView;
        public GalgameStageView stageView;
        public GalgameQuickMenuView quickMenuView;
        public GalgameSaveLoadView saveLoadView;
        public GalgameCollectionView collectionView;
        public GalgameOpeningAnimationView openingAnimationView;

        [Header("Services")]
        public GalgameAudioService audioService;
        public GalgameSaveService saveService;

        private NovelScript script;
        private GalgameCommandExecutor commandExecutor;
        private int currentIndex;
        private bool storyEnded;
        private bool waitingForChoice;
        private bool waitingForHotspot;
        private bool waitingForInput;
        private bool fastTextMode;
        private Coroutine waitCoroutine;
        private Image modalInputBlocker;
        private GalgameCharacterPresentationConfig characterPresentationConfig;
        private GalgameHotspotPresentationConfig hotspotPresentationConfig;
        private GalgameCollectionConfig collectionConfig;
        private GalgameDialogueUiConfig dialogueUiConfig;
        private readonly GalgameRuntimeState state = new GalgameRuntimeState();

        private const float FastTextMultiplier = 2f;

        public GalgameRuntimeState State => state;
        public string CurrentScriptResourcePath => scriptResourcePath;
        public int CurrentCommandIndex => currentIndex;

        private void Awake()
        {
            EnsureReferences();
            if (dialogueView != null)
            {
                dialogueView.AdvanceRequested += HandleAdvanceRequested;
                dialogueView.SpeedRequested += ToggleDialogueSpeed;
                dialogueView.SaveRequested += OpenSaveMenu;
                dialogueView.LoadRequested += OpenLoadMenu;
                dialogueView.SkipRequested += HandleAdvanceRequested;
                dialogueView.SetSpeedMode(fastTextMode);
            }

            if (quickMenuView != null)
            {
                quickMenuView.Bind(this);
            }

            if (saveLoadView != null)
            {
                saveLoadView.Bind(this);
            }
        }

        private void Start()
        {
            if (GalgamePendingLoadRequest.TryConsumeLoadSlot(out var pendingLoadSlot)
                && saveService != null
                && saveService.HasSave(pendingLoadSlot))
            {
                LoadFromSlot(pendingLoadSlot);
                return;
            }

            RestartStory();
        }

        public void RestartStory()
        {
            storyEnded = false;
            waitingForChoice = false;
            waitingForHotspot = false;
            waitingForInput = false;
            state.Clear();
            RefreshCollectionView();
            script = LoadScript();
            currentIndex = ResolveStartIndex(script);
            SetDialogueAdvanceEnabled(true);
            SetModalInputBlockerActive(false, null);
            if (statusView != null)
            {
                statusView.Clear();
            }

            if (stageView != null)
            {
                stageView.ApplyState(state);
            }

            RestoreBgmFromState();

            if (choiceView != null)
            {
                choiceView.Hide();
            }

            if (hotspotView != null)
            {
                hotspotView.Hide();
            }

            if (inputView != null)
            {
                inputView.Hide();
            }

            if (openingAnimationView != null)
            {
                openingAnimationView.HideImmediate();
            }

            RunUntilInput();
        }

        public void SaveToSlot(int slot)
        {
            if (script == null)
            {
                return;
            }

            saveService.Save(slot, CreateSaveData());
            if (saveLoadView != null)
            {
                saveLoadView.RefreshSlots();
            }
        }

        public void LoadFromSlot(int slot)
        {
            if (!saveService.TryLoad(slot, out var data))
            {
                return;
            }

            storyEnded = false;
            waitingForChoice = false;
            waitingForHotspot = false;
            waitingForInput = false;
            scriptResourcePath = data.scriptResourcePath;
            scriptText = Resources.Load<TextAsset>(scriptResourcePath);
            script = LoadScript();
            state.LoadFromSave(data);
            RefreshCollectionView();
            currentIndex = Mathf.Clamp(data.commandIndex, 0, Mathf.Max(0, script.Count - 1));
            SetDialogueAdvanceEnabled(true);
            SetModalInputBlockerActive(false, null);
            RestoreStatusFromSave(data);

            if (stageView != null)
            {
                stageView.ApplyState(state);
            }

            if (choiceView != null)
            {
                choiceView.Hide();
            }

            if (hotspotView != null)
            {
                hotspotView.Hide();
            }

            if (inputView != null)
            {
                inputView.Hide();
            }

            if (openingAnimationView != null)
            {
                openingAnimationView.HideImmediate();
            }

            RunUntilInput();
        }

        public void OpenSaveMenu()
        {
            EnsureSaveLoadView();
            if (saveLoadView != null)
            {
                saveLoadView.OpenSave();
                return;
            }

            SaveToSlot(0);
        }

        public void OpenLoadMenu()
        {
            EnsureSaveLoadView();
            if (saveLoadView != null)
            {
                saveLoadView.OpenLoad();
                return;
            }

            LoadFromSlot(0);
        }

        public bool HasSaveSlot(int slot)
        {
            return saveService != null && saveService.HasSave(slot);
        }

        public string GetRuntimeVariable(string key)
        {
            return state.GetVariable(key);
        }

        public void SetRuntimeVariable(string key, string value)
        {
            state.SetVariable(key, value);
            RefreshCollectionView();
        }

        public bool TryPlayScriptResource(string resourcePath, string startLabel = null)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                return false;
            }

            scriptResourcePath = resourcePath;
            scriptText = Resources.Load<TextAsset>(scriptResourcePath);
            if (scriptText == null)
            {
                Debug.LogError($"Cannot load galgame script. Expected Resources/{scriptResourcePath}.txt");
                return false;
            }

            storyEnded = false;
            state.Clear();
            RefreshCollectionView();
            script = LoadScript();
            if (!string.IsNullOrWhiteSpace(startLabel) && script.TryGetLabelIndex(startLabel, out var requestedIndex))
            {
                currentIndex = requestedIndex;
            }
            else
            {
                currentIndex = ResolveStartIndex(script);
            }

            CloseModalViews();
            RunUntilInput();
            return true;
        }

        public bool TryJumpToLabel(string label)
        {
            if (script == null)
            {
                script = LoadScript();
            }

            if (script == null || !script.TryGetLabelIndex(label, out var index))
            {
                return false;
            }

            storyEnded = false;
            currentIndex = index;
            CloseModalViews();
            RunUntilInput();
            return true;
        }

        public string GetSaveSlotSummary(int slot)
        {
            if (saveService == null || !saveService.HasSave(slot))
            {
                return "空存档";
            }

            return saveService.TryLoad(slot, out var data) && !string.IsNullOrWhiteSpace(data.savedAt)
                ? data.savedAt
                : "已有存档";
        }

        public Sprite LoadSaveSlotThumbnail(int slot)
        {
            if (saveService == null || !saveService.TryLoad(slot, out var data))
            {
                return null;
            }

            var path = ResolveThumbnailResourcePath(data);
            return string.IsNullOrWhiteSpace(path) ? null : Resources.Load<Sprite>(path);
        }

        private void RunUntilInput()
        {
            commandExecutor ??= new GalgameCommandExecutor(this);
            commandExecutor.RunUntilInput();
        }

        private NovelScript LoadScript()
        {
            return GalgameScriptLoader.Load(scriptText, scriptResourcePath, config, out scriptText, out scriptResourcePath);
        }

        private int ResolveStartIndex(NovelScript loadedScript)
        {
            return GalgameScriptLoader.ResolveStartIndex(loadedScript, config);
        }

        private void HandleAdvanceRequested()
        {
            if (storyEnded || waitingForChoice || waitingForHotspot || waitingForInput)
            {
                return;
            }

            if (dialogueView != null && dialogueView.IsTyping)
            {
                dialogueView.CompleteTyping();
                return;
            }

            currentIndex++;
            RunUntilInput();
        }

        private void ToggleDialogueSpeed()
        {
            fastTextMode = !fastTextMode;
            if (dialogueView != null)
            {
                dialogueView.SetSpeedMode(fastTextMode);
            }
        }

        private float GetDialogueLettersPerSecond()
        {
            var baseSpeed = config != null ? config.defaultLettersPerSecond : 45f;
            return baseSpeed * (fastTextMode ? FastTextMultiplier : 1f);
        }

        private void HandleChoiceSelected(NovelChoice choice)
        {
            waitingForChoice = false;
            SetDialogueAdvanceEnabled(true);
            SetModalInputBlockerActive(false, null);

            if (choiceView != null)
            {
                choiceView.Hide();
            }

            if (choice == null || string.IsNullOrWhiteSpace(choice.targetLabel))
            {
                currentIndex++;
                RunUntilInput();
                return;
            }

            JumpTo(choice.targetLabel);
            RunUntilInput();
        }

        private void HandleHotspotSelected(NovelHotspot hotspot)
        {
            waitingForHotspot = false;
            SetDialogueAdvanceEnabled(true);
            SetModalInputBlockerActive(false, null);

            if (hotspotView != null)
            {
                hotspotView.Hide();
            }

            if (hotspot == null || string.IsNullOrWhiteSpace(hotspot.targetLabel))
            {
                currentIndex++;
                RunUntilInput();
                return;
            }

            JumpTo(hotspot.targetLabel);
            RunUntilInput();
        }

        private void CloseModalViews()
        {
            waitingForChoice = false;
            waitingForHotspot = false;
            waitingForInput = false;
            SetDialogueAdvanceEnabled(true);
            SetModalInputBlockerActive(false, null);

            if (choiceView != null)
            {
                choiceView.Hide();
            }

            if (hotspotView != null)
            {
                hotspotView.Hide();
            }

            if (inputView != null)
            {
                inputView.Hide();
            }
        }

        private void HideDialogue()
        {
            if (dialogueView != null)
            {
                dialogueView.Hide();
            }
        }

        private void StartOpeningAnimation(string resourcePath)
        {
            EnsureOpeningAnimationView();
            SetDialogueAdvanceEnabled(false);
            HideDialogue();
            SetModalInputBlockerActive(false, null);

            if (choiceView != null)
            {
                choiceView.Hide();
            }

            if (hotspotView != null)
            {
                hotspotView.Hide();
            }

            if (inputView != null)
            {
                inputView.Hide();
            }

            if (openingAnimationView == null)
            {
                Debug.LogWarning("Opening animation view is missing; continuing the story.");
                HandleOpeningAnimationCompleted();
                return;
            }

            openingAnimationView.SetManifest(config != null ? config.openingAnimationManifest : null);
            openingAnimationView.Play(
                resourcePath,
                key =>
                {
                    if (audioService != null)
                    {
                        audioService.PlaySfx(key);
                    }
                },
                HandleOpeningAnimationCompleted);
        }

        private void HandleOpeningAnimationCompleted()
        {
            currentIndex++;
            SetDialogueAdvanceEnabled(true);
            RunUntilInput();
        }

        private void HandleInputSubmitted(string value)
        {
            if (script == null || currentIndex < 0 || currentIndex >= script.Count)
            {
                return;
            }

            var command = script[currentIndex];
            if (command.type != NovelCommandType.Input)
            {
                return;
            }

            if (inputView != null)
            {
                inputView.Hide();
            }

            waitingForInput = false;
            SetDialogueAdvanceEnabled(true);
            SetModalInputBlockerActive(false, null);

            if (string.Equals((value ?? string.Empty).Trim(), command.compareValue, System.StringComparison.OrdinalIgnoreCase))
            {
                JumpTo(command.targetLabel);
            }
            else if (!string.IsNullOrWhiteSpace(command.failureLabel))
            {
                JumpTo(command.failureLabel);
            }
            else
            {
                currentIndex++;
            }

            RunUntilInput();
        }

        private void SetDialogueAdvanceEnabled(bool enabled)
        {
            if (dialogueView != null)
            {
                dialogueView.SetAdvanceInteractable(enabled);
            }
        }

        private void SetModalInputBlockerActive(bool active, Transform modalContent)
        {
            EnsureModalInputBlocker();
            if (modalInputBlocker == null)
            {
                return;
            }

            if (active && modalContent != null && modalInputBlocker.transform.parent == modalContent.parent)
            {
                modalInputBlocker.transform.SetAsLastSibling();
                modalContent.SetAsLastSibling();
            }

            modalInputBlocker.raycastTarget = active;
            modalInputBlocker.gameObject.SetActive(active);

            if (active && collectionView != null)
            {
                collectionView.BringToFront();
            }
        }

        private void EnsureModalInputBlocker()
        {
            Transform parent = null;
            if (dialogueView != null && dialogueView.transform.parent != null)
            {
                parent = dialogueView.transform.parent;
            }

            modalInputBlocker = GalgameRuntimeUiFactory.EnsureModalInputBlocker(modalInputBlocker, parent);
        }

        private void JumpTo(string label)
        {
            if (script != null && script.TryGetLabelIndex(label, out var index))
            {
                currentIndex = index;
                return;
            }

            Debug.LogWarning($"Galgame label not found: {label}");
            currentIndex++;
        }

        private void StartWait(float seconds)
        {
            if (waitCoroutine != null)
            {
                StopCoroutine(waitCoroutine);
            }

            waitCoroutine = StartCoroutine(WaitAndContinue(seconds));
        }

        private void ShowEndingCard(string text, float seconds, string returnSceneName)
        {
            storyEnded = true;
            CloseModalViews();
            HideDialogue();
            SetDialogueAdvanceEnabled(false);

            if (audioService != null)
            {
                audioService.StopBgm();
            }

            var sceneName = string.IsNullOrWhiteSpace(returnSceneName) ? "Cover" : returnSceneName;
            if (stageView != null)
            {
                stageView.ShowEndingCard(text, seconds, () => LoadSceneFromCommand(sceneName));
                return;
            }

            StartCoroutine(LoadSceneAfterDelay(seconds, sceneName));
        }

        private void LoadSceneFromCommand(string sceneName)
        {
            storyEnded = true;
            if (audioService != null)
            {
                audioService.StopBgm();
            }

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogWarning("LoadScene command requires a scene name.");
                return;
            }

            try
            {
                SceneManager.LoadScene(sceneName.Trim());
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"Failed to load scene '{sceneName}'. Make sure it is added to Build Settings. {exception.Message}");
            }
        }

        private IEnumerator WaitAndContinue(float seconds)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, seconds));
            waitCoroutine = null;
            currentIndex++;
            RunUntilInput();
        }

        private IEnumerator LoadSceneAfterDelay(float seconds, string sceneName)
        {
            yield return new WaitForSeconds(Mathf.Max(0.1f, seconds));
            LoadSceneFromCommand(sceneName);
        }

        private GalgameSaveData CreateSaveData()
        {
            return GalgameSaveDataFactory.Create(
                scriptResourcePath,
                config,
                currentIndex,
                state,
                statusView != null ? statusView.CurrentObjective : string.Empty,
                statusView != null ? statusView.CurrentProgress : string.Empty);
        }

        private void RestoreStatusFromSave(GalgameSaveData data)
        {
            if (statusView == null)
            {
                return;
            }

            var objective = data != null ? data.objectiveText : string.Empty;
            var progress = data != null ? data.progressText : string.Empty;

            if (string.IsNullOrWhiteSpace(objective) || string.IsNullOrWhiteSpace(progress))
            {
                ResolveStatusBeforeIndex(currentIndex, ref objective, ref progress);
            }

            statusView.Restore(objective, progress);
        }

        private void ResolveStatusBeforeIndex(int index, ref string objective, ref string progress)
        {
            if (script == null || script.Count == 0)
            {
                return;
            }

            var safeIndex = Mathf.Clamp(index, 0, script.Count - 1);
            for (var i = safeIndex; i >= 0; i--)
            {
                var command = script[i];
                if (string.IsNullOrWhiteSpace(objective) && command.type == NovelCommandType.Objective)
                {
                    objective = command.text;
                }
                else if (string.IsNullOrWhiteSpace(progress) && command.type == NovelCommandType.Progress)
                {
                    progress = command.text;
                }

                if (!string.IsNullOrWhiteSpace(objective) && !string.IsNullOrWhiteSpace(progress))
                {
                    return;
                }
            }
        }

        private void RestoreBgmFromState()
        {
            if (audioService == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(state.CurrentBgmKey))
            {
                audioService.StopBgm();
                return;
            }

            audioService.PlayBgm(state.CurrentBgmKey);
        }

        private static string ResolveThumbnailResourcePath(GalgameSaveData data)
        {
            return GalgameSaveDataFactory.ResolveThumbnailResourcePath(data);
        }

        private Sprite ResolveSpeakerPortrait(string actor)
        {
            if (string.IsNullOrWhiteSpace(actor))
            {
                return null;
            }

            if (stageView != null)
            {
                var sprite = stageView.GetCharacterSprite(actor);
                if (sprite != null)
                {
                    return sprite;
                }
            }

            if (state.Characters.TryGetValue(actor, out var character) && !string.IsNullOrWhiteSpace(character.resourceKey))
            {
                return Resources.Load<Sprite>($"{config.characterResourcePath}/{character.resourceKey}");
            }

            var defaultPortraitKey = characterPresentationConfig != null
                ? characterPresentationConfig.ResolveDefaultPortraitKey(actor)
                : string.Empty;
            if (!string.IsNullOrWhiteSpace(defaultPortraitKey))
            {
                return Resources.Load<Sprite>($"{config.characterResourcePath}/{defaultPortraitKey}");
            }

            return null;
        }

        private GalgameDialoguePortraitLayout ResolveSpeakerPortraitLayout(string actor)
        {
            return characterPresentationConfig != null
                ? characterPresentationConfig.ResolveDialogueLayout(actor)
                : GalgameDialoguePortraitLayout.CreateDefault();
        }

        private string ResolveSpeakerActor(string speaker)
        {
            return characterPresentationConfig != null
                ? characterPresentationConfig.ResolveActorBySpeaker(speaker)
                : string.Empty;
        }

        private IReadOnlyList<NovelHotspot> ResolveHotspots(IReadOnlyList<NovelHotspot> hotspots)
        {
            return hotspotPresentationConfig != null
                ? hotspotPresentationConfig.ResolveHotspots(hotspots)
                : hotspots;
        }

        private void RefreshCollectionView()
        {
            if (collectionView != null)
            {
                collectionView.Refresh(state);
            }
        }

        private void HandleCollectionItemSelected(GalgameCollectionItem item)
        {
            if (item == null)
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(item.clickSetVariableName))
            {
                state.SetVariable(item.clickSetVariableName, item.clickSetVariableValue);
            }

            if (!string.IsNullOrWhiteSpace(item.clickConsumeVariableName))
            {
                state.SetVariable(item.clickConsumeVariableName, item.clickConsumeVariableValue);
            }

            if (!string.IsNullOrWhiteSpace(item.clickSetVariableName) || !string.IsNullOrWhiteSpace(item.clickConsumeVariableName))
            {
                RefreshCollectionView();
            }

            if (collectionView != null && !string.IsNullOrWhiteSpace(item.detailResourcePath))
            {
                collectionView.ShowItemDetail(item);
            }
        }

        private void EnsureReferences()
        {
            if (config == null)
            {
                config = Resources.Load<GalgameConfig>("Galgame/Config/DefaultGalgameConfig");
            }

            if (config == null)
            {
                config = GalgameConfig.CreateRuntimeDefault();
            }

            characterPresentationConfig = GalgameCharacterPresentationConfig.Load(config.characterPresentationConfigPath);
            hotspotPresentationConfig = GalgameHotspotPresentationConfig.Load(config.hotspotPresentationConfigPath);
            collectionConfig = GalgameCollectionConfig.Load(config.collectionConfigPath);
            dialogueUiConfig = GalgameDialogueUiConfig.Load(config.dialogueUiConfigPath);

            if (dialogueView == null)
            {
                dialogueView = FindObjectOfType<GalgameDialogueView>();
            }

            if (choiceView == null)
            {
                choiceView = FindObjectOfType<GalgameChoiceView>();
            }

            if (hotspotView == null)
            {
                hotspotView = FindObjectOfType<GalgameHotspotView>(true);
            }

            if (inputView == null)
            {
                inputView = FindObjectOfType<GalgameInputView>();
            }

            if (statusView == null)
            {
                statusView = FindObjectOfType<GalgameStatusView>();
            }

            if (stageView == null)
            {
                stageView = FindObjectOfType<GalgameStageView>();
            }

            if (quickMenuView == null)
            {
                quickMenuView = FindObjectOfType<GalgameQuickMenuView>();
            }

            if (saveLoadView == null)
            {
                saveLoadView = FindObjectOfType<GalgameSaveLoadView>(true);
            }

            if (collectionView == null)
            {
                collectionView = FindObjectOfType<GalgameCollectionView>(true);
            }

            if (openingAnimationView == null)
            {
                openingAnimationView = FindObjectOfType<GalgameOpeningAnimationView>(true);
            }

            if (audioService == null)
            {
                audioService = FindObjectOfType<GalgameAudioService>();
            }

            if (saveService == null)
            {
                saveService = FindObjectOfType<GalgameSaveService>();
            }

            if (audioService == null)
            {
                audioService = gameObject.AddComponent<GalgameAudioService>();
            }

            if (saveService == null)
            {
                saveService = gameObject.AddComponent<GalgameSaveService>();
            }

            if (stageView != null)
            {
                stageView.Initialize(config, characterPresentationConfig);
            }
            else
            {
                Debug.LogError("GalgameController requires a GalgameStageView. Use Galgame/Create Starter Scene to generate one.");
            }

            if (audioService != null)
            {
                audioService.Initialize(config);
            }

            EnsureCollectionView();
            if (collectionView != null)
            {
                collectionView.ItemSelected -= HandleCollectionItemSelected;
                collectionView.ItemSelected += HandleCollectionItemSelected;
                collectionView.Initialize(collectionConfig);
                collectionView.Refresh(state);
            }

            if (dialogueView != null)
            {
                dialogueView.Initialize(dialogueUiConfig);
            }
            else
            {
                Debug.LogError("GalgameController requires a GalgameDialogueView. Use Galgame/Create Starter Scene to generate one.");
            }

            if (choiceView == null)
            {
                Debug.LogError("GalgameController requires a GalgameChoiceView. Use Galgame/Create Starter Scene to generate one.");
            }

            if (inputView == null)
            {
                Debug.LogError("GalgameController requires a GalgameInputView. Use Galgame/Create Starter Scene to generate one.");
            }
        }

        private void EnsureHotspotView()
        {
            hotspotView = GalgameRuntimeUiFactory.EnsureHotspotView(hotspotView);
        }

        private void EnsureCollectionView()
        {
            collectionView = GalgameRuntimeUiFactory.EnsureCollectionView(collectionView);
        }

        private void EnsureOpeningAnimationView()
        {
            openingAnimationView = GalgameRuntimeUiFactory.EnsureOpeningAnimationView(openingAnimationView);
        }

        private void EnsureSaveLoadView()
        {
            saveLoadView = GalgameRuntimeUiFactory.EnsureSaveLoadView(saveLoadView, this);
        }
    }
}
