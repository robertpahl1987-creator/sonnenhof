using System;
using System.Collections.Generic;
using UnityEngine;

/// Ausbau von Sonnenhof: neue Gebäude mit Stufen, Pferdestall, freie Deko, Jahreszeiten-Events,
/// Wochen-Aufgabe, täglicher Bonus, Glücksrad, Wanderhändler, Sammelalbum, Erfolge mit Titeln,
/// Wetter und Tag-Nacht-Wechsel. (Funktionen mit Freunden folgen später mit dem Server.)
public partial class Farm
{
    // ---------- Neue Gebäude ----------
    class BDef
    {
        public string id, name, desc, wall, roof; public int lv, cost; public Vector2 lot; public Recipe[] rec;
    }
    static readonly BDef[] BUILDS = {
        new BDef{ id="bees", name="Imkerei", desc="Bienenstöcke liefern Honig", lv=4, cost=350, lot=new Vector2(19,19), wall="#f0c46a", roof="#9a6a2a",
            rec=new[]{ new Recipe{o="honey",q=1,t=60,lv=4,ink=new string[0],inn=new int[0]} } },
        new BDef{ id="orchard", name="Obstgarten", desc="Apfelbäume tragen Äpfel", lv=4, cost=300, lot=new Vector2(21,21), wall="#fff1d6", roof="#7a2218",
            rec=new[]{ new Recipe{o="apple",q=3,t=90,lv=4,ink=new string[0],inn=new int[0]} } },
        new BDef{ id="press", name="Saftpresse", desc="Äpfel werden zu Saft", lv=5, cost=450, lot=new Vector2(21,19), wall="#f7d3a0", roof="#c4583a",
            rec=new[]{ new Recipe{o="juice",q=1,t=50,lv=5,ink=new[]{"apple"},inn=new[]{3}} } },
        new BDef{ id="sheep", name="Schafstall", desc="Schafe geben Wolle (brauchen Kuhfutter)", lv=6, cost=600, lot=new Vector2(19,3), wall="#fff1d6", roof="#4f7fc4",
            rec=new[]{ new Recipe{o="wool",q=2,t=70,lv=6,ink=new[]{"kfeed"},inn=new[]{1}} } },
        new BDef{ id="loom", name="Webstuhl", desc="Aus Wolle wird Stoff", lv=7, cost=800, lot=new Vector2(21,3), wall="#f0c98a", roof="#5f96d6",
            rec=new[]{ new Recipe{o="fabric",q=1,t=90,lv=7,ink=new[]{"wool"},inn=new[]{2}} } },
        new BDef{ id="pond", name="Angelteich", desc="Angeln am eigenen Teich", lv=5, cost=500, lot=new Vector2(3,19), wall="#c8925a", roof="#7a2218",
            rec=new[]{ new Recipe{o="fish",q=2,t=45,lv=5,ink=new string[0],inn=new int[0]} } },
        new BDef{ id="smoke", name="Räucherei", desc="Räucherfisch aus frischem Fisch", lv=6, cost=650, lot=new Vector2(5,21), wall="#a8a29a", roof="#9a6a2a",
            rec=new[]{ new Recipe{o="smoked",q=1,t=80,lv=6,ink=new[]{"fish"},inn=new[]{2}} } },
        new BDef{ id="grill", name="Grillhütte", desc="Gemüsespieße vom Grill", lv=5, cost=400, lot=new Vector2(19,5), wall="#f7d3a0", roof="#7a2218",
            rec=new[]{ new Recipe{o="skewer",q=1,t=40,lv=5,ink=new[]{"corn","carrot"},inn=new[]{2,1}} } },
        new BDef{ id="pastry", name="Konditorei", desc="Feine Kuchen", lv=8, cost=1200, lot=new Vector2(19,21), wall="#ffffff", roof="#c4583a",
            rec=new[]{ new Recipe{o="cake",q=1,t=120,lv=8,ink=new[]{"bread","cream","honey"},inn=new[]{1,1,1}} } },
        new BDef{ id="green", name="Gewächshaus", desc="Erdbeeren, Tomaten und Kürbisse – bei jedem Wetter", lv=7, cost=1500, lot=new Vector2(3,3), wall="#ffffff", roof="#cfe9f2",
            rec=new[]{ new Recipe{o="strawberry",q=3,t=120,lv=7,ink=new string[0],inn=new int[0]}, new Recipe{o="tomato",q=3,t=100,lv=7,ink=new string[0],inn=new int[0]}, new Recipe{o="pumpkin",q=2,t=150,lv=7,ink=new string[0],inn=new int[0]} } },
        new BDef{ id="kitchen", name="Hofküche", desc="Gerichte, die deinen Hof beschleunigen", lv=7, cost=900, lot=new Vector2(5.6f,3), wall="#f7e3c0", roof="#9a3a2a",
            rec=new[]{ new Recipe{o="soup",q=1,t=60,lv=7,ink=new[]{"tomato","carrot"},inn=new[]{2,2}}, new Recipe{o="jam",q=1,t=50,lv=7,ink=new[]{"strawberry"},inn=new[]{3}}, new Recipe{o="stew",q=1,t=80,lv=7,ink=new[]{"pumpkin","milk","carrot"},inn=new[]{1,1,1}} } },
        new BDef{ id="mine", name="Mine", desc="Erz, Kohle und seltene Edelsteine (Bergleute brauchen Brot)", lv=9, cost=2500, lot=new Vector2(0.4f,12), wall="#8d867c", roof="#5a5a60",
            rec=new[]{ new Recipe{o="ore",q=2,t=90,lv=9,ink=new[]{"bread"},inn=new[]{1}}, new Recipe{o="coal",q=2,t=60,lv=9,ink=new[]{"bread"},inn=new[]{1}}, new Recipe{o="gem",q=1,t=300,lv=9,ink=new[]{"bread"},inn=new[]{3}} } },
        new BDef{ id="smith", name="Schmiede", desc="Aus Erz und Kohle wird Werkzeug", lv=10, cost=1800, lot=new Vector2(3,5.6f), wall="#b0a89a", roof="#4a4a52",
            rec=new[]{ new Recipe{o="tool",q=1,t=120,lv=10,ink=new[]{"ore","coal"},inn=new[]{2,1}}, new Recipe{o="nail",q=4,t=60,lv=10,ink=new[]{"ore"},inn=new[]{1}} } },
        new BDef{ id="saw", name="Sägewerk", desc="Holz für den Ausbau deiner Gebäude", lv=3, cost=400, lot=new Vector2(0.4f,16.6f), wall="#c8925a", roof="#6e4a2a",
            rec=new[]{ new Recipe{o="wood",q=2,t=90,lv=3,ink=new string[0],inn=new int[0]}, new Recipe{o="nail",q=2,t=120,lv=6,ink=new[]{"wood"},inn=new[]{1}} } },
        new BDef{ id="herbs", name="Kräutergarten", desc="Minze, Lavendel, Kamille – Tee, Duftsäckchen und Heilsalbe", lv=5, cost=600, lot=new Vector2(-2.6f,9.8f), wall="#b8885a", roof="#6e4a2a",
            rec=new[]{ new Recipe{o="mint",q=2,t=70,lv=5,ink=new string[0],inn=new int[0]}, new Recipe{o="lavender",q=2,t=90,lv=5,ink=new string[0],inn=new int[0]}, new Recipe{o="chamomile",q=2,t=80,lv=5,ink=new string[0],inn=new int[0]},
                       new Recipe{o="tea",q=1,t=60,lv=5,ink=new[]{"mint","chamomile"},inn=new[]{2,1}}, new Recipe{o="sachet",q=1,t=80,lv=5,ink=new[]{"lavender"},inn=new[]{2}}, new Recipe{o="salve",q=1,t=100,lv=5,ink=new[]{"chamomile","lavender"},inn=new[]{2,1}} } },
        new BDef{ id="weather", name="Wetterstation", desc="Einmal am Tag Regen oder Sonne bestellen", lv=8, cost=1500, lot=new Vector2(-2.6f,14.4f), wall="#e8e8ee", roof="#3a6ea8",
            rec=new Recipe[0] },
        new BDef{ id="quarry", name="Steinbruch", desc="Steine für stabile Ausbauten", lv=4, cost=500, lot=new Vector2(0.4f,7.6f), wall="#b0aba2", roof="#7d776e",
            rec=new[]{ new Recipe{o="stone",q=2,t=100,lv=4,ink=new string[0],inn=new int[0]} } },
    };
    static readonly Vector2 HORSE_LOT = new Vector2(21, 5);
    BDef BDefOf(string id) { foreach (var b in BUILDS) if (b.id == id) return b; return null; }
    Prod ProdOf(string id) { return S.prods.Find(p => p.id == id); }
    int MaxQueue(Prod p) { return BSlots(KeyOfProd(p)); }
    float SpeedOf(Prod p) { return BSpeed(KeyOfProd(p)); }
    int UpgradeCost(BDef d, Prod p) { return d.cost * p.lv; }

    bool LotUsed(float x, float z)
    {
        foreach (var p in S.prods) { var d = BDefOf(p.id); if (d != null && Mathf.Abs(x - d.lot.x) < 1.6f && Mathf.Abs(z - d.lot.y) < 1.6f) return true; }
        if (S.horse && Mathf.Abs(x - HORSE_LOT.x) < 1.6f && Mathf.Abs(z - HORSE_LOT.y) < 1.6f) return true;
        return false;
    }

    void ExtraGoods(List<string> l)
    {
        foreach (var p in S.prods) { var d = BDefOf(p.id); if (d != null) foreach (var r in d.rec) if (!l.Contains(r.o)) l.Add(r.o); Recipe mr; if (p.lv >= 5 && d != null && MASTER.TryGetValue(p.id, out mr) && !l.Contains(mr.o)) l.Add(mr.o); }
        foreach (var k in new[] { "mill", "bakery", "dairy" }) { Recipe mr; if (BLv(k) >= 5 && (k != "dairy" || S.dairy) && MASTER.TryGetValue(k, out mr) && !l.Contains(mr.o)) l.Add(mr.o); }
    }

