using System;
using System.Collections.Generic;
using UnityEngine;

/// Komfort und Spielgefühl: Wischen zum Säen/Ernten, fliegende Waren-Symbole, Fertig-Blasen,
/// Minikarte mit Übersicht, Konfetti und Feiern, Einführung mit Oma Hilde, Hofzeitung,
/// Tagebuch, Geräusche, Vibration, Erinnerungen, Lichtstimmung, Glühwürmchen, Bienen,
/// Nachtbesucher, Sprechblasen, Hoftor mit Namen und Einstellungen.
public partial class Farm
{
    // =====================================================================
    // Einstellungen (auf dem Gerät gespeichert)
    // =====================================================================
    float uiScaleV = 1f; bool leftV, soundV = true, vibeV = true, fxV = true, mapV = true, notifyV = true;
    float UiScale { get { return uiScaleV; } }
    bool LeftHand { get { return leftV; } }
    bool sideMore;
    void LoadSettings()
    {
        uiScaleV = PlayerPrefs.GetFloat("sh_ui", 1f);
        leftV = PlayerPrefs.GetInt("sh_left", 0) == 1;
        soundV = PlayerPrefs.GetInt("sh_snd", 1) == 1;
        vibeV = PlayerPrefs.GetInt("sh_vib", 1) == 1;
        fxV = PlayerPrefs.GetInt("sh_fx", 1) == 1;
        mapV = PlayerPrefs.GetInt("sh_map", 1) == 1;
        notifyV = PlayerPrefs.GetInt("sh_notify", 1) == 1;
    }
    void SaveSettings()
    {
        PlayerPrefs.SetFloat("sh_ui", uiScaleV); PlayerPrefs.SetInt("sh_left", leftV ? 1 : 0); PlayerPrefs.SetInt("sh_snd", soundV ? 1 : 0);
        PlayerPrefs.SetInt("sh_vib", vibeV ? 1 : 0); PlayerPrefs.SetInt("sh_fx", fxV ? 1 : 0); PlayerPrefs.SetInt("sh_map", mapV ? 1 : 0);
        PlayerPrefs.SetInt("sh_notify", notifyV ? 1 : 0); PlayerPrefs.Save();
    }
    bool Toggle(string label, bool on)
    {
        if (GUILayout.Button((on ? "● " : "○ ") + label, on ? sBtn : sBtnSec, GUILayout.Height(42))) { Sfx("click"); return !on; }
        return on;
    }
    void OptionsTab()
    {
        GUILayout.Label("<b>Name deines Hofs</b> (steht am Hoftor)", sLbl);
        string nn = GUILayout.TextField(S.farmName, 20, GUILayout.Height(40));
        if (nn != S.farmName) { S.farmName = nn; Save(); }
        GUILayout.Space(8);
        GUILayout.Label("<b>Schriftgröße</b>", sLbl);
        GUILayout.BeginHorizontal();
        string[] sz = { "Klein", "Normal", "Groß", "Sehr groß" }; float[] sv = { 0.85f, 1f, 1.15f, 1.3f };
        for (int i = 0; i < 4; i++)
            if (GUILayout.Button(sz[i], Mathf.Abs(uiScaleV - sv[i]) < 0.01f ? sBtn : sBtnSec, GUILayout.Height(38))) { uiScaleV = sv[i]; SaveSettings(); }
        GUILayout.EndHorizontal();
        GUILayout.Space(6);
        bool o;
        o = Toggle("Linkshänder: Knöpfe links", leftV); if (o != leftV) { leftV = o; SaveSettings(); }
        o = Toggle("Geräusche und Hof-Klänge", soundV); if (o != soundV) { soundV = o; SaveSettings(); if (!soundV && ambSrc != null) ambSrc.Stop(); }
        o = Toggle("Vibration beim Antippen", vibeV); if (o != vibeV) { vibeV = o; SaveSettings(); Vibe(); }
        o = Toggle("Effekte (Konfetti, fliegende Waren)", fxV); if (o != fxV) { fxV = o; SaveSettings(); }
        o = Toggle("Minikarte", mapV); if (o != mapV) { mapV = o; SaveSettings(); }
        o = Toggle("Erinnerungen aufs Handy", notifyV); if (o != notifyV) { notifyV = o; SaveSettings(); if (notifyV) AskNotifyPermission(); }
        GUILayout.Space(6);
        if (GUILayout.Button("Einführung mit Oma Hilde neu starten", sBtnSec, GUILayout.Height(40))) { S.tut = 0; Save(); panel = ""; }
        CloudOptions();
        GUILayout.Label("<size=12>Tipp: Halte den Finger kurz auf einem Feld und wische dann über weitere Felder – so säst oder erntest du viele auf einmal.</size>", sLbl);
    }

