using AdaptiveMentor.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Sağ paneldeki "Görev" (senaryo, adım, seçenek butonları) ve "İnceleme" bölümleri.</summary>
public class InfoPanel : MonoBehaviour
{
    [Header("Görev")]
    public TMP_Text scenarioTitle, scenarioAlarm, objective, stepText, optionsHeader;
    public Button[] optionButtons = new Button[5];
    public TMP_Text[] optionTexts = new TMP_Text[5];

    [Header("İnceleme")]
    public TMP_Text inspectTitle, inspectBody;

    /// <summary>Senaryo ve adım bilgisini, seçenek butonlarını günceller.</summary>
    public void ShowTask(MentorSession s, AttemptPlan p, bool waitingHuman, AttemptResult last, string lastChosen)
    {
        var sc = s.Finished ? null : s.Current;
        if (sc != null)
        {
            scenarioTitle.text = $"{sc.index + 1}. {sc.title}";
            scenarioAlarm.text = $"{ScenarioBook.CategoryLabel(sc.category)}  ·  Alarm: {sc.alarm}";
            objective.text = sc.objective;
            stepText.text = $"Senaryo {s.pos + 1}/{s.order.Count}  ·  Adım {s.stepIdx + 1}/{s.steps.Count}  ·  bu adımda {s.wrong} yanlış";
        }
        else stepText.text = "Oturum tamamlandı.";

        bool show = p != null && !s.Finished;
        optionsHeader.text = !show ? "" : s.Human
            ? (waitingHuman ? "Doğru eylemi seç (ya da sahnede parçaya tıkla):" : "Eylem uygulanıyor...")
            : "Sentetik öğrencinin seçenekleri:";
        for (int i = 0; i < optionButtons.Length; i++)
        {
            bool on = show && i < p.options.Count;
            optionButtons[i].gameObject.SetActive(on);
            if (!on) continue;
            var o = p.options[i];
            optionTexts[i].text = $"{s.CompName(o.componentId)}: {o.text}";
            optionButtons[i].interactable = s.Human && waitingHuman;
            // son seçilen seçenek yeşil (doğru) ya da kırmızı (yanlış) görünsün
            var img = optionButtons[i].GetComponent<Image>();
            img.color = last != null && lastChosen == o.componentId ? (last.ok ? Palette.Repaired : Palette.Fault) * 0.8f
                                                                     : new Color(0.17f, 0.21f, 0.27f);
        }
    }

    public void ShowInspect(string title, string body)
    {
        inspectTitle.text = title;
        inspectBody.text = body;
    }
}
