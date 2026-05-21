using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameStageView : MonoBehaviour
    {
        public Image backgroundImage;
        public Image cgImage;
        public RectTransform characterLayer;

        private readonly Dictionary<string, Image> characterImages = new Dictionary<string, Image>();
        private GalgameConfig config;

        public void Initialize(GalgameConfig runtimeConfig)
        {
            config = runtimeConfig;
            if (cgImage != null)
            {
                cgImage.gameObject.SetActive(false);
            }
        }

        public void ShowBackground(string resourceKey)
        {
            if (backgroundImage == null)
            {
                return;
            }

            var sprite = LoadSprite(config.backgroundResourcePath, resourceKey);
            backgroundImage.sprite = sprite;
            backgroundImage.color = sprite != null ? Color.white : new Color(0.08f, 0.08f, 0.1f, 1f);
        }

        public void ShowCg(string resourceKey)
        {
            if (cgImage == null)
            {
                return;
            }

            var sprite = LoadSprite(config.cgResourcePath, resourceKey);
            cgImage.sprite = sprite;
            cgImage.color = sprite != null ? Color.white : Color.clear;
            cgImage.gameObject.SetActive(sprite != null);
        }

        public void HideCg()
        {
            if (cgImage != null)
            {
                cgImage.sprite = null;
                cgImage.gameObject.SetActive(false);
            }
        }

        public void ShowCharacter(string actor, string resourceKey, string position)
        {
            if (characterLayer == null || string.IsNullOrWhiteSpace(actor))
            {
                return;
            }

            var image = GetOrCreateCharacterImage(actor);
            var sprite = LoadSprite(config.characterResourcePath, resourceKey);
            image.sprite = sprite;
            image.color = sprite != null ? Color.white : Color.clear;
            image.gameObject.SetActive(sprite != null);
            ApplyCharacterPosition(image.rectTransform, position);
        }

        public void HideCharacter(string actor)
        {
            if (string.IsNullOrWhiteSpace(actor) || !characterImages.TryGetValue(actor, out var image))
            {
                return;
            }

            image.gameObject.SetActive(false);
        }

        public void ClearCharacters()
        {
            foreach (var image in characterImages.Values)
            {
                if (image != null)
                {
                    image.gameObject.SetActive(false);
                }
            }
        }

        public void ApplyState(GalgameRuntimeState state)
        {
            if (state == null)
            {
                return;
            }

            ShowBackground(state.CurrentBackgroundKey);
            ShowCg(state.CurrentCgKey);
            ClearCharacters();
            foreach (var character in state.Characters.Values)
            {
                ShowCharacter(character.actor, character.resourceKey, character.position);
            }
        }

        private Image GetOrCreateCharacterImage(string actor)
        {
            if (characterImages.TryGetValue(actor, out var image) && image != null)
            {
                return image;
            }

            var go = new GameObject(actor, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(characterLayer, false);
            image = go.GetComponent<Image>();
            image.preserveAspect = true;
            characterImages[actor] = image;
            return image;
        }

        private void ApplyCharacterPosition(RectTransform rect, string position)
        {
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(520f, 900f);

            var normalized = (position ?? "center").ToLowerInvariant();
            switch (normalized)
            {
                case "left":
                    rect.anchoredPosition = new Vector2(-360f, 0f);
                    break;
                case "right":
                    rect.anchoredPosition = new Vector2(360f, 0f);
                    break;
                case "farleft":
                    rect.anchoredPosition = new Vector2(-560f, 0f);
                    break;
                case "farright":
                    rect.anchoredPosition = new Vector2(560f, 0f);
                    break;
                default:
                    rect.anchoredPosition = Vector2.zero;
                    break;
            }
        }

        private Sprite LoadSprite(string root, string resourceKey)
        {
            if (string.IsNullOrWhiteSpace(resourceKey))
            {
                return null;
            }

            var path = CombineResourcePath(root, resourceKey);
            var sprite = Resources.Load<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning($"Missing galgame sprite Resources/{path}. Put a Sprite there or update the script key.");
            }

            return sprite;
        }

        private static string CombineResourcePath(string root, string key)
        {
            if (string.IsNullOrWhiteSpace(root))
            {
                return key;
            }

            return $"{root.TrimEnd('/')}/{key.TrimStart('/')}";
        }
    }
}
