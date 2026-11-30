using UnityEngine;

namespace GalgameFramework
{
    public sealed partial class GalgameController
    {
        private sealed class GalgameCommandExecutor
        {
            private const int MaxCommandLoopGuard = 10000;

            private readonly GalgameController controller;
            private readonly GalgameStageCommandHandler stageCommands;
            private readonly GalgameModalCommandHandler modalCommands;
            private readonly GalgameFlowCommandHandler flowCommands;

            public GalgameCommandExecutor(GalgameController controller)
            {
                this.controller = controller;
                stageCommands = new GalgameStageCommandHandler(controller);
                modalCommands = new GalgameModalCommandHandler(controller);
                flowCommands = new GalgameFlowCommandHandler(controller);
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
                    if (ExecuteCommand(controller.script[controller.currentIndex]) == CommandExecutionResult.Pause)
                    {
                        return;
                    }
                }

                if (guard >= MaxCommandLoopGuard)
                {
                    Debug.LogError("Galgame runner stopped because the script may contain an infinite command loop.");
                }
            }

            private CommandExecutionResult ExecuteCommand(NovelCommand command)
            {
                switch (command.type)
                {
                    case NovelCommandType.Background:
                    case NovelCommandType.Character:
                    case NovelCommandType.HideCharacter:
                    case NovelCommandType.ClearCharacters:
                    case NovelCommandType.Cg:
                    case NovelCommandType.Bgm:
                    case NovelCommandType.StopBgm:
                    case NovelCommandType.Ambience:
                    case NovelCommandType.StopAmbience:
                    case NovelCommandType.Sfx:
                        return stageCommands.Execute(command);

                    case NovelCommandType.Say:
                    case NovelCommandType.OpeningAnimation:
                    case NovelCommandType.Choice:
                    case NovelCommandType.Hotspot:
                    case NovelCommandType.Input:
                    case NovelCommandType.Puzzle:
                        return modalCommands.Execute(command);

                    default:
                        return flowCommands.Execute(command);
                }
            }
        }
    }
}
