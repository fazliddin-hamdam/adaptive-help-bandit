using System.Globalization;
using AdaptiveMentor.Core;
using TMPro;
using UnityEngine;

/// <summary>Canlı KPI kartları (görev başarısı, süre, hata, ipucu, ustalık, bağımlılık)
/// ve beceri tahmini zaman çizelgesi.</summary>
public class KpiPanel : MonoBehaviour
{
    public TMP_Text[] values = new TMP_Text[6];    // büyük sayı
    public TMP_Text[] notes = new TMP_Text[6];     // altındaki kısa açıklama
    public LineChart chart;

    static readonly CultureInfo CI = CultureInfo.InvariantCulture;

    public void Show(MentorSession s)
    {
        int done = Mathf.Max(1, s.completed);
        float seconds = (float)s.totalTime * GameManager.SecondsPerUnit(s.Human);

        values[0].text = s.completed > 0 ? Percent(s.SuccessRate) : "-";
        notes[0].text = $"{s.successes}/{s.completed} senaryo başarılı";
        values[1].text = seconds.ToString("0", CI) + " sn";
        notes[1].text = $"senaryo başına {(seconds / done).ToString("0", CI)} sn";
        values[2].text = s.errors.ToString();
        notes[2].text = $"senaryo başına {(s.errors / (float)done).ToString("0.0", CI)}";
        values[3].text = s.hints.ToString();
        notes[3].text = $"{s.attempts} denemenin %{(s.attempts > 0 ? 100f * s.hints / s.attempts : 0):0}'i";
        values[4].text = s.Mastery.ToString("0.00", CI);
        notes[4].text = s.Human ? "BKT tahmini (ortalama)" : $"gerçek beceri {s.learner.MeanSkill().ToString("0.00", CI)}";
        values[5].text = Percent(s.Dependency);
        notes[5].text = "gereksiz yardım oranı";
    }

    /// <summary>Grafiği oturumun zaman çizelgesinden yeniden çizer.</summary>
    public void ShowChart(MentorSession s)
    {
        chart.estimate.Clear(); chart.truth.Clear(); chart.pointColors.Clear();
        foreach (var t in s.timeline)
        {
            chart.estimate.Add((float)t.masteryCat);                 // bu kategorideki beceri tahmini
            chart.pointColors.Add(Palette.Level[t.help]);
            if (!s.Human) chart.truth.Add((float)t.trueSkill);       // gizli gerçek beceri (yalnızca simülasyonda)
        }
        chart.Redraw();
    }

    static string Percent(double v) => "%" + (v * 100).ToString("0", CI);
}
