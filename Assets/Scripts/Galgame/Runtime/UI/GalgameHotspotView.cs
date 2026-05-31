using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameHotspotView : MonoBehaviour
    {
        public RectTransform hotspotRoot;

        private Action<NovelHotspot> onHotspotSelected;

        public void ShowHotspots(IReadOnlyList<NovelHotspot> hotspots, GalgameRuntimeState state, Action<NovelHotspot> onSelected)
        {
            ShowHotspots(hotspots, state, onSelected, 0.001f);
        }

        public void ShowHotspots(IReadOnlyList<NovelHotspot> hotspots, GalgameRuntimeState state, Action<NovelHotspot> onSelected, float buttonAlpha)
        {
            onHotspotSelected = onSelected;
            gameObject.SetActive(true);
            EnsureRoot();
            ClearHotspots();

            if (hotspots == null)
            {
                return;
            }

            foreach (var hotspot in hotspots)
            {
                if (hotspot == null || !hotspot.IsAvailable(state))
                {
                    continue;
                }

                CreateHotspotButton(hotspot, buttonAlpha);
            }
        }

        public void Hide()
        {
            ClearHotspots();
            gameObject.SetActive(false);
        }

        private void EnsureRoot()
        {
            if (hotspotRoot == null)
            {
                hotspotRoot = transform as RectTransform;
            }

            if (hotspotRoot == null)
            {
                return;
            }

            hotspotRoot.anchorMin = Vector2.zero;
            hotspotRoot.anchorMax = Vector2.one;
            hotspotRoot.offsetMin = Vector2.zero;
            hotspotRoot.offsetMax = Vector2.zero;
        }

        private void CreateHotspotButton(NovelHotspot hotspot, float buttonAlpha)
        {
            if (hotspotRoot == null)
            {
                return;
            }

            var buttonObject = new GameObject($"Hotspot_{hotspot.text}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(hotspotRoot, false);

            var rect = buttonObject.GetComponent<RectTransform>();
            var x = Mathf.Clamp01(hotspot.x);
            var y = Mathf.Clamp01(hotspot.y);
            var width = Mathf.Clamp01(hotspot.width);
            var height = Mathf.Clamp01(hotspot.height);
            rect.anchorMin = new Vector2(x, y);
            rect.anchorMax = new Vector2(Mathf.Clamp01(x + width), Mathf.Clamp01(y + height));
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localEulerAngles = new Vector3(0f, 0f, hotspot.rotationZ);

            var image = buttonObject.GetComponent<Image>();
            var sprite = LoadHotspotSprite(hotspot.spriteResourcePath);
            image.sprite = sprite;
            image.preserveAspect = sprite != null && hotspot.preserveSpriteAspect;
            image.color = new Color(1f, 1f, 1f, ResolveAlpha(hotspot, buttonAlpha, sprite != null));
            image.raycastTarget = true;

            var button = buttonObject.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onHotspotSelected?.Invoke(hotspot));
        }

        private static float ResolveAlpha(NovelHotspot hotspot, float defaultAlpha, bool hasSprite)
        {
            if (hotspot != null && hotspot.buttonAlpha >= 0f)
            {
                return Mathf.Clamp01(hotspot.buttonAlpha);
            }

            return hasSprite ? 1f : Mathf.Clamp01(defaultAlpha);
        }

        private static Sprite LoadHotspotSprite(string resourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                return null;
            }

            var path = resourcePath.Trim().Replace(".png", string.Empty).Replace(".jpg", string.Empty).Replace(".jpeg", string.Empty);
            var sprite = Resources.Load<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning($"Missing hotspot sprite Resources/{path}.");
            }

            return sprite;
        }

        private void ClearHotspots()
        {
            if (hotspotRoot == null)
            {
                return;
            }

            for (var i = hotspotRoot.childCount - 1; i >= 0; i--)
            {
                var child = hotspotRoot.GetChild(i).gameObject;
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
        }
    }
}
