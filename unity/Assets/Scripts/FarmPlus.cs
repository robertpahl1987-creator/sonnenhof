using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable] public class Trip { public string v; public long back; public int coins; }

/// Paket 3: Dorf-Zentrale mit Wochenmarkt, Lieferfahrten, Tauschbörse, Erntedank-Wagen,
/// Kalender, Sammelkarten, Ausstellung, Jahreschronik, Pferderennen, Mitarbeitern und
/// Hof-Einrichtung, dazu Hof-Ruf, Saison-Pflanzen, Wochen-Themen, Bauernregeln,
/// Tierarzt, Tier-Charaktere, Tierkinder, Hundetraining und Wetterstation.
public partial class Farm
{
    // =====================================================================
    // Neue Waren
    // =====================================================================
    static readonly string[][] PLUS_GOODS = {
        new[]{"asparagus","Spargel","14"}, new[]{"sunflower","Sonnenblume","12"}, new[]{"kale","Grünkohl","11"},
        new[]{"mint","Minze","7"}, new[]{"lavender","Lavendel","8"}, new[]{"chamomile","Kamille","7"},
        new[]{"tea","Kräutertee","30"}, new[]{"sachet","Duftsäckchen","35"}, new[]{"salve","Heilsalbe","40"},
        new[]{"shell","Muschel","20"}, new[]{"pearl","Perle","220"},
    };
    static void AddPlusGoods()
    {
        foreach (var g in PLUS_GOODS) { if (!NAME.ContainsKey(g[0])) NAME[g[0]] = g[1]; if (!VAL.ContainsKey(g[0])) VAL[g[0]] = int.Parse(g[2]); }
        CROPS.Add("asparagus"); CROPS.Add("sunflower"); CROPS.Add("kale");
    }

    // =====================================================================
    // Laden und Takt
    // =====================================================================
    void LoadPlus()
    {
        if (S.cards == null) S.cards = new List<string>();
        if (S.furniture == null) S.furniture = new List<string>();
        if (S.trips == null) S.trips = new List<Trip>();
        if (S.vfriend == null) S.vfriend = new List<Item>();
        if (S.swapDone == null) S.swapDone = new List<int>();
        if (S.marketSold == null) S.marketSold = new List<Item>();
        if (S.yearBase == null) S.yearBase = new List<Item>();
        if (S.nbDone == null) S.nbDone = new List<int>();
        if (S.nbStart == 0) S.nbStart = Today();
        int y = DateTime.Now.Year;
        if (S.yearId != y) { S.yearId = y; S.yearBase.Clear(); foreach (var it in S.stats) S.yearBase.Add(new Item { k = it.k, n = it.n }); }
        foreach (var a in S.animals) if (a.name == null) a.name = "";
    }
    float plusTick, plusSlow;
    void TickPlus()
    {
        long t = Now();
        // kranke Tiere geben nichts
        foreach (var a in S.animals) if (a.sick && a.e > t) a.e += 500;
        // Sammelkarten-Set „Pflanzen“: Felder 10 % schneller
        if (SetDone(1)) foreach (var f in S.fields) if (f.c != "" && f.e > t) f.e -= 50;
        // bestellte Sonne: Bienen fleißiger
        if (S.sunUntil > t) { var bees = ProdOf("bees"); if (bees != null) foreach (var j in bees.q) if (j.e > t) { j.e -= 250; j.s -= 250; } }
        if (Time.time < plusSlow) return;
        plusSlow = Time.time + 2f;
        // Krankheit einmal am Tag auswürfeln
        if (S.sickDay != Today())
        {
            S.sickDay = Today();
            foreach (var a in S.animals) if (!a.sick && UnityEngine.Random.value < 0.05f) a.sick = true;
            if (S.animals.Exists(a => a.sick)) Toast("Ein Tier fühlt sich nicht wohl – schau bei „Meine Tiere“ nach.");
        }
        TickTrips(); TickWorkers(); TickKid(); TickIsland();
    }

    // =====================================================================
    // Hof-Ruf (1–5 Sterne)
    // =====================================================================
    float RepScore()
    {
        int happy = 0; foreach (var a in S.animals) if (Happy(a)) happy++;
        float animals = S.animals.Count == 0 ? 0.3f : happy / (float)S.animals.Count;
        int lvSum = BLv("mill") + BLv("bakery") + (S.dairy ? BLv("dairy") : 0); foreach (var p in S.prods) lvSum += p.lv;
        float score = Mathf.Min(1f, S.deco.Count / 12f) + animals + Mathf.Min(1f, lvSum / 30f) + Mathf.Min(1f, Stat("orders") / 200f) + Mathf.Min(1f, S.furniture.Count / 8f);
        return score;
    }
    int Stars() { return Mathf.Clamp(1 + Mathf.FloorToInt(RepScore() * 0.85f), 1, 5); }
    string StarText(int n) { return new string('★', n) + new string('☆', 5 - n); }

    // =====================================================================
    // Saison-Pflanzen, Wochen-Themen, Bauernregeln
    // =====================================================================
    bool InSeason(string crop)
    {
        int s = Season();
        if (crop == "asparagus") return s == 1;
        if (crop == "sunflower") return s == 2;
        if (crop == "pumpkin") return s == 3;
        if (crop == "kale") return s == 0;
        return true;
    }
    class Theme { public string name; public string[] goods; }
    static readonly Theme[] THEMES = {
        new Theme{ name="Brotwoche", goods=new[]{"bread","fullgrain","cake","flour"} },
        new Theme{ name="Milchwoche", goods=new[]{"milk","cream","cheese","mcheese"} },
        new Theme{ name="Apfelwoche", goods=new[]{"apple","juice","cider","cherry"} },
        new Theme{ name="Eierwoche", goods=new[]{"egg","cake","torte"} },
        new Theme{ name="Gemüsewoche", goods=new[]{"carrot","corn","tomato","pumpkin","soup","asparagus","kale"} },
        new Theme{ name="Honigwoche", goods=new[]{"honey","goldhoney","tea"} },
    };
    Theme ThemeNow() { return THEMES[Mathf.Abs(WeekNow()) % THEMES.Length]; }
    static readonly string[] RULES_RAIN = { "Kräht der Hahn auf dem Mist, ändert sich das Wetter oder es bleibt, wie es ist – heute eher nass!", "Fliegen die Schwalben tief, kommt bald Regen.", "Wenn die Kühe sich hinlegen, gibt es Regen.", "Ziehen die Wolken gen Osten, wird der Regen bald kosten." };
    static readonly string[] RULES_SUN = { "Morgenrot – schlecht Wetter droht, doch heute bleibt es sonnig und trocken.", "Singt die Lerche hoch, bleibt das Wetter schön.", "Ist der Himmel klar und weit, gibt es Sonne lange Zeit.", "Grillen zirpen laut am Abend, wird der nächste Tag erlabend." };
    string FarmerRule()
    {
        long h = HourNow(); bool rain = false;
        for (int i = 1; i <= 4; i++) if (RainAt(h + i)) rain = true;
        var arr = rain ? RULES_RAIN : RULES_SUN;
        return arr[Today() % arr.Length];
    }
    void PaperExtra()
    {
        GUILayout.Space(8);
        GUILayout.Label("<b>Bauernregel</b>\n<size=13><i>„" + FarmerRule() + "“</i></size>", sLbl);
        var th = ThemeNow();
        GUILayout.Label("<b>" + th.name + "</b> – Aufträge mit " + GoodsList(th.goods) + " bringen doppelte Münzen.", sLbl);
        GUILayout.Label("Hof-Ruf: <b>" + StarText(Stars()) + "</b>", sLbl);
    }
    string GoodsList(string[] gs) { var l = new List<string>(); foreach (var g in gs) if (NAME.ContainsKey(g)) l.Add(NAME[g]); return string.Join(", ", l.ToArray()); }
    void OrderPlus(Order o)
    {
        var th = ThemeNow(); bool theme = false;
        foreach (var x in o.it) if (Array.IndexOf(th.goods, x.k) >= 0) theme = true;
        int bonus = 0;
        if (theme) bonus += o.coins;
        bonus += Mathf.RoundToInt(o.coins * (0.03f * (Stars() - 1) + 0.01f * S.furniture.Count));
        if (bonus > 0) { S.coins += bonus; if (theme) Toast(th.name + ": +" + bonus + " Münzen extra!"); }
        if (UnityEngine.Random.value < 0.08f) GiveCard();
    }

