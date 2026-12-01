using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Gebiets-Erweiterung: Preisschilder über den Verkaufsschildern und
/// Holzfäller, die nach dem Kauf den Wald roden, bevor die neue Fläche frei wird.
public partial class Farm
{
    readonly Transform[] areaTrees = new Transform[4];
    readonly Vector3[] signPos = new Vector3[4];
    readonly Transform[] signObj = new Transform[4];
    int clearingArea = -1;
    int tagArea = -1; float tagUntil;

    // ---------- Preisschilder (über dem 3D-Schild, antippbar) ----------
    GUIStyle sTagS, sTagSmallS;
    void AreaPriceTags()
    {
        if (cam == null || forest == null) return;
        if (sTagS == null)
        {
            sTagS = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, richText = true, clipping = TextClipping.Overflow };
            sTagS.normal.textColor = C("#2e2410");
            sTagSmallS = new GUIStyle(sTagS) { fontSize = 10, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter };
            sTagSmallS.normal.textColor = C("#6b5a3a");
        }
        float u = Ui();
        for (int i = 0; i < AREAS.Length; i++)
        {
            if (AreaOwned(i) || signPos[i] == Vector3.zero || i != tagArea || Time.time > tagUntil) continue;
            var wp = forest.TransformPoint(signPos[i]);
            var sp = cam.WorldToScreenPoint(wp);
            if (sp.z <= 0.5f) continue;
            float gx = sp.x / u, gy = (Screen.height - sp.y) / u;
            var a = AREAS[i];
            bool canLv = S.lv >= a.lv, canPay = S.coins >= a.cost;
            var r = new Rect(gx - 52, gy - 46, 104, 42);
            if (r.xMax < 0 || r.x > Screen.width / u || r.yMax < 0 || r.y > Screen.height / u) continue;
            guiRects.Add(r);
            if (GUI.Button(r, GUIContent.none, sPill)) { panel = "area"; panelIdx = i; scroll = Vector2.zero; }
            GUI.Label(new Rect(r.x, r.y + 2, r.width, 14), a.name, sTagSmallS);
            if (canLv)
            {
                GUI.DrawTexture(new Rect(r.x + 10, r.y + 17, 20, 20), tCoin);
                GUI.Label(new Rect(r.x + 34, r.y + 16, r.width - 38, 22), canPay ? a.cost.ToString("N0") : "<color=#c0392b>" + a.cost.ToString("N0") + "</color>", sTagS);
            }
            else GUI.Label(new Rect(r.x, r.y + 16, r.width, 22), "<b>ab Level " + a.lv + "</b>", sTagSmallS);
        }
    }

    // ---------- Rodung mit Holzfällern ----------
    void StartClearing(int i)
    {
        clearingArea = i;
        if (signObj[i] != null) { Destroy(signObj[i].gameObject); signObj[i] = null; }
        signPos[i] = Vector3.zero;
        Toast("Die Holzfäller roden jetzt " + AREAS[i].name + " …");
        StartCoroutine(ClearRoutine(i));
    }

    class Lumberjack { public Transform root; public HumanFigure fig; public List<Transform> todo = new List<Transform>(); }

    IEnumerator ClearRoutine(int ai)
    {
        var a = AREAS[ai];
        var trees = new List<Transform>();
        if (areaTrees[ai] != null) foreach (Transform t in areaTrees[ai]) trees.Add(t);
        Vector2 c = a.r.center;
        Vector2 toYard = (new Vector2(12f, 12f) - c).normalized;
        var start = new Vector3(c.x + toYard.x * (Mathf.Min(a.r.width, a.r.height) * 0.5f + 1.2f), 0, c.y + toYard.y * (Mathf.Min(a.r.width, a.r.height) * 0.5f + 1.2f));
        // Kamera zum Gebiet schwenken
        target = new Vector3(c.x, 0, c.y);

        int nWorkers = Mathf.Clamp(trees.Count / 5, 2, 4);
        var crew = new List<Lumberjack>();
        string[] shirts = { "#c0392b", "#2f6fae", "#3d8b3d", "#b8860b" };
        for (int w = 0; w < nWorkers; w++)
        {
            var lj = new Lumberjack();
            lj.root = new GameObject("Holzfaeller").transform; lj.root.SetParent(world, false);
            lj.root.localPosition = start + new Vector3((w - nWorkers / 2f) * 0.5f, 0, 0);
            var look = HumanLook.Random(false);
            look.shirt = C(shirts[w % shirts.Length]); look.pants = C("#3a3f4a"); look.boots = true; look.hat = w % 2 == 0 ? "cap" : ""; look.hatColor = C("#e0a020"); look.longSleeves = true;
            lj.fig = HumanFigure.Create(lj.root, look, 0.95f);
            if (lj.fig.HandR != null)
            {   // Axt in der rechten Hand: Stiel und Klinge
                var axe = new GameObject("Axt").transform; axe.SetParent(lj.fig.HandR, false);
                axe.localPosition = new Vector3(0, -0.06f, 0.0f);
                Creatures.Part(axe, PrimitiveType.Cylinder, new Vector3(0, -0.2f, 0), new Vector3(0.03f, 0.22f, 0.03f), Creatures.Mat(C("#8a5a30")));
                Creatures.Part(axe, PrimitiveType.Cube, new Vector3(0, -0.4f, 0.07f), new Vector3(0.025f, 0.1f, 0.14f), Creatures.Mat(C("#b8bcc4"), 0.7f));
            }
            crew.Add(lj);
        }
        // Bäume aufteilen: jeder nimmt die nächstgelegenen, vom Hof nach außen
        trees.Sort((p, q) => (new Vector2(p.localPosition.x, p.localPosition.z) - new Vector2(start.x, start.z)).sqrMagnitude.CompareTo((new Vector2(q.localPosition.x, q.localPosition.z) - new Vector2(start.x, start.z)).sqrMagnitude));
        for (int k = 0; k < trees.Count; k++) crew[k % crew.Count].todo.Add(trees[k]);

        int running = crew.Count;
        foreach (var lj in crew) StartCoroutine(WorkerRoutine(lj, start, () => running--));
        float guard = Time.time + 60f;
        while (running > 0 && Time.time < guard) yield return null;

        // Fertig: Holzfäller verschwinden, Wald neu aufbauen, Felder werden frei
        foreach (var lj in crew) if (lj.root != null) Destroy(lj.root.gameObject);
        clearingArea = -1;
        forestKey = -1;
        BuildForest();
        RefreshDynamic();
        Toast(a.name + " ist gerodet! Platz für " + a.slots.Length + " neue Felder.");
    }

    IEnumerator WorkerRoutine(Lumberjack lj, Vector3 home, System.Action done)
    {
        yield return new WaitForSeconds(Random.Range(0f, 0.4f));
        foreach (var tree in lj.todo)
        {
            if (tree == null) continue;
            // zum Baum laufen und neben ihm stehen bleiben
            var tp = tree.localPosition;
            Vector3 dir = (lj.root.localPosition - tp); dir.y = 0;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
            var stand = tp + dir.normalized * 0.55f;
            yield return WalkTo(lj, stand, 2.2f);
            Face(lj, tp);
            // hacken
            lj.fig.Chop = 1f;
            float t0 = Time.time;
            while (Time.time - t0 < 1.1f)
            {
                tree.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 30f) * 1.5f, 0, 0);   // Baum zittert bei jedem Schlag
                yield return null;
            }
            lj.fig.Chop = 0f;
            // Baum kippt vom Holzfäller weg und versinkt
            StartCoroutine(FallTree(tree, (tp - lj.root.localPosition).normalized));
            yield return new WaitForSeconds(0.25f);
        }
        yield return WalkTo(lj, home, 2.4f);
        done();
    }

    IEnumerator WalkTo(Lumberjack lj, Vector3 dest, float speed)
    {
        while (lj.root != null)
        {
            var p = lj.root.localPosition; var d = dest - p; d.y = 0;
            if (d.magnitude < 0.05f) break;
            var step = d.normalized * Mathf.Min(d.magnitude, speed * Time.deltaTime);
            lj.root.localPosition = p + step;
            var want = Quaternion.LookRotation(d.normalized, Vector3.up);
            lj.root.localRotation = Quaternion.Slerp(lj.root.localRotation, want, 1f - Mathf.Exp(-10f * Time.deltaTime));
            yield return null;
        }
    }

    void Face(Lumberjack lj, Vector3 p)
    {
        var d = p - lj.root.localPosition; d.y = 0;
        if (d.sqrMagnitude > 0.0001f) lj.root.localRotation = Quaternion.LookRotation(d.normalized, Vector3.up);
    }

    IEnumerator FallTree(Transform tree, Vector3 away)
    {
        if (tree == null) yield break;
        away.y = 0; if (away.sqrMagnitude < 0.001f) away = Vector3.forward; away.Normalize();
        var axis = Vector3.Cross(Vector3.up, away);   // Kippachse am Stammfuß
        // kleiner Baumstumpf bleibt kurz stehen
        var stump = Cyl(world, tree.localPosition.x, tree.localPosition.z, 0, 0.12f, 0.08f, "#7a5230");
        float t = 0f;
        while (t < 1f && tree != null)
        {
            t += Time.deltaTime / 1.0f;
            float k = t * t;   // beschleunigt wie beim echten Fallen
            tree.localRotation = Quaternion.AngleAxis(k * 88f, axis);
            yield return null;
        }
        // Aufprall: kurz federn, dann Holzstaub-Puffs
        if (tree != null)
        {
            var pos = tree.localPosition + away * 0.9f;
            for (int i = 0; i < 4; i++)
            {
                var pf = Sph(world, pos.x + Random.Range(-0.3f, 0.3f), 0.15f, pos.z + Random.Range(-0.3f, 0.3f), 0.15f, 0.12f, 0.15f, "#d9c9a8", 0.05f).transform;
                StartCoroutine(Puff(pf));
            }
        }
        float s = 0f;
        while (s < 1f && tree != null)
        {
            s += Time.deltaTime / 0.7f;
            tree.localScale = Vector3.one * Mathf.Lerp(1f, 0.01f, s * s);
            yield return null;
        }
        if (tree != null) { var cp = tree.localPosition; Destroy(tree.gameObject); MaybeChest(cp); if (Used() < S.cap) Add("wood", 1); }
        yield return new WaitForSeconds(1.5f);
        if (stump != null) Destroy(stump);
    }

    IEnumerator Puff(Transform pf)
    {
        float t = 0f; var p0 = pf.localPosition; var s0 = pf.localScale;
        var drift = new Vector3(Random.Range(-0.3f, 0.3f), 0.6f, Random.Range(-0.3f, 0.3f));
        while (t < 1f && pf != null)
        {
            t += Time.deltaTime / 0.9f;
            pf.localPosition = p0 + drift * t;
            pf.localScale = s0 * (1f + t * 1.5f) * (1f - t * t);
            yield return null;
        }
        if (pf != null) Destroy(pf.gameObject);
    }
}
