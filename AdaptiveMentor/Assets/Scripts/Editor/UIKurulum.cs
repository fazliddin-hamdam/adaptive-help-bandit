using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Editör aracı (oyunda çalışmaz): menüden "Adaptive Mentor → Arayüzü ve GameManager'ı kur".
/// Canvas, üst kontrol çubuğu, sağ panel (ayarlar, görev, mentör kararı, inceleme), alt panel (robot mentör,
/// KPI kartları, grafik) ve sonuç penceresini kurar; butonları GameManager fonksiyonlarına bağlar.
/// Butonların bağlantıları Inspector'daki On Click listesinde görünür. Tekrar çalıştırılırsa yeniden kurar.</summary>
public static class UIKurulum
{
    static Sprite panel, square;
    static readonly Color Koyu = Hex("10151C"), Panel = Hex("161D26"), Kart = Hex("0F141B"), Soluk = Hex("B9C3CF"), Beyaz = Hex("E6EBF1");

    [MenuItem("Adaptive Mentor/Arayüzü ve GameManager'ı kur")]
    static void Kur()
    {
        panel = Load("Assets/Sprites/9Sliced.png");
        square = Load("Assets/Sprites/Square.png");
        foreach (var ad in new[] { "Arayuz", "GameManager" }) { var eski = GameObject.Find(ad); if (eski) Undo.DestroyObjectImmediate(eski); }

        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        Undo.RegisterCreatedObjectUndo(gm.gameObject, "GameManager");
        EventSystemKur();

        var canvasGo = new GameObject("Arayuz", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGo, "Arayuz");
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var canvas = canvasGo.transform;

        // kameranın Viewport Rect'iyle aynı oranlar: oyun alanı sol üst %76 × %70
        UstCubuk(Bolge(canvas, "UstCubuk", 0, 0.94f, 1, 1, Koyu), gm);
        SagPanel(Bolge(canvas, "SagPanel", 0.76f, 0, 1, 0.94f, Panel), gm);
        AltPanel(Bolge(canvas, "AltPanel", 0, 0, 0.76f, 0.24f, Panel), gm);
        SonucPenceresi(canvas, gm);

        EditorUtility.SetDirty(gm);
        EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
        Debug.Log("Arayüz ve GameManager kuruldu. Kaydetmek için Ctrl+S.");
    }

    // ================================================================== bölümler
    static void UstCubuk(Transform p, GameManager gm)
    {
        Yazi(p, "Baslik", "ADAPTİF AI MENTÖR", 24, Beyaz, 18, 8, 400, 30, TextAlignmentOptions.Left, true);
        Yazi(p, "AltBaslik", "Hidrolik pres arıza giderme eğitimi", 13, Soluk, 18, 38, 440, 20);
        Dugme(p, "Başlat", 470, 12, 110, 42, Hex("1F6F43"), gm.OnStart);
        gm.pauseButtonText = Dugme(p, "Duraklat", 588, 12, 120, 42, Hex("2A3442"), gm.OnPause).GetComponentInChildren<TMP_Text>();
        Dugme(p, "Adım", 716, 12, 90, 42, Hex("2A3442"), gm.OnStep);
        Dugme(p, "Sıfırla", 814, 12, 100, 42, Hex("5A2A2E"), gm.OnReset);
        Yazi(p, "HizYazi", "HIZ", 14, Soluk, 928, 12, 44, 42, TextAlignmentOptions.Center, true);
        int[] hizlar = { 1, 2, 4, 8 };
        for (int i = 0; i < hizlar.Length; i++)
        {
            var b = Dugme(p, hizlar[i] + "x", 976 + i * 58, 12, 52, 42, Hex("2A3442"), null);
            UnityEventTools.AddIntPersistentListener(b.onClick, gm.SetSpeed, hizlar[i]);
        }
        gm.statusText = Yazi(p, "Durum", "HAZIR", 16, Beyaz, 1220, 12, 560, 42, TextAlignmentOptions.Right, true);
        Dugme(p, "Çıkış (Esc)", 1796, 12, 108, 42, Hex("3A2026"), gm.Quit);
    }

