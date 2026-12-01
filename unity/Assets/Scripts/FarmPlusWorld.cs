using System;
using System.Collections.Generic;
using UnityEngine;

/// Paket 3 – Welt: Bach mit Brücke, Insel mit Leuchtturm, Wunschbrunnen, Erntedank-Wagen,
/// Nachbarhöfe, Kind auf dem Hof, Schulklassen, neue Deko (Wege, Hecken, Lichterketten,
/// drehendes Windrad), Kräutergarten, Wetterstation und Freundeshöfe in 3D.
public partial class Farm
{
    Transform plusRoot;
    void StartPlusWorld()
    {
        if (world == null) return;
        if (plusRoot != null) Destroy(plusRoot.gameObject);
        plusRoot = new GameObject("Dorfwelt").transform; plusRoot.SetParent(world, false);
        BuildStream(); BuildIsland(); BuildWell(); BuildWagon(); BuildNeighbors(); SpawnKid();
        Group("Wohnhaus", plusRoot, "home", 0, new Vector3(7.4f, 0.9f, 7.3f), new Vector3(2.3f, 1.8f, 2.1f));
    }

    // =====================================================================
    // Bach mit Brücke, Seerosen und springenden Fischen
    // =====================================================================
    readonly List<Transform> jumpFish = new List<Transform>();
    void BuildStream()
    {
        var g = Group("Bach", plusRoot);
        for (int i = 0; i < 24; i++)
        {
            float x = 1f + i, z = 0.9f + Mathf.Sin(i * 0.6f) * 0.35f;
            var w = Cyl(g, x, z, -0.02f, 0.015f, 0.62f, "#3a9ad0", 0.9f);
            w.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (i % 3 == 0) Sph(g, x + 0.2f, 0.03f, z - 0.55f, 0.12f, 0.06f, 0.1f, "#8d867c");
            if (i % 4 == 1) { Cyl(g, x - 0.1f, z + 0.15f, 0.016f, 0.022f, 0.12f, "#3f8f25"); Sph(g, x - 0.08f, 0.04f, z + 0.15f, 0.04f, 0.03f, 0.04f, "#ffd1dc", 0.3f); }
        }
        // Holzbrücke
        float bx = 12.5f, bz = 0.9f + Mathf.Sin(11.5f * 0.6f) * 0.35f;
        Box(g, bx - 0.45f, 0.08f, bz - 0.9f, bx + 0.45f, 0.14f, bz + 0.9f, "#a8784a");
        for (int s = -1; s <= 1; s += 2) { Box(g, bx + s * 0.45f - 0.03f, 0.14f, bz - 0.9f, bx + s * 0.45f + 0.03f, 0.45f, bz + 0.9f, "#8a5a30"); }
        for (int k = 0; k < 3; k++)
        {
            var f = Sph(g, 0, 0, 0, 0.12f, 0.05f, 0.04f, "#e08a3a", 0.5f).transform;
            f.gameObject.SetActive(false); jumpFish.Add(f);
        }
    }
    void UpdateStream()
    {
        for (int k = 0; k < jumpFish.Count; k++)
        {
            var f = jumpFish[k]; if (f == null) continue;
            float cyc = (Time.time * 0.25f + k * 0.37f) % 1f;
            bool on = cyc < 0.08f; f.gameObject.SetActive(on);
            if (!on) continue;
            float u = cyc / 0.08f; float x = 3f + ((int)(Time.time * 0.25f + k * 0.37f) * 7 + k * 5) % 19;
            f.localPosition = new Vector3(x + u * 0.5f, Mathf.Sin(u * Mathf.PI) * 0.45f, 0.9f + Mathf.Sin(x * 0.6f) * 0.35f);
            f.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(40f, -40f, u));
        }
    }

    // =====================================================================
    // Insel mit Leuchtturm und Ruderboot
    // =====================================================================
    Transform islandRoot;
    void BuildIsland()
    {
        if (islandRoot != null) Destroy(islandRoot.gameObject);
        islandRoot = Group("Insel", plusRoot, "island", 0, new Vector3(33.5f, 0.8f, 5f), new Vector3(6f, 2f, 6f));
        var g = islandRoot;
        Cyl(g, 33.5f, 5f, -0.3f, 0.12f, 3.2f, "#e8d6a0");
        Cyl(g, 33.6f, 5.2f, 0.1f, 0.22f, 2.3f, "#6ab04c");
        foreach (var p in new[] { new Vector2(32.4f, 4.2f), new Vector2(34.5f, 6.1f), new Vector2(32.8f, 6.3f) })
        {
            for (int s = 0; s < 6; s++) Cyl(g, p.x + s * 0.04f, p.y, 0.2f + s * 0.28f, 0.5f + s * 0.28f, 0.07f - s * 0.005f, "#8a6a3a");
            for (int l = 0; l < 6; l++) { var lf = Sph(g, p.x + 0.24f + Mathf.Cos(l * 1.05f) * 0.45f, 1.85f, p.y + Mathf.Sin(l * 1.05f) * 0.45f, 0.42f, 0.06f, 0.14f, "#3f8f25"); lf.transform.localRotation = Quaternion.Euler(0, -l * 60f, 15f); }
        }
        for (int k = 0; k < 6; k++) Sph(g, 31.2f + k * 0.5f, 0.12f, 3.0f + (k % 2) * 0.3f, 0.07f, 0.04f, 0.06f, k % 2 == 0 ? "#ffd1dc" : "#ffffff", 0.6f);
        // Leuchtturm wächst mit den Ausbaustufen
        int lv = S.islandLv;
        if (lv >= 1) { Cyl(g, 35f, 4f, 0.2f, 1.4f, 0.42f, "#ffffff"); Cyl(g, 35f, 4f, 0.8f, 1.1f, 0.425f, "#d6302a"); }
        if (lv >= 2) { Cyl(g, 35f, 4f, 1.4f, 2.6f, 0.36f, "#ffffff"); Cyl(g, 35f, 4f, 1.9f, 2.2f, 0.365f, "#d6302a"); }
        if (lv >= 3) { Cyl(g, 35f, 4f, 2.6f, 3.1f, 0.3f, "#ffe58a", 0.8f); Sph(g, 35f, 3.25f, 4f, 0.34f, 0.24f, 0.34f, "#d6302a"); var l = new GameObject("Leuchtfeuer").AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.localPosition = new Vector3(35f, 2.9f, 4f); l.type = LightType.Point; l.range = 8f; l.color = new Color(1f, 0.9f, 0.6f); l.intensity = 0f; lighthouseLight = l; }
        // Ruderboot am Steg
        var boatG = Group("Ruderboot", plusRoot, "island", 0, new Vector3(25.2f, 0.3f, 8.6f), new Vector3(1.4f, 0.8f, 0.8f));
        if (S.islandBack <= Now())
        {
            Box(boatG, 24.6f, 0.0f, 8.35f, 25.8f, 0.22f, 8.85f, "#8a5a30");
            Box(boatG, 24.7f, 0.18f, 8.4f, 25.7f, 0.22f, 8.8f, "#b8885a");
            var oar = Box(boatG, 24.9f, 0.25f, 8.2f, 25.5f, 0.28f, 8.24f, "#c8a060"); oar.transform.localRotation = Quaternion.Euler(0, 20, 0);
        }
    }
    Light lighthouseLight;
    static readonly int[] ISLE_COST = { 300, 600, 1200 };
    List<Item> IsleMats(int lv)
    {
        if (lv == 0) return new List<Item> { new Item { k = "wood", n = 10 }, new Item { k = "stone", n = 5 } };
        if (lv == 1) return new List<Item> { new Item { k = "wood", n = 15 }, new Item { k = "stone", n = 10 }, new Item { k = "nail", n = 6 } };
        return new List<Item> { new Item { k = "stone", n = 15 }, new Item { k = "nail", n = 10 }, new Item { k = "tool", n = 2 } };
    }
    bool IslandPanel()
    {
        if (panel != "island") return false;
        long t = Now();
        GUILayout.Label("Die kleine Insel", sBig);
        GUILayout.Label("<size=12>Mit dem Ruderboot fährst du zur Insel und sammelst Muscheln, seltene Perlen und Fundstücke. Ein Leuchtturm macht die Ausflüge ergiebiger.</size>", sLbl);
        if (S.lv < 5) { GUILayout.Label("Ab Level 5.", sLbl); return true; }
        if (S.islandBack > t) GUILayout.Label("Das Boot ist unterwegs – zurück in " + Fmt(S.islandBack - t), sLbl);
        else if (GUILayout.Button("Ausflug starten (30 Minuten)", sBtn, GUILayout.Height(48))) { S.islandBack = t + 30 * 60000L; BuildIsland(); Toast("Das Ruderboot legt ab!"); Commit(); }
        GUILayout.Space(8);
        GUILayout.Label("<b>Leuchtturm</b> · Stufe " + S.islandLv + " von 3", sLbl);
        if (S.islandLv < 3)
        {
            var m = IsleMats(S.islandLv); int c = ISLE_COST[S.islandLv];
            if (Row("Weiterbauen · " + MatsText(m, c), "Bauen", HasMats(m, c), 90))
            {
                PayMats(m, c); S.islandLv++; GainXP(15); Commit(); panel = "";
                StartCoroutine(ConstructionScene(new Vector3(35f, 0, 4f), () => { BuildIsland(); Celebrate("Leuchtturm Stufe " + S.islandLv + "!", S.islandLv == 3); Diary("Der Leuchtturm auf der Insel wächst (Stufe " + S.islandLv + ")."); }));
            }
        }
        else GUILayout.Label("Der Leuchtturm strahlt nachts über das Wasser.", sLbl);
        return true;
    }
    void TickIsland()
    {
        long t = Now();
        if (S.islandBack > 0 && t >= S.islandBack)
        {
            S.islandBack = 0;
            int shells = 2 + UnityEngine.Random.Range(0, 3) + S.islandLv; int coins = 30 + 20 * S.islandLv;
            string msg = shells + " Muscheln, " + coins + " Münzen";
            Add("shell", shells); S.coins += coins;
            if (UnityEngine.Random.value < 0.1f + 0.06f * S.islandLv) { Add("pearl", 1); msg += " und eine Perle!"; Celebrate("Eine Perle!", true); }
            if (UnityEngine.Random.value < 0.3f) GiveCard();
            Track("island", 1); GainXP(8);
            Toast("Zurück von der Insel: " + msg);
            BuildIsland(); Commit();
        }
        if (lighthouseLight != null) { int h = DateTime.Now.Hour; lighthouseLight.intensity = (h >= 20 || h < 7) ? 2.5f : 0f; }
    }

    // =====================================================================
    // Wunschbrunnen
    // =====================================================================
    void BuildWell()
    {
        var g = Group("Wunschbrunnen", plusRoot, "well", 0, new Vector3(17.6f, 0.6f, 16.6f), new Vector3(1.2f, 1.4f, 1.2f));
        Cyl(g, 17.6f, 16.6f, 0, 0.45f, 0.45f, "#a8a29a"); Cyl(g, 17.6f, 16.6f, 0.4f, 0.46f, 0.36f, "#3a9ad0", 0.9f);
        Cyl(g, 17.2f, 16.6f, 0.45f, 1.3f, 0.04f, "#7a5230"); Cyl(g, 18.0f, 16.6f, 0.45f, 1.3f, 0.04f, "#7a5230");
        var roof = Box(g, 17.05f, 1.28f, 16.25f, 18.15f, 1.36f, 16.95f, "#9a3a2a");
        Cyl(g, 17.6f, 16.6f, 0.9f, 1.05f, 0.08f, "#8a5a30");
    }
    bool WellPanel()
    {
        if (panel != "well") return false;
        int d = Today();
        GUILayout.Label("Wunschbrunnen", sBig);
        GUILayout.Label("<size=12>Wirf jeden Tag eine Münze hinein. Nach 7 Tagen am Stück erfüllt der Brunnen dir einen Wunsch.</size>", sLbl);
        GUILayout.Label("Tage am Stück: <b>" + S.wellStreak + "/7</b>", sLbl);
        if (S.wellStreak >= 7)
        {
            GUILayout.Label("<b>Wünsch dir etwas:</b>", sLbl);
            if (GUILayout.Button("10 Marken", sBtn, GUILayout.Height(44))) { S.tokens += 10; WellDone(); }
            if (GUILayout.Button("Baumaterial: 12 Holz, 8 Steine, 6 Nägel", sBtn, GUILayout.Height(44))) { Add("wood", 12); Add("stone", 8); Add("nail", 6); WellDone(); }
            if (GUILayout.Button("Deko: Goldener Brunnen", sBtn, GUILayout.Height(44))) { WellDone(); StartPlacing("goldwell"); }
            return true;
        }
        if (S.wellDay == d) { GUILayout.Label("Heute schon eine Münze geworfen – morgen wieder!", sLbl); return true; }
        if (GUILayout.Button("Münze werfen (10 Münzen)", sBtn, GUILayout.Height(48)) && S.coins >= 10)
        {
            S.coins -= 10; S.wellStreak = S.wellDay == d - 1 ? S.wellStreak + 1 : 1; S.wellDay = d;
            Sfx("coin"); Toast(S.wellStreak >= 7 ? "Der Brunnen glitzert – du hast einen Wunsch frei!" : "Plopp! Tag " + S.wellStreak + " von 7.");
            if (UnityEngine.Random.value < 0.25f) GiveCard();
            Commit();
        }
        return true;
    }
    void WellDone() { S.wellStreak = 0; Celebrate("Wunsch erfüllt!", true); Diary("Der Wunschbrunnen hat einen Wunsch erfüllt."); Commit(); }

    // =====================================================================
    // Erntedank-Wagen (Modell)
    // =====================================================================
    Transform wagonT; int wagonShown = -1;
    void BuildWagon()
    {
        if (wagonT != null) Destroy(wagonT.gameObject);
        wagonShown = S.wagonValue;
        wagonT = Group("Erntewagen", plusRoot, "wagon", 0, new Vector3(15.2f, 0.6f, 16.6f), new Vector3(1.8f, 1.2f, 1.2f));
        var g = wagonT;
        Box(g, 14.4f, 0.35f, 16.2f, 16.0f, 0.5f, 17.0f, "#a8784a");
        for (int s = -1; s <= 1; s += 2) Box(g, 14.4f, 0.5f, 16.6f + s * 0.4f - 0.03f, 16.0f, 0.75f, 16.6f + s * 0.4f + 0.03f, "#8a5a30");
        foreach (var w in new[] { new Vector2(14.7f, 16.15f), new Vector2(15.7f, 16.15f), new Vector2(14.7f, 17.05f), new Vector2(15.7f, 17.05f) })
        { var wh = Cyl(g, 0, 0, 0, 0.06f, 0.26f, "#6e4a2a"); wh.transform.localRotation = Quaternion.Euler(90, 0, 0); wh.transform.localPosition = new Vector3(w.x, 0.26f, w.y); }
        Box(g, 16.0f, 0.42f, 16.55f, 16.7f, 0.46f, 16.65f, "#8a5a30");
        int heap = Mathf.Clamp(S.wagonMonth == MonthId() ? S.wagonValue / 300 : 0, 0, 12);
        string[] cols = { "#f07a24", "#d6302a", "#f6c932", "#4aa02c", "#e8b830" };
        for (int k = 0; k < heap; k++) Sph(g, 14.6f + (k % 4) * 0.35f, 0.6f + (k / 4) * 0.16f, 16.4f + ((k / 2) % 2) * 0.4f, 0.17f, 0.14f, 0.17f, cols[k % cols.Length], 0.3f);
        for (int k = 0; k < 6; k++) Sph(g, 14.45f + k * 0.3f, 0.78f, 16.18f, 0.05f, 0.05f, 0.05f, new[] { "#e64b5c", "#f5d33b", "#ffffff" }[k % 3], 0.2f);
    }

    // =====================================================================
    // Nachbarhöfe
    // =====================================================================
    static readonly string[] NB_NAMES = { "Hof Lindenblick", "Gut Eichenhain" };
    Transform nbRoot; int nbShown = -1;
    int NbFields(int i) { return Mathf.Clamp(2 + (Today() - S.nbStart) / 2 + i, 2, 8); }
    void BuildNeighbors()
    {
        if (nbRoot != null) Destroy(nbRoot.gameObject);
        nbRoot = Group("Nachbarhoefe", plusRoot);
        nbShown = Today();
        for (int i = 0; i < 2; i++)
        {
            float ox = -9.5f, oz = i == 0 ? 3.5f : 16.5f;
            var g = Group(NB_NAMES[i], nbRoot, "neighbor", i, new Vector3(ox + 2f, 0.8f, oz + 2f), new Vector3(4.5f, 1.8f, 4.5f));
            Box(g, ox - 0.4f, -0.02f, oz - 0.4f, ox + 5.4f, 0.01f, oz + 5.4f, "#5a9a3a");
            House(g, ox, oz, 0.1f, 1.9f, 0.1f, 1.6f, 1.0f, 0.75f, i == 0 ? "#f3e3c4" : "#e8d0b0", i == 0 ? "#3a6ea8" : "#4a7a3a", true);
            int n = NbFields(i);
            for (int f = 0; f < n; f++)
            {
                float fx = ox + 2.4f + (f % 3) * 1.0f, fz = oz + 0.2f + (f / 3) * 1.0f;
                Box(g, fx, 0, fz, fx + 0.9f, 0.05f, fz + 0.9f, "#7a4a26");
                string crop = (f + Today() + i) % 3 == 0 ? "#f0c44a" : (f % 2 == 0 ? "#6ccf45" : "#5aa832");
                for (int k = 0; k < 4; k++) Sph(g, fx + 0.22f + (k % 2) * 0.45f, 0.14f, fz + 0.22f + (k / 2) * 0.45f, 0.1f, 0.12f, 0.1f, crop);
            }
            for (int k = 0; k < 6; k++) Box(g, ox - 0.4f + k * 1.0f, 0, oz + 5.3f, ox - 0.35f + k * 1.0f, 0.45f, oz + 5.35f, "#8a5a30");
            Box(g, ox - 0.4f, 0.3f, oz + 5.3f, ox + 5.1f, 0.34f, oz + 5.35f, "#8a5a30");
        }
    }
    bool NeighborPanel()
    {
        if (panel != "neighbors" && panel != "neighbor") return false;
        GUILayout.Label("Nachbarhöfe", sBig);
        GUILayout.Label("<size=12>Deine Nachbarn wachsen mit dir. Jeden Tag kaufen sie dir eine Ware zu einem guten Preis ab.</size>", sLbl);
        var pool = Unlocked();
        for (int i = 0; i < 2; i++)
        {
            GUILayout.Space(6);
            GUILayout.Label("<b>" + NB_NAMES[i] + "</b> · " + NbFields(i) + " Felder", sLbl);
            int code = 2000 + i * 100000 + Today() % 100000;
            if (S.nbDone.Contains(code)) { GUILayout.Label("Heute schon gehandelt.", sLbl); continue; }
            var r = new System.Random(Today() * 23 + i * 5); string k = pool[r.Next(pool.Count)];
            int n = VAL[k] <= 8 ? 6 : VAL[k] <= 30 ? 3 : 1, price = Mathf.RoundToInt(VAL[k] * n * 1.3f);
            if (Row("Kauft " + n + "× " + NAME[k] + " (" + Has(k) + ")", price + " Münzen", Has(k) >= n, 110))
            { Take(k, n); S.coins += price; S.nbDone.Add(code); Track("neighbor", 1); Toast(NB_NAMES[i] + " bedankt sich!"); Commit(); }
        }
        GUILayout.Space(6);
        int mine = YearDelta("got:wheat");
        GUILayout.Label("<b>Ernte-Wettstreit</b> (dieses Jahr Weizen): du " + mine + " · " + NB_NAMES[0] + " " + (Today() % 365) * 6 + " · " + NB_NAMES[1] + " " + (Today() % 365) * 5, sLbl);
        return true;
    }

    // =====================================================================
    // Kind auf dem Hof (wächst mit deinem Level)
    // =====================================================================
    Transform kidT; Vector3 kidGoal; float kidWait;
    void SpawnKid()
    {
        if (kidT != null) Destroy(kidT.gameObject);
        if (S.lv < 2) return;
        kidT = Group("Mia", plusRoot, "kid", 0, new Vector3(0, 0.35f, 0), new Vector3(0.45f, 0.8f, 0.45f));
        kidT.localPosition = new Vector3(9.2f, 0, 9.0f);
        var look = new HumanLook { female = true, skin = C("#f2c9a8"), hair = C("#c88a3a"), shirt = C("#e64b5c"), pants = C("#3a6ea8"), shoes = C("#ffffff"), eyes = Creatures.EyeColors[2], hat = "", height = 1.7f };
        float scale = Mathf.Clamp(0.5f + S.lv * 0.015f, 0.5f, 0.8f);
        HumanFigure.Create(kidT, look, scale);
        kidGoal = kidT.localPosition;
    }
    void UpdateKid()
    {
        if (kidT == null) return;
        var p = kidT.localPosition; var d = kidGoal - p; d.y = 0;
        if (d.magnitude > 0.05f && Time.time > kidWait)
        {
            kidT.localPosition = p + d.normalized * Mathf.Min(d.magnitude, 1.4f * Time.deltaTime);
            kidT.localRotation = Quaternion.Slerp(kidT.localRotation, Quaternion.LookRotation(d.normalized), 1f - Mathf.Exp(-8f * Time.deltaTime));
        }
        else if (Time.time > kidWait)
        {
            for (int i = 0; i < 6; i++) { var g = new Vector3(UnityEngine.Random.Range(7f, 14f), 0, UnityEngine.Random.Range(8.6f, 10f)); if (!Blocked(g.x, g.z)) { kidGoal = g; break; } }
            kidWait = Time.time + UnityEngine.Random.Range(2f, 6f);
        }
    }
    void TickKid()
    {
        // Mia füttert jede Stunde die Hühner, wenn Futter da ist
        long t = Now();
        if (kidT == null || t - S.kidFeed < 3600000L) return;
        int fed = 0;
        foreach (var a in S.animals) if (a.k == "chicken" && a.e == 0 && !a.sick && Has("cfeed") > 0) { Take("cfeed", 1); a.s = t; a.e = t + (long)(30000 * TraitSpeed(a)); fed++; }
        S.kidFeed = t;
        if (fed > 0) { Toast("Mia hat " + fed + " Hühner gefüttert."); Commit(); }
    }
    bool KidPanel()
    {
        if (panel != "kid") return false;
        int age = 5 + S.lv / 3;
        GUILayout.Label("Mia (" + age + " Jahre)", sBig);
        GUILayout.Label("<i>„Ich helfe dir! Jede Stunde füttere ich die Hühner.“</i>", sLbl);
        GUILayout.Label("Freundschaft: " + new string('♥', Mathf.Min(10, S.kidHearts)), sLbl);
        if (S.kidDay == Today()) { GUILayout.Label("Mia malt gerade ein neues Bild für dich – morgen hat sie wieder einen Wunsch.", sLbl); return true; }
        var pool = Unlocked(); var r = new System.Random(Today() * 41); string k = pool[r.Next(pool.Count)]; int n = VAL[k] <= 10 ? 3 : 1;
        GUILayout.Label("<i>„Bekomme ich " + n + "× " + NAME[k] + "? Dann male ich dir etwas!“</i>", sLbl);
        if (Row("Mia " + n + "× " + NAME[k] + " schenken (" + Has(k) + ")", "Schenken", Has(k) >= n, 100))
        {
            Take(k, n); S.kidDay = Today(); S.kidHearts++; S.coins += 40; GainXP(5);
            string[] pics = { "den Hof mit Regenbogen", "dich mit den Kühen", "Oma Hilde beim Backen", "den Hofhund", "die Insel mit dem Leuchtturm", "einen riesigen Kürbis" };
            string pic = pics[S.kidHearts % pics.Length];
            Toast("Mia schenkt dir ein Bild: " + pic + " (+40 Münzen)");
            Diary("Mia hat " + pic + " gemalt. Das Bild hängt jetzt an der Wand.");
            if (UnityEngine.Random.value < 0.3f) GiveCard();
            Commit();
        }
        return true;
    }

    // =====================================================================
    // Schulklassen zu Besuch
    // =====================================================================
    Transform classT;
    bool ClassTime() { var n = DateTime.Now; return S.lv >= 4 && S.classDay != Today() && (n.Hour == 10 || n.Hour == 15) && n.Minute < 40; }
    void UpdateClass()
    {
        bool on = ClassTime();
        if (on && classT == null && plusRoot != null)
        {
            classT = Group("Schulklasse", plusRoot, "class", 0, new Vector3(13.2f, 0.4f, 9.4f), new Vector3(3f, 0.9f, 1f));
            var teacher = new GameObject("Lehrerin").transform; teacher.SetParent(classT, false); teacher.localPosition = new Vector3(11.6f, 0, 9.4f); teacher.localRotation = Quaternion.Euler(0, 90, 0);
            var tl = HumanLook.Random(true); tl.shirt = C("#8a5fd1"); HumanFigure.Create(teacher, tl, 0.95f);
            for (int i = 0; i < 6; i++)
            {
                var kid = new GameObject("Schulkind").transform; kid.SetParent(classT, false);
                kid.localPosition = new Vector3(12.2f + i * 0.42f, 0, 9.3f + (i % 2) * 0.25f); kid.localRotation = Quaternion.Euler(0, 270, 0);
                var kl = HumanLook.Random(i % 2 == 0); kl.shirt = C(new[] { "#e64b5c", "#3a8fe0", "#f5d33b", "#4aa02c", "#ff8a3d", "#8a5fd1" }[i]);
                HumanFigure.Create(kid, kl, 0.55f);
            }
            var mk = Sph(classT, 12.9f, 1.1f, 9.4f, 0.1f, 0.1f, 0.1f, "#8a5fd1", 0.6f); mk.name = "Marke";
        }
        else if (!on && classT != null) { Destroy(classT.gameObject); classT = null; }
    }
    bool ClassPanel()
    {
        if (panel != "class") return false;
        GUILayout.Label("Schulklasse zu Besuch", sBig);
        if (!ClassTime()) { GUILayout.Label("Die Klasse ist schon wieder in der Schule.", sLbl); return true; }
        GUILayout.Label("<i>„Guten Tag! Die Kinder möchten so gern die Tiere sehen und erfahren, wie Brot entsteht.“</i>", sLbl);
        int happy = 0; foreach (var a in S.animals) if (Happy(a)) happy++;
        GUILayout.Label("Glückliche Tiere: " + happy + " (mehr glückliche Tiere = größere Spende)", sLbl);
        if (GUILayout.Button("Hofführung machen", sBtn, GUILayout.Height(48)))
        {
            int coins = 60 + happy * 10;
            S.coins += coins; S.tokens += 2; GainXP(15); S.classDay = Today(); Track("classes", 1);
            Celebrate("Danke für die Führung!", false); Diary("Eine Schulklasse hat den Hof besucht – die Kinder waren begeistert.");
            Toast("Spende der Klasse: " + coins + " Münzen und 2 Marken"); panel = ""; Commit();
            if (classT != null) { Destroy(classT.gameObject); classT = null; }
        }
        return true;
    }

    // =====================================================================
    // Deko: Wege, Hecken, Lichterketten, Windrad mit Rotor
    // =====================================================================
    readonly List<Transform> rotors = new List<Transform>();
    readonly List<Transform> bulbs = new List<Transform>();
    static readonly HashSet<string> MULTI_DECO = new HashSet<string> { "path", "stoneway", "hedge", "fence", "flowers" };
    bool DecoPlus(Transform g, string k)
    {
        switch (k)
        {
            case "path":
                Box(g, -0.5f, 0.0f, -0.5f, 0.5f, 0.025f, 0.5f, "#c8b89a");
                for (int i = 0; i < 6; i++) Sph(g, -0.35f + (i % 3) * 0.35f, 0.025f, -0.25f + (i / 3) * 0.5f, 0.07f, 0.02f, 0.06f, "#a8a29a");
                return true;
            case "stoneway":
                for (int i = 0; i < 4; i++) Box(g, -0.48f + (i % 2) * 0.5f, 0.0f, -0.48f + (i / 2) * 0.5f, -0.02f + (i % 2) * 0.5f, 0.04f, 0.02f + (i / 2) * 0.5f, i % 3 == 0 ? "#9a958c" : "#b0aba2");
                return true;
            case "hedge":
                Box(g, -0.5f, 0, -0.18f, 0.5f, 0.55f, 0.18f, "#3f7f2a");
                for (int i = 0; i < 5; i++) Sph(g, -0.4f + i * 0.2f, 0.55f, 0, 0.13f, 0.08f, 0.16f, "#4a8f32");
                return true;
            case "lights":
                Cyl(g, -0.6f, 0, 0, 1.3f, 0.025f, "#6e4a2a"); Cyl(g, 0.6f, 0, 0, 1.3f, 0.025f, "#6e4a2a");
                for (int i = 0; i <= 8; i++) { float x = -0.6f + i * 0.15f, y = 1.25f - Mathf.Sin(i / 8f * Mathf.PI) * 0.18f; var b = Sph(g, x, y, 0, 0.035f, 0.045f, 0.035f, new[] { "#ffd23f", "#ff8a3d", "#e64b5c", "#7fc8f0" }[i % 4], 0.8f).transform; bulbs.Add(b); }
                return true;
            case "goldwell":
                Cyl(g, 0, 0, 0, 0.4f, 0.42f, "#d6a630", 0.85f); Cyl(g, 0, 0, 0.36f, 0.42f, 0.34f, "#7fc8f0", 0.9f);
                Cyl(g, -0.35f, 0, 0.4f, 1.2f, 0.04f, "#d6a630", 0.85f); Cyl(g, 0.35f, 0, 0.4f, 1.2f, 0.04f, "#d6a630", 0.85f);
                Sph(g, 0, 1.25f, 0, 0.5f, 0.18f, 0.35f, "#d6a630", 0.85f);
                return true;
            case "advstar":
                Cyl(g, 0, 0, 0, 1.4f, 0.04f, "#6e4a2a");
                for (int r = 0; r < 8; r++) { var sp = Box(g, -0.03f, 1.4f, -0.03f, 0.03f, 1.75f, 0.03f, "#ffd23f", 0.9f); sp.transform.localRotation = Quaternion.Euler(0, 0, r * 45f); sp.transform.localPosition = new Vector3(0, 1.6f, 0) + Quaternion.Euler(0, 0, r * 45f) * new Vector3(0, 0.17f, 0); }
                var c = Sph(g, 0, 1.6f, 0, 0.12f, 0.12f, 0.12f, "#ffe58a", 0.9f); bulbs.Add(c.transform);
                return true;
            case "calstatue":
                Box(g, -0.3f, 0, -0.3f, 0.3f, 0.3f, 0.3f, "#a8a29a"); Box(g, -0.22f, 0.3f, -0.05f, 0.22f, 0.85f, 0.05f, "#f3ece0");
                Box(g, -0.22f, 0.72f, -0.06f, 0.22f, 0.85f, 0.06f, "#c8402f"); return true;
            case "windwheel":
                Cyl(g, 0, 0, 0, 1.6f, 0.05f, "#d8d8d4");
                var rot = new GameObject("Rotor").transform; rot.SetParent(g, false); rot.localPosition = new Vector3(0, 1.6f, 0.07f);
                for (int b2 = 0; b2 < 4; b2++)
                {
                    var bl = Box(rot, -0.03f, 0.0f, -0.02f, 0.03f, 0.5f, 0.02f, "#ffffff");
                    bl.transform.localRotation = Quaternion.Euler(0, 0, b2 * 90); bl.transform.localPosition = Quaternion.Euler(0, 0, b2 * 90) * new Vector3(0, 0.25f, 0);
                }
                Sph(rot, 0, 0, 0.01f, 0.06f, 0.06f, 0.06f, "#c8402f");
                rotors.Add(rot);
                return true;
        }
        return false;
    }
    void UpdateDecoFx()
    {
        float wind = 120f + Mathf.Sin(Time.time * 0.3f) * 60f + (raining ? 150f : 0f);
        for (int i = rotors.Count - 1; i >= 0; i--) { if (rotors[i] == null) { rotors.RemoveAt(i); continue; } rotors[i].localRotation = Quaternion.Euler(0, 0, rotors[i].localEulerAngles.z - wind * Time.deltaTime); }
        bulbs.RemoveAll(b => b == null);
    }
    void DrawBulbGlow()
    {
        int h = DateTime.Now.Hour; if (!(h >= 18 || h < 7) || bulbs.Count == 0) return;
        foreach (var b in bulbs)
        {
            Vector2 g; if (!ScreenOf(b.position, out g)) continue;
            float a = 0.7f + 0.3f * Mathf.Sin(Time.time * 3f + b.position.x * 5f);
            GUI.color = new Color(1f, 1f, 1f, a); GUI.DrawTexture(new Rect(g.x - 9, g.y - 9, 18, 18), GlowTex);
        }
        GUI.color = Color.white;
    }

    // =====================================================================
    // Kräutergarten und Wetterstation (Modelle)
    // =====================================================================
    void BuildPlusModels(Transform g, BDef d, float x, float z)
    {
        if (d.id == "herbs")
        {
            Box(g, x - 1.1f, 0, z - 1.0f, x + 1.1f, 0.12f, z + 1.0f, "#7a5a3a");
            string[] cols = { "#5fae4a", "#9a7ad0", "#f3ece0" };
            for (int r = 0; r < 3; r++) for (int k = 0; k < 6; k++)
            {
                float px = x - 0.85f + k * 0.34f, pz = z - 0.6f + r * 0.6f;
                Sph(g, px, 0.22f, pz, 0.13f, 0.12f, 0.13f, "#4f9e35");
                Sph(g, px, 0.33f, pz, 0.05f, 0.05f, 0.05f, cols[r], 0.3f);
            }
            for (int k = 0; k < 8; k++) Box(g, x - 1.15f + k * 0.32f, 0, z - 1.08f, x - 1.1f + k * 0.32f, 0.35f, z - 1.03f, "#b8885a");
            Box(g, x - 1.15f, 0.26f, z - 1.08f, x + 1.15f, 0.3f, z - 1.03f, "#b8885a");
        }
        else if (d.id == "weather")
        {
            House(g, x - 0.8f, z - 0.8f, 0.2f, 1.4f, 0.2f, 1.4f, 0.8f, 0.45f, d.wall, d.roof, false);
            Cyl(g, x + 0.9f, z + 0.9f, 0, 2.4f, 0.04f, "#8a8e96", 0.6f);
            for (int k = 0; k < 3; k++) { float a = k * 2.094f; Sph(g, x + 0.9f + Mathf.Cos(a) * 0.22f, 2.4f, z + 0.9f + Mathf.Sin(a) * 0.22f, 0.08f, 0.06f, 0.08f, "#ffffff", 0.5f); }
            Box(g, x + 0.88f, 2.1f, z + 0.6f, x + 0.92f, 2.14f, z + 1.2f, "#2a2a30");
            Sph(g, x + 0.9f, 2.55f, z + 0.9f, 0.05f, 0.05f, 0.05f, "#d6302a", 0.6f);
        }
    }

    // =====================================================================
    // Freundeshof in 3D besuchen
    // =====================================================================
    [Serializable] class RSave { public bool ok; public string msg, name, data; }
    Transform visitRoot; bool visit3D; string visitName = ""; Vector3 visitPrevTarget; float visitPrevDist;
    const float VX = 70f;
    void LoadVisit3D()
    {
        Rpc("sh_visit_save", Me() + ",\"p_friend\":" + J(visitingId), s =>
        {
            var r = Parse<RSave>(s);
            if (r == null || !r.ok || string.IsNullOrEmpty(r.data)) { Say(s); return; }
            SaveData sd = null; try { sd = JsonUtility.FromJson<SaveData>(r.data); } catch { }
            if (sd == null) { Toast("Der Hof konnte nicht geladen werden."); return; }
            BuildVisit3D(sd); visitName = r.name;
            visitPrevTarget = target; visitPrevDist = dist; visit3D = true; panel = "";
            StartCoroutine(CamTo(new Vector3(VX + 12f, 0, 12f), 26f, yaw));
        }, "Lade Hof …");
    }
    void BuildVisit3D(SaveData sd)
    {
        if (visitRoot != null) Destroy(visitRoot.gameObject);
        visitRoot = new GameObject("Freundeshof").transform; visitRoot.SetParent(world, false);
        var g = visitRoot;
        Box(g, VX - 2, -0.05f, -2, VX + 26, 0.0f, 26, "#5a9a3a");
        Box(g, VX + 5.5f, 0.0f, 5.5f, VX + 18.5f, 0.01f, 18.5f, "#6aab48");
        House(g, VX + 6, 6, 0.1f, 2.4f, 0.1f, 2.3f, 1.25f, 0.9f, "#f3e3c4", "#9a3a2a", true);
        House(g, VX + 10, 6, 0.0f, 2.8f, 0.0f, 2.8f, 1.2f, 0.9f, "#b84a32", "#7a3a2a", false);
        House(g, VX + 10, 10, 0.0f, 1.8f, 0.0f, 1.8f, 1.1f, 0.7f, "#e8d0b0", "#7a5230", false);
        House(g, VX + 12.2f, 10, 0.0f, 1.8f, 0.0f, 1.8f, 1.0f, 0.7f, "#f3e3c4", "#c4583a", true);
        foreach (var f in sd.fields)
        {
            Box(g, VX + f.x + 0.05f, 0, f.y + 0.05f, VX + f.x + 0.95f, 0.06f, f.y + 0.95f, "#7a4a26");
            if (string.IsNullOrEmpty(f.c)) continue;
            string col = f.c == "wheat" ? "#e8c050" : f.c == "corn" ? "#5aa832" : f.c == "carrot" ? "#5cb83a" : "#6ccf45";
            for (int k = 0; k < 4; k++) Sph(g, VX + f.x + 0.25f + (k % 2) * 0.5f, 0.18f, f.y + 0.25f + (k / 2) * 0.5f, 0.1f, 0.16f, 0.1f, col);
        }
        if (sd.prods != null) foreach (var p in sd.prods)
        {
            var d = BDefOf(p.id); if (d == null) continue;
            float x = VX + d.lot.x, z = d.lot.y;
            if (d.id == "pond") { Cyl(g, x, z, -0.05f, 0.02f, 1.15f, "#2f95c8", 0.9f); continue; }
            if (d.id == "orchard") { for (int k = 0; k < 3; k++) { Cyl(g, x - 0.6f + k * 0.6f, z, 0, 0.5f, 0.05f, "#7a5230"); Sph(g, x - 0.6f + k * 0.6f, 0.8f, z, 0.38f, 0.32f, 0.38f, "#4f9e35"); } continue; }
            House(g, x - 1f, z - 1f, 0.15f, 1.85f, 0.25f, 1.75f, 0.9f, 0.6f, d.wall, d.roof, false);
            StageDecor(g, x, z, Mathf.Max(1, p.lv));
        }
        if (sd.deco != null) foreach (var dc in sd.deco)
        {
            var dg = new GameObject("Deko").transform; dg.SetParent(g, false); dg.localPosition = new Vector3(VX + dc.x, 0, dc.z); dg.localRotation = Quaternion.Euler(0, dc.r, 0);
            int before = bulbs.Count;
            if (!DecoPlus(dg, dc.k))
            {
                switch (dc.k)
                {
                    case "bench": Box(dg, -0.4f, 0.2f, -0.12f, 0.4f, 0.25f, 0.12f, "#b8885a"); break;
                    case "lantern": Cyl(dg, 0, 0, 0, 1.1f, 0.03f, "#2a2a30"); Box(dg, -0.09f, 1.1f, -0.09f, 0.09f, 1.32f, 0.09f, "#fff4c2", 0.6f); break;
                    case "fence": Box(dg, -0.5f, 0, -0.03f, 0.5f, 0.45f, 0.03f, "#8a5a30"); break;
                    default: Sph(dg, 0, 0.25f, 0, 0.3f, 0.3f, 0.3f, "#e64b5c", 0.3f); break;
                }
            }
        }
        int henN = 0, cowsN = 0; if (sd.animals != null) foreach (var a in sd.animals) { if (a.k == "chicken") henN++; else cowsN++; }
        for (int k = 0; k < Mathf.Min(8, henN); k++) Sph(g, VX + 6.8f + (k % 4) * 0.4f, 0.15f, 11f + (k / 4) * 0.5f, 0.12f, 0.1f, 0.09f, "#f6f2ea");
        for (int k = 0; k < Mathf.Min(8, cowsN); k++) { Sph(g, VX + 15f + (k % 3) * 0.9f, 0.4f, 12.3f + (k / 3) * 0.9f, 0.32f, 0.17f, 0.16f, "#f6f3ee"); Sph(g, VX + 15.1f + (k % 3) * 0.9f, 0.45f, 12.3f + (k / 3) * 0.9f, 0.1f, 0.1f, 0.12f, "#2a2a30"); }
    }
    void EndVisit3D()
    {
        visit3D = false;
        if (visitRoot != null) { Destroy(visitRoot.gameObject); visitRoot = null; }
        StartCoroutine(CamTo(visitPrevTarget, visitPrevDist, yaw));
    }
    GUIStyle sVisitS;
    void DrawVisitOverlay(float W, float top0)
    {
        if (!visit3D) return;
        if (sVisitS == null) { sVisitS = new GUIStyle(sLbl) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true }; }
        var r = new Rect(W / 2 - 130, top0 + 54, 260, 70); guiRects.Add(r);
        GUI.Box(r, GUIContent.none, sBox);
        GUI.Label(new Rect(r.x, r.y + 4, r.width, 24), "Zu Besuch bei " + visitName, sVisitS);
        if (GUI.Button(new Rect(r.x + 40, r.y + 32, r.width - 80, 32), "Zurück zu meinem Hof", sBtn)) EndVisit3D();
    }

    // =====================================================================
    // Bild für Bild
    // =====================================================================
    void UpdatePlusWorld()
    {
        UpdateStream(); UpdateKid(); UpdateClass(); UpdateDecoFx();
        if (wagonT != null && wagonShown != S.wagonValue && S.wagonValue / 300 != wagonShown / 300) BuildWagon();
        if (nbShown != Today() && plusRoot != null) BuildNeighbors();
        if (kidT == null && S.lv >= 2 && plusRoot != null && Time.frameCount % 120 == 0) SpawnKid();
        if (classT != null) { var m = classT.Find("Marke"); if (m != null) m.localPosition = new Vector3(12.9f, 1.1f + Mathf.Sin(Time.time * 3f) * 0.06f, 9.4f); }
    }
}
