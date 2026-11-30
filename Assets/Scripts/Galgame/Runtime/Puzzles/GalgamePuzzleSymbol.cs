using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    /// <summary>Resolution independent line art for the six objects on the brass memory lamps.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GalgamePuzzleSymbol : MaskableGraphic
    {
        private int symbol;
        private bool lit;
        public void Configure(int index, bool illuminated, Color tint)
        {
            symbol = index;
            lit = illuminated;
            color = tint;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Ring(mesh, new Vector2(0.5f, 0.5f), 0.47f, 0.47f, 0, 360, lit ? 2.2f : 1f);
            switch (symbol)
            {
                case 0: // Three curling gusts.
                    Line(mesh, 0.20f, 0.63f, 0.65f, 0.63f);
                    Ring(mesh, new Vector2(0.65f, 0.72f), 0.09f, 0.09f, -90, 180);
                    Line(mesh, 0.16f, 0.48f, 0.78f, 0.48f);
                    Line(mesh, 0.25f, 0.34f, 0.57f, 0.34f);
                    Ring(mesh, new Vector2(0.57f, 0.25f), 0.09f, 0.09f, -180, 90);
                    break;
                case 1: // Yogurt cup and straw.
                    Path(mesh, new[] { V(.28f,.64f), V(.35f,.24f), V(.65f,.24f), V(.72f,.64f), V(.28f,.64f) });
                    Line(mesh,.25f,.69f,.75f,.69f); Line(mesh,.53f,.65f,.59f,.84f); Line(mesh,.59f,.84f,.73f,.84f);
                    Ring(mesh,V(.50f,.43f),.09f,.08f,0,360);
                    break;
                case 2: // Diagonal paintbrush.
                    Path(mesh,new[] { V(.27f,.30f),V(.66f,.79f),V(.75f,.71f),V(.36f,.23f) });
                    Path(mesh,new[] { V(.27f,.30f),V(.17f,.15f),V(.36f,.23f) });
                    Line(mesh,.34f,.39f,.43f,.31f);
                    break;
                case 3: // Time capsule tube.
                    Ring(mesh,V(.32f,.5f),.15f,.22f,90,270);
                    Ring(mesh,V(.68f,.5f),.15f,.22f,-90,90);
                    Line(mesh,.32f,.72f,.68f,.72f); Line(mesh,.32f,.28f,.68f,.28f); Line(mesh,.5f,.28f,.5f,.72f);
                    Line(mesh,.60f,.50f,.72f,.50f);
                    break;
                case 4: // Butterfly hair clip.
                    Ring(mesh,V(.33f,.64f),.17f,.20f,0,360);
                    Ring(mesh,V(.67f,.64f),.17f,.20f,0,360);
                    Ring(mesh,V(.35f,.33f),.14f,.13f,0,360);
                    Ring(mesh,V(.65f,.33f),.14f,.13f,0,360);
                    Line(mesh,.50f,.24f,.50f,.73f); Line(mesh,.5f,.7f,.42f,.84f); Line(mesh,.5f,.7f,.58f,.84f);
                    break;
                case 5:
                    var star = new Vector2[11];
                    for (var i = 0; i <= 10; i++)
                    {
                        var angle = (90 + i * 36) * Mathf.Deg2Rad;
                        var radius = i % 2 == 0 ? .33f : .15f;
                        star[i] = V(.5f + Mathf.Cos(angle) * radius, .5f + Mathf.Sin(angle) * radius);
                    }
                    Path(mesh,star);
                    break;
            }
        }

        private static Vector2 V(float x, float y) => new Vector2(x, y);
        private void Path(VertexHelper mesh, Vector2[] points)
        {
            for (var i = 1; i < points.Length; i++) Stroke(mesh, points[i - 1], points[i], 2.6f);
        }
        private void Line(VertexHelper mesh, float x1, float y1, float x2, float y2) => Stroke(mesh, V(x1,y1), V(x2,y2), 2.6f);
        private void Ring(VertexHelper mesh, Vector2 center, float rx, float ry, float start, float end, float thickness = 2.6f)
        {
            var previous = center + V(Mathf.Cos(start * Mathf.Deg2Rad) * rx, Mathf.Sin(start * Mathf.Deg2Rad) * ry);
            for (var i = 1; i <= 48; i++)
            {
                var angle = Mathf.Lerp(start, end, i / 48f) * Mathf.Deg2Rad;
                var next = center + V(Mathf.Cos(angle) * rx, Mathf.Sin(angle) * ry);
                Stroke(mesh, previous, next, thickness);
                previous = next;
            }
        }
        private void Stroke(VertexHelper mesh, Vector2 from, Vector2 to, float thickness)
        {
            var rect = rectTransform.rect;
            from = rect.min + Vector2.Scale(from, rect.size);
            to = rect.min + Vector2.Scale(to, rect.size);
            var direction = (to - from).normalized;
            var normal = new Vector2(-direction.y, direction.x) * thickness * 0.5f;
            var index = mesh.currentVertCount;
            mesh.AddVert(from - normal, color, Vector2.zero);
            mesh.AddVert(from + normal, color, Vector2.zero);
            mesh.AddVert(to + normal, color, Vector2.zero);
            mesh.AddVert(to - normal, color, Vector2.zero);
            mesh.AddTriangle(index,index+1,index+2);
            mesh.AddTriangle(index,index+2,index+3);
        }
    }
}
