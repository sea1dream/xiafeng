using System.Collections;
using UnityEngine;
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
        public GalgameInputView inputView;
        public GalgameStatusView statusView;
        public GalgameStageView stageView;
        public GalgameQuickMenuView quickMenuView;

        [Header("Services")]
        public GalgameAudioService audioService;
        public GalgameSaveService saveService;

        private NovelScript script;
        private int currentIndex;
        private bool storyEnded;
        private bool waitingForChoice;
        private bool waitingForInput;
        private Coroutine waitCoroutine;
        private Image modalInputBlocker;
        private readonly GalgameRuntimeState state = new GalgameRuntimeState();

        public GalgameRuntimeState State => state;

        private void Awake()
        {
            EnsureReferences();
            if (dialogueView != null)
            {
                dialogueView.AdvanceRequested += HandleAdvanceRequested;
            }

            if (quickMenuView != null)
            {
                quickMenuView.Bind(this);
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
            waitingForInput = false;
            state.Clear();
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

            if (choiceView != null)
            {
                choiceView.Hide();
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
        }

        public void LoadFromSlot(int slot)
        {
            if (!saveService.TryLoad(slot, out var data))
            {
                return;
            }

            storyEnded = false;
            waitingForChoice = false;
            waitingForInput = false;
            scriptResourcePath = data.scriptResourcePath;
            scriptText = Resources.Load<TextAsset>(scriptResourcePath);
            script = LoadScript();
            state.LoadFromSave(data);
            currentIndex = Mathf.Clamp(data.commandIndex, 0, Mathf.Max(0, script.Count - 1));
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

            if (choiceView != null)
            {
                choiceView.Hide();
            }

            if (inputView != null)
            {
                inputView.Hide();
            }

            RunUntilInput();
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
                        if (dialogueView != null)
                        {
                            dialogueView.ShowLine(command.speaker, command.text, config.defaultLettersPerSecond);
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
                        if (audioService != null)
                        {
                            audioService.PlayBgm(command.resourceKey);
                        }
                        currentIndex++;
                        break;

                    case NovelCommandType.StopBgm:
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

                    case NovelCommandType.Jump:
                        JumpTo(command.targetLabel);
                        break;

                    case NovelCommandType.SetVariable:
                        state.SetVariable(command.variableName, command.variableValue);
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
                            SetModalInputBlockerActive(true, inputView.transform);
                            inputView.ShowInput(command.text, HandleInputSubmitted);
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

                    case NovelCommandType.End:
                        storyEnded = true;
                        if (dialogueView != null)
                        {
                            dialogueView.ShowLine(string.Empty, "完", 0f);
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
            if (storyEnded || waitingForChoice || waitingForInput)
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
                cgKey = state.CurrentCgKey
            };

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

            if (dialogueView == null)
            {
                dialogueView = FindObjectOfType<GalgameDialogueView>();
            }

            if (choiceView == null)
            {
                choiceView = FindObjectOfType<GalgameChoiceView>();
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
                stageView.Initialize(config);
            }
            else
            {
                Debug.LogError("GalgameController requires a GalgameStageView. Use Galgame/Create Starter Scene to generate one.");
            }

            if (audioService != null)
            {
                audioService.Initialize(config);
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
    }
}
