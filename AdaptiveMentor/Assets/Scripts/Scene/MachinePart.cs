using System;
using UnityEngine;

/// <summary>Sahnedeki bir makine parçası (pompa, valf, sensör...).
/// Durumuna göre renk değiştirir; üzerine tıklanınca haber verir.</summary>
[RequireComponent(typeof(BoxCollider2D))]
public class MachinePart : MonoBehaviour
{
    public enum State { Normal, Warning, Fault, Repaired }

    [Header("Kimlik")]
    public string partId;                  // scenarios.json içindeki id, ör. "pompa"

    [Header("Görsel parçalar")]
    public SpriteRenderer body;            // parçanın gövdesi
    public SpriteRenderer outline;         // gövdenin arkasındaki biraz büyük kopya (vurgulama çerçevesi)

    [Header("Durum")]
    public State state = State.Normal;
    public bool hinted;                    // mentör ipucu bu parçayı gösteriyor mu?

    public static event Action<MachinePart> Clicked;   // GameManager dinler

    [HideInInspector] public bool hover;   // fare üstünde mi? (PartPicker yazar)

    Color baseColor;                       // sahnede verdiğin renk
    Vector3 baseScale;                     // sahnede verdiğin boyut

    void Awake()
    {
        baseColor = body.color;
        baseScale = transform.localScale;
        FitToBody();                       // oyun başlarken çerçeve ve tıklama alanı gövdeye uysun
    }

    void Update()
    {
        float blink = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);   // 0..1 arası yanıp sönme

        // 1) gövde rengi: durumu gösterir
        switch (state)
        {
            case State.Warning:  body.color = Color.Lerp(baseColor, Palette.Warning, 0.6f); break;
            case State.Fault:    body.color = Color.Lerp(Palette.Fault, baseColor, blink * 0.5f); break;
            case State.Repaired: body.color = Color.Lerp(baseColor, Palette.Repaired, 0.6f); break;
            default:             body.color = baseColor; break;
        }

        // 2) çerçeve: fare üstündeyse beyaz, mentör ipucuysa yanıp sönen turkuaz
        if (outline != null)
        {
            if (hover)       outline.color = Color.white;
            else if (hinted) outline.color = Color.Lerp(Palette.Hint, Color.white, blink * 0.4f);
            else             outline.color = Color.clear;
        }

        // 3) fare üstündeyken hafifçe büyü
        float scale = hover ? 1.05f : 1f;
        transform.localScale = Vector3.Lerp(transform.localScale, baseScale * scale, 10f * Time.deltaTime);
    }

    /// <summary>Çerçeveyi ve tıklama alanını gövdenin boyutuna eşitler.</summary>
    void FitToBody()
    {
        if (this == null || body == null || body.drawMode == SpriteDrawMode.Simple) return;
        if (outline != null) outline.size = body.size + new Vector2(0.15f, 0.15f);
        var box = GetComponent<BoxCollider2D>();
        box.size = body.size;
        box.offset = body.transform.localPosition;
    }

#if UNITY_EDITOR
    /// <summary>Editörde Inspector'da bir değer değişince de uydur (Unity yükleme bitince çalıştırır).</summary>
    void OnValidate() { UnityEditor.EditorApplication.delayCall += FitToBody; }
#endif

    /// <summary>PartPicker, parçaya tıklanınca bunu çağırır.</summary>
    public void Click() { Clicked?.Invoke(this); }
}

/// <summary>Projede kullanılan durum renkleri (tek yerde).</summary>
public static class Palette
{
    public static readonly Color Warning  = new Color(0.95f, 0.69f, 0.20f);   // sarı: belirti
    public static readonly Color Fault    = new Color(0.90f, 0.28f, 0.30f);   // kırmızı: arıza
    public static readonly Color Repaired = new Color(0.22f, 0.76f, 0.45f);   // yeşil: onarıldı
    public static readonly Color Hint     = new Color(0.31f, 0.82f, 0.91f);   // turkuaz: mentör ipucu
    public static readonly Color[] Level =                                    // yardım seviyeleri 0..3
    {
        new Color(0.42f, 0.46f, 0.52f), new Color(0.31f, 0.82f, 0.91f),
        new Color(0.95f, 0.69f, 0.20f), new Color(0.94f, 0.44f, 0.23f),
    };
}