    // =====================================================================
    // Tiere: Charakter, Tierarzt, Tierkinder
    // =====================================================================
    static readonly string[] TRAITS = { "fleißig", "verschlafen", "gesellig", "neugierig" };
    int Trait(Animal a) { int h = 7; foreach (var c in (a.name ?? "") + a.k) h = h * 31 + c; return Mathf.Abs(h) % TRAITS.Length; }
    float TraitSpeed(Animal a) { int t = Trait(a); return t == 0 ? 0.85f : t == 1 ? 1.15f : 1f; }
    bool IsBaby(Animal a) { return a.born > 0 && Now() - a.born < 24 * 3600000L; }
    readonly Dictionary<Transform, Vector3> babyBase = new Dictionary<Transform, Vector3>();
    void ScaleBaby(Transform who, Animal a)
    {
        if (who == null) return;
        Vector3 b; if (!babyBase.TryGetValue(who, out b)) { b = who.localScale; babyBase[who] = b; }
        who.localScale = b * (IsBaby(a) ? 0.6f : 1f);
    }
    void VetSection()
    {
        var sick = S.animals.FindAll(a => a.sick);
        if (sick.Count == 0) return;
        GUILayout.Label("<b>Tierarzt</b> – kranke Tiere geben nichts, bis sie behandelt sind", sLbl);
        foreach (var a in sick)
        {
            string nm = (a.name != "" ? a.name : a.k == "chicken" ? "Huhn" : "Kuh");
            bool salve = Has("salve") > 0;
            if (Row(nm + " ist krank", salve ? "Heilsalbe geben" : "Tierarzt (40)", salve || S.coins >= 40, 140))
            {
                if (salve) Take("salve", 1); else S.coins -= 40;
                a.sick = false; a.pet = Now(); Track("cured", 1); GainXP(3);
                if (Stat("cured") == 10) Diary("Medaille: 10 Tiere gesund gepflegt!");
                Toast(nm + " ist wieder gesund!"); Commit();
            }
        }
        GUILayout.Space(6);
    }
    string AnimalTag(Animal a) { return (a.sick ? " ✚" : "") + (IsBaby(a) ? " (klein)" : "") + " · " + TRAITS[Trait(a)]; }
    bool HerbTea()
    {
        if (Has("tea") <= 0) return false;
        if (GUILayout.Button("Kräutertee verteilen: alle Tiere glücklich", sBtnSec, GUILayout.Height(40)))
        { Take("tea", 1); long t = Now(); foreach (var a in S.animals) a.pet = t; Toast("Alle Tiere genießen den Tee."); Commit(); return true; }
        return false;
    }

    // =====================================================================
    // Hundetraining
    // =====================================================================
    static readonly string[] DOG_SKILLS = { "Hühner hüten", "Füchse verjagen", "Schatzspürnase" };
    static readonly string[] DOG_INFO = { "glückliche Hühner legen ein Ei mehr", "nachts bringt der Fuchs doppelt so viel", "findet doppelt so oft etwas, mehr Schatzkisten" };
    bool DogHas(int skill) { return S.pet == "dog" && (S.dogSkill & (1 << skill)) != 0; }
    void DogTraining()
    {
        if (S.pet != "dog") return;
        GUILayout.Space(6);
        GUILayout.Label("<b>Hundeschule</b>", sLbl);
        int next = -1;
        for (int i = 0; i < DOG_SKILLS.Length; i++)
        {
            if (DogHas(i)) GUILayout.Label("✓ " + DOG_SKILLS[i] + " – " + DOG_INFO[i], sLbl);
            else if (next < 0) next = i;
        }
        if (next < 0) { GUILayout.Label("Dein Hund kann alles! Ein echter Hofhund.", sLbl); return; }
        long t = Now();
        GUILayout.Label("Lernt gerade: " + DOG_SKILLS[next] + " (" + S.dogTrain + "/3)", sLbl);
        if (t - S.dogTrainAt < 30 * 60000L) GUILayout.Label("<size=12>Nächstes Training in " + Fmt(S.dogTrainAt + 30 * 60000L - t) + "</size>", sLbl);
        else if (GUILayout.Button("Trainieren (1 Brot als Leckerli)", sBtn, GUILayout.Height(42)))
        {
            if (Has("bread") < 1) Toast("Du brauchst 1 Brot als Leckerli.");
            else
            {
                Take("bread", 1); S.dogTrainAt = t; S.dogTrain++; petHappyAnim = true; petHappyT = Time.time + 3f;
                if (S.dogTrain >= 3) { S.dogTrain = 0; S.dogSkill |= 1 << next; Celebrate(DOG_SKILLS[next] + "!", false); Diary("Der Hofhund hat „" + DOG_SKILLS[next] + "“ gelernt."); }
                else Toast("Braver Hund!");
                Commit();
            }
        }
    }

