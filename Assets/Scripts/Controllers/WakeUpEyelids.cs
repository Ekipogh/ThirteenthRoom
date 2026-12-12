using UnityEngine;
using UnityEngine.UI;

// A curved horizontal aperture; no textures or render-pipeline dependencies.
public class WakeUpEyelids : MaskableGraphic
{
    public float Openness { get; private set; }
    public void SetOpenness(float value) { Openness = Mathf.Clamp01(value); SetVerticesDirty(); }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        const int segments = 48;
        for (int i = 0; i < segments; i++)
        {
            float a = i / (float)segments, b = (i + 1) / (float)segments;
            float ya = Opening(a) * r.height * .5f, yb = Opening(b) * r.height * .5f;
            float xa = Mathf.Lerp(r.xMin, r.xMax, a), xb = Mathf.Lerp(r.xMin, r.xMax, b);
            Quad(mesh, new Vector2(xa, r.yMax), new Vector2(xb, r.yMax), new Vector2(xb, r.center.y + yb), new Vector2(xa, r.center.y + ya));
            Quad(mesh, new Vector2(xa, r.center.y - ya), new Vector2(xb, r.center.y - yb), new Vector2(xb, r.yMin), new Vector2(xa, r.yMin));
        }
    }
    float Opening(float x) => Openness >= .999f ? 1f : Mathf.Clamp01(Openness * 1.8f - Mathf.Pow(2f * x - 1f, 2f) * .75f);
    void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        int n = mesh.currentVertCount;
        mesh.AddVert(a, Color.black, Vector2.zero); mesh.AddVert(b, Color.black, Vector2.zero);
        mesh.AddVert(c, Color.black, Vector2.zero); mesh.AddVert(d, Color.black, Vector2.zero);
        mesh.AddTriangle(n, n + 1, n + 2); mesh.AddTriangle(n, n + 2, n + 3);
    }
}
