using System.Globalization;
using AdaptiveMentor.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Mentörün görünen yüzü: robot karakter + konuşma balonu (alt panel)
/// ve "Mentör kararı" bölümü (sağ panel): 4 kolun puanı ve kararın gerekçesi.</summary>
public class MentorPanel : MonoBehaviour
{
    [Header("Robot ve konuşma balonu")]
    public Image robot;
    public Sprite idle, think, talk, cheer;
    public Image bubbleStripe;             // balonun solundaki renkli şerit (yardım seviyesinin rengi)
    public TMP_Text bubbleTitle, bubbleText;

    [Header("Mentör kararı")]
    public TMP_Text policyText, reasonText;
    public Image[] armBars = new Image[4];   // Image.Type = Filled; fillAmount = puan
    public TMP_Text[] armValues = new TMP_Text[4];

    static readonly CultureInfo CI = CultureInfo.InvariantCulture;

    /// <summary>Yeni oturumda paneli temizler.</summary>
    public void Clear(HelpPolicy policy)
    {
        robot.sprite = idle;
        bubbleStripe.color = Palette.Level[0];
        bubbleTitle.text = "MENTÖR";
        bubbleText.text = "Hazırım. Başlat'a bas; her denemeden önce oyuncu modeline bakıp ne kadar yardım edeceğime karar vereceğim.";
        policyText.text = policy.Label;
        reasonText.text = "";
        for (int a = 0; a < 4; a++) { armBars[a].fillAmount = 0; armValues[a].text = ""; }
    }

    /// <summary>Mentörün bir denemeden önceki kararını gösterir.</summary>
    public void ShowDecision(AttemptPlan p, HelpPolicy policy)
    {
        int h = p.help;
        robot.sprite = h == 0 ? think : talk;
        bubbleStripe.color = Palette.Level[h];
        bubbleTitle.text = $"MENTÖR · Seviye {h}: {MentorSession.LevelNames[h]}";
        bubbleTitle.color = Palette.Level[h];
        bubbleText.text = p.hintText;
        policyText.text = policy.Label;
        reasonText.text = "<b>Gerekçe:</b> " + p.reason;

        if (p.scores == null)                                    // kural tabanlı politika: puan yok
        {
            for (int a = 0; a < 4; a++) { armBars[a].fillAmount = a == h ? 1 : 0; armValues[a].text = a == h ? "kural" : "-"; }
            return;
        }
        // puanları 0.1..1 aralığına ölçekle (en düşük kol kısa, en yüksek kol tam çubuk)
        double lo = p.scores[0], hi = p.scores[0];
        foreach (var s in p.scores) { if (s < lo) lo = s; if (s > hi) hi = s; }
        for (int a = 0; a < 4; a++)
        {
            armBars[a].fillAmount = hi - lo > 1e-9 ? 0.1f + 0.9f * (float)((p.scores[a] - lo) / (hi - lo)) : 0.5f;
            armBars[a].color = a == h ? Palette.Level[a] : Palette.Level[a] * new Color(1, 1, 1, 0.45f);
            armValues[a].text = p.scores[a].ToString("0.00", CI);
        }
    }

    public void Cheer() { robot.sprite = cheer; }
}