    // =====================================================================
    // Sammelkarten
    // =====================================================================
    static readonly string[] CARD_SETS = { "Tiere", "Pflanzen", "Hof" };
    static readonly string[][] CARDS = {
        new[]{ "Huhn", "Kuh", "Pferd", "Biene", "Schaf", "Fuchs" },
        new[]{ "Weizen", "Mais", "Karotte", "Apfel", "Sonnenblume", "Kürbis" },
        new[]{ "Mühle", "Bäckerei", "Scheune", "Silo", "Leuchtturm", "Brunnen" },
    };
    static readonly string[] CARD_BONUS = { "Tiere bleiben 1 Stunde länger glücklich", "Felder wachsen 10 % schneller", "Gebäude arbeiten 5 % schneller" };
    bool SetDone(int s) { if (S.cards == null) return false; foreach (var c in CARDS[s]) if (!S.cards.Contains(s + ":" + c)) return false; return true; }
    void GiveCard()
    {
        int s = UnityEngine.Random.Range(0, 3); string c = CARDS[s][UnityEngine.Random.Range(0, 6)]; string key = s + ":" + c;
        if (S.cards.Contains(key)) { S.coins += 15; Toast("Doppelte Karte „" + c + "“ – getauscht gegen 15 Münzen."); return; }
        S.cards.Add(key); Toast("Neue Sammelkarte: " + c + "!");
        if (SetDone(s)) { Celebrate("Set „" + CARD_SETS[s] + "“ komplett!", true); Diary("Sammelkarten-Set „" + CARD_SETS[s] + "“ vollständig: " + CARD_BONUS[s] + "."); }
    }
    bool CardsPanel()
    {
        if (panel != "cards") return false;
        GUILayout.Label("Sammelkarten", sBig);
        GUILayout.Label("<size=12>Karten gibt es in Schatzkisten, bei Gästen, auf Inselausflügen, am Wunschbrunnen und manchmal bei Aufträgen. Volle Sets geben dauerhafte Boni.</size>", sLbl);
        for (int s = 0; s < 3; s++)
        {
            GUILayout.Space(6);
            GUILayout.Label("<b>" + CARD_SETS[s] + "</b>" + (SetDone(s) ? " ✓ " + CARD_BONUS[s] : " – Bonus: " + CARD_BONUS[s]), sLbl);
            var r = GUILayoutUtility.GetRect(300, 62);
            float w = r.width / 6f;
            for (int i = 0; i < 6; i++)
            {
                var cr = new Rect(r.x + i * w + 2, r.y, w - 4, 60);
                bool has = S.cards.Contains(s + ":" + CARDS[s][i]);
                GUI.color = has ? new Color(1f, 0.93f, 0.7f) : new Color(0.8f, 0.8f, 0.8f, 0.6f);
                GUI.DrawTexture(cr, White); GUI.color = Color.white;
                GUI.Label(cr, has ? "<size=10><b>" + CARDS[s][i] + "</b></size>" : "<size=16>?</size>", sNumCenter);
            }
        }
        return true;
    }

    // =====================================================================
    // Kalender (Advent im Dezember, sonst 30 Türchen)
    // =====================================================================
    int CalDays() { var n = DateTime.Now; return n.Month == 12 ? 24 : Mathf.Min(30, DateTime.DaysInMonth(n.Year, n.Month)); }
    void CheckCal() { if (S.calMonth != MonthId()) { S.calMonth = MonthId(); S.calOpened = 0; } }
    bool CalOpenable() { CheckCal(); int d = Mathf.Min(DateTime.Now.Day, CalDays()); for (int i = 1; i <= d; i++) if ((S.calOpened & (1L << i)) == 0) return true; return false; }
    bool CalendarPanel()
    {
        if (panel != "calendar") return false;
        CheckCal();
        bool advent = DateTime.Now.Month == 12; int days = CalDays(), today = DateTime.Now.Day;
        GUILayout.Label(advent ? "Adventskalender" : "Hof-Kalender", sBig);
        GUILayout.Label("<size=12>Jeden Tag ein Türchen – verpasste Tage kannst du nachholen. Hinter dem letzten wartet eine besondere Deko.</size>", sLbl);
        int cols = 6, rows = Mathf.CeilToInt(days / (float)cols);
        var area = GUILayoutUtility.GetRect(300, rows * 52);
        float w = area.width / cols;
        for (int i = 1; i <= days; i++)
        {
            int c = (i - 1) % cols, r = (i - 1) / cols;
            var cell = new Rect(area.x + c * w + 2, area.y + r * 52 + 2, w - 4, 48);
            bool open = (S.calOpened & (1L << i)) != 0, can = !open && i <= today;
            GUI.color = open ? new Color(0.85f, 0.95f, 0.8f) : can ? (advent ? new Color(0.9f, 0.35f, 0.3f) : new Color(1f, 0.8f, 0.35f)) : new Color(0.75f, 0.7f, 0.65f, 0.6f);
            GUI.DrawTexture(cell, White); GUI.color = Color.white;
            if (GUI.Button(cell, open ? "<size=11>✓</size>" : "<size=16><b>" + i + "</b></size>", GUIStyle.none) && can) OpenDoor(i, days);
            if (!open) GUI.Label(cell, "<size=16><b>" + i + "</b></size>", sNumCenter); else GUI.Label(cell, "<size=12>✓</size>", sNumCenter);
        }
        return true;
    }
    void OpenDoor(int i, int days)
    {
        S.calOpened |= 1L << i;
        string msg;
        if (i == days) { S.coins += 300; StartPlacing(DateTime.Now.Month == 12 ? "advstar" : "calstatue"); msg = "Großes Türchen! 300 Münzen und eine besondere Deko"; Diary("Alle Kalender-Türchen geöffnet!"); }
        else if (i % 7 == 0) { GiveCard(); msg = "eine Sammelkarte"; }
        else if (i % 5 == 0) { S.tokens += 2; msg = "2 Marken"; }
        else if (i % 3 == 0) { var pool = Unlocked(); string k = pool[rng.Next(pool.Count)]; if (Add(k, 3)) msg = "3× " + NAME[k]; else { S.coins += VAL[k] * 3; msg = VAL[k] * 3 + " Münzen"; } }
        else { int c = 20 + i * 5; S.coins += c; msg = c + " Münzen"; }
        Sfx("coin"); Toast("Türchen " + i + ": " + msg); Commit();
    }

