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

        private readonly List<GameObject> spawnedLayers = new List<GameObject>();

        private RectTransform rootRect;
        private CanvasGroup rootGroup;
        private Image backgroundImage;
        private Coroutine playCoroutine;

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

            playSfx?.Invoke("brake");
            yield return new WaitForSeconds(0.15f);
            yield return FadeBackground(Color.black, Color.white, 0.35f);

            for (var i = 0; i < LayerNames.Length; i++)
            {
                var layerName = LayerNames[i];
                var layer = CreateLayer(rootResourcePath, layerName);
                if (layer == null)
                {
                    continue;
                }

                if (string.Equals(layerName, "7)", StringComparison.Ordinal))
                {
                    playSfx?.Invoke("impact");
                }

                yield return FadeLayer(layer, 0f, 1f, 0.18f);
                yield return new WaitForSeconds(i == LayerNames.Length - 1 ? 0.45f : 0.16f);
            }

            playSfx?.Invoke("tinnitus");
            yield return new WaitForSeconds(0.55f);
            yield return FadeCanvasGroup(rootGroup, 1f, 0f, 0.35f);

            playCoroutine = null;
            ClearLayers();
            gameObject.SetActive(false);
            if (rootGroup != null)
            {
                rootGroup.alpha = 1f;
            }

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
        }

        private CanvasGroup CreateLayer(string rootResourcePath, string layerName)
        {
            var sprite = LoadSprite(rootResourcePath, layerName);
            if (sprite == null)
            {
                Debug.LogWarning($"Missing opening animation layer: Resources/{rootResourcePath}/{layerName}.");
                return null;
            }

            var layerObject = new GameObject($"Opening_{layerName}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            layerObject.transform.SetParent(transform, false);
            spawnedLayers.Add(layerObject);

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
            return group;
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
        }

        private static string NormalizeRoot(string rootResourcePath)
        {
            return string.IsNullOrWhiteSpace(rootResourcePath)
                ? DefaultRootResourcePath
                : rootResourcePath.Trim().TrimEnd('/');
        }

        private static Sprite LoadSprite(string rootResourcePath, string layerName)
        {
            var sprite = Resources.Load<Sprite>($"{rootResourcePath}/{layerName}");
            if (sprite != null)
            {
                return sprite;
            }

#if UNITY_EDITOR
            return LoadEditorSprite(layerName);
#else
            return null;
#endif
        }

#if UNITY_EDITOR
        private static Sprite LoadEditorSprite(string layerName)
        {
            var extensions = new[] { ".png", ".jpg", ".jpeg" };
            for (var i = 0; i < extensions.Length; i++)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Arts/OpeningAnimation/{layerName}{extensions[i]}");
                if (sprite != null)
                {
                    return sprite;
                }
            }

            return null;
        }
#endif
    }
}

