using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GalgameFramework
{
    public sealed class GalgameHotspotView : MonoBehaviour
    {
        public RectTransform hotspotRoot;

        private Action<NovelHotspot> onHotspotSelected;
        private const float ArrowVisualScale = 0.7f;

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
            if (sprite != null && IsArrowSprite(hotspot.spriteResourcePath))
            {
                image.sprite = null;
                image.color = new Color(1f, 1f, 1f, 0f);
                CreateSpriteVisual(buttonObject.transform, sprite, hotspot.preserveSpriteAspect, ResolveAlpha(hotspot, buttonAlpha, true), ArrowVisualScale);
            }
            else
            {
                image.sprite = sprite;
                image.preserveAspect = sprite != null && hotspot.preserveSpriteAspect;
                image.color = new Color(1f, 1f, 1f, ResolveAlpha(hotspot, buttonAlpha, sprite != null));
            }

            image.raycastTarget = true;

            var button = buttonObject.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onHotspotSelected?.Invoke(hotspot));

            if (!string.IsNullOrWhiteSpace(hotspot.text))
            {
                var badge = CreateHoverBadge(buttonObject.transform, hotspot.text.Trim());
                var hover = buttonObject.AddComponent<HotspotHoverIndicator>();
                hover.target = badge;
            }
        }

        private static GameObject CreateHoverBadge(Transform parent, string label)
        {
            var badge = GalgameMenuUi.Rect("HoverBadge", parent);
            badge.anchorMin = new Vector2(0.5f, 0.5f);
            badge.anchorMax = new Vector2(0.5f, 0.5f);
            badge.pivot = new Vector2(0.5f, 0.5f);
            badge.anchoredPosition = Vector2.zero;
            var width = Mathf.Clamp(label.Length * 24f + 44f, 128f, 340f);
            badge.sizeDelta = new Vector2(width, 44f);
            var bg = badge.gameObject.AddComponent<Image>();
            bg.color = new Color(GalgameMenuUi.Paper.r, GalgameMenuUi.Paper.g, GalgameMenuUi.Paper.b, 0.94f);
            bg.raycastTarget = false;
            GalgameMenuUi.AddInkBorder(badge.gameObject, GalgameMenuUi.BorderInk, 2f);
            GalgameMenuUi.Text("Text", badge, label, Vector2.zero, new Vector2(width - 18f, 36f), 20, GalgameMenuUi.Ink);
            badge.gameObject.SetActive(false);
            return badge.gameObject;
        }

        private sealed class HotspotHoverIndicator : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public GameObject target;

            public void OnPointerEnter(PointerEventData eventData)
            {
                if (target != null) target.SetActive(true);
            }

            public void OnPointerExit(PointerEventData eventData)
            {
                if (target != null) target.SetActive(false);
            }

            private void OnDisable()
            {
                if (target != null) target.SetActive(false);
            }
        }

        private static void CreateSpriteVisual(Transform parent, Sprite sprite, bool preserveAspect, float alpha, float scale)
        {
            var visualObject = new GameObject("HotspotVisual", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            visualObject.transform.SetParent(parent, false);

            var rect = visualObject.GetComponent<RectTransform>();
            var inset = Mathf.Clamp01((1f - Mathf.Clamp01(scale)) * 0.5f);
            rect.anchorMin = new Vector2(inset, inset);
            rect.anchorMax = new Vector2(1f - inset, 1f - inset);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = visualObject.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = preserveAspect;
            image.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            image.raycastTarget = false;
        }

        private static bool IsArrowSprite(string resourcePath)
        {
            return !string.IsNullOrWhiteSpace(resourcePath)
                   && resourcePath.IndexOf("arrow", StringComparison.OrdinalIgnoreCase) >= 0;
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
