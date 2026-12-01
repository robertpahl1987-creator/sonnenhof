using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable] public class ShipBox { public string k; public int n; public bool done; }

/// Großer Ausbau: Schatzkisten, Hofhund/Katze, Angeln, Jahreszeiten, Erntehelfer, Hafen-Schiff,
/// Hofladen mit Besuchern, Tiere mit Namen und Nachwuchs, Mine und Schmiede, Fotomodus,
/// Landwirtschaftsschau, Hofküche mit Gerichten, besondere Gäste, Gewächshaus, Hofgeschichte,
/// Saisonpass, Wetterereignisse.
public partial class Farm
{
    // =====================================================================
    // Laden / Grundgerüst
    // =====================================================================
    void LoadMore()
    {
        if (S.chests == null) S.chests = new List<Deco>();
        if (S.ship == null) S.ship = new List<ShipBox>();
        if (S.stall == null) S.stall = new List<Item>();
        if (S.fishes == null) S.fishes = new List<Item>();
        if (S.petName == null) S.petName = "";
        if (S.pet == null) S.pet = "";
        if (S.buff == null) S.buff = "";
        if (S.passId == null) S.passId = "";
        if (S.wishK == null) S.wishK = "";
        foreach (var a in S.animals) if (a.name == null) a.name = "";
        LoadPlus();
    }

