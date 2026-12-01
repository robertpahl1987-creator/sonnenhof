using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Gebäude-Ausbau: sichtbare Stufen, Bauarbeiter-Szene, Baumaterial, Wahl-Upgrades,
/// Meister-Rezepte, Silo und Scheunen-Anbau, Stall-Ausbau, Automatik, Feld-Verbesserungen
/// und die Übersicht „Mein Hof“.
public partial class Farm
{
    // =====================================================================
    // Meister-Rezepte (ab Stufe 5)
    // =====================================================================
    static readonly Dictionary<string, Recipe> MASTER = new Dictionary<string, Recipe> {
        {"mill",    new Recipe{o="flour",q=2,t=60,lv=1,ink=new[]{"wheat"},inn=new[]{4}} },
        {"bakery",  new Recipe{o="fullgrain",q=1,t=90,lv=1,ink=new[]{"wheat","corn"},inn=new[]{3,2}} },
        {"dairy",   new Recipe{o="mcheese",q=1,t=180,lv=1,ink=new[]{"milk"},inn=new[]{5}} },
        {"bees",    new Recipe{o="goldhoney",q=1,t=240,lv=1,ink=new[]{"honey"},inn=new[]{3}} },
        {"orchard", new Recipe{o="cherry",q=3,t=200,lv=1,ink=new string[0],inn=new int[0]} },
        {"press",   new Recipe{o="cider",q=1,t=150,lv=1,ink=new[]{"juice","apple"},inn=new[]{2,2}} },
        {"sheep",   new Recipe{o="finewool",q=1,t=150,lv=1,ink=new[]{"wool"},inn=new[]{3}} },
        {"loom",    new Recipe{o="sweater",q=1,t=240,lv=1,ink=new[]{"fabric","wool"},inn=new[]{2,1}} },
        {"pond",    new Recipe{o="caviar",q=1,t=300,lv=1,ink=new[]{"fish"},inn=new[]{4}} },
        {"smoke",   new Recipe{o="platter",q=1,t=200,lv=1,ink=new[]{"smoked","bread"},inn=new[]{2,1}} },
        {"grill",   new Recipe{o="bbq",q=1,t=180,lv=1,ink=new[]{"skewer","bread"},inn=new[]{2,1}} },
        {"pastry",  new Recipe{o="torte",q=1,t=300,lv=1,ink=new[]{"cake","cream"},inn=new[]{1,2}} },
        {"green",   new Recipe{o="melon",q=2,t=200,lv=1,ink=new string[0],inn=new int[0]} },
        {"kitchen", new Recipe{o="feast",q=1,t=300,lv=1,ink=new[]{"soup","stew","bread"},inn=new[]{1,1,1}} },
        {"mine",    new Recipe{o="gold",q=1,t=360,lv=1,ink=new[]{"bread"},inn=new[]{4}} },
        {"smith",   new Recipe{o="goldtool",q=1,t=300,lv=1,ink=new[]{"tool","gold"},inn=new[]{1,1}} },
        {"saw",     new Recipe{o="plank",q=2,t=120,lv=1,ink=new[]{"wood"},inn=new[]{3}} },
        {"quarry",  new Recipe{o="marble",q=1,t=150,lv=1,ink=new[]{"stone"},inn=new[]{3}} },
    };
    static readonly string[][] NEW_GOODS = {
        new[]{"wood","Holz","6"}, new[]{"stone","Stein","8"}, new[]{"nail","Nägel","12"},
        new[]{"flour","Feinmehl","25"}, new[]{"fullgrain","Vollkornbrot","60"}, new[]{"mcheese","Bergkäse","130"},
        new[]{"goldhoney","Goldhonig","95"}, new[]{"cherry","Kirschen","30"}, new[]{"cider","Apfelmost","75"},
        new[]{"finewool","Feinwolle","55"}, new[]{"sweater","Pullover","150"}, new[]{"caviar","Kaviar","160"},
        new[]{"platter","Räucherplatte","120"}, new[]{"bbq","Grillteller","110"}, new[]{"torte","Festtorte","210"},
        new[]{"melon","Melone","45"}, new[]{"feast","Festmahl","230"}, new[]{"gold","Goldnugget","170"},
        new[]{"goldtool","Goldwerkzeug","280"}, new[]{"plank","Edelholzbretter","35"}, new[]{"marble","Marmor","45"},
    };
    static bool goodsAdded;
    static void AddUpgradeGoods()
    {
        if (goodsAdded) return; goodsAdded = true;
        AddPlusGoods();
        foreach (var g in NEW_GOODS) { if (!NAME.ContainsKey(g[0])) NAME[g[0]] = g[1]; if (!VAL.ContainsKey(g[0])) VAL[g[0]] = int.Parse(g[2]); }
    }

