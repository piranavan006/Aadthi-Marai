using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class AadthiMountainMapGraphic : MaskableGraphic
{
    public AadthiMapData data;
    public bool paper;
    public Vector3[] route;
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear(); if (!data) return;
        var rect = rectTransform.rect;
        Vector2 P(float x, float z) { var uv = data.WorldToUV(new Vector3(x, 0, z)); return new Vector2(rect.xMin + uv.x * rect.width, rect.yMin + uv.y * rect.height); }
        void Tri(Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int i = vh.currentVertCount; vh.AddVert(a, tint, Vector2.zero); vh.AddVert(b, tint, Vector2.zero); vh.AddVert(c, tint, Vector2.zero); vh.AddTriangle(i, i + 1, i + 2);
        }
        void Strip(Vector2 a, Vector2 b, float width, Color tint)
        {
            var n = new Vector2(-(b - a).y, (b - a).x).normalized * width * .5f;
            Tri(a - n, a + n, b + n, tint); Tri(a - n, b + n, b - n, tint);
        }
        Color ground = paper ? new Color(.47f,.43f,.32f,.82f) : new Color(.24f,.28f,.24f,.95f);
        var a = P(-780, 98); var b = P(140, 98); var c = P(140, 182); var d = P(-780, 182);
        Tri(a, b, c, ground); Tri(a, c, d, ground);
        Color rock = paper ? new Color(.28f,.29f,.22f,.8f) : new Color(.60f,.62f,.48f,.85f);
        for (float x = -750; x < 130; x += 80)
        {
            if (x > -320 && x < -190) continue;
            Tri(P(x - 22, 118), P(x, 165), P(x + 24, 118), rock);
            Strip(P(x, 165), P(x, 135), .8f, ground);
        }
        if (route == null) return;
        Color path = paper ? new Color(.34f,.25f,.12f,1) : new Color(.92f,.78f,.43f,1);
        for (int i = 1; i < route.Length; i++) Strip(P(route[i - 1].x, route[i - 1].z), P(route[i].x, route[i].z), 2.2f, path);
    }
}