    void ShopExtra()
    {
        GUILayout.Space(10);
        ShopMore();
        GUILayout.Label("<b>Neue Gebäude</b>", sLbl);
        foreach (var d in BUILDS)
        {
            if (ProdOf(d.id) != null) continue;
            if (Row(d.name + " · " + d.desc + " · ab Level " + d.lv, d.cost + " Münzen", S.lv >= d.lv && S.coins >= d.cost))
            {
                S.coins -= d.cost; S.prods.Add(new Prod { id = d.id }); GainXP(5);
                forestKey = -1; RebuildExtra(); Toast(d.name + " gebaut!"); Commit();
            }
        }
        if (!S.horse && Row("Pferdestall · Pferd bringt Lieferungen schneller: +15 % Münzen bei Aufträgen · ab Level 6", "900 Münzen", S.lv >= 6 && S.coins >= 900))
        { S.coins -= 900; S.horse = true; forestKey = -1; RebuildExtra(); Toast("Dein Pferd ist da!"); Commit(); }
        GUILayout.Space(10);
        GUILayout.Label("<b>Deko</b> – frei auf dem Hof platzieren", sLbl);
        foreach (var dd in DECOS)
        {
            if (dd.evt != "" ) continue;
            if (Row(dd.name + (dd.lv > 1 ? " · ab Level " + dd.lv : ""), dd.cost + " Münzen", S.lv >= dd.lv && S.coins >= dd.cost))
            { S.coins -= dd.cost; StartPlacing(dd.id); }
        }
    }

    // ---------- Gebäude in der Welt ----------
    Transform extraRoot; string extraKey = "";
    string ExtraKey() { var sb = new System.Text.StringBuilder(); foreach (var p in S.prods) sb.Append(p.id).Append(p.lv); sb.Append(S.horse).Append(S.deco.Count); return sb.ToString(); }
    void RebuildExtraIfNeeded() { if (world != null && ExtraKey() != extraKey) RebuildExtra(); }
    void RebuildExtra()
    {
        if (world == null) return;
        extraKey = ExtraKey();
        BuildForest();
        if (extraRoot != null) Destroy(extraRoot.gameObject);
        extraRoot = new GameObject("Ausbau2").transform; extraRoot.SetParent(world, false);
        for (int i = 0; i < S.prods.Count; i++)
        {
            var p = S.prods[i]; var d = BDefOf(p.id); if (d == null) continue;
            float x = d.lot.x, z = d.lot.y;
            var g = Group(d.name, extraRoot, "prod", i, new Vector3(x, 0.8f, z), new Vector3(2.4f, 1.6f, 2.4f));
            Box(g, x - 1.3f, -0.03f, z - 1.3f, x + 1.3f, 0.01f, z + 1.3f, "#9c7a52");
            switch (d.id)
            {
                case "bees":
                    for (int k = 0; k < 4; k++)
                    {
                        float bx = x - 0.75f + (k % 2) * 1.5f, bz = z - 0.6f + (k / 2) * 1.2f;
                        Box(g, bx - 0.22f, 0, bz - 0.18f, bx + 0.22f, 0.12f, bz + 0.18f, "#6e4a2a");
                        Box(g, bx - 0.2f, 0.12f, bz - 0.16f, bx + 0.2f, 0.42f, bz + 0.16f, "#f0c46a");
                        Box(g, bx - 0.24f, 0.42f, bz - 0.2f, bx + 0.24f, 0.47f, bz + 0.2f, "#c8925a");
                    }
                    break;
                case "orchard":
                    for (int k = 0; k < 4; k++)
                    {
                        float ax = x - 0.65f + (k % 2) * 1.3f, az = z - 0.65f + (k / 2) * 1.3f;
                        Cyl(g, ax, az, 0, 0.55f, 0.05f, "#7a5230");
                        Sph(g, ax, 0.85f, az, 0.42f, 0.36f, 0.42f, "#4f9e35");
                        for (int f = 0; f < 6; f++) Sph(g, ax + Mathf.Cos(f * 1.1f) * 0.33f, 0.75f + (f % 3) * 0.1f, az + Mathf.Sin(f * 1.1f) * 0.33f, 0.05f, 0.05f, 0.05f, "#d6302a", 0.4f);
                    }
                    break;
                case "pond":
                    var w = Cyl(g, x, z, -0.05f, 0.02f, 1.15f, "#2f95c8", 0.9f);
                    Cyl(g, x, z, -0.06f, 0.015f, 1.25f, "#a8a29a");
                    w.transform.localPosition = new Vector3(x, 0.02f, z);
                    Box(g, x + 0.6f, 0.05f, z - 0.2f, x + 1.4f, 0.1f, z + 0.2f, "#c8925a");
                    for (int r = 0; r < 5; r++) Cyl(g, x - 0.9f + r * 0.12f, z + 0.9f, 0, 0.35f, 0.012f, "#5a7a3a");
                    break;
                case "mine": case "smith": case "green": case "kitchen":
                    BuildMore(g, d, x, z); break;
                case "saw": case "quarry":
                    BuildUpgradeModels(g, d, x, z); break;
                case "herbs": case "weather":
                    BuildPlusModels(g, d, x, z); break;
                case "sheep":
                    House(g, x - 1f, z - 1f, 0.1f, 1.3f, 0.2f, 1.2f, 0.7f, 0.5f, d.wall, d.roof, false);
                    Fence(g, x - 1.2f, z + 0.3f, x + 1.2f, z + 0.3f); Fence(g, x + 1.2f, z - 1.2f, x + 1.2f, z + 1.2f);
                    for (int k = 0; k < 3; k++) { float sx = x + 0.4f + (k % 2) * 0.4f, sz = z + 0.6f + k * 0.18f; Sph(g, sx, 0.22f, sz, 0.18f, 0.13f, 0.12f, "#f3f0ea"); Sph(g, sx + 0.17f, 0.27f, sz, 0.06f, 0.06f, 0.05f, "#3a3a40"); }
                    break;
                default:
                    House(g, x - 1f, z - 1f, 0.15f, 1.85f, 0.25f, 1.75f, 0.9f, 0.65f, d.wall, d.roof, d.id == "smoke" || d.id == "grill" || d.id == "pastry");
                    if (d.id == "press") { Cyl(g, x + 1.05f, z + 0.9f, 0, 0.35f, 0.18f, "#8a5a30"); Sph(g, x + 1.05f, 0.4f, z + 0.9f, 0.12f, 0.08f, 0.12f, "#d6302a"); }
                    if (d.id == "loom") { Box(g, x + 0.8f, 0, z + 0.85f, x + 1.25f, 0.5f, z + 1.2f, "#b8885a"); }
                    if (d.id == "grill") { Cyl(g, x + 0.95f, z + 0.95f, 0, 0.35f, 0.15f, "#3a3a40"); }
                    break;
            }
            // Stufe als kleine Fahne
            StageDecor(g, x, z, p.lv);
        }
        if (S.horse)
        {
            float x = HORSE_LOT.x, z = HORSE_LOT.y;
            var g = Group("Pferdestall", extraRoot, null);
            House(g, x - 1f, z - 1f, 0.1f, 1.5f, 0.2f, 1.3f, 0.85f, 0.55f, "#c8402f", "#7a2218", false);
            // Pferd aus Grundformen
            float hx = x + 0.7f, hz = z + 0.7f;
            Sph(g, hx, 0.55f, hz, 0.32f, 0.17f, 0.15f, "#7a4a26");
            foreach (var o in new[] { new Vector2(-0.2f, -0.07f), new Vector2(-0.2f, 0.07f), new Vector2(0.2f, -0.07f), new Vector2(0.2f, 0.07f) }) Cyl(g, hx + o.x, hz + o.y, 0, 0.45f, 0.03f, "#5a361b");
            var neck = Cyl(g, hx + 0.32f, hz, 0.55f, 0.85f, 0.07f, "#7a4a26"); neck.transform.localRotation = Quaternion.Euler(0, 0, -30);
            Sph(g, hx + 0.46f, 0.9f, hz, 0.13f, 0.07f, 0.07f, "#7a4a26");
            Box(g, hx + 0.2f, 0.75f, hz - 0.01f, hx + 0.36f, 0.95f, hz + 0.01f, "#2a1a10");
        }
        StaticBatchingUtility.Combine(extraRoot.gameObject);
        RebuildDeco();
    }

    void RefreshExtra(long t)
    {
        foreach (var p in S.prods)
        {
            var d = BDefOf(p.id);
            if (d != null && p.q.Exists(j => j.e <= t)) Sph(dyn, d.lot.x, 2.2f, d.lot.y, 0.18f, 0.18f, 0.18f, "#5cb83a", 0.5f);
        }
    }

