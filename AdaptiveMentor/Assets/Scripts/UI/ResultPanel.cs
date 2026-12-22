using TMPro;
using UnityEngine;

/// <summary>Ekranın ortasında açılan sonuç penceresi: oturum özeti, eğitim eğrisi, toplu değerlendirme tablosu.</summary>
public class ResultPanel : MonoBehaviour
{
    public TMP_Text title, body, footer;

    public void Show(string titleText, string bodyText, string footerText = "")
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();          // diğer panellerin üstünde görünsün
        title.text = titleText;
        body.text = bodyText;
        footer.text = footerText;
    }

    public void Hide() { gameObject.SetActive(false); }
}
