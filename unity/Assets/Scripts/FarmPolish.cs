using System;
using System.Collections.Generic;
using UnityEngine;

/// Feinschliff: Fortschrittsbalken und Warenbilder in den Fenstern, Fenster blenden weich ein,
/// Fenster-Verzierung je Jahreszeit, wiegende Pflanzen, Kamera folgt Tieren,
/// Hof wird mit dem Level schöner, Belohnungs-Einblendung bei Schatzkisten.
public partial class Farm
{
    // =====================================================================
    // Fortschrittsbalken für laufende Arbeiten, Waren mit Bild
    // =====================================================================
    void JobLine(Job j, long t)
    {
        var r = GUILayoutUtility.GetRect(300, 34);
        GUI.DrawTexture(new Rect(r.x, r.y + 1, 32, 32), GoodIcon(j.o));
        string state = j.e <= t ? "fertig – Gebäude antippen" : j.s <= t ? "noch " + Fmt(j.e - t) : "wartet";
        GUI.Label(new Rect(r.x + 38, r.y, r.width - 38, 18), "<size=13><b>" + j.q + "× " + NAME[j.o] + "</b> · " + state + "</size>", sLbl);
        var bar = new Rect(r.x + 38, r.y + 21, r.width - 42, 8);
        GUI.color = new Color(0, 0, 0, 0.12f); GUI.DrawTexture(bar, White);
        float k = j.e <= t ? 1f : j.s > t ? 0f : Mathf.Clamp01((t - j.s) / (float)Mathf.Max(1, j.e - j.s));
        GUI.color = j.e <= t ? C("#5cb83a") : C("#e0a820");
        GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * k, bar.height), White);
        GUI.color = Color.white;
        GUILayout.Space(2);
    }
    bool IconRow(string k, string text, string btn, bool enabled, float bw)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(GoodIcon(k), GUILayout.Width(34), GUILayout.Height(34));
        GUILayout.BeginVertical();
        bool r = Row(text, btn, enabled, bw);
        GUILayout.EndVertical();
        GUILayout.EndHorizontal();
        return r;
    }

    // =====================================================================
    // Fenster: weich einblenden und je Jahreszeit verziert
    // =====================================================================
    float panelOpenT; string panelSeen = "";
    float PanelFade()
    {
        if (panel != panelSeen) { panelSeen = panel; panelOpenT = Time.time; }
        return fxV ? Mathf.Clamp01((Time.time - panelOpenT) / 0.15f) : 1f;
    }
    void PanelTheme(Rect r)
    {
        int s = Season();
        if (s == 0)
        {   // Schneekappe
            GUI.color = new Color(1f, 1f, 1f, 0.95f);
            for (int i = 0; i < 14; i++) { float x = r.x + 10 + i * (r.width - 20) / 13f, w = 26 + (i % 3) * 8; GUI.DrawTexture(new Rect(x - w / 2, r.y - 7 - (i % 2) * 2, w, 14), RingFill); }
            GUI.DrawTexture(new Rect(r.x + 8, r.y - 3, r.width - 16, 8), White);
        }
        else if (s == 3)
        {   // Herbstlaub
            string[] cols = { "#d9822b", "#c8452a", "#e3b23c" };
            for (int i = 0; i < 9; i++) { GUI.color = C(cols[i % 3]); float x = r.x + 14 + i * (r.width - 28) / 8f; GUI.DrawTexture(new Rect(x, r.y - 6 + (i % 2) * 3, 12, 9), RingFill); }
        }
        else if (s == 1)
        {   // Frühlingsblumen
            string[] cols = { "#ff8fb1", "#ffffff", "#f5d33b", "#9a7ad0" };
            for (int i = 0; i < 10; i++) { GUI.color = C(cols[i % 4]); float x = r.x + 14 + i * (r.width - 28) / 9f; GUI.DrawTexture(new Rect(x, r.y - 6, 11, 11), RingFill); GUI.color = C("#f5d33b"); GUI.DrawTexture(new Rect(x + 3.5f, r.y - 2.5f, 4, 4), RingFill); }
        }
        else
        {   // Sommersonne
            GUI.color = new Color(1f, 0.85f, 0.25f, 0.95f);
            GUI.DrawTexture(new Rect(r.xMax - 40, r.y - 14, 28, 28), RingFill);
        }
        GUI.color = Color.white;
    }

    // =====================================================================
    // Pflanzen wiegen sich im Wind
    // =====================================================================
    void UpdateSway()
    {
        if (dyn == null || Season() == 0 || !fxV) return;
        float t = Time.time, wind = 3f + (raining ? 4f : 0f);
        foreach (Transform c in dyn)
        {
            var p = c.localPosition;
            if (p.y > 0.6f) continue;   // Fertig-Markierungen nicht mitschwingen
            c.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.7f + p.x * 1.3f) * wind, 0, Mathf.Cos(t * 1.4f + p.z * 1.1f) * wind);
        }
    }

    // =====================================================================
    // Kamera folgt einem Tier
    // =====================================================================
    Transform followT; float followUntil;
    void Follow(Transform t, string who)
    {
        if (t == null) return;
        followT = t; followUntil = Time.time + 25f; panel = "";
        Toast("Die Kamera folgt " + who + " – Bildschirm berühren zum Beenden.");
    }
    void UpdateFollow()
    {
        if (followT == null) return;
        if (Time.time > followUntil || Input.touchCount > 0) { followT = null; return; }
        var p = followT.position; if (world != null) p = world.InverseTransformPoint(p);
        target = Vector3.Lerp(target, new Vector3(p.x, 0, p.z), 1f - Mathf.Exp(-3f * Time.deltaTime));
        dist = Mathf.Lerp(dist, 9f, 1f - Mathf.Exp(-1.5f * Time.deltaTime));
        UpdateCam();
    }
    void FollowButtons()
    {
        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        if (petT != null && GUILayout.Button("Kamera folgt " + (S.petName != "" ? S.petName : S.pet == "dog" ? "dem Hund" : "der Katze"), sBtnSec, GUILayout.Height(38))) Follow(petT, S.petName != "" ? S.petName : "dem Haustier");
        if (kidT != null && GUILayout.Button("Kamera folgt Mia", sBtnSec, GUILayout.Height(38))) Follow(kidT, "Mia");
        GUILayout.EndHorizontal();
        if (S.animals.Count > 0 && GUILayout.Button("Kamera folgt einem Tier", sBtnSec, GUILayout.Height(38)))
        {
            Transform t = null;
            if (cows.Count > 0 && UnityEngine.Random.value < 0.5f) t = cows[UnityEngine.Random.Range(0, cows.Count)].transform;
            else if (hens.Count > 0) t = hens[UnityEngine.Random.Range(0, hens.Count)].transform;
            if (t != null) Follow(t, "deinem Tier");
        }
    }

    // =====================================================================
    // Der Hof wird mit dem Level schöner
    // =====================================================================
    Transform levelLookRoot; int levelLookShown = -1;
    int LevelStage() { return S.lv < 4 ? 0 : S.lv < 8 ? 1 : S.lv < 13 ? 2 : 3; }
    void BuildLevelLook()
    {
        if (world == null) return;
        levelLookShown = LevelStage();
        if (levelLookRoot != null) Destroy(levelLookRoot.gameObject);
        levelLookRoot = new GameObject("HofWirdSchoener").transform; levelLookRoot.SetParent(world, false);
        var g = levelLookRoot; int st = levelLookShown;
        if (st == 0)
        {   // Anfang: Unkraut und ein paar kaputte Zaunlatten
            for (int i = 0; i < 18; i++) { float x = 6.3f + Hash(i, 81) * 11.4f, z = 6.3f + Hash(81, i) * 11.4f; if (Blocked(x, z)) continue; Sph(g, x, 0.08f, z, 0.12f, 0.1f, 0.12f, "#6a8a2a"); }
            for (int i = 0; i < 5; i++) { var p = Box(g, 18.3f, 0, 7f + i * 2.2f, 18.36f, 0.4f, 7.1f + i * 2.2f, "#7a6a5a"); p.transform.localRotation = Quaternion.Euler(0, 0, 18f + i * 5); }
        }
        if (st >= 1)
        {   // Blumen an den Wegrändern
            for (int i = 0; i < 16; i++) { float x = 8.6f + i * 0.4f; Sph(g, x, 0.07f, 9.25f, 0.06f, 0.05f, 0.06f, new[] { "#e64b5c", "#f5d33b", "#ffffff", "#8a5fd1" }[i % 4], 0.2f); }
        }
        if (st >= 2)
        {   // Gepflegte Hecke am Hofrand und Laternen am Weg
            for (int i = 0; i < 10; i++) Box(g, 5.6f, 0, 6.2f + i * 1.15f, 5.85f, 0.42f, 7.2f + i * 1.15f, "#3f7f2a");
            for (int i = 0; i < 3; i++) { Cyl(g, 9f + i * 3f, 9.6f, 0, 1.0f, 0.03f, "#2a2a30", 0.5f); Box(g, 8.93f + i * 3f, 1.0f, 9.53f, 9.07f + i * 3f, 1.15f, 9.67f, "#ffd27a", 0.6f); }
        }
        if (st >= 3)
        {   // Musterhof: Fahnen und Wimpelkette am Eingang
            for (int i = 0; i < 2; i++) { Cyl(g, 19.5f, 10.4f + i * 2.4f, 0, 2.6f, 0.035f, "#d8d8d4"); Box(g, 19.52f, 2.1f, 10.4f + i * 2.4f, 19.56f, 2.5f, 10.95f + i * 2.4f, i == 0 ? "#c8402f" : "#3a6ea8"); }
            for (int i = 0; i < 10; i++) { float z = 10.4f + i * 0.24f; Sph(g, 19.5f, 2.3f - Mathf.Sin(i / 9f * Mathf.PI) * 0.25f, z, 0.05f, 0.07f, 0.02f, new[] { "#e64b5c", "#f5d33b", "#4aa02c", "#3a8fe0" }[i % 4], 0.2f); }
        }
    }

    // =====================================================================
    // Belohnungs-Einblendung (Schatzkiste)
    // =====================================================================
    string rewardText = ""; Texture2D rewardIcon; float rewardT = -10f;
    void ShowReward(string text, Texture2D icon) { rewardText = text; rewardIcon = icon; rewardT = Time.time; Sfx("fanfare"); }
    void DrawReward(float W, float H)
    {
        float k = Time.time - rewardT; if (k > 2.4f || rewardText == "") return;
        float a = k > 1.9f ? 1f - (k - 1.9f) / 0.5f : 1f, sc = k < 0.25f ? Mathf.Lerp(0.4f, 1f, k / 0.25f) : 1f;
        var c = new Vector2(W / 2f, H * 0.42f);
        var baseM = GUI.matrix;
        // Lichtstrahlen
        for (int i = 0; i < 12; i++)
        {
            GUI.matrix = baseM * Matrix4x4.TRS(c, Quaternion.Euler(0, 0, i * 30f + k * 40f), Vector3.one);
            GUI.color = new Color(1f, 0.92f, 0.5f, 0.35f * a); GUI.DrawTexture(new Rect(-6, -110 * sc, 12, 110 * sc), White);
        }
        GUI.matrix = baseM;
        GUI.color = new Color(1f, 1f, 1f, a);
        float s = 90 * sc; GUI.DrawTexture(new Rect(c.x - s / 2, c.y - s / 2, s, s), BubbleTex);
        if (rewardIcon != null) GUI.DrawTexture(new Rect(c.x - s * 0.32f, c.y - s * 0.32f, s * 0.64f, s * 0.64f), rewardIcon);
        if (sFloatS != null) { GUI.Label(new Rect(c.x - 150, c.y + s / 2 + 4, 300, 30), "<color=#ffd23f>" + rewardText + "</color>", sFloatS); }
        GUI.color = Color.white;
    }

    // =====================================================================
    // Bild für Bild
    // =====================================================================
    void UpdatePolish()
    {
        UpdateSway(); UpdateFollow();
        if (world != null && LevelStage() != levelLookShown) BuildLevelLook();
    }
}