    // =====================================================================
    // Wochenmarkt (Samstag und Sonntag)
    // =====================================================================
    bool MarketDay() { var d = DateTime.Now.DayOfWeek; return d == DayOfWeek.Saturday || d == DayOfWeek.Sunday; }
    bool MarketPanel()
    {
        if (panel != "market2") return false;
        GUILayout.Label("Wochenmarkt in der Stadt", sBig);
        if (!MarketDay()) { GUILayout.Label("Der Markt ist samstags und sonntags geöffnet.", sLbl); return true; }
        if (S.marketDay != Today()) { S.marketDay = Today(); S.marketSold.Clear(); }
        GUILayout.Label("<size=12>Die Händler feilschen – die Preise ändern sich jeden Tag. " + (S.horse ? "Dein Pferdewagen bringt 20 % mehr." : "Mit einem Pferd bekämst du 20 % mehr.") + " Je Ware höchstens 10 Stück.</size>", sLbl);
        var r = new System.Random(Today() * 7 + 3); var pool = Unlocked();
        var picks = new List<string>();
        for (int i = 0; i < 12 && picks.Count < 6; i++) { string k = pool[r.Next(pool.Count)]; if (!picks.Contains(k)) picks.Add(k); }
        foreach (var k in picks)
        {
            int kh = 0; foreach (var ch in k) kh = kh * 31 + ch;
            float mult = 0.8f + (float)new System.Random(Today() * 31 + Mathf.Abs(kh % 1000)).NextDouble();
            int price = Mathf.Max(1, Mathf.RoundToInt(VAL[k] * mult * (S.horse ? 1.2f : 1f)));
            var sold = S.marketSold.Find(x => x.k == k); int n = sold != null ? sold.n : 0;
            string trend = mult > 1.4f ? " <color=#2e8b3a>▲ gefragt</color>" : mult < 1.0f ? " <color=#b03020>▼</color>" : "";
            if (Row(NAME[k] + " · " + price + " Münzen" + trend + " (" + Has(k) + ", verkauft " + n + "/10)", "Verkaufen", Has(k) > 0 && n < 10, 110))
            {
                Take(k, 1); S.coins += price; if (sold == null) { sold = new Item { k = k }; S.marketSold.Add(sold); } sold.n++; Track("market", 1); Commit();
            }
        }
        return true;
    }

    // =====================================================================
    // Lieferfahrten in Nachbardörfer
    // =====================================================================
    class VillageDef { public string id, name, info; public int minutes; public Vector2 map; }
    static readonly VillageDef[] VILLAGES = {
        new VillageDef{ id="linden", name="Lindenau", info="kleines Dorf, mag Backwaren", minutes=20, map=new Vector2(0.25f, 0.3f) },
        new VillageDef{ id="birken", name="Birkenfeld", info="Handwerkerdorf, zahlt gut für Rohstoffe", minutes=40, map=new Vector2(0.7f, 0.25f) },
        new VillageDef{ id="see", name="Seestadt", info="große Stadt am See, kauft Feinkost", minutes=60, map=new Vector2(0.8f, 0.75f) },
    };
    int VFriend(string id) { var it = S.vfriend.Find(x => x.k == id); return it != null ? it.n : 0; }
    List<Item> VillageWants(int vi)
    {
        var r = new System.Random(Today() * 13 + vi * 101); var pool = Unlocked(); var l = new List<Item>();
        for (int i = 0; i < 8 && l.Count < 2; i++) { string k = pool[r.Next(pool.Count)]; if (l.Exists(x => x.k == k)) continue; l.Add(new Item { k = k, n = VAL[k] <= 8 ? 5 + vi * 2 : VAL[k] <= 30 ? 2 + vi : 1 + vi / 2 }); }
        return l;
    }
    bool MapPanel()
    {
        if (panel != "map") return false;
        GUILayout.Label("Lieferfahrten", sBig);
        GUILayout.Label("<size=12>Belade den Pferdewagen und fahre in die Nachbardörfer. Jedes Dorf hat eigene Wünsche – je öfter du lieferst, desto besser zahlen sie." + (S.horse ? " Dein Pferd fährt doppelt so schnell." : "") + "</size>", sLbl);
        // Karte
        var m = GUILayoutUtility.GetRect(300, 130);
        GUI.color = C("#8fc46a"); GUI.DrawTexture(m, White);
        GUI.color = C("#5aa0d8"); GUI.DrawTexture(new Rect(m.x + m.width * 0.62f, m.y + m.height * 0.55f, m.width * 0.38f, m.height * 0.45f), White);
        var home = new Vector2(m.x + m.width * 0.45f, m.y + m.height * 0.6f);
        foreach (var v in VILLAGES)
        {
            var p = new Vector2(m.x + v.map.x * m.width, m.y + v.map.y * m.height);
            int steps = 12; GUI.color = C("#c8a060");
            for (int i = 0; i <= steps; i++) { var q = Vector2.Lerp(home, p, i / (float)steps); GUI.DrawTexture(new Rect(q.x - 2, q.y - 2, 4, 4), White); }
            GUI.color = C("#c8402f"); GUI.DrawTexture(new Rect(p.x - 6, p.y - 6, 12, 12), RingFill);
            GUI.color = Color.white; GUI.Label(new Rect(p.x - 50, p.y + 6, 100, 18), "<size=11><b>" + v.name + "</b></size>", sNumCenter);
        }
        GUI.color = C("#ffc42e"); GUI.DrawTexture(new Rect(home.x - 7, home.y - 7, 14, 14), RingFill);
        GUI.color = Color.white; GUI.Label(new Rect(home.x - 50, home.y + 6, 100, 18), "<size=11><b>Sonnenhof</b></size>", sNumCenter);
        long t = Now();
        for (int vi = 0; vi < VILLAGES.Length; vi++)
        {
            var v = VILLAGES[vi]; GUILayout.Space(6);
            int fr = VFriend(v.id);
            GUILayout.Label("<b>" + v.name + "</b> · " + v.info + " · Freundschaft " + new string('♥', Mathf.Min(5, fr / 2)) + (fr < 10 ? new string('♡', 5 - Mathf.Min(5, fr / 2)) : ""), sLbl);
            var trip = S.trips.Find(x => x.v == v.id);
            if (trip != null) { GUILayout.Label("Wagen unterwegs – zurück in " + Fmt(trip.back - t), sLbl); continue; }
            if (S.nbDone.Contains(1000 + vi * 100000 + Today() % 100000)) { GUILayout.Label("Heute schon beliefert – morgen gibt es neue Wünsche.", sLbl); continue; }
            var wants = VillageWants(vi); string txt = "Wünscht: "; bool ok = true; int val = 0;
            foreach (var x in wants) { txt += x.n + "× " + NAME[x.k] + " (" + Has(x.k) + ")  "; if (Has(x.k) < x.n) ok = false; val += VAL[x.k] * x.n; }
            int coins = Mathf.RoundToInt(val * (1.9f + 0.25f * vi) * (1f + 0.05f * Mathf.Min(10, fr)));
            int mins = S.horse ? v.minutes / 2 : v.minutes;
            if (Row(txt + "→ " + coins + " Münzen · " + mins + " Min.", "Losfahren", ok, 110))
            {
                foreach (var x in wants) Take(x.k, x.n);
                S.trips.Add(new Trip { v = v.id, back = t + mins * 60000L, coins = coins });
                S.nbDone.Add(1000 + vi * 100000 + Today() % 100000);
                Toast("Der Wagen fährt nach " + v.name + "!"); Commit();
            }
        }
        return true;
    }
    void TickTrips()
    {
        long t = Now();
        for (int i = S.trips.Count - 1; i >= 0; i--)
        {
            var tr = S.trips[i]; if (t < tr.back) continue;
            S.trips.RemoveAt(i);
            S.coins += tr.coins; GainXP(10);
            var f = S.vfriend.Find(x => x.k == tr.v); if (f == null) { f = new Item { k = tr.v }; S.vfriend.Add(f); } f.n++;
            var v = Array.Find(VILLAGES, x => x.id == tr.v);
            Toast("Der Wagen ist zurück aus " + (v != null ? v.name : "dem Dorf") + ": +" + tr.coins + " Münzen");
            Track("trips", 1); PassPoints(2);
            Commit();
        }
        // alte Tages-Markierungen aufräumen
        if (S.nbDone.Count > 60) S.nbDone.RemoveRange(0, S.nbDone.Count - 60);
    }