    // =====================================================================
    // Start, Takt, Bild für Bild
    // =====================================================================
    Transform comfortRoot;
    int lastLv, lastProds, lastAreas, lastStory, lastTrophy, lastChests; long lastCoins;
    void StartComfort()
    {
        LoadSettings();
        if (S.diary == null) S.diary = new List<string>();
        if (S.miles == null) S.miles = new List<string>();
        if (S.farmName == null) S.farmName = "";
        if (S.tut == 0 && (S.lv >= 3 || Stat("orders") >= 1)) S.tut = 99;      // erfahrene Spieler brauchen keine Einführung
        if (S.diary.Count == 0) Diary("Der Sonnenhof gehört jetzt dir. Oma Hilde ist stolz!");
        lastLv = S.lv; lastProds = S.prods.Count; lastAreas = OwnedAreas(); lastStory = S.story; lastTrophy = Stat("trophy"); lastChests = Stat("chests"); lastCoins = S.coins;
        if (cam != null && cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        BuildSounds();
        if (world != null)
        {
            comfortRoot = new GameObject("Komfort").transform; comfortRoot.SetParent(world, false);
            BuildGate();
            BuildNightLights();
            BuildNightAnimals();
        }
        NotifyPause(false);
        if (notifyV && PlayerPrefs.GetInt("sh_notify_asked", 0) == 0) { PlayerPrefs.SetInt("sh_notify_asked", 1); AskNotifyPermission(); }
        StartCloud();
    }
    float comfortTick;
    void TickComfort()
    {
        if (Time.time < comfortTick) return;
        comfortTick = Time.time + 1f;
        CheckMilestones();
        UpdateLighting();
        TickPuddles();
    }
    void UpdateComfort()
    {
        if (S == null) return;
        if (S.coins > lastCoins && Time.time > 1f) { long d = S.coins - lastCoins; FlyCoins((int)Mathf.Min(d, int.MaxValue)); Sfx("coin"); }
        lastCoins = S.coins;
        // Leiste oben beim Verschieben ausblenden
        bool panning = Input.touchCount > 0 && moved && !swActive;
        barAlpha = Mathf.MoveTowards(barAlpha, panning ? 0.3f : 1f, Time.deltaTime * 4f);
        UpdateCloud();
        UpdateBees(); UpdateNightAnimals(); UpdateAmbient(); UpdateBubbleTalk(); UpdateParticles();
    }
    float barAlpha = 1f;
    float BarAlpha { get { return barAlpha; } }

    // =====================================================================
    // Wischen: Finger kurz halten, dann über Felder wischen
    // =====================================================================
    int swCand = -1; float swT; bool swActive; readonly HashSet<int> swDone = new HashSet<int>();
    int FieldAt(Vector2 sp)
    {
        RaycastHit hit;
        if (Physics.Raycast(cam.ScreenPointToRay(sp), out hit, 300f))
        {
            var c = hit.collider.GetComponentInParent<Clickable>();
            if (c != null && c.kind == "field") return c.idx;
        }
        return -1;
    }
    void SwipeBegin(Vector2 p)
    {
        swActive = false; swDone.Clear(); swCand = -1;
        if (panel != "" || placing != null || OverGui(p)) return;
        swCand = FieldAt(p); swT = Time.time;
    }
    bool SwipeMove(Vector2 p)
    {
        if (swActive)
        {
            int f = FieldAt(p);
            if (f >= 0 && !swDone.Contains(f)) { swDone.Add(f); lastTapScreen = p; lastTapTime = Time.time; Act("field", f); Sfx("pop"); }
            return true;
        }
        if (swCand < 0) return false;
        if ((p - downPos).magnitude > 14f) { swCand = -1; return false; }
        if (Time.time - swT > 0.3f)
        {
            swActive = true; moved = true; swDone.Add(swCand); lastTapScreen = p; lastTapTime = Time.time;
            Vibe(); Act("field", swCand); Sfx("pop");
            return true;
        }
        return false;
    }
    bool SwipeEnd() { bool was = swActive; swActive = false; swCand = -1; swDone.Clear(); return was; }

    // =====================================================================
    // Waren-Symbole (gezeichnet)
    // =====================================================================
    readonly Dictionary<string, Texture2D> goodIcons = new Dictionary<string, Texture2D>();
    Texture2D GoodIcon(string k)
    {
        Texture2D t;
        if (goodIcons.TryGetValue(k, out t) && t != null) return t;
        const int n = 48; t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int yy = 0; yy < n; yy++) for (int xx = 0; xx < n; xx++)
        {
            float x = xx + 0.5f - 24f, y = (n - yy - 0.5f) - 24f;   // y nach unten
            float d = Mathf.Sqrt(x * x + y * y);
            Color c = Color.clear;
            switch (k)
            {
                case "wheat": case "corn":
                    if (k == "corn") { float ex = x / 8f, ey = y / 17f; if (ex * ex + ey * ey < 1f) c = ((int)(x + 40) / 3 + (int)(y + 40) / 3) % 2 == 0 ? C("#f6c932") : C("#e8b020"); if (Mathf.Abs(x + 7 + y * 0.25f) < 3f && y > -4 && y < 20) c = C("#5aa832"); if (Mathf.Abs(x - 7 - y * 0.25f) < 3f && y > -2 && y < 20) c = C("#4f9a2a"); }
                    else { for (int s = -1; s <= 1; s++) { float sx = s * 7f; if (Mathf.Abs(x - sx - y * 0.1f * s) < 1.4f && y > -2 && y < 21) c = C("#b8903a"); for (int g = 0; g < 4; g++) { float gy = -18 + g * 4.5f; float ex = (x - sx - (g % 2 == 0 ? -2.2f : 2.2f)) / 2.6f, ey = (y - gy) / 3.6f; if (ex * ex + ey * ey < 1f) c = C("#e8b830"); } } }
                    break;
                case "carrot":
                    if (y > -10 && y < 20 && Mathf.Abs(x) < (20 - y) * 0.3f) c = C("#f07a24");
                    if (y > -10 && y < 20 && Mathf.Abs(x) < (20 - y) * 0.3f && ((int)(y + 40) % 7 == 0)) c = C("#d0601a");
                    if (y <= -10 && y > -21 && (Mathf.Abs(x - (y + 10) * 0.3f) < 2f || Mathf.Abs(x + (y + 10) * 0.3f) < 2f || Mathf.Abs(x) < 2f)) c = C("#4aa02c");
                    break;
                case "egg":
                    { float ex = x / 13f, ey = (y - 2) / (y < 2 ? 19f : 15f); if (ex * ex + ey * ey < 1f) c = (x < -3 && y < -4) ? C("#ffffff") : C("#f6ead4"); }
                    break;
                case "milk": case "juice":
                    { string body = k == "milk" ? "#ffffff" : "#e8a030", cap = k == "milk" ? "#3a8fe0" : "#4aa02c";
                      if (Mathf.Abs(x) < 10 && y > -6 && y < 20) c = C(body); if (Mathf.Abs(x) < 10 - (-6 - y) * 0.6f && y > -14 && y <= -6) c = C(body);
                      if (Mathf.Abs(x) < 5 && y > -20 && y <= -14) c = C(cap); if (Mathf.Abs(x) < 10 && y > 2 && y < 10) c = k == "milk" ? C("#dfe8f2") : C("#ffffff");
                      if (Mathf.Abs(x) < 10 && Mathf.Abs(x) > 8.4f && y > -6 && y < 20) c = C("#c8c0b0"); }
                    break;
                case "cfeed": case "kfeed": case "wool": case "fabric":
                    if (k == "wool") { if (d < 18) c = C("#f3f0ea"); if (d < 18 && Mathf.Abs(Mathf.Sin((x + y) * 0.45f)) < 0.18f) c = C("#d8d0c4"); }
                    else if (k == "fabric") { if (Mathf.Abs(x) < 18 && Mathf.Abs(y) < 10) c = C("#8a5fd1"); if (Mathf.Abs(x) < 18 && Mathf.Abs(y) < 10 && (int)(x + 40) % 6 < 2) c = C("#a07ce0"); float e2 = (x - 18) / 4f, f2 = y / 10f; if (e2 * e2 + f2 * f2 < 1f) c = C("#6b45b0"); }
                    else { float w = 15 - Mathf.Max(0, -y - 8) * 0.8f; if (Mathf.Abs(x) < w && y > -18 && y < 20) c = C("#d8c08a"); if (Mathf.Abs(y + 12) < 2 && Mathf.Abs(x) < 9) c = C("#8a6a3a"); if (d < 6 && y > 2) c = C(k == "cfeed" ? "#f0c030" : "#5aa832"); }
                    break;
                case "bread":
                    { float ex = x / 20f, ey = (y - 3) / 13f; if (ex * ex + ey * ey < 1f && y < 12) c = C("#c8843a"); if (ex * ex + ey * ey < 1f && y < 12 && Mathf.Abs(Mathf.Sin(x * 0.35f)) < 0.15f && y < 0) c = C("#f0c890"); if (y >= 12 && y < 16 && Mathf.Abs(x) < 18) c = C("#a86a2a"); }
                    break;
                case "cream": case "honey": case "jam":
                    { string fill = k == "cream" ? "#fffaf0" : k == "honey" ? "#f0a820" : "#c82838";
                      if (Mathf.Abs(x) < 13 && y > -10 && y < 19) c = C(fill); if (Mathf.Abs(x) < 15 && y > -17 && y <= -10) c = k == "cream" ? C("#3a8fe0") : C("#e8d8b8");
                      if (Mathf.Abs(x) < 13 && Mathf.Abs(x) > 11 && y > -10 && y < 19) c = C("#d8e8f0"); if (x > -9 && x < -5 && y > -6 && y < 12) c = Color.Lerp(C(fill), Color.white, 0.5f); }
                    break;
                case "cheese":
                    if (y > -8 && y < 14 && x > -20 && x < 20 && y > -8 + (x + 20) * 0.0f) { if (y > 14 - (x + 20) * 0.55f || y > -8) c = C("#f6c932"); }
                    if (y <= -8 && y > -14 && x > -20 + (-8 - y) * 2.5f && x < 20) c = C("#ffdb6e");
                    foreach (var h in new[] { new Vector3(-8, 2, 3.5f), new Vector3(6, 6, 2.5f), new Vector3(10, -2, 2f), new Vector3(-2, 10, 2f) })
                        if (Mathf.Sqrt((x - h.x) * (x - h.x) + (y - h.y) * (y - h.y)) < h.z && c.a > 0) c = C("#d8a020");
                    break;
                case "apple": case "tomato": case "strawberry":
                    if (k == "strawberry") { if (y > -12 && y < 20 && Mathf.Abs(x) < 15 - (y + 12) * 0.42f) { c = C("#d6202a"); if (((int)(x + 40) % 6 == 0) && ((int)(y + 40) % 6 == 0)) c = C("#ffe08a"); } if (y <= -12 && y > -19 && Mathf.Abs(x) < 12 - (-12 - y)) c = C("#3a8a2a"); }
                    else { float ex = x / 18f, ey = (y - 2) / 16f; if (ex * ex + ey * ey < 1f) c = k == "apple" ? C("#d6302a") : C("#e8402a"); if (c.a > 0 && x < -6 && y < -4) c = Color.Lerp(c, Color.white, 0.35f);
                      if (k == "apple") { if (Mathf.Abs(x - 1) < 1.5f && y > -21 && y < -12) c = C("#6b4424"); float lx = (x - 7) / 6f, ly = (y + 16) / 3f; if (lx * lx + ly * ly < 1f) c = C("#4aa02c"); }
                      else if (y < -11 && y > -18 && Mathf.Abs(x) < 9 && Mathf.Abs(Mathf.Sin(Mathf.Atan2(y + 14, x) * 5f)) > 0.3f) c = C("#3a8a2a"); }
                    break;
                case "pumpkin":
                    { float ex = x / 21f, ey = (y - 3) / 15f; if (ex * ex + ey * ey < 1f) c = Mathf.Abs(Mathf.Sin(x * 0.28f)) < 0.2f ? C("#d0601a") : C("#f08a2a"); if (Mathf.Abs(x) < 2.5f && y > -18 && y < -10) c = C("#5a7a2a"); }
                    break;
                case "cake":
                    if (Mathf.Abs(x) < 18 && y > -6 && y < 16) c = y < 0 ? C("#ffd1dc") : C("#f0c890");
                    if (Mathf.Abs(x) < 18 && y > 4 && y < 7) c = C("#ffffff");
                    if (Mathf.Abs(x) < 20 && y >= 16 && y < 19) c = C("#d8d8d8");
                    if (Mathf.Sqrt(x * x + (y + 11) * (y + 11)) < 4.5f) c = C("#d6202a");
                    if (Mathf.Abs(x) < 18 && y > -6 && y < -2 && Mathf.Abs(Mathf.Sin(x * 0.5f)) > 0.6f) c = C("#ffffff");
                    break;
                case "skewer":
                    if (Mathf.Abs(x + y) < 1.6f && Mathf.Abs(x) < 20) c = C("#a8784a");
                    for (int b = 0; b < 4; b++) { float bx = -12 + b * 8f; if (Mathf.Sqrt((x - bx) * (x - bx) + (y + bx) * (y + bx)) < 5f) c = C(new[] { "#e8402a", "#f6c932", "#4aa02c", "#f07a24" }[b]); }
                    break;
                case "fish": case "smoked":
                    { float ex = x / 15f, ey = y / 8.5f; string col = k == "fish" ? "#6b9ac8" : "#a86a2a";
                      if (ex * ex + ey * ey < 1f) c = C(col); if (x > 12 && x < 22 && Mathf.Abs(y) < (x - 12) * 0.9f) c = C(col);
                      if (ex * ex + ey * ey < 1f && y > 3) c = k == "fish" ? C("#c8dcef") : C("#d8a060"); if (Mathf.Sqrt((x + 9) * (x + 9) + (y + 2) * (y + 2)) < 2f) c = C("#1a1a1a"); }
                    break;
                case "ore": case "coal":
                    { float r = 16f + Mathf.Sin(Mathf.Atan2(y, x) * 5f) * 3f; if (d < r) c = C(k == "ore" ? "#8d867c" : "#2a2a30");
                      if (k == "ore" && d < r && (Mathf.Sqrt((x - 5) * (x - 5) + (y + 3) * (y + 3)) < 3.5f || Mathf.Sqrt((x + 6) * (x + 6) + (y - 5) * (y - 5)) < 3f)) c = C("#e08a3a");
                      if (k == "coal" && d < r && x < -4 && y < -4) c = C("#5a5a64"); }
                    break;
                case "gem":
                    if (y > -16 && y < -4 && Mathf.Abs(x) < 18 - (-4 - y) * 0.5f) c = C("#7fd8f0");
                    if (y >= -4 && y < 20 && Mathf.Abs(x) < 18 - (y + 4) * 0.75f) c = C("#3ab0d8");
                    if (c.a > 0 && x < -2 && y < 0) c = Color.Lerp(c, Color.white, 0.45f);
                    break;
                case "tool":
                    if (Mathf.Abs(x - y) < 2.2f && x > -14 && x < 14) c = C("#a8784a");
                    if (Mathf.Abs(x + y + 20) < 6f && x > -20 && x < 2 && y < -6) c = C("#8a8e96");
                    break;
                case "soup": case "stew":
                    if (y > 0 && y < 16 && Mathf.Abs(x) < 20 - y * 0.6f) c = C("#e8e0d0");
                    if (Mathf.Abs(y) < 3 && Mathf.Abs(x) < 20) c = C(k == "soup" ? "#d04a2a" : "#e8902a");
                    if (y > -16 && y < -4 && Mathf.Abs(Mathf.Sin(y * 0.4f) * 3f + x + 6) < 1.3f) c = C("#d8d8d8");
                    if (y > -16 && y < -4 && Mathf.Abs(Mathf.Sin(y * 0.4f) * 3f + x - 6) < 1.3f) c = C("#d8d8d8");
                    break;
                default:
                    if (d < 16) c = C("#c8a060");
                    break;
            }
            if (c.a > 0f) { float edge = 22.5f - d; if (edge < 1f) c.a *= Mathf.Clamp01(edge); }
            t.SetPixel(xx, yy, c);
        }
        t.Apply(); goodIcons[k] = t; return t;
    }

