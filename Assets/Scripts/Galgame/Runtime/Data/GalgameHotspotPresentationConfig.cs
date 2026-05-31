using System;
using System.Collections.Generic;
using UnityEngine;

namespace GalgameFramework
{
    [Serializable]
    public sealed class GalgameHotspotPresentationConfig
    {
        public string configVersion = "1";
        public bool debugVisible;
        public float buttonAlpha = 0.001f;
        public float debugButtonAlpha = 0.18f;
        public GalgameHotspotPresentationEntry[] hotspots = Array.Empty<GalgameHotspotPresentationEntry>();

        public static GalgameHotspotPresentationConfig Load(string resourcePath)
        {
            var path = string.IsNullOrWhiteSpace(resourcePath)
                ? "Galgame/Config/HotspotConfig"
                : resourcePath.Trim().Replace(".json", string.Empty);
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                Debug.LogWarning($"Missing hotspot config at Resources/{path}.json. Script hotspot values will be used.");
                return CreateDefault();
            }

            try
            {
                var parsed = JsonUtility.FromJson<GalgameHotspotPresentationConfig>(asset.text);
                return parsed != null ? parsed.WithDefaults() : CreateDefault();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Failed to parse hotspot config Resources/{path}.json. {exception.Message}");
                return CreateDefault();
            }
        }

        public List<NovelHotspot> ResolveHotspots(IReadOnlyList<NovelHotspot> sourceHotspots)
        {
            var resolved = new List<NovelHotspot>();
            if (sourceHotspots == null)
            {
                return resolved;
            }

            foreach (var source in sourceHotspots)
            {
                if (source == null)
                {
                    continue;
                }

                var entry = FindHotspot(source.targetLabel);
                if (entry != null && !entry.enabled)
                {
                    continue;
                }

                resolved.Add(CreateResolvedHotspot(source, entry));
            }

            if (sourceHotspots.Count > 0 && resolved.Count == 0)
            {
                Debug.LogWarning("All hotspots in the current group are disabled by HotspotConfig. The story may wait for an unreachable click.");
            }

            return resolved;
        }

        public float ResolveButtonAlpha()
        {
            var alpha = debugVisible ? debugButtonAlpha : buttonAlpha;
            return Mathf.Clamp01(alpha);
        }

        private GalgameHotspotPresentationEntry FindHotspot(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || hotspots == null)
            {
                return null;
            }

            var key = id.Trim();
            foreach (var hotspot in hotspots)
            {
                if (hotspot != null && string.Equals(hotspot.id, key, StringComparison.OrdinalIgnoreCase))
                {
                    return hotspot;
                }
            }

            return null;
        }

        private GalgameHotspotPresentationConfig WithDefaults()
        {
            if (hotspots == null)
            {
                hotspots = Array.Empty<GalgameHotspotPresentationEntry>();
            }

            foreach (var hotspot in hotspots)
            {
                hotspot?.ApplyDefaults();
            }

            if (buttonAlpha < 0f)
            {
                buttonAlpha = 0.001f;
            }

            if (debugButtonAlpha <= 0f)
            {
                debugButtonAlpha = 0.18f;
            }

            return this;
        }

        private static NovelHotspot CreateResolvedHotspot(NovelHotspot source, GalgameHotspotPresentationEntry entry)
        {
            var result = new NovelHotspot
            {
                text = source.text,
                targetLabel = source.targetLabel,
                x = source.x,
                y = source.y,
                width = source.width,
                height = source.height,
                spriteResourcePath = source.spriteResourcePath,
                buttonAlpha = source.buttonAlpha,
                preserveSpriteAspect = source.preserveSpriteAspect,
                rotationZ = source.rotationZ,
                conditionVariable = source.conditionVariable,
                conditionOperator = source.conditionOperator,
                conditionValue = source.conditionValue
            };

            if (entry == null)
            {
                return result;
            }

            if (!string.IsNullOrWhiteSpace(entry.displayName))
            {
                result.text = entry.displayName;
            }

            if (entry.width > 0f && entry.height > 0f)
            {
                result.x = entry.x;
                result.y = entry.y;
                result.width = entry.width;
                result.height = entry.height;
            }

            if (!string.IsNullOrWhiteSpace(entry.spriteResourcePath))
            {
                result.spriteResourcePath = entry.spriteResourcePath;
            }

            if (entry.buttonAlpha >= 0f)
            {
                result.buttonAlpha = entry.buttonAlpha;
            }

            result.preserveSpriteAspect = entry.preserveSpriteAspect;
            result.rotationZ = entry.rotationZ;
            return result;
        }

        private static GalgameHotspotPresentationConfig CreateDefault()
        {
            return new GalgameHotspotPresentationConfig
            {
                hotspots = Array.Empty<GalgameHotspotPresentationEntry>()
            };
        }
    }

    [Serializable]
    public sealed class GalgameHotspotPresentationEntry
    {
        public string id;
        public string displayName;
        public bool enabled = true;
        public float x;
        public float y;
        public float width;
        public float height;
        public string spriteResourcePath;
        public float buttonAlpha = -1f;
        public bool preserveSpriteAspect = true;
        public float rotationZ;

        public void ApplyDefaults()
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = id;
            }
        }
    }
}
