using UnityEngine;

namespace GalgameFramework
{
    public sealed partial class GalgameController
    {
        private enum CommandExecutionResult
        {
            Continue,
            Pause
        }

        private sealed class GalgameStageCommandHandler
        {
            private readonly GalgameController controller;

            public GalgameStageCommandHandler(GalgameController controller)
            {
                this.controller = controller;
            }

            public CommandExecutionResult Execute(NovelCommand command)
            {
                switch (command.type)
                {
                    case NovelCommandType.Background:
                        controller.state.CurrentBackgroundKey = command.resourceKey;
                        if (controller.stageView != null)
                        {
                            controller.stageView.ShowBackground(command.resourceKey);
                        }
                        controller.currentIndex++;
                        return CommandExecutionResult.Continue;

                    case NovelCommandType.Character:
                        controller.state.SetCharacter(command.actor, command.resourceKey, command.position);
                        if (controller.stageView != null)
                        {
                            controller.stageView.ShowCharacter(command.actor, command.resourceKey, command.position);
                        }
                        controller.currentIndex++;
                        return CommandExecutionResult.Continue;

                    case NovelCommandType.HideCharacter:
                        controller.state.RemoveCharacter(command.actor);
                        if (controller.stageView != null)
                        {
                            controller.stageView.HideCharacter(command.actor);
                        }
                        controller.currentIndex++;
                        return CommandExecutionResult.Continue;

                    case NovelCommandType.ClearCharacters:
                        controller.state.ClearCharacters();
                        controller.state.CurrentCgKey = string.Empty;
                        if (controller.stageView != null)
                        {
                            controller.stageView.ClearCharacters();
                            controller.stageView.HideCg();
                        }
                        controller.currentIndex++;
                        return CommandExecutionResult.Continue;

                    case NovelCommandType.Cg:
                        controller.state.CurrentCgKey = command.resourceKey;
                        controller.state.UnlockCg(command.resourceKey);
                        GalgameGalleryCatalog.RecordCg(command.resourceKey);
                        if (controller.stageView != null)
                        {
                            controller.stageView.ShowCg(command.resourceKey);
                        }
                        controller.currentIndex++;
                        return CommandExecutionResult.Continue;

                    case NovelCommandType.Bgm:
                        controller.state.CurrentBgmKey = command.resourceKey;
                        if (controller.audioService != null)
                        {
                            controller.audioService.PlayBgm(command.resourceKey);
                        }
                        controller.currentIndex++;
                        return CommandExecutionResult.Continue;

                    case NovelCommandType.StopBgm:
                        controller.state.CurrentBgmKey = string.Empty;
                        if (controller.audioService != null)
                        {
                            controller.audioService.StopBgm();
                        }
                        controller.currentIndex++;
                        return CommandExecutionResult.Continue;

                    case NovelCommandType.Ambience:
                        controller.state.CurrentAmbienceKey = command.resourceKey;
                        if (controller.audioService != null)
                        {
                            controller.audioService.PlayAmbience(command.resourceKey);
                        }
                        controller.currentIndex++;
                        return CommandExecutionResult.Continue;

                    case NovelCommandType.StopAmbience:
                        controller.state.CurrentAmbienceKey = string.Empty;
                        if (controller.audioService != null)
                        {
                            controller.audioService.StopAmbience();
                        }
                        controller.currentIndex++;
                        return CommandExecutionResult.Continue;

                    case NovelCommandType.Sfx:
                        if (controller.audioService != null)
                        {
                            controller.audioService.PlaySfx(command.resourceKey);
                        }
                        controller.currentIndex++;
                        return CommandExecutionResult.Continue;

                    default:
                        return SkipUnhandled(command);
                }
            }

            private CommandExecutionResult SkipUnhandled(NovelCommand command)
            {
                Debug.LogWarning($"Stage command handler received unsupported command: {command.type}");
                controller.currentIndex++;
                return CommandExecutionResult.Continue;
            }
        }

        private sealed class GalgameModalCommandHandler
        {
            private readonly GalgameController controller;

            public GalgameModalCommandHandler(GalgameController controller)
            {
                this.controller = controller;
            }

