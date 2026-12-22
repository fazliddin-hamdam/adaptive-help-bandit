using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Arayüzde basit çizgi grafiği (beceri tahmini zaman çizelgesi).
/// Değerler 0..1 aralığında; her nokta yardım seviyesinin rengiyle çizilir.</summary>
[RequireComponent(typeof(CanvasRenderer))]                  // arayüzde çizilebilmek için gerekli
public class LineChart : MaskableGraphic
{
    public readonly List<float> estimate = new List<float>();   // mentörün beceri tahmini (BKT)
    public readonly List<float> truth = new List<float>();      // sentetik öğrencinin gizli gerçek becerisi
    public readonly List<Color> pointColors = new List<Color>();
    public int maxPoints = 60;                                  // son 60 deneme gösterilir

    public void Redraw() => SetVerticesDirty();

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        for (int g = 0; g <= 4; g++)                            // yatay kılavuz çizgileri: 0, .25, .5, .75, 1
        {
            float y = r.yMin + r.height * g / 4f;
            Quad(vh, new Vector2(r.xMin, y - 0.5f), new Vector2(r.xMax, y + 0.5f), new Color(1, 1, 1, 0.08f));
        }
        DrawLine(vh, r, truth, new Color(0.6f, 0.64f, 0.69f), 1.5f, false);
        DrawLine(vh, r, estimate, new Color(0.25f, 0.65f, 1f), 2.5f, true);
    }

    void DrawLine(VertexHelper vh, Rect r, List<float> values, Color color, float width, bool points)
    {
        int n = values.Count;
        if (n == 0) return;
        int start = Mathf.Max(0, n - maxPoints);
        float dx = r.width / Mathf.Max(1, Mathf.Max(n - start, 20) - 1);     // noktalar kutuyu soldan sağa doldursun
        Vector2 P(int i) => new Vector2(r.xMin + (i - start) * dx, r.yMin + Mathf.Clamp01(values[i]) * r.height);
        for (int i = start + 1; i < n; i++) Segment(vh, P(i - 1), P(i), width, color);
        if (!points) return;
        for (int i = start; i < n; i++)
        {
            var c = i < pointColors.Count ? pointColors[i] : color;
            Quad(vh, P(i) - new Vector2(3, 3), P(i) + new Vector2(3, 3), c);
        }
    }

    static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Color c)
    {
        int i = vh.currentVertCount;
        vh.AddVert(new Vector3(a.x, a.y), c, Vector2.zero);
        vh.AddVert(new Vector3(a.x, b.y), c, Vector2.zero);
        vh.AddVert(new Vector3(b.x, b.y), c, Vector2.zero);
        vh.AddVert(new Vector3(b.x, a.y), c, Vector2.zero);
        vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
    }

    static void Segment(VertexHelper vh, Vector2 a, Vector2 b, float w, Color c)
    {
        Vector2 d = b - a;
        if (d.sqrMagnitude < 1e-6f) return;
        Vector2 n = new Vector2(-d.y, d.x).normalized * (w * 0.5f);
        int i = vh.currentVertCount;
        vh.AddVert(a - n, c, Vector2.zero); vh.AddVert(a + n, c, Vector2.zero);
        vh.AddVert(b + n, c, Vector2.zero); vh.AddVert(b - n, c, Vector2.zero);
        vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
    }
}