    // =====================================================================
    // Tauschbörse im Dorf
    // =====================================================================
    bool SwapPanel()
    {
        if (panel != "swap") return false;
        if (S.swapDay != Today()) { S.swapDay = Today(); S.swapDone.Clear(); }
        GUILayout.Label("Tauschbörse", sBig);
        GUILayout.Label("<size=12>Am Schwarzen Brett hängen die Tauschwünsche der Dorfbewohner. Faire Tausche bringen Herzen.</size>", sLbl);
        var pool = Unlocked();
        for (int i = 0; i < VILL.Length; i++)
        {
            var v = VILL[i]; if (v.lv > S.lv) continue;
            var r = new System.Random(Today() * 17 + i * 7);
            string give = pool[r.Next(pool.Count)], get = pool[r.Next(pool.Count)];
            if (give == get) continue;
            int gn = Mathf.Max(1, 30 / Mathf.Max(1, VAL[give])), gv = VAL[give] * gn;
            int rn = Mathf.Max(1, Mathf.RoundToInt(gv * 1.4f / Mathf.Max(1, VAL[get])));
            if (S.swapDone.Contains(i)) { GUILayout.Label("✓ " + v.name + ": getauscht", sLbl); continue; }
            if (Row(v.name + ": gibt " + rn + "× " + NAME[get] + " für " + gn + "× " + NAME[give] + " (" + Has(give) + ")", "Tauschen", Has(give) >= gn, 100))
            {
                Take(give, gn);
                if (!Add(get, rn)) { Add(give, gn); return true; }
                S.swapDone.Add(i); WishFor(v).hearts++; Track("swaps", 1); Toast(v.name + " freut sich über den Tausch! ♥"); Commit();
            }
        }
        return true;
    }

