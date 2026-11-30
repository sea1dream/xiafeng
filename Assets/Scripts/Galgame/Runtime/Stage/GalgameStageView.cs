using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameStageView : MonoBehaviour
    {
        public Image backgroundImage;
        public Image cgImage;
        public Image fadeOverlayImage;
        public RectTransform characterLayer;
        [Min(0f)] public float sceneFadeDuration = 0.45f;
        public Vector2 centeredCharacterSize = new Vector2(728f, 1260f);
        public float centeredCharacterYOffset = -260f;

        private readonly Dictionary<string, Image> characterImages = new Dictionary<string, Image>();
        private GalgameConfig config;
        private GalgameCharacterPresentationConfig presentationConfig;
        private Coroutine backgroundFadeCoroutine;
        private Coroutine cgFadeCoroutine;
        private Coroutine endingCardCoroutine;
        private Text endingCardText;
        private Text endingCardSubtitleText;

        public void Initialize(GalgameConfig runtimeConfig, GalgameCharacterPresentationConfig characterPresentationConfig = null)
        {
            config = runtimeConfig;
            presentationConfig = characterPresentationConfig;
            EnsureFadeOverlay();
            SetFadeOverlayAlpha(0f);

            if (fadeOverlayImage != null)
            {
                fadeOverlayImage.gameObject.SetActive(false);
            }

            if (cgImage != null)
            {
                cgImage.gameObject.SetActive(false);
            }

            if (endingCardText != null)
            {
                endingCardText.gameObject.SetActive(false);
            }

            if (endingCardSubtitleText != null)
            {
                endingCardSubtitleText.gameObject.SetActive(false);
            }
        }

        public void ShowBackground(string resourceKey)
        {
            if (backgroundImage == null)
            {
                return;
            }

            var sprite = LoadSprite(config.backgroundResourcePath, resourceKey);
            if (!Application.isPlaying || fadeOverlayImage == null || sceneFadeDuration <= 0f || string.IsNullOrWhiteSpace(resourceKey))
            {
                ApplyBackgroundSprite(sprite);
                return;
            }

            if (backgroundFadeCoroutine != null)
            {
                StopCoroutine(backgroundFadeCoroutine);
            }

            backgroundFadeCoroutine = StartCoroutine(FadeBackground(sprite));
        }

        private IEnumerator FadeBackground(Sprite sprite)
        {
            fadeOverlayImage.gameObject.SetActive(true);
            fadeOverlayImage.raycastTarget = true;

            var halfDuration = Mathf.Max(0.01f, sceneFadeDuration * 0.5f);
            yield return FadeOverlay(0f, 1f, halfDuration);
            ApplyBackgroundSprite(sprite);
            yield return FadeOverlay(1f, 0f, halfDuration);

            fadeOverlayImage.raycastTarget = false;
            fadeOverlayImage.gameObject.SetActive(false);
            backgroundFadeCoroutine = null;
        }

        private IEnumerator FadeOverlay(float from, float to, float duration)
        {
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                SetFadeOverlayAlpha(Mathf.Lerp(from, to, t));
                yield return null;
            }

            SetFadeOverlayAlpha(to);
        }

        public void ShowEndingCard(string text, float holdSeconds, Action completed)
        {
            EnsureFadeOverlay();
            EnsureEndingCardText();

            if (endingCardCoroutine != null)
            {
                StopCoroutine(endingCardCoroutine);
            }

            endingCardCoroutine = StartCoroutine(ShowEndingCardRoutine(text, holdSeconds, completed));
        }

        private IEnumerator ShowEndingCardRoutine(string text, float holdSeconds, Action completed)
        {
            if (backgroundFadeCoroutine != null)
            {
                StopCoroutine(backgroundFadeCoroutine);
                backgroundFadeCoroutine = null;
            }

            if (fadeOverlayImage != null)
            {
                fadeOverlayImage.transform.SetAsLastSibling();
                fadeOverlayImage.gameObject.SetActive(true);
                fadeOverlayImage.raycastTarget = true;
                SetFadeOverlayAlpha(0f);
            }

            if (endingCardText != null)
            {
                endingCardText.text = string.IsNullOrWhiteSpace(text) ? "第一章目已结束" : text;
                endingCardText.gameObject.SetActive(true);
            }

            if (endingCardSubtitleText != null)
            {
                endingCardSubtitleText.text = "把记忆收好，回到夏风经过的地方。";
                endingCardSubtitleText.gameObject.SetActive(true);
            }

            SetEndingCardTextAlpha(0f);
            yield return FadeOverlay(0f, 1f, 0.85f);
            yield return FadeEndingCardText(0f, 1f, 0.45f);
            yield return new WaitForSeconds(Mathf.Max(0.1f, holdSeconds));
            completed?.Invoke();
        }

        private IEnumerator FadeEndingCardText(float from, float to, float duration)
        {
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                SetEndingCardTextAlpha(Mathf.Lerp(from, to, t));
                yield return null;
            }

            SetEndingCardTextAlpha(to);
        }

        private void ApplyBackgroundSprite(Sprite sprite)
        {
            backgroundImage.sprite = sprite;
            backgroundImage.color = sprite != null ? Color.white : new Color(0.08f, 0.08f, 0.1f, 1f);
        }

        private void EnsureFadeOverlay()
        {
            if (fadeOverlayImage != null)
            {
                return;
            }

            var parent = transform.parent != null ? transform.parent : transform;
            var go = new GameObject("SceneFade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            go.transform.SetAsLastSibling();

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            fadeOverlayImage = go.GetComponent<Image>();
            fadeOverlayImage.color = Color.black;
            fadeOverlayImage.raycastTarget = false;
        }

        private void EnsureEndingCardText()
        {
            if (endingCardText != null && endingCardSubtitleText != null || fadeOverlayImage == null)
            {
                return;
            }

            if (endingCardText == null)
            {
                var textObject = new GameObject("EndingCardText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Outline));
                textObject.transform.SetParent(fadeOverlayImage.transform, false);

                var rect = textObject.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 0.50f);
                rect.anchorMax = new Vector2(1f, 0.62f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;

                endingCardText = textObject.GetComponent<Text>();
                endingCardText.alignment = TextAnchor.MiddleCenter;
                endingCardText.color = Color.white;
                endingCardText.fontSize = 128;
                endingCardText.resizeTextForBestFit = true;
                endingCardText.resizeTextMinSize = 72;
                endingCardText.resizeTextMaxSize = 160;
                endingCardText.raycastTarget = false;
                GalgameFontUtility.Apply(endingCardText, GalgameFontRole.Heavy, 1f);

                var outline = textObject.GetComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
                outline.effectDistance = new Vector2(2f, -2f);

                endingCardText.gameObject.SetActive(false);
            }

            if (endingCardSubtitleText == null)
            {
                var subtitleObject = new GameObject("EndingCardSubtitleText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Outline));
                subtitleObject.transform.SetParent(fadeOverlayImage.transform, false);

                var subtitleRect = subtitleObject.GetComponent<RectTransform>();
                subtitleRect.anchorMin = new Vector2(0f, 0.40f);
                subtitleRect.anchorMax = new Vector2(1f, 0.49f);
                subtitleRect.offsetMin = Vector2.zero;
                subtitleRect.offsetMax = Vector2.zero;

                endingCardSubtitleText = subtitleObject.GetComponent<Text>();
                endingCardSubtitleText.alignment = TextAnchor.MiddleCenter;
                endingCardSubtitleText.color = Color.white;
                endingCardSubtitleText.fontSize = 56;
                endingCardSubtitleText.resizeTextForBestFit = true;
                endingCardSubtitleText.resizeTextMinSize = 32;
                endingCardSubtitleText.resizeTextMaxSize = 72;
                endingCardSubtitleText.raycastTarget = false;
                GalgameFontUtility.Apply(endingCardSubtitleText, GalgameFontRole.Bold, 1f);

                var subtitleOutline = subtitleObject.GetComponent<Outline>();
                subtitleOutline.effectColor = new Color(0f, 0f, 0f, 0.75f);
                subtitleOutline.effectDistance = new Vector2(1.5f, -1.5f);

                endingCardSubtitleText.gameObject.SetActive(false);
            }

            SetEndingCardTextAlpha(0f);
        }

        private void SetFadeOverlayAlpha(float alpha)
        {
            if (fadeOverlayImage == null)
            {
                return;
            }

            var color = fadeOverlayImage.color;
            color.r = 0f;
            color.g = 0f;
            color.b = 0f;
            color.a = Mathf.Clamp01(alpha);
            fadeOverlayImage.color = color;
        }

        private void SetEndingCardTextAlpha(float alpha)
        {
            var safeAlpha = Mathf.Clamp01(alpha);
            SetTextAlpha(endingCardText, safeAlpha);
            SetTextAlpha(endingCardSubtitleText, safeAlpha);
        }

        private static void SetTextAlpha(Text text, float alpha)
        {
            if (text == null)
            {
                return;
            }

            var color = text.color;
            color.a = alpha;
            text.color = color;
        }

        public void ShowCg(string resourceKey)
        {
            if (cgImage == null)
            {
                return;
            }

            if (cgFadeCoroutine != null)
            {
                StopCoroutine(cgFadeCoroutine);
                cgFadeCoroutine = null;
            }

            var sprite = LoadSprite(config.cgResourcePath, resourceKey);
            cgImage.sprite = sprite;
            if (sprite == null)
            {
                cgImage.color = Color.clear;
                cgImage.gameObject.SetActive(false);
                return;
            }

            cgImage.gameObject.SetActive(true);
            if (!Application.isPlaying || sceneFadeDuration <= 0f)
            {
                cgImage.color = Color.white;
                return;
            }

            cgImage.color = new Color(1f, 1f, 1f, 0f);
            cgFadeCoroutine = StartCoroutine(FadeCgIn(Mathf.Min(0.28f, sceneFadeDuration * 0.65f)));
        }

        private IEnumerator FadeCgIn(float duration)
        {
            var elapsed = 0f;
            var safeDuration = Mathf.Max(0.05f, duration);
            while (elapsed < safeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var alpha = Mathf.Clamp01(elapsed / safeDuration);
                if (cgImage != null)
                {
                    cgImage.color = new Color(1f, 1f, 1f, alpha);
                }

                yield return null;
            }

            if (cgImage != null)
            {
                cgImage.color = Color.white;
            }

            cgFadeCoroutine = null;
        }

        public void HideCg()
        {
            if (cgFadeCoroutine != null)
            {
                StopCoroutine(cgFadeCoroutine);
                cgFadeCoroutine = null;
            }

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

            if (!ShouldShowOnStage(actor))
            {
                HideCharacter(actor);
                return;
            }

            var image = GetOrCreateCharacterImage(actor);
            var sprite = LoadSprite(config.characterResourcePath, resourceKey);
            image.sprite = sprite;
            image.color = sprite != null ? Color.white : Color.clear;
            image.gameObject.SetActive(sprite != null);
            ApplyCharacterPosition(image.rectTransform, actor, position);
            image.transform.SetAsLastSibling();
        }

        public void FocusCharacter(string actor)
        {
            if (string.IsNullOrWhiteSpace(actor))
            {
                return;
            }

            if (!ShouldShowOnStage(actor))
            {
                HideCharacter(actor);
                return;
            }

            if (!characterImages.TryGetValue(actor, out var focused) || focused == null || focused.sprite == null)
            {
                return;
            }

            foreach (var pair in characterImages)
            {
                var image = pair.Value;
                if (image == null)
                {
                    continue;
                }

                image.gameObject.SetActive(pair.Key == actor && image.sprite != null);
                if (pair.Key == actor)
                {
                    ApplyCharacterPosition(image.rectTransform, actor, ResolveFocusStagePosition(actor));
                    image.transform.SetAsLastSibling();
                }
            }
        }

        public Sprite GetCharacterSprite(string actor)
        {
            return !string.IsNullOrWhiteSpace(actor) && characterImages.TryGetValue(actor, out var image) && image != null
                ? image.sprite
                : null;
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

        public void CancelTransitions()
        {
            if (backgroundFadeCoroutine != null) StopCoroutine(backgroundFadeCoroutine);
            if (cgFadeCoroutine != null) StopCoroutine(cgFadeCoroutine);
            if (endingCardCoroutine != null) StopCoroutine(endingCardCoroutine);
            backgroundFadeCoroutine = null;
            cgFadeCoroutine = null;
            endingCardCoroutine = null;
            if (cgImage != null && cgImage.gameObject.activeSelf && cgImage.sprite != null) cgImage.color = Color.white;
            if (fadeOverlayImage != null) fadeOverlayImage.gameObject.SetActive(false);
            if (endingCardText != null) endingCardText.gameObject.SetActive(false);
            if (endingCardSubtitleText != null) endingCardSubtitleText.gameObject.SetActive(false);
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

        private void ApplyCharacterPosition(RectTransform rect, string actor, string position)
        {
            var layout = presentationConfig != null
                ? presentationConfig.ResolveStageLayout(actor, position, centeredCharacterSize, centeredCharacterYOffset)
                : GalgameStagePortraitLayout.Create("center", 0f, centeredCharacterYOffset, centeredCharacterSize.x, centeredCharacterSize.y);

            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(Mathf.Max(1f, layout.width), Mathf.Max(1f, layout.height));
            rect.anchoredPosition = new Vector2(layout.x, layout.y);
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

        private bool ShouldShowOnStage(string actor)
        {
            return presentationConfig == null || presentationConfig.ShouldShowOnStage(actor);
        }

        private string ResolveFocusStagePosition(string actor)
        {
            return presentationConfig != null ? presentationConfig.ResolveFocusStagePosition(actor) : "center";
        }
    }
}
