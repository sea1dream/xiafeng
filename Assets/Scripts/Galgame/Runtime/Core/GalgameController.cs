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
        public GalgamePuzzleView PuzzleView { get; private set; }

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
        private bool waitingForPuzzle;
        private bool fastTextMode;
        private bool autoPlayMode;
        private float autoPlayTimer;
        private float ctrlSkipTimer;
        private bool uiHidden;
        private bool backlogOpen;
        private bool restoringCurrentDialogue;
        private int lastEscapeConsumedFrame = -1;
        private Coroutine waitCoroutine;
        private bool waitingForOpening;
        private bool sessionPaused;
        private GalgameSessionMenu sessionMenu;
        private GalgameBacklogView backlogView;
        private Image modalInputBlocker;
        private GalgameCharacterPresentationConfig characterPresentationConfig;
        private GalgameHotspotPresentationConfig hotspotPresentationConfig;
        private GalgameCollectionConfig collectionConfig;
        private GalgameDialogueUiConfig dialogueUiConfig;
        private readonly GalgameRuntimeState state = new GalgameRuntimeState();

        private const float FastTextMultiplier = 2f;
        private const float AutoPlayDelayNormal = 1.35f;
        private const float AutoPlayDelayFast = 0.72f;
        private const float CtrlSkipInterval = 0.085f;

        public GalgameRuntimeState State => state;
        public string CurrentScriptResourcePath => scriptResourcePath;
        public int CurrentCommandIndex => currentIndex;
        public GalgameSessionMenu SessionMenu => sessionMenu;
        public GalgameBacklogView BacklogView => backlogView;
        public bool IsAutoPlayMode => autoPlayMode;
        public bool IsUiHidden => uiHidden;
        public bool IsBacklogOpen => backlogOpen;
        public bool CanSaveGame => script != null && !storyEnded && !waitingForOpening && waitCoroutine == null
            && currentIndex >= 0 && currentIndex < script.Count
            && (script[currentIndex].type == NovelCommandType.Say || script[currentIndex].type == NovelCommandType.Choice
                || script[currentIndex].type == NovelCommandType.Hotspot || script[currentIndex].type == NovelCommandType.Input
                || script[currentIndex].type == NovelCommandType.Puzzle);

        public bool IsSessionPaused => sessionPaused;
        public bool ConsumedEscapeThisFrame => lastEscapeConsumedFrame == Time.frameCount;

        public bool TryConsumeEscape()
        {
            if (backlogOpen)
            {
                CloseBacklog();
                lastEscapeConsumedFrame = Time.frameCount;
                return true;
            }

            if (uiHidden)
            {
                SetUiHidden(false);
                lastEscapeConsumedFrame = Time.frameCount;
                return true;
            }

            return false;
        }

        public void SetSessionPaused(bool paused)
        {
            sessionPaused = paused;
            if (paused)
            {
                if (uiHidden) SetUiHidden(false);
                if (backlogOpen) CloseBacklog();
                if (inputView != null) inputView.DeactivateFocus();
            }
        }

        private bool IsOnDialogueLine => script != null && !storyEnded && !waitingForOpening && waitCoroutine == null
            && !waitingForChoice && !waitingForHotspot && !waitingForInput && !waitingForPuzzle
            && currentIndex >= 0 && currentIndex < script.Count
            && script[currentIndex].type == NovelCommandType.Say;

        private void Awake()
        {
            EnsureReferences();
            if (dialogueView != null)
            {
                dialogueView.AdvanceRequested += HandleAdvanceRequested;
                dialogueView.SpeedRequested += ToggleDialogueSpeed;
                dialogueView.AutoRequested += ToggleAutoPlay;
                dialogueView.BacklogRequested += OpenBacklog;
                dialogueView.SaveRequested += OpenSaveMenu;
                dialogueView.LoadRequested += OpenLoadMenu;
                dialogueView.SkipRequested += HandleAdvanceRequested;
                dialogueView.HideUiRequested += ToggleUiHidden;
                dialogueView.SetSpeedMode(fastTextMode);
                dialogueView.SetAutoMode(autoPlayMode);
            }

            if (quickMenuView != null)
            {
                quickMenuView.Bind(this);
            }

            if (saveLoadView != null)
            {
                saveLoadView.Bind(this);
            }
            EnsureSaveLoadView();
            sessionMenu = GalgameSessionMenu.Create(this, saveLoadView, saveService);
            backlogView = GalgameBacklogView.Create(HandleBacklogClosed);
        }

        private void Update()
        {
            if (sessionPaused || storyEnded || waitingForOpening)
            {
                return;
            }

            if (backlogOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    TryConsumeEscape();
                }
                else if (Input.GetKeyDown(KeyCode.L))
                {
                    CloseBacklog();
                }

                return;
            }

            if (uiHidden)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    TryConsumeEscape();
                }
                else if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)
                    || Input.GetKeyDown(KeyCode.H) || Input.GetKeyDown(KeyCode.Space))
                {
                    SetUiHidden(false);
                }

                return;
            }

            if (waitingForInput || waitingForPuzzle)
            {
                return;
            }

            if (IsOnDialogueLine)
            {
                if (Input.GetKeyDown(KeyCode.L) || Input.mouseScrollDelta.y > 0.25f)
                {
                    OpenBacklog();
                    return;
                }

                if (Input.GetKeyDown(KeyCode.H) || Input.GetMouseButtonDown(1))
                {
                    SetUiHidden(true);
                    return;
                }

                if (Input.GetKeyDown(KeyCode.A))
                {
                    ToggleAutoPlay();
                    return;
                }

                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                {
                    HandleAdvanceRequested();
                    return;
                }

                if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                {
                    ctrlSkipTimer += Time.unscaledDeltaTime;
                    if (ctrlSkipTimer >= CtrlSkipInterval)
                    {
                        ctrlSkipTimer = 0f;
                        if (dialogueView != null && dialogueView.IsTyping) dialogueView.CompleteTyping();
                        else HandleAdvanceRequested();
                    }
                    return;
                }
                ctrlSkipTimer = 0f;

                if (autoPlayMode)
                {
                    if (dialogueView != null && dialogueView.IsTyping)
                    {
                        autoPlayTimer = 0f;
                    }
                    else
                    {
                        autoPlayTimer += Time.deltaTime;
                        var delay = fastTextMode ? AutoPlayDelayFast : AutoPlayDelayNormal;
                        if (autoPlayTimer >= delay)
                        {
                            autoPlayTimer = 0f;
                            HandleAdvanceRequested();
                        }
                    }
                }
            }
            else if (autoPlayMode)
            {
                SetAutoPlay(false);
            }
        }

        private void Start()
        {
            if (GalgameSession.TryConsumeStoryRestore(out var snapshot))
            {
                ApplySaveData(snapshot);
                return;
            }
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
            CancelPendingTransitions();
            GalgameSession.Remember(GalgameSession.NewSnapshot());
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

            ApplySaveData(data);
        }

        public void ApplySaveData(GalgameSaveData data)
        {
            if (data == null) return;
            if (data.sceneName == GalgameSession.MapScene)
            {
                GalgameSession.Load(data);
                return;
            }
            var loadedText = Resources.Load<TextAsset>(data.scriptResourcePath);
            if (loadedText == null)
            {
                Debug.LogWarning("The script for this save is unavailable.");
                return;
            }
            sessionMenu?.Close();
            CancelPendingTransitions();
            GalgameSession.MigrateLegacySnapshot(data);
            GalgameSession.Remember(data);

            storyEnded = false;
            waitingForChoice = false;
            waitingForHotspot = false;
            waitingForInput = false;
            scriptResourcePath = data.scriptResourcePath;
            scriptText = loadedText;
            script = LoadScript();
            state.LoadFromSave(data, config.maxHistoryLines);
            RefreshCollectionView();
            currentIndex = ResolveSaveRestoreIndex(data);
            SetDialogueAdvanceEnabled(true);
            SetModalInputBlockerActive(false, null);
            RestoreStatusFromSave(data);
            RestoreBgmFromState();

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

            // Repainting the saved dialogue must not append it to the backlog again.
            // Chapter-entry jumps and ordinary repeated lines still create new entries.
            restoringCurrentDialogue = string.IsNullOrEmpty(data.entryLabel)
                && currentIndex < script.Count && script[currentIndex].type == NovelCommandType.Say;
            try
            {
                RunUntilInput();
            }
            finally
            {
                restoringCurrentDialogue = false;
            }
        }

        public void OpenSaveMenu()
        {
            if (sessionMenu != null) { sessionMenu.OpenSave(); return; }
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
            if (sessionMenu != null) { sessionMenu.OpenLoad(); return; }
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

            CancelPendingTransitions();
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

            CancelPendingTransitions();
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
            if (CanSaveGame) GalgameSession.Remember(CaptureSaveData());
        }

        private NovelScript LoadScript()
        {
            return GalgameScriptLoader.Load(scriptText, scriptResourcePath, config, out scriptText, out scriptResourcePath);
        }

        private int ResolveSaveRestoreIndex(GalgameSaveData data)
        {
            if (script == null || script.Count == 0)
            {
                return 0;
            }

            if (data == null)
            {
                return ResolveStartIndex(script);
            }

            if (!string.IsNullOrEmpty(data.entryLabel) && script.TryGetLabelIndex(data.entryLabel, out var entryIndex))
            {
                return entryIndex;
            }

            if (!string.IsNullOrEmpty(data.commandLabel) && script.TryGetLabelIndex(data.commandLabel, out var anchorIndex))
            {
                if (data.scriptRevision >= GalgameSession.CurrentScriptRevision)
                {
                    return ResolveAnchoredCommandIndex(anchorIndex, data.commandOffset);
                }

                // Older v2 save created before the current script revision: migrate shifted interaction anchors
                // explicitly, then try typed anchor matching, and otherwise resume safely at the owning label start.
                if (TryMigrateOlderRevisionAnchor(data.commandLabel, data.commandOffset, anchorIndex, out var migratedIndex))
                {
                    return migratedIndex;
                }

                if (!string.IsNullOrWhiteSpace(data.anchorCommandType)
                    && System.Enum.TryParse(data.anchorCommandType, true, out NovelCommandType savedType)
                    && TryFindCommandInLabelBlock(anchorIndex, savedType, data.anchorKey, out var typedIndex))
                {
                    return typedIndex;
                }

                return anchorIndex;
            }

            return Mathf.Clamp(data.commandIndex, 0, script.Count - 1);
        }

        private bool TryMigrateOlderRevisionAnchor(string label, int offset, int anchorIndex, out int resolvedIndex)
        {
            resolvedIndex = anchorIndex;
            if (offset <= 0 || string.IsNullOrWhiteSpace(label))
            {
                return false;
            }

            switch (label)
            {
                case "basement_input":
                case "corridor_input":
                    return TryFindCommandInLabelBlock(anchorIndex, NovelCommandType.Puzzle, null, out resolvedIndex);

                case "playground_real":
                case "shop_input":
                    return TryFindCommandInLabelBlock(anchorIndex, NovelCommandType.Input, null, out resolvedIndex);

                case "playground_enter":
                    if (offset >= 6 && script.TryGetLabelIndex("playground_explore", out var pgExplore))
                    {
                        return TryFindCommandInLabelBlock(pgExplore, NovelCommandType.Hotspot, null, out resolvedIndex);
                    }
                    return false;

                case "shop_enter":
                    if (offset >= 6 && script.TryGetLabelIndex("shop_explore", out var shopExplore))
                    {
                        return TryFindCommandInLabelBlock(shopExplore, NovelCommandType.Hotspot, null, out resolvedIndex);
                    }
                    return false;

                case "gate_enter":
                    if (offset >= 5)
                    {
                        return TryFindCommandInLabelBlock(anchorIndex, NovelCommandType.Input, null, out resolvedIndex);
                    }
                    return false;

                case "gate_left":
                    if (offset >= 2)
                    {
                        return TryFindCommandInLabelBlock(anchorIndex, NovelCommandType.Input, null, out resolvedIndex);
                    }
                    return false;

                case "final_contract":
                    if (offset >= 6)
                    {
                        return TryFindCommandInLabelBlock(anchorIndex, NovelCommandType.Choice, null, out resolvedIndex);
                    }
                    return false;

                default:
                    return false;
            }
        }

        private bool TryFindCommandInLabelBlock(int anchorIndex, NovelCommandType expectedType, string expectedKey, out int matchedIndex)
        {
            matchedIndex = anchorIndex;
            if (script == null || script.Count == 0)
            {
                return false;
            }

            var start = Mathf.Clamp(anchorIndex, 0, script.Count - 1);
            var end = GetLabelBlockEndIndex(start);
            var firstTypeMatch = -1;
            for (var i = start + 1; i <= end; i++)
            {
                var cmd = script[i];
                if (cmd.type != expectedType) continue;
                if (firstTypeMatch < 0) firstTypeMatch = i;
                if (!string.IsNullOrWhiteSpace(expectedKey)
                    && string.Equals(ExtractAnchorKey(cmd), expectedKey, System.StringComparison.Ordinal))
                {
                    matchedIndex = i;
                    return true;
                }
            }

            if (firstTypeMatch >= 0 && (string.IsNullOrWhiteSpace(expectedKey) || expectedType != NovelCommandType.Say))
            {
                matchedIndex = firstTypeMatch;
                return true;
            }

            return false;
        }

        private int GetLabelBlockEndIndex(int safeAnchor)
        {
            var maxInBlock = script.Count - 1;
            for (var i = safeAnchor + 1; i < script.Count; i++)
            {
                if (script[i].type == NovelCommandType.Label)
                {
                    maxInBlock = i - 1;
                    break;
                }
            }

            return Mathf.Max(safeAnchor, maxInBlock);
        }

        private static string ExtractAnchorKey(NovelCommand command)
        {
            if (command == null) return string.Empty;
            switch (command.type)
            {
                case NovelCommandType.Puzzle:
                    return command.resourceKey ?? string.Empty;
                case NovelCommandType.Input:
                    return command.compareValue ?? string.Empty;
                case NovelCommandType.Say:
                    return command.text ?? string.Empty;
                case NovelCommandType.Hotspot:
                    return command.hotspots.Count > 0 ? (command.hotspots[0].targetLabel ?? string.Empty) : string.Empty;
                case NovelCommandType.Choice:
                    return command.choices.Count > 0 ? (command.choices[0].targetLabel ?? string.Empty) : string.Empty;
                default:
                    return string.Empty;
            }
        }

        private int ResolveAnchoredCommandIndex(int anchorIndex, int offset)
        {
            if (script == null || script.Count == 0)
            {
                return 0;
            }

            var safeAnchor = Mathf.Clamp(anchorIndex, 0, script.Count - 1);
            var safeOffset = Mathf.Max(0, offset);
            var maxInBlock = GetLabelBlockEndIndex(safeAnchor);
            return Mathf.Clamp(safeAnchor + safeOffset, safeAnchor, maxInBlock);
        }

        private int ResolveStartIndex(NovelScript loadedScript)
        {
            return GalgameScriptLoader.ResolveStartIndex(loadedScript, config);
        }

        private void HandleAdvanceRequested()
        {
            if (sessionPaused || backlogOpen || uiHidden || storyEnded || waitingForOpening || waitCoroutine != null || waitingForChoice || waitingForHotspot || waitingForInput || waitingForPuzzle)
            {
                return;
            }

            autoPlayTimer = 0f;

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

        public void ToggleAutoPlay()
        {
            SetAutoPlay(!autoPlayMode);
        }

        public void SetAutoPlay(bool enabled)
        {
            autoPlayMode = enabled;
            autoPlayTimer = 0f;
            if (dialogueView != null)
            {
                dialogueView.SetAutoMode(autoPlayMode);
            }
        }

        public void OpenBacklog()
        {
            if (sessionPaused || waitingForOpening || storyEnded || backlogOpen)
            {
                return;
            }

            if (uiHidden) SetUiHidden(false);
            SetAutoPlay(false);
            backlogOpen = true;
            backlogView?.Open(state.History);
        }

        public void CloseBacklog()
        {
            if (!backlogOpen)
            {
                return;
            }

            backlogOpen = false;
            backlogView?.Close();
        }

        private void HandleBacklogClosed()
        {
            backlogOpen = false;
        }

        public void ToggleUiHidden()
        {
            SetUiHidden(!uiHidden);
        }

        public void SetUiHidden(bool hidden)
        {
            if (hidden && (sessionPaused || backlogOpen || !IsOnDialogueLine))
            {
                return;
            }

            if (uiHidden == hidden)
            {
                return;
            }

            uiHidden = hidden;
            if (hidden) SetAutoPlay(false);
            if (dialogueView != null) dialogueView.SetUiHidden(hidden);
            if (statusView != null) statusView.gameObject.SetActive(!hidden);
            if (collectionView != null) collectionView.gameObject.SetActive(!hidden);
            sessionMenu?.SetTriggerVisible(!hidden);
        }

        private float GetDialogueLettersPerSecond()
        {
            var baseSpeed = config != null ? config.defaultLettersPerSecond : 45f;
            return baseSpeed * (fastTextMode ? FastTextMultiplier : 1f);
        }

        private void HandleChoiceSelected(NovelChoice choice)
        {
            if (sessionPaused)
            {
                return;
            }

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
            if (sessionPaused)
            {
                return;
            }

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
            HidePuzzle();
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
            waitingForOpening = true;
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
            waitingForOpening = false;
            currentIndex++;
            SetDialogueAdvanceEnabled(true);
            RunUntilInput();
        }

        private void HandleInputSubmitted(string value)
        {
            if (sessionPaused || script == null || currentIndex < 0 || currentIndex >= script.Count)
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
            SetDialogueAdvanceEnabled(false);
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
                audioService.StopAmbience();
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
                audioService.StopAmbience();
            }

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogWarning("LoadScene command requires a scene name.");
                return;
            }

            try
            {
                if (sceneName.Trim() == GalgameSession.MapScene)
                {
                    GalgameSession.EnterMap(CaptureSaveData(), false);
                    return;
                }
                if (sceneName.Trim() == GalgameSession.TitleScene)
                {
                    var completed = CaptureSaveData();
                    completed.sceneName = GalgameSession.MapScene;
                    completed.canResumeStory = false;
                    GalgameSession.ReturnToTitle(completed);
                    return;
                }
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
            SetDialogueAdvanceEnabled(true);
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
            return CaptureSaveData();
        }

        public GalgameSaveData CaptureSaveData()
        {
            var data = GalgameSaveDataFactory.Create(
                scriptResourcePath,
                config,
                currentIndex,
                state,
                statusView != null ? statusView.CurrentObjective : string.Empty,
                statusView != null ? statusView.CurrentProgress : string.Empty);
            data.formatVersion = GalgameSession.SaveFormatVersion;
            data.scriptRevision = GalgameSession.CurrentScriptRevision;
            data.sceneName = GalgameSession.StoryScene;
            data.canResumeStory = CanSaveGame;
            if (script != null && script.Count > 0)
            {
                var clamped = Mathf.Clamp(currentIndex, 0, script.Count - 1);
                var currentCmd = script[clamped];
                data.anchorCommandType = currentCmd.type.ToString();
                data.anchorKey = ExtractAnchorKey(currentCmd);
                for (var i = clamped; i >= 0; i--)
                {
                    if (script[i].type != NovelCommandType.Label) continue;
                    data.commandLabel = script[i].label;
                    data.commandOffset = clamped - i;
                    break;
                }
            }
            return data;
        }

        public void OpenCampusMap()
        {
            if (!CanSaveGame) return;
            GalgameSession.EnterMap(CaptureSaveData(), true);
        }

        private void CancelPendingTransitions()
        {
            SetAutoPlay(false);
            if (uiHidden) SetUiHidden(false);
            if (backlogOpen) CloseBacklog();
            HidePuzzle();
            if (waitCoroutine != null) StopCoroutine(waitCoroutine);
            waitCoroutine = null;
            waitingForOpening = false;
            if (openingAnimationView != null) openingAnimationView.HideImmediate();
            if (stageView != null) stageView.CancelTransitions();
        }

        private void StartPuzzle(NovelCommand command)
        {
            CloseModalViews();
            HideDialogue();
            SetDialogueAdvanceEnabled(false);
            waitingForPuzzle = true;
            if (PuzzleView == null) PuzzleView = GalgamePuzzleView.Create(this);
            sessionMenu?.SetPuzzleMode(true);
            PuzzleView.Show(command.resourceKey, state, () =>
            {
                if (sessionPaused || !waitingForPuzzle || script[currentIndex] != command) return;
                HidePuzzle();
                SetDialogueAdvanceEnabled(true);
                JumpTo(command.targetLabel);
                RunUntilInput();
            }, () => GalgameSession.Remember(CaptureSaveData()));
        }

        private void HidePuzzle()
        {
            waitingForPuzzle = false;
            if (PuzzleView != null) PuzzleView.Hide();
            sessionMenu?.SetPuzzleMode(false);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && CanSaveGame) GalgameSaveService.SaveAutosave(CaptureSaveData());
        }

        private void OnApplicationQuit()
        {
            if (CanSaveGame) GalgameSaveService.SaveAutosave(CaptureSaveData());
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
            }
            else
            {
                audioService.PlayBgm(state.CurrentBgmKey);
            }

            if (string.IsNullOrWhiteSpace(state.CurrentAmbienceKey))
            {
                audioService.StopAmbience();
            }
            else
            {
                audioService.PlayAmbience(state.CurrentAmbienceKey);
            }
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
                if (CanSaveGame)
                {
                    GalgameSession.Remember(CaptureSaveData());
                }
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
                dialogueView = FindAnyObjectByType<GalgameDialogueView>();
            }

            if (choiceView == null)
            {
                choiceView = FindAnyObjectByType<GalgameChoiceView>();
            }

            if (hotspotView == null)
            {
                hotspotView = FindAnyObjectByType<GalgameHotspotView>(FindObjectsInactive.Include);
            }

            if (inputView == null)
            {
                inputView = FindAnyObjectByType<GalgameInputView>();
            }

            if (statusView == null)
            {
                statusView = FindAnyObjectByType<GalgameStatusView>();
            }

            if (stageView == null)
            {
                stageView = FindAnyObjectByType<GalgameStageView>();
            }

            if (quickMenuView == null)
            {
                quickMenuView = FindAnyObjectByType<GalgameQuickMenuView>();
            }

            if (saveLoadView == null)
            {
                saveLoadView = FindAnyObjectByType<GalgameSaveLoadView>(FindObjectsInactive.Include);
            }

            if (collectionView == null)
            {
                collectionView = FindAnyObjectByType<GalgameCollectionView>(FindObjectsInactive.Include);
            }

            if (openingAnimationView == null)
            {
                openingAnimationView = FindAnyObjectByType<GalgameOpeningAnimationView>(FindObjectsInactive.Include);
            }

            if (audioService == null)
            {
                audioService = FindAnyObjectByType<GalgameAudioService>();
            }

            if (saveService == null)
            {
                saveService = FindAnyObjectByType<GalgameSaveService>();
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