    // =====================================================================
    // Einheitlicher Zugriff auf alle ausbaubaren Gebäude
    // =====================================================================
    // Schlüssel: "mill", "bakery", "dairy" oder "p:<Index>"
    int BLv(string key)
    {
        if (key == "mill") return Mathf.Max(1, S.millLv);
        if (key == "bakery") return Mathf.Max(1, S.bakeryLv);
        if (key == "dairy") return Mathf.Max(1, S.dairyLv);
        var p = PKey(key); return p != null ? Mathf.Max(1, p.lv) : 1;
    }
    string BPerks(string key)
    {
        string s = key == "mill" ? S.millPk : key == "bakery" ? S.bakeryPk : key == "dairy" ? S.dairyPk : (PKey(key) != null ? PKey(key).perks : "");
        return s ?? "";
    }
    void BUp(string key, char perk)
    {
        if (key == "mill") { S.millLv = BLv(key) + 1; S.millPk = BPerks(key) + perk; }
        else if (key == "bakery") { S.bakeryLv = BLv(key) + 1; S.bakeryPk = BPerks(key) + perk; }
        else if (key == "dairy") { S.dairyLv = BLv(key) + 1; S.dairyPk = BPerks(key) + perk; }
        else { var p = PKey(key); if (p != null) { p.lv = BLv(key) + 1; p.perks = BPerks(key) + perk; } }
    }
    Prod PKey(string key) { if (!key.StartsWith("p:")) return null; int i; if (!int.TryParse(key.Substring(2), out i) || i < 0 || i >= S.prods.Count) return null; return S.prods[i]; }
    string BName(string key) { if (key == "mill") return "Futtermühle"; if (key == "bakery") return "Bäckerei"; if (key == "dairy") return "Molkerei"; var p = PKey(key); var d = p != null ? BDefOf(p.id) : null; return d != null ? d.name : "Gebäude"; }
    string BId(string key) { var p = PKey(key); return p != null ? p.id : key; }
    Vector2 BPos(string key)
    {
        if (key == "mill") return new Vector2(11f, 11f); if (key == "bakery") return new Vector2(13f, 11f); if (key == "dairy") return new Vector2(7f, 15f);
        var p = PKey(key); var d = p != null ? BDefOf(p.id) : null; return d != null ? d.lot : new Vector2(12, 12);
    }
    int PerkCount(string key, char c) { int n = 0; foreach (var ch in BPerks(key)) if (ch == c) n++; return n; }
    float BSpeed(string key) { return Mathf.Max(0.35f, 1f - 0.08f * (BLv(key) - 1) - 0.12f * PerkCount(key, 'f') - (SetDone(2) ? 0.05f : 0f)); }
    int BSlots(string key) { return 2 + BLv(key) + PerkCount(key, 'm'); }
    float BDouble(string key) { return 0.12f * PerkCount(key, 'm') + (BLv(key) >= 5 ? 0.05f : 0f); }
    string KeyOfProd(Prod p) { return "p:" + S.prods.IndexOf(p); }
    int CoreBase(string key) { return key == "mill" ? 150 : key == "bakery" ? 220 : 280; }
    int UpCoins(string key) { var p = PKey(key); var d = p != null ? BDefOf(p.id) : null; return (d != null ? d.cost : CoreBase(key)) * BLv(key); }
    List<Item> UpMats(int lv)
    {
        var l = new List<Item> { new Item { k = "wood", n = 3 * lv } };
        if (lv >= 2) l.Add(new Item { k = "stone", n = 2 * (lv - 1) });
        if (lv >= 3) l.Add(new Item { k = "nail", n = 2 * (lv - 2) });
        if (lv >= 4) l.Add(new Item { k = "tool", n = 1 });
        return l;
    }
    bool HasMats(List<Item> m, int coins) { if (S.coins < coins) return false; foreach (var i in m) if (Has(i.k) < i.n) return false; return true; }
    void PayMats(List<Item> m, int coins) { S.coins -= coins; foreach (var i in m) Take(i.k, i.n); }
    string MatsText(List<Item> m, int coins)
    {
        var sb = new System.Text.StringBuilder(); sb.Append(coins).Append(" Münzen");
        foreach (var i in m) sb.Append(" · ").Append(Has(i.k) >= i.n ? "" : "<color=#c0392b>").Append(i.n).Append("× ").Append(NAME[i.k]).Append(" (").Append(Has(i.k)).Append(")").Append(Has(i.k) >= i.n ? "" : "</color>");
        return sb.ToString();
    }

    // Rezepte eines Gebäudes inklusive Meister-Rezept
    List<Recipe> RecipesFor(string key, Recipe[] baseRec)
    {
        var l = new List<Recipe>(baseRec);
        Recipe m; if (BLv(key) >= 5 && MASTER.TryGetValue(BId(key), out m)) l.Add(m);
        return l;
    }
    int JobBonus(string key, Job j) { return UnityEngine.Random.value < BDouble(key) ? j.q : 0; }

