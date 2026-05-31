using System;
using System.Collections.Generic;
using UnityEngine;

namespace GalgameFramework
{
    [CreateAssetMenu(menuName = "Galgame/Opening Animation Manifest")]
    public sealed class GalgameOpeningAnimationManifest : ScriptableObject
    {
        public List<GalgameOpeningAnimationLayerAsset> layers = new List<GalgameOpeningAnimationLayerAsset>();

        public Sprite ResolveSprite(string layerName)
        {
            if (string.IsNullOrWhiteSpace(layerName) || layers == null)
            {
                return null;
            }

            for (var i = 0; i < layers.Count; i++)
            {
                var layer = layers[i];
                if (layer != null && string.Equals(layer.layerName, layerName, StringComparison.Ordinal))
                {
                    return layer.sprite;
                }
            }

            return null;
        }
    }

    [Serializable]
    public sealed class GalgameOpeningAnimationLayerAsset
    {
        public string layerName;
        public Sprite sprite;
    }
}
