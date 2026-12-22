using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Editör aracı (oyunda çalışmaz): menüden "Adaptive Mentor → Makine parçalarını kur" seçilince
/// Makine altındaki 16 parçayı Parca_Tank şablonundan oluşturur ya da günceller.
/// Değerler aşağıdaki tabloda; elle girilenlerle aynıdır. Ctrl+Z ile geri alınabilir.</summary>
public static class MakineKurulum
{
    const string PrefabYolu = "Assets/Prefabs/Parca_Tank.prefab";
    const string IkonKlasoru = "Assets/Art/Ikonlar/";

    static readonly Dictionary<string, string> KategoriRengi = new Dictionary<string, string>
    {
        { "hidrolik", "2E5B8A" }, { "mekanik", "8A5A2E" }, { "sensor", "5E4A8C" },
        { "elektrik", "7A6A1E" }, { "guvenlik", "8C3442" },
    };

    // ad, partId, konum x-y, gövde w-h, kategori, ikon, ikon ölçeği, etiket, etiket y
    static readonly object[][] Parcalar =
    {
        new object[] { "Parca_Tank",            "tank",     -7.4f,  -2.4f, 2.2f, 2.6f, "hidrolik", "ikon_tank",             1.3f,  "Hidrolik tank",  -1.6f  },
        new object[] { "Parca_Sogutucu",        "sogutucu", -7.4f,   1.9f, 1.8f, 1.0f, "hidrolik", "ikon_sogutucu",         0.7f,  "Yağ soğutucu",   -0.85f },
        new object[] { "Parca_Filtre",          "filtre",   -7.4f,  0.25f, 1.3f, 0.9f, "hidrolik", "ikon_filtre",           0.6f,  "Emiş filtresi",  -0.8f  },
        new object[] { "Parca_SicaklikSensoru", "tsensor",  -8.75f, -1.3f, 0.7f, 0.7f, "sensor",   "ikon_sicaklik_sensoru", 0.5f,  "Sıcaklık snr.",  -0.65f },
        new object[] { "Parca_Valf",            "valf",     -5.6f,   0.6f, 1.3f, 1.0f, "hidrolik", "ikon_valf",             0.7f,  "Emniyet valfi",  -0.85f },
        new object[] { "Parca_BasincSensoru",   "psensor",  -3.3f,   2.2f, 0.8f, 0.8f, "sensor",   "ikon_basinc_sensoru",   0.55f, "Basınç snr.",    -0.7f  },
        new object[] { "Parca_Pompa",           "pompa",    -5.6f,  -2.6f, 1.5f, 1.5f, "hidrolik", "ikon_pompa",            1.0f,  "Pompa",          -1.1f  },
        new object[] { "Parca_Kaplin",          "kaplin",   -4.45f, -2.6f, 0.7f, 0.8f, "mekanik",  "ikon_kaplin",           0.5f,  "Kaplin",         -0.7f  },
        new object[] { "Parca_Motor",           "motor",    -3.3f,  -2.6f, 1.5f, 1.4f, "elektrik", "ikon_motor",            1.0f,  "Motor",          -1.05f },
        new object[] { "Parca_Rulman",          "rulman",   -3.3f,  -1.5f, 0.6f, 0.6f, "mekanik",  "ikon_rulman",           0.45f, "Rulman",          0.55f },
        new object[] { "Parca_Silindir",        "silindir",  0.2f,   2.2f, 1.4f, 2.4f, "hidrolik", "ikon_silindir",         1.0f,  "Pres silindiri", -1.5f  },
        new object[] { "Parca_KonumSensoru",    "limit",     1.5f,   2.9f, 0.6f, 0.6f, "sensor",   "ikon_konum_sensoru",    0.45f, "Konum snr.",      0.55f },
        new object[] { "Parca_IsikPerdesi",     "perde",     0.2f,  -0.7f, 2.9f, 1.1f, "guvenlik", "ikon_isik_perdesi",     0.7f,  "Işık perdesi",   -0.85f },
        new object[] { "Parca_AcilStop",        "estop",     3.3f,  -1.2f, 0.9f, 0.9f, "guvenlik", "ikon_acil_stop",        0.65f, "Acil stop",      -0.8f  },
        new object[] { "Parca_PLC",             "plc",       4.7f,   2.6f, 2.3f, 1.6f, "elektrik", "ikon_plc",              0.9f,  "PLC / HMI",      -1.15f },
        new object[] { "Parca_Pano",            "pano",      7.0f,   0.2f, 2.2f, 3.4f, "elektrik", "ikon_pano",             1.2f,  "Elektrik panosu", -2.05f },
    };

