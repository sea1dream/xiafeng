using System.Collections.Generic;
using GalgameFramework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GalgameFramework.Editor
{
    public static class GalgameProjectBuilder
    {
        private const string ConfigPath = "Assets/Resources/Galgame/Config/DefaultGalgameConfig.asset";
        private const string StarterScenePath = "Assets/Scenes/GalgameStarter.unity";
        private const string XiafengScenePath = "Assets/Scenes/XiafengMemory.unity";
        private const string XiafengDirectorScenePath = "Assets/Scenes/XiafengDirectorCut.unity";
        private const string PrefabFolderPath = "Assets/Prefabs";
        private const string PrefabVersionFolderPath = "Assets/Prefabs/1.0";
        private const string SaveLoadPrefabPath = "Assets/Prefabs/1.0/SaveLoadPanel.prefab";
        private const string SaveScreenAssetPath = "Assets/Resources/Galgame/UI/save_screen.jpg";
        private const string DialogueFrameAssetPath = "Assets/Resources/Galgame/UI/dialogue_frame.png";
        private const string ChoiceButtonAssetPath = "Assets/Resources/Galgame/UI/choice_button.png";
        private const string ChoiceFrameAssetPath = "Assets/Resources/Galgame/UI/choice_frame.png";
        private const string NamePlateAssetPath = "Assets/Resources/Galgame/UI/name_plate.png";
        private const string DemoScriptPath = "Assets/Resources/Galgame/Scripts/demo.txt";
        private const string XiafengScriptPath = "Assets/Resources/Galgame/Scripts/xiafeng_full.txt";
        private const string XiafengDirectorScriptPath = "Assets/Resources/Galgame/Scripts/xiafeng_director_cut.txt";

        [MenuItem("Galgame/Create Starter Scene")]
        public static void CreateStarterScene()
        {
            CreateGalgameScene(StarterScenePath, "Galgame/Scripts/demo", DemoScriptPath);
        }

        [MenuItem("Galgame/Create Xiafeng Full Scene")]
        public static void CreateXiafengFullScene()
        {
            CreateGalgameScene(XiafengScenePath, "Galgame/Scripts/xiafeng_full", XiafengScriptPath);
        }

        [MenuItem("Galgame/Create Xiafeng Director Cut Scene")]
        public static void CreateXiafengDirectorCutScene()
        {
            CreateGalgameScene(XiafengDirectorScenePath, "Galgame/Scripts/xiafeng_director_cut", XiafengDirectorScriptPath);
        }

        private static void CreateGalgameScene(string scenePath, string scriptResourcePath, string scriptAssetPath)
        {
            EnsureFolders();
            PreserveCurrentSaveLoadPanelPrefab(scenePath);
            AssetDatabase.ImportAsset("Assets/Resources/Galgame", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            var config = EnsureConfigAsset();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateEventSystem();
            CreateMainCamera();
            var canvas = CreateCanvas();
            var stageView = CreateStage(canvas.transform);
            var statusView = CreateStatus(canvas.transform);
            var dialogueView = CreateDialogue(canvas.transform, config);
            var choiceView = CreateChoices(canvas.transform, config);
            var hotspotView = CreateHotspots(canvas.transform);
            var inputView = CreateInput(canvas.transform, config);
            CreateModalInputBlocker(canvas.transform);
            var quickMenu = CreateQuickMenu(canvas.transform);
            var saveLoadView = CreateSaveLoad(canvas.transform);
            stageView.fadeOverlayImage = CreateFadeOverlay(canvas.transform);

            var controllerObject = new GameObject("GalgameController");
            var controller = controllerObject.AddComponent<GalgameController>();
            controller.config = config;
            controller.scriptResourcePath = scriptResourcePath;
            controller.scriptText = AssetDatabase.LoadAssetAtPath<TextAsset>(scriptAssetPath);
            controller.stageView = stageView;
            controller.statusView = statusView;
            controller.dialogueView = dialogueView;
            controller.choiceView = choiceView;
            controller.hotspotView = hotspotView;
            controller.inputView = inputView;
            controller.quickMenuView = quickMenu;
            controller.saveLoadView = saveLoadView;
            controller.audioService = controllerObject.AddComponent<GalgameAudioService>();
            controller.saveService = controllerObject.AddComponent<GalgameSaveService>();
            quickMenu.Bind(controller);

            EditorSceneManager.SaveScene(scene, scenePath);
            AddSceneToBuildSettings(scenePath);
            EditorSceneManager.OpenScene(scenePath);
            Selection.activeObject = controllerObject;
            Debug.Log($"Created galgame scene: {scenePath}");
        }

        [MenuItem("Galgame/Create Default Config")]
        public static void CreateDefaultConfig()
        {
            EnsureConfigAsset();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GalgameConfig>(ConfigPath);
        }

        private static GalgameConfig EnsureConfigAsset()
        {
            EnsureFolders();
            var config = AssetDatabase.LoadAssetAtPath<GalgameConfig>(ConfigPath);
            if (config != null)
            {
                return config;
            }

            config = ScriptableObject.CreateInstance<GalgameConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/Galgame");
            EnsureFolder("Assets/Resources/Galgame/Config");
            EnsureFolder("Assets/Resources/Galgame/Scripts");
            EnsureFolder("Assets/Resources/Galgame/UI");
            EnsureFolder("Assets/Resources/Galgame/Fonts");
            EnsureFolder(PrefabFolderPath);
            EnsureFolder(PrefabVersionFolderPath);
            EnsureFolder("Assets/Scenes");
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                var parent = System.IO.Path.GetDirectoryName(path)?.Replace("\\", "/");
                var name = System.IO.Path.GetFileName(path);
                if (!string.IsNullOrWhiteSpace(parent))
                {
                    EnsureFolder(parent);
                    AssetDatabase.CreateFolder(parent, name);
                }
            }
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (var scene in scenes)
            {
                if (scene.path == scenePath)
                {
                    return;
                }
            }

            var newScenes = new EditorBuildSettingsScene[scenes.Length + 1];
            scenes.CopyTo(newScenes, 0);
            newScenes[newScenes.Length - 1] = new EditorBuildSettingsScene(scenePath, true);
            EditorBuildSettings.scenes = newScenes;
        }

        private static void CreateEventSystem()
        {
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        private static void CreateMainCamera()
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.orthographic = true;

            cameraObject.AddComponent<AudioListener>();
        }

        private static Canvas CreateCanvas()
        {
            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static GalgameStageView CreateStage(Transform parent)
        {
            var stageRoot = CreateRect("Stage", parent);
            Stretch(stageRoot);
            var stageView = stageRoot.gameObject.AddComponent<GalgameStageView>();
            stageView.centeredCharacterSize = new Vector2(728f, 1260f);
            stageView.centeredCharacterYOffset = -260f;

            var background = CreateRect("Background", stageRoot);
            Stretch(background);
            var backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.color = new Color(0.08f, 0.08f, 0.1f, 1f);
            backgroundImage.raycastTarget = false;
            stageView.backgroundImage = backgroundImage;

            var characterLayer = CreateRect("CharacterLayer", stageRoot);
            Stretch(characterLayer);
            stageView.characterLayer = characterLayer;

            var cg = CreateRect("CG", stageRoot);
            Stretch(cg);
            var cgImage = cg.gameObject.AddComponent<Image>();
            cgImage.color = Color.clear;
            cgImage.preserveAspect = true;
            cgImage.raycastTarget = false;
            cg.gameObject.SetActive(false);
            stageView.cgImage = cgImage;

            return stageView;
        }

        private static Image CreateModalInputBlocker(Transform parent)
        {
            var rect = CreateRect("ModalInputBlocker", parent);
            Stretch(rect);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = false;
            rect.gameObject.SetActive(false);
            return image;
        }

        private static Image CreateFadeOverlay(Transform parent)
        {
            var rect = CreateRect("SceneFade", parent);
            Stretch(rect);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = true;
            rect.gameObject.SetActive(false);
            return image;
        }

        private static GalgameStatusView CreateStatus(Transform parent)
        {
            var root = CreateRect("StatusPanel", parent);
            root.anchorMin = new Vector2(0f, 1f);
            root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = new Vector2(24f, -24f);
            root.sizeDelta = new Vector2(760f, 96f);

            var image = root.gameObject.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.42f);
            image.raycastTarget = false;

            var objective = CreateText("Objective", root, 24, FontStyle.Bold, TextAnchor.MiddleLeft, GalgameFontRole.Bold);
            objective.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            objective.rectTransform.anchorMax = new Vector2(1f, 1f);
            objective.rectTransform.offsetMin = new Vector2(24f, 0f);
            objective.rectTransform.offsetMax = new Vector2(-24f, -8f);
            objective.text = string.Empty;

            var progress = CreateText("Progress", root, 22, FontStyle.Normal, TextAnchor.MiddleLeft);
            progress.rectTransform.anchorMin = new Vector2(0f, 0f);
            progress.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            progress.rectTransform.offsetMin = new Vector2(24f, 8f);
            progress.rectTransform.offsetMax = new Vector2(-24f, 0f);
            progress.text = string.Empty;

            var view = root.gameObject.AddComponent<GalgameStatusView>();
            view.objectiveText = objective;
            view.progressText = progress;
            return view;
        }

        private static GalgameDialogueView CreateDialogue(Transform parent, GalgameConfig config)
        {
            var panel = CreateRect("DialoguePanel", parent);
            panel.anchorMin = new Vector2(0f, 0f);
            panel.anchorMax = new Vector2(1f, 0f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.sizeDelta = new Vector2(-240f, 300f);
            panel.anchoredPosition = Vector2.zero;

            var panelImage = panel.gameObject.AddComponent<Image>();
            var dialogueFrame = AssetDatabase.LoadAssetAtPath<Sprite>(DialogueFrameAssetPath);
            if (dialogueFrame != null)
            {
                panelImage.sprite = dialogueFrame;
                panelImage.color = Color.white;
            }
            else
            {
                panelImage.color = config.dialoguePanelColor;
            }

            var button = panel.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            var namePlate = CreateRect("SpeakerNamePlate", panel);
            namePlate.anchorMin = new Vector2(0f, 1f);
            namePlate.anchorMax = new Vector2(0f, 1f);
            namePlate.pivot = new Vector2(0f, 0f);
            namePlate.anchoredPosition = new Vector2(340f, -32f);
            namePlate.sizeDelta = new Vector2(190f, 54f);

            var namePlateImage = namePlate.gameObject.AddComponent<Image>();
            var namePlateSprite = AssetDatabase.LoadAssetAtPath<Sprite>(NamePlateAssetPath);
            if (namePlateSprite != null)
            {
                namePlateImage.sprite = namePlateSprite;
                namePlateImage.color = Color.white;
            }
            else
            {
                namePlateImage.color = new Color(0.16f, 0.16f, 0.16f, 0.72f);
            }

            namePlateImage.raycastTarget = false;

            var speaker = CreateText("Speaker", namePlate, 28, FontStyle.Bold, TextAnchor.MiddleCenter, GalgameFontRole.Heavy);
            Stretch(speaker.rectTransform);
            speaker.rectTransform.offsetMin = new Vector2(16f, 4f);
            speaker.rectTransform.offsetMax = new Vector2(-16f, -4f);
            speaker.raycastTarget = false;
            namePlate.gameObject.SetActive(false);

            var portrait = CreateRect("SpeakerPortrait", panel);
            portrait.anchorMin = new Vector2(0f, 0f);
            portrait.anchorMax = new Vector2(0f, 0f);
            portrait.pivot = new Vector2(0f, 0f);
            portrait.anchoredPosition = new Vector2(60f, 6f);
            portrait.sizeDelta = new Vector2(330f, 300f);
            portrait.gameObject.AddComponent<RectMask2D>();

            var portraitImageRect = CreateRect("PortraitImage", portrait);
            portraitImageRect.anchorMin = new Vector2(0.5f, 1f);
            portraitImageRect.anchorMax = new Vector2(0.5f, 1f);
            portraitImageRect.pivot = new Vector2(0.5f, 1f);
            portraitImageRect.anchoredPosition = new Vector2(0f, 16f);
            portraitImageRect.sizeDelta = new Vector2(500f, 790f);

            var portraitImage = portraitImageRect.gameObject.AddComponent<Image>();
            portraitImage.color = Color.clear;
            portraitImage.preserveAspect = true;
            portraitImage.raycastTarget = false;
            portrait.gameObject.SetActive(false);

            var body = CreateText("Body", panel, 34, FontStyle.Normal, TextAnchor.UpperLeft);
            body.rectTransform.anchorMin = new Vector2(0f, 0f);
            body.rectTransform.anchorMax = new Vector2(1f, 1f);
            body.rectTransform.offsetMin = new Vector2(220f, 88f);
            body.rectTransform.offsetMax = new Vector2(-120f, -112f);

            var actions = CreateRect("DialogueActions", panel);
            actions.anchorMin = new Vector2(0f, 0f);
            actions.anchorMax = new Vector2(1f, 0f);
            actions.pivot = new Vector2(0.5f, 0f);
            actions.anchoredPosition = new Vector2(0f, 20f);
            actions.sizeDelta = new Vector2(0f, 46f);

            var layout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(260, 90, 0, 0);
            layout.spacing = 110f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            var speed = CreateDialogueActionButton("SpeedButton", actions, "【倍速】");
            var save = CreateDialogueActionButton("SaveButton", actions, "【存档】");
            var load = CreateDialogueActionButton("LoadButton", actions, "【读取】");
            var skip = CreateDialogueActionButton("SkipButton", actions, "【跳过】");

            var view = panel.gameObject.AddComponent<GalgameDialogueView>();
            view.speakerText = speaker;
            view.speakerNamePlateImage = namePlateImage;
            view.bodyText = body;
            view.speakerPortraitRoot = portrait;
            view.speakerPortraitImage = portraitImage;
            view.advanceButton = button;
            view.actionButtonRoot = actions;
            view.speedButton = speed.button;
            view.saveButton = save.button;
            view.loadButton = load.button;
            view.skipButton = skip.button;
            view.speedButtonText = speed.label;
            view.saveButtonText = save.label;
            view.loadButtonText = load.label;
            view.skipButtonText = skip.label;
            return view;
        }

        private static GalgameChoiceView CreateChoices(Transform parent, GalgameConfig config)
        {
            var root = CreateRect("Choices", parent);
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(556f, 360f);

            var frameImage = root.gameObject.AddComponent<Image>();
            var choiceFrameSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ChoiceFrameAssetPath);
            if (choiceFrameSprite != null)
            {
                frameImage.sprite = choiceFrameSprite;
                frameImage.type = Image.Type.Simple;
                frameImage.preserveAspect = false;
                frameImage.color = Color.white;
            }
            else
            {
                frameImage.color = Color.clear;
            }
            frameImage.raycastTarget = false;

            var layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var prefab = CreateButton("ChoiceButtonPrefab", root, "Choice", 30);
            var prefabImage = prefab.GetComponent<Image>();
            var choiceButtonSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ChoiceButtonAssetPath);
            if (choiceButtonSprite != null)
            {
                prefabImage.sprite = choiceButtonSprite;
                prefabImage.color = Color.white;
            }
            else
            {
                prefabImage.color = config.choiceButtonColor;
            }

            var layoutElement = prefab.gameObject.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = 556f;
            layoutElement.preferredHeight = 64f;
            prefab.gameObject.SetActive(false);

            var view = root.gameObject.AddComponent<GalgameChoiceView>();
            view.buttonRoot = root;
            view.choiceButtonPrefab = prefab;
            root.gameObject.SetActive(false);
            return view;
        }

        private static GalgameHotspotView CreateHotspots(Transform parent)
        {
            var root = CreateRect("Hotspots", parent);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            var view = root.gameObject.AddComponent<GalgameHotspotView>();
            view.hotspotRoot = root;
            root.gameObject.SetActive(false);
            return view;
        }

        private static GalgameInputView CreateInput(Transform parent, GalgameConfig config)
        {
            var root = CreateRect("PasswordInput", parent);
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(720f, 300f);

            var image = root.gameObject.AddComponent<Image>();
            image.color = config.dialoguePanelColor;

            var layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(36, 36, 30, 30);
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var prompt = CreateText("Prompt", root, 30, FontStyle.Bold, TextAnchor.MiddleCenter, GalgameFontRole.Heavy);
            prompt.color = Color.white;
            prompt.gameObject.AddComponent<LayoutElement>().preferredHeight = 70f;

            var inputField = CreateInputField(root);
            var submit = CreateButton("Submit", root, "确认", 26);
            submit.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;

            var view = root.gameObject.AddComponent<GalgameInputView>();
            view.promptText = prompt;
            view.inputField = inputField;
            view.submitButton = submit;
            root.gameObject.SetActive(false);
            return view;
        }

        private static GalgameQuickMenuView CreateQuickMenu(Transform parent)
        {
            var root = CreateRect("QuickMenu", parent);
            root.anchorMin = new Vector2(1f, 1f);
            root.anchorMax = new Vector2(1f, 1f);
            root.pivot = new Vector2(1f, 1f);
            root.anchoredPosition = new Vector2(-24f, -24f);
            root.sizeDelta = new Vector2(360f, 54f);

            var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            var save = CreateButton("QuickSave", root, "存档", 22);
            var load = CreateButton("QuickLoad", root, "读档", 22);
            var restart = CreateButton("Restart", root, "重开", 22);

            var view = root.gameObject.AddComponent<GalgameQuickMenuView>();
            view.quickSaveButton = save;
            view.quickLoadButton = load;
            view.restartButton = restart;
            return view;
        }

        private static GalgameSaveLoadView CreateSaveLoad(Transform parent)
        {
            var prefabView = CreateSaveLoadFromPrefab(parent);
            if (prefabView != null)
            {
                return prefabView;
            }

            var root = CreateRect("SaveLoadPanel", parent);
            Stretch(root);

            var background = root.gameObject.AddComponent<Image>();
            background.color = Color.white;
            background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SaveScreenAssetPath);
            background.raycastTarget = true;

            var title = CreateText("Title", root, 46, FontStyle.Bold, TextAnchor.MiddleCenter, GalgameFontRole.Heavy);
            title.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -66f);
            title.rectTransform.sizeDelta = new Vector2(520f, 72f);
            title.color = new Color(0.52f, 0.28f, 0.18f, 1f);

            var hint = CreateText("Hint", root, 24, FontStyle.Normal, TextAnchor.MiddleCenter);
            hint.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            hint.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            hint.rectTransform.pivot = new Vector2(0.5f, 1f);
            hint.rectTransform.anchoredPosition = new Vector2(0f, -126f);
            hint.rectTransform.sizeDelta = new Vector2(760f, 48f);
            hint.color = new Color(0.42f, 0.24f, 0.17f, 0.9f);

            var close = CreateButton("Close", root, "关闭", 22);
            var closeRect = close.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-60f, -58f);
            closeRect.sizeDelta = new Vector2(140f, 52f);
            close.GetComponent<Image>().color = new Color(1f, 0.96f, 0.88f, 0.88f);

            var slotLayout = CreateRect("SaveSlotLayout", root);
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
                var button = CreateButton($"SaveSlot{i + 1}", slotLayout, string.Empty, 22);
                var rect = button.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = positions[i];
                rect.sizeDelta = sizes[i];
                rect.localEulerAngles = new Vector3(0f, 0f, 5f);

                var image = button.GetComponent<Image>();
                image.color = new Color(1f, 0.92f, 0.78f, 0.08f);

                var thumbnailRect = CreateRect("Thumbnail", rect);
                thumbnailRect.anchorMin = new Vector2(0f, 0.34f);
                thumbnailRect.anchorMax = new Vector2(1f, 1f);
                thumbnailRect.offsetMin = new Vector2(10f, 6f);
                thumbnailRect.offsetMax = new Vector2(-10f, -8f);

                var thumbnail = thumbnailRect.gameObject.AddComponent<Image>();
                thumbnail.color = new Color(1f, 0.96f, 0.86f, 0.16f);
                thumbnail.preserveAspect = true;
                thumbnail.raycastTarget = false;

                var label = button.GetComponentInChildren<Text>();
                label.fontSize = 16;
                label.alignment = TextAnchor.MiddleCenter;
                label.color = new Color(0.36f, 0.2f, 0.14f, 1f);
                label.text = $"存档 {i + 1}\n空存档";
                label.rectTransform.anchorMin = new Vector2(0f, 0f);
                label.rectTransform.anchorMax = new Vector2(1f, 0.34f);
                label.rectTransform.offsetMin = new Vector2(8f, 2f);
                label.rectTransform.offsetMax = new Vector2(-8f, -2f);

                buttons[i] = button;
                thumbnails[i] = thumbnail;
                labels[i] = label;
            }

            var view = root.gameObject.AddComponent<GalgameSaveLoadView>();
            view.root = root.gameObject;
            view.backgroundImage = background;
            view.titleText = title;
            view.hintText = hint;
            view.closeButton = close;
            view.slotButtons = buttons;
            view.slotThumbnailImages = thumbnails;
            view.slotTexts = labels;
            view.backgroundResourcePath = "Galgame/UI/save_screen";
            root.gameObject.SetActive(false);
            return view;
        }

        private static void PreserveCurrentSaveLoadPanelPrefab(string scenePath)
        {
            var activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || activeScene.path != scenePath)
            {
                return;
            }

            var saveLoadPanel = FindSaveLoadPanelInScene(activeScene);
            if (saveLoadPanel == null)
            {
                return;
            }

            GameObject prefabSource = null;
            try
            {
                prefabSource = Object.Instantiate(saveLoadPanel);
                prefabSource.name = "SaveLoadPanel";
                PrepareSaveLoadView(prefabSource);

                var prefab = PrefabUtility.SaveAsPrefabAsset(prefabSource, SaveLoadPrefabPath, out var success);
                if (!success || prefab == null)
                {
                    Debug.LogWarning($"Could not preserve SaveLoadPanel prefab at {SaveLoadPrefabPath}.");
                    return;
                }

                AssetDatabase.SaveAssets();
                Debug.Log($"Preserved current SaveLoadPanel layout: {SaveLoadPrefabPath}");
            }
            finally
            {
                if (prefabSource != null)
                {
                    Object.DestroyImmediate(prefabSource);
                }
            }
        }

        private static GalgameSaveLoadView CreateSaveLoadFromPrefab(Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SaveLoadPrefabPath);
            if (prefab == null)
            {
                return null;
            }

            var instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (instance == null)
            {
                Debug.LogWarning($"Could not instantiate SaveLoadPanel prefab: {SaveLoadPrefabPath}");
                return null;
            }

            instance.name = "SaveLoadPanel";
            var view = PrepareSaveLoadView(instance);
            instance.SetActive(false);
            Debug.Log($"Using preserved SaveLoadPanel prefab: {SaveLoadPrefabPath}");
            return view;
        }

        private static GalgameSaveLoadView PrepareSaveLoadView(GameObject root)
        {
            var view = root.GetComponent<GalgameSaveLoadView>();
            if (view == null)
            {
                view = root.AddComponent<GalgameSaveLoadView>();
            }

            view.root = root;
            if (view.backgroundImage == null)
            {
                view.backgroundImage = root.GetComponent<Image>();
            }

            if (view.titleText == null)
            {
                view.titleText = FindChildComponent<Text>(root.transform, "Title");
            }

            if (view.hintText == null)
            {
                view.hintText = FindChildComponent<Text>(root.transform, "Hint");
            }

            if (view.closeButton == null)
            {
                view.closeButton = FindChildComponent<Button>(root.transform, "Close");
            }

            var buttons = FindSaveSlotButtons(root);
            if (buttons.Length > 0)
            {
                view.slotButtons = buttons;
                view.slotThumbnailImages = FindSaveSlotThumbnails(buttons);
                view.slotTexts = FindSaveSlotTexts(buttons);
            }

            if (string.IsNullOrWhiteSpace(view.backgroundResourcePath))
            {
                view.backgroundResourcePath = "Galgame/UI/save_screen";
            }

            return view;
        }

        private static GameObject FindSaveLoadPanelInScene(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                var view = root.GetComponentInChildren<GalgameSaveLoadView>(true);
                if (view != null)
                {
                    return view.gameObject;
                }
            }

            foreach (var root in roots)
            {
                var panel = FindChildTransform(root.transform, "SaveLoadPanel");
                if (panel != null)
                {
                    return panel.gameObject;
                }
            }

            return null;
        }

        private static T FindChildComponent<T>(Transform root, string childName) where T : Component
        {
            var child = FindChildTransform(root, childName);
            return child != null ? child.GetComponent<T>() : null;
        }

        private static Transform FindChildTransform(Transform root, string childName)
        {
            var transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (var child in transforms)
            {
                if (child.name == childName)
                {
                    return child;
                }
            }

            return null;
        }

        private static Button[] FindSaveSlotButtons(GameObject root)
        {
            var slots = new List<Button>();
            var buttons = root.GetComponentsInChildren<Button>(true);
            foreach (var button in buttons)
            {
                if (button != null && button.name.StartsWith("SaveSlot"))
                {
                    slots.Add(button);
                }
            }

            slots.Sort((left, right) => GetTrailingNumber(left.name).CompareTo(GetTrailingNumber(right.name)));
            return slots.ToArray();
        }

        private static Image[] FindSaveSlotThumbnails(Button[] buttons)
        {
            var thumbnails = new Image[buttons.Length];
            for (var i = 0; i < buttons.Length; i++)
            {
                var thumbnail = buttons[i].transform.Find("Thumbnail");
                if (thumbnail != null)
                {
                    thumbnails[i] = thumbnail.GetComponent<Image>();
                }
            }

            return thumbnails;
        }

        private static Text[] FindSaveSlotTexts(Button[] buttons)
        {
            var labels = new Text[buttons.Length];
            for (var i = 0; i < buttons.Length; i++)
            {
                labels[i] = buttons[i].GetComponentInChildren<Text>(true);
            }

            return labels;
        }

        private static int GetTrailingNumber(string value)
        {
            var result = 0;
            var multiplier = 1;
            for (var i = value.Length - 1; i >= 0; i--)
            {
                var digit = value[i] - '0';
                if (digit < 0 || digit > 9)
                {
                    break;
                }

                result += digit * multiplier;
                multiplier *= 10;
            }

            return result;
        }

        private static Button CreateButton(string name, Transform parent, string label, int fontSize)
        {
            var rect = CreateRect(name, parent);
            rect.sizeDelta = new Vector2(240f, 72f);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.88f);
            var button = rect.gameObject.AddComponent<Button>();

            var text = CreateText("Label", rect, fontSize, FontStyle.Normal, TextAnchor.MiddleCenter, GalgameFontRole.Bold);
            Stretch(text.rectTransform);
            text.text = label;
            text.color = new Color(0.08f, 0.08f, 0.1f, 1f);
            return button;
        }

        private static (Button button, Text label) CreateDialogueActionButton(string name, Transform parent, string label)
        {
            var rect = CreateRect(name, parent);
            rect.sizeDelta = new Vector2(160f, 42f);

            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.01f);

            var button = rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;

            var text = CreateText("Label", rect, 24, FontStyle.Bold, TextAnchor.MiddleCenter, GalgameFontRole.Bold);
            Stretch(text.rectTransform);
            text.text = label;
            text.color = Color.white;
            text.raycastTarget = false;
            return (button, text);
        }

        private static InputField CreateInputField(Transform parent)
        {
            var rect = CreateRect("InputField", parent);
            rect.sizeDelta = new Vector2(560f, 70f);

            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.92f);

            var input = rect.gameObject.AddComponent<InputField>();
            input.characterLimit = 12;
            input.contentType = InputField.ContentType.Standard;
            input.lineType = InputField.LineType.SingleLine;

            var text = CreateText("Text", rect, 30, FontStyle.Normal, TextAnchor.MiddleCenter);
            text.color = new Color(0.08f, 0.08f, 0.1f, 1f);
            text.supportRichText = false;
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(24f, 6f);
            text.rectTransform.offsetMax = new Vector2(-24f, -6f);

            var placeholder = CreateText("Placeholder", rect, 24, FontStyle.Italic, TextAnchor.MiddleCenter);
            placeholder.text = "输入密码";
            placeholder.color = new Color(0.2f, 0.2f, 0.2f, 0.55f);
            Stretch(placeholder.rectTransform);
            placeholder.rectTransform.offsetMin = new Vector2(24f, 6f);
            placeholder.rectTransform.offsetMax = new Vector2(-24f, -6f);

            input.textComponent = text;
            input.placeholder = placeholder;

            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 70f;
            return input;
        }

        private static Text CreateText(
            string name,
            Transform parent,
            int fontSize,
            FontStyle style,
            TextAnchor anchor,
            GalgameFontRole fontRole = GalgameFontRole.Regular)
        {
            var rect = CreateRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = LoadFontForRole(fontRole);
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Normal;
            text.alignment = anchor;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.lineSpacing = 1.2f;
            text.raycastTarget = false;
            return text;
        }

        private static Font LoadFontForRole(GalgameFontRole role)
        {
            var path = "Assets/Resources/Galgame/Fonts/dialogue_regular.otf";
            if (role == GalgameFontRole.Bold)
            {
                path = "Assets/Resources/Galgame/Fonts/dialogue_bold.otf";
            }
            else if (role == GalgameFontRole.Heavy)
            {
                path = "Assets/Resources/Galgame/Fonts/dialogue_heavy.otf";
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(path);
            return font != null ? font : GalgameFontUtility.GetFont(role);
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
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
