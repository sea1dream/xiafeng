using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameController : MonoBehaviour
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

        [Header("Services")]
        public GalgameAudioService audioService;
        public GalgameSaveService saveService;

        private NovelScript script;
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
            if (script == null || storyEnded)
            {
                return;
            }

            var guard = 0;
            while (currentIndex >= 0 && currentIndex < script.Count && guard++ < 10000)
            {
                var command = script[currentIndex];
                switch (command.type)
                {
                    case NovelCommandType.Label:
                        currentIndex++;
                        break;

                    case NovelCommandType.Say:
                        state.AddHistory(command.speaker, command.text, config.maxHistoryLines);
                        SetDialogueAdvanceEnabled(true);
                        var speakerActor = ResolveSpeakerActor(command.speaker);
                        if (dialogueView != null)
                        {
                            dialogueView.ShowLine(command.speaker, command.text, GetDialogueLettersPerSecond());
                            dialogueView.SetSpeakerPortrait(
                                ResolveSpeakerPortrait(speakerActor),
                                ResolveSpeakerPortraitLayout(speakerActor));
                        }

                        if (stageView != null)
                        {
                            stageView.FocusCharacter(speakerActor);
                        }
                        return;

                    case NovelCommandType.Background:
                        state.CurrentBackgroundKey = command.resourceKey;
                        if (stageView != null)
                        {
                            stageView.ShowBackground(command.resourceKey);
                        }
                        currentIndex++;
                        break;

                    case NovelCommandType.Character:
                        state.SetCharacter(command.actor, command.resourceKey, command.position);
                        if (stageView != null)
                        {
                            stageView.ShowCharacter(command.actor, command.resourceKey, command.position);
                        }
                        currentIndex++;
                        break;

                    case NovelCommandType.HideCharacter:
                        state.RemoveCharacter(command.actor);
                        if (stageView != null)
                        {
                            stageView.HideCharacter(command.actor);
                        }
                        currentIndex++;
                        break;

                    case NovelCommandType.ClearCharacters:
                        state.ClearCharacters();
                        state.CurrentCgKey = string.Empty;
                        if (stageView != null)
                        {
                            stageView.ClearCharacters();
                            stageView.HideCg();
                        }
                        currentIndex++;
                        break;

                    case NovelCommandType.Cg:
                        state.CurrentCgKey = command.resourceKey;
                        state.UnlockCg(command.resourceKey);
                        if (stageView != null)
                        {
                            stageView.ShowCg(command.resourceKey);
                        }
                        currentIndex++;
                        break;

                    case NovelCommandType.Bgm:
                        state.CurrentBgmKey = command.resourceKey;
                        if (audioService != null)
                        {
                            audioService.PlayBgm(command.resourceKey);
                        }
                        currentIndex++;
                        break;

                    case NovelCommandType.StopBgm:
                        state.CurrentBgmKey = string.Empty;
                        if (audioService != null)
                        {
                            audioService.StopBgm();
                        }
                        currentIndex++;
                        break;

                    case NovelCommandType.Sfx:
                        if (audioService != null)
                        {
                            audioService.PlaySfx(command.resourceKey);
                        }
                        currentIndex++;
                        break;

                    case NovelCommandType.Choice:
                        if (choiceView != null)
                        {
                            waitingForChoice = true;
                            SetDialogueAdvanceEnabled(false);
                            SetModalInputBlockerActive(true, choiceView.transform);
                            choiceView.ShowChoices(command.choices, state, HandleChoiceSelected);
                        }
                        return;

                    case NovelCommandType.Hotspot:
                        EnsureHotspotView();
                        if (hotspotView != null)
                        {
                            waitingForHotspot = true;
                            SetDialogueAdvanceEnabled(false);
                            HideDialogue();
                            SetModalInputBlockerActive(true, hotspotView.transform);
                            var hotspots = ResolveHotspots(command.hotspots);
                            var buttonAlpha = hotspotPresentationConfig != null
                                ? hotspotPresentationConfig.ResolveButtonAlpha()
                                : 0.001f;
                            hotspotView.ShowHotspots(hotspots, state, HandleHotspotSelected, buttonAlpha);
                        }
                        return;

                    case NovelCommandType.Jump:
                        JumpTo(command.targetLabel);
                        break;

                    case NovelCommandType.SetVariable:
                        state.SetVariable(command.variableName, command.variableValue);
                        RefreshCollectionView();
                        currentIndex++;
                        break;

                    case NovelCommandType.IfJump:
                        if (state.VariableMatches(command.variableName, command.compareOperator, command.compareValue))
                        {
                            JumpTo(command.targetLabel);
                        }
                        else
                        {
                            currentIndex++;
                        }
                        break;

                    case NovelCommandType.Input:
                        if (inputView != null)
                        {
                            waitingForInput = true;
                            SetDialogueAdvanceEnabled(false);
                            if (command.inlineInput)
                            {
                                HideDialogue();
                            }

                            SetModalInputBlockerActive(true, inputView.transform);
                            inputView.ShowInput(command.text, HandleInputSubmitted, command.inlineInput);
                        }
                        return;

                    case NovelCommandType.Objective:
                        if (statusView != null)
                        {
                            statusView.SetObjective(command.text);
                        }
                        currentIndex++;
                        break;

                    case NovelCommandType.Progress:
                        if (statusView != null)
                        {
                            statusView.SetProgress(command.text);
                        }
                        currentIndex++;
                        break;

                    case NovelCommandType.Wait:
                        StartWait(command.duration);
                        return;

                    case NovelCommandType.LoadScene:
                        LoadSceneFromCommand(command.resourceKey);
                        return;

                    case NovelCommandType.End:
                        storyEnded = true;
                        if (dialogueView != null)
                        {
                            dialogueView.ShowLine(string.Empty, "完", 0f);
                            dialogueView.SetSpeakerPortrait(null);
                        }
                        return;
                }
            }

            if (guard >= 10000)
            {
                Debug.LogError("Galgame runner stopped because the script may contain an infinite command loop.");
            }
        }

        private NovelScript LoadScript()
        {
            if (scriptText == null)
            {
                var path = string.IsNullOrWhiteSpace(scriptResourcePath)
                    ? config.defaultScriptResourcePath
                    : scriptResourcePath;
                scriptText = Resources.Load<TextAsset>(path);
                scriptResourcePath = path;
            }

            if (scriptText == null)
            {
                Debug.LogError($"Cannot load galgame script. Expected Resources/{scriptResourcePath}.txt");
                return new NovelScript("Empty", new System.Collections.Generic.List<NovelCommand>());
            }

            return NovelScriptParser.Parse(scriptText);
        }

        private int ResolveStartIndex(NovelScript loadedScript)
        {
            if (loadedScript != null && loadedScript.TryGetLabelIndex(config.startLabel, out var index))
            {
                return index;
            }

            return 0;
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
        }

        private void EnsureModalInputBlocker()
        {
            if (modalInputBlocker != null)
            {
                return;
            }

            Transform parent = null;
            if (dialogueView != null && dialogueView.transform.parent != null)
            {
                parent = dialogueView.transform.parent;
            }
            else
            {
                var canvas = FindObjectOfType<Canvas>();
                if (canvas != null)
                {
                    parent = canvas.transform;
                }
            }

            if (parent == null)
            {
                return;
            }

            var existing = parent.Find("ModalInputBlocker");
            if (existing != null && existing.TryGetComponent(out modalInputBlocker))
            {
                modalInputBlocker.color = new Color(0f, 0f, 0f, 0f);
                modalInputBlocker.raycastTarget = false;
                modalInputBlocker.gameObject.SetActive(false);
                return;
            }

            var blockerObject = new GameObject("ModalInputBlocker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            blockerObject.transform.SetParent(parent, false);

            var rect = blockerObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            modalInputBlocker = blockerObject.GetComponent<Image>();
            modalInputBlocker.color = new Color(0f, 0f, 0f, 0f);
            modalInputBlocker.raycastTarget = false;
            blockerObject.SetActive(false);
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

        private GalgameSaveData CreateSaveData()
        {
            var data = new GalgameSaveData
            {
                scriptResourcePath = string.IsNullOrWhiteSpace(scriptResourcePath)
                    ? config.defaultScriptResourcePath
                    : scriptResourcePath,
                commandIndex = currentIndex,
                backgroundKey = state.CurrentBackgroundKey,
                cgKey = state.CurrentCgKey,
                bgmKey = state.CurrentBgmKey,
                objectiveText = statusView != null ? statusView.CurrentObjective : string.Empty,
                progressText = statusView != null ? statusView.CurrentProgress : string.Empty
            };
            data.thumbnailResourcePath = ResolveThumbnailResourcePath(data);

            foreach (var pair in state.Variables)
            {
                data.variables.Add(new GalgameVariableEntry
                {
                    key = pair.Key,
                    value = pair.Value
                });
            }

            foreach (var character in state.Characters.Values)
            {
                data.characters.Add(character);
            }

            foreach (var cg in state.UnlockedCgs)
            {
                data.unlockedCgs.Add(cg);
            }

            return data;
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
            if (data == null)
            {
                return string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(data.thumbnailResourcePath))
            {
                return data.thumbnailResourcePath;
            }

            if (!string.IsNullOrWhiteSpace(data.cgKey))
            {
                return $"Galgame/CG/{data.cgKey}";
            }

            if (!string.IsNullOrWhiteSpace(data.backgroundKey))
            {
                return $"Galgame/Backgrounds/{data.backgroundKey}";
            }

            return string.Empty;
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
                collectionView.Initialize(collectionConfig);
                collectionView.Refresh(state);
            }

            if (dialogueView == null)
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
            if (hotspotView != null)
            {
                return;
            }

            hotspotView = FindObjectOfType<GalgameHotspotView>(true);
            if (hotspotView != null)
            {
                return;
            }

            var canvas = FindObjectOfType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("GalgameController cannot create hotspots without a Canvas.");
                return;
            }

            var rootObject = new GameObject("Hotspots", typeof(RectTransform));
            rootObject.transform.SetParent(canvas.transform, false);
            var rootRect = rootObject.GetComponent<RectTransform>();
            Stretch(rootRect);

            hotspotView = rootObject.AddComponent<GalgameHotspotView>();
            hotspotView.hotspotRoot = rootRect;
            rootObject.SetActive(false);
        }

        private void EnsureCollectionView()
        {
            if (collectionView != null)
            {
                return;
            }

            collectionView = FindObjectOfType<GalgameCollectionView>(true);
            if (collectionView != null)
            {
                return;
            }

            var canvas = FindObjectOfType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("GalgameController cannot create collection view without a Canvas.");
                return;
            }

            var rootObject = new GameObject("CollectionPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rootObject.transform.SetParent(canvas.transform, false);
            collectionView = rootObject.AddComponent<GalgameCollectionView>();
            rootObject.transform.SetAsLastSibling();
        }

        private void EnsureSaveLoadView()
        {
            if (saveLoadView != null)
            {
                return;
            }

            var canvas = FindObjectOfType<Canvas>();
            if (canvas == null)
            {
                return;
            }

            var rootObject = new GameObject("SaveLoadPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rootObject.transform.SetParent(canvas.transform, false);
            var rootRect = rootObject.GetComponent<RectTransform>();
            Stretch(rootRect);

            var background = rootObject.GetComponent<Image>();
            background.sprite = Resources.Load<Sprite>("Galgame/UI/save_screen");
            background.color = Color.white;
            background.raycastTarget = true;

            var title = CreateRuntimeText("Title", rootRect, 46, FontStyle.Bold, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -66f);
            title.rectTransform.sizeDelta = new Vector2(520f, 72f);
            title.color = new Color(0.52f, 0.28f, 0.18f, 1f);

            var hint = CreateRuntimeText("Hint", rootRect, 24, FontStyle.Normal, TextAnchor.MiddleCenter);
            hint.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            hint.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            hint.rectTransform.pivot = new Vector2(0.5f, 1f);
            hint.rectTransform.anchoredPosition = new Vector2(0f, -126f);
            hint.rectTransform.sizeDelta = new Vector2(760f, 48f);
            hint.color = new Color(0.42f, 0.24f, 0.17f, 0.9f);

            var close = CreateRuntimeButton("Close", rootRect, "关闭", 22);
            var closeRect = close.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-60f, -58f);
            closeRect.sizeDelta = new Vector2(140f, 52f);
            close.GetComponent<Image>().color = new Color(1f, 0.96f, 0.88f, 0.88f);

            var slotLayoutObject = new GameObject("SaveSlotLayout", typeof(RectTransform));
            slotLayoutObject.transform.SetParent(rootRect, false);
            var slotLayout = slotLayoutObject.GetComponent<RectTransform>();
            Stretch(slotLayout);

            var positions = new[]
            {
                new Vector2(-425f, 185f),
                new Vector2(-40f, 220f),
                new Vector2(360f, 250f),
                new Vector2(-405f, -75f),
                new Vector2(25f, -25f)
            };
            var sizes = new[]
            {
                new Vector2(300f, 150f),
                new Vector2(310f, 150f),
                new Vector2(320f, 150f),
                new Vector2(310f, 150f),
                new Vector2(330f, 150f)
            };
            var buttons = new Button[positions.Length];
            var thumbnails = new Image[positions.Length];
            var labels = new Text[positions.Length];

            for (var i = 0; i < positions.Length; i++)
            {
                var button = CreateRuntimeButton($"SaveSlot{i + 1}", slotLayout, $"存档 {i + 1}\n空存档", 16);
                var rect = button.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = positions[i];
                rect.sizeDelta = sizes[i];
                rect.localEulerAngles = new Vector3(0f, 0f, 5f);
                button.GetComponent<Image>().color = new Color(1f, 0.92f, 0.78f, 0.08f);

                var thumbnailObject = new GameObject("Thumbnail", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                thumbnailObject.transform.SetParent(rect, false);
                var thumbnailRect = thumbnailObject.GetComponent<RectTransform>();
                thumbnailRect.anchorMin = new Vector2(0f, 0.34f);
                thumbnailRect.anchorMax = new Vector2(1f, 1f);
                thumbnailRect.offsetMin = new Vector2(10f, 6f);
                thumbnailRect.offsetMax = new Vector2(-10f, -8f);

                var thumbnail = thumbnailObject.GetComponent<Image>();
                thumbnail.color = new Color(1f, 0.96f, 0.86f, 0.16f);
                thumbnail.preserveAspect = true;
                thumbnail.raycastTarget = false;

                var label = button.GetComponentInChildren<Text>();
                label.color = new Color(0.36f, 0.2f, 0.14f, 1f);
                label.rectTransform.anchorMin = new Vector2(0f, 0f);
                label.rectTransform.anchorMax = new Vector2(1f, 0.34f);
                label.rectTransform.offsetMin = new Vector2(8f, 2f);
                label.rectTransform.offsetMax = new Vector2(-8f, -2f);
                labels[i] = label;
                buttons[i] = button;
                thumbnails[i] = thumbnail;
            }

            saveLoadView = rootObject.AddComponent<GalgameSaveLoadView>();
            saveLoadView.root = rootObject;
            saveLoadView.backgroundImage = background;
            saveLoadView.titleText = title;
            saveLoadView.hintText = hint;
            saveLoadView.closeButton = close;
            saveLoadView.slotButtons = buttons;
            saveLoadView.slotThumbnailImages = thumbnails;
            saveLoadView.slotTexts = labels;
            saveLoadView.backgroundResourcePath = "Galgame/UI/save_screen";
            saveLoadView.Bind(this);
        }

        private static Text CreateRuntimeText(string name, Transform parent, int fontSize, FontStyle style, TextAnchor anchor)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textObject.transform.SetParent(parent, false);
            var text = textObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = anchor;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateRuntimeButton(string name, Transform parent, string label, int fontSize)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var image = buttonObject.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.88f);

            var text = CreateRuntimeText("Label", buttonObject.transform, fontSize, FontStyle.Normal, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            text.text = label;
            text.color = new Color(0.08f, 0.08f, 0.1f, 1f);

            return buttonObject.GetComponent<Button>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