    // ---------- Deko ----------
    class DDef { public string id, name, evt = ""; public int cost, lv = 1; }
    static readonly DDef[] DECOS = {
        new DDef{ id="bench", name="Holzbank", cost=40 },
        new DDef{ id="lantern", name="Laterne (leuchtet nachts)", cost=60 },
        new DDef{ id="flowers", name="Blumenbeet", cost=35 },
        new DDef{ id="fountain", name="Brunnen", cost=250, lv=4 },
        new DDef{ id="scarecrow", name="Vogelscheuche", cost=80, lv=2 },
        new DDef{ id="fence", name="Zaunstück", cost=15 },
        new DDef{ id="statue", name="Hahn-Statue", cost=500, lv=8 },
        new DDef{ id="path", name="Kiesweg (mehrere hintereinander legen)", cost=5 },
        new DDef{ id="stoneway", name="Steinweg (mehrere hintereinander legen)", cost=10, lv=3 },
        new DDef{ id="hedge", name="Hecke (mehrere hintereinander)", cost=12, lv=2 },
        new DDef{ id="lights", name="Lichterkette (leuchtet abends)", cost=90, lv=3 },
        new DDef{ id="goldwell", name="Goldener Brunnen", evt="award" },
        new DDef{ id="advstar", name="Adventsstern", evt="award" },
        new DDef{ id="calstatue", name="Kalender-Säule", evt="award" },
        new DDef{ id="xmastree", name="Weihnachtsbaum", evt="xmas", cost=8 },
        new DDef{ id="snowman", name="Schneemann", evt="xmas", cost=5 },
        new DDef{ id="eggdeco", name="Riesen-Osterei", evt="easter", cost=6 },
        new DDef{ id="parasol", name="Sonnenschirm", evt="summer", cost=6 },
        new DDef{ id="pumpkin", name="Kürbisberg", evt="harvest", cost=6 },
        new DDef{ id="swing", name="Omas Schaukel", evt="story" },
        new DDef{ id="workbench", name="Opas Werkbank", evt="story" },
        new DDef{ id="windwheel", name="Windrad", evt="story" },
        new DDef{ id="gazebo", name="Omas Pavillon", evt="story" },
        new DDef{ id="goldstatue", name="Goldene Event-Statue", evt="pass" },
        new DDef{ id="cupgold", name="Goldpokal", evt="award" },
        new DDef{ id="cupsilver", name="Silberpokal", evt="award" },
        new DDef{ id="cupbronze", name="Bronzepokal", evt="award" },
    };
    DDef DecoDef(string id) { foreach (var d in DECOS) if (d.id == id) return d; return null; }
    string placing = null; int moveIdx = -1;
    Transform decoRoot;
    readonly List<Light> lanternLights = new List<Light>();

    void StartPlacing(string id) { placing = id; moveIdx = -1; panel = ""; Toast("Tippe auf die Wiese, wo " + DecoDef(id).name + " stehen soll."); }

    bool TapPlace(Vector2 sp)
    {
        if (placing == null) return false;
        Vector3 g;
        if (!Ground(sp, out g)) return true;
        if (g.x < 2.5f || g.x > 22.5f || g.z < 2.5f || g.z > 22.5f || Blocked(g.x, g.z) || LotUsed(g.x, g.z)) { Toast("Hier ist kein Platz – such eine freie Stelle."); return true; }
        if (moveIdx >= 0 && moveIdx < S.deco.Count) { S.deco[moveIdx].x = g.x; S.deco[moveIdx].z = g.z; }
        else { S.deco.Add(new Deco { k = placing, x = g.x, z = g.z, r = yaw + 180f }); Track("deco", 1); }
        bool wasMove = moveIdx >= 0; string was = placing;
        moveIdx = -1;
        Toast(DecoDef(placing).name + " aufgestellt!");
        placing = null; RebuildDeco(); Commit();
        if (!wasMove && MULTI_DECO.Contains(was) && S.coins >= DecoDef(was).cost) { S.coins -= DecoDef(was).cost; placing = was; Toast("Weiter legen – oder Abbrechen tippen"); }
        return true;
    }

    void RebuildDeco()
    {
        if (world == null) return;
        if (decoRoot != null) Destroy(decoRoot.gameObject);
        lanternLights.Clear();
        decoRoot = new GameObject("Deko").transform; decoRoot.SetParent(world, false);
        for (int i = 0; i < S.deco.Count; i++)
        {
            var d = S.deco[i];
            var g = Group("Deko_" + d.k, decoRoot, "deco", i, new Vector3(0, 0.4f, 0), new Vector3(0.8f, 0.8f, 0.8f));
            g.localPosition = new Vector3(d.x, 0, d.z); g.localRotation = Quaternion.Euler(0, d.r, 0);
            switch (d.k)
            {
                case "bench":
                    Box(g, -0.4f, 0.2f, -0.12f, 0.4f, 0.25f, 0.12f, "#b8885a"); Box(g, -0.4f, 0.25f, 0.1f, 0.4f, 0.5f, 0.14f, "#b8885a");
                    Box(g, -0.36f, 0, -0.1f, -0.3f, 0.2f, 0.1f, "#3a3a40"); Box(g, 0.3f, 0, -0.1f, 0.36f, 0.2f, 0.1f, "#3a3a40"); break;
                case "lantern":
                    Cyl(g, 0, 0, 0, 1.1f, 0.03f, "#2a2a30"); Box(g, -0.09f, 1.1f, -0.09f, 0.09f, 1.32f, 0.09f, "#fff4c2", 0.6f); Box(g, -0.12f, 1.32f, -0.12f, 0.12f, 1.36f, 0.12f, "#2a2a30");
                    var l = new GameObject("Licht").AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.localPosition = new Vector3(0, 1.2f, 0);
                    l.type = LightType.Point; l.range = 3.5f; l.color = new Color(1f, 0.8f, 0.5f); l.intensity = 0; l.shadows = LightShadows.None; lanternLights.Add(l); break;
                case "flowers":
                    Box(g, -0.35f, 0, -0.2f, 0.35f, 0.1f, 0.2f, "#7a4a26");
                    string[] fc = { "#e64b5c", "#f5d33b", "#8a5fd1", "#ff8a3d", "#f3f0ea" };
                    for (int k = 0; k < 10; k++) Sph(g, -0.28f + (k % 5) * 0.14f, 0.16f, -0.08f + (k / 5) * 0.16f, 0.05f, 0.04f, 0.05f, fc[k % 5], 0.2f); break;
                case "fountain":
                    Cyl(g, 0, 0, 0, 0.25f, 0.6f, "#a8a29a"); Cyl(g, 0, 0, 0.2f, 0.26f, 0.52f, "#2f95c8", 0.9f);
                    Cyl(g, 0, 0, 0.25f, 0.8f, 0.08f, "#a8a29a"); Cyl(g, 0, 0, 0.8f, 0.86f, 0.25f, "#a8a29a"); break;
                case "scarecrow":
                    Cyl(g, 0, 0, 0, 1.1f, 0.03f, "#7a5230"); var arm = Cyl(g, 0, 0, 0.7f, 0.74f, 0.4f, "#7a5230"); arm.transform.localScale = new Vector3(0.9f, 0.02f, 0.05f);
                    Sph(g, 0, 0.75f, 0, 0.16f, 0.22f, 0.12f, "#3f6b4a"); Sph(g, 0, 1.12f, 0, 0.1f, 0.1f, 0.1f, "#e8c56a"); Cyl(g, 0, 0, 1.18f, 1.24f, 0.18f, "#c8925a"); break;
                case "fence":
                    Fence(g, -0.5f, 0, 0.5f, 0); break;
                case "statue":
                    Box(g, -0.3f, 0, -0.3f, 0.3f, 0.4f, 0.3f, "#a8a29a"); Sph(g, 0, 0.65f, 0, 0.2f, 0.18f, 0.14f, "#d6a630", 0.8f);
                    Sph(g, 0.14f, 0.85f, 0, 0.09f, 0.1f, 0.08f, "#d6a630", 0.8f); Sph(g, -0.17f, 0.78f, 0, 0.06f, 0.15f, 0.12f, "#d6a630", 0.8f); break;
                case "xmastree":
                    Cyl(g, 0, 0, 0, 0.2f, 0.06f, "#7a5230");
                    for (int k = 0; k < 3; k++) Prim(PrimitiveType.Capsule, g, new Vector3(0, 0.45f + k * 0.32f, 0), new Vector3(0.7f - k * 0.18f, 0.35f, 0.7f - k * 0.18f), "#2f7a2a");
                    string[] bc = { "#d6302a", "#f5d33b", "#5f96d6" };
                    for (int k = 0; k < 9; k++) Sph(g, Mathf.Cos(k * 2.2f) * (0.33f - k * 0.025f), 0.35f + k * 0.1f, Mathf.Sin(k * 2.2f) * (0.33f - k * 0.025f), 0.04f, 0.04f, 0.04f, bc[k % 3], 0.7f);
                    Sph(g, 0, 1.38f, 0, 0.07f, 0.07f, 0.07f, "#ffd23f", 0.8f); break;
                case "snowman":
                    Sph(g, 0, 0.25f, 0, 0.25f, 0.24f, 0.25f, "#fbfbf8"); Sph(g, 0, 0.62f, 0, 0.18f, 0.17f, 0.18f, "#fbfbf8"); Sph(g, 0, 0.9f, 0, 0.12f, 0.12f, 0.12f, "#fbfbf8");
                    Sph(g, 0.12f, 0.9f, 0, 0.06f, 0.02f, 0.02f, "#ff8a3d"); Cyl(g, 0, 0, 1.0f, 1.16f, 0.08f, "#2a2a30"); break;
                case "eggdeco":
                    Sph(g, 0, 0.4f, 0, 0.3f, 0.4f, 0.3f, "#8fb8ff", 0.5f); Sph(g, 0, 0.42f, 0, 0.305f, 0.08f, 0.305f, "#f5d33b", 0.5f); break;
                case "parasol":
                    Cyl(g, 0, 0, 0, 1.2f, 0.02f, "#ffffff"); var top = Prim(PrimitiveType.Sphere, g, new Vector3(0, 1.15f, 0), new Vector3(1.3f, 0.35f, 1.3f), "#e64b5c"); break;
                case "pumpkin":
                    for (int k = 0; k < 4; k++) Sph(g, (k % 2) * 0.3f - 0.15f, 0.14f + (k / 3) * 0.22f, (k / 2 % 2) * 0.28f - 0.14f, 0.16f, 0.13f, 0.16f, "#ff8a3d", 0.3f); break;
                default: DecoMore(g, d.k); break;
            }
        }
    }

    // ---------- Jahreszeiten-Events ----------
    class Evt { public string id, name, good, info; public int m0, d0, m1, d1; }
    static readonly Evt[] EVENTS = {
        new Evt{ id="xmas", name="Weihnachtsmarkt", good="cake", info="Liefere Aufträge für Weihnachtssterne. Kuchen bringen doppelt.", m0=11, d0=20, m1=1, d1=6 },
        new Evt{ id="easter", name="Osterhof", good="egg", info="Liefere Aufträge für Ostereier-Marken. Eier bringen doppelt.", m0=3, d0=20, m1=4, d1=25 },
        new Evt{ id="summer", name="Sommerfest", good="juice", info="Liefere Aufträge für Sonnen-Marken. Apfelsaft bringt doppelt.", m0=6, d0=15, m1=8, d1=31 },
        new Evt{ id="harvest", name="Erntefest", good="bread", info="Liefere Aufträge für Ähren-Marken. Brot bringt doppelt.", m0=9, d0=15, m1=10, d1=31 },
    };
    Evt CurrentEvent()
    {
        var n = DateTime.Now; int md = n.Month * 100 + n.Day;
        foreach (var e in EVENTS)
        {
            int a = e.m0 * 100 + e.d0, b = e.m1 * 100 + e.d1;
            if (a <= b ? (md >= a && md <= b) : (md >= a || md <= b)) return e;
        }
        return null;
    }