    Transform moreRoot;
    void StartMore()
    {
        LoadMore();
        if (boat != null && boat.GetComponent<Clickable>() == null)
        {
            var c = boat.gameObject.AddComponent<Clickable>(); c.kind = "ship"; c.idx = 0;
            var bc = boat.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.8f, 0); bc.size = new Vector3(2.6f, 2.2f, 1.2f);
        }
        // Hofladen: eigenes Fenster statt Scheune
        var shop = world != null ? world.Find("Hofladen") : null;
        if (shop != null) { var c = shop.GetComponent<Clickable>(); if (c != null) c.kind = "stall"; }
        if (S.ship.Count == 0) NewShip();
        RebuildMore();
        ApplySeason();
        StartPlusWorld();
        StartComfort();
    }

    void RebuildMore()
    {
        if (world == null) return;
        if (moreRoot != null) Destroy(moreRoot.gameObject);
        moreRoot = new GameObject("Mehr").transform; moreRoot.SetParent(world, false);
        // Schatzkisten
        for (int i = 0; i < S.chests.Count; i++)
        {
            var ch = S.chests[i];
            var g = Group("Kiste", moreRoot, "chest", i, new Vector3(0, 0.25f, 0), new Vector3(0.7f, 0.6f, 0.7f));
            g.localPosition = new Vector3(ch.x, 0, ch.z); g.localRotation = Quaternion.Euler(0, ch.r, 0);
            Box(g, -0.25f, 0, -0.17f, 0.25f, 0.24f, 0.17f, "#8a5a30");
            var lid = Prim(PrimitiveType.Cylinder, g, new Vector3(0, 0.24f, 0), new Vector3(0.34f, 0.25f, 0.34f), "#9a6a3a");
            lid.transform.localRotation = Quaternion.Euler(0, 0, 90); lid.transform.localScale = new Vector3(0.34f, 0.25f, 0.34f);
            Box(g, -0.27f, 0.08f, -0.19f, 0.27f, 0.12f, 0.19f, "#d6a630", 0.7f);
            Box(g, -0.04f, 0.12f, 0.17f, 0.04f, 0.22f, 0.2f, "#d6a630", 0.8f);
            var m = Sph(g, 0, 0.75f, 0, 0.08f, 0.08f, 0.08f, "#ffc42e", 0.6f); m.name = "Marke";
        }
        if (S.pet != "") SpawnPet();
        SyncGuest(true);
    }

    // =====================================================================
    // 1) Schatzkisten beim Roden
    // =====================================================================
    void MaybeChest(Vector3 p)
    {
        if (UnityEngine.Random.value > (DogHas(2) ? 0.32f : 0.22f)) return;
        S.chests.Add(new Deco { k = "chest", x = p.x, z = p.z, r = UnityEngine.Random.Range(0f, 360f) });
        Save(); RebuildMore();
    }
    void OpenChest(int i)
    {
        if (i < 0 || i >= S.chests.Count) return;
        S.chests.RemoveAt(i);
        int roll = rng.Next(100); string msg;
        if (roll < 40) { int c = 40 + rng.Next(120); S.coins += c; msg = c + " Münzen"; }
        else if (roll < 65) { var pool = Unlocked(); string k = pool[rng.Next(pool.Count)]; int n = 2 + rng.Next(4); if (Add(k, n)) msg = n + "× " + NAME[k]; else { S.coins += VAL[k] * n; msg = VAL[k] * n + " Münzen"; } }
        else if (roll < 85) { int tk = 2 + rng.Next(3); S.tokens += tk; msg = tk + " Marken"; }
        else if (roll < 95) { GainXP(25); msg = "25 EP"; }
        else { if (Add("gem", 1)) msg = "ein Edelstein!"; else { S.coins += 150; msg = "150 Münzen"; } }
        Track("chests", 1);
        if (UnityEngine.Random.value < 0.25f) GiveCard();
        Toast("Schatzkiste: " + msg);
        ShowReward(msg, msg.Contains("Münzen") ? tCoin : SideIcon("daily"));
        RebuildMore(); Commit();
    }

    // =====================================================================
    // 2) Hofhund oder Katze
    // =====================================================================
    Transform petT; Transform[] petLegs; Transform petTail, petHead;
    Vector3 petGoal; float petWait; bool petHappyAnim; float petHappyT;
    bool PetFindReady() { return S.pet != "" && Now() >= S.petFind; }
    void SpawnPet()
    {
        if (petT != null) Destroy(petT.gameObject);
        bool dog = S.pet == "dog";
        petT = Group("Haustier", moreRoot, "pet", 0, new Vector3(0, 0.25f, 0), new Vector3(0.7f, 0.6f, 0.7f));
        petT.localPosition = new Vector3(9.5f, 0, 9.5f);
        string fur = dog ? "#a8743e" : "#e08a3a", dark = dog ? "#6b4424" : "#ffffff";
        float s = dog ? 1f : 0.8f;
        var body = new GameObject("Koerper").transform; body.SetParent(petT, false);
        Sph(body, 0, 0.27f * s, 0, 0.2f * s, 0.12f * s, 0.11f * s, fur);
        Sph(body, -0.02f, 0.3f * s, 0, 0.14f * s, 0.06f * s, 0.1f * s, dark);
        petHead = new GameObject("Kopf").transform; petHead.SetParent(petT, false); petHead.localPosition = new Vector3(0.22f * s, 0.38f * s, 0);
        Sph(petHead, 0, 0, 0, 0.1f * s, 0.09f * s, 0.09f * s, fur);
        Sph(petHead, 0.09f * s, -0.02f * s, 0, dog ? 0.06f * s : 0.035f * s, 0.045f * s, 0.05f * s, dog ? "#c99a62" : "#ffffff");
        Sph(petHead, (dog ? 0.15f : 0.12f) * s, 0, 0, 0.018f, 0.015f, 0.018f, "#1a1a1a");
        Sph(petHead, 0.06f * s, 0.035f * s, 0.045f * s, 0.016f, 0.016f, 0.016f, "#1a1a1a");
        Sph(petHead, 0.06f * s, 0.035f * s, -0.045f * s, 0.016f, 0.016f, 0.016f, "#1a1a1a");
        for (int e = -1; e <= 1; e += 2)
        {
            var ear = Sph(petHead, -0.01f, (dog ? 0.04f : 0.09f) * s, e * 0.065f * s, 0.03f * s, (dog ? 0.07f : 0.05f) * s, 0.025f * s, dog ? "#6b4424" : fur).transform;
            ear.localRotation = Quaternion.Euler(dog ? e * 40f : e * -10f, 0, dog ? 30f : 0f);
        }
        petLegs = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            var j = new GameObject("Bein").transform; j.SetParent(petT, false);
            j.localPosition = new Vector3((i < 2 ? 0.12f : -0.12f) * s, 0.2f * s, (i % 2 == 0 ? 0.06f : -0.06f) * s);
            Cyl(j, 0, 0, -0.2f * s, 0, 0.025f * s, fur);
            Sph(j, 0.01f, -0.19f * s, 0, 0.03f * s, 0.02f * s, 0.028f * s, dark);
            petLegs[i] = j;
        }
        petTail = new GameObject("Schwanz").transform; petTail.SetParent(petT, false); petTail.localPosition = new Vector3(-0.2f * s, 0.32f * s, 0);
        Cyl(petTail, 0, 0, 0, (dog ? 0.16f : 0.26f) * s, 0.02f * s, fur);
        petTail.localRotation = Quaternion.Euler(0, 0, dog ? 40f : 20f);
        var mk = Sph(petT, 0, 0.75f, 0, 0.06f, 0.06f, 0.06f, "#ffc42e", 0.6f); mk.name = "Marke";
        petGoal = petT.localPosition; petWait = Time.time + 1f;
    }
    void UpdatePet()
    {
        if (petT == null) return;
        var p = petT.localPosition;
        var d = petGoal - p; d.y = 0;
        float speed = S.pet == "dog" ? 1.4f : 0.9f;
        bool walking = d.magnitude > 0.05f && Time.time > petWait;
        if (walking)
        {
            petT.localPosition = p + d.normalized * Mathf.Min(d.magnitude, speed * Time.deltaTime);
            petT.localRotation = Quaternion.Slerp(petT.localRotation, Quaternion.LookRotation(d.normalized) * Quaternion.Euler(0, -90, 0), 1f - Mathf.Exp(-8f * Time.deltaTime));
        }
        else if (Time.time > petWait)
        {
            // neues Ziel: in der Nähe des Spielers bzw. auf dem Hof
            Vector3 c = new Vector3(Mathf.Clamp(target.x, 7f, 17f), 0, Mathf.Clamp(target.z, 7f, 17f));
            for (int i = 0; i < 6; i++)
            {
                var g = c + new Vector3(UnityEngine.Random.Range(-3f, 3f), 0, UnityEngine.Random.Range(-3f, 3f));
                if (!Blocked(g.x, g.z)) { petGoal = g; break; }
            }
            petWait = Time.time + UnityEngine.Random.Range(1.5f, 5f);
        }
        float ph = Time.time * (walking ? 12f : 0f);
        for (int i = 0; i < 4; i++) if (petLegs[i] != null) petLegs[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(ph + (i == 0 || i == 3 ? 0 : Mathf.PI)) * 28f);
        float wag = (petHappyAnim && Time.time < petHappyT) ? 22f : 5f;
        if (petTail != null) petTail.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * wag) * 35f, 0, S.pet == "dog" ? 40f : 20f);
        if (petHead != null) petHead.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 0.7f) * 15f, 0);
        var mk = petT.Find("Marke"); if (mk != null) { mk.gameObject.SetActive(PetFindReady()); mk.localPosition = new Vector3(0, 0.75f + Mathf.Sin(Time.time * 3f) * 0.05f, 0); }
    }
    bool PetPanel()
    {
        if (panel != "pet") return false;
        bool dog = S.pet == "dog";
        GUILayout.Label((S.petName != "" ? S.petName : dog ? "Dein Hofhund" : "Deine Hofkatze"), sBig);
        GUILayout.Label("Name:", sLbl);
        S.petName = GUILayout.TextField(S.petName, 14, GUILayout.Height(40));
        long t = Now();
        if (t - S.petPet > 3600000L) { if (GUILayout.Button("Streicheln (+5 EP)", sBtn, GUILayout.Height(44))) { S.petPet = t; GainXP(5); petHappyAnim = true; petHappyT = Time.time + 4f; Toast((S.petName != "" ? S.petName : dog ? "Der Hund" : "Die Katze") + " ist glücklich!"); Commit(); } }
        else GUILayout.Label("Gerade gestreichelt – wieder in " + Fmt(S.petPet + 3600000L - t), sLbl);
        if (PetFindReady())
        {
            if (GUILayout.Button(dog ? "Was hat er ausgebuddelt?" : "Was hat sie gefunden?", sBtn, GUILayout.Height(44)))
            {
                S.petFind = t + (DogHas(2) ? 10 : 20) * 60000L;
                int r = rng.Next(10);
                if (r < 4) { int c = 20 + rng.Next(60); S.coins += c; Toast("Fundstück: " + c + " Münzen"); }
                else if (r < 8) { var pool = Unlocked(); string k = pool[rng.Next(pool.Count)]; if (Add(k, 2)) Toast("Fundstück: 2× " + NAME[k]); }
                else { S.tokens += 1; Toast("Fundstück: 1 Marke"); }
                Commit();
            }
        }
        else GUILayout.Label("Nächstes Fundstück in " + Fmt(S.petFind - t), sLbl);
        DogTraining();
        FollowButtons();
        if (GUILayout.Button("Speichern", sBtnSec, GUILayout.Height(38))) { Save(); panel = ""; }
        return true;
    }

    // =====================================================================
    // 3) Angeln am Teich
    // =====================================================================
    class FishDef { public string id, name; public int min, max, chance; }
    static readonly FishDef[] FISH = {
        new FishDef{ id="barsch", name="Barsch", min=15, max=40, chance=30 },
        new FishDef{ id="karpfen", name="Karpfen", min=30, max=80, chance=25 },
        new FishDef{ id="forelle", name="Forelle", min=25, max=60, chance=20 },
        new FishDef{ id="hecht", name="Hecht", min=50, max=120, chance=12 },
        new FishDef{ id="aal", name="Aal", min=40, max=90, chance=9 },
        new FishDef{ id="goldfisch", name="Goldfisch", min=8, max=20, chance=3 },
        new FishDef{ id="wels", name="Riesenwels", min=100, max=200, chance=1 },
    };
    int fishState; float fishT, fishBiteEnd; string fishMsg = "";
    bool FishingPanel()
    {
        if (panel != "fishing") return false;
        GUILayout.Label("Angeln", sBig);
        if (ProdOf("pond") == null) { GUILayout.Label("Dafür brauchst du den Angelteich.", sLbl); return true; }
        GUILayout.Label("<size=13>Wirf die Angel aus. Wenn der Schwimmer untertaucht und <b>JETZT!</b> erscheint, schnell ziehen. Köder: 1 Weizen.</size>", sLbl);
        GUILayout.Space(6);
        float now = Time.time;
        if (fishState == 1 && now >= fishT) { fishState = 2; fishBiteEnd = now + 0.85f; }
        if (fishState == 2 && now > fishBiteEnd) { fishState = 3; fishMsg = "Zu langsam – der Fisch ist weg."; }
        string big = fishState == 0 ? "Bereit" : fishState == 1 ? "Warte auf einen Biss" + new string('.', 1 + (int)(now * 2) % 3) : fishState == 2 ? "<color=#d6302a>JETZT!</color>" : fishMsg;
        GUILayout.Label("<size=22><b>" + big + "</b></size>", sNumCenter, GUILayout.Height(70));
        if (fishState == 0 || fishState == 3)
        {
            if (GUILayout.Button("Angel auswerfen", sBtn, GUILayout.Height(50)))
            {
                if (Has("wheat") < 1) Toast("Du brauchst 1 Weizen als Köder.");
                else { Take("wheat", 1); fishState = 1; fishT = now + UnityEngine.Random.Range(1.5f, 4.5f); Save(); }
            }
        }
        else if (GUILayout.Button("Ziehen!", sBtn, GUILayout.Height(64)))
        {
            if (fishState == 2) CatchFish(); else { fishState = 3; fishMsg = "Zu früh gezogen – der Fisch hat sich erschreckt."; }
        }
        GUILayout.Space(8);
        GUILayout.Label("<b>Dein Fang-Album</b>", sLbl);
        foreach (var f in FISH)
        {
            var it = S.fishes.Find(x => x.k == f.id);
            GUILayout.Label(it != null ? "✓ " + f.name + " · größter: " + it.n + " cm" : "· ???", sLbl);
        }
        return true;
    }
    void CatchFish()
    {
        int roll = rng.Next(100), acc = 0; FishDef f = FISH[0];
        foreach (var x in FISH) { acc += x.chance; if (roll < acc) { f = x; break; } }
        int cm = f.min + rng.Next(f.max - f.min + 1);
        var it = S.fishes.Find(x => x.k == f.id);
        bool rec = it == null || cm > it.n;
        if (it == null) { it = new Item { k = f.id, n = cm }; S.fishes.Add(it); } else if (cm > it.n) it.n = cm;
        int coins = cm / 4 + (f.chance <= 3 ? 80 : 0);
        S.coins += coins; Add("fish", 1); GainXP(2 + cm / 30);
        fishState = 3; fishMsg = f.name + " · " + cm + " cm" + (rec ? " · Rekord!" : "") + "  +" + coins + " Münzen";
        Commit();
    }

    // =====================================================================
    // 4) Jahreszeiten im Bild
    // =====================================================================
    int Season() { int m = DateTime.Now.Month; return m == 12 || m <= 2 ? 0 : m <= 5 ? 1 : m <= 8 ? 2 : 3; }   // 0 Winter, 1 Frühling, 2 Sommer, 3 Herbst
    static readonly string[] SEASON_NAME = { "Winter", "Frühling", "Sommer", "Herbst" };
    readonly Dictionary<Material, Color> matOrig = new Dictionary<Material, Color>();
    static readonly string[] LEAF = { "#4f9e35", "#5aaa3c", "#468f30" };
    static readonly string[] PINE = { "#2f7a2a", "#3a8a30", "#4a9a38" };
    static readonly string[] GROUND = { "#4a8a30", "#8fd15a" };
    int seasonApplied = -1, seasonMats;
    void ApplySeason()
    {
        int s = Season();
        if (s == seasonApplied && mats.Count == seasonMats) return;
        seasonApplied = s; seasonMats = mats.Count;
        Color[] autumn = { C("#d9822b"), C("#c8452a"), C("#e3b23c") };
        foreach (var kv in mats)
        {
            string hex = kv.Key.Split('|')[0]; var m = kv.Value; if (m == null) continue;
            if (!matOrig.ContainsKey(m)) matOrig[m] = m.color;
            Color o = matOrig[m], c = o;
            int li = Array.IndexOf(LEAF, hex), pi = Array.IndexOf(PINE, hex), gi = Array.IndexOf(GROUND, hex);
            if (s == 0)
            {
                if (li >= 0) c = Color.Lerp(o, new Color(0.93f, 0.95f, 1f), 0.6f);
                else if (pi >= 0) c = Color.Lerp(o, new Color(0.95f, 0.97f, 1f), 0.35f);
                else if (gi >= 0) c = Color.Lerp(o, new Color(0.95f, 0.97f, 1f), 0.78f);
            }
            else if (s == 3)
            {
                if (li >= 0) c = Color.Lerp(o, autumn[li], 0.75f);
                else if (gi >= 0) c = Color.Lerp(o, C("#a8a040"), 0.25f);
            }
            else if (s == 1)
            {
                if (li >= 0 || gi >= 0) c = Color.Lerp(o, C("#9be070"), 0.2f);
            }
            m.color = c;
        }
    }
    Transform snowRoot; readonly List<Transform> flakes = new List<Transform>();
    Transform blossomRoot;
    void UpdateSeasonFx()
    {
        int s = Season();
        if (s == 0 && quality > 0)
        {
            if (snowRoot == null)
            {
                snowRoot = new GameObject("Schnee").transform;
                for (int i = 0; i < 180; i++)
                {
                    var f = Sph(snowRoot, 0, 0, 0, 0.035f, 0.035f, 0.035f, "#ffffff", 0.3f).transform;
                    f.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    flakes.Add(f);
                }
            }
            snowRoot.position = target;
            float t = Time.time;
            for (int i = 0; i < flakes.Count; i++)
            {
                float fx = Hash(i, 21) * 22f - 11f, fz = Hash(21, i) * 22f - 11f, sp = 0.8f + Hash(i, 22) * 0.6f;
                float y = 9f - ((t * sp + Hash(i, 23) * 9f) % 9f);
                flakes[i].localPosition = new Vector3(fx + Mathf.Sin(t * 0.8f + i) * 0.4f, y, fz + Mathf.Cos(t * 0.6f + i) * 0.4f);
            }
        }
        else if (snowRoot != null) { Destroy(snowRoot.gameObject); snowRoot = null; flakes.Clear(); }
        if (s == 1 && blossomRoot == null && world != null)
        {
            // Frühling: Blüten auf den Bäumen am Hof und bunte Wiesenblumen
            blossomRoot = new GameObject("Blueten").transform; blossomRoot.SetParent(world, false);
            string[] bc = { "#ffd1dc", "#ffffff", "#ffb3c6" };
            foreach (var tp in new[] { new Vector2(16.5f, 17.5f), new Vector2(9.5f, 17.5f) })
                for (int k = 0; k < 26; k++) { float a = k * 2.4f, r = 0.2f + Hash(k, 5) * 0.45f; Sph(blossomRoot, tp.x + Mathf.Cos(a) * r, 0.85f + Hash(5, k) * 0.5f, tp.y + Mathf.Sin(a) * r, 0.05f, 0.05f, 0.05f, bc[k % 3], 0.2f); }
            for (int k = 0; k < 40; k++)
            {
                float x = 6.5f + Hash(k, 31) * 11f, z = 6.5f + Hash(31, k) * 11f;
                if (Blocked(x, z)) continue;
                Sph(blossomRoot, x, 0.06f, z, 0.04f, 0.03f, 0.04f, new[] { "#f5d33b", "#ffffff", "#e64b5c", "#8a5fd1" }[k % 4], 0.2f);
            }
        }
        else if (s != 1 && blossomRoot != null) { Destroy(blossomRoot.gameObject); blossomRoot = null; }
    }

    // =====================================================================
    // 5) Erntehelfer
    // =====================================================================
    Transform helperT; Vector3 helperGoal; float helperNext;
    bool HelperActive() { return S.helperUntil > Now(); }
    void TickHelper()
    {
        if (!HelperActive()) { if (helperT != null) { Destroy(helperT.gameObject); helperT = null; Toast("Erntehelfer Paul hat Feierabend."); } return; }
        if (helperT == null && world != null)
        {
            helperT = new GameObject("Erntehelfer").transform; helperT.SetParent(world, false);
            helperT.localPosition = new Vector3(11.5f, 0, 12.5f);
            var look = new HumanLook { skin = C("#e9c09a"), hair = C("#6b4424"), shirt = C("#d8c07a"), pants = C("#3e5a8a"), shoes = C("#3a2a1e"), eyes = Creatures.EyeColors[1], hat = "fedora", hatColor = C("#e8d28a"), boots = true, height = 1.8f };
            HumanFigure.Create(helperT, look, 0.95f);
            helperGoal = helperT.localPosition;
        }
        if (Time.time < helperNext) return;
        helperNext = Time.time + 3.5f;
        long t = Now();
        foreach (var f in S.fields)
        {
            if (f.c != "" && t >= f.e)
            {
                string crop = f.c;
                if (!Add(crop, FieldYield())) { S.helperUntil = 0; Toast("Scheune voll – Paul kann nichts mehr ernten."); return; }
                GainXP(1);
                int price = crop == "wheat" ? 1 : crop == "corn" ? 2 : 4;
                if (Has(crop) > 2) { Take(crop, 1); f.s = t; f.e = t + GROW[crop] * 1000L; }
                else if (S.coins >= price) { S.coins -= price; f.s = t; f.e = t + GROW[crop] * 1000L; }
                else f.c = "";
                helperGoal = new Vector3(f.x + 0.5f, 0, f.y - 0.2f);
                Commit();
                return;
            }
        }
    }
    void UpdateHelper()
    {
        if (helperT == null) return;
        var p = helperT.localPosition; var d = helperGoal - p; d.y = 0;
        if (d.magnitude > 0.05f)
        {
            helperT.localPosition = p + d.normalized * Mathf.Min(d.magnitude, 1.6f * Time.deltaTime);
            helperT.localRotation = Quaternion.Slerp(helperT.localRotation, Quaternion.LookRotation(d.normalized), 1f - Mathf.Exp(-8f * Time.deltaTime));
        }
    }

    // =====================================================================
    // 6) Hafen mit Schiff
    // =====================================================================
    void NewShip()
    {
        S.ship.Clear();
        var pool = Unlocked(); int boxes = S.lv >= 8 ? 6 : 4, tot = 0;
        for (int i = 0; i < boxes; i++)
        {
            string k = pool[rng.Next(pool.Count)];
            int n = VAL[k] <= 6 ? 4 + rng.Next(5) : VAL[k] <= 20 ? 2 + rng.Next(3) : 1 + rng.Next(2);
            S.ship.Add(new ShipBox { k = k, n = n }); tot += VAL[k] * n;
        }
        S.shipReward = Mathf.RoundToInt(tot * 1.8f) + 50;
    }
    bool ShipHere() { return Now() >= S.shipBack; }
    bool ShipPanel()
    {
        if (panel != "ship") return false;
        GUILayout.Label("Hafen · Frachtschiff", sBig);
        if (S.lv < 4) { GUILayout.Label("Das Frachtschiff legt ab Level 4 an.", sLbl); return true; }
        if (!ShipHere()) { GUILayout.Label("Das Schiff ist unterwegs und kommt in " + Fmt(S.shipBack - Now()) + " zurück.", sLbl); return true; }
        GUILayout.Label("<size=13>Belade alle Kisten. Danach legt das Schiff ab und bringt dir eine große Belohnung.</size>", sLbl);
        int done = 0;
        for (int i = 0; i < S.ship.Count; i++)
        {
            var b = S.ship[i];
            if (b.done) { GUILayout.Label("✓ Kiste " + (i + 1) + ": " + b.n + "× " + NAME[b.k], sLbl); done++; continue; }
            if (Row("Kiste " + (i + 1) + ": " + b.n + "× " + NAME[b.k] + " (" + Has(b.k) + ")", "Beladen", Has(b.k) >= b.n, 110))
            { Take(b.k, b.n); b.done = true; GainXP(3); Commit(); }
        }
        GUILayout.Space(6);
        GUILayout.Label("Belohnung: <b>" + S.shipReward + " Münzen</b>, 3 Marken und " + (20 + S.ship.Count * 5) + " EP", sLbl);
        if (done == S.ship.Count)
        {
            if (GUILayout.Button("Ablegen!", sBtn, GUILayout.Height(48)))
            {
                S.coins += S.shipReward; S.tokens += 3; GainXP(20 + S.ship.Count * 5); PassPoints(4); Track("ships", 1);
                S.shipBack = Now() + 2 * 3600000L; NewShip();
                Toast("Das Schiff legt ab – bis in zwei Stunden!"); Commit();
            }
        }
        if (GUILayout.Button("<size=12>Andere Ladung anfordern (alle Kisten neu, 20 Münzen)</size>", sBtnSec, GUILayout.Height(34)) && S.coins >= 20 && done == 0)
        { S.coins -= 20; NewShip(); Commit(); }
        return true;
    }

    // =====================================================================
    // 7) Hofladen mit Besuchern
    // =====================================================================
    int stallPick, stallQ = 3; float nextCustomer;
    class Customer { public Transform t; public Vector3[] path; public int leg; public float wait; public bool bought; }
    readonly List<Customer> customers = new List<Customer>();
    int StallPrice(string k) { return Mathf.Max(1, Mathf.RoundToInt(VAL[k] * 1.25f)); }
    int StallCount() { int n = 0; foreach (var i in S.stall) n += i.n; return n; }
    bool StallPanel()
    {
        if (panel != "stall") return false;
        GUILayout.Label("Hofladen", sBig);
        GUILayout.Label("<size=13>Lege Waren aus. Besucher aus der Stadt kommen vorbei und kaufen sie – für 25 % mehr als beim Verkauf aus der Scheune.</size>", sLbl);
        GUILayout.Label("<b>Im Regal</b> (" + StallCount() + " von 12)", sLbl);
        if (S.stall.Count == 0) GUILayout.Label("Noch leer.", sLbl);
        foreach (var it in S.stall.ToArray())
            if (Row(it.n + "× " + NAME[it.k] + " · je " + StallPrice(it.k) + " Münzen", "Zurück", true, 100))
            { if (Add(it.k, it.n)) { S.stall.Remove(it); Commit(); } }
        GUILayout.Space(6);
        var mine = new List<string>(); foreach (var it in S.inv) if (it.n > 0) mine.Add(it.k);
        if (mine.Count > 0)
        {
            stallPick = Mathf.Clamp(stallPick, 0, mine.Count - 1); string k = mine[stallPick];
            stallQ = Mathf.Clamp(stallQ, 1, Mathf.Max(1, Mathf.Min(Has(k), 12 - StallCount())));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(stallQ + "× " + NAME[k], sBtnSec, GUILayout.Height(40))) stallPick = (stallPick + 1) % mine.Count;
            if (GUILayout.Button("−", sBtnSec, GUILayout.Height(40), GUILayout.Width(44))) stallQ--;
            if (GUILayout.Button("+", sBtnSec, GUILayout.Height(40), GUILayout.Width(44))) stallQ++;
            GUILayout.EndHorizontal();
            GUI.enabled = StallCount() < 12 && Has(k) >= stallQ;
            if (GUILayout.Button("Auslegen", sBtn, GUILayout.Height(44)))
            {
                Take(k, stallQ); var e = S.stall.Find(x => x.k == k); if (e == null) { e = new Item { k = k }; S.stall.Add(e); }
                e.n += stallQ; Commit();
            }
            GUI.enabled = true;
        }
        GUILayout.Label("<size=12>Bisher verkauft: " + Stat("stall") + " Waren</size>", sLbl);
        return true;
    }
    void TickStall()
    {
        if (world == null || S.lv < 2) return;
        if (Time.time < nextCustomer) return;
        nextCustomer = Time.time + UnityEngine.Random.Range(20f, 45f) / (1f + 0.15f * (Stars() - 1));
        if (S.stall.Count == 0 || customers.Count >= 3) return;
        var root = new GameObject("Kunde").transform; root.SetParent(world, false);
        root.localPosition = new Vector3(23.6f, 0, 12.4f);
        HumanFigure.Create(root, HumanLook.Random(), 0.95f);
        var c = new Customer { t = root, path = new[] { new Vector3(19f, 0, 11f), new Vector3(15.1f, 0, 10.25f), new Vector3(19f, 0, 11f), new Vector3(23.6f, 0, 12.4f) } };
        customers.Add(c);
    }
    void UpdateCustomers()
    {
        for (int i = customers.Count - 1; i >= 0; i--)
        {
            var c = customers[i];
            if (c.t == null) { customers.RemoveAt(i); continue; }
            if (Time.time < c.wait) continue;
            var goal = c.path[c.leg]; var p = c.t.localPosition; var d = goal - p; d.y = 0;
            if (d.magnitude < 0.05f)
            {
                if (c.leg == 1 && !c.bought)
                {
                    c.bought = true; c.wait = Time.time + 2.5f;
                    if (S.stall.Count > 0)
                    {
                        var it = S.stall[rng.Next(S.stall.Count)];
                        int pr = StallPrice(it.k); it.n--; if (it.n <= 0) S.stall.Remove(it);
                        S.coins += pr; Track("stall", 1); Toast("Ein Besucher kauft 1× " + NAME[it.k] + " (+" + pr + ")"); Commit();
                    }
                    c.t.localRotation = Quaternion.LookRotation(new Vector3(0, 0, -1));
                }
                c.leg++;
                if (c.leg >= c.path.Length) { Destroy(c.t.gameObject); customers.RemoveAt(i); }
                continue;
            }
            c.t.localPosition = p + d.normalized * Mathf.Min(d.magnitude, 1.3f * Time.deltaTime);
            c.t.localRotation = Quaternion.Slerp(c.t.localRotation, Quaternion.LookRotation(d.normalized), 1f - Mathf.Exp(-8f * Time.deltaTime));
        }
    }

    // =====================================================================
    // 8) Tiere mit Namen, Streicheln und Nachwuchs
    // =====================================================================
    bool Happy(Animal a) { return Now() - a.pet < HappyMs(a); }
    int AnimalYield(Animal a) { return (Happy(a) ? 2 : 1) + (a.k == "chicken" && Happy(a) && DogHas(0) ? 1 : 0); }
    bool AnimalsPanel()
    {
        if (panel != "animals") return false;
        GUILayout.Label("Meine Tiere", sBig);
        GUILayout.Label("<size=13>Gestreichelte Tiere sind zwei Stunden lang glücklich und geben doppelt so viel. Zwei glückliche Tiere einer Art bekommen Nachwuchs.</size>", sLbl);
        long t = Now();
        VetSection();
        HerbTea();
        string[] defNames = { "Berta", "Rosi", "Lotte", "Frieda", "Elsa", "Mia", "Hanni", "Paula", "Greta", "Lilo", "Susi", "Bella" };
        for (int i = 0; i < S.animals.Count; i++)
        {
            var a = S.animals[i];
            if (a.name == "") a.name = defNames[i % defNames.Length];
            GUILayout.BeginHorizontal();
            GUILayout.Label((a.k == "chicken" ? "Huhn" : "Kuh") + (Happy(a) ? " ♥" : "") + "<size=10>" + AnimalTag(a) + "</size>", sLbl, GUILayout.Width(110));
            a.name = GUILayout.TextField(a.name, 12, GUILayout.Height(36));
            GUI.enabled = !Happy(a);
            if (GUILayout.Button(Happy(a) ? "glücklich" : "Streicheln", sBtnSec, GUILayout.Height(36), GUILayout.Width(110))) { a.pet = t; GainXP(1); Save(); }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }
        GUILayout.Space(8);
        foreach (var k in new[] { "chicken", "cow" })
        {
            if (k == "cow" && !S.pasture) continue;
            int happy = 0; foreach (var a in S.animals) if (a.k == k && Happy(a)) happy++;
            string feed = k == "chicken" ? "cfeed" : "kfeed"; int need = k == "chicken" ? 2 : 3;
            bool ok = happy >= 2 && Count(k) < MaxAnimals(k) && Has(feed) >= need;
            if (Row("Nachwuchs: " + (k == "chicken" ? "Küken" : "Kälbchen") + " · " + need + "× " + NAME[feed] + " · " + Count(k) + "/" + MaxAnimals(k), "Ja!", ok, 90))
            {
                Take(feed, need); S.animals.Add(new Animal { k = k, name = k == "chicken" ? "Küken" : "Kälbchen", pet = t, born = t }); GainXP(5); Track("babies", 1);
                Toast(k == "chicken" ? "Ein Küken ist geschlüpft!" : "Ein Kälbchen ist da!"); Commit();
            }
        }
        FollowButtons();
        if (GUILayout.Button("Speichern", sBtn, GUILayout.Height(40))) { Save(); Toast("Gespeichert."); }
        return true;
    }

    // =====================================================================
    // 9/13/15) Mine, Schmiede, Gewächshaus, Hofküche – Gebäude-Modelle
    // =====================================================================
    void BuildMore(Transform g, BDef d, float x, float z)
    {
        switch (d.id)
        {
            case "mine":
                // Felsenhügel mit Stolleneingang, Holzrahmen, Schienen und Lore
                Sph(g, x - 0.6f, 0.7f, z, 1.6f, 1.2f, 1.5f, "#8d867c");
                Sph(g, x - 0.2f, 0.4f, z - 0.9f, 0.9f, 0.6f, 0.8f, "#a09889");
                Sph(g, x - 0.3f, 0.45f, z + 0.95f, 0.8f, 0.55f, 0.7f, "#7d776e");
                Box(g, x + 0.55f, 0, z - 0.42f, x + 0.95f, 0.95f, z + 0.42f, "#1e1a16");
                Box(g, x + 0.9f, 0, z - 0.5f, x + 1.0f, 1.05f, z - 0.42f, "#7a5230"); Box(g, x + 0.9f, 0, z + 0.42f, x + 1.0f, 1.05f, z + 0.5f, "#7a5230");
                Box(g, x + 0.88f, 0.95f, z - 0.55f, x + 1.02f, 1.08f, z + 0.55f, "#7a5230");
                for (int r = -1; r <= 1; r += 2) Box(g, x + 0.95f, 0.01f, z + r * 0.18f - 0.02f, x + 2.2f, 0.04f, z + r * 0.18f + 0.02f, "#6b6b70", 0.6f);
                for (int s = 0; s < 5; s++) Box(g, x + 1.0f + s * 0.25f, 0, z - 0.26f, x + 1.08f + s * 0.25f, 0.02f, z + 0.26f, "#6e4a2a");
                Box(g, x + 1.6f, 0.08f, z - 0.24f, x + 2.0f, 0.38f, z + 0.24f, "#5a5a60", 0.4f);
                for (int k = 0; k < 4; k++) Sph(g, x + 1.68f + (k % 2) * 0.22f, 0.4f, z - 0.1f + (k / 2) * 0.2f, 0.09f, 0.07f, 0.09f, k == 3 ? "#5fb4e0" : "#3a3634", k == 3 ? 0.9f : 0.2f);
                Cyl(g, x + 1.1f, z + 0.6f, 0, 1.2f, 0.03f, "#2a2a30"); Box(g, x + 1.03f, 1.1f, z + 0.53f, x + 1.17f, 1.28f, z + 0.67f, "#ffd27a", 0.6f);
                break;
            case "smith":
                House(g, x - 1f, z - 1f, 0.15f, 1.85f, 0.25f, 1.75f, 0.9f, 0.6f, d.wall, d.roof, true);
                Box(g, x + 0.9f, 0, z + 0.75f, x + 1.2f, 0.25f, z + 1.05f, "#3a3a40", 0.5f);
                Box(g, x + 0.82f, 0.25f, z + 0.82f, x + 1.28f, 0.36f, z + 0.98f, "#4a4a52", 0.7f);
                Cyl(g, x + 1.3f, z + 0.2f, 0, 0.35f, 0.18f, "#8a5a30"); Sph(g, x + 1.3f, 0.38f, z + 0.2f, 0.13f, 0.03f, 0.13f, "#ff7a2a", 0.8f);
                break;
            case "green":
                // Gewächshaus: weißer Rahmen, hellblaue Glasscheiben, bunte Pflanzen
                Box(g, x - 1.1f, 0, z - 0.8f, x + 1.1f, 0.12f, z + 0.8f, "#a8a29a");
                for (int s = -1; s <= 1; s += 2) Box(g, x - 1.05f, 0.12f, z + s * 0.78f - 0.02f, x + 1.05f, 0.95f, z + s * 0.78f + 0.02f, "#cfe9f2", 0.95f);
                for (int s = -1; s <= 1; s += 2) Box(g, x + s * 1.05f - 0.02f, 0.12f, z - 0.78f, x + s * 1.05f + 0.02f, 0.95f, z + 0.78f, "#cfe9f2", 0.95f);
                for (int s = -1; s <= 1; s += 2) { var rf = Box(g, x - 1.08f, 1.05f, z + s * 0.42f - 0.45f, x + 1.08f, 1.09f, z + s * 0.42f + 0.45f, "#cfe9f2", 0.95f); rf.transform.localRotation = Quaternion.Euler(s * 28f, 0, 0); }
                for (int k = 0; k < 6; k++) { float fx = x - 1.05f + k * 0.42f; Box(g, fx - 0.025f, 0.12f, z - 0.81f, fx + 0.025f, 1.0f, z + 0.81f, "#ffffff"); }
                for (int k = 0; k < 8; k++)
                {
                    float px = x - 0.8f + (k % 4) * 0.53f, pz = z - 0.35f + (k / 4) * 0.7f;
                    Sph(g, px, 0.3f, pz, 0.18f, 0.15f, 0.16f, "#3f8f25");
                    Sph(g, px + 0.08f, 0.34f, pz + 0.05f, 0.05f, 0.05f, 0.05f, k % 3 == 0 ? "#d6302a" : k % 3 == 1 ? "#ff8a3d" : "#e64b5c", 0.4f);
                }
                break;
            case "kitchen":
                House(g, x - 1f, z - 1f, 0.15f, 1.85f, 0.25f, 1.75f, 0.9f, 0.65f, d.wall, d.roof, true);
                Box(g, x + 0.75f, 0, z + 0.85f, x + 1.3f, 0.45f, z + 1.2f, "#b8885a");
                Cyl(g, x + 0.9f, z + 1.02f, 0.45f, 0.58f, 0.09f, "#3a3a40", 0.6f); Cyl(g, x + 1.15f, z + 1.02f, 0.45f, 0.55f, 0.08f, "#c8402f", 0.5f);
                break;
        }
    }

    // Küche: Gerichte servieren = Schub für 30 Minuten
    bool BuffOn(string b) { return S.buff == b && Now() < S.buffUntil; }
    void ProdMore(Prod p, BDef d)
    {
        ProdPlus(p, d);
        if (d.id == "pond")
        {
            GUILayout.Space(6);
            if (GUILayout.Button("Selbst angeln (Spiel)", sBtn, GUILayout.Height(44))) { panel = "fishing"; fishState = 0; scroll = Vector2.zero; }
        }
        if (d.id == "kitchen")
        {
            GUILayout.Space(6);
            GUILayout.Label("<b>Gericht servieren</b> – stärkt deine Helfer 30 Minuten lang", sLbl);
            if (S.buff != "" && Now() < S.buffUntil) GUILayout.Label("Aktiv: " + BuffName(S.buff) + " · noch " + Fmt(S.buffUntil - Now()), sLbl);
            foreach (var k in new[] { "soup", "jam", "stew" })
                if (Row(NAME[k] + " (" + Has(k) + "): " + BuffName(k), "Servieren", Has(k) > 0, 110))
                { Take(k, 1); S.buff = k; S.buffUntil = Now() + 30 * 60000L; Toast(BuffName(k) + " – 30 Minuten!"); Commit(); }
        }
    }
    string BuffName(string k) { return k == "soup" ? "Felder wachsen doppelt so schnell" : k == "jam" ? "Gebäude arbeiten doppelt so schnell" : k == "stew" ? "+50 % Münzen bei Aufträgen" : ""; }
    void TickBuff()
    {
        long t = Now();
        if (S.buff == "" || t >= S.buffUntil) return;
        if (S.buff == "soup") foreach (var f in S.fields) if (f.c != "" && f.e > t) f.e -= 500;
        if (S.buff == "jam")
        {
            foreach (var q in new[] { S.mill, S.bakery, S.dairyQ }) foreach (var j in q) if (j.e > t) { j.e -= 500; j.s -= 500; }
            foreach (var p in S.prods) foreach (var j in p.q) if (j.e > t) { j.e -= 500; j.s -= 500; }
        }
    }

    // =====================================================================
    // 10) Fotomodus
    // =====================================================================
    bool photoMode, photoBusy;
    bool PhotoGUI(float W, float H, float top0)
    {
        if (!photoMode) return false;
        guiRects.Clear();
        if (photoBusy) return true;
        var close = new Rect(W - 58, top0, 50, 44); guiRects.Add(close);
        var shot = new Rect(W / 2 - 40, H - 110, 80, 80); guiRects.Add(shot);
        if (GUI.Button(close, "X", sBtnSec)) photoMode = false;
        if (GUI.Button(shot, GUIContent.none, sRound)) StartCoroutine(TakePhoto());
        GUI.DrawTexture(new Rect(shot.x + 18, shot.y + 18, 44, 44), SideIcon("photo"));
        GUI.Label(new Rect(8, top0 + 4, W - 80, 30), "<b>Fotomodus</b> – Hof ausrichten und auslösen", sCap);
        return true;
    }
    IEnumerator TakePhoto()
    {
        photoBusy = true;
        yield return null;
        yield return new WaitForEndOfFrame();
        var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); tex.Apply();
        byte[] png = tex.EncodeToPNG(); Destroy(tex);
        photoBusy = false;
        string name = "Sonnenhof_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png";
        bool ok = false;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                var resolver = act.Call<AndroidJavaObject>("getContentResolver");
                var values = new AndroidJavaObject("android.content.ContentValues");
                values.Call("put", "_display_name", name);
                values.Call("put", "mime_type", "image/png");
                values.Call("put", "relative_path", "Pictures/Sonnenhof");
                var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media");
                var uri = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
                var item = resolver.Call<AndroidJavaObject>("insert", uri, values);
                if (item != null)
                {
                    var os = resolver.Call<AndroidJavaObject>("openOutputStream", item);
                    os.Call("write", png); os.Call("flush"); os.Call("close");
                    ok = true;
                }
            }
        }
        catch (Exception e) { Debug.LogWarning("Foto: " + e.Message); }
