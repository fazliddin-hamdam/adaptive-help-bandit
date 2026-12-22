using TMPro;
using UnityEngine;

/// <summary>Analog gösterge (manometre, termometre, ampermetre): ibreyi ve yazıyı hedef değere yumuşakça götürür.</summary>
public class Gauge : MonoBehaviour
{
    public Transform needlePivot;          // ibrenin döndüğü merkez (boş nesne)
    public TextMeshPro valueText;          // ör. "160 bar"
    public float maxValue = 250f;
    public string unit = "bar";
    public float target;                   // GameManager bu değeri değiştirir

    float shown;

    void Update()
    {
        shown = Mathf.Lerp(shown, target, 3f * Time.deltaTime);
        float k = Mathf.Clamp01(shown / maxValue);              // 0..1
        needlePivot.localEulerAngles = new Vector3(0, 0, 120f - 240f * k);   // 0 -> sol, max -> sağ
        valueText.text = Mathf.RoundToInt(shown) + " " + unit;
    }
}
