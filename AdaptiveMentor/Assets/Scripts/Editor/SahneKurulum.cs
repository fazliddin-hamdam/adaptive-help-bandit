using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Editör aracı (oyunda çalışmaz): menüden "Adaptive Mentor → Göstergeler, borular ve teknisyeni kur".
/// 3 analog gösterge, hidrolik borular, elektrik kabloları, pres gövdesi ve Kenney teknisyenini sahneye ekler.
/// Tekrar çalıştırılırsa eskilerini silip yeniden kurar. Ctrl+Z ile geri alınabilir.</summary>
public static class SahneKurulum
{
    [MenuItem("Adaptive Mentor/Göstergeler, borular ve teknisyeni kur")]
    static void Kur()
    {
        KenneyAyarla();
        var makine = GameObject.Find("Makine") ?? new GameObject("Makine");
        Gostergeler(makine.transform);
        Borular();
        Teknisyen();
        EditorSceneManager.MarkSceneDirty(makine.scene);
        Debug.Log("Göstergeler, borular, pres gövdesi ve teknisyen kuruldu. Kaydetmek için Ctrl+S.");
    }

    // ------------------------------------------------------------------ göstergeler
    static void Gostergeler(Transform makine)
    {
        Gosterge(makine, "Gosterge_Basinc",   "g_basinc",   -7.2f, "Manometre",        250, "bar", 160);
        Gosterge(makine, "Gosterge_Sicaklik", "g_sicaklik", -5.4f, "Termometre", 100, "°C",  45);
        Gosterge(makine, "Gosterge_Akim",     "g_akim",     -3.6f, "Ampermetre",        50, "A",   22);
    }

    static void Gosterge(Transform makine, string ad, string id, float x, string etiket, float max, string birim, float normal)
    {
        var kok = Yeni(ad, makine, new Vector2(x, 4.4f));
        var circle = Sprite("Assets/Sprites/Circle.png");
        var square = Sprite("Assets/Sprites/Square.png");

        var cerceve = Sr(kok, "Cerceve", circle, new Color(1, 1, 1, 0), Vector2.zero, Vector2.one * 1.65f, 9);
        var govde   = Sr(kok, "Govde",   circle, Hex("3A4553"),         Vector2.zero, Vector2.one * 1.5f, 10);
        Sr(kok, "Kadran", circle, Hex("E9EDF2"), Vector2.zero, Vector2.one * 1.25f, 11);
        for (int i = 0; i <= 8; i++)                                   // 9 çentik: -120°..+120°
        {
            float aci = 120 - i * 30;
            var pos = (Vector2)(Quaternion.Euler(0, 0, aci) * Vector3.up) * 0.5f;
            var c = Sr(kok, "Centik", square, i >= 7 ? Hex("E5484D") : Hex("39424E"), pos, new Vector2(0.04f, 0.13f), 12);
            c.transform.localRotation = Quaternion.Euler(0, 0, aci);
        }
        var pivot = new GameObject("IbreMerkezi").transform;
        pivot.SetParent(kok, false);
        Sr(pivot, "Ibre", square, Hex("E5484D"), new Vector2(0, 0.24f), new Vector2(0.07f, 0.55f), 13);
        Sr(kok, "Gobek", circle, Hex("39424E"), Vector2.zero, Vector2.one * 0.14f, 14);
        var deger = Yazi(kok, "Deger", normal + " " + birim, new Vector2(0, -0.32f), 2.2f, Hex("1B222C"), 14);
        Yazi(kok, "Etiket", etiket, new Vector2(0, -1.0f), 2.4f, Color.white, 12);

        var gauge = kok.gameObject.AddComponent<Gauge>();
        gauge.needlePivot = pivot; gauge.valueText = deger; gauge.maxValue = max; gauge.unit = birim; gauge.target = normal;

        var parca = kok.gameObject.AddComponent<MachinePart>();       // BoxCollider2D otomatik eklenir
        parca.partId = id; parca.body = govde; parca.outline = cerceve;
        kok.GetComponent<BoxCollider2D>().size = Vector2.one * 1.5f;
    }

    // ------------------------------------------------------------------ borular, kablolar, pres gövdesi
    static void Borular()
    {
        var kok = Yeni("Borular", null, Vector2.zero);
        var basinc = Hex("2B5F94"); var donus = Hex("8A6A28"); var kablo = Hex("B8A13A");
        Hat(kok, basinc, 0.14f, new Vector2(-7.4f, -1.1f), new Vector2(-7.4f, -0.2f));                                     // tank -> filtre
        Hat(kok, basinc, 0.14f, new Vector2(-6.75f, 0.25f), new Vector2(-6.3f, 0.25f), new Vector2(-6.3f, -2.6f), new Vector2(-6.35f, -2.6f)); // filtre -> pompa
        Hat(kok, basinc, 0.14f, new Vector2(-5.6f, -1.85f), new Vector2(-5.6f, 0.1f));                                     // pompa -> valf
        Hat(kok, basinc, 0.14f, new Vector2(-5.6f, 1.1f), new Vector2(-5.6f, 2.2f), new Vector2(-0.5f, 2.2f));              // valf -> sensör -> silindir
        Hat(kok, donus, 0.14f, new Vector2(-0.5f, 3.0f), new Vector2(-7.4f, 3.0f), new Vector2(-7.4f, 2.4f));              // silindir -> soğutucu
        Hat(kok, donus, 0.14f, new Vector2(-8.3f, 1.9f), new Vector2(-9.1f, 1.9f), new Vector2(-9.1f, -2.4f), new Vector2(-8.5f, -2.4f)); // soğutucu -> tank
        Hat(kok, kablo, 0.05f, new Vector2(5.9f, -1.0f), new Vector2(5.6f, -1.0f), new Vector2(5.6f, -3.5f), new Vector2(-3.3f, -3.5f), new Vector2(-3.3f, -3.3f)); // pano -> motor
        Hat(kok, kablo, 0.05f, new Vector2(6.3f, 1.9f), new Vector2(6.3f, 2.6f), new Vector2(5.85f, 2.6f));                // pano -> PLC
        Hat(kok, kablo, 0.05f, new Vector2(5.9f, -0.5f), new Vector2(3.3f, -0.5f), new Vector2(3.3f, -0.75f));             // pano -> acil stop

        var pres = Yeni("PresGovdesi", null, Vector2.zero);
        var celik = Hex("2C3540"); var sq = Sprite("Assets/Sprites/Square.png");
        Sr(pres, "Kolon_Sol", sq, celik, new Vector2(-1.45f, -0.4f), new Vector2(0.35f, 7.9f), 6);
        Sr(pres, "Kolon_Sag", sq, celik, new Vector2(1.85f, -0.4f), new Vector2(0.35f, 7.9f), 6);
        Sr(pres, "UstKiris",  sq, celik, new Vector2(0.2f, 3.65f), new Vector2(3.9f, 0.45f), 6);
        Sr(pres, "Tabla",     sq, Hex("3B4654"), new Vector2(0.2f, -2.75f), new Vector2(3.1f, 0.45f), 6);
        Sr(pres, "Kalip",     sq, Hex("566476"), new Vector2(0.2f, -2.38f), new Vector2(1.6f, 0.3f), 6);
        Sr(pres, "Taban",     sq, celik, new Vector2(0.2f, -4.2f), new Vector2(3.9f, 0.5f), 6);
    }