    void OnOrderDone(Order o)
    {
        Track("orders", 1);
        if (S.horse) { int bonus = Mathf.RoundToInt(o.coins * 0.15f); S.coins += bonus; }
        var e = CurrentEvent();
        if (e != null) { int tk = 1; foreach (var x in o.it) if (x.k == e.good) tk++; S.tokens += tk; Toast("+" + tk + " Event-Marke" + (tk > 1 ? "n" : "")); }
        foreach (var x in o.it) Track("sold:" + x.k, x.n);
        OrderMore(o);
    }

    // ---------- Wochen-Aufgabe ----------
    static readonly string[] WEEK_GOODS = { "bread", "egg", "milk", "cheese", "honey", "juice", "wheat", "cake" };
    static readonly int[] WEEK_AMOUNT = { 40, 60, 40, 15, 25, 20, 150, 8 };
    int WeekNow() { return (int)((DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 86400 + 3) / 7); }
    int WeekIdx() { return WeekNow() % WEEK_GOODS.Length; }
    void CheckWeek()
    {
        int w = WeekNow();
        if (S.weekId != w) { S.weekId = w; S.weekBase = Stat("got:" + WEEK_GOODS[WeekIdx()]); S.weekDone = false; }
    }
    int WeekProgress() { return Stat("got:" + WEEK_GOODS[WeekIdx()]) - S.weekBase; }

    // ---------- Täglicher Bonus und Glücksrad ----------
    int Today() { return (int)(DateTimeOffset.Now.ToUnixTimeSeconds() / 86400); }
    static readonly string[] DAILY = { "30 Münzen", "6 Weizen", "50 Münzen", "4 Hühnerfutter", "80 Münzen", "3 Brot", "200 Münzen + 3 Marken" };
    void GiveDaily(int day)
    {
        switch (day)
        {
            case 1: S.coins += 30; break; case 2: Add("wheat", 6); break; case 3: S.coins += 50; break; case 4: Add("cfeed", 4); break;
            case 5: S.coins += 80; break; case 6: Add("bread", 3); break; default: S.coins += 200; S.tokens += 3; break;
        }
    }
    static readonly string[] WHEEL = { "20 Münzen", "5 Weizen", "50 Münzen", "10 EP", "2 Brot", "100 Münzen", "3 Kuhfutter", "2 Marken" };
    float wheelAngle, wheelSpeed; int wheelResult = -1;
    void GiveWheel(int i)
    {
        switch (i)
        {
            case 0: S.coins += 20; break; case 1: Add("wheat", 5); break; case 2: S.coins += 50; break; case 3: GainXP(10); break;
            case 4: Add("bread", 2); break; case 5: S.coins += 100; break; case 6: Add("kfeed", 3); break; default: S.tokens += 2; break;
        }
        Toast("Glücksrad: " + WHEEL[i] + "!"); Commit();
    }

    // ---------- Wanderhändler ----------
    long TraderBlock() { return DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 7200; }
    bool TraderHere() { return (DateTimeOffset.UtcNow.ToUnixTimeSeconds() % 7200) < 1800 && S.lv >= 2; }
    int TraderMinutes() { return (int)((1800 - DateTimeOffset.UtcNow.ToUnixTimeSeconds() % 7200) / 60); }
    Transform trader;
    void SyncTrader()
    {
        bool here = TraderHere();
        if (here && trader == null)
        {
            trader = Group("Wanderhaendler", world, "trader", 0, new Vector3(0, 0.6f, 0), new Vector3(1.6f, 1.2f, 1.2f));
            trader.localPosition = new Vector3(17.2f, 0, 10.6f);
            Box(trader, -0.6f, 0.3f, -0.35f, 0.6f, 0.75f, 0.35f, "#8a5a30");
            foreach (var w in new[] { -0.4f, 0.4f }) { var wh = Cyl(trader, w, 0.38f, 0, 0.06f, 0.28f, "#6e4a2a"); wh.transform.localRotation = Quaternion.Euler(90, 0, 0); wh.transform.localPosition = new Vector3(w, 0.28f, 0.38f); }
            var cover = Prim(PrimitiveType.Sphere, trader, new Vector3(0, 0.8f, 0), new Vector3(1.25f, 0.6f, 0.75f), "#e6c97a");
            Sph(trader, -0.2f, 0.85f, 0.38f, 0.08f, 0.08f, 0.02f, "#d6302a");
            var look = new HumanLook { skin = C("#e0b48c"), hair = C("#4a2a18"), shirt = C("#6b3f8a"), pants = C("#3a3a40"), shoes = C("#2a1a10"), eyes = Creatures.EyeColors[0], hat = "cap", hatColor = C("#2a2a30"), beard = true, height = 1.75f };
            var hf = HumanFigure.Create(trader, look, 0.95f); hf.transform.localPosition = new Vector3(0.95f, 0, 0.1f);
            var mark = Sph(trader, 0, 1.7f, 0, 0.12f, 0.12f, 0.12f, "#8a5fd1", 0.6f); mark.name = "Marke";
        }
        else if (!here && trader != null) { Destroy(trader.gameObject); trader = null; }
    }
    class Deal { public string k; public int n, price; public bool buy; }
    List<Deal> Deals()
    {
        var r = new System.Random((int)(TraderBlock() % 100000));
        var pool = Unlocked();
        var l = new List<Deal>();
        for (int i = 0; i < 2; i++) { string k = pool[r.Next(pool.Count)]; l.Add(new Deal { k = k, n = 2 + r.Next(4), price = 0, buy = false }); }
        string rare = new[] { "honey", "cream", "cheese", "juice", "wool" }[r.Next(5)];
        l.Add(new Deal { k = rare, n = 1 + r.Next(3), buy = true });
        foreach (var d in l) d.price = Mathf.RoundToInt(VAL[d.k] * d.n * (d.buy ? 1.3f : 1.8f));
        return l;
    }
    readonly HashSet<string> dealsDone = new HashSet<string>();

    // ---------- Album und Erfolge ----------
    int Stat(string k) { var i = S.stats.Find(x => x.k == k); return i == null ? 0 : i.n; }
    void Track(string k, int n)
    {
        var i = S.stats.Find(x => x.k == k); if (i == null) { i = new Item { k = k }; S.stats.Add(i); }
        i.n += n;
    }
    class Ach { public string id, name, title, stat, info; public int goal, reward; }
    static readonly Ach[] ACHS = {
        new Ach{ id="harvest", name="Erntehelfer", title="Erntehelfer", stat="got:wheat", goal=100, reward=100, info="100 Weizen ernten" },
        new Ach{ id="baker", name="Meisterbäcker", title="Meisterbäcker", stat="got:bread", goal=50, reward=250, info="50 Brote backen" },
        new Ach{ id="dairy", name="Käsekönig", title="Käsekönig", stat="got:cheese", goal=30, reward=300, info="30 Käse herstellen" },
        new Ach{ id="orders", name="Händler", title="Händler", stat="orders", goal=50, reward=300, info="50 Aufträge liefern" },
        new Ach{ id="orders2", name="Großhändler", title="Großhändler", stat="orders", goal=250, reward=1000, info="250 Aufträge liefern" },
        new Ach{ id="eggs", name="Hühnerflüsterer", title="Hühnerflüsterer", stat="got:egg", goal=100, reward=200, info="100 Eier sammeln" },
        new Ach{ id="milk", name="Viehbaron", title="Viehbaron", stat="got:milk", goal=100, reward=300, info="100 Milch melken" },
        new Ach{ id="bees", name="Imkermeister", title="Imkermeister", stat="got:honey", goal=40, reward=300, info="40 Honig ernten" },
        new Ach{ id="fish", name="Angelkönig", title="Angelkönig", stat="got:fish", goal=50, reward=300, info="50 Fische angeln" },
        new Ach{ id="deco", name="Gestalter", title="Gestalter", stat="deco", goal=15, reward=200, info="15 Deko-Stücke aufstellen" },
        new Ach{ id="cake", name="Zuckerbäcker", title="Zuckerbäcker", stat="got:cake", goal=20, reward=600, info="20 Kuchen backen" },
    };

    void AlbumTab()
    {
        int seen = 0; foreach (var k in NAME.Keys) if (Stat("got:" + k) > 0) seen++;
        GUILayout.Label("<b>Sammelalbum</b> · " + seen + " von " + NAME.Count + " Waren entdeckt", sLbl);
        foreach (var k in NAME.Keys)
        {
            bool has = Stat("got:" + k) > 0, claimed = S.album.Contains(k);
            string txt = has ? NAME[k] + " · " + Stat("got:" + k) + " gesammelt" : "??? (noch nicht entdeckt)";
            if (has && !claimed) { if (Row(txt, "+" + (VAL[k] * 3) + " Münzen", true, 140)) { S.album.Add(k); S.coins += VAL[k] * 3; Commit(); } }
            else GUILayout.Label((claimed ? "✓ " : "· ") + txt, sLbl);
        }
        if (seen == NAME.Count && !S.ach.Contains("album")) { if (Row("Album komplett! Titel „Sammler“", "+1000", true, 120)) { S.ach.Add("album"); S.coins += 1000; S.title = "Sammler"; Commit(); } }
    }