    // =====================================================================
    // Fliegende Symbole, Tipp-Ringe, Konfetti, Banner
    // =====================================================================
    class Flyer { public Texture2D tex; public Vector2 a, b; public float t0, dur; public string label; }
    readonly List<Flyer> flyers = new List<Flyer>();
    class Floater { public string text; public Vector2 p; public float t0; }
    readonly List<Floater> floaters = new List<Floater>();
    class Ring { public Vector2 p; public float t0; }
    readonly List<Ring> rings = new List<Ring>();
    class Confetto { public Vector2 p, v; public Color c; public float rot, vr, t0; }
    readonly List<Confetto> confetti = new List<Confetto>();
    Vector2 lastTapScreen; float lastTapTime = -10f;
    string bannerText = ""; float bannerT;
    Texture2D whiteT; Texture2D White { get { if (whiteT == null) whiteT = Tex(Color.white); return whiteT; } }
    Vector2 GuiPos(Vector2 screen) { float u = Ui(); return new Vector2(screen.x / u, (Screen.height - screen.y) / u); }
    Vector2 FromPoint()
    {
        float u = Ui();
        if (Time.time - lastTapTime < 1.5f) return GuiPos(lastTapScreen);
        return new Vector2(Screen.width / u / 2f, Screen.height / u / 2f);
    }
    void OnGained(string k, int n)
    {
        if (!fxV || flyers.Count > 14) return;
        flyers.Add(new Flyer { tex = GoodIcon(k), a = FromPoint(), b = pillBarnR.center, t0 = Time.time, dur = 0.75f });
        floaters.Add(new Floater { text = "+" + n + " " + (NAME.ContainsKey(k) ? NAME[k] : k), p = FromPoint() + new Vector2(0, -20), t0 = Time.time });
    }
    void FlyCoins(int d)
    {
        if (!fxV || flyers.Count > 14 || tCoin == null) return;
        var a = FromPoint();
        for (int i = 0; i < Mathf.Min(4, 1 + d / 25); i++)
            flyers.Add(new Flyer { tex = tCoin, a = a + new Vector2(i * 9 - 12, i * 5), b = pillCoinR.center, t0 = Time.time + i * 0.07f, dur = 0.7f });
        floaters.Add(new Floater { text = "<color=#ffd23f>+" + d + "</color>", p = a + new Vector2(0, -40), t0 = Time.time });
    }
    void TapFx(Vector2 sp)
    {
        lastTapScreen = sp; lastTapTime = Time.time;
        rings.Add(new Ring { p = GuiPos(sp), t0 = Time.time });
        Vibe(); Sfx("click");
    }
    void Celebrate(string text, bool big)
    {
        bannerText = text; bannerT = Time.time;
        Sfx(big ? "fanfare" : "coin"); Vibe();
        if (!fxV) return;
        float u = Ui(); float W = Screen.width / u;
        string[] cols = { "#e5413a", "#ffc93a", "#4aa02c", "#3a8fe0", "#8a5fd1", "#ff8a3d" };
        int count = big ? 90 : 40;
        for (int i = 0; i < count; i++)
            confetti.Add(new Confetto { p = new Vector2(UnityEngine.Random.Range(0f, W), UnityEngine.Random.Range(-60f, 0f)), v = new Vector2(UnityEngine.Random.Range(-40f, 40f), UnityEngine.Random.Range(60f, 220f)), c = C(cols[i % cols.Length]), rot = UnityEngine.Random.Range(0f, 360f), vr = UnityEngine.Random.Range(-300f, 300f), t0 = Time.time });
    }
    void UpdateParticles()
    {
        float dt = Time.deltaTime;
        for (int i = confetti.Count - 1; i >= 0; i--)
        {
            var c = confetti[i]; c.v.y += 160f * dt; c.v.x += Mathf.Sin(Time.time * 3f + i) * 30f * dt; c.p += c.v * dt; c.rot += c.vr * dt;
            if (Time.time - c.t0 > 4f) confetti.RemoveAt(i);
        }
        flyers.RemoveAll(f => Time.time > f.t0 + f.dur);
        floaters.RemoveAll(f => Time.time > f.t0 + 1.2f);
        rings.RemoveAll(r => Time.time > r.t0 + 0.45f);
    }
    GUIStyle sFloatS, sBannerS;
    void DrawEffects(float W, float H)
    {
        if (sFloatS == null)
        {
            sFloatS = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true, clipping = TextClipping.Overflow };
            sFloatS.normal.textColor = Color.white;
            sBannerS = new GUIStyle(sFloatS) { fontSize = 34 };
        }
        foreach (var r in rings)
        {
            float k = (Time.time - r.t0) / 0.45f, s = 16f + k * 50f;
            GUI.color = new Color(1f, 1f, 1f, 0.6f * (1f - k));
            GUI.DrawTexture(new Rect(r.p.x - s / 2, r.p.y - s / 2, s, s), RingTex);
        }
        GUI.color = Color.white;
        foreach (var f in flyers)
        {
            float k = (Time.time - f.t0) / f.dur; if (k < 0) continue;
            float e = k * k * (3f - 2f * k);
            var p = Vector2.Lerp(f.a, f.b, e) + new Vector2(0, -Mathf.Sin(k * Mathf.PI) * 70f);
            float s = Mathf.Lerp(34f, 22f, k);
            GUI.DrawTexture(new Rect(p.x - s / 2, p.y - s / 2, s, s), f.tex);
        }
        foreach (var f in floaters)
        {
            float k = (Time.time - f.t0) / 1.2f;
            var p = f.p + new Vector2(0, -k * 40f);
            GUI.color = new Color(0, 0, 0, 0.6f * (1f - k)); GUI.Label(new Rect(p.x - 99, p.y - 11, 200, 24), f.text, sFloatS);
            GUI.color = new Color(1, 1, 1, 1f - k); GUI.Label(new Rect(p.x - 100, p.y - 12, 200, 24), f.text, sFloatS);
        }
        GUI.color = Color.white;
        var baseM = GUI.matrix;
        foreach (var c in confetti)
        {
            GUI.color = c.c;
            GUI.matrix = baseM * Matrix4x4.TRS(c.p, Quaternion.Euler(0, 0, c.rot), Vector3.one);
            GUI.DrawTexture(new Rect(-4, -2.5f, 8, 5), White);
        }
        GUI.matrix = baseM; GUI.color = Color.white;
        if (bannerText != "" && Time.time - bannerT < 2.4f)
        {
            float k = (Time.time - bannerT);
            float sc = k < 0.25f ? Mathf.Lerp(0.3f, 1.1f, k / 0.25f) : k < 0.4f ? Mathf.Lerp(1.1f, 1f, (k - 0.25f) / 0.15f) : 1f;
            float a = k > 1.9f ? 1f - (k - 1.9f) / 0.5f : 1f;
            var ctr = new Vector2(W / 2f, H * 0.36f);
            GUI.matrix = baseM * Matrix4x4.TRS(ctr, Quaternion.identity, new Vector3(sc, sc, 1)) * Matrix4x4.TRS(-ctr, Quaternion.identity, Vector3.one);
            GUI.color = new Color(0.35f, 0.2f, 0.05f, 0.8f * a); GUI.Label(new Rect(ctr.x - 198, ctr.y - 28, 400, 60), bannerText, sBannerS);
            GUI.color = new Color(1f, 0.86f, 0.3f, a); GUI.Label(new Rect(ctr.x - 200, ctr.y - 30, 400, 60), bannerText, sBannerS);
            GUI.matrix = baseM; GUI.color = Color.white;
        }
    }
    Texture2D ringT; Texture2D RingTex { get { if (ringT == null) ringT = CircleTex(64, Color.clear, Color.white, 0.12f); return ringT; } }
    Texture2D bubbleT; Texture2D BubbleTex { get { if (bubbleT == null) bubbleT = CircleTex(64, new Color(1f, 0.99f, 0.95f, 0.96f), C("#c9a15a"), 0.09f); return bubbleT; } }
    Texture2D glowT; Texture2D GlowTex { get { if (glowT == null) { glowT = new Texture2D(32, 32, TextureFormat.RGBA32, false); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16, 16)) / 16f; glowT.SetPixel(x, y, new Color(1f, 0.95f, 0.5f, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d))); } glowT.Apply(); } return glowT; } }
    Texture2D CircleTex(int n, Color fill, Color rim, float rimW)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        float r = n / 2f;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
            Color c = d > 1f - rimW ? rim : fill;
            c.a *= Mathf.Clamp01((1f - d) * r);
            t.SetPixel(x, y, c);
        }
        t.Apply(); return t;
    }

    // =====================================================================
    // Fertig-Blasen über Gebäuden und Ställen (antippen = einsammeln)
    // =====================================================================
    bool ScreenOf(Vector3 world, out Vector2 g)
    {
        g = Vector2.zero;
        if (cam == null) return false;
        var sp = cam.WorldToScreenPoint(world);
        if (sp.z <= 0.3f) return false;
        g = GuiPos(new Vector2(sp.x, sp.y)); return true;
    }
    void Bubble(Vector3 w, string good, string kind, int idx)
    {
        Vector2 g;
        if (!ScreenOf(w, out g)) return;
        float bob = Mathf.Sin(Time.time * 3f + w.x) * 3f, s = 40f;
        var r = new Rect(g.x - s / 2, g.y - s / 2 + bob, s, s);
        guiRects.Add(r);
        GUI.DrawTexture(r, BubbleTex);
        GUI.DrawTexture(new Rect(r.x + 7, r.y + 7, s - 14, s - 14), GoodIcon(good));
        if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { lastTapScreen = new Vector2(r.center.x * Ui(), Screen.height - r.center.y * Ui()); lastTapTime = Time.time; Sfx("pop"); Vibe(); Act(kind, idx); }
    }
    void DrawBubbles()
    {
        long t = Now();
        var mj = S.mill.Find(j => j.e <= t); if (mj != null) Bubble(new Vector3(11f, 2.3f, 11f), mj.o, "mill", 0);
        var bj = S.bakery.Find(j => j.e <= t); if (bj != null) Bubble(new Vector3(13f, 2.3f, 11f), bj.o, "bakery", 0);
        if (S.dairy) { var dj = S.dairyQ.Find(j => j.e <= t); if (dj != null) Bubble(new Vector3(7f, 2.3f, 15f), dj.o, "dairy", 0); }
        for (int i = 0; i < S.prods.Count; i++)
        {
            var p = S.prods[i]; var d = BDefOf(p.id); if (d == null) continue;
            var j = p.q.Find(x => x.e <= t); if (j != null) Bubble(new Vector3(d.lot.x, 2.4f, d.lot.y), j.o, "prod", i);
        }
        if (S.animals.Exists(a => a.k == "chicken" && a.e > 0 && t >= a.e)) Bubble(new Vector3(7.5f, 1.4f, 11.5f), "egg", "coop", 0);
        if (S.pasture && S.animals.Exists(a => a.k == "cow" && a.e > 0 && t >= a.e)) Bubble(new Vector3(16f, 1.6f, 13f), "milk", "pasture", 0);
    }

    // =====================================================================
    // Minikarte und Übersicht
    // =====================================================================
    bool overview; float ovDist; Vector3 ovTarget; float ovYaw;
    void DrawMinimap(float W, float y)
    {
        if (!mapV) return;
        float w = 112f, h = 92f;
        float x = LeftHand ? W - 8 - w : 8;
        var r = new Rect(x, y, w, h + 30);
        guiRects.Add(r);
        GUI.color = new Color(1, 1, 1, BarAlpha);
        GUI.Box(r, GUIContent.none, sPill);
        var m = new Rect(x + 6, y + 6, w - 12, h - 10);
        Func<float, float, Vector2> P = (wx, wz) => new Vector2(m.x + (wx + 2f) / 32f * m.width, m.y + (26f - wz) / 26f * m.height);
        Action<float, float, float, float, Color> Fill = (x0, z0, x1, z1, col) =>
        {
            var a = P(x0, z1); var b = P(x1, z0);
            GUI.color = new Color(col.r, col.g, col.b, col.a * BarAlpha);
            GUI.DrawTexture(new Rect(a.x, a.y, b.x - a.x, b.y - a.y), White);
        };
        bool winter = Season() == 0;
        Fill(-2, 0, 30, 26, winter ? C("#dfe6ea") : C("#3f7a2a"));
        Fill(24, 0, 30, 26, C("#2f95c8"));
        for (int i = 0; i < AREAS.Length; i++) if (!AreaOwned(i)) Fill(AREAS[i].r.xMin, AREAS[i].r.yMin, AREAS[i].r.xMax, AREAS[i].r.yMax, winter ? C("#b8c8b0") : C("#2a5a1e"));
        Fill(6, 6, 18, 18, winter ? C("#eef2f4") : C("#5a9a3a"));
        long t = Now();
        foreach (var f in S.fields) Fill(f.x + 0.1f, f.y + 0.1f, f.x + 0.9f, f.y + 0.9f, f.c == "" ? C("#7a4a26") : t >= f.e ? C("#f0c44a") : C("#6ccf45"));
        Fill(6, 6, 8.5f, 8.4f, C("#4f7fc4")); Fill(10, 6, 12.8f, 8.8f, C("#c8402f")); Fill(10, 10, 14, 11.8f, C("#c4583a"));
        foreach (var p in S.prods) { var d = BDefOf(p.id); if (d != null) Fill(d.lot.x - 0.9f, d.lot.y - 0.9f, d.lot.x + 0.9f, d.lot.y + 0.9f, C(d.roof)); }
        float blink = 0.6f + 0.4f * Mathf.Sin(Time.time * 6f);
        Action<float, float, Color, float> Dot = (wx, wz, col, s) => { var q = P(wx, wz); GUI.color = new Color(col.r, col.g, col.b, BarAlpha); GUI.DrawTexture(new Rect(q.x - s / 2, q.y - s / 2, s, s), RingFill); };
        foreach (var c in S.chests) Dot(c.x, c.z, C("#ffc42e"), 6f * blink + 2f);
        if (guestT != null) Dot(guestT.localPosition.x, guestT.localPosition.z, C("#8a5fd1"), 7f);
        if (TraderHere()) Dot(17.2f, 10.6f, C("#8a5fd1"), 7f);
        if (petT != null) Dot(petT.localPosition.x, petT.localPosition.z, C("#a8743e"), 5f);
        if (ShipHere() && S.lv >= 4) Dot(28.2f, 12f, C("#ffffff"), 7f);
        Dot(target.x, target.z, Color.white, 9f);
        Dot(target.x, target.z, C("#e5413a"), 5f);
        GUI.color = Color.white;
        // Antippen auf der Karte springt dorthin
        if (GUI.Button(m, GUIContent.none, GUIStyle.none))
        {
            var mp = Event.current.mousePosition;
            target = new Vector3(Mathf.Clamp((mp.x - m.x) / m.width * 32f - 2f, 2f, 29f), 0, Mathf.Clamp(26f - (mp.y - m.y) / m.height * 26f, 2f, 24f));
            UpdateCam(); Sfx("click");
        }
        var ob = new Rect(x + 6, y + h - 2, w - 12, 26);
        if (GUI.Button(ob, overview ? "<size=11>Zurück</size>" : "<size=11>Übersicht</size>", sBarBtn))
        {
            Sfx("click");
            if (!overview) { ovDist = dist; ovTarget = target; ovYaw = yaw; overview = true; StartCoroutine(CamTo(new Vector3(13f, 0, 12f), 40f, yaw)); }
            else { overview = false; StartCoroutine(CamTo(ovTarget, ovDist, ovYaw)); }
        }
        GUI.color = Color.white;
    }
    Texture2D ringFillT; Texture2D RingFill { get { if (ringFillT == null) ringFillT = CircleTex(16, Color.white, Color.white, 0f); return ringFillT; } }
    System.Collections.IEnumerator CamTo(Vector3 tg, float d, float yw)
    {
        Vector3 t0 = target; float d0 = dist, y0 = yaw;
        for (float k = 0; k < 1f; k += Time.deltaTime / 0.8f)
        {
            float e = k * k * (3f - 2f * k);
            target = Vector3.Lerp(t0, tg, e); dist = Mathf.Lerp(d0, d, e); yaw = Mathf.LerpAngle(y0, yw, e); UpdateCam();
            yield return null;
        }
        target = tg; dist = d; yaw = yw; UpdateCam();
    }

    // =====================================================================
    // Einführung mit Oma Hilde
    // =====================================================================
    static readonly string[] TUT = {
        "Willkommen auf dem Sonnenhof! Tippe auf ein leeres Feld, um Weizen zu säen.",
        "Prima! Wenn der Weizen golden ist, tippe das Feld an, um zu ernten. Tipp: Finger halten und über mehrere Felder wischen!",
        "Mach Hühnerfutter: Tippe auf die Futtermühle und stelle Futter her.",
        "Bring das Futter in den Hühnerstall – tippe den Stall an. Bald legen die Hühner Eier.",
        "Jetzt backen wir! Tippe auf die Bäckerei und backe ein Brot.",
        "Zum Schluss: Liefere einen Auftrag an der Auftragstafel.",
    };
    bool TutDone(int step)
    {
        switch (step)
        {
            case 0: return S.fields.Exists(f => f.c != "") || Stat("got:wheat") > 8;
            case 1: return Stat("got:wheat") >= 2;
            case 2: return Stat("got:cfeed") > 0;
            case 3: return Stat("got:egg") > 0 || S.animals.Exists(a => a.k == "chicken" && a.e > 0);
            case 4: return Stat("got:bread") > 0 || S.bakery.Count > 0;
            default: return Stat("orders") > 0;
        }
    }
    Vector3 TutTarget(int step)
    {
        long t = Now();
        switch (step)
        {
            case 0: { var f = S.fields.Find(x => x.c == ""); return f != null ? new Vector3(f.x + 0.5f, 0.6f, f.y + 0.5f) : Vector3.zero; }
            case 1: { var f = S.fields.Find(x => x.c != "" && t >= x.e); return f != null ? new Vector3(f.x + 0.5f, 0.8f, f.y + 0.5f) : Vector3.zero; }
            case 2: return new Vector3(11f, 2.0f, 11f);
            case 3: return new Vector3(7.5f, 1.4f, 11.5f);
            case 4: return new Vector3(13f, 2.0f, 11f);
            default: return new Vector3(15f, 1.8f, 6.5f);
        }
    }
    GUIStyle sTutS;
    void DrawTutorial(float W, float H)
    {
        if (S.tut >= TUT.Length) return;
        while (S.tut < TUT.Length && TutDone(S.tut)) { S.tut++; Sfx("coin"); if (S.tut >= TUT.Length) { S.coins += 100; GainXP(10); Celebrate("Geschafft!", true); Diary("Oma Hilde hat dir alles gezeigt – jetzt bist du ein echter Landwirt."); Save(); return; } }
        if (sTutS == null) { sTutS = new GUIStyle(sLbl) { fontSize = 13, wordWrap = true, richText = true }; }
        // Pfeil über dem Ziel
        var tw = TutTarget(S.tut); Vector2 g;
        if (tw != Vector3.zero && ScreenOf(tw, out g))
        {
            if (tWheel == null) MakeWheelTex();
            float bob = Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 10f;
            GUI.DrawTexture(new Rect(g.x - 14, g.y - 46 - bob, 28, 30), tPointer);
        }
        // Karte über der unteren Leiste
        float ch = 74f; var r = new Rect(8, bottomBarY - ch - 8, W - 16, ch);
        guiRects.Add(r);
        GUI.Box(r, GUIContent.none, sBox);
        GUI.DrawTexture(new Rect(r.x + 8, r.y + 9, 50, 50), OmaIcon);
        GUI.Label(new Rect(r.x + 64, r.y + 6, r.width - 110, r.height - 10), "<b>Oma Hilde</b> · " + (S.tut + 1) + "/" + TUT.Length + "\n" + TUT[S.tut], sTutS);
        if (GUI.Button(new Rect(r.xMax - 40, r.y + 6, 32, 28), "<size=11>X</size>", sBtnSec)) { S.tut = 99; Save(); }
    }
    Texture2D omaT;
    Texture2D OmaIcon
    {
        get
        {
            if (omaT != null) return omaT;
            const int n = 64; omaT = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int yy = 0; yy < n; yy++) for (int xx = 0; xx < n; xx++)
            {
                float x = xx + 0.5f - 32, y = (n - yy - 0.5f) - 32, d = Mathf.Sqrt(x * x + y * y);
                Color c = C("#ffe3ec");
                if (d > 29) c = C("#c86bb0");
                float fx = x / 15f, fy = (y - 2) / 17f;
                if (fx * fx + fy * fy < 1f) c = C("#f2c9a8");
                if (y < -8 && Mathf.Sqrt(x * x + (y + 10) * (y + 10)) < 17 && !(fx * fx + fy * fy < 1f)) c = C("#eeeeee");
                if (Mathf.Sqrt(x * x + (y + 21) * (y + 21)) < 7) c = C("#eeeeee");
                if (Mathf.Sqrt((x + 6) * (x + 6) + (y + 1) * (y + 1)) < 2.2f || Mathf.Sqrt((x - 6) * (x - 6) + (y + 1) * (y + 1)) < 2.2f) c = C("#3b2414");
                if ((Mathf.Abs(Mathf.Sqrt((x + 6) * (x + 6) + (y + 1) * (y + 1)) - 4.5f) < 0.7f) || (Mathf.Abs(Mathf.Sqrt((x - 6) * (x - 6) + (y + 1) * (y + 1)) - 4.5f) < 0.7f)) c = C("#8a6a4a");
                if (y > 6 && y < 9 && Mathf.Abs(x) < 6 - (y - 6)) c = C("#c8606a");
                if (Mathf.Sqrt((x + 10) * (x + 10) + (y - 5) * (y - 5)) < 3f || Mathf.Sqrt((x - 10) * (x - 10) + (y - 5) * (y - 5)) < 3f) c = Color.Lerp(c, C("#ff9aaa"), 0.5f);
                if (y > 18 && Mathf.Abs(x) < 26 - (y - 18) && d < 29) c = C("#e05a7a");
                c.a = Mathf.Clamp01(31.5f - d);
                omaT.SetPixel(xx, yy, c);
            }
            omaT.Apply(); return omaT;
        }
    }

    // =====================================================================
    // Hofzeitung mit Tagesaufgabe, Wetterbericht und Tipp
    // =====================================================================
    class PTask { public string stat, text; public int n; public bool needPasture; }
    static readonly PTask[] PAPER = {
        new PTask{ stat="got:wheat", n=30, text="Ernte 30 Weizen" },
        new PTask{ stat="got:bread", n=5, text="Backe 5 Brote" },
        new PTask{ stat="orders", n=3, text="Liefere 3 Aufträge" },
        new PTask{ stat="got:egg", n=10, text="Sammle 10 Eier" },
        new PTask{ stat="got:milk", n=6, text="Melke 6× Milch", needPasture=true },
        new PTask{ stat="got:corn", n=20, text="Ernte 20 Mais" },
        new PTask{ stat="got:cfeed", n=12, text="Stelle 12 Hühnerfutter her" },
    };
    static readonly string[] TIPS = {
        "Halte den Finger kurz auf einem Feld und wische dann – so erntest du viele Felder auf einmal.",
        "Gestreichelte Tiere geben zwei Stunden lang doppelt so viel.",
        "Der Hofladen verkauft deine Waren 25 % teurer als die Scheune.",
        "Bei Regen wachsen die Felder schneller – nach dem Regen gibt es manchmal einen Regenbogen mit doppelter Ernte.",
        "Unter gefällten Bäumen liegen manchmal Schatzkisten.",
        "Die Minikarte oben links zeigt Schatzkisten, Gäste und Händler – antippen springt dorthin.",
        "Gerichte aus der Hofküche machen Felder oder Gebäude eine halbe Stunde lang doppelt so schnell.",
    };
    PTask PaperTask()
    {
        int i = Today() % PAPER.Length;
        if (PAPER[i].needPasture && !S.pasture) i = (i + 1) % PAPER.Length;
        return PAPER[i];
    }
    void CheckPaper() { if (S.paperDay != Today()) { S.paperDay = Today(); S.paperBase = Stat(PaperTask().stat); S.paperDone = false; } }
    bool PaperDone() { CheckPaper(); return S.paperDone; }
    bool PaperPanel()
    {
        if (panel != "paper") return false;
        CheckPaper();
        var task = PaperTask(); int prog = Mathf.Min(task.n, Stat(task.stat) - S.paperBase);
        GUILayout.Label("Sonnenhof-Kurier", sBig);
        var now = DateTime.Now;
        string[] wd = { "Sonntag", "Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag" };
        string[] mo = { "Januar", "Februar", "März", "April", "Mai", "Juni", "Juli", "August", "September", "Oktober", "November", "Dezember" };
        GUILayout.Label("<size=12>" + wd[(int)now.DayOfWeek] + ", " + now.Day + ". " + mo[now.Month - 1] + " " + now.Year + "</size>", sLbl);
        GUILayout.Space(6);
        GUILayout.Label("<b>Aufgabe des Tages:</b> " + task.text + " (" + Mathf.Max(0, prog) + "/" + task.n + ")", sLbl);
        if (!S.paperDone && prog >= task.n) { if (Row("Geschafft!", "+120 Münzen, 1 Marke", true, 180)) { S.paperDone = true; S.coins += 120; S.tokens += 1; GainXP(10); Track("paper", 1); Commit(); } }
        else if (S.paperDone) GUILayout.Label("✓ Erledigt – morgen gibt es eine neue Aufgabe.", sLbl);
        GUILayout.Space(8);
        GUILayout.Label("<b>Wetter</b>", sLbl);
        long h = HourNow(); var sb = new System.Text.StringBuilder();
        for (int i = 0; i < 6; i++)
        {
            long hh = h + i; var tm = DateTime.Now.AddHours(i);
            string w = RainAt(hh) ? "Regen" : (Hash((int)(hh % 100000), 11) < 0.07f ? "Gewitter" : (tm.Hour >= 21 || tm.Hour < 6) ? "klar" : "sonnig");
            sb.Append(tm.ToString("HH")).Append(" Uhr: ").Append(w).Append(i < 5 ? " · " : "");
        }
        GUILayout.Label("<size=13>" + sb + "</size>", sLbl);
        GUILayout.Space(8);
        PaperExtra();
        GUILayout.Label("<b>Tipp vom Hof</b>\n<size=13>" + TIPS[Today() % TIPS.Length] + "</size>", sLbl);
        var e = CurrentEvent();
        if (e != null) { GUILayout.Space(6); GUILayout.Label("<b>Aktuell:</b> " + e.name + " – " + e.info, sLbl); }
        return true;
    }

    // =====================================================================
    // Tagebuch und Meilensteine
    // =====================================================================
    void Diary(string text)
    {
        if (S.diary == null) S.diary = new List<string>();
        S.diary.Insert(0, DateTime.Now.ToString("dd.MM.yyyy") + "|" + text);
        if (S.diary.Count > 150) S.diary.RemoveAt(S.diary.Count - 1);
    }
    bool DiaryPanel()
    {
        if (panel != "diary") return false;
        GUILayout.Label("Hof-Tagebuch", sBig);
        GUILayout.Label("<size=12>Hier hält der Sonnenhof seine schönsten Momente fest.</size>", sLbl);
        foreach (var e in S.diary)
        {
            var p = e.Split('|');
            GUILayout.Label("<size=12><color=#8a6a3a>" + p[0] + "</color></size>\n" + (p.Length > 1 ? p[1] : ""), sLbl);
            GUILayout.Space(2);
        }
        return true;
    }
    class Mile { public string stat, text; public int[] at; }
    static readonly Mile[] MILES = {
        new Mile{ stat="orders", at=new[]{10,50,100,250,500,1000}, text="{0} Aufträge geliefert" },
        new Mile{ stat="got:egg", at=new[]{100,500,1000}, text="{0} Eier gesammelt" },
        new Mile{ stat="got:wheat", at=new[]{100,1000,5000}, text="{0} Weizen geerntet" },
        new Mile{ stat="got:bread", at=new[]{50,250,1000}, text="{0} Brote gebacken" },
        new Mile{ stat="got:milk", at=new[]{100,500}, text="{0}× Milch gemolken" },
        new Mile{ stat="stall", at=new[]{25,100,500}, text="{0} Waren im Hofladen verkauft" },
        new Mile{ stat="ships", at=new[]{1,10,50}, text="{0} Schiffe beladen" },
        new Mile{ stat="guests", at=new[]{1,10,50}, text="{0} besondere Gäste empfangen" },
    };
    void CheckMilestones()
    {
        if (S.lv > lastLv) { lastLv = S.lv; Celebrate("Level " + S.lv + "!", true); Diary("Level " + S.lv + " erreicht."); StartCoroutine(LevelCam()); }
        if (S.prods.Count > lastProds) { lastProds = S.prods.Count; var d = BDefOf(S.prods[S.prods.Count - 1].id); if (d != null) { Celebrate(d.name + "!", false); Diary(d.name + " gebaut."); } }
        if (OwnedAreas() > lastAreas) { lastAreas = OwnedAreas(); Diary("Neues Land gekauft – jetzt " + lastAreas + " von 4 Gebieten."); }
        if (S.story > lastStory) { lastStory = S.story; var ch = Chapters(); if (S.story - 1 < ch.Length) { Celebrate("Kapitel geschafft!", true); Diary("Kapitel „" + ch[S.story - 1].title + "“ abgeschlossen."); } }
        if (Stat("trophy") > lastTrophy) { lastTrophy = Stat("trophy"); Celebrate("Pokal gewonnen!", true); Diary("Einen Pokal gewonnen!"); }
        if (Stat("chests") > lastChests) { lastChests = Stat("chests"); Celebrate("Schatz!", false); }
        foreach (var m in MILES)
        {
            int v = Stat(m.stat);
            foreach (var a in m.at)
            {
                string key = m.stat + ":" + a;
                if (v >= a && !S.miles.Contains(key))
                {
                    S.miles.Add(key);
                    if (Time.time > 5f) { string txt = string.Format(m.text, a); Celebrate(txt + "!", true); Diary(txt + " – ein Fest auf dem Hof!"); S.coins += 50; }
                }
            }
        }
    }
    System.Collections.IEnumerator LevelCam()
    {
        float y0 = yaw;
        for (float k = 0; k < 1f; k += Time.deltaTime / 1.6f) { yaw = y0 + Mathf.Sin(k * Mathf.PI) * 25f; UpdateCam(); yield return null; }
        yaw = y0; UpdateCam();
    }

    // =====================================================================
    // Geräusche (selbst erzeugt) und Vibration
    // =====================================================================
    AudioSource sfxSrc, ambSrc;
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    float lastSfx; string lastSfxName = "";
    const int RATE = 44100;
    AudioClip Synth(string name, float dur, Func<float, float> f)
    {
        int n = (int)(RATE * dur); var d = new float[n];
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)RATE), -1f, 1f);
        var c = AudioClip.Create(name, n, 1, RATE, false); c.SetData(d, 0); return c;
    }
    void BuildSounds()
    {
        if (cam == null || sfxSrc != null) return;
        sfxSrc = cam.gameObject.AddComponent<AudioSource>(); sfxSrc.playOnAwake = false; sfxSrc.spatialBlend = 0f;
        ambSrc = cam.gameObject.AddComponent<AudioSource>(); ambSrc.playOnAwake = false; ambSrc.loop = true; ambSrc.volume = 0.25f;
        const float TP = Mathf.PI * 2f;
        clips["click"] = Synth("click", 0.05f, t => Mathf.Sin(TP * 950f * t) * Mathf.Exp(-t * 70f) * 0.25f);
        clips["pop"] = Synth("pop", 0.1f, t => Mathf.Sin(TP * (320f * t + 3600f * t * t)) * Mathf.Exp(-t * 32f) * 0.35f);
        clips["coin"] = Synth("coin", 0.28f, t => (t < 0.07f ? Mathf.Sin(TP * 1320f * t) : Mathf.Sin(TP * 1760f * t)) * Mathf.Exp(-(t < 0.07f ? t : t - 0.07f) * 14f) * 0.22f);
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        clips["fanfare"] = Synth("fanfare", 0.9f, t => { int k = Mathf.Min(3, (int)(t / 0.14f)); float lt = t - k * 0.14f; float env = k == 3 ? Mathf.Exp(-lt * 3f) : Mathf.Exp(-lt * 10f); return (Mathf.Sin(TP * notes[k] * t) * 0.6f + Mathf.Sin(TP * notes[k] * 2f * t) * 0.2f) * env * 0.28f; });
        clips["chirp"] = Synth("chirp", 0.45f, t => { float lt = t % 0.15f; return lt < 0.07f ? Mathf.Sin(TP * (3200f * lt + 14000f * lt * lt)) * Mathf.Sin(lt / 0.07f * Mathf.PI) * 0.12f : 0f; });
        clips["cricket"] = Synth("cricket", 0.3f, t => { float lt = t % 0.06f; return lt < 0.025f && t < 0.2f ? Mathf.Sin(TP * 4600f * t) * Mathf.Sin(lt / 0.025f * Mathf.PI) * 0.06f : 0f; });
        var rnd = new System.Random(3); float yv = 0f;
        clips["rain"] = Synth("rain", 2f, t => { yv += 0.12f * ((float)rnd.NextDouble() * 2f - 1f - yv); float sp = rnd.NextDouble() < 0.002 ? 0.5f : 0f; return yv * 0.5f + sp * ((float)rnd.NextDouble() - 0.5f); });
        clips["moo"] = Synth("moo", 0.9f, t => { float f0 = 140f - 30f * t; return (Mathf.Sin(TP * f0 * t) + 0.5f * Mathf.Sin(TP * f0 * 2f * t) + 0.3f * Mathf.Sin(TP * f0 * 3f * t)) * Mathf.Sin(Mathf.Min(1f, t / 0.9f) * Mathf.PI) * 0.12f; });
        clips["hammer"] = Synth("hammer", 0.12f, t => (Mathf.Sin(TP * 180f * t) * 0.6f + Mathf.Sin(TP * 1250f * t) * 0.4f) * Mathf.Exp(-t * 45f) * 0.35f);
        clips["cluck"] = Synth("cluck", 0.35f, t => { float lt = t % 0.12f; return lt < 0.05f ? Mathf.Sin(TP * (700f - 3000f * lt) * lt) * Mathf.Exp(-lt * 40f) * 0.18f : 0f; });
    }
    void Sfx(string name)
    {
        if (!soundV || sfxSrc == null) return;
        AudioClip c; if (!clips.TryGetValue(name, out c)) return;
        if (name == lastSfxName && Time.time - lastSfx < 0.06f) return;
        lastSfx = Time.time; lastSfxName = name;
        sfxSrc.PlayOneShot(c, 1f);
    }
    float nextAmb;
    void UpdateAmbient()
    {
        if (!soundV || sfxSrc == null) { if (ambSrc != null && ambSrc.isPlaying) ambSrc.Stop(); return; }
        if (raining) { if (!ambSrc.isPlaying) { ambSrc.clip = clips["rain"]; ambSrc.Play(); } }
        else if (ambSrc.isPlaying) ambSrc.Stop();
        if (Time.time < nextAmb) return;
        int h = DateTime.Now.Hour; bool night = h >= 21 || h < 6;
        if (night) { nextAmb = Time.time + UnityEngine.Random.Range(0.8f, 2.5f); sfxSrc.PlayOneShot(clips["cricket"], 0.7f); }
        else if (!raining)
        {
            nextAmb = Time.time + UnityEngine.Random.Range(4f, 11f);
            int r = UnityEngine.Random.Range(0, 10);
            string k = r < 6 ? "chirp" : r < 8 && Count("chicken") > 0 ? "cluck" : S.pasture && Count("cow") > 0 ? "moo" : "chirp";
            sfxSrc.PlayOneShot(clips[k], 0.6f);
        }
        else nextAmb = Time.time + 5f;
    }
    float lastVibe;
    void Vibe()
    {
        if (!vibeV || Time.time - lastVibe < 0.08f) return;
        lastVibe = Time.time;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                var vib = act.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vib != null) vib.Call("vibrate", 18L);
            }
        }
        catch (Exception) { }