#endif
        if (!ok) { try { System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath, name), png); } catch { } }
        Track("photos", 1);
        Toast(ok ? "Foto in der Galerie gespeichert (Bilder/Sonnenhof)." : "Foto gespeichert.");
    }

    // =====================================================================
    // 11) Landwirtschaftsschau (jeden Monat)
    // =====================================================================
    static readonly string[] SHOW_GOODS = { "cheese", "cake", "pumpkin", "honey", "wool", "fish", "juice", "strawberry", "smoked", "fabric", "jam", "bread" };
    int MonthId() { var n = DateTime.Now; return n.Year * 100 + n.Month; }
    string ShowGood() { return SHOW_GOODS[MonthId() % SHOW_GOODS.Length]; }
    int[] ShowRivals() { var r = new System.Random(MonthId()); return new[] { 60 + r.Next(50), 55 + r.Next(45), 50 + r.Next(40) }; }
    static readonly string[] RIVALS = { "Hof Lindenblick", "Gut Eichenhain", "Biohof Morgentau" };
    bool ShowPanel()
    {
        if (panel != "show") return false;
        string g = ShowGood(); var rv = ShowRivals();
        GUILayout.Label("Landwirtschaftsschau", sBig);
        GUILayout.Label("Diesen Monat gesucht: <b>das beste " + NAME[g] + "</b>. Die Jury bewertet Qualität, Hof-Level und glückliche Tiere.", sLbl);
        for (int i = 0; i < 3; i++) GUILayout.Label("· " + RIVALS[i] + ": " + rv[i] + " Punkte", sLbl);
        if (S.showMonth == MonthId())
        {
            GUILayout.Label("Deine Wertung: <b>" + S.showScore + " Punkte · Platz " + S.showPlace + "</b>. Nächsten Monat gibt es eine neue Schau.", sLbl);
            return true;
        }
        if (Row("Mein bestes " + NAME[g] + " einreichen (" + Has(g) + ")", "Einreichen", Has(g) > 0, 120))
        {
            Take(g, 1);
            int happy = 0; foreach (var a in S.animals) if (Happy(a)) happy++;
            int score = 35 + rng.Next(55) + Mathf.Min(20, S.lv) + Mathf.Min(10, happy * 2);
            int place = 1; foreach (var x in rv) if (x > score) place++;
            S.showMonth = MonthId(); S.showScore = score; S.showPlace = place;
            if (place <= 3)
            {
                int[] coins = { 800, 400, 200 }; S.coins += coins[place - 1]; GainXP(30 - place * 5); Track("trophy", 1);
                Toast("Platz " + place + "! +" + coins[place - 1] + " Münzen und ein Pokal");
                StartPlacing(place == 1 ? "cupgold" : place == 2 ? "cupsilver" : "cupbronze");
            }
            else { S.coins += 50; Toast("Platz " + place + " – nächstes Mal klappt's! +50 Münzen"); }
            Commit();
        }
        return true;
    }

    // =====================================================================
    // 14) Besondere Gäste
    // =====================================================================
    class GuestDef { public string id, name, say, shirt, hat, hatC; }
    static readonly GuestDef[] GUESTS = {
        new GuestDef{ id="forester", name="Förster Fritz", say="Der Wald dankt dir! Hast du etwas Gutes für meine Hütte?", shirt="#3f6b3a", hat="fedora", hatC="#5a4a2a" },
        new GuestDef{ id="post", name="Postbotin Paula", say="Ein Paket für dich! Und ich hätte da einen kleinen Wunsch …", shirt="#f2c230", hat="cap", hatC="#2f4f8a" },
        new GuestDef{ id="mayor", name="Bürgermeister Berger", say="Das Dorffest steht an! Kannst du eine große Lieferung übernehmen?", shirt="#2a2a40", hat="fedora", hatC="#1a1a1a" },
    };
    long GuestBlock() { return DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 10800; }
    int GuestNow() { if (S.lv < 3) return -1; long s = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); if (s % 10800 >= 2700) return -1; return (int)(GuestBlock() % GUESTS.Length); }
    List<Item> GuestWants(int gi)
    {
        var r = new System.Random((int)(GuestBlock() % 1000000)); var pool = Unlocked(); var l = new List<Item>();
        int n = gi == 2 ? 3 : gi == 1 ? 1 : 2;
        for (int i = 0; i < n * 3 && l.Count < n; i++) { string k = pool[r.Next(pool.Count)]; if (l.Exists(x => x.k == k)) continue; int q = (VAL[k] <= 6 ? 4 : VAL[k] <= 20 ? 2 : 1) * (gi == 2 ? 3 : 1); l.Add(new Item { k = k, n = q }); }
        return l;
    }
    Transform guestT; int guestShown = -2;
    void SyncGuest(bool force = false)
    {
        int g = GuestNow(); if (S.guestDone == GuestBlock()) g = -1;
        if (!force && g == guestShown && (g < 0 || guestT != null)) return;
        guestShown = g;
        if (guestT != null) { Destroy(guestT.gameObject); guestT = null; }
        if (g < 0 || moreRoot == null) return;
        var d = GUESTS[g];
        guestT = Group("Gast", moreRoot, "guest", g, new Vector3(0, 0.5f, 0), new Vector3(0.6f, 1.0f, 0.6f));
        guestT.localPosition = new Vector3(12.6f, 0, 9.4f); guestT.localRotation = Quaternion.Euler(0, 200, 0);
        var look = HumanLook.Random(g == 1); look.shirt = C(d.shirt); look.hat = d.hat; look.hatColor = C(d.hatC); look.longSleeves = true;
        if (g == 2) { look.build = 1.15f; look.beard = true; }
        HumanFigure.Create(guestT, look, 0.98f);
        if (g == 1) Box(guestT, 0.15f, 0.45f, -0.12f, 0.33f, 0.62f, 0.1f, "#c8925a");
        var mk = Sph(guestT, 0, 1.3f, 0, 0.1f, 0.1f, 0.1f, "#8a5fd1", 0.6f); mk.name = "Marke";
    }
    bool GuestPanel()
    {
        if (panel != "guest") return false;
        int g = GuestNow();
        if (g < 0 || S.guestDone == GuestBlock()) { GUILayout.Label("Der Gast ist schon weitergezogen.", sLbl); return true; }
        var d = GUESTS[g]; var wants = GuestWants(g);
        GUILayout.Label(d.name, sBig);
        GUILayout.Label("„" + d.say + "“", sLbl);
        int mins = (int)((2700 - DateTimeOffset.UtcNow.ToUnixTimeSeconds() % 10800) / 60);
        GUILayout.Label("<size=12>Bleibt noch " + mins + " Minuten.</size>", sLbl);
        string txt = "Wunsch: "; bool ok = true; int tot = 0;
        foreach (var x in wants) { txt += x.n + "× " + NAME[x.k] + " (" + Has(x.k) + ")  "; if (Has(x.k) < x.n) ok = false; tot += VAL[x.k] * x.n; }
        int coins = Mathf.RoundToInt(tot * (g == 2 ? 3f : 2.2f)), tk = g == 2 ? 5 : 2;
        GUILayout.Label(txt, sLbl);
        GUILayout.Label("Belohnung: <b>" + coins + " Münzen</b>, " + tk + " Marken" + (g == 1 ? " und ein Überraschungspaket" : ""), sLbl);
        if (GUILayout.Button(ok ? "Übergeben" : "Dir fehlt noch etwas", ok ? sBtn : sBtnSec, GUILayout.Height(46)) && ok)
        {
            foreach (var x in wants) Take(x.k, x.n);
            S.coins += coins; S.tokens += tk; GainXP(g == 2 ? 40 : 15); PassPoints(3); Track("guests", 1);
            if (g == 1) { var pool = Unlocked(); string k = pool[rng.Next(pool.Count)]; Add(k, 3); }
            S.guestDone = GuestBlock(); SyncGuest(true); if (UnityEngine.Random.value < 0.4f) GiveCard();
            Toast(d.name + " bedankt sich herzlich!"); panel = ""; Commit();
        }
        return true;
    }

    // =====================================================================
    // 16) Hofgeschichte mit Kapiteln
    // =====================================================================
    class Chap { public string title, text, goal; public Func<bool> done; public int coins; public string deco; }
    Chap[] chaps;
    Chap[] Chapters()
    {
        if (chaps != null) return chaps;
        chaps = new[] {
            new Chap{ title="Omas alter Hof", text="Oma Hilde hat dir ihren alten Hof vermacht. Das Unkraut steht hoch, aber die Erde ist gut. „Fang klein an“, sagt sie.", goal="Ernte 20 Weizen", done=() => Stat("got:wheat") >= 20, coins=100 },
            new Chap{ title="Der Duft von Brot", text="Früher roch es hier jeden Morgen nach frischem Brot. Opa Kurt erinnert sich noch an das alte Rezept.", goal="Backe 5 Brote", done=() => Stat("got:bread") >= 5, coins=150 },
            new Chap{ title="Muh!", text="„Ein Hof ohne Kuh ist kein richtiger Hof“, meint Opa Kurt und zeigt dir die alte Weide.", goal="Halte eine Kuh", done=() => Count("cow") >= 1, coins=200, deco="swing" },
            new Chap{ title="Treue Kunden", text="Im Dorf spricht sich herum, dass auf dem Sonnenhof wieder etwas los ist.", goal="Liefere 10 Aufträge", done=() => Stat("orders") >= 10, coins=250 },
            new Chap{ title="Summende Gäste", text="Oma hatte früher Bienen. Ihre Bienenkästen stehen noch in der Scheune.", goal="Baue die Imkerei", done=() => ProdOf("bees") != null, coins=300 },
            new Chap{ title="Neues Land", text="Hinter dem Wald lagen einst Omas beste Felder. Zeit, sie zurückzuholen.", goal="Kaufe ein neues Gebiet", done=() => OwnedAreas() >= 1, coins=400, deco="workbench" },
            new Chap{ title="Am Teich", text="Opa Kurt angelte jeden Sonntag. Er leiht dir seine alte Angel.", goal="Fange 5 Fische", done=() => Stat("got:fish") >= 5, coins=400 },
            new Chap{ title="Unter Glas", text="Oma träumte immer von Erdbeeren im Winter.", goal="Baue das Gewächshaus", done=() => ProdOf("green") != null, coins=600 },
            new Chap{ title="Ausgezeichnet", text="Die ganze Gegend schaut auf die Landwirtschaftsschau. Zeig, was der Sonnenhof kann!", goal="Gewinne einen Pokal", done=() => Stat("trophy") >= 1, coins=800, deco="windwheel" },
            new Chap{ title="Omas Traum", text="Oma Hilde steht mit Tränen in den Augen am Zaun: „Genau so habe ich ihn mir immer gewünscht.“", goal="Erreiche Level 15", done=() => S.lv >= 15, coins=2000, deco="gazebo" },
        };
        return chaps;
    }
    bool StoryPanel()
    {
        if (panel != "story") return false;
        var ch = Chapters();
        GUILayout.Label("Die Geschichte vom Sonnenhof", sBig);
        if (S.story >= ch.Length) { GUILayout.Label("Alle Kapitel geschafft – der Sonnenhof ist wieder das Schmuckstück der Gegend. Danke!", sLbl); }
        else
        {
            var c = ch[S.story];
            GUILayout.Label("<b>Kapitel " + (S.story + 1) + ": " + c.title + "</b>", sLbl);
            GUILayout.Label("<i>" + c.text + "</i>", sLbl);
            GUILayout.Space(6);
            bool ok = c.done();
            GUILayout.Label("Aufgabe: " + c.goal + (ok ? " ✓" : ""), sLbl);
            GUILayout.Label("Belohnung: " + c.coins + " Münzen" + (c.deco != null ? " und " + DecoDef(c.deco).name : ""), sLbl);
            if (ok && GUILayout.Button("Kapitel abschließen", sBtn, GUILayout.Height(46)))
            {
                S.coins += c.coins; GainXP(10 + S.story * 3); S.story++;
                Toast("Kapitel geschafft: " + c.title);
                if (c.deco != null) StartPlacing(c.deco);
                Commit();
            }
        }
        GUILayout.Space(8);
        for (int i = 0; i < Mathf.Min(S.story, ch.Length); i++) GUILayout.Label("<size=12>✓ " + (i + 1) + ". " + ch[i].title + "</size>", sLbl);
        return true;
    }
    bool StoryReady() { var ch = Chapters(); return S.story < ch.Length && ch[S.story].done(); }

    // =====================================================================
    // 17) Saisonpass
    // =====================================================================
    const int PASS_TIERS = 30, PASS_STEP = 3;
    void PassPoints(int n)
    {
        var e = CurrentEvent(); if (e == null) return;
        string id = e.id + DateTime.Now.Year; if (DateTime.Now.Month == 1 && e.id == "xmas") id = e.id + (DateTime.Now.Year - 1);
        if (S.passId != id) { S.passId = id; S.passPts = 0; S.passClaim = 0; }
        S.passPts += n;
    }
    string PassReward(int tier) { return tier == PASS_TIERS ? "Goldene Event-Statue + 500 Münzen" : tier % 5 == 0 ? "3 Marken" : tier % 3 == 0 ? "3 Waren" : (30 + tier * 5) + " Münzen"; }
    void GivePass(int tier)
    {
        if (tier == PASS_TIERS) { S.coins += 500; StartPlacing("goldstatue"); }
        else if (tier % 5 == 0) S.tokens += 3;
        else if (tier % 3 == 0) { var pool = Unlocked(); string k = pool[rng.Next(pool.Count)]; if (!Add(k, 3)) S.coins += VAL[k] * 3; }
        else S.coins += 30 + tier * 5;
    }
    void PassSection()
    {
        var e = CurrentEvent(); if (e == null) return;
        PassPoints(0);
        int reached = Mathf.Min(PASS_TIERS, S.passPts / PASS_STEP);
        GUILayout.Space(8);
        GUILayout.Label("<b>Saisonpass " + e.name + "</b> · Stufe " + reached + " von " + PASS_TIERS + " · " + S.passPts + " Punkte", sLbl);
        GUILayout.Label("<size=12>Punkte gibt es für Aufträge, Gäste und das Frachtschiff.</size>", sLbl);
        if (S.passClaim < reached)
        {
            int tier = S.passClaim + 1;
            if (Row("Stufe " + tier + ": " + PassReward(tier), "Abholen", true, 100)) { S.passClaim = tier; GivePass(tier); Commit(); }
        }
        else if (reached < PASS_TIERS) GUILayout.Label("Nächste Stufe " + (reached + 1) + ": " + PassReward(reached + 1) + " (noch " + ((reached + 1) * PASS_STEP - S.passPts) + " Punkte)", sLbl);
        else GUILayout.Label("✓ Pass komplett!", sLbl);
    }

    // =====================================================================
    // 19) Wetterereignisse: Gewitter, Dürre, Regenbogen
    // =====================================================================
    long HourNow() { return DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 3600; }
    bool RainAt(long h) { return Hash((int)(h % 100000), 7) < 0.18f; }
    bool Storm() { long h = HourNow(); return !RainAt(h) && Hash((int)(h % 100000), 11) < 0.07f; }
    bool Drought() { long h = HourNow(); int m = DateTime.Now.Month; return m >= 5 && m <= 9 && !RainAt(h) && !Storm() && Hash((int)(h % 100000), 13) < 0.15f; }
    bool Rainbow() { long h = HourNow(); long s = DateTimeOffset.UtcNow.ToUnixTimeSeconds() % 3600; return !RainAt(h) && RainAt(h - 1) && s < 1200 && Hash((int)(h % 100000), 17) < 0.6f; }
    int HarvestMul() { return Rainbow() ? 2 : 1; }
    bool StormOpen() { return Storm() && S.shelter != HourNow(); }
    bool DroughtOpen() { return Drought() && S.water != HourNow(); }
    string lastWeather = "";
    void TickWeather()
    {
        string w = Storm() ? "storm" : Drought() ? "drought" : Rainbow() ? "rainbow" : "";
        if (w != lastWeather)
        {
            if (w == "storm") Toast("Gewitter zieht auf! Bring die Tiere in den Stall.");
            else if (w == "drought") Toast("Dürre! Die Felder brauchen Wasser.");
            else if (w == "rainbow") Toast("Ein Regenbogen! 20 Minuten lang doppelte Ernte.");
            lastWeather = w;
        }
        long t = Now();
        if (StormOpen()) foreach (var a in S.animals) if (a.e > t) a.e += 500;      // Tiere verängstigt: geben nichts
        if (DroughtOpen() && !S.fFoil) foreach (var f in S.fields) if (f.c != "" && f.e > t) f.e += 250;   // halbe Wachstumsgeschwindigkeit
    }
    bool WeatherPanel()
    {
        if (panel == "storm")
        {
            GUILayout.Label("Gewitter", sBig);
            if (!StormOpen()) { GUILayout.Label("Die Tiere sind sicher im Stall.", sLbl); return true; }
            GUILayout.Label("Blitz und Donner machen den Tieren Angst – solange sie draußen sind, geben sie nichts.", sLbl);
            if (GUILayout.Button("Tiere in den Stall bringen", sBtn, GUILayout.Height(48))) { S.shelter = HourNow(); GainXP(5); Toast("Alle Tiere sind in Sicherheit."); panel = ""; Commit(); }
            return true;
        }
        if (panel == "drought")
        {
            GUILayout.Label("Dürre", sBig);
            if (!DroughtOpen()) { GUILayout.Label("Die Felder sind gegossen.", sLbl); return true; }
            GUILayout.Label("Es ist heiß und trocken – ungegossene Felder wachsen nur halb so schnell.", sLbl);
            if (GUILayout.Button("Alle Felder gießen", sBtn, GUILayout.Height(48))) { S.water = HourNow(); GainXP(5); Toast("Die Felder sind gegossen."); panel = ""; Commit(); }
            return true;
        }
        return false;
    }
    Transform rainbowT; float flashT, nextFlash;
    void UpdateWeatherFx()
    {
        bool rb = Rainbow();
        if (rb && rainbowT == null && world != null)
        {
            rainbowT = new GameObject("Regenbogen").transform; rainbowT.SetParent(world, false);
            rainbowT.localPosition = new Vector3(12f, -2f, 34f);
            string[] col = { "#e53a2a", "#ff9f1a", "#ffd23f", "#4aa02c", "#3a8fe0", "#6b4fc8" };
            for (int c = 0; c < 6; c++)
                for (int k = 0; k <= 40; k++)
                {
                    float a = k / 40f * Mathf.PI, r = 18f - c * 0.6f;
                    var s = Sph(rainbowT, Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0, 0.5f, 0.5f, 0.2f, col[c], 0.1f);
                    s.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
        }
        else if (!rb && rainbowT != null) { Destroy(rainbowT.gameObject); rainbowT = null; }
        if (Storm())
        {
            if (Time.time > nextFlash) { nextFlash = Time.time + UnityEngine.Random.Range(3f, 9f); flashT = Time.time + 0.12f; }
            if (Time.time < flashT) sun.intensity = 3.2f;
            else if (sun.intensity > 2f) UpdateSky();
        }
    }

    // =====================================================================
    // 18) Wunschzettel (Freunde erfüllen ihn) und 20) Hof-Wettbewerb
    // =====================================================================
    int wishPick;
    void WishEditor()
    {
        GUILayout.Space(6);
        GUILayout.Label("<b>Mein Wunschzettel</b> – Freunde sehen ihn bei einem Besuch und können ihn erfüllen", sLbl);
        var goods = new List<string>(NAME.Keys);
        if (S.wishK != "" && goods.Contains(S.wishK)) wishPick = goods.IndexOf(S.wishK);
        wishPick = Mathf.Clamp(wishPick, 0, goods.Count - 1);
        if (S.wishN < 1) S.wishN = 3;
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(S.wishK == "" ? "Kein Wunsch" : S.wishN + "× " + NAME[S.wishK], sBtnSec, GUILayout.Height(38))) { wishPick = S.wishK == "" ? 0 : (wishPick + 1) % goods.Count; S.wishK = goods[wishPick]; Save(); }
        if (GUILayout.Button("−", sBtnSec, GUILayout.Height(38), GUILayout.Width(40))) { S.wishN = Mathf.Max(1, S.wishN - 1); Save(); }
        if (GUILayout.Button("+", sBtnSec, GUILayout.Height(38), GUILayout.Width(40))) { S.wishN = Mathf.Min(20, S.wishN + 1); Save(); }
        if (GUILayout.Button("Leeren", sBtnSec, GUILayout.Height(38), GUILayout.Width(80))) { S.wishK = ""; Save(); }
        GUILayout.EndHorizontal();
    }
    void VisitWish(string wish)
    {
        if (string.IsNullOrEmpty(wish)) return;
        var p = wish.Split(':'); if (p.Length < 2 || !NAME.ContainsKey(p[0])) return;
        int n; int.TryParse(p[1], out n); n = Mathf.Clamp(n, 1, 20); string k = p[0];
        GUILayout.Space(6);
        GUILayout.Label("<b>Wunschzettel:</b> " + n + "× " + NAME[k] + " (du hast " + Has(k) + ")", sLbl);
        GUI.enabled = Has(k) >= n && onBusy == "";
        if (GUILayout.Button("Wunsch erfüllen (+3 Herzen)", sBtn, GUILayout.Height(42)))
        {
            Take(k, n); Commit(); string fid = visitingId;
            Rpc("sh_send", Me() + ",\"p_friend\":" + J(fid) + ",\"p_item\":" + J(k) + ",\"p_qty\":" + n, s =>
            {
                var r = Parse<RResp>(s);
                if (r == null || !r.ok) { Add(k, n); }
                else { S.coins += r.coins; Track("social", 1); }
                Commit(); Say(s);
            }, "Schicke …");
        }
        GUI.enabled = true;
    }
    void VisitVote()
    {
        if (GUILayout.Button("Für diesen Hof im Wettbewerb stimmen", sBtnSec, GUILayout.Height(40)) && onBusy == "")
            Rpc("sh_vote", Me() + ",\"p_target\":" + J(visitingId) + ",\"p_week\":" + WeekNow(), s => Say(s), "…");
    }
    [Serializable] class RContestItem { public string name, title; public int level, deco, votes; public bool me; }
    [Serializable] class RContest { public bool ok; public RContestItem[] items; public int mine, last_rank; }
    RContest contest;
    void LoadContest() { if (Online) Rpc("sh_contest", Me() + ",\"p_week\":" + WeekNow(), s => { contest = Parse<RContest>(s); }, "Lade Wettbewerb …"); }
    void ContestTab()
    {
        GUILayout.Label("<b>Schönster Hof der Woche</b>", sLbl);
        GUILayout.Label("<size=13>Besuche Freunde und Nachbarn und stimme für die schönsten Höfe. Die drei Höfe mit den meisten Stimmen gewinnen am Wochenende einen Pokal.</size>", sLbl);
        if (contest == null) { if (GUILayout.Button("Laden", sBtnSec, GUILayout.Height(38))) LoadContest(); return; }
        GUILayout.Label("Deine Stimmen diese Woche: <b>" + contest.mine + "</b>", sLbl);
        int lw = WeekNow() - 1;
        if (contest.last_rank >= 1 && contest.last_rank <= 3 && S.contestClaim != lw)
        {
            int[] c = { 1000, 600, 300 };
            if (Row("Letzte Woche Platz " + contest.last_rank + "!", "+" + c[contest.last_rank - 1] + " & Pokal", true, 150))
            { S.contestClaim = lw; S.coins += c[contest.last_rank - 1]; Track("trophy", 1); StartPlacing(contest.last_rank == 1 ? "cupgold" : contest.last_rank == 2 ? "cupsilver" : "cupbronze"); Commit(); }
        }
        GUILayout.Space(6);
        if (contest.items == null || contest.items.Length == 0) GUILayout.Label("Noch keine Stimmen diese Woche.", sLbl);
        else for (int i = 0; i < contest.items.Length; i++)
        {
            var it = contest.items[i];
            GUILayout.Label((i + 1) + ". " + (it.me ? "<b>" + it.name + "</b>" : it.name) + " · Level " + it.level + " · " + it.deco + " Deko · <b>" + it.votes + "</b> Stimmen", sLbl);
        }
        if (GUILayout.Button("Neu laden", sBtnSec, GUILayout.Height(36))) LoadContest();
    }

    // =====================================================================
    // Bau-Menü: Haustier, Erntehelfer, Tiere
    // =====================================================================
    void ShopMore()
    {
        GUILayout.Label("<b>Hof-Leben</b>", sLbl);
        if (S.animals.Count > 0 && GUILayout.Button("Meine Tiere: Namen, Streicheln, Nachwuchs", sBtnSec, GUILayout.Height(40))) { panel = "animals"; scroll = Vector2.zero; }
        if (S.pet == "")
        {
            if (Row("Hofhund · läuft mit, buddelt Schätze aus · ab Level 3", "300 Münzen", S.lv >= 3 && S.coins >= 300)) { S.coins -= 300; S.pet = "dog"; S.petFind = Now() + 60000L; RebuildMore(); Toast("Dein Hofhund ist da! Gib ihm einen Namen."); panel = "pet"; Commit(); }
            if (Row("Hofkatze · streunt umher, findet Kleinigkeiten · ab Level 2", "250 Münzen", S.lv >= 2 && S.coins >= 250)) { S.coins -= 250; S.pet = "cat"; S.petFind = Now() + 60000L; RebuildMore(); Toast("Deine Hofkatze ist da! Gib ihr einen Namen."); panel = "pet"; Commit(); }
        }
        if (HelperActive()) GUILayout.Label("Erntehelfer Paul arbeitet noch " + Fmt(S.helperUntil - Now()), sLbl);
        else
        {
            if (Row("Erntehelfer Paul · erntet und sät automatisch · 1 Stunde", "80 Münzen", S.lv >= 4 && S.coins >= 80)) { S.coins -= 80; S.helperUntil = Now() + 3600000L; Toast("Paul legt los!"); Commit(); }
            if (Row("Erntehelfer Paul · 8 Stunden · ab Level 4", "450 Münzen", S.lv >= 4 && S.coins >= 450)) { S.coins -= 450; S.helperUntil = Now() + 8 * 3600000L; Toast("Paul legt los!"); Commit(); }
        }
        GUILayout.Space(10);
    }

    // =====================================================================
    // Deko-Modelle (Geschichte, Pass, Pokale)
    // =====================================================================
    void DecoMore(Transform g, string k)
    {
        if (DecoPlus(g, k)) return;
        switch (k)
        {
            case "swing":
                Cyl(g, -0.45f, 0, 0, 1.2f, 0.04f, "#7a5230"); Cyl(g, 0.45f, 0, 0, 1.2f, 0.04f, "#7a5230");
                Box(g, -0.5f, 1.18f, -0.04f, 0.5f, 1.24f, 0.04f, "#7a5230");
                Box(g, -0.21f, 1.18f, -0.01f, -0.19f, 0.45f, 0.01f, "#d8c9a6"); Box(g, 0.19f, 1.18f, -0.01f, 0.21f, 0.45f, 0.01f, "#d8c9a6");
                Box(g, -0.25f, 0.4f, -0.1f, 0.25f, 0.45f, 0.1f, "#c8402f"); break;
            case "workbench":
                Box(g, -0.45f, 0.42f, -0.22f, 0.45f, 0.5f, 0.22f, "#b8885a");
                foreach (var o in new[] { new Vector2(-0.4f, -0.17f), new Vector2(0.4f, -0.17f), new Vector2(-0.4f, 0.17f), new Vector2(0.4f, 0.17f) }) Box(g, o.x - 0.03f, 0, o.y - 0.03f, o.x + 0.03f, 0.42f, o.y + 0.03f, "#8a5a30");
                Box(g, -0.3f, 0.5f, -0.05f, 0.0f, 0.54f, 0.05f, "#6b6b70", 0.6f); Cyl(g, 0.2f, 0.05f, 0.5f, 0.62f, 0.06f, "#c8402f"); break;
            case "windwheel":
                Cyl(g, 0, 0, 0, 1.6f, 0.05f, "#d8d8d4");
                for (int b = 0; b < 4; b++) { var bl = Box(g, -0.03f, 1.6f, -0.02f, 0.03f, 2.1f, 0.02f, "#ffffff"); bl.transform.localRotation = Quaternion.Euler(0, 0, b * 90); bl.transform.localPosition = new Vector3(0, 1.6f, 0.06f) + Quaternion.Euler(0, 0, b * 90) * new Vector3(0, 0.25f, 0); }
                Sph(g, 0, 1.6f, 0.07f, 0.06f, 0.06f, 0.06f, "#c8402f"); break;
            case "gazebo":
                Cyl(g, 0, 0, 0, 0.08f, 0.8f, "#e8dcc6");
                for (int p = 0; p < 6; p++) { float a = p * Mathf.PI / 3f; Cyl(g, Mathf.Cos(a) * 0.7f, Mathf.Sin(a) * 0.7f, 0.08f, 1.2f, 0.04f, "#ffffff"); }
                Prim(PrimitiveType.Sphere, g, new Vector3(0, 1.25f, 0), new Vector3(1.8f, 0.5f, 1.8f), "#4f7fc4");
                Sph(g, 0, 1.55f, 0, 0.07f, 0.07f, 0.07f, "#ffc42e", 0.7f); break;
            case "goldstatue":
                Box(g, -0.3f, 0, -0.3f, 0.3f, 0.35f, 0.3f, "#a8a29a");
                Sph(g, 0, 0.6f, 0, 0.2f, 0.25f, 0.2f, "#d6a630", 0.85f); Sph(g, 0, 0.95f, 0, 0.13f, 0.13f, 0.13f, "#d6a630", 0.85f);
                Sph(g, 0, 1.12f, 0, 0.05f, 0.07f, 0.05f, "#ffd23f", 0.9f); break;
            case "cupgold": case "cupsilver": case "cupbronze":
                string cc = k == "cupgold" ? "#d6a630" : k == "cupsilver" ? "#c8ccd4" : "#b0703a";
                Box(g, -0.22f, 0, -0.22f, 0.22f, 0.3f, 0.22f, "#6e4a2a");
                Cyl(g, 0, 0, 0.3f, 0.36f, 0.1f, cc, 0.85f); Cyl(g, 0, 0, 0.36f, 0.5f, 0.03f, cc, 0.85f);
                Sph(g, 0, 0.62f, 0, 0.14f, 0.14f, 0.14f, cc, 0.85f); Cyl(g, 0, 0, 0.62f, 0.74f, 0.14f, cc, 0.85f);
                Sph(g, 0.17f, 0.64f, 0, 0.05f, 0.06f, 0.02f, cc, 0.85f); Sph(g, -0.17f, 0.64f, 0, 0.05f, 0.06f, 0.02f, cc, 0.85f); break;
        }
    }

    // =====================================================================
    // Anbindung
    // =====================================================================
    bool ActMore(string kind, int idx)
    {
        if (ComfortAct(kind, idx)) return true;
        if (kind == "island" || kind == "well" || kind == "wagon" || kind == "kid" || kind == "class" || kind == "home") { panel = kind; scroll = Vector2.zero; return true; }
        if (kind == "neighbor") { panel = "neighbors"; scroll = Vector2.zero; return true; }
        if (kind == "silo") { panel = "barn"; scroll = Vector2.zero; return true; }
        if (kind == "chest") { OpenChest(idx); return true; }
        if (kind == "pet") { panel = "pet"; scroll = Vector2.zero; return true; }
        if (kind == "ship") { panel = "ship"; scroll = Vector2.zero; return true; }
        if (kind == "stall") { panel = "stall"; scroll = Vector2.zero; return true; }
        if (kind == "guest") { panel = "guest"; scroll = Vector2.zero; return true; }
        return false;
    }
    bool MorePanel(long t)
    {
        return PlusPanel() || MyFarmPanel() || ComfortPanel() || PetPanel() || FishingPanel() || ShipPanel() || StallPanel() || AnimalsPanel() || ShowPanel() || GuestPanel() || StoryPanel() || WeatherPanel();
    }
    void OrderMore(Order o)
    {
        var e = CurrentEvent();
        if (e != null) { int p = 1; foreach (var x in o.it) if (x.k == e.good) p++; PassPoints(p); }
        if (BuffOn("stew")) { int b = Mathf.RoundToInt(o.coins * 0.5f); S.coins += b; }
        OrderPlus(o);
    }
    float moreTick;
    void TickMore()
    {
        TickBuff(); TickWeather(); TickHelper(); TickStall(); TickComfort(); TickUpgrades(); TickPlus();
        if (Time.time > moreTick)
        {
            moreTick = Time.time + 10f;
            SyncGuest();
            ApplySeason();
            if (S.shipBack > 0 && ShipHere() && boat != null && !boat.gameObject.activeSelf) { boat.gameObject.SetActive(true); Toast("Das Frachtschiff ist zurück im Hafen!"); }
            if (S.pet != "" && petT == null) RebuildMore();
        }
        if (boat != null && !ShipHere() && boat.gameObject.activeSelf) boat.gameObject.SetActive(false);
    }
    void UpdateMore()
    {
        UpdatePet(); UpdateHelper(); UpdateCustomers(); UpdateSeasonFx(); UpdateWeatherFx(); UpdateComfort(); UpdatePlusWorld(); UpdatePolish();
        if (moreRoot != null)
            foreach (Transform c in moreRoot) { var m = c.Find("Marke"); if (m != null && c != petT) m.localPosition = new Vector3(0, (c.name == "Gast" ? 1.3f : 0.75f) + Mathf.Sin(Time.time * 3f) * 0.06f, 0); }
    }
}
