using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace GalgameFramework
{
    public sealed class GalgameOpeningAnimationView : MonoBehaviour
    {
        private const string DefaultRootResourcePath = "Galgame/OpeningAnimation";
        private const float IntroBlackHoldSeconds = 0.35f;
        private const float IntroFadeSeconds = 0.65f;
        private const float LayerFadeSeconds = 0.35f;
        private const float NormalLayerHoldSeconds = 0.38f;
        private const float DialogueLayerHoldSeconds = 0.8f;
        private const float FinalLayerHoldSeconds = 1.15f;
        private const float EndingHoldSeconds = 0.75f;
        private const float EndingFadeSeconds = 0.5f;
        private const string ManifestResourcePath = "Galgame/OpeningAnimation/OpeningAnimationManifest";

        private static readonly string[] LayerNames =
        {
            "1",
            "2",
            "text1",
            "3",
            "text2",
            "4)",
            "5)",
            "text3",
            "6)",
            "7)",
            "text4"
        };

        private static readonly Dictionary<string, string> LayerDialogueTexts = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "text1", "\u6653\u8bed\uff01" },
            { "text2", "\u5c0f\u5fc3\uff01" },
            { "text3", "\uff1f\uff01" },
            { "text4", "\u5c0f\u6ee1\uff01" }
        };

        private static readonly Dictionary<string, string[]> LayerResourceAliases = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "text1", new[] { "text1", "\u65871)" } },
            { "text2", new[] { "text2", "\u65872)" } },
            { "text3", new[] { "text3", "\u65873" } },
            { "text4", new[] { "text4", "\u65874)" } }
        };

        private static readonly Dictionary<string, Sprite> RuntimeSpriteCache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Dictionary<string, Sprite>> RuntimeFolderSpriteCache = new Dictionary<string, Dictionary<string, Sprite>>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Dictionary<string, Texture2D>> RuntimeFolderTextureCache = new Dictionary<string, Dictionary<string, Texture2D>>(StringComparer.Ordinal);
        private static GalgameOpeningAnimationManifest runtimeManifest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCaches()
        {
            if (Application.isPlaying)
            {
                foreach (var sprite in RuntimeSpriteCache.Values)
                {
                    if (sprite != null)
                    {
                        Destroy(sprite);
                    }
                }
            }

            RuntimeSpriteCache.Clear();
            RuntimeFolderSpriteCache.Clear();
            RuntimeFolderTextureCache.Clear();
            runtimeManifest = null;
        }

        private void OnDestroy()
        {
            ClearLayers();
            ResetStaticCaches();
        }

        private readonly List<GameObject> spawnedLayers = new List<GameObject>();
        private readonly List<GameObject> spawnedDialogueLayers = new List<GameObject>();

        private RectTransform rootRect;
        private CanvasGroup rootGroup;
        private Image backgroundImage;
        private Text subtitleText;
        private Coroutine playCoroutine;
        private GalgameOpeningAnimationManifest configuredManifest;

        public void SetManifest(GalgameOpeningAnimationManifest manifest)
        {
            configuredManifest = manifest;
        }

        public void Play(string rootResourcePath, Action<string> playSfx, Action onComplete)
        {
            EnsureView();
            HideImmediate();

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            playCoroutine = StartCoroutine(PlayRoutine(NormalizeRoot(rootResourcePath), playSfx, onComplete));
        }

        public void HideImmediate()
        {
            if (playCoroutine != null)
            {
                StopCoroutine(playCoroutine);
                playCoroutine = null;
            }

            ClearLayers();
            ResetStaticCaches();
            SetSubtitle(string.Empty);
            if (rootGroup != null)
            {
                rootGroup.alpha = 1f;
            }

            gameObject.SetActive(false);
        }

        private IEnumerator PlayRoutine(string rootResourcePath, Action<string> playSfx, Action onComplete)
        {
            if (backgroundImage != null)
            {
                backgroundImage.color = Color.black;
            }

            SetSubtitle(string.Empty);
            var layerSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            PreloadLayerSprites(rootResourcePath, layerSprites);

            playSfx?.Invoke("brake");
            yield return new WaitForSeconds(IntroBlackHoldSeconds);
            yield return FadeBackground(Color.black, Color.white, IntroFadeSeconds);

            for (var i = 0; i < LayerNames.Length; i++)
            {
                var layerName = LayerNames[i];
                var layer = CreateLayer(layerSprites, rootResourcePath, layerName);
                if (layer == null)
                {
                    continue;
                }

                if (string.Equals(layerName, "7)", StringComparison.Ordinal))
                {
                    playSfx?.Invoke("impact");
                }

                if (LayerDialogueTexts.TryGetValue(layerName, out var dialogueText))
                {
                    SetSubtitle(dialogueText);
                }
                else
                {
                    SetSubtitle(string.Empty);
                }

                yield return FadeLayer(layer, 0f, 1f, LayerFadeSeconds);
                yield return new WaitForSeconds(GetLayerHoldSeconds(layerName, i == LayerNames.Length - 1));
            }

            playSfx?.Invoke("tinnitus");
            yield return new WaitForSeconds(EndingHoldSeconds);
            yield return FadeCanvasGroup(rootGroup, 1f, 0f, EndingFadeSeconds);

            playCoroutine = null;
            ClearLayers();
            ResetStaticCaches();
            SetSubtitle(string.Empty);
            gameObject.SetActive(false);
            if (rootGroup != null)
            {
                rootGroup.alpha = 1f;
            }

            Resources.UnloadUnusedAssets();
            onComplete?.Invoke();
        }

        private void EnsureView()
        {
            if (rootRect == null)
            {
                rootRect = transform as RectTransform;
            }

            if (rootGroup == null)
            {
                rootGroup = GetComponent<CanvasGroup>();
                if (rootGroup == null)
                {
                    rootGroup = gameObject.AddComponent<CanvasGroup>();
                }
            }

            if (backgroundImage == null)
            {
                backgroundImage = GetComponent<Image>();
                if (backgroundImage == null)
                {
                    backgroundImage = gameObject.AddComponent<Image>();
                }
            }

            if (rootRect != null)
            {
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
            }

            backgroundImage.color = Color.white;
            backgroundImage.raycastTarget = true;
            rootGroup.blocksRaycasts = true;
            rootGroup.interactable = false;
            rootGroup.alpha = 1f;

            EnsureSubtitleText();
        }

        private CanvasGroup CreateLayer(
            Dictionary<string, Sprite> layerSprites,
            string rootResourcePath,
            string layerName)
        {
            layerSprites.TryGetValue(layerName, out var sprite);
            if (sprite == null)
            {
                Debug.LogWarning($"Missing opening animation layer: Resources/{rootResourcePath}/{layerName}.");
                return null;
            }

            var layerObject = new GameObject($"Opening_{layerName}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            layerObject.transform.SetParent(transform, false);
            spawnedLayers.Add(layerObject);
            if (LayerDialogueTexts.ContainsKey(layerName))
            {
                spawnedDialogueLayers.Add(layerObject);
            }

            var rect = layerObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = layerObject.GetComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = false;
            image.raycastTarget = false;

            var group = layerObject.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            BringDialogueImagesToFront();
            return group;
        }

        private void PreloadLayerSprites(string rootResourcePath, Dictionary<string, Sprite> layerSprites)
        {
            for (var i = 0; i < LayerNames.Length; i++)
            {
                var layerName = LayerNames[i];
                var sprite = LoadSprite(rootResourcePath, layerName);

                if (sprite != null && !layerSprites.ContainsKey(layerName))
                {
                    layerSprites.Add(layerName, sprite);
                }
            }

            if (layerSprites.Count == 0)
            {
                Debug.LogError("Opening animation could not load any image from Resources or the opening manifest.");
            }
            else if (layerSprites.Count < LayerNames.Length)
            {
                Debug.LogWarning($"Opening animation loaded {layerSprites.Count}/{LayerNames.Length} layers.");
            }
        }

        private void EnsureSubtitleText()
        {
            if (subtitleText == null)
            {
                var subtitleObject = new GameObject("OpeningSubtitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Outline));
                subtitleObject.transform.SetParent(transform, false);
                subtitleText = subtitleObject.GetComponent<Text>();

                var outline = subtitleObject.GetComponent<Outline>();
                outline.effectColor = new Color(1f, 1f, 1f, 0.75f);
                outline.effectDistance = new Vector2(2f, -2f);
            }

            var rect = subtitleText.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.2f, 0.05f);
            rect.anchorMax = new Vector2(0.8f, 0.16f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            subtitleText.alignment = TextAnchor.MiddleCenter;
            subtitleText.color = new Color(0.08f, 0.08f, 0.08f, 1f);
            subtitleText.fontSize = 46;
            subtitleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            subtitleText.verticalOverflow = VerticalWrapMode.Overflow;
            subtitleText.raycastTarget = false;
            GalgameFontUtility.Apply(subtitleText, GalgameFontRole.Heavy, 1.1f);
            subtitleText.transform.SetAsLastSibling();
        }

        private void SetSubtitle(string text)
        {
            if (subtitleText == null)
            {
                return;
            }

            subtitleText.text = text;
            subtitleText.enabled = !string.IsNullOrEmpty(text);
            subtitleText.transform.SetAsLastSibling();
        }

        private static float GetLayerHoldSeconds(string layerName, bool isFinalLayer)
        {
            if (isFinalLayer)
            {
                return FinalLayerHoldSeconds;
            }

            return LayerDialogueTexts.ContainsKey(layerName)
                ? DialogueLayerHoldSeconds
                : NormalLayerHoldSeconds;
        }

        private static IEnumerator FadeLayer(CanvasGroup group, float from, float to, float seconds)
        {
            yield return FadeCanvasGroup(group, from, to, seconds);
        }

        private static IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float seconds)
        {
            if (group == null)
            {
                yield break;
            }

            if (seconds <= 0f)
            {
                group.alpha = to;
                yield break;
            }

            group.alpha = from;
            var elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.deltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / seconds));
                yield return null;
            }

            group.alpha = to;
        }

        private IEnumerator FadeBackground(Color from, Color to, float seconds)
        {
            if (backgroundImage == null)
            {
                yield break;
            }

            if (seconds <= 0f)
            {
                backgroundImage.color = to;
                yield break;
            }

            backgroundImage.color = from;
            var elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.deltaTime;
                backgroundImage.color = Color.Lerp(from, to, Mathf.Clamp01(elapsed / seconds));
                yield return null;
            }

            backgroundImage.color = to;
        }

        private void ClearLayers()
        {
            for (var i = 0; i < spawnedLayers.Count; i++)
            {
                if (spawnedLayers[i] != null)
                {
                    Destroy(spawnedLayers[i]);
                }
            }

            spawnedLayers.Clear();
            spawnedDialogueLayers.Clear();
        }

        private static string NormalizeRoot(string rootResourcePath)
        {
            return string.IsNullOrWhiteSpace(rootResourcePath)
                ? DefaultRootResourcePath
                : rootResourcePath.Trim().TrimEnd('/');
        }

        private Sprite LoadSprite(string rootResourcePath, string layerName)
        {
            foreach (var candidateName in GetResourceNameCandidates(layerName))
            {
                var sprite = LoadSpriteByResourcePath($"{rootResourcePath}/{candidateName}")
                    ?? LoadSpriteByFolderResource(rootResourcePath, candidateName);
                if (sprite != null)
                {
                    return sprite;
                }
            }

            var manifestSprite = LoadSpriteFromManifest(layerName);
            if (manifestSprite != null)
            {
                return manifestSprite;
            }

#if UNITY_EDITOR
            return LoadEditorSprite(layerName);
#else
            return null;
#endif
        }

        private static IEnumerable<string> GetResourceNameCandidates(string layerName)
        {
            if (LayerResourceAliases.TryGetValue(layerName, out var aliases))
            {
                return aliases;
            }

            return new[] { layerName };
        }

        private Sprite LoadSpriteFromManifest(string layerName)
        {
            if (configuredManifest != null)
            {
                var configuredSprite = configuredManifest.ResolveSprite(layerName);
                if (configuredSprite != null)
                {
                    return configuredSprite;
                }
            }

            if (runtimeManifest == null)
            {
                runtimeManifest = Resources.Load<GalgameOpeningAnimationManifest>(ManifestResourcePath);
            }

            return runtimeManifest != null ? runtimeManifest.ResolveSprite(layerName) : null;
        }

        private static Sprite LoadSpriteByResourcePath(string path)
        {
            var sprite = Resources.Load<Sprite>(path);
            if (sprite != null)
            {
                return sprite;
            }

            if (RuntimeSpriteCache.TryGetValue(path, out sprite))
            {
                return sprite;
            }

            var texture = Resources.Load<Texture2D>(path);
            if (texture == null)
            {
                return null;
            }

            sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            RuntimeSpriteCache[path] = sprite;
            return sprite;
        }

        private static Sprite LoadSpriteByFolderResource(string rootResourcePath, string candidateName)
        {
            var sprites = LoadFolderSprites(rootResourcePath);
            if (sprites.TryGetValue(candidateName, out var sprite) && sprite != null)
            {
                return sprite;
            }

            var textures = LoadFolderTextures(rootResourcePath);
            if (!textures.TryGetValue(candidateName, out var texture) || texture == null)
            {
                return null;
            }

            var cacheKey = $"{rootResourcePath}/{candidateName}";
            if (RuntimeSpriteCache.TryGetValue(cacheKey, out sprite) && sprite != null)
            {
                return sprite;
            }

            sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            RuntimeSpriteCache[cacheKey] = sprite;
            return sprite;
        }

        private static Dictionary<string, Sprite> LoadFolderSprites(string rootResourcePath)
        {
            if (RuntimeFolderSpriteCache.TryGetValue(rootResourcePath, out var sprites))
            {
                return sprites;
            }

            sprites = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
            var loadedSprites = Resources.LoadAll<Sprite>(rootResourcePath);
            for (var i = 0; i < loadedSprites.Length; i++)
            {
                var sprite = loadedSprites[i];
                if (sprite != null && !sprites.ContainsKey(sprite.name))
                {
                    sprites.Add(sprite.name, sprite);
                }
            }

            RuntimeFolderSpriteCache[rootResourcePath] = sprites;
            return sprites;
        }

        private static Dictionary<string, Texture2D> LoadFolderTextures(string rootResourcePath)
        {
            if (RuntimeFolderTextureCache.TryGetValue(rootResourcePath, out var textures))
            {
                return textures;
            }

            textures = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
            var loadedTextures = Resources.LoadAll<Texture2D>(rootResourcePath);
            for (var i = 0; i < loadedTextures.Length; i++)
            {
                var texture = loadedTextures[i];
                if (texture != null && !textures.ContainsKey(texture.name))
                {
                    textures.Add(texture.name, texture);
                }
            }

            RuntimeFolderTextureCache[rootResourcePath] = textures;
            return textures;
        }

        private void BringDialogueImagesToFront()
        {
            for (var i = 0; i < spawnedDialogueLayers.Count; i++)
            {
                if (spawnedDialogueLayers[i] != null)
                {
                    spawnedDialogueLayers[i].transform.SetAsLastSibling();
                }
            }

            if (subtitleText != null)
            {
                subtitleText.transform.SetAsLastSibling();
            }
        }

#if UNITY_EDITOR
        private static Sprite LoadEditorSprite(string layerName)
        {
            var extensions = new[] { ".png", ".jpg", ".jpeg" };
            foreach (var candidateName in GetResourceNameCandidates(layerName))
            {
                for (var i = 0; i < extensions.Length; i++)
                {
                    var path = $"Assets/Arts/OpeningAnimation/{candidateName}{extensions[i]}";
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sprite != null)
                    {
                        return sprite;
                    }

                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (texture != null)
                    {
                        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
                    }
                }
            }

            return null;
        }
#endif
    }
}