#endif
    }

    // =====================================================================
    // Erinnerungen aufs Handy
    // =====================================================================
    void AskNotifyPermission()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try { if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS")) UnityEngine.Android.Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS"); }
        catch (Exception) { }
#endif
    }
    void NotifyPause(bool pausing)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (S == null) return;
        try
        {
            using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var nc = new AndroidJavaClass("de.robert.updater.Notify"))
            {
                var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                for (int id = 1; id <= 5; id++) nc.CallStatic("cancel", act, id);
                if (!pausing || !notifyV) return;
                long now = Now();
                long fields = long.MaxValue, animals = long.MaxValue, prod = long.MaxValue;
                foreach (var f in S.fields) if (f.c != "" && f.e > now) fields = Math.Min(fields, f.e);
                foreach (var a in S.animals) if (a.e > now) animals = Math.Min(animals, a.e);
                foreach (var q in new[] { S.mill, S.bakery, S.dairyQ }) foreach (var j in q) if (j.e > now) prod = Math.Min(prod, j.e);
                foreach (var p in S.prods) foreach (var j in p.q) if (j.e > now) prod = Math.Min(prod, j.e);
                string hof = S.farmName != "" ? S.farmName : "Sonnenhof";
                if (fields != long.MaxValue) nc.CallStatic("schedule", act, 1, fields + 2000L, hof, "Deine Felder sind reif – Zeit zur Ernte!");
                if (animals != long.MaxValue) nc.CallStatic("schedule", act, 2, animals + 2000L, hof, "Deine Tiere haben Eier und Milch für dich.");
                if (prod != long.MaxValue && prod - now > 120000L) nc.CallStatic("schedule", act, 3, prod + 2000L, hof, "In deinen Gebäuden ist etwas fertig geworden.");
                if (S.shipBack > now) nc.CallStatic("schedule", act, 4, S.shipBack + 2000L, hof, "Das Frachtschiff ist zurück im Hafen!");
                var tomorrow = DateTime.Today.AddDays(1).AddHours(10);
                long tm = new DateTimeOffset(tomorrow).ToUnixTimeMilliseconds();
                nc.CallStatic("schedule", act, 5, tm, hof, "Dein täglicher Bonus und die neue Hofzeitung warten!");
            }
        }
        catch (Exception e) { Debug.LogWarning("Erinnerung: " + e.Message); }
