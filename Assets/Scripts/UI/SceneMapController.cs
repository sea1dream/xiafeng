using System.Collections.Generic;
using GalgameFramework;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class SceneMapController : MonoBehaviour
    {
        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;

        private const string CluesPopupPath = "Galgame/UI/Decryption/clues_popup";
        private const string CollectionPopupPath = "Galgame/UI/Decryption/collection_popup";
        private const string MemoryPopupPath = "Galgame/UI/Decryption/memory_popup";
        private const string PhonePopupPath = "Galgame/UI/Decryption/phone_popup";
        private const string Rabbit1IconPath = "Galgame/UI/Decryption/collection_rabbit1";
        private const string Rabbit2IconPath = "Galgame/UI/Decryption/collection_rabbit2";
        private const string KeyChainIconPath = "Galgame/UI/Decryption/collection_keychain";
        private const string Rabbit1DetailPopupPath = "Galgame/UI/Decryption/detail_rabbit1_popup";
        private const string Rabbit2DetailPopupPath = "Galgame/UI/Decryption/detail_rabbit2_popup";
        private const string KeyChainDetailPopupPath = "Galgame/UI/Decryption/detail_keychain_popup";

        private static readonly Rect CluesContentRect = NormalizedRect(392f, 80f, 1492f, 906f);
        private static readonly Rect CollectionContentRect = NormalizedRect(575f, 176f, 1379f, 878f);
        private static readonly Rect CollectionPlusRect = NormalizedRect(658f, 660f, 772f, 779f);
        private static readonly Rect CollectibleDetailContentRect = NormalizedRect(575f, 160f, 1405f, 845f);
        private static readonly Rect MemoryContentRect = NormalizedRect(291f, 60f, 1629f, 1020f);
        private static readonly Rect PhoneContentRect = NormalizedRect(612f, 79f, 1210f, 1008f);

        private static readonly Rect[] CollectionSlotRects =
        {
            NormalizedRect(658f, 300f, 773f, 421f),
            NormalizedRect(841f, 300f, 957f, 422f),
            NormalizedRect(1016f, 300f, 1132f, 422f)
        };

        private enum CollectibleType
        {
            Rabbit1,
            Rabbit2,
            KeyChain
        }

        private Canvas canvas;
        private GameObject popupRoot;
        private Image popupImage;
        private Button dismissTopButton;
        private Button dismissBottomButton;
        private Button dismissLeftButton;
        private Button dismissRightButton;
        private Button contentBlockerButton;
        private Button plusButton;
        private GameObject confirmDialogRoot;
        private Text confirmDialogText;
        private Button confirmYesButton;
        private Button confirmNoButton;
        private readonly Image[] collectionSlotImages = new Image[CollectionSlotRects.Length];
        private readonly Button[] collectionSlotButtons = new Button[CollectionSlotRects.Length];
        private readonly CollectibleType?[] displayedSlotCollectibles = new CollectibleType?[CollectionSlotRects.Length];
        private readonly HashSet<CollectibleType> collectedItems = new HashSet<CollectibleType>();
        private readonly List<CollectibleType> collectedItemOrder = new List<CollectibleType>();
        private readonly Dictionary<CollectibleType, Sprite> collectedSprites = new Dictionary<CollectibleType, Sprite>();

        private Sprite cluesPopupSprite;
        private Sprite collectionPopupSprite;
        private Sprite memoryPopupSprite;
        private Sprite phonePopupSprite;
        private Sprite rabbit1DetailPopupSprite;
        private Sprite rabbit2DetailPopupSprite;
        private Sprite keyChainDetailPopupSprite;

        private bool collectionAddModeActive;
        private CollectibleType? pendingConfirmationCollectible;

        private void Awake()
        {
            canvas = FindObjectOfType<Canvas>();
            LoadSprites();
            EnsurePopupUi();
        }

        public void OpenClues()
        {
            collectionAddModeActive = false;
            ShowPopup(cluesPopupSprite, CluesContentRect, false, false);
        }

        public void OpenCollections()
        {
            collectionAddModeActive = false;
            ShowPopup(collectionPopupSprite, CollectionContentRect, true, true);
        }

        public void OpenMemory()
        {
            collectionAddModeActive = false;
            ShowPopup(memoryPopupSprite, MemoryContentRect, false, false);
        }

        public void OpenChat()
        {
            collectionAddModeActive = false;
            ShowPopup(phonePopupSprite, PhoneContentRect, false, false);
        }

        public void OnRabbit1Hotspot()
        {
            HandleCollectibleClick(CollectibleType.Rabbit1);
        }

        public void OnRabbit2Hotspot()
        {
            HandleCollectibleClick(CollectibleType.Rabbit2);
        }

        public void OnKeyChainHotspot()
        {
            HandleCollectibleClick(CollectibleType.KeyChain);
        }

        private void HandleCollectibleClick(CollectibleType collectibleType)
        {
            if (collectionAddModeActive)
            {
                if (collectedItems.Contains(collectibleType))
                {
                    collectionAddModeActive = false;
                    OpenCollections();
                    return;
                }

                ShowCollectionConfirmation(collectibleType);
                return;
            }

            OpenCollections();
        }

        private void EnableCollectionAddMode()
        {
            collectionAddModeActive = true;
            HidePopup();
        }

        private void ShowCollectionConfirmation(CollectibleType collectibleType)
        {
            if (popupRoot == null || popupImage == null || confirmDialogRoot == null || confirmDialogText == null)
            {
                return;
            }

            pendingConfirmationCollectible = collectibleType;
            popupRoot.SetActive(true);
            popupRoot.transform.SetAsLastSibling();
            popupImage.sprite = null;
            popupImage.color = new Color(0f, 0f, 0f, 0.55f);

            SetDismissButtonsActive(false);

            if (contentBlockerButton != null)
            {
                contentBlockerButton.gameObject.SetActive(true);
                ApplyRect(contentBlockerButton.GetComponent<RectTransform>(), Rect.MinMaxRect(0f, 0f, 1f, 1f));
            }

            if (plusButton != null)
            {
                plusButton.gameObject.SetActive(false);
            }

            RefreshCollectionSlots(false);
            confirmDialogText.text = $"是否将{GetCollectibleDisplayName(collectibleType)}加入收集物？";
            confirmDialogRoot.SetActive(true);
            confirmDialogRoot.transform.SetAsLastSibling();
        }

        private void ConfirmCollectionAdd()
        {
            if (pendingConfirmationCollectible.HasValue &&
                !collectedItems.Contains(pendingConfirmationCollectible.Value) &&
                collectedItems.Add(pendingConfirmationCollectible.Value))
            {
                collectedItemOrder.Add(pendingConfirmationCollectible.Value);
            }

            FinishCollectionConfirmation();
        }

        private void CancelCollectionAdd()
        {
            FinishCollectionConfirmation();
        }

        private void FinishCollectionConfirmation()
        {
            pendingConfirmationCollectible = null;
            collectionAddModeActive = false;
            OpenCollections();
        }

        private void HidePopup()
        {
            if (popupRoot == null)
            {
                return;
            }

            popupRoot.SetActive(false);
        }

        private void LoadSprites()
        {
            cluesPopupSprite = LoadSprite(CluesPopupPath);
            collectionPopupSprite = LoadSprite(CollectionPopupPath);
            memoryPopupSprite = LoadSprite(MemoryPopupPath);
            phonePopupSprite = LoadSprite(PhonePopupPath);
            rabbit1DetailPopupSprite = LoadSprite(Rabbit1DetailPopupPath);
            rabbit2DetailPopupSprite = LoadSprite(Rabbit2DetailPopupPath);
            keyChainDetailPopupSprite = LoadSprite(KeyChainDetailPopupPath);

            collectedSprites[CollectibleType.Rabbit1] = LoadSprite(Rabbit1IconPath);
            collectedSprites[CollectibleType.Rabbit2] = LoadSprite(Rabbit2IconPath);
            collectedSprites[CollectibleType.KeyChain] = LoadSprite(KeyChainIconPath);
        }

        private Sprite LoadSprite(string path)
        {
            var sprite = Resources.Load<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning($"Decryption popup sprite missing at Resources path: {path}");
            }

            return sprite;
        }

        private void EnsurePopupUi()
        {
            if (canvas == null || popupRoot != null)
            {
                return;
            }

            popupRoot = CreateUiObject("PopupOverlay", canvas.transform);
            popupImage = popupRoot.AddComponent<Image>();
            popupImage.raycastTarget = false;
            popupImage.preserveAspect = false;
            popupRoot.SetActive(false);

            dismissTopButton = CreateDismissButton("DismissTop");
            dismissBottomButton = CreateDismissButton("DismissBottom");
            dismissLeftButton = CreateDismissButton("DismissLeft");
            dismissRightButton = CreateDismissButton("DismissRight");
            contentBlockerButton = CreateBlockerButton("ContentBlocker");

            plusButton = CreateDismissButton("CollectionPlusButton");
            plusButton.onClick.RemoveAllListeners();
            plusButton.onClick.AddListener(EnableCollectionAddMode);

            for (var i = 0; i < collectionSlotImages.Length; i++)
            {
                var slotObject = CreateUiObject($"CollectionSlot_{i + 1}", popupRoot.transform);
                var slotImage = slotObject.AddComponent<Image>();
                slotImage.preserveAspect = true;
                slotImage.raycastTarget = true;

                var slotButton = slotObject.AddComponent<Button>();
                slotButton.transition = Selectable.Transition.None;
                slotButton.targetGraphic = slotImage;
                slotButton.interactable = false;
                var slotIndex = i;
                slotButton.onClick.AddListener(() => OnCollectionSlotClicked(slotIndex));

                slotImage.gameObject.SetActive(false);
                collectionSlotImages[i] = slotImage;
                collectionSlotButtons[i] = slotButton;
                ApplyRect(slotImage.rectTransform, CollectionSlotRects[i]);
            }

            CreateConfirmDialog();
        }

        private Button CreateDismissButton(string buttonName)
        {
            var buttonObject = CreateUiObject(buttonName, popupRoot.transform);
            var image = buttonObject.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.001f);
            image.raycastTarget = true;

            var button = buttonObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(HidePopup);
            return button;
        }

        private Button CreateBlockerButton(string buttonName)
        {
            var buttonObject = CreateUiObject(buttonName, popupRoot.transform);
            var image = buttonObject.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.001f);
            image.raycastTarget = true;

            var button = buttonObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            return button;
        }

        private void ShowPopup(Sprite sprite, Rect contentRect, bool showPlus, bool showCollectionItems)
        {
            if (popupRoot == null || popupImage == null)
            {
                return;
            }

            popupRoot.SetActive(true);
            popupRoot.transform.SetAsLastSibling();
            popupImage.sprite = sprite;
            popupImage.color = sprite != null ? Color.white : Color.clear;
            HideConfirmDialog();
            SetDismissButtonsActive(true);

            ConfigureDismissAreas(contentRect);

            if (plusButton != null)
            {
                plusButton.gameObject.SetActive(showPlus);
                if (showPlus)
                {
                    ApplyRect(plusButton.GetComponent<RectTransform>(), CollectionPlusRect);
                }
            }

            RefreshCollectionSlots(showCollectionItems);
        }

        private void CreateConfirmDialog()
        {
            var dialogObject = CreateUiObject("CollectionConfirmDialog", popupRoot.transform);
            confirmDialogRoot = dialogObject;
            var dialogImage = dialogObject.AddComponent<Image>();
            dialogImage.color = new Color(1f, 0.96f, 0.93f, 1f);
            ApplyRect(dialogObject.GetComponent<RectTransform>(), NormalizedRect(610f, 335f, 1310f, 745f));

            var titleObject = CreateUiObject("ConfirmMessage", dialogObject.transform);
            var titleRect = titleObject.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.08f, 0.46f);
            titleRect.anchorMax = new Vector2(0.92f, 0.82f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            confirmDialogText = titleObject.AddComponent<Text>();
            confirmDialogText.alignment = TextAnchor.MiddleCenter;
            confirmDialogText.fontSize = 42;
            confirmDialogText.color = new Color(0.32f, 0.22f, 0.16f, 1f);
            confirmDialogText.horizontalOverflow = HorizontalWrapMode.Wrap;
            confirmDialogText.verticalOverflow = VerticalWrapMode.Overflow;
            GalgameFontUtility.Apply(confirmDialogText, GalgameFontRole.Bold, 1f);

            confirmYesButton = CreateDialogButton("ConfirmYesButton", dialogObject.transform, "是");
            ApplyRect(confirmYesButton.GetComponent<RectTransform>(), Rect.MinMaxRect(0.12f, 0.12f, 0.42f, 0.34f));
            confirmYesButton.onClick.AddListener(ConfirmCollectionAdd);

            confirmNoButton = CreateDialogButton("ConfirmNoButton", dialogObject.transform, "否");
            ApplyRect(confirmNoButton.GetComponent<RectTransform>(), Rect.MinMaxRect(0.58f, 0.12f, 0.88f, 0.34f));
            confirmNoButton.onClick.AddListener(CancelCollectionAdd);

            confirmDialogRoot.SetActive(false);
        }

        private Button CreateDialogButton(string objectName, Transform parent, string labelText)
        {
            var buttonObject = CreateUiObject(objectName, parent);
            var image = buttonObject.AddComponent<Image>();
            image.color = new Color(0.93f, 0.72f, 0.67f, 1f);

            var button = buttonObject.AddComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;

            var labelObject = CreateUiObject($"{objectName}_Label", buttonObject.transform);
            var labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            var text = labelObject.AddComponent<Text>();
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = 38;
            text.color = Color.white;
            text.text = labelText;
            text.raycastTarget = false;
            GalgameFontUtility.Apply(text, GalgameFontRole.Heavy, 1f);

            return button;
        }

        private void ConfigureDismissAreas(Rect contentRect)
        {
            ApplyRect(dismissTopButton.GetComponent<RectTransform>(), Rect.MinMaxRect(0f, contentRect.yMax, 1f, 1f));
            ApplyRect(dismissBottomButton.GetComponent<RectTransform>(), Rect.MinMaxRect(0f, 0f, 1f, contentRect.yMin));
            ApplyRect(dismissLeftButton.GetComponent<RectTransform>(), Rect.MinMaxRect(0f, contentRect.yMin, contentRect.xMin, contentRect.yMax));
            ApplyRect(dismissRightButton.GetComponent<RectTransform>(), Rect.MinMaxRect(contentRect.xMax, contentRect.yMin, 1f, contentRect.yMax));
            ApplyRect(contentBlockerButton.GetComponent<RectTransform>(), contentRect);
        }

        private void OnCollectionSlotClicked(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= displayedSlotCollectibles.Length || collectionAddModeActive || pendingConfirmationCollectible.HasValue)
            {
                return;
            }

            var collectibleType = displayedSlotCollectibles[slotIndex];
            if (!collectibleType.HasValue)
            {
                return;
            }

            var detailSprite = GetCollectibleDetailSprite(collectibleType.Value);
            if (detailSprite == null)
            {
                return;
            }

            collectionAddModeActive = false;
            ShowPopup(detailSprite, CollectibleDetailContentRect, false, false);
        }

        private void HideConfirmDialog()
        {
            if (confirmDialogRoot != null)
            {
                confirmDialogRoot.SetActive(false);
            }
        }

        private void SetDismissButtonsActive(bool active)
        {
            if (dismissTopButton != null)
            {
                dismissTopButton.gameObject.SetActive(active);
            }

            if (dismissBottomButton != null)
            {
                dismissBottomButton.gameObject.SetActive(active);
            }

            if (dismissLeftButton != null)
            {
                dismissLeftButton.gameObject.SetActive(active);
            }

            if (dismissRightButton != null)
            {
                dismissRightButton.gameObject.SetActive(active);
            }
        }

        private void RefreshCollectionSlots(bool visible)
        {
            for (var i = 0; i < collectionSlotImages.Length; i++)
            {
                displayedSlotCollectibles[i] = null;

                var slotImage = collectionSlotImages[i];
                if (slotImage != null)
                {
                    slotImage.gameObject.SetActive(false);
                    slotImage.sprite = null;
                    slotImage.color = Color.clear;
                }

                var slotButton = collectionSlotButtons[i];
                if (slotButton != null)
                {
                    slotButton.interactable = false;
                }
            }

            if (!visible)
            {
                return;
            }

            var slotIndex = 0;
            foreach (var collectibleType in collectedItemOrder)
            {
                if (slotIndex >= collectionSlotImages.Length)
                {
                    break;
                }

                if (!collectedSprites.TryGetValue(collectibleType, out var sprite) || sprite == null)
                {
                    continue;
                }

                var image = collectionSlotImages[slotIndex];
                image.sprite = sprite;
                image.color = Color.white;
                image.gameObject.SetActive(true);
                displayedSlotCollectibles[slotIndex] = collectibleType;

                var button = collectionSlotButtons[slotIndex];
                if (button != null)
                {
                    button.interactable = true;
                }

                slotIndex++;
            }
        }

        private static GameObject CreateUiObject(string objectName, Transform parent)
        {
            var gameObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer));
            gameObject.transform.SetParent(parent, false);
            var rectTransform = gameObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            return gameObject;
        }

        private static void ApplyRect(RectTransform rectTransform, Rect normalizedRect)
        {
            if (rectTransform == null)
            {
                return;
            }

            rectTransform.anchorMin = new Vector2(normalizedRect.xMin, normalizedRect.yMin);
            rectTransform.anchorMax = new Vector2(normalizedRect.xMax, normalizedRect.yMax);
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }

        private static Rect NormalizedRect(float left, float top, float right, float bottom)
        {
            return Rect.MinMaxRect(
                left / ReferenceWidth,
                1f - bottom / ReferenceHeight,
                right / ReferenceWidth,
                1f - top / ReferenceHeight);
        }

        private static string GetCollectibleDisplayName(CollectibleType collectibleType)
        {
            switch (collectibleType)
            {
                case CollectibleType.Rabbit1:
                    return "兔子1";
                case CollectibleType.Rabbit2:
                    return "兔子2";
                case CollectibleType.KeyChain:
                    return "钥匙扣";
                default:
                    return "物品";
            }
        }

        private Sprite GetCollectibleDetailSprite(CollectibleType collectibleType)
        {
            switch (collectibleType)
            {
                case CollectibleType.Rabbit1:
                    return rabbit1DetailPopupSprite;
                case CollectibleType.Rabbit2:
                    return rabbit2DetailPopupSprite;
                case CollectibleType.KeyChain:
                    return keyChainDetailPopupSprite;
                default:
                    return null;
            }
        }
    }
}