    [MenuItem("Adaptive Mentor/Makine parçalarını kur")]
    static void Kur()
    {
        SablonuDuzelt();

        var makine = GameObject.Find("Makine");
        if (makine == null) { makine = new GameObject("Makine"); Undo.RegisterCreatedObjectUndo(makine, "Makine"); }
        var sablon = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabYolu);

        foreach (var p in Parcalar)
        {
            string ad = (string)p[0];
            var t = makine.transform.Find(ad);
            GameObject go;
            if (t != null) go = t.gameObject;
            else
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(sablon, makine.transform);
                go.name = ad;
                Undo.RegisterCreatedObjectUndo(go, "Parça oluştur");
            }
            Ayarla(go, p);
        }
        EditorSceneManager.MarkSceneDirty(makine.scene);
        Debug.Log($"Makine: {Parcalar.Length} parça kuruldu/güncellendi. Kaydetmek için Ctrl+S.");
    }

    /// <summary>Şablonda çerçeveyi editörde görünmez yapar (oyunda script yönetir) ve etiket kutusunu ayarlar.</summary>
    static void SablonuDuzelt()
    {
        var kok = PrefabUtility.LoadPrefabContents(PrefabYolu);
        var cerceve = kok.transform.Find("Cerceve").GetComponent<SpriteRenderer>();
        var c = cerceve.color; c.a = 0f; cerceve.color = c;
        var etiket = kok.transform.Find("Etiket").GetComponent<TextMeshPro>();
        etiket.fontSize = 3f;
        etiket.alignment = TextAlignmentOptions.Center;                  // yazı kutunun ortasında
        etiket.rectTransform.sizeDelta = new Vector2(4f, 0.6f);          // küçük kutu: etiket tam verilen Y'de durur
        etiket.enableWordWrapping = false;
        PrefabUtility.SaveAsPrefabAsset(kok, PrefabYolu);
        PrefabUtility.UnloadPrefabContents(kok);
    }

    static void Ayarla(GameObject go, object[] p)
    {
        float x = (float)p[2], y = (float)p[3], w = (float)p[4], h = (float)p[5], olcek = (float)p[8], etiketY = (float)p[10];
        var boyut = new Vector2(w, h);

        Undo.RecordObject(go.transform, "Parça");
        go.transform.localPosition = new Vector3(x, y, 0);

        var govde = go.transform.Find("Govde").GetComponent<SpriteRenderer>();
        Undo.RecordObject(govde, "Parça");
        govde.size = boyut;
        ColorUtility.TryParseHtmlString("#" + KategoriRengi[(string)p[6]], out var renk);
        govde.color = renk;

        var cerceve = go.transform.Find("Cerceve").GetComponent<SpriteRenderer>();
        Undo.RecordObject(cerceve, "Parça");
        cerceve.size = boyut + new Vector2(0.15f, 0.15f);

        var ikon = go.transform.Find("Ikon");
        var ikonSr = ikon.GetComponent<SpriteRenderer>();
        Undo.RecordObject(ikon, "Parça"); Undo.RecordObject(ikonSr, "Parça");
        ikonSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IkonKlasoru + (string)p[7] + ".png");
        ikon.localScale = new Vector3(olcek, olcek, 1);

        var etiket = go.transform.Find("Etiket");
        var tmp = etiket.GetComponent<TextMeshPro>();
        Undo.RecordObject(tmp, "Parça"); Undo.RecordObject(etiket, "Parça");
        tmp.text = (string)p[9];
        tmp.alignment = TextAlignmentOptions.Center;
        ((RectTransform)etiket).sizeDelta = new Vector2(4f, 0.6f);
        ((RectTransform)etiket).anchoredPosition = new Vector2(0, etiketY);

        var parca = go.GetComponent<MachinePart>();
        Undo.RecordObject(parca, "Parça");
        parca.partId = (string)p[1];
        parca.body = govde;
        parca.outline = cerceve;

        var kutu = go.GetComponent<BoxCollider2D>();
        Undo.RecordObject(kutu, "Parça");
        kutu.size = boyut;
        kutu.offset = Vector2.zero;

        foreach (Object o in new Object[] { go.transform, govde, cerceve, ikon, ikonSr, etiket, tmp, parca, kutu })
            PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }
}