    void AchTab()
    {
        GUILayout.Label("<b>Erfolge</b>" + (S.title != "" ? " · dein Titel: <b>" + S.title + "</b>" : ""), sLbl);
        foreach (var a in ACHS)
        {
            int v = Stat(a.stat); bool done = v >= a.goal, claimed = S.ach.Contains(a.id);
            string txt = a.name + " – " + a.info + " (" + Mathf.Min(v, a.goal) + "/" + a.goal + ")";
            if (done && !claimed) { if (Row(txt, "+" + a.reward, true, 110)) { S.ach.Add(a.id); S.coins += a.reward; S.title = a.title; Toast("Neuer Titel: " + a.title); Commit(); } }
            else if (claimed) { if (Row("✓ " + txt, S.title == a.title ? "aktiv" : "Titel", S.title != a.title, 90)) { S.title = a.title; Commit(); } }
            else GUILayout.Label("· " + txt, sLbl);
        }
    }

    // ---------- Wetter und Tag-Nacht ----------
    bool raining;
    Transform rainRoot; readonly List<Transform> drops = new List<Transform>();
    bool IsRainHour() { if (S != null && S.rainUntil > Now()) return true; if (S != null && S.sunUntil > Now()) return false; long h = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 3600; return Hash((int)(h % 100000), 7) < 0.18f; }
    float baseSun = 1.3f;

    void UpdateSky()
    {
        var n = DateTime.Now; float hour = n.Hour + n.Minute / 60f;
        // Tageslicht: 0 = Nacht, 1 = Mittag
        float day = Mathf.Clamp01(Mathf.Sin((hour - 6f) / 14f * Mathf.PI) * 1.4f);
        float dusk = Mathf.Clamp01(1f - Mathf.Abs(hour - 19.5f) / 1.8f) + Mathf.Clamp01(1f - Mathf.Abs(hour - 6.8f) / 1.5f);
        float rainF = raining ? 0.55f : 1f;
        sun.intensity = Mathf.Lerp(0.12f, baseSun, day) * rainF;
        sun.color = Color.Lerp(new Color(1f, 0.92f, 0.78f), new Color(1f, 0.6f, 0.38f), Mathf.Clamp01(dusk));
        if (day < 0.05f) sun.color = new Color(0.55f, 0.65f, 0.95f);   // Mondlicht
        float amb = Mathf.Lerp(0.25f, 1f, day) * (raining ? 0.8f : 1f);
        RenderSettings.ambientSkyColor = new Color(0.56f, 0.66f, 0.82f) * amb;
        RenderSettings.ambientEquatorColor = new Color(0.46f, 0.48f, 0.42f) * amb;
        RenderSettings.ambientGroundColor = new Color(0.24f, 0.21f, 0.16f) * amb;
        RenderSettings.fogColor = Color.Lerp(new Color(0.08f, 0.1f, 0.18f), raining ? new Color(0.6f, 0.64f, 0.68f) : new Color(0.74f, 0.82f, 0.88f), day);
        if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Exposure")) RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(0.15f, raining ? 0.8f : 1.25f, day));
        if (cam.clearFlags == CameraClearFlags.SolidColor) cam.backgroundColor = RenderSettings.fogColor;
        bool night = day < 0.25f;
        foreach (var l in lanternLights) if (l != null) l.intensity = night ? 1.6f : 0f;
    }

    void UpdateRain()
    {
        if (!raining) { if (rainRoot != null) rainRoot.gameObject.SetActive(false); return; }
        if (rainRoot == null)
        {
            rainRoot = new GameObject("Regen").transform;
            for (int i = 0; i < 260; i++)
            {
                var d = Prim(PrimitiveType.Cube, rainRoot, Vector3.zero, new Vector3(0.012f, 0.35f, 0.012f), "#b8c8d8", 0.6f).transform;
                d.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                drops.Add(d);
            }
        }
        rainRoot.gameObject.SetActive(true);
        rainRoot.position = target;
        float t = Time.time;
        for (int i = 0; i < drops.Count; i++)
        {
            float fx = Hash(i, 1) * 24f - 12f, fz = Hash(1, i) * 24f - 12f, sp = 9f + Hash(i, 2) * 3f;
            float y = 10f - ((t * sp + Hash(i, 3) * 10f) % 10f);
            drops[i].localPosition = new Vector3(fx + y * 0.06f, y, fz);
        }
    }

    // ---------- Seitenleiste ----------
    void SideButtons(float W, float y)
    {
        var e = CurrentEvent();
        var items = new List<KeyValuePair<string, string>>();
        items.Add(new KeyValuePair<string, string>("Freunde", "online"));
        items.Add(new KeyValuePair<string, string>("Dorf", "village2"));
        if (CalOpenable()) items.Add(new KeyValuePair<string, string>("Kalender!", "calendar"));
        if (S.lastDay != Today()) items.Add(new KeyValuePair<string, string>("Bonus!", "daily"));
        bool wheelHot = S.wheelDay != Today();
        if (wheelHot) items.Add(new KeyValuePair<string, string>("Rad!", "wheel"));
        if (e != null) items.Add(new KeyValuePair<string, string>("Event", "event"));
        if (TraderHere()) items.Add(new KeyValuePair<string, string>("Händler", "trader"));
        if (StormOpen()) items.Add(new KeyValuePair<string, string>("Gewitter!", "storm"));
        if (DroughtOpen()) items.Add(new KeyValuePair<string, string>("Gießen!", "drought"));
        bool storyHot = StoryReady(), showHot = S.lv >= 5 && S.showMonth != MonthId(), paperHot = !PaperDone();
        if (storyHot) items.Add(new KeyValuePair<string, string>("Geschichte!", "story"));
        if (showHot) items.Add(new KeyValuePair<string, string>("Schau!", "show"));
        if (paperHot) items.Add(new KeyValuePair<string, string>("Zeitung!", "paper"));
        if (sideMore)
        {
            if (!wheelHot) items.Add(new KeyValuePair<string, string>("Rad", "wheel"));
            items.Add(new KeyValuePair<string, string>("Woche", "week"));
            if (!storyHot) items.Add(new KeyValuePair<string, string>("Geschichte", "story"));
            if (!showHot && S.lv >= 5) items.Add(new KeyValuePair<string, string>("Schau", "show"));
            if (!paperHot) items.Add(new KeyValuePair<string, string>("Zeitung", "paper"));
            items.Add(new KeyValuePair<string, string>("Mein Hof", "myfarm"));
            items.Add(new KeyValuePair<string, string>("Tagebuch", "diary"));
            items.Add(new KeyValuePair<string, string>("Foto", "photo"));
        }
        items.Add(new KeyValuePair<string, string>(sideMore ? "Weniger" : "Mehr", "more"));
        // Runde Bild-Knöpfe mit kleiner Beschriftung darunter
        float bw = items.Count > 9 ? 42f : 48f, step = items.Count > 9 ? 56f : 64f;
        for (int i = 0; i < items.Count; i++)
        {
            string k = items[i].Value; if (k == "event" && e != null) k = "event_" + e.id;
            var r = new Rect(LeftHand ? 8 : W - 8 - bw, y + i * step, bw, bw);
            var hit = new Rect(r.x - 4, r.y, bw + 8, step - 4); guiRects.Add(hit);
            bool hot = items[i].Key.EndsWith("!");
            float pulse = hot ? 1f + Mathf.Sin(Time.time * 5f) * 0.05f : 1f;
            var ir = new Rect(r.center.x - bw * pulse / 2f, r.center.y - bw * pulse / 2f, bw * pulse, bw * pulse);
            GUI.DrawTexture(ir, SideIcon(k));
            if (hot) GUI.DrawTexture(new Rect(r.xMax - 13, r.y - 1, 14, 14), SideIcon("dot"));
            string cap = items[i].Key.Replace("!", "");
            var cr = new Rect(r.x - 10, r.yMax + 1, bw + 20, 14);
            GUI.Label(new Rect(cr.x + 1, cr.y + 1, cr.width, cr.height), "<color=#00000099>" + cap + "</color>", sCap);
            GUI.Label(cr, cap, sCap);
            if (GUI.Button(hit, GUIContent.none, GUIStyle.none))
            {
                Sfx("click");
                if (items[i].Value == "photo") photoMode = true;
                else if (items[i].Value == "more") sideMore = !sideMore;
                else { panel = items[i].Value; scroll = Vector2.zero; wheelResult = -1; if (panel == "online") { SyncNow(); LoadTab(); } }
            }
        }
        // Wetter und Uhrzeit links
        var n = DateTime.Now;
        string wtxt = (raining ? "Regen" : n.Hour >= 21 || n.Hour < 6 ? "Nacht" : "Sonnig") + " · " + n.ToString("HH:mm") + (raining ? " · Felder wachsen schneller" : "");
        float ww2 = Mathf.Min(W - bw - 24, 12f + wtxt.Length * 6.6f);
        var wr = new Rect(LeftHand ? W - 8 - ww2 : 8, y, ww2, 22);
        GUI.Box(wr, "<size=11>" + wtxt + "</size>", sToast);
        if (placing != null)
        {
            var pr = new Rect(W / 2 - 110, y + 30, 220, 36); guiRects.Add(pr);
            if (GUI.Button(pr, "Platzieren abbrechen", sBarBtn))
            {
                var d = DecoDef(placing);
                if (moveIdx < 0 && d != null) { if (d.evt == "") S.coins += d.cost; else S.tokens += d.cost; }   // Kauf zurück
                placing = null; moveIdx = -1; Commit();
            }
        }
    }

