using TMPro;
using UnityEngine;

/// <summary>Sahnede yükselip kaybolan kısa yazı ("DOĞRU", "YANLIŞ", "Yağ ısındı"...).</summary>
public class FloatText : MonoBehaviour
{
    TextMeshPro tmp;
    float life = 1.4f, age;

    /// <summary>Verilen konumda yeni bir uçan yazı oluşturur.</summary>
    public static void Spawn(Vector3 position, string text, Color color, float size = 3.5f)
    {
        var go = new GameObject("UcanYazi", typeof(RectTransform));
        go.transform.position = position;
        var f = go.AddComponent<FloatText>();
        f.tmp = go.AddComponent<TextMeshPro>();
        f.tmp.text = text; f.tmp.color = color; f.tmp.fontSize = size;
        f.tmp.fontStyle = FontStyles.Bold;
        f.tmp.alignment = TextAlignmentOptions.Center;
        f.tmp.rectTransform.sizeDelta = new Vector2(5f, 1f);
        go.GetComponent<MeshRenderer>().sortingOrder = 50;
    }

    void Update()
    {
        age += Time.deltaTime;
        transform.position += Vector3.up * 0.6f * Time.deltaTime;            // yukarı süzül
        var c = tmp.color; c.a = 1f - age / life; tmp.color = c;              // yavaşça kaybol
        if (age >= life) Destroy(gameObject);
    }
}