    static void SagPanel(Transform p, GameManager gm)
    {
        Baslik(p, "AYARLAR", 12);
        string[] etiketler = { "Senaryo", "Zorluk", "Öğrenen", "Politika" };
        var menuler = new TMP_Dropdown[4];
        for (int i = 0; i < 4; i++)
        {
            Yazi(p, "Etiket_" + etiketler[i], etiketler[i], 15, Soluk, 16, 36 + i * 38, 100, 32, TextAlignmentOptions.Left);
            menuler[i] = Menu(p, etiketler[i], 120, 36 + i * 38, 325, 32);
        }
        gm.scenarioMenu = menuler[0]; gm.difficultyMenu = menuler[1]; gm.learnerMenu = menuler[2]; gm.policyMenu = menuler[3];
        UnityEventTools.AddPersistentListener(gm.scenarioMenu.onValueChanged, gm.SetScenario);
        UnityEventTools.AddPersistentListener(gm.difficultyMenu.onValueChanged, gm.SetDifficulty);
        UnityEventTools.AddPersistentListener(gm.learnerMenu.onValueChanged, gm.SetLearner);
        UnityEventTools.AddPersistentListener(gm.policyMenu.onValueChanged, gm.SetPolicy);
        gm.onlineToggle = Secim(p, "Çevrimiçi öğrenme", 16, 190, 429, 30);
        UnityEventTools.AddPersistentListener(gm.onlineToggle.onValueChanged, gm.SetOnline);
        Dugme(p, "Mentörü eğit", 16, 228, 210, 38, Hex("3B3260"), gm.OnTrain, 15);
        Dugme(p, "Toplu değerlendirme", 234, 228, 211, 38, Hex("2B3F5C"), gm.OnBatch, 15);

        var info = p.gameObject.AddComponent<InfoPanel>();
        gm.infoPanel = info;
        Cizgi(p, 278); Baslik(p, "GÖREV", 284);
        info.scenarioTitle = Yazi(p, "SenaryoAdi", "", 20, Beyaz, 16, 306, 429, 28, TextAlignmentOptions.Left, true);
        info.scenarioAlarm = Yazi(p, "SenaryoAlarm", "", 14, Palette.Warning, 16, 336, 429, 22);
        info.objective = Yazi(p, "Hedef", "", 14, Soluk, 16, 360, 429, 46, TextAlignmentOptions.TopLeft);
        info.stepText = Yazi(p, "Adim", "", 14, Beyaz, 16, 408, 429, 22, TextAlignmentOptions.Left, true);
        info.optionsHeader = Yazi(p, "SecenekBaslik", "", 13, Soluk, 16, 432, 429, 20);
        for (int i = 0; i < 5; i++)
        {
            var b = Dugme(p, "Seçenek " + (i + 1), 16, 454 + i * 36, 429, 32, Hex("2B3645"), null, 14);
            UnityEventTools.AddIntPersistentListener(b.onClick, gm.OnOption, i);
            info.optionButtons[i] = b;
            info.optionTexts[i] = b.GetComponentInChildren<TMP_Text>();
            info.optionTexts[i].alignment = TextAlignmentOptions.MidlineLeft;
            info.optionTexts[i].margin = new Vector4(10, 0, 6, 0);
        }

        var mentor = p.gameObject.AddComponent<MentorPanel>();
        gm.mentorPanel = mentor;
        Cizgi(p, 646); Baslik(p, "MENTÖR KARARI", 652);
        mentor.policyText = Yazi(p, "Politika", "", 15, Hex("3FA7FF"), 16, 674, 429, 22, TextAlignmentOptions.Left, true);
        string[] kollar = { "0 Yardım yok", "1 İpucu", "2 Açıklayıcı ipucu", "3 Doğrudan yönlendirme" };
        for (int a = 0; a < 4; a++)
        {
            int y = 700 + a * 28;
            Yazi(p, "Kol" + a, kollar[a], 14, Beyaz, 16, y, 170, 24);
            Kutu(p, "KolZemin" + a, 190, y + 6, 180, 12, Kart, square);
            var dolgu = Kutu(p, "KolCubuk" + a, 190, y + 6, 180, 12, Palette.Level[a], square);
            dolgu.type = Image.Type.Filled; dolgu.fillMethod = Image.FillMethod.Horizontal; dolgu.fillAmount = 0;
            mentor.armBars[a] = dolgu;
            mentor.armValues[a] = Yazi(p, "KolDeger" + a, "", 14, Beyaz, 376, y, 70, 24, TextAlignmentOptions.Right);
        }
        mentor.reasonText = Yazi(p, "Gerekce", "", 13, Beyaz, 16, 816, 429, 54, TextAlignmentOptions.TopLeft);

        Cizgi(p, 876); Baslik(p, "İNCELEME (sahnede bir nesneye tıkla)", 882);
        info.inspectTitle = Yazi(p, "IncelemeBaslik", "", 16, Beyaz, 16, 904, 429, 24, TextAlignmentOptions.Left, true);
        info.inspectBody = Yazi(p, "IncelemeMetin", "", 13, Beyaz, 16, 930, 429, 80, TextAlignmentOptions.TopLeft);
    }