    // =====================================================================
    // Ausbau-Bereich in den Gebäude-Fenstern (Wahl-Upgrades)
    // =====================================================================
    void UpgradeUI(string key)
    {
        int lv = BLv(key);
        GUILayout.Space(8);
        string perks = BPerks(key);
        GUILayout.Label("<b>Stufe " + lv + " von 5</b> · " + Mathf.RoundToInt((1f - BSpeed(key)) * 100) + " % schneller · " + BSlots(key) + " Plätze" + (BDouble(key) > 0 ? " · " + Mathf.RoundToInt(BDouble(key) * 100) + " % Chance auf doppelt" : "") + (lv >= 4 ? " · Gehilfe sammelt ein" : "") + (lv >= 5 ? " · füllt nach" : ""), sLbl);
        if (lv >= 5) { Recipe m; if (MASTER.TryGetValue(BId(key), out m)) GUILayout.Label("Meister-Rezept: <b>" + NAME[m.o] + "</b>", sLbl); return; }
        var mats = UpMats(lv); int coins = UpCoins(key);
        GUILayout.Label("<size=13>Ausbau auf Stufe " + (lv + 1) + ": " + MatsText(mats, coins) + "</size>", sLbl);
        bool ok = HasMats(mats, coins);
        if (lv + 1 < 5)
        {
            GUILayout.Label("<size=12>Wähle deinen Weg:" + (lv + 1 == 4 ? " (ab Stufe 4 sammelt ein Gehilfe fertige Waren selbst ein)" : "") + "</size>", sLbl);
            GUILayout.BeginHorizontal();
            GUI.enabled = ok;
            if (GUILayout.Button("Schneller\n<size=11>12 % weniger Zeit</size>", sBtn, GUILayout.Height(54))) DoUpgrade(key, 'f', mats, coins);
            if (GUILayout.Button("Mehr\n<size=11>+1 Platz, 12 % doppelt</size>", sBtn, GUILayout.Height(54))) DoUpgrade(key, 'm', mats, coins);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }
        else
        {
            Recipe m; string mn = MASTER.TryGetValue(BId(key), out m) ? NAME[m.o] : "Spezialware";
            GUI.enabled = ok;
            if (GUILayout.Button("Meister-Stufe\n<size=11>Rezept „" + mn + "“ und automatisches Nachfüllen</size>", sBtn, GUILayout.Height(56))) DoUpgrade(key, 'x', mats, coins);
            GUI.enabled = true;
        }
        if (!ok) GUILayout.Label("<size=12>Holz gibt es im Sägewerk und beim Roden, Steine im Steinbruch, Nägel in der Schmiede.</size>", sLbl);
    }
    void DoUpgrade(string key, char perk, List<Item> mats, int coins)
    {
        PayMats(mats, coins);
        BUp(key, perk); GainXP(5 + BLv(key) * 3);
        Track("upgrades", 1);
        var pos = BPos(key); string name = BName(key); int lv = BLv(key);
        panel = "";
        Commit();
        StartCoroutine(ConstructionScene(new Vector3(pos.x, 0, pos.y), () =>
        {
            RebuildExtra(); RebuildUpgradeLook();
            Celebrate(name + " Stufe " + lv + "!", lv >= 5);
            Diary(name + " auf Stufe " + lv + " ausgebaut" + (lv >= 5 ? " – Meister-Stufe!" : "."));
        }));
    }