    // =====================================================================
    // Erntedank-Wagen (jeden Monat)
    // =====================================================================
    static readonly int[] WAGON_STEPS = { 500, 1500, 3500 };
    bool WagonPanel()
    {
        if (panel != "wagon") return false;
        if (S.wagonMonth != MonthId()) { S.wagonMonth = MonthId(); S.wagonValue = 0; S.wagonClaim = 0; }
        GUILayout.Label("Erntedank-Wagen", sBig);
        GUILayout.Label("<size=12>Belade den Festwagen mit deinen Waren. Je voller er bis Monatsende ist, desto größer das Fest – und die Belohnung.</size>", sLbl);
        GUILayout.Label("Beladen: <b>" + S.wagonValue + "</b> Warenwert", sLbl);
        var bar = GUILayoutUtility.GetRect(300, 18);
        GUI.color = new Color(0, 0, 0, 0.15f); GUI.DrawTexture(bar, White);
        GUI.color = C("#e0a820"); GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(S.wagonValue / (float)WAGON_STEPS[2]), bar.height), White); GUI.color = Color.white;
        string[] names = { "Dorffest", "Großes Fest", "Riesiges Erntefest" };
        for (int i = 0; i < 3; i++)
        {
            bool reached = S.wagonValue >= WAGON_STEPS[i], claimed = S.wagonClaim > i;
            if (claimed) GUILayout.Label("✓ " + names[i], sLbl);
            else if (Row(names[i] + " ab " + WAGON_STEPS[i] + " · " + (i == 2 ? "800 Münzen, 5 Marken, Karte" : i == 1 ? "350 Münzen, 3 Marken" : "120 Münzen"), "Feiern", reached && S.wagonClaim == i, 90))
            {
                S.wagonClaim = i + 1;
                if (i == 0) S.coins += 120; else if (i == 1) { S.coins += 350; S.tokens += 3; } else { S.coins += 800; S.tokens += 5; GiveCard(); }
                Celebrate(names[i] + "!", i == 2); Diary(names[i] + " mit dem Erntedank-Wagen gefeiert."); Commit();
            }
        }
        GUILayout.Space(6);
        GUILayout.Label("<b>Waren aufladen</b> (je Tipp 1 Stück)", sLbl);
        foreach (var it in S.inv.ToArray())
            if (it.n > 0 && Row(NAME[it.k] + " (" + it.n + ") · Wert " + VAL[it.k], "Aufladen", true, 100)) { Take(it.k, 1); S.wagonValue += VAL[it.k]; Commit(); }
        return true;
    }

    // =====================================================================
    // Ausstellung und Jahreschronik
    // =====================================================================
    bool MuseumPanel()
    {
        if (panel != "museum") return false;
        GUILayout.Label("Sammel-Ausstellung", sBig);
        GUILayout.Label("<size=12>Die Vitrinen in der Scheune zeigen deine schönsten Funde.</size>", sLbl);
        string[] rare = { "gem", "gold", "pearl", "shell", "goldhoney", "goldtool", "caviar", "mcheese" };
        foreach (var k in rare)
        {
            if (!NAME.ContainsKey(k)) continue;
            var r = GUILayoutUtility.GetRect(300, 40);
            GUI.DrawTexture(new Rect(r.x, r.y + 2, 36, 36), GoodIcon(k));
            GUI.Label(new Rect(r.x + 44, r.y + 2, r.width - 44, 36), "<b>" + NAME[k] + "</b> · im Lager " + Has(k) + " · insgesamt gefunden " + Stat("got:" + k), sLbl);
        }
        GUILayout.Space(6);
        int fishes = S.fishes != null ? S.fishes.Count : 0;
        GUILayout.Label("Fischarten gefangen: <b>" + fishes + "</b> · Pokale: <b>" + Stat("trophy") + "</b> · Schatzkisten: <b>" + Stat("chests") + "</b> · Sammelkarten: <b>" + S.cards.Count + "/18</b> · Inselausflüge: <b>" + Stat("island") + "</b>", sLbl);
        if (S.fishes != null) foreach (var f in S.fishes) GUILayout.Label("<size=12>· " + f.k + ": " + f.n + " cm</size>", sLbl);
        return true;
    }
    int YearDelta(string k) { var b = S.yearBase.Find(x => x.k == k); return Stat(k) - (b != null ? b.n : 0); }
    bool ChroniclePanel()
    {
        if (panel != "chronicle") return false;
        GUILayout.Label("Jahreschronik " + S.yearId, sBig);
        GUILayout.Label("<size=12>Dein Hof in diesem Jahr" + (DateTime.Now.Month == 12 ? " – Zeit für einen Rückblick!" : " (bisher)") + "</size>", sLbl);
        string best = ""; int bestN = 0;
        foreach (var k in NAME.Keys) { int d = YearDelta("got:" + k); if (d > bestN) { bestN = d; best = k; } }
        GUILayout.Label("Aufträge geliefert: <b>" + YearDelta("orders") + "</b>", sLbl);
        if (best != "") GUILayout.Label("Meistgeerntet: <b>" + NAME[best] + "</b> (" + bestN + ")", sLbl);
        GUILayout.Label("Eier: <b>" + YearDelta("got:egg") + "</b> · Milch: <b>" + YearDelta("got:milk") + "</b> · Brote: <b>" + YearDelta("got:bread") + "</b>", sLbl);
        GUILayout.Label("Hofladen-Verkäufe: <b>" + YearDelta("stall") + "</b> · Schiffe: <b>" + YearDelta("ships") + "</b> · Ausbauten: <b>" + YearDelta("upgrades") + "</b>", sLbl);
        Animal fav = null; foreach (var a in S.animals) if (fav == null || a.pet > fav.pet) fav = a;
        if (fav != null && fav.name != "") GUILayout.Label("Lieblingstier: <b>" + fav.name + "</b>", sLbl);
        GUILayout.Label("Level jetzt: <b>" + S.lv + "</b> · Hof-Ruf: <b>" + StarText(Stars()) + "</b>", sLbl);
        GUILayout.Space(6);
        GUILayout.Label("<b>Momente</b>", sLbl);
        int shown = 0;
        foreach (var e in S.diary) { if (!e.Contains("." + S.yearId + "|")) continue; var p = e.Split('|'); GUILayout.Label("<size=12>" + p[0] + " – " + (p.Length > 1 ? p[1] : "") + "</size>", sLbl); if (++shown >= 15) break; }
        return true;
    }

    // =====================================================================
    // Pferderennen (Mini-Spiel)
    // =====================================================================
    bool raceOn; float raceT, raceY, raceVy, raceSpeed; int raceScore, raceHits; float raceLastUpd;
    readonly List<Vector2> raceObs = new List<Vector2>();   // x, Art (0 Heuballen, 1 Apfel)
    bool RacePanel()
    {
        if (panel != "race") return false;
        GUILayout.Label("Erntefest-Rennen", sBig);
        if (!S.horse) { GUILayout.Label("Dafür brauchst du ein Pferd (Bauen → Pferdestall).", sLbl); return true; }
        GUILayout.Label("<size=12>Tippe auf „Springen“, um über Heuballen zu springen, und sammle Äpfel. 30 Sekunden, drei Stolperer und es ist vorbei. Bestwert: " + S.raceBest + "</size>", sLbl);
        var r = GUILayoutUtility.GetRect(300, 150);
        float groundY = r.yMax - 22;
        if (Event.current.type == EventType.Repaint && raceOn)
        {
            float dt = Mathf.Min(0.05f, Time.realtimeSinceStartup - raceLastUpd); raceLastUpd = Time.realtimeSinceStartup;
            raceT -= dt; raceSpeed = 150f + (30f - raceT) * 4f;
            raceVy -= 900f * dt; raceY = Mathf.Max(0f, raceY + raceVy * dt); if (raceY <= 0f) raceVy = 0f;
            for (int i = raceObs.Count - 1; i >= 0; i--)
            {
                var o = raceObs[i]; o.x -= raceSpeed * dt; raceObs[i] = o;
                float hx = 50f;
                if (Mathf.Abs(o.x - hx) < 20f)
                {
                    if (o.y == 0f && raceY < 24f) { raceHits++; raceObs.RemoveAt(i); Vibe(); continue; }
                    if (o.y == 1f && raceY > 20f) { raceScore += 5; raceObs.RemoveAt(i); Sfx("pop"); continue; }
                }
                if (o.x < -20f) { if (o.y == 0f) raceScore += 2; raceObs.RemoveAt(i); }
            }
            if (raceObs.Count == 0 || raceObs[raceObs.Count - 1].x < r.width - 110f - UnityEngine.Random.Range(0f, 80f))
                raceObs.Add(new Vector2(r.width + 20f, UnityEngine.Random.value < 0.35f ? 1f : 0f));
            if (raceT <= 0f || raceHits >= 3)
            {
                raceOn = false;
                int coins = raceScore * 2; S.coins += coins; Track("races", 1);
                if (raceScore > S.raceBest) { S.raceBest = raceScore; Celebrate("Neuer Rekord: " + raceScore + "!", true); Diary("Rekord beim Erntefest-Rennen: " + raceScore + " Punkte."); }
                Toast("Rennen vorbei: " + raceScore + " Punkte, +" + coins + " Münzen"); Commit();
            }
        }
        GUI.color = C("#bfe3f5"); GUI.DrawTexture(new Rect(r.x, r.y, r.width, groundY - r.y), White);
        GUI.color = C("#6ab04c"); GUI.DrawTexture(new Rect(r.x, groundY, r.width, r.yMax - groundY), White);
        foreach (var o in raceObs)
        {
            if (o.x < -20 || o.x > r.width + 20) continue;
            if (o.y == 0f) { GUI.color = C("#e0b84a"); GUI.DrawTexture(new Rect(r.x + o.x - 12, groundY - 20, 24, 20), White); GUI.color = C("#c8983a"); GUI.DrawTexture(new Rect(r.x + o.x - 12, groundY - 12, 24, 3), White); }
            else { GUI.color = Color.white; GUI.DrawTexture(new Rect(r.x + o.x - 10, groundY - 62, 20, 20), GoodIcon("apple")); }
        }
        // Pferd
        float hy = groundY - 30 - raceY;
        GUI.color = C("#8a5a30"); GUI.DrawTexture(new Rect(r.x + 32, hy, 40, 18), White);
        GUI.DrawTexture(new Rect(r.x + 66, hy - 12, 12, 18), White);
        GUI.color = C("#5a3a1e"); GUI.DrawTexture(new Rect(r.x + 64, hy - 14, 4, 10), White);
        float leg = raceOn ? Mathf.Sin(Time.realtimeSinceStartup * 20f) * 3f : 0f;
        GUI.DrawTexture(new Rect(r.x + 36 + leg, hy + 18, 4, 12), White); GUI.DrawTexture(new Rect(r.x + 64 - leg, hy + 18, 4, 12), White);
        GUI.color = C("#c8402f"); GUI.DrawTexture(new Rect(r.x + 48, hy - 10, 10, 12), White);
        GUI.color = Color.white;
        GUI.Label(new Rect(r.x + 6, r.y + 4, r.width, 20), "<b>" + raceScore + "</b> Punkte · " + Mathf.CeilToInt(Mathf.Max(0, raceT)) + " s · " + new string('✖', raceHits), sLbl);
        if (raceOn) { if (GUILayout.Button("Springen!", sBtn, GUILayout.Height(60)) && raceY <= 0.1f) { raceVy = 430f; Sfx("click"); } }
        else if (GUILayout.Button("Rennen starten", sBtn, GUILayout.Height(52))) { raceOn = true; raceT = 30f; raceY = 0; raceVy = 0; raceScore = 0; raceHits = 0; raceObs.Clear(); raceLastUpd = Time.realtimeSinceStartup; }
        return true;
    }

    // =====================================================================
    // Mitarbeiter mit Fähigkeiten
    // =====================================================================
    class WorkerDef { public string id, name, job; }
    static readonly WorkerDef[] WORKERS = {
        new WorkerDef{ id="milker", name="Melkerin Greta", job="melkt die Kühe und füttert sie" },
        new WorkerDef{ id="baker", name="Bäcker Bruno", job="holt Brot aus der Bäckerei und backt nach" },
        new WorkerDef{ id="gardener", name="Gärtnerin Gisela", job="erntet Gewächshaus, Kräuter und Obstgarten und füllt nach" },
    };
    long WUntil(string id) { return id == "milker" ? S.workMilker : id == "baker" ? S.workBaker : S.workGardener; }
    void WSet(string id, long v) { if (id == "milker") S.workMilker = v; else if (id == "baker") S.workBaker = v; else S.workGardener = v; }
    int WSkill(string id) { int m = id == "milker" ? S.skillMilker : id == "baker" ? S.skillBaker : S.skillGardener; return Mathf.Min(5, 1 + m / 60); }
    void WAddMinutes(string id, int m) { if (id == "milker") S.skillMilker += m; else if (id == "baker") S.skillBaker += m; else S.skillGardener += m; }
    float nextWork, workMinute;
    void WorkersSection()
    {
        GUILayout.Label("<b>Mitarbeiter</b> – lernen mit jeder Stunde dazu und arbeiten dann schneller", sLbl);
        long t = Now();
        foreach (var w in WORKERS)
        {
            long u = WUntil(w.id); int sk = WSkill(w.id);
            if (u > t) { GUILayout.Label("✓ " + w.name + " (Können " + sk + "/5) " + w.job + " · noch " + Fmt(u - t), sLbl); continue; }
            if (Row(w.name + " · " + w.job + " · Können " + sk + "/5 · 1 Stunde", "90 Münzen", S.lv >= 5 && S.coins >= 90, 110)) { S.coins -= 90; WSet(w.id, t + 3600000L); Toast(w.name + " legt los!"); Commit(); }
            if (Row(w.name + " · 8 Stunden (ab Level 5)", "500 Münzen", S.lv >= 5 && S.coins >= 500, 110)) { S.coins -= 500; WSet(w.id, t + 8 * 3600000L); Toast(w.name + " legt los!"); Commit(); }
        }
    }
    void TickWorkers()
    {
        long t = Now();
        if (Time.time > workMinute) { workMinute = Time.time + 60f; foreach (var w in WORKERS) if (WUntil(w.id) > t) WAddMinutes(w.id, 1); }
        if (Time.time < nextWork) return;
        nextWork = Time.time + 2f;
        bool changed = false;
        if (S.workMilker > t && S.pasture && UnityEngine.Random.value < WSkill("milker") / 5f + 0.2f)
        {
            foreach (var a in S.animals) if (a.k == "cow" && !a.sick && a.e > 0 && t >= a.e && Add("milk", AnimalYield(a))) { a.e = 0; changed = true; }
            foreach (var a in S.animals) if (a.k == "cow" && !a.sick && a.e == 0 && Has("kfeed") > 0) { Take("kfeed", 1); a.s = t; a.e = t + (long)(60000 * TraitSpeed(a)); changed = true; }
        }
        if (S.workBaker > t && UnityEngine.Random.value < WSkill("baker") / 5f + 0.2f)
        {
            var q = S.bakery;
            while (q.Count > 0 && q[0].e <= t && Add(q[0].o, q[0].q)) { q.RemoveAt(0); changed = true; }
            if (q.Count < BSlots("bakery")) changed |= Refill("bakery", q, string.IsNullOrEmpty(S.bakeryLast) ? "bread" : S.bakeryLast, RecipesFor("bakery", REC["bakery"]));
        }
        if (S.workGardener > t && UnityEngine.Random.value < WSkill("gardener") / 5f + 0.2f)
        {
            for (int i = 0; i < S.prods.Count; i++)
            {
                var p = S.prods[i]; if (p.id != "green" && p.id != "herbs" && p.id != "orchard") continue;
                var d = BDefOf(p.id); if (d == null) continue;
                while (p.q.Count > 0 && p.q[0].e <= t && Add(p.q[0].o, p.q[0].q)) { p.q.RemoveAt(0); changed = true; }
                string last = string.IsNullOrEmpty(p.last) && d.rec.Length > 0 ? d.rec[0].o : p.last;
                changed |= Refill("p:" + i, p.q, last, RecipesFor("p:" + i, d.rec));
            }
        }
        if (changed) Commit();
    }

    // =====================================================================
    // Bauernhaus einrichten
    // =====================================================================
    class FurnDef { public string id, name; public int cost; public Rect spot; public string col; }
    static readonly FurnDef[] FURN = {
        new FurnDef{ id="rug", name="Flickenteppich", cost=80, spot=new Rect(0.3f,0.78f,0.4f,0.12f), col="#c86b4a" },
        new FurnDef{ id="table", name="Bauerntisch", cost=150, spot=new Rect(0.38f,0.58f,0.24f,0.16f), col="#8a5a30" },
        new FurnDef{ id="oven", name="Kachelofen", cost=300, spot=new Rect(0.04f,0.3f,0.16f,0.55f), col="#2f6fae" },
        new FurnDef{ id="sofa", name="Sofa", cost=200, spot=new Rect(0.68f,0.56f,0.28f,0.2f), col="#4aa02c" },
        new FurnDef{ id="picture", name="Familienbild", cost=60, spot=new Rect(0.42f,0.15f,0.16f,0.14f), col="#d6a630" },
        new FurnDef{ id="shelf", name="Bücherregal", cost=180, spot=new Rect(0.24f,0.2f,0.14f,0.5f), col="#6e4a2a" },
        new FurnDef{ id="clock", name="Standuhr", cost=250, spot=new Rect(0.86f,0.22f,0.08f,0.4f), col="#5a3a1e" },
        new FurnDef{ id="plants", name="Zimmerpflanzen", cost=50, spot=new Rect(0.62f,0.32f,0.08f,0.18f), col="#3f8f25" },
    };
    bool HomePanel()
    {
        if (panel != "home") return false;
        GUILayout.Label("Bauernhaus", sBig);
        GUILayout.Label("<size=12>Richte deine gute Stube ein. Jedes Möbelstück macht den Hof gemütlicher: +1 % Münzen bei Aufträgen und ein besserer Hof-Ruf.</size>", sLbl);
        var r = GUILayoutUtility.GetRect(300, 180);
        GUI.color = C("#f3e3c4"); GUI.DrawTexture(new Rect(r.x, r.y, r.width, r.height * 0.7f), White);
        GUI.color = C("#b8885a"); GUI.DrawTexture(new Rect(r.x, r.y + r.height * 0.7f, r.width, r.height * 0.3f), White);
        GUI.color = C("#8fc8ea"); GUI.DrawTexture(new Rect(r.x + r.width * 0.72f, r.y + r.height * 0.12f, r.width * 0.12f, r.height * 0.22f), White);
        foreach (var f in FURN)
        {
            if (!S.furniture.Contains(f.id)) continue;
            var fr = new Rect(r.x + f.spot.x * r.width, r.y + f.spot.y * r.height, f.spot.width * r.width, f.spot.height * r.height);
            GUI.color = C(f.col); GUI.DrawTexture(fr, White);
            if (f.id == "oven") { GUI.color = C("#ff8a3d"); GUI.DrawTexture(new Rect(fr.x + fr.width * 0.25f, fr.yMax - fr.height * 0.3f, fr.width * 0.5f, fr.height * 0.18f), White); }
            if (f.id == "clock") { GUI.color = Color.white; GUI.DrawTexture(new Rect(fr.x + 2, fr.y + 4, fr.width - 4, fr.width - 4), RingFill); }
            if (f.id == "plants") { GUI.color = C("#b0703a"); GUI.DrawTexture(new Rect(fr.x, fr.yMax - 8, fr.width, 8), White); }
        }
        GUI.color = Color.white;
        foreach (var f in FURN)
        {
            if (S.furniture.Contains(f.id)) { GUILayout.Label("✓ " + f.name, sLbl); continue; }
            if (Row(f.name, f.cost + " Münzen", S.coins >= f.cost, 110)) { S.coins -= f.cost; S.furniture.Add(f.id); Sfx("coin"); Toast(f.name + " steht jetzt in der Stube."); if (S.furniture.Count == FURN.Length) Diary("Das Bauernhaus ist fertig eingerichtet."); Commit(); }
        }
        return true;
    }

    // =====================================================================
    // Wetterstation und Kräutergarten (Gebäude)
    // =====================================================================
    void ProdPlus(Prod p, BDef d)
    {
        if (d.id != "weather") return;
        long t = Now();
        GUILayout.Label("<b>Wetter bestellen</b> – einmal am Tag", sLbl);
        if (S.rainUntil > t) GUILayout.Label("Es regnet auf Bestellung – noch " + Fmt(S.rainUntil - t), sLbl);
        if (S.sunUntil > t) GUILayout.Label("Bestellte Sonne – noch " + Fmt(S.sunUntil - t), sLbl);
        if (S.weatherDay == Today()) { GUILayout.Label("Heute schon bestellt.", sLbl); return; }
        if (GUILayout.Button("Regen bestellen (1 Std.: Felder wachsen schneller)", sBtn, GUILayout.Height(44))) { S.weatherDay = Today(); S.rainUntil = t + 3600000L; S.sunUntil = 0; Toast("Wolken ziehen auf …"); Commit(); }
        if (GUILayout.Button("Sonne bestellen (1 Std.: Bienen fleißiger)", sBtn, GUILayout.Height(44))) { S.weatherDay = Today(); S.sunUntil = t + 3600000L; S.rainUntil = 0; Toast("Die Sonne lacht!"); Commit(); }
    }

    // =====================================================================
    // Dorf-Zentrale
    // =====================================================================
    bool VillagePanel()
    {
        if (panel != "village2") return false;
        GUILayout.Label("Dorf", sBig);
        GUILayout.Label("Hof-Ruf: <b>" + StarText(Stars()) + "</b> · Wochen-Thema: <b>" + ThemeNow().name + "</b>", sLbl);
        GUILayout.Space(4);
        Hub("Wochenmarkt" + (MarketDay() ? " – heute geöffnet!" : " (Sa/So)"), "market2");
        Hub("Lieferfahrten in Nachbardörfer" + (S.trips.Count > 0 ? " · " + S.trips.Count + " unterwegs" : ""), "map");
        Hub("Tauschbörse am Schwarzen Brett", "swap");
        Hub("Erntedank-Wagen", "wagon");
        Hub("Nachbarhöfe", "neighbors");
        Hub("Inselausflug" + (S.islandBack > Now() ? " · Boot unterwegs" : ""), "island");
        Hub((CalOpenable() ? "Kalender – Türchen offen!" : "Kalender"), "calendar");
        Hub("Sammelkarten (" + S.cards.Count + "/18)", "cards");
        Hub("Ausstellung", "museum");
        Hub("Jahreschronik", "chronicle");
        Hub("Erntefest-Rennen" + (S.horse ? "" : " (braucht Pferd)"), "race");
        Hub("Bauernhaus einrichten (" + S.furniture.Count + "/" + FURN.Length + ")", "home");
        GUILayout.Space(6);
        WorkersSection();
        return true;
    }
    void Hub(string label, string key) { if (GUILayout.Button(label, sBtnSec, GUILayout.Height(42))) { panel = key; scroll = Vector2.zero; Sfx("click"); } }

    bool PlusPanel()
    {
        return VillagePanel() || MarketPanel() || MapPanel() || SwapPanel() || WagonPanel() || CalendarPanel() || CardsPanel()
            || MuseumPanel() || ChroniclePanel() || RacePanel() || HomePanel() || NeighborPanel() || IslandPanel() || WellPanel() || KidPanel() || ClassPanel();
    }
}