    // ---------- Panels ----------
    bool PanelExtra(long t)
    {
        if (OnlinePanel()) return true;
        if (MorePanel(t)) return true;
        if (panel == "prod")
        {
            if (panelIdx < 0 || panelIdx >= S.prods.Count) { panel = ""; return true; }
            var p = S.prods[panelIdx]; var d = BDefOf(p.id);
            GUILayout.Label(d.name + " · Stufe " + p.lv, sBig);
            GUILayout.Label("<size=13>" + d.desc + " · Warteschlange " + p.q.Count + "/" + MaxQueue(p) + "</size>", sLbl);
            foreach (var j in p.q) GUILayout.Label(NAME[j.o] + (j.e <= t ? " – fertig (Gebäude antippen)" : j.s <= t ? " – noch " + Fmt(j.e - t) : " – wartet"), sLbl);
            foreach (var rc in RecipesFor(KeyOfProd(p), d.rec))
            {
                string need = ""; bool ok = true;
                for (int i = 0; i < rc.ink.Length; i++) { need += rc.inn[i] + " " + NAME[rc.ink[i]] + " (" + Has(rc.ink[i]) + ")  "; if (Has(rc.ink[i]) < rc.inn[i]) ok = false; }
                int secs = Mathf.RoundToInt(rc.t * SpeedOf(p));
                string label = rc.q + "× " + NAME[rc.o] + (need != "" ? " aus " + need : "") + "· " + secs + " s";
                if (Row(label, "Herstellen", ok && p.q.Count < MaxQueue(p), 130))
                {
                    for (int i = 0; i < rc.ink.Length; i++) Take(rc.ink[i], rc.inn[i]);
                    long s = Now(); foreach (var j in p.q) s = Math.Max(s, j.e);
                    p.q.Add(new Job { o = rc.o, q = rc.q, s = s, e = s + secs * 1000L }); p.last = rc.o; Commit();
                }
            }
            ProdMore(p, d);
            GUILayout.Space(8);
            UpgradeUI(KeyOfProd(p));
            return true;
        }
        if (panel == "deco")
        {
            if (panelIdx < 0 || panelIdx >= S.deco.Count) { panel = ""; return true; }
            var dd = S.deco[panelIdx]; var def = DecoDef(dd.k);
            GUILayout.Label(def != null ? def.name : "Deko", sBig);
            if (GUILayout.Button("Verschieben", sBtn, GUILayout.Height(44))) { placing = dd.k; moveIdx = panelIdx; panel = ""; Toast("Tippe auf die neue Stelle."); }
            if (GUILayout.Button("Drehen", sBtnSec, GUILayout.Height(40))) { dd.r += 45f; RebuildDeco(); Save(); }
            int back = def != null && def.evt == "" ? def.cost / 2 : 0;
            if (GUILayout.Button("Entfernen" + (back > 0 ? " (+" + back + " Münzen)" : ""), sBtnSec, GUILayout.Height(40))) { S.deco.RemoveAt(panelIdx); S.coins += back; panel = ""; RebuildDeco(); Commit(); }
            return true;
        }
        if (panel == "daily")
        {
            GUILayout.Label("Täglicher Bonus", sBig);
            int today = Today();
            int next = S.lastDay == today - 1 ? S.streak % 7 + 1 : 1;
            bool gotToday = S.lastDay == today;
            int doneUpTo = gotToday ? (S.streak - 1) % 7 + 1 : next - 1;
            for (int i = 1; i <= 7; i++) GUILayout.Label((i <= doneUpTo ? "✓ " : (!gotToday && i == next) ? "► " : "· ") + "Tag " + i + ": " + DAILY[i - 1], sLbl);
            if (S.lastDay != today) { if (GUILayout.Button("Abholen", sBtn, GUILayout.Height(46))) { S.streak = next; S.lastDay = today; GiveDaily(next); Toast("Tag " + next + ": " + DAILY[next - 1]); Commit(); } }
            else GUILayout.Label("Heute schon abgeholt – komm morgen wieder!", sLbl);
            return true;
        }
        if (panel == "wheel")
        {
            GUILayout.Label("Glücksrad", sBig);
            GUILayout.Space(300);   // Platz für das Rad (wird über dem Fenster gezeichnet)
            if (wheelSpeed <= 0f)
            {
                if (S.wheelDay != Today()) { if (GUILayout.Button("Drehen!", sBtn, GUILayout.Height(46))) { S.wheelDay = Today(); wheelSpeed = 900f + (float)rng.NextDouble() * 500f; wheelResult = -1; Save(); } }
                else GUILayout.Label(wheelResult >= 0 ? "Gewonnen: " + WHEEL[wheelResult] + "! Morgen wieder drehen." : "Heute schon gedreht – morgen gibt es einen neuen Versuch.", sLbl);
            }
            return true;
        }
        if (panel == "week")
        {
            CheckWeek();
            string g = WEEK_GOODS[WeekIdx()]; int goal = WEEK_AMOUNT[WeekIdx()], prog = Mathf.Min(goal, WeekProgress());
            GUILayout.Label("Wochen-Aufgabe", sBig);
            GUILayout.Label("Sammle diese Woche <b>" + goal + "× " + NAME[g] + "</b>.\nFortschritt: " + prog + " / " + goal, sLbl);
            if (!S.weekDone && prog >= goal) { if (Row("Geschafft!", "+400 Münzen, 5 Marken", true, 190)) { S.weekDone = true; S.coins += 400; S.tokens += 5; GainXP(30); Commit(); } }
            else if (S.weekDone) GUILayout.Label("✓ Erledigt – nächste Woche gibt es eine neue Aufgabe.", sLbl);
            GUILayout.Label("<size=12>Eine Rangliste mit deinen Freunden kommt, sobald der Server angeschlossen ist.</size>", sLbl);
            return true;
        }
        if (panel == "event")
        {
            var e = CurrentEvent();
            if (e == null) { GUILayout.Label("Gerade läuft kein Event.", sLbl); return true; }
            GUILayout.Label(e.name, sBig);
            GUILayout.Label(e.info + "\nDu hast <b>" + S.tokens + " Marken</b>.", sLbl);
            GUILayout.Space(6);
            GUILayout.Label("<b>Event-Laden</b>", sLbl);
            foreach (var d in DECOS)
            {
                if (d.evt == "" || d.evt == "story" || d.evt == "pass" || d.evt == "award") continue;
                bool now = d.evt == e.id;
                if (Row(d.name + (now ? "" : " · nur im " + EvtName(d.evt)), d.cost + " Marken", now && S.tokens >= d.cost, 120)) { S.tokens -= d.cost; StartPlacing(d.id); }
            }
            PassSection();
            return true;
        }
        if (panel == "trader")
        {
            GUILayout.Label("Wanderhändler Anton", sBig);
            if (!TraderHere()) { GUILayout.Label("Anton ist weitergezogen. Er kommt alle zwei Stunden vorbei.", sLbl); return true; }
            GUILayout.Label("„Nur noch " + TraderMinutes() + " Minuten, dann ziehe ich weiter!“", sLbl);
            var deals = Deals();
            for (int i = 0; i < deals.Count; i++)
            {
                var d = deals[i]; string key = TraderBlock() + ":" + i;
                if (dealsDone.Contains(key)) { GUILayout.Label("✓ erledigt", sLbl); continue; }
                if (!d.buy)
                {
                    if (Row("Kauft " + d.n + "× " + NAME[d.k] + " (" + Has(d.k) + ")", "+" + d.price + " Münzen", Has(d.k) >= d.n, 140))
                    { Take(d.k, d.n); S.coins += d.price; dealsDone.Add(key); Commit(); }
                }
                else if (Row("Verkauft " + d.n + "× " + NAME[d.k], d.price + " Münzen", S.coins >= d.price && Used() + d.n <= S.cap, 140))
                { S.coins -= d.price; Add(d.k, d.n); dealsDone.Add(key); Commit(); }
            }
            return true;
        }
        return false;
    }
    string EvtName(string id) { foreach (var e in EVENTS) if (e.id == id) return e.name; return id; }

    // Glücksrad: eigene Textur mit 8 Feldern, gedreht über eine eigene Matrix (unabhängig vom Fenster-Layout)
    Texture2D tWheel, tPointer;
    void MakeWheelTex()
    {
        const int N = 256; int n = WHEEL.Length; float seg = 360f / n;
        tWheel = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        Color a = C("#ffc93a"), b = C("#fff4dc"), rim = C("#8a5a30"), line = C("#c99a40");
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {
            float dx = x + 0.5f - N / 2f, dy = (N - 1 - y) + 0.5f - N / 2f, d = Mathf.Sqrt(dx * dx + dy * dy);
            // Winkel im Uhrzeigersinn von oben (Bildschirm: y nach unten)
            float ang = (Mathf.Atan2(dx, -dy) * Mathf.Rad2Deg + 360f + seg / 2f) % 360f;
            int k = (int)(ang / seg);
            float inSeg = ang - k * seg;
            Color c = k % 2 == 0 ? a : b;
            if (inSeg < 1.2f || inSeg > seg - 1.2f) c = line;
            if (d > N / 2f - 10) c = rim;
            if (d < 20) c = rim; if (d < 14) c = C("#ffdb6e");
            c.a = Mathf.Clamp01(N / 2f - d);
            tWheel.SetPixel(x, y, c);
        }
        tWheel.Apply();
        tPointer = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
        {
            float half = (y / 31f) * 15f;   // Spitze unten
            bool inside = Mathf.Abs(x - 15.5f) <= half;
            tPointer.SetPixel(x, y, inside ? C("#d6302a") : Color.clear);
        }
        tPointer.Apply();
    }

    void DrawWheelAbs()
    {
        if (tWheel == null) MakeWheelTex();
        float r = Mathf.Min(130f, panelRect.width * 0.36f);
        var c = new Vector2(panelRect.center.x, panelRect.y + 70f + r);
        int n = WHEEL.Length; float seg = 360f / n;
        var baseM = GUI.matrix;
        GUI.matrix = baseM * Matrix4x4.TRS(c, Quaternion.Euler(0, 0, wheelAngle), Vector3.one) * Matrix4x4.TRS(-c, Quaternion.identity, Vector3.one);
        GUI.DrawTexture(new Rect(c.x - r, c.y - r, 2 * r, 2 * r), tWheel);
        for (int i = 0; i < n; i++)
        {
            GUI.matrix = baseM * Matrix4x4.TRS(c, Quaternion.Euler(0, 0, wheelAngle + i * seg), Vector3.one) * Matrix4x4.TRS(-c, Quaternion.identity, Vector3.one);
            GUI.Label(new Rect(c.x - 34, c.y - r + 14, 68, 50), "<size=11><b>" + WHEEL[i] + "</b></size>", sNumCenter);
        }
        GUI.matrix = baseM;
        GUI.DrawTexture(new Rect(c.x - 12, c.y - r - 14, 24, 26), tPointer);
    }