    // =====================================================================
    // Bauarbeiter-Szene: Gerüst, zwei Handwerker, Staub, Hämmern
    // =====================================================================
    IEnumerator ConstructionScene(Vector3 at, Action done)
    {
        if (world == null) { done(); yield break; }
        var root = new GameObject("Baustelle").transform; root.SetParent(world, false);
        // Gerüst
        for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) Cyl(root, at.x + sx * 1.15f, at.z + sz * 1.15f, 0, 1.9f, 0.03f, "#c8a060");
        for (int h = 1; h <= 3; h++)
        {
            float y = h * 0.55f;
            Box(root, at.x - 1.2f, y, at.z - 1.2f, at.x + 1.2f, y + 0.04f, at.z - 1.1f, "#b8885a");
            Box(root, at.x - 1.2f, y, at.z + 1.1f, at.x + 1.2f, y + 0.04f, at.z + 1.2f, "#b8885a");
        }
        Box(root, at.x + 1.3f, 0, at.z - 0.5f, at.x + 1.8f, 0.2f, at.z - 0.1f, "#c8925a");
        Box(root, at.x + 1.3f, 0.2f, at.z - 0.45f, at.x + 1.75f, 0.32f, at.z - 0.15f, "#a8a29a");
        var workers = new List<HumanFigure>();
        for (int w = 0; w < 2; w++)
        {
            var t = new GameObject("Handwerker").transform; t.SetParent(root, false);
            t.localPosition = new Vector3(at.x + (w == 0 ? 1.5f : -1.5f), 0, at.z + (w == 0 ? 0.6f : -0.4f));
            t.localRotation = Quaternion.LookRotation(new Vector3(at.x, 0, at.z) - t.localPosition);
            var look = HumanLook.Random(false); look.shirt = C(w == 0 ? "#2f6fae" : "#e0a020"); look.pants = C("#3a3f4a"); look.hat = "cap"; look.hatColor = C("#ffd23f"); look.boots = true;
            var hf = HumanFigure.Create(t, look, 0.95f); hf.Chop = 1f; workers.Add(hf);
            if (hf.HandR != null)
            {
                var ham = new GameObject("Hammer").transform; ham.SetParent(hf.HandR, false); ham.localPosition = new Vector3(0, -0.05f, 0);
                Creatures.Part(ham, PrimitiveType.Cylinder, new Vector3(0, -0.12f, 0), new Vector3(0.025f, 0.13f, 0.025f), Creatures.Mat(C("#8a5a30")));
                Creatures.Part(ham, PrimitiveType.Cube, new Vector3(0, -0.26f, 0.03f), new Vector3(0.05f, 0.05f, 0.11f), Creatures.Mat(C("#6b6b70"), 0.6f));
            }
        }
        float end = Time.time + 3.6f, nextHit = 0f;
        while (Time.time < end)
        {
            if (Time.time > nextHit)
            {
                nextHit = Time.time + 0.32f;
                Sfx("hammer");
                var pf = Sph(root, at.x + UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(0.2f, 1.4f), at.z + UnityEngine.Random.Range(-1f, 1f), 0.14f, 0.12f, 0.14f, "#d9c9a8", 0.05f).transform;
                StartCoroutine(Puff(pf));
            }
            yield return null;
        }
        Destroy(root.gameObject);
        done();
    }

    // =====================================================================
    // Sichtbare Ausbaustufen für Kerngebäude, Ställe, Scheune, Silo, Felder
    // =====================================================================
    Transform upLookRoot; string upLookKey = "";
    string UpLookKey()
    {
        return S.millLv + "," + S.bakeryLv + "," + S.dairyLv + "," + S.dairy + "," + S.coopLv + "," + S.pastureLv + "," + S.pasture + "," + S.capUp + "," + S.siloLv + "," + S.fWater + S.fFert + S.fFoil + "," + S.fields.Count;
    }
    void RebuildUpgradeLook()
    {
        if (world == null) return;
        upLookKey = UpLookKey();
        if (upLookRoot != null) Destroy(upLookRoot.gameObject);
        upLookRoot = new GameObject("AusbauStufen").transform; upLookRoot.SetParent(world, false);
        StageDecor(upLookRoot, 11f, 11f, BLv("mill"));
        StageDecor(upLookRoot, 13f, 11f, BLv("bakery"));
        if (S.dairy) StageDecor(upLookRoot, 7f, 15f, BLv("dairy"));
        // Hühnerstall: Sitzstangen und Nester
        int cl = Mathf.Max(1, S.coopLv);
        if (cl >= 2) for (int k = 0; k < 3; k++) { Cyl(upLookRoot, 6.3f + k * 0.35f, 12.9f, 0, 0.35f, 0.025f, "#7a5230"); }
        if (cl >= 2) Box(upLookRoot, 6.2f, 0.33f, 12.88f, 7.1f, 0.36f, 12.92f, "#8a5a30");
        if (cl >= 3) for (int k = 0; k < 3; k++) { Cyl(upLookRoot, 8.6f, 10.4f + k * 0.4f, 0, 0.18f, 0.16f, "#d8c08a"); Sph(upLookRoot, 8.6f, 0.2f, 10.4f + k * 0.4f, 0.05f, 0.06f, 0.05f, "#fbf1df", 0.4f); }
        // Kuhweide: Kratzbürste und Melkmaschine
        int pl = Mathf.Max(1, S.pastureLv);
        if (S.pasture && pl >= 2) { Cyl(upLookRoot, 14.3f, 14.6f, 0, 0.9f, 0.05f, "#7a5230"); Box(upLookRoot, 14.2f, 0.45f, 14.45f, 14.4f, 0.7f, 14.75f, "#3a8fe0"); }
        if (S.pasture && pl >= 3) { Box(upLookRoot, 17.5f, 0, 11.2f, 17.95f, 0.6f, 11.6f, "#d8dde6", 0.6f); Cyl(upLookRoot, 17.72f, 11.4f, 0.6f, 0.8f, 0.08f, "#8a8e96", 0.6f); Box(upLookRoot, 17.55f, 0.35f, 11.15f, 17.9f, 0.45f, 11.17f, "#2a2a30"); }
        // Scheunen-Anbau ab dem 4. Ausbau
        if (S.capUp >= 4) House(upLookRoot, 12.8f, 6.3f, 0f, 1.1f, 0f, 2.2f, 0.75f, 0.45f, "#b84a32", "#7a3a2a", false);
        if (S.capUp >= 8) House(upLookRoot, 8.9f, 6.5f, 0f, 1.0f, 0f, 1.8f, 0.7f, 0.42f, "#b84a32", "#7a3a2a", false);
        // Silo
        if (S.siloLv > 0)
        {
            var sg = Group("Silo", upLookRoot, "silo", 0, new Vector3(17.2f, 1.2f, 7.2f), new Vector3(1.4f, 2.6f, 1.4f));
            float h = 1.6f + 0.25f * S.siloLv;
            Cyl(sg, 17.2f, 7.2f, 0, h, 0.6f, "#c8ccd4", 0.5f);
            for (int r = 0; r < 4; r++) Cyl(sg, 17.2f, 7.2f, 0.3f + r * h / 4.5f, 0.34f + r * h / 4.5f, 0.615f, "#9aa0aa", 0.6f);
            Sph(sg, 17.2f, h, 7.2f, 0.62f, 0.38f, 0.62f, "#c8402f", 0.4f);
            Box(sg, 16.55f, 0, 7.15f, 16.6f, h, 7.25f, "#6b6b70", 0.6f);
        }
        // Felder: Bewässerung, Dünger, Folientunnel
        foreach (var f in S.fields)
        {
            if (S.fWater) { Box(upLookRoot, f.x + 0.02f, 0.02f, f.y + 0.96f, f.x + 0.98f, 0.05f, f.y + 1.0f, "#5a7a96", 0.8f); Cyl(upLookRoot, f.x + 0.92f, f.y + 0.98f, 0.02f, 0.12f, 0.025f, "#8a8e96", 0.7f); }
            if (S.fFert) { Box(upLookRoot, f.x + 0.0f, 0.005f, f.y + 0.0f, f.x + 0.06f, 0.03f, f.y + 1.0f, "#3a2a1e"); }
            if (S.fFoil) for (int k = 0; k < 3; k++) { var hoop = Cyl(upLookRoot, f.x + 0.2f + k * 0.3f, f.y + 0.5f, 0.0f, 0.02f, 0.5f, "#e8f4f8", 0.9f); hoop.transform.localRotation = Quaternion.Euler(0, 0, 90); hoop.transform.localPosition = new Vector3(f.x + 0.2f + k * 0.3f, 0.02f, f.y + 0.5f); hoop.transform.localScale = new Vector3(0.9f, 0.012f, 0.9f); }
        }
    }
    /// Gemeinsame Ausbau-Verzierungen: Steinsockel, Blumenkästen, Laterne, Fahne, Wetterhahn
    void StageDecor(Transform g, float x, float z, int lv)
    {
        if (lv >= 2) for (int k = 0; k < 4; k++) Sph(g, x - 0.75f + k * 0.5f, 0.08f, z + 1.02f, 0.18f, 0.1f, 0.12f, "#4f9e35");
        if (lv >= 3)
        {
            Box(g, x - 0.95f, 0, z - 0.85f, x + 0.95f, 0.18f, z - 0.75f, "#a8a29a"); Box(g, x - 0.95f, 0, z + 0.75f, x + 0.95f, 0.18f, z + 0.85f, "#a8a29a");
            for (int k = 0; k < 2; k++) { float bx = x - 0.5f + k * 1.0f; Box(g, bx - 0.22f, 0.42f, z + 0.82f, bx + 0.22f, 0.5f, z + 0.92f, "#8a5a30"); for (int f = 0; f < 3; f++) Sph(g, bx - 0.14f + f * 0.14f, 0.54f, z + 0.87f, 0.05f, 0.05f, 0.05f, new[] { "#e64b5c", "#f5d33b", "#ffffff" }[f], 0.2f); }
        }
        if (lv >= 4)
        {
            Cyl(g, x + 1.25f, z + 1.15f, 0, 1.1f, 0.03f, "#2a2a30", 0.5f);
            Box(g, x + 1.18f, 1.1f, z + 1.08f, x + 1.32f, 1.28f, z + 1.22f, "#ffd27a", 0.6f);
        }
        if (lv >= 5)
        {
            Cyl(g, x - 0.7f, z - 0.6f, 1.4f, 2.4f, 0.02f, "#6e4a2a");
            Box(g, x - 0.68f, 2.1f, z - 0.61f, x - 0.25f, 2.36f, z - 0.59f, "#c8402f");
            Cyl(g, x + 0.3f, z, 1.6f, 2.15f, 0.015f, "#2a2a30", 0.6f);
            var cock = Box(g, x + 0.2f, 2.15f, z - 0.01f, x + 0.42f, 2.28f, z + 0.01f, "#d6a630", 0.8f);
            Sph(g, x + 0.3f, 2.2f, z, 0.04f, 0.04f, 0.04f, "#d6a630", 0.8f);
        }
    }

    // =====================================================================
    // Silo, Scheune, Ställe
    // =====================================================================
    static readonly HashSet<string> CROPS = new HashSet<string> { "wheat", "corn", "carrot", "strawberry", "tomato", "pumpkin", "apple", "cherry", "melon" };
    bool InSilo(string k) { return S.siloLv > 0 && CROPS.Contains(k); }
    int SiloCap() { return S.siloLv <= 0 ? 0 : 40 + 30 * (S.siloLv - 1); }
    int UsedSilo() { int u = 0; foreach (var i in S.inv) if (InSilo(i.k)) u += i.n; return u; }
    bool FitsStore(string k, int n) { return InSilo(k) ? UsedSilo() + n <= SiloCap() : Used() + n <= S.cap; }
    void SiloUI()
    {
        GUILayout.Space(8);
        GUILayout.Label("<b>Silo</b> – Feldfrüchte (Weizen, Mais, Karotten, Obst, Gemüse) bekommen eigenen Platz", sLbl);
        if (S.siloLv <= 0)
        {
            var m = new List<Item> { new Item { k = "wood", n = 8 } };
            if (Row("Silo bauen (40 Plätze) · ab Level 4 · " + MatsText(m, 400), "Bauen", S.lv >= 4 && HasMats(m, 400), 100))
            { PayMats(m, 400); S.siloLv = 1; GainXP(10); panel = ""; Commit(); StartCoroutine(ConstructionScene(new Vector3(17.2f, 0, 7.2f), () => { RebuildUpgradeLook(); Celebrate("Silo gebaut!", false); Diary("Ein Silo für die Ernte gebaut."); })); }
        }
        else
        {
            GUILayout.Label("Silo Stufe " + S.siloLv + " · " + UsedSilo() + " von " + SiloCap(), sLbl);
            if (S.siloLv < 5)
            {
                var m = UpMats(S.siloLv); int c = 300 * S.siloLv;
                if (Row("Silo ausbauen (+30 Plätze) · " + MatsText(m, c), "Ausbauen", HasMats(m, c), 110))
                { PayMats(m, c); S.siloLv++; GainXP(8); panel = ""; Commit(); StartCoroutine(ConstructionScene(new Vector3(17.2f, 0, 7.2f), () => { RebuildUpgradeLook(); Celebrate("Silo Stufe " + S.siloLv + "!", false); })); }
            }
        }
    }
    int MaxAnimals(string k) { int lv = Mathf.Max(1, k == "chicken" ? S.coopLv : S.pastureLv); return 6 + 3 * (lv - 1); }
    long HappyMs(Animal a) { int lv = Mathf.Max(1, a.k == "chicken" ? S.coopLv : S.pastureLv); return (2 + (lv - 1) + (Trait(a) == 2 ? 1 : 0) + (SetDone(0) ? 1 : 0)) * 3600000L; }
    void StallUI(string k)
    {
        int lv = Mathf.Max(1, k == "chicken" ? S.coopLv : S.pastureLv);
        string nm = k == "chicken" ? "Hühnerstall" : "Kuhstall";
        if (lv >= 3) { GUILayout.Label(nm + " Stufe 3 · " + MaxAnimals(k) + " Tiere · glücklich " + HappyMs(new Animal { k = k }) / 3600000L + " Std.", sLbl); return; }
        var m = UpMats(lv); int c = (k == "chicken" ? 300 : 500) * lv;
        string what = k == "chicken" ? (lv == 1 ? "Sitzstangen" : "Legenester") : (lv == 1 ? "Kratzbürste" : "Melkmaschine");
        if (Row(nm + " Stufe " + (lv + 1) + ": " + what + ", +3 Tiere, länger glücklich · " + MatsText(m, c), "Ausbauen", HasMats(m, c) && (k == "chicken" || S.pasture), 110))
        {
            PayMats(m, c); if (k == "chicken") S.coopLv = lv + 1; else S.pastureLv = lv + 1; GainXP(8); panel = ""; Commit();
            var pos = k == "chicken" ? new Vector3(7.5f, 0, 11.5f) : new Vector3(16f, 0, 13f);
            StartCoroutine(ConstructionScene(pos, () => { RebuildUpgradeLook(); Celebrate(nm + " Stufe " + (lv + 1) + "!", false); Diary(nm + " ausgebaut: " + what + "."); }));
        }
    }

    // =====================================================================
    // Felder aufwerten (gilt für alle Felder)
    // =====================================================================
    int FieldYield() { return (2 + (S.fFert ? 1 : 0)) * HarvestMul(); }
    void FieldUI()
    {
        GUILayout.Label("<b>Felder aufwerten</b> (gilt für alle " + S.fields.Count + " Felder)", sLbl);
        int n = Mathf.Max(1, S.fields.Count);
        if (S.fWater) GUILayout.Label("✓ Bewässerung – Felder wachsen 20 % schneller", sLbl);
        else { var m = new List<Item> { new Item { k = "wood", n = 6 } }; int c = 25 * n; if (Row("Bewässerung · 20 % schneller · " + MatsText(m, c), "Bauen", HasMats(m, c), 90)) { PayMats(m, c); S.fWater = true; GainXP(5); Commit(); RebuildUpgradeLook(); Celebrate("Bewässerung!", false); } }
        if (S.fFert) GUILayout.Label("✓ Dünger-Beete – jede Ernte +1", sLbl);
        else { var m = new List<Item> { new Item { k = "wood", n = 4 }, new Item { k = "stone", n = 4 } }; int c = 40 * n; if (Row("Dünger-Beete · +1 Ernte · ab Level 5 · " + MatsText(m, c), "Bauen", S.lv >= 5 && HasMats(m, c), 90)) { PayMats(m, c); S.fFert = true; GainXP(5); Commit(); RebuildUpgradeLook(); Celebrate("Dünger-Beete!", false); } }
        if (S.fFoil) GUILayout.Label("✓ Folientunnel – kein Wachstumsverlust bei Dürre", sLbl);
        else { var m = new List<Item> { new Item { k = "wood", n = 6 }, new Item { k = "nail", n = 4 } }; int c = 50 * n; if (Row("Folientunnel · schützt vor Dürre · ab Level 7 · " + MatsText(m, c), "Bauen", S.lv >= 7 && HasMats(m, c), 90)) { PayMats(m, c); S.fFoil = true; GainXP(5); Commit(); RebuildUpgradeLook(); Celebrate("Folientunnel!", false); } }
    }

    // =====================================================================
    // Automatik: Gehilfe (Stufe 4) sammelt ein, Stufe 5 füllt nach
    // =====================================================================
    float nextAuto;
    void TickUpgrades()
    {
        // Bewässerung: Felder wachsen schneller
        if (S.fWater) { long t0 = Now(); foreach (var f in S.fields) if (f.c != "" && f.e > t0) f.e -= 100; }
        if (world != null && UpLookKey() != upLookKey) RebuildUpgradeLook();
        if (Time.time < nextAuto) return;
        nextAuto = Time.time + 3f;
        long t = Now(); bool changed = false;
        foreach (var key in new[] { "mill", "bakery", "dairy" })
        {
            if (key == "dairy" && !S.dairy) continue;
            if (BLv(key) < 4) continue;
            var q = Queue(key);
            while (q.Count > 0 && q[0].e <= t && FitsStore(q[0].o, q[0].q + 1)) { var j = q[0]; Add(j.o, j.q + JobBonus(key, j)); GainXP(Mathf.CeilToInt(VAL[j.o] / 5f) * j.q); q.RemoveAt(0); changed = true; }
            if (BLv(key) >= 5) { string last = key == "mill" ? S.millLast : key == "bakery" ? S.bakeryLast : S.dairyLast; changed |= Refill(key, q, last, RecipesFor(key, REC[key])); }
        }
        for (int i = 0; i < S.prods.Count; i++)
        {
            var p = S.prods[i]; string key = "p:" + i; if (p.lv < 4) continue;
            var d = BDefOf(p.id); if (d == null) continue;
            while (p.q.Count > 0 && p.q[0].e <= t && FitsStore(p.q[0].o, p.q[0].q + 1)) { var j = p.q[0]; Add(j.o, j.q + JobBonus(key, j)); GainXP(Mathf.CeilToInt(VAL[j.o] / 5f) * j.q); p.q.RemoveAt(0); changed = true; }
            if (p.lv >= 5) changed |= Refill(key, p.q, p.last, RecipesFor(key, d.rec));
        }
        if (changed) Commit();
    }
    bool Refill(string key, List<Job> q, string last, List<Recipe> recs)
    {
        if (string.IsNullOrEmpty(last) || q.Count >= BSlots(key)) return false;
        var r = recs.Find(x => x.o == last); if (r == null || r.lv > S.lv) return false;
        for (int i = 0; i < r.ink.Length; i++) if (Has(r.ink[i]) < r.inn[i]) return false;
        for (int i = 0; i < r.ink.Length; i++) Take(r.ink[i], r.inn[i]);
        long s = Now(); foreach (var j in q) s = Math.Max(s, j.e);
        q.Add(new Job { o = r.o, q = r.q, s = s, e = s + Mathf.RoundToInt(r.t * BSpeed(key)) * 1000L });
        return true;
    }
    void SetLast(string kind, string o) { if (kind == "mill") S.millLast = o; else if (kind == "bakery") S.bakeryLast = o; else if (kind == "dairy") S.dairyLast = o; }

    // =====================================================================
    // Neue Gebäude-Modelle: Sägewerk und Steinbruch
    // =====================================================================
    void BuildUpgradeModels(Transform g, BDef d, float x, float z)
    {
        if (d.id == "saw")
        {
            House(g, x - 1f, z - 1f, 0.2f, 1.6f, 0.3f, 1.7f, 0.85f, 0.5f, d.wall, d.roof, false);
            for (int k = 0; k < 6; k++) { var lg = Cyl(g, 0, 0, 0, 1.1f, 0.1f, "#8a5a30"); lg.transform.localRotation = Quaternion.Euler(0, 0, 90); lg.transform.localPosition = new Vector3(x + 0.3f, 0.1f + (k / 3) * 0.18f, z + 1.15f + (k % 3) * 0.2f + (k / 3) * 0.1f); }
            var blade = Cyl(g, 0, 0, 0, 0.02f, 0.28f, "#b8bcc4", 0.8f); blade.transform.localRotation = Quaternion.Euler(90, 0, 0); blade.transform.localPosition = new Vector3(x + 1.25f, 0.55f, z + 0.2f);
            Box(g, x + 1.0f, 0, z - 0.1f, x + 1.5f, 0.42f, z + 0.5f, "#7a5230");
        }
        else if (d.id == "quarry")
        {
            Sph(g, x - 0.5f, 0.6f, z, 1.4f, 1.0f, 1.3f, "#9a958c");
            Box(g, x + 0.1f, 0, z - 0.6f, x + 0.8f, 0.9f, z + 0.6f, "#b0aba2");
            for (int k = 0; k < 5; k++) Box(g, x + 0.9f + (k % 3) * 0.32f, (k / 3) * 0.26f, z + 0.5f + (k % 2) * 0.1f, x + 1.18f + (k % 3) * 0.32f, 0.25f + (k / 3) * 0.26f, z + 0.8f + (k % 2) * 0.1f, "#c8c3b8");
            Cyl(g, x + 1.2f, z - 0.7f, 0, 1.2f, 0.04f, "#7a5230"); Box(g, x + 0.75f, 1.1f, z - 0.72f, x + 1.25f, 1.16f, z - 0.68f, "#7a5230");
        }
    }

    // =====================================================================
    // Übersicht „Mein Hof“
    // =====================================================================
    bool MyFarmPanel()
    {
        if (panel != "myfarm") return false;
        GUILayout.Label("Mein Hof", sBig);
        GUILayout.Label("<size=12>Alle Gebäude und ihre Ausbaustufen. Antippen öffnet das Gebäude.</size>", sLbl);
        var keys = new List<string> { "mill", "bakery" }; if (S.dairy) keys.Add("dairy");
        for (int i = 0; i < S.prods.Count; i++) keys.Add("p:" + i);
        foreach (var key in keys)
        {
            int lv = BLv(key);
            string stars = new string('★', lv) + new string('☆', 5 - lv);
            string next = lv >= 5 ? "Meister" : "nächste Stufe: " + UpCoins(key) + " Münzen + Material";
            bool can = lv < 5 && HasMats(UpMats(lv), UpCoins(key));
            if (Row(BName(key) + "  " + stars + "\n<size=11>" + next + "</size>", can ? "Ausbauen!" : "Öffnen", true, 100))
            {
                var p = PKey(key);
                if (p != null) { panel = "prod"; panelIdx = S.prods.IndexOf(p); } else panel = key;
                scroll = Vector2.zero;
            }
        }
        GUILayout.Space(6);
        GUILayout.Label("<b>Ställe</b>", sLbl);
        StallUI("chicken");
        if (S.pasture) StallUI("cow");
        GUILayout.Space(6);
        GUILayout.Label("<b>Scheune</b> · " + Used() + " von " + S.cap + (S.capUp >= 4 ? " · mit Anbau" : ""), sLbl);
        if (GUILayout.Button("Scheune öffnen", sBtnSec, GUILayout.Height(36))) { panel = "barn"; scroll = Vector2.zero; }
        SiloUI();
        GUILayout.Space(6);
        FieldUI();
        GUILayout.Space(6);
        GUILayout.Label("<b>Baumaterial</b>: Holz " + Has("wood") + " · Steine " + Has("stone") + " · Nägel " + Has("nail") + " · Werkzeug " + Has("tool"), sLbl);
        return true;
    }
}