    static void AltPanel(Transform p, GameManager gm)
    {
        var mentor = gm.mentorPanel;
        string r = "Assets/Art/Kenney/Robot/robot_";
        mentor.idle = Load(r + "idle.png"); mentor.think = Load(r + "think.png"); mentor.talk = Load(r + "talk.png"); mentor.cheer = Load(r + "cheer0.png");
        var robot = Kutu(p, "Robot", 16, 28, 150, 200, Color.white, mentor.idle);
        robot.type = Image.Type.Simple; robot.preserveAspect = true; robot.raycastTarget = true;
        var robotBtn = robot.gameObject.AddComponent<Button>();
        robotBtn.transition = Selectable.Transition.None;
        UnityEventTools.AddPersistentListener(robotBtn.onClick, gm.SelectMentor);
        mentor.robot = robot;

        Kutu(p, "Balon", 180, 18, 520, 224, Kart, panel);
        mentor.bubbleStripe = Kutu(p, "BalonSerit", 180, 18, 8, 224, Palette.Level[0], square);
        mentor.bubbleTitle = Yazi(p, "BalonBaslik", "MENTÖR", 17, Soluk, 204, 30, 480, 26, TextAlignmentOptions.Left, true);
        mentor.bubbleText = Yazi(p, "BalonMetin", "", 19, Beyaz, 204, 62, 480, 170, TextAlignmentOptions.TopLeft);

        var kpi = p.gameObject.AddComponent<KpiPanel>();
        gm.kpiPanel = kpi;
        string[] adlar = { "GÖREV BAŞARISI", "TAMAMLAMA SÜRESİ", "HATA SAYISI", "KULLANILAN İPUCU", "TAHMİNİ USTALIK", "YARDIMA BAĞIMLILIK" };
        for (int i = 0; i < 6; i++)
        {
            int x = 716 + (i % 3) * 176, y = 18 + (i / 3) * 116;
            Kutu(p, "Kart" + i, x, y, 168, 108, Kart, panel);
            Yazi(p, "KartAd" + i, adlar[i], 12, Soluk, x + 12, y + 8, 150, 20, TextAlignmentOptions.Left, true);
            kpi.values[i] = Yazi(p, "KartDeger" + i, "-", 32, Beyaz, x + 12, y + 30, 150, 42, TextAlignmentOptions.Left, true);
            kpi.notes[i] = Yazi(p, "KartNot" + i, "", 12, Soluk, x + 12, y + 76, 150, 24);
        }

        Kutu(p, "GrafikZemin", 1250, 18, 195, 224, Kart, panel);
        Yazi(p, "GrafikBaslik", "BECERİ TAHMİNİ", 12, Soluk, 1260, 24, 180, 20, TextAlignmentOptions.Left, true);
        var g = new GameObject("Grafik", typeof(RectTransform), typeof(CanvasRenderer));
        g.transform.SetParent(p, false);
        Yerlestir((RectTransform)g.transform, 1260, 50, 175, 160);
        kpi.chart = g.AddComponent<LineChart>();
        kpi.chart.raycastTarget = false;
        Yazi(p, "GrafikNot", "<color=#3FA7FF>—</color> tahmin  <color=#9AA4B0>—</color> gerçek", 11, Soluk, 1260, 214, 180, 20);
    }