    GUIStyle sCapS;
    GUIStyle sCap { get { if (sCapS == null) { sCapS = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter, richText = true, clipping = TextClipping.Overflow }; sCapS.normal.textColor = Color.white; } return sCapS; } }

    // Gezeichnete Symbole für die Knöpfe am rechten Rand (64 px, weich geglättet)
    readonly Dictionary<string, Texture2D> sideIcons = new Dictionary<string, Texture2D>();
    Texture2D SideIcon(string k)
    {
        Texture2D t;
        if (sideIcons.TryGetValue(k, out t) && t != null) return t;
        const int n = 64; t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int yy = 0; yy < n; yy++) for (int xx = 0; xx < n; xx++)
        {
            float x = xx + 0.5f - 32f, y = (n - yy - 0.5f) - 32f;   // Mitte = 0, y nach unten
            float d = Mathf.Sqrt(x * x + y * y);
            Color c = Color.clear;
            if (k == "dot") { c = C("#e53a2a"); if (d > 26f) c = Color.white; c.a = Mathf.Clamp01(31.5f - d); t.SetPixel(xx, yy, c); continue; }
            // Grundscheibe: heller Knopf mit Rand und leichtem Glanz oben
            Color bg = C("#fff7e6"), rim = C("#b08a4a");
            if (k == "online") bg = C("#ffe3e3");
            else if (k == "daily") bg = C("#fff0c8");
            else if (k == "wheel") bg = C("#fff4dc");
            else if (k == "week") bg = C("#e4f1ff");
            else if (k == "trader") bg = C("#efe4d0");
            else if (k.StartsWith("event")) bg = C("#e6f6dc");
            else if (k == "story") bg = C("#f3e3cf");
            else if (k == "show") bg = C("#fff1c4");
            else if (k == "storm") bg = C("#d8dde6");
            else if (k == "drought") bg = C("#ffe6c4");
            else if (k == "photo") bg = C("#e8e8ee");
            else if (k == "paper") bg = C("#f4f1e8");
            else if (k == "diary") bg = C("#efe0d0");
            else if (k == "more") bg = C("#ffffff");
            else if (k == "myfarm") bg = C("#e4f1ff");
            else if (k == "village2") bg = C("#fff1dc");
            else if (k == "calendar") bg = C("#ffe3e3");
            c = Color.Lerp(bg, Color.white, Mathf.Clamp01(-y / 60f));
            if (d > 27f) c = rim;
            if (d > 30.5f) c = Color.Lerp(rim, Color.black, 0.25f);
            float alpha = Mathf.Clamp01(31.8f - d);
            Color f = Color.clear;   // Vordergrund
            if (k == "online")
            {   // Herz
                float hx = x / 15f, hy = -(y - 2f) / 15f;
                float q = hx * hx + hy * hy - 1f;
                if (q * q * q - hx * hx * hy * hy * hy < 0f) { f = C("#e5413a"); if (hx < -0.3f && hy > 0.3f) f = C("#ff8a80"); }
            }
            else if (k == "daily")
            {   // Geschenk: rote Schachtel, goldene Schleife
                if (Mathf.Abs(x) < 16 && y > -6 && y < 17) f = C("#d8382c");
                if (Mathf.Abs(x) < 18 && y > -12 && y <= -6) f = C("#b52a20");
                if (Mathf.Abs(x) < 3.5f && y > -12 && y < 17) f = C("#ffc93a");
                if (y > -12 && y <= -8 && Mathf.Abs(x) < 18) f = Mathf.Abs(x) < 3.5f ? C("#ffc93a") : f;
                float l1 = Mathf.Sqrt((x + 7) * (x + 7) + (y + 16) * (y + 16)), l2 = Mathf.Sqrt((x - 7) * (x - 7) + (y + 16) * (y + 16));
                if ((l1 < 6.5f && l1 > 2.5f) || (l2 < 6.5f && l2 > 2.5f)) f = C("#ffc93a");
            }
            else if (k == "wheel")
            {   // Glücksrad
                if (d < 21f)
                {
                    float ang = (Mathf.Atan2(x, -y) * Mathf.Rad2Deg + 360f + 22.5f) % 360f;
                    int sgm = (int)(ang / 45f);
                    Color[] col = { C("#e5413a"), C("#ffc93a"), C("#4aa02c"), C("#3a8fe0") };
                    f = col[sgm % 4];
                    if (d > 18.5f) f = C("#8a5a30");
                    if (d < 4.5f) f = C("#fff4dc");
                }
                if (y < -18 && y > -26 && Mathf.Abs(x) < (y + 26) * 0.6f) f = C("#2e2410");   // Zeiger
            }
            else if (k == "week")
            {   // Kalenderblatt
                if (Mathf.Abs(x) < 17 && y > -14 && y < 17) f = Color.white;
                if (Mathf.Abs(x) < 17 && y > -14 && y < -5) f = C("#3a8fe0");
                if (Mathf.Abs(x) < 17 && y > -14 && y < 17 && (Mathf.Abs(x) > 15.5f || y > 15.5f)) f = C("#9bb3cc");
                for (int gx = 0; gx < 4; gx++) for (int gy = 0; gy < 3; gy++)
                {
                    float cx = -11 + gx * 7.3f, cy = 0 + gy * 6f;
                    if (Mathf.Abs(x - cx) < 2.3f && Mathf.Abs(y - cy) < 1.9f) f = (gx == 2 && gy == 1) ? C("#e5413a") : C("#9bb3cc");
                }
                if ((Mathf.Abs(x + 9) < 2f || Mathf.Abs(x - 9) < 2f) && y > -18 && y < -10) f = C("#4a5a6e");
            }
            else if (k == "trader")
            {   // Marktstand: gestreiftes Dach über Holztheke
                if (y > -16 && y < -4 && Mathf.Abs(x) < 20 - (y + 16) * 0.05f) f = ((int)((x + 40) / 6f) % 2 == 0) ? C("#e5413a") : Color.white;
                if (y >= -4 && y < -1 && Mathf.Abs(x) < 20) { float w = (x + 40) % 6f; if (Mathf.Abs(w - 3f) < 3f - (y + 4)) f = ((int)((x + 40) / 6f) % 2 == 0) ? C("#e5413a") : Color.white; }
                if ((Mathf.Abs(x + 16) < 1.6f || Mathf.Abs(x - 16) < 1.6f) && y > -4 && y < 17) f = C("#7a4e2a");
                if (Mathf.Abs(x) < 19 && y > 8 && y < 17) f = C("#9a6a3a");
                if (Mathf.Abs(x) < 19 && y > 8 && y < 10) f = C("#c08a52");
                float a1 = Mathf.Sqrt((x + 6) * (x + 6) + (y - 4.5f) * (y - 4.5f)), a2 = Mathf.Sqrt((x - 2) * (x - 2) + (y - 4.5f) * (y - 4.5f)), a3 = Mathf.Sqrt((x - 9) * (x - 9) + (y - 5) * (y - 5));
                if (a1 < 4f) f = C("#e5413a"); if (a2 < 4f) f = C("#ffc93a"); if (a3 < 3.5f) f = C("#4aa02c");
            }
            else if (k == "event_xmas")
            {   // Tannenbaum mit Stern und Kugeln
                for (int tier = 0; tier < 3; tier++)
                {
                    float top = -16 + tier * 9f, h = 13f, wmax = 9f + tier * 4.5f;
                    if (y > top && y < top + h && Mathf.Abs(x) < (y - top) / h * wmax) f = C("#2f8a3a");
                }
                if (Mathf.Abs(x) < 3 && y >= 15 && y < 21) f = C("#7a4e2a");
                float st = Mathf.Abs(x) + Mathf.Abs(y + 18);
                if (st < 5f) f = C("#ffc93a");
                if (Mathf.Sqrt((x + 5) * (x + 5) + (y - 2) * (y - 2)) < 2.2f) f = C("#e5413a");
                if (Mathf.Sqrt((x - 6) * (x - 6) + (y - 9) * (y - 9)) < 2.2f) f = C("#3a8fe0");
                if (Mathf.Sqrt((x + 1) * (x + 1) + (y - 12) * (y - 12)) < 2.2f) f = C("#ffc93a");
            }
            else if (k == "event_easter")
            {   // buntes Osterei
                float ex = x / 13f, ey = (y - 2) / (y < 2 ? 19f : 15f);
                if (ex * ex + ey * ey < 1f) { f = C("#7fc8f0"); if (Mathf.Abs(y + 2) < 2.5f) f = C("#ffc93a"); if (Mathf.Abs(y - 7) < 2.5f) f = C("#e5413a"); }
            }
            else if (k == "event_summer")
            {   // Sonne
                float ang = Mathf.Atan2(y, x);
                if (d < 11f) f = C("#ffc93a");
                else if (d < 22f && Mathf.Cos(ang * 8f) > 0.55f && d > 13f) f = C("#ff9f1a");
            }
            else if (k == "story")
            {   // aufgeschlagenes Buch
                if (y > -12 && y < 14 && Mathf.Abs(x) < 20 && Mathf.Abs(x) > 1f) { float lift = Mathf.Abs(x) * 0.18f; if (y > -12 + lift - 4f && y < 14 - lift * 0.3f) f = Color.white; }
                if (Mathf.Abs(x) < 21 && y >= 12 && y < 16 - Mathf.Abs(x) * 0.0f) f = C("#8a3a2a");
                if (Mathf.Abs(x) <= 1.2f && y > -14 && y < 16) f = C("#8a3a2a");
                for (int ln = 0; ln < 4; ln++) { float ly = -5 + ln * 4.5f; if (Mathf.Abs(y - ly) < 0.8f && Mathf.Abs(x) > 4 && Mathf.Abs(x) < 17) f = C("#9a8a70"); }
            }
            else if (k == "show")
            {   // Pokal
                if (y > -18 && y < 2 && Mathf.Abs(x) < 13 - (y + 18) * 0.35f) f = C("#e0a820");
                if (y > -18 && y < -14 && Mathf.Abs(x) < 14) f = C("#c8901a");
                float hl = Mathf.Sqrt((Mathf.Abs(x) - 14) * (Mathf.Abs(x) - 14) + (y + 10) * (y + 10)); if (hl < 5.5f && hl > 2.5f) f = C("#e0a820");
                if (y >= 2 && y < 10 && Mathf.Abs(x) < 2.5f) f = C("#c8901a");
                if (y >= 10 && y < 16 && Mathf.Abs(x) < 10) f = C("#7a4e2a");
                if (y > -14 && y < -6 && x > -8 && x < -4) f = C("#ffe58a");
            }
            else if (k == "storm")
            {   // Wolke mit Blitz
                float c1 = Mathf.Sqrt((x + 7) * (x + 7) + (y + 4) * (y + 4)), c2 = Mathf.Sqrt((x - 5) * (x - 5) + (y + 7) * (y + 7)), c3 = Mathf.Sqrt((x - 12) * (x - 12) + (y + 1) * (y + 1));
                if (c1 < 9 || c2 < 10 || c3 < 7 || (Mathf.Abs(x) < 16 && y > -4 && y < 4)) f = C("#6b7280");
                if (y > 2 && y < 20 && Mathf.Abs(x - (2 - (y - 2) * 0.5f) - (y > 10 ? 6 : 0)) < 2.6f) f = C("#ffd23f");
            }
            else if (k == "drought")
            {   // Gießkanne mit Tropfen
                if (y > -6 && y < 14 && Mathf.Abs(x + 3) < 10) f = C("#4aa0d8");
                if (x > 6 && x < 20 && Mathf.Abs(y - (2 - (x - 6) * 0.7f)) < 2.2f) f = C("#3a8ac4");
                float hd = Mathf.Sqrt((x + 3) * (x + 3) + (y + 8) * (y + 8)); if (hd < 9 && hd > 6 && y < -6) f = C("#3a8ac4");
                float dr = Mathf.Sqrt((x - 21) * (x - 21) + (y - 2) * (y - 2) * 1.6f); if (dr < 3.2f) f = C("#7fc8f0");
            }
            else if (k == "paper")
            {   // Zeitung mit Überschrift und Spalten
                if (Mathf.Abs(x) < 17 && y > -15 && y < 15) f = Color.white;
                if (Mathf.Abs(x) < 17 && y > -15 && y < 15 && (Mathf.Abs(x) > 15.8f || Mathf.Abs(y) > 13.8f)) f = C("#9a9a9a");
                if (Mathf.Abs(x) < 13 && y > -12 && y < -7) f = C("#2a2a30");
                for (int ln = 0; ln < 5; ln++) { float ly = -3 + ln * 3.6f; if (Mathf.Abs(y - ly) < 0.8f && ((x > -13 && x < -1) || (x > 2 && x < 13))) f = C("#8a8a90"); }
            }
            else if (k == "diary")
            {   // Tagebuch mit Herz
                if (x > -14 && x < 14 && y > -17 && y < 17) f = C("#8a5a30");
                if (x > -14 && x < -10 && y > -17 && y < 17) f = C("#6b4424");
                float hx = (x - 2) / 7f, hy = -(y + 1) / 7f; float q = hx * hx + hy * hy - 1f;
                if (q * q * q - hx * hx * hy * hy * hy < 0f) f = C("#e5413a");
            }
            else if (k == "village2")
            {   // drei Häuser
                for (int hh = 0; hh < 3; hh++)
                {
                    float cx = -12 + hh * 12, hgt = hh == 1 ? 10 : 7;
                    if (Mathf.Abs(x - cx) < 5 && y > 14 - hgt && y < 16) f = C(hh == 1 ? "#f3e3c4" : "#e8d0b0");
                    if (y <= 14 - hgt && y > 14 - hgt - 7 && Mathf.Abs(x - cx) < 6 - (14 - hgt - y) * 0.85f) f = C(hh == 1 ? "#c8402f" : "#4f7fc4");
                    if (Mathf.Abs(x - cx) < 1.5f && y > 10 && y < 16) f = C("#6e4a2a");
                }
            }
            else if (k == "calendar")
            {   // Kalenderblatt mit Stern
                if (Mathf.Abs(x) < 16 && y > -14 && y < 17) f = Color.white;
                if (Mathf.Abs(x) < 16 && y > -14 && y < -6) f = C("#c8402f");
                float st = Mathf.Abs(x) + Mathf.Abs(y - 5) * 1.1f; if (st < 8f) f = C("#ffc42e");
            }
            else if (k == "myfarm")
            {   // Bauernhaus mit Kran-Haken
                if (Mathf.Abs(x) < 14 && y > -2 && y < 16) f = C("#c8402f");
                if (y <= -2 && y > -16 && Mathf.Abs(x) < 17 - (y + 16) * 0.0f && Mathf.Abs(x) < (y + 18) * 1.05f) f = C("#6e3a2a");
                if (Mathf.Abs(x) < 4 && y > 6 && y < 16) f = C("#ffffff");
                if (Mathf.Abs(x + 8) < 3 && y > 2 && y < 7) f = C("#ffe58a"); if (Mathf.Abs(x - 8) < 3 && y > 2 && y < 7) f = C("#ffe58a");
                if (x > 12 && x < 21 && y > 10 && y < 18) f = C("#ffc42e");
            }
            else if (k == "more")
            {   // drei Punkte
                for (int dd = -1; dd <= 1; dd++) if (Mathf.Sqrt((x - dd * 9) * (x - dd * 9) + y * y) < 4f) f = C("#5a4a30");
            }
            else if (k == "photo")
            {   // Kamera
                if (Mathf.Abs(x) < 19 && y > -9 && y < 14) f = C("#3a3a44");
                if (Mathf.Abs(x + 2) < 7 && y > -14 && y <= -9) f = C("#3a3a44");
                if (d < 9.5f) f = C("#cfd6e0"); if (d < 7f) f = C("#2a3a5a"); if (Mathf.Sqrt((x + 2) * (x + 2) + (y + 2) * (y + 2)) < 2.5f) f = C("#9ab8e8");
                if (x > 11 && x < 16 && y > -6 && y < -3) f = C("#ffd23f");
            }
            else if (k.StartsWith("event"))
            {   // Ähre / Erntefest
                if (Mathf.Abs(x - y * 0.15f) < 1.4f && y > -4 && y < 20) f = C("#a8812f");
                for (int g = 0; g < 5; g++) for (int sd = -1; sd <= 1; sd += 2)
                {
                    float cx = sd * 4.5f + (-12 + g * 4.5f) * 0.15f, cy = -14 + g * 4.5f;
                    float ex = (x - cx) / 3.2f, ey = (y - cy) / 4.6f;
                    if (ex * ex + ey * ey < 1f) f = C("#e0b23e");
                }
            }
            if (f.a > 0f && d < 27f) c = f;
            c.a = alpha;
            t.SetPixel(xx, yy, c);
        }
        t.Apply(); sideIcons[k] = t; return t;
    }

    GUIStyle sNumCenterS;
    GUIStyle sNumCenter { get { if (sNumCenterS == null) { sNumCenterS = new GUIStyle(sNum) { alignment = TextAnchor.UpperCenter, wordWrap = true, richText = true }; } return sNumCenterS; } }

    // ---------- Anbindung an den Spielablauf ----------
    bool ActExtra(string kind, int idx)
    {
        long t = Now();
        if (ActMore(kind, idx)) return true;
        if (kind == "prod")
        {
            if (idx < 0 || idx >= S.prods.Count) return true;
            var p = S.prods[idx]; int got = 0;
            while (p.q.Count > 0 && p.q[0].e <= t && Add(p.q[0].o, p.q[0].q + JobBonus("p:" + idx, p.q[0]))) { GainXP(Mathf.CeilToInt(VAL[p.q[0].o] / 5f) * p.q[0].q); got++; p.q.RemoveAt(0); }
            if (got == 0) { panel = "prod"; panelIdx = idx; scroll = Vector2.zero; } else Toast("Eingesammelt!");
            return true;
        }
        if (kind == "deco") { panel = "deco"; panelIdx = idx; return true; }
        if (kind == "trader") { panel = "trader"; scroll = Vector2.zero; return true; }
        return false;
    }

    void StartExtra()
    {
        CheckWeek();
        RebuildExtra();
        raining = IsRainHour();
        UpdateSky();
        if (S.lastDay != Today()) panel = "daily";
        if (Online) SyncNow();
        StartMore();
    }

    float skyT;
    void TickExtra()
    {
        bool r = IsRainHour();
        if (r != raining) { raining = r; Toast(raining ? "Es regnet – die Felder wachsen schneller." : "Die Sonne kommt raus."); }
        if (raining)   // Regen: Felder wachsen 25 % schneller
            foreach (var f in S.fields) if (f.c != "" && f.e > Now()) f.e -= 125;
        SyncTrader();
        if (Time.time > skyT) { skyT = Time.time + 20f; UpdateSky(); }
        TickMore();
    }

    void UpdateExtra()
    {
        UpdateRain();
        UpdateOnline();
        UpdateMore();
        if (wheelSpeed > 0f)
        {
            wheelAngle = (wheelAngle + wheelSpeed * Time.deltaTime) % 360f;
            wheelSpeed = Mathf.Max(0f, wheelSpeed - 320f * Time.deltaTime);
            if (wheelSpeed <= 0f)
            {
                int n = WHEEL.Length; float seg = 360f / n;
                // Segment unter dem Zeiger oben: Winkel so, dass a = 0 bei Segment i
                float a = ((-wheelAngle % 360f) + 360f) % 360f;      // Feld unter dem Zeiger oben
                wheelResult = Mathf.RoundToInt(a / seg) % n;
                GiveWheel(wheelResult);
            }
        }
        if (trader != null) { var m = trader.Find("Marke"); if (m != null) m.localPosition = new Vector3(0, 1.7f + Mathf.Sin(Time.time * 3f) * 0.08f, 0); }
    }
}