            public CommandExecutionResult Execute(NovelCommand command)
            {
                switch (command.type)
                {
                    case NovelCommandType.OpeningAnimation:
                        controller.StartOpeningAnimation(command.resourceKey);
                        return CommandExecutionResult.Pause;

                    case NovelCommandType.Say:
                        var history = controller.state.History;
                        var lastLine = history.Count > 0 ? history[history.Count - 1] : null;
                        if (!controller.restoringCurrentDialogue || lastLine == null
                            || lastLine.speaker != command.speaker || lastLine.text != command.text)
                        {
                            controller.state.AddHistory(command.speaker, command.text, controller.config.maxHistoryLines);
                        }
                        controller.restoringCurrentDialogue = false;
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
                        return CommandExecutionResult.Pause;

                    case NovelCommandType.Choice:
                        if (controller.choiceView != null)
                        {
                            controller.waitingForChoice = true;
                            controller.SetDialogueAdvanceEnabled(false);
                            controller.SetModalInputBlockerActive(true, controller.choiceView.transform);
                            controller.choiceView.ShowChoices(command.choices, controller.state, controller.HandleChoiceSelected);
                        }
                        return CommandExecutionResult.Pause;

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
                        return CommandExecutionResult.Pause;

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
                            var expectedLength = string.IsNullOrWhiteSpace(command.compareValue) ? 0 : command.compareValue.Trim().Length;
                            controller.inputView.ShowInput(command.text, controller.HandleInputSubmitted, command.inlineInput, expectedLength);
                        }
                        return CommandExecutionResult.Pause;

                    case NovelCommandType.Puzzle:
                        controller.StartPuzzle(command);
                        return CommandExecutionResult.Pause;

                    default:
                        return SkipUnhandled(command);
                }
            }

            private CommandExecutionResult SkipUnhandled(NovelCommand command)
            {
                Debug.LogWarning($"Modal command handler received unsupported command: {command.type}");
                controller.currentIndex++;
                return CommandExecutionResult.Continue;
            }
        }

        private sealed class GalgameFlowCommandHandler
        {
            private readonly GalgameController controller;

            public GalgameFlowCommandHandler(GalgameController controller)
            {
                this.controller = controller;
            }

            public CommandExecutionResult Execute(NovelCommand command)
            {
                switch (command.type)
                {
                    case NovelCommandType.Label:
                        controller.currentIndex++;
                        return CommandExecutionResult.Continue;

                    case NovelCommandType.Jump:
                        controller.JumpTo(command.targetLabel);
                        return CommandExecutionResult.Continue;

                    case NovelCommandType.SetVariable:
                        controller.state.SetVariable(command.variableName, command.variableValue);
                        if (string.Equals(command.variableValue, "true", System.StringComparison.OrdinalIgnoreCase))
                        {
                            GalgameGalleryCatalog.RecordEnding(command.variableName);
                        }
                        controller.RefreshCollectionView();
                        controller.currentIndex++;
                        return CommandExecutionResult.Continue;

                    case NovelCommandType.IfJump:
                        if (controller.state.VariableMatches(command.variableName, command.compareOperator, command.compareValue))
                        {
                            controller.JumpTo(command.targetLabel);
                        }
                        else
                        {
                            controller.currentIndex++;
                        }
                        return CommandExecutionResult.Continue;

                    case NovelCommandType.Objective:
                        if (controller.statusView != null)
                        {
                            controller.statusView.SetObjective(command.text);
                        }
                        controller.currentIndex++;
                        return CommandExecutionResult.Continue;

                    case NovelCommandType.Progress:
                        if (controller.statusView != null)
                        {
                            controller.statusView.SetProgress(command.text);
                        }
                        controller.currentIndex++;
                        return CommandExecutionResult.Continue;

                    case NovelCommandType.Wait:
                        controller.StartWait(command.duration);
                        return CommandExecutionResult.Pause;

                    case NovelCommandType.EndingCard:
                        controller.ShowEndingCard(command.text, command.duration, command.resourceKey);
                        return CommandExecutionResult.Pause;

                    case NovelCommandType.LoadScene:
                        controller.LoadSceneFromCommand(command.resourceKey);
                        return CommandExecutionResult.Pause;

                    case NovelCommandType.End:
                        controller.storyEnded = true;
                        if (controller.dialogueView != null)
                        {
                            controller.dialogueView.ShowLine(string.Empty, "完", 0f);
                            controller.dialogueView.SetSpeakerPortrait(null);
                        }
                        return CommandExecutionResult.Pause;

                    default:
                        Debug.LogWarning($"Unhandled galgame command: {command.type}");
                        controller.currentIndex++;
                        return CommandExecutionResult.Continue;
                }
            }
        }
    }
}
