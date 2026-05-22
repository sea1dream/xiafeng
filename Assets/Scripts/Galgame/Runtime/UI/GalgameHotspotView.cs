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

            var image = buttonObject.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, Mathf.Clamp01(buttonAlpha));
            image.raycastTarget = true;

            var button = buttonObject.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onHotspotSelected?.Invoke(hotspot));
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
