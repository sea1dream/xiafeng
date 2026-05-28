using UnityEngine;

namespace GalgameFramework
{
    public sealed partial class GalgameController
    {
        private sealed class GalgameCommandExecutor
        {
            private const int MaxCommandLoopGuard = 10000;

            private readonly GalgameController controller;

            public GalgameCommandExecutor(GalgameController controller)
            {
                this.controller = controller;
            }

            public void RunUntilInput()
            {
                if (controller.script == null || controller.storyEnded)
                {
                    return;
                }

                var guard = 0;
                while (controller.currentIndex >= 0 && controller.currentIndex < controller.script.Count && guard++ < MaxCommandLoopGuard)
                {
                    var command = controller.script[controller.currentIndex];
                    switch (command.type)
                    {
                        case NovelCommandType.Label:
                            controller.currentIndex++;
                            break;

                        case NovelCommandType.Say:
                            controller.state.AddHistory(command.speaker, command.text, controller.config.maxHistoryLines);
                            controller.SetDialogueAdvanceEnabled(true);
                            var speakerActor = controller.ResolveSpeakerActor(command.speaker);
                            if (controller.dialogueView != null)
                            {
                                controller.dialogueView.ShowLine(command.speaker, command.text, controller.GetDialogueLettersPerSecond());
                                controller.dialogueView.SetSpeakerPortrait(
                                    controller.ResolveSpeakerPortrait(speakerActor),
                                    controller.ResolveSpeakerPortraitLayout(speakerActor));
                            }

                            if (controller.stageView != null)
                            {
                                controller.stageView.FocusCharacter(speakerActor);
                            }
                            return;

                        case NovelCommandType.Background:
                            controller.state.CurrentBackgroundKey = command.resourceKey;
                            if (controller.stageView != null)
                            {
                                controller.stageView.ShowBackground(command.resourceKey);
                            }
                            controller.currentIndex++;
                            break;

                        case NovelCommandType.Character:
                            controller.state.SetCharacter(command.actor, command.resourceKey, command.position);
                            if (controller.stageView != null)
                            {
                                controller.stageView.ShowCharacter(command.actor, command.resourceKey, command.position);
                            }
                            controller.currentIndex++;
                            break;

                        case NovelCommandType.HideCharacter:
                            controller.state.RemoveCharacter(command.actor);
                            if (controller.stageView != null)
                            {
                                controller.stageView.HideCharacter(command.actor);
                            }
                            controller.currentIndex++;
                            break;

                        case NovelCommandType.ClearCharacters:
                            controller.state.ClearCharacters();
                            controller.state.CurrentCgKey = string.Empty;
                            if (controller.stageView != null)
                            {
                                controller.stageView.ClearCharacters();
                                controller.stageView.HideCg();
                            }
                            controller.currentIndex++;
                            break;

                        case NovelCommandType.Cg:
                            controller.state.CurrentCgKey = command.resourceKey;
                            controller.state.UnlockCg(command.resourceKey);
                            if (controller.stageView != null)
                            {
                                controller.stageView.ShowCg(command.resourceKey);
                            }
                            controller.currentIndex++;
                            break;

                        case NovelCommandType.Bgm:
                            controller.state.CurrentBgmKey = command.resourceKey;
                            if (controller.audioService != null)
                            {
                                controller.audioService.PlayBgm(command.resourceKey);
                            }
                            controller.currentIndex++;
                            break;

                        case NovelCommandType.StopBgm:
                            controller.state.CurrentBgmKey = string.Empty;
                            if (controller.audioService != null)
                            {
                                controller.audioService.StopBgm();
                            }
                            controller.currentIndex++;
                            break;

                        case NovelCommandType.Sfx:
                            if (controller.audioService != null)
                            {
                                controller.audioService.PlaySfx(command.resourceKey);
                            }
                            controller.currentIndex++;
                            break;

                        case NovelCommandType.Choice:
                            if (controller.choiceView != null)
                            {
                                controller.waitingForChoice = true;
                                controller.SetDialogueAdvanceEnabled(false);
                                controller.SetModalInputBlockerActive(true, controller.choiceView.transform);
                                controller.choiceView.ShowChoices(command.choices, controller.state, controller.HandleChoiceSelected);
                            }
                            return;

                        case NovelCommandType.Hotspot:
                            controller.EnsureHotspotView();
                            if (controller.hotspotView != null)
                            {
                                controller.waitingForHotspot = true;
                                controller.SetDialogueAdvanceEnabled(false);
                                controller.HideDialogue();
                                controller.SetModalInputBlockerActive(true, controller.hotspotView.transform);
                                var hotspots = controller.ResolveHotspots(command.hotspots);
                                var buttonAlpha = controller.hotspotPresentationConfig != null
                                    ? controller.hotspotPresentationConfig.ResolveButtonAlpha()
                                    : 0.001f;
                                controller.hotspotView.ShowHotspots(hotspots, controller.state, controller.HandleHotspotSelected, buttonAlpha);
                            }
                            return;

                        case NovelCommandType.Jump:
                            controller.JumpTo(command.targetLabel);
                            break;

                        case NovelCommandType.SetVariable:
                            controller.state.SetVariable(command.variableName, command.variableValue);
                            controller.RefreshCollectionView();
                            controller.currentIndex++;
                            break;

                        case NovelCommandType.IfJump:
                            if (controller.state.VariableMatches(command.variableName, command.compareOperator, command.compareValue))
                            {
                                controller.JumpTo(command.targetLabel);
                            }
                            else
                            {
                                controller.currentIndex++;
                            }
                            break;

                        case NovelCommandType.Input:
                            if (controller.inputView != null)
                            {
                                controller.waitingForInput = true;
                                controller.SetDialogueAdvanceEnabled(false);
                                if (command.inlineInput)
                                {
                                    controller.HideDialogue();
                                }

                                controller.SetModalInputBlockerActive(true, controller.inputView.transform);
                                controller.inputView.ShowInput(command.text, controller.HandleInputSubmitted, command.inlineInput);
                            }
                            return;

                        case NovelCommandType.Objective:
                            if (controller.statusView != null)
                            {
                                controller.statusView.SetObjective(command.text);
                            }
                            controller.currentIndex++;
                            break;

                        case NovelCommandType.Progress:
                            if (controller.statusView != null)
                            {
                                controller.statusView.SetProgress(command.text);
                            }
                            controller.currentIndex++;
                            break;

                        case NovelCommandType.Wait:
                            controller.StartWait(command.duration);
                            return;

                        case NovelCommandType.LoadScene:
                            controller.LoadSceneFromCommand(command.resourceKey);
                            return;

                        case NovelCommandType.End:
                            controller.storyEnded = true;
                            if (controller.dialogueView != null)
                            {
                                controller.dialogueView.ShowLine(string.Empty, "完", 0f);
                                controller.dialogueView.SetSpeakerPortrait(null);
                            }
                            return;
                    }
                }

                if (guard >= MaxCommandLoopGuard)
                {
                    Debug.LogError("Galgame runner stopped because the script may contain an infinite command loop.");
                }
            }
        }
    }
}