    static void SonucPenceresi(Transform canvas, GameManager gm)
    {
        var kok = Bolge(canvas, "SonucPenceresi", 0, 0, 1, 1, new Color(0, 0, 0, 0.65f));
        var res = kok.gameObject.AddComponent<ResultPanel>();
        gm.resultPanel = res;
        var pencere = new GameObject("Pencere", typeof(RectTransform), typeof(Image));
        pencere.transform.SetParent(kok, false);
        var rt = (RectTransform)pencere.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1100, 700);
        var im = pencere.GetComponent<Image>(); im.sprite = panel; im.type = Image.Type.Sliced; im.color = Panel;
        var w = pencere.transform;
        res.title = Yazi(w, "Baslik", "", 30, Beyaz, 30, 24, 1040, 44, TextAlignmentOptions.Left, true);
        res.body = Yazi(w, "Icerik", "", 18, Beyaz, 30, 80, 1040, 480, TextAlignmentOptions.TopLeft);
        res.footer = Yazi(w, "Alt", "", 13, Soluk, 30, 570, 1040, 60, TextAlignmentOptions.TopLeft);
        Dugme(w, "Kapat", 30, 640, 160, 44, Hex("2A3442"), gm.CloseResult);
        Dugme(w, "Log klasörünü aç", 200, 640, 220, 44, Hex("2B3F5C"), gm.OpenLogFolder);
        kok.gameObject.SetActive(false);
    }

    // ================================================================== küçük yardımcılar
    /// <summary>Ekranın bir oranını kaplayan arka planlı bölge (anchor ile).</summary>
    static Transform Bolge(Transform parent, string ad, float x0, float y0, float x1, float y1, Color renk)
    {
        var go = new GameObject(ad, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var im = go.GetComponent<Image>(); im.sprite = square; im.color = renk;
        return go.transform;
    }

    /// <summary>Sol üst köşeye göre piksel konumu (1920×1080 referansında).</summary>
    static void Yerlestir(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    static Image Kutu(Transform p, string ad, float x, float y, float w, float h, Color renk, Sprite sp)
    {
        var go = new GameObject(ad, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(p, false);
        Yerlestir((RectTransform)go.transform, x, y, w, h);
        var im = go.GetComponent<Image>();
        im.sprite = sp; im.color = renk; im.raycastTarget = false;
        if (sp == panel) { im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 4; }
        return im;
    }

    static TMP_Text Yazi(Transform p, string ad, string metin, float boyut, Color renk, float x, float y, float w, float h,
                         TextAlignmentOptions hiza = TextAlignmentOptions.Left, bool kalin = false)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.transform.SetParent(p, false);
        Yerlestir((RectTransform)go.transform, x, y, w, h);
        var t = go.AddComponent<TextMeshProUGUI>();
        boyut = Okunur(boyut);
        t.text = metin; t.fontSize = boyut; t.color = renk; t.alignment = hiza; t.raycastTarget = false;
        t.enableAutoSizing = true; t.fontSizeMax = boyut; t.fontSizeMin = boyut - 4;   // sığmazsa biraz küçülür
        if (kalin) t.fontStyle = FontStyles.Bold;
        return t;
    }

    static Button Dugme(Transform p, string metin, float x, float y, float w, float h, Color renk, UnityAction tik, float boyut = 16)
    {
        var im = Kutu(p, "Dugme_" + metin, x, y, w, h, renk, panel);
        im.raycastTarget = true;
        var b = im.gameObject.AddComponent<Button>();
        b.targetGraphic = im;
        if (tik != null) UnityEventTools.AddPersistentListener(b.onClick, tik);
        var t = Yazi(im.transform, "Yazi", metin, boyut, Beyaz, 0, 0, w, h, TextAlignmentOptions.Center, true);
        return b;
    }

    static TMP_Dropdown Menu(Transform p, string ad, float x, float y, float w, float h)
    {
        var res = new TMP_DefaultControls.Resources
        {
            standard = Builtin("UI/Skin/UISprite.psd"), background = Builtin("UI/Skin/Background.psd"),
            inputField = Builtin("UI/Skin/InputFieldBackground.psd"), knob = Builtin("UI/Skin/Knob.psd"),
            checkmark = Builtin("UI/Skin/Checkmark.psd"), dropdown = Builtin("UI/Skin/DropdownArrow.psd"), mask = Builtin("UI/Skin/UIMask.psd"),
        };
        var go = TMP_DefaultControls.CreateDropdown(res);
        go.name = "Menu_" + ad;
        go.transform.SetParent(p, false);
        Yerlestir((RectTransform)go.transform, x, y, w, h);
        var dd = go.GetComponent<TMP_Dropdown>();
        dd.captionText.fontSize = Okunur(15);
        dd.itemText.fontSize = Okunur(15);
        ((RectTransform)dd.template).sizeDelta = new Vector2(0, 300);    // açılır liste yüksekliği
        return dd;
    }

    static Toggle Secim(Transform p, string metin, float x, float y, float w, float h)
    {
        var kok = new GameObject("Secim_Cevrimici", typeof(RectTransform));
        kok.transform.SetParent(p, false);
        Yerlestir((RectTransform)kok.transform, x, y, w, h);
        var kutu = Kutu(kok.transform, "Kutu", 0, 4, 22, 22, Hex("2A3442"), panel); kutu.raycastTarget = true;
        var isaret = Kutu(kutu.transform, "Isaret", 4, 4, 14, 14, Palette.Repaired, square);
        Yazi(kok.transform, "Yazi", metin, 13, Beyaz, 30, 0, w - 30, h);
        var tg = kok.AddComponent<Toggle>();
        tg.targetGraphic = kutu; tg.graphic = isaret; tg.isOn = false;
        return tg;
    }

    static void Baslik(Transform p, string metin, float y) => Yazi(p, "Baslik_" + metin, metin, 14, Soluk, 16, y, 429, 20, TextAlignmentOptions.Left, true);
    static void Cizgi(Transform p, float y) => Kutu(p, "Ayirac", 16, y, 429, 1, Hex("2C3644"), square);

    static void EventSystemKur()
    {
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem", typeof(EventSystem));
        var modul = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        if (modul != null) es.AddComponent(modul); else es.AddComponent<StandaloneInputModule>();
        Undo.RegisterCreatedObjectUndo(es, "EventSystem");
    }

    /// <summary>Okunabilirlik: en küçük yazılar 5, orta boy 3, büyükler 2 punto büyütülür.</summary>
    static float Okunur(float boyut) => boyut <= 13 ? boyut + 5 : boyut < 20 ? boyut + 3 : boyut + 2;

    static Sprite Load(string yol) => AssetDatabase.LoadAllAssetsAtPath(yol).OfType<Sprite>().FirstOrDefault();
    static Sprite Builtin(string ad) => AssetDatabase.GetBuiltinExtraResource<Sprite>(ad);
    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
}