#endif
    }

    // =====================================================================
    // Licht: leuchtende Fenster nachts, Morgennebel, Glühwürmchen
    // =====================================================================
    readonly List<Light> nightLights = new List<Light>();
    Color winOrig; bool winStored;
    void BuildNightLights()
    {
        foreach (var p in new[] { new Vector3(7.4f, 1.0f, 8.8f), new Vector3(11.4f, 1.0f, 9.2f), new Vector3(13f, 1.0f, 12.2f), new Vector3(11f, 1.0f, 12.2f), new Vector3(7f, 1.0f, 16.2f) })
        {
            var l = new GameObject("Fensterlicht").AddComponent<Light>(); l.transform.SetParent(comfortRoot, false); l.transform.localPosition = p;
            l.type = LightType.Point; l.range = 2.6f; l.color = new Color(1f, 0.78f, 0.45f); l.intensity = 0f; l.shadows = LightShadows.None;
            nightLights.Add(l);
        }
    }
    void UpdateLighting()
    {
        var n = DateTime.Now; float hour = n.Hour + n.Minute / 60f;
        bool night = hour >= 20.5f || hour < 6.5f;
        foreach (var l in nightLights) if (l != null) l.intensity = night ? 1.2f : 0f;
        var wm = M("#8fc8ea", 0.85f);
        if (!winStored) { winOrig = wm.color; winStored = true; }
        wm.color = night ? new Color(1f, 0.84f, 0.5f) : winOrig;
        bool morning = hour >= 5f && hour < 8.5f;
        RenderSettings.fogStartDistance = morning ? 6f : 35f;
        RenderSettings.fogEndDistance = morning ? 48f : 140f;
    }
    void DrawFireflies()
    {
        int h = DateTime.Now.Hour;
        if (Season() != 2 || !(h >= 21 || h < 4)) return;
        for (int i = 0; i < 26; i++)
        {
            float t = Time.time * 0.3f + i * 7.1f;
            var w = new Vector3(7f + Hash(i, 41) * 11f + Mathf.Sin(t * 1.3f) * 1.2f, 0.4f + Mathf.Sin(t * 2.1f + i) * 0.25f + 0.3f, 7f + Hash(41, i) * 11f + Mathf.Cos(t) * 1.2f);
            Vector2 g; if (!ScreenOf(w, out g)) continue;
            float a = Mathf.Clamp01(Mathf.Sin(Time.time * (1.5f + Hash(i, 42)) + i) * 1.5f);
            GUI.color = new Color(1f, 1f, 1f, a); GUI.DrawTexture(new Rect(g.x - 7, g.y - 7, 14, 14), GlowTex);
        }
        GUI.color = Color.white;
    }

    // =====================================================================
    // Pfützen nach dem Regen
    // =====================================================================
    Transform puddleRoot;
    void TickPuddles()
    {
        long h = HourNow(); bool wet = RainAt(h) || (RainAt(h - 1) && DateTimeOffset.UtcNow.ToUnixTimeSeconds() % 3600 < 1800);
        if (wet && puddleRoot == null && comfortRoot != null)
        {
            puddleRoot = new GameObject("Pfuetzen").transform; puddleRoot.SetParent(comfortRoot, false);
            for (int i = 0; i < 14; i++)
            {
                float x = 6.5f + Hash(i, 51) * 11f, z = 6.5f + Hash(51, i) * 11f;
                if (Blocked(x, z)) continue;
                var p = Cyl(puddleRoot, x, z, 0.005f, 0.012f, 0.25f + Hash(i, 52) * 0.3f, "#5a7a96", 0.95f);
                p.transform.localScale = new Vector3(p.transform.localScale.x * 1.4f, p.transform.localScale.y, p.transform.localScale.z);
            }
        }
        else if (!wet && puddleRoot != null) { Destroy(puddleRoot.gameObject); puddleRoot = null; }
    }

    // =====================================================================
    // Bienen an der Imkerei
    // =====================================================================
    readonly List<Transform> bees = new List<Transform>();
    void UpdateBees()
    {
        var hive = ProdOf("bees");
        if (hive == null || comfortRoot == null || Season() == 0) { if (bees.Count > 0) { foreach (var b in bees) if (b != null) Destroy(b.gameObject); bees.Clear(); } return; }
        if (bees.Count == 0)
            for (int i = 0; i < 9; i++)
            {
                var b = new GameObject("Biene").transform; b.SetParent(comfortRoot, false);
                Sph(b, 0, 0, 0, 0.035f, 0.03f, 0.05f, "#f0c030", 0.4f); Sph(b, 0, 0.002f, -0.02f, 0.03f, 0.025f, 0.02f, "#2a2a30");
                var w1 = Sph(b, 0.03f, 0.03f, 0, 0.03f, 0.005f, 0.02f, "#ffffff", 0.8f); var w2 = Sph(b, -0.03f, 0.03f, 0, 0.03f, 0.005f, 0.02f, "#ffffff", 0.8f);
                w1.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; w2.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bees.Add(b);
            }
        float t = Time.time;
        for (int i = 0; i < bees.Count; i++)
        {
            // pendeln zwischen Bienenstöcken und einem Ziel auf dem Hof (Felder, Obstgarten, Blumen)
            var home = new Vector3(19f, 0.6f, 19f);
            var aim = new Vector3(10f + Hash(i, 61) * 6f, 0.4f, 13f + Hash(61, i) * 4f);
            float ph = (t * 0.08f + Hash(i, 62)) % 1f, k = ph < 0.5f ? ph * 2f : 2f - ph * 2f;
            var p = Vector3.Lerp(home, aim, Mathf.SmoothStep(0, 1, k)) + new Vector3(Mathf.Sin(t * 5f + i) * 0.25f, Mathf.Sin(t * 7f + i * 2) * 0.15f + Mathf.Sin(k * Mathf.PI) * 1.2f, Mathf.Cos(t * 6f + i) * 0.25f);
            var prev = bees[i].localPosition; bees[i].localPosition = p;
            var dir = p - prev; if (dir.sqrMagnitude > 0.00001f) bees[i].localRotation = Quaternion.LookRotation(dir.normalized);
        }
    }

    // =====================================================================
    // Nachtbesucher: Igel und Fuchs
    // =====================================================================
    Transform hedgehog, fox;
    void BuildNightAnimals()
    {
        hedgehog = Group("Igel", comfortRoot, "night", 0, new Vector3(0, 0.12f, 0), new Vector3(0.5f, 0.4f, 0.5f));
        Sph(hedgehog, 0, 0.1f, 0, 0.13f, 0.09f, 0.16f, "#5a4434");
        for (int k = 0; k < 14; k++) { float a = k * 0.9f; Sph(hedgehog, Mathf.Cos(a) * 0.08f, 0.15f + (k % 3) * 0.02f, Mathf.Sin(a) * 0.1f - 0.02f, 0.02f, 0.05f, 0.02f, "#3a2a20"); }
        Sph(hedgehog, 0, 0.08f, 0.16f, 0.06f, 0.05f, 0.07f, "#c8a080"); Sph(hedgehog, 0, 0.08f, 0.23f, 0.015f, 0.015f, 0.015f, "#1a1a1a");
        fox = Group("Fuchs", comfortRoot, "night", 1, new Vector3(0, 0.25f, 0), new Vector3(0.6f, 0.6f, 0.9f));
        Sph(fox, 0, 0.28f, 0, 0.12f, 0.12f, 0.26f, "#d8682a");
        Sph(fox, 0, 0.36f, 0.3f, 0.1f, 0.09f, 0.1f, "#d8682a"); Sph(fox, 0, 0.32f, 0.42f, 0.04f, 0.04f, 0.07f, "#f3ece0"); Sph(fox, 0, 0.33f, 0.49f, 0.015f, 0.015f, 0.015f, "#1a1a1a");
        Sph(fox, 0.05f, 0.47f, 0.28f, 0.03f, 0.06f, 0.02f, "#b8501a"); Sph(fox, -0.05f, 0.47f, 0.28f, 0.03f, 0.06f, 0.02f, "#b8501a");
        Sph(fox, 0, 0.3f, -0.34f, 0.07f, 0.07f, 0.2f, "#d8682a"); Sph(fox, 0, 0.3f, -0.52f, 0.05f, 0.05f, 0.06f, "#f3ece0");
        foreach (var o in new[] { new Vector2(0.07f, 0.15f), new Vector2(-0.07f, 0.15f), new Vector2(0.07f, -0.15f), new Vector2(-0.07f, -0.15f) }) Cyl(fox, o.x, o.y, 0, 0.2f, 0.025f, "#3a2418");
        hedgehog.gameObject.SetActive(false); fox.gameObject.SetActive(false);
    }
    int NightDay() { return DateTime.Now.Hour < 6 ? Today() - 1 : Today(); }
    void UpdateNightAnimals()
    {
        if (hedgehog == null) return;
        int h = DateTime.Now.Hour; bool night = (h >= 21 || h < 6) && Season() != 0;
        if (hedgehog.gameObject.activeSelf != night) { hedgehog.gameObject.SetActive(night); fox.gameObject.SetActive(night && Hash(NightDay() % 1000, 71) < 0.6f); }
        if (!night) return;
        float t = Time.time;
        var hp = new Vector3(9f + Mathf.Sin(t * 0.05f) * 2.5f, 0, 9.5f + Mathf.Sin(t * 0.08f) * 1.2f);
        var hd = hp - hedgehog.localPosition; hedgehog.localPosition = hp; if (hd.sqrMagnitude > 0.000001f) hedgehog.localRotation = Quaternion.LookRotation(hd.normalized);
        var fp = new Vector3(19.5f + Mathf.Sin(t * 0.12f) * 1.5f, 0, 13f + Mathf.Cos(t * 0.1f) * 3f);
        var fd = fp - fox.localPosition; fox.localPosition = fp; if (fd.sqrMagnitude > 0.000001f) fox.localRotation = Quaternion.LookRotation(fd.normalized);
    }
    bool NightTap(int idx)
    {
        int day = NightDay();
        if (idx == 0) { if (S.night0 == day) { Toast("Der Igel schnüffelt zufrieden herum."); return true; } S.night0 = day; S.coins += 15; Add("apple", 1); Toast("Ein Igel! Er hat dir einen Apfel gebracht (+15 Münzen)."); if (Stat("hedgehog") == 0) Diary("Nachts hat uns ein Igel besucht."); Track("hedgehog", 1); }
        else { if (S.night1 == day) { Toast("Der Fuchs beobachtet dich neugierig."); return true; } S.night1 = day; S.tokens += DogHas(1) ? 2 : 1; GainXP(5); Toast("Ein Fuchs! Er lässt eine Marke liegen."); if (Stat("fox") == 0) Diary("Ein Fuchs schlich heute Nacht über den Hof."); Track("fox", 1); }
        Sfx("coin"); Commit(); return true;
    }

    // =====================================================================
    // Sprechblasen der Dorfbewohner
    // =====================================================================
    static readonly string[] CHAT = { "Was für ein schöner Hof!", "Der Weizen steht prächtig!", "Hast du die Kühe gesehen?", "Ich liebe frisches Brot!", "Heute ist ein guter Tag.", "Hallo, Nachbar!", "Die Hühner sind fleißig heute.", "Riechst du das? Frischer Kuchen!" };
    static readonly string[] CHAT_WINTER = { "Brr, ist das kalt!", "Bald ist Weihnachten!", "Schnee auf dem Hof – wunderschön!" };
    int talkIdx = -1; float talkEnd, nextTalk = 6f; string talkText = "";
    void UpdateBubbleTalk()
    {
        if (Time.time < nextTalk || walkers.Count == 0) return;
        nextTalk = Time.time + UnityEngine.Random.Range(9f, 18f);
        talkIdx = UnityEngine.Random.Range(0, walkers.Count); talkEnd = Time.time + 4f;
        bool winter = Season() == 0 && UnityEngine.Random.value < 0.5f;
        talkText = winter ? CHAT_WINTER[UnityEngine.Random.Range(0, CHAT_WINTER.Length)] : CHAT[UnityEngine.Random.Range(0, CHAT.Length)];
    }
    GUIStyle sTalkS;
    void DrawTalk()
    {
        if (talkIdx < 0 || talkIdx >= walkers.Count || Time.time > talkEnd || walkers[talkIdx].t == null) return;
        Vector2 g; if (!ScreenOf(walkers[talkIdx].t.position + Vector3.up * 1.3f, out g)) return;
        if (sTalkS == null) { sTalkS = new GUIStyle(sLbl) { fontSize = 12, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true }; }
        float w = Mathf.Min(170f, 24f + talkText.Length * 6.4f);
        var r = new Rect(g.x - w / 2, g.y - 34, w, 30);
        GUI.Box(r, GUIContent.none, sPill);
        GUI.Label(r, talkText, sTalkS);
    }

    // =====================================================================
    // Hoftor mit eigenem Namen
    // =====================================================================
    void BuildGate()
    {
        var g = Group("Hoftor", comfortRoot);
        float x = 22.7f;
        foreach (var z in new[] { 10.7f, 12.7f })
        {
            Box(g, x - 0.12f, 0, z - 0.12f, x + 0.12f, 1.9f, z + 0.12f, "#7a5230");
            Box(g, x - 0.16f, 1.9f, z - 0.16f, x + 0.16f, 1.98f, z + 0.16f, "#6e4a2a");
            Cyl(g, x - 0.35f, z + (z < 11 ? -0.3f : 0.3f), 0, 0.28f, 0.16f, "#b0703a");
            for (int k = 0; k < 5; k++) Sph(g, x - 0.35f + Mathf.Cos(k * 1.3f) * 0.1f, 0.33f, z + (z < 11 ? -0.3f : 0.3f) + Mathf.Sin(k * 1.3f) * 0.1f, 0.06f, 0.05f, 0.06f, new[] { "#e64b5c", "#f5d33b", "#ffffff", "#8a5fd1", "#ff8a3d" }[k], 0.2f);
        }
        Box(g, x - 0.08f, 1.62f, 10.55f, x + 0.08f, 1.72f, 12.85f, "#7a5230");
        Box(g, x - 0.05f, 1.15f, 11.05f, x + 0.05f, 1.6f, 12.35f, "#e8c890");
        Box(g, x - 0.06f, 1.12f, 11.0f, x + 0.06f, 1.17f, 12.4f, "#7a5230"); Box(g, x - 0.06f, 1.58f, 11.0f, x + 0.06f, 1.63f, 12.4f, "#7a5230");
    }
    GUIStyle sGateS;
    void DrawGateName()
    {
        Vector2 g; if (!ScreenOf(new Vector3(22.7f, 1.38f, 11.7f), out g)) return;
        if (dist > 30f) return;
        if (sGateS == null) { sGateS = new GUIStyle(sLbl) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true }; sGateS.normal.textColor = C("#5a3a1a"); }
        string name = S.farmName != "" ? S.farmName : "Sonnenhof";
        GUI.Label(new Rect(g.x - 80, g.y - 12, 160, 24), name, sGateS);
    }

    // =====================================================================
    // Zeichnen: unter den Fenstern / über allem
    // =====================================================================
    void ComfortUnder(float W, float H, float top0, float bot0, bool modal)
    {
        bottomBarY = H - bot0 - 52f;
        DrawFireflies();
        DrawGateName();
        if (!modal && !photoMode)
        {
            DrawTalk();
            DrawBubbles();
            DrawTutorial(W, H);
        }
        DrawBulbGlow();
        if (!visit3D) DrawMinimap(W, top0 + 76);
        if (!visit3D && mapV) { float mx = LeftHand ? W - 120 : 8; GUI.Label(new Rect(mx, top0 + 76 + 124, 112, 18), "<size=11><color=#ffd23f>" + StarText(Stars()) + "</color></size>", sCap); }
        DrawVisitOverlay(W, top0);
    }
    void ComfortOver(float W, float H) { DrawEffects(W, H); DrawReward(W, H); }

    bool ComfortPanel() { return CloudPanel() || PaperPanel() || DiaryPanel(); }
    bool ComfortAct(string kind, int idx) { if (kind == "night") return NightTap(idx); return false; }
}
