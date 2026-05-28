using UnityEngine;

namespace GalgameFramework
{
    internal static class GalgameInlineInputLayout
    {
        public const float ImageAspect = 1452f / 1151f;

        public static readonly Rect[] DigitRects =
        {
            new Rect(0.112f, 0.700f, 0.108f, 0.170f),
            new Rect(0.290f, 0.700f, 0.108f, 0.170f),
            new Rect(0.452f, 0.700f, 0.108f, 0.170f),
            new Rect(0.630f, 0.700f, 0.108f, 0.170f)
        };

        public static readonly Rect InputRect = new Rect(0.08f, 0.55f, 0.70f, 0.36f);
        public static readonly Rect SubmitRect = new Rect(0.750f, 0.555f, 0.200f, 0.160f);
    }
}