    /// <summary>Noktaları birleştiren düz çizgi parçaları (ince kare sprite'lar).</summary>
    static void Hat(Transform kok, Color renk, float kalinlik, params Vector2[] n)
    {
        var sq = Sprite("Assets/Sprites/Square.png");
        for (int i = 1; i < n.Length; i++)
        {
            Vector2 a = n[i - 1], b = n[i], d = b - a;
            var boyut = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2(Mathf.Abs(d.x) + kalinlik, kalinlik) : new Vector2(kalinlik, Mathf.Abs(d.y) + kalinlik);
            Sr(kok, "Hat", sq, renk, (a + b) / 2, boyut, 5);
        }
    }

    // ------------------------------------------------------------------ teknisyen
    static void Teknisyen()
    {
        var kok = Yeni("Teknisyen", null, new Vector2(4.6f, -3.45f));        // ayaklar zeminde (y = -4.5)
        string k = "Assets/Art/Kenney/Teknisyen/teknisyen_";
        var sr = Sr(kok, "Karakter", Sprite(k + "idle.png"), Color.white, Vector2.zero, Vector2.one * 1.6f, 20);   // ~2 birim boy
        Yazi(kok, "Etiket", "Teknisyen", new Vector2(0, 1.3f), 2.6f, Color.white, 21);

        var t = kok.gameObject.AddComponent<Technician>();
        t.sprite = sr;
        t.idle = Sprite(k + "idle.png"); t.interact = Sprite(k + "interact.png"); t.cheer = Sprite(k + "cheer0.png");
        t.walk = Enumerable.Range(0, 8).Select(i => Sprite(k + "walk" + i + ".png")).ToArray();
        var kutu = kok.gameObject.AddComponent<BoxCollider2D>();
        kutu.size = new Vector2(1.2f, 2.0f);
    }

    /// <summary>Kenney PNG'lerini tek sprite ve 200 piksel/birim yapar (karakter ~1.3 birim boy).</summary>
    static void KenneyAyarla()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Kenney" }))
        {
            var yol = AssetDatabase.GUIDToAssetPath(guid);
            var imp = (TextureImporter)AssetImporter.GetAtPath(yol);
            if (imp.textureType == TextureImporterType.Sprite && imp.spriteImportMode == SpriteImportMode.Single && imp.spritePixelsPerUnit == 200) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 200;
            imp.SaveAndReimport();
        }
    }

    // ------------------------------------------------------------------ küçük yardımcılar
    /// <summary>Aynı adlı eski nesneyi silip boş yeni nesne oluşturur.</summary>
    static Transform Yeni(string ad, Transform ebeveyn, Vector2 konum)
    {
        var eski = ebeveyn != null ? ebeveyn.Find(ad) : GameObject.Find(ad)?.transform;
        if (eski != null) Undo.DestroyObjectImmediate(eski.gameObject);
        var go = new GameObject(ad);
        Undo.RegisterCreatedObjectUndo(go, ad);
        go.transform.SetParent(ebeveyn, false);
        go.transform.localPosition = konum;
        return go.transform;
    }

    static SpriteRenderer Sr(Transform ebeveyn, string ad, Sprite sp, Color renk, Vector2 konum, Vector2 olcek, int sira)
    {
        var go = new GameObject(ad);
        go.transform.SetParent(ebeveyn, false);
        go.transform.localPosition = konum;
        go.transform.localScale = new Vector3(olcek.x, olcek.y, 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp; sr.color = renk; sr.sortingOrder = sira;
        return sr;
    }

    static TextMeshPro Yazi(Transform ebeveyn, string ad, string metin, Vector2 konum, float boyut, Color renk, int sira)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.transform.SetParent(ebeveyn, false);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = metin; tmp.fontSize = boyut; tmp.color = renk;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(4f, 0.6f);
        tmp.rectTransform.anchoredPosition = konum;
        go.GetComponent<MeshRenderer>().sortingOrder = sira;
        return tmp;
    }

    static Sprite Sprite(string yol) => AssetDatabase.LoadAllAssetsAtPath(yol).OfType<Sprite>().FirstOrDefault();

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
}
