// Sonnenhof – Unity-Grundversion: 3D-Hof mit Echtzeitlicht, Schatten, Touch-Kamera und Spielablauf.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class SonnenhofBoot
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Start()
    {
        if (UnityEngine.Object.FindFirstObjectByType<Farm>() == null)
            new GameObject("Sonnenhof").AddComponent<Farm>();
    }
}

public class Clickable : MonoBehaviour { public string kind; public int idx; }

[Serializable] public class Item { public string k; public int n; }
[Serializable] public class FieldS { public int x, y; public string c = ""; public long s, e; }
[Serializable] public class Hen { public long s, e; }
[Serializable] public class Job { public string o; public int q; public long s, e; }
[Serializable] public class Order { public string who; public List<Item> it = new List<Item>(); public int coins, xp; }
[Serializable]
public class SaveData
{
    public int v = 1, coins = 60, xp = 0, lv = 1, cap = 50;
    public List<Item> inv = new List<Item>();
    public List<FieldS> fields = new List<FieldS>();
    public List<Hen> hens = new List<Hen>();
    public List<Job> mill = new List<Job>();
    public List<Job> bakery = new List<Job>();
    public List<Order> orders = new List<Order>();
}

public class Farm : MonoBehaviour
{
    static readonly Dictionary<string, string> NAME = new Dictionary<string, string> {
        {"wheat","Weizen"},{"corn","Mais"},{"egg","Ei"},{"cfeed","Hühnerfutter"},{"bread","Brot"} };
    static readonly Dictionary<string, int> VAL = new Dictionary<string, int> {
        {"wheat",2},{"corn",4},{"egg",6},{"cfeed",4},{"bread",14} };
    static readonly Dictionary<string, int> GROW = new Dictionary<string, int> { {"wheat",15},{"corn",40} };
    static readonly string[] WHO = { "Oma Hilde", "Opa Kurt", "Lena", "Koch Mario", "Marktfrau Ute", "Café Lotte" };

    SaveData S;
    Camera cam;
    Transform world, dyn;
    Material baseMat;
    readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    float yaw = 45f, pitch = 38f, dist = 20f;
    Vector3 target = new Vector3(12f, 0f, 12f);
    string seed = "wheat", panel = "", toast = "";
    float toastT;
    string stateKey = "";
    readonly System.Random rng = new System.Random();
    readonly List<Rect> guiRects = new List<Rect>();

    static long Now() { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); }

    // ---------- Start ----------
    void Start()
    {
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        QualitySettings.antiAliasing = 4;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        QualitySettings.shadowDistance = 70f;
        QualitySettings.shadowCascades = 2;
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseMat = tmp.GetComponent<Renderer>().sharedMaterial;
        Destroy(tmp);
        Load();
        SetupScene();
        BuildWorld();
        RefreshDynamic();
        InvokeRepeating(nameof(Tick), 0.5f, 0.5f);
    }

    void SetupScene()
    {
        var camGo = new GameObject("Kamera");
        camGo.tag = "MainCamera";
        cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.66f, 0.82f, 0.93f);
        cam.fieldOfView = 45f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 300f;
        cam.allowMSAA = true;

        var sun = new GameObject("Sonne").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.95f, 0.84f);
        sun.intensity = 1.15f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.78f;
        sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.3f;
        sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.86f);
        RenderSettings.ambientEquatorColor = new Color(0.5f, 0.55f, 0.5f);
        RenderSettings.ambientGroundColor = new Color(0.3f, 0.28f, 0.22f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.7f, 0.84f, 0.94f);
        RenderSettings.fogStartDistance = 40f; RenderSettings.fogEndDistance = 120f;
        UpdateCam();
    }

    // ---------- Materialien und Bausteine ----------
    static Color C(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }
    Material M(string hex, float gloss = 0.12f)
    {
        string key = hex + gloss;
        if (mats.TryGetValue(key, out var m)) return m;
        m = new Material(baseMat) { color = C(hex) };
        m.SetFloat("_Glossiness", gloss);
        mats[key] = m; return m;
    }
    GameObject Prim(PrimitiveType t, Transform p, Vector3 pos, Vector3 scale, string hex, float gloss = 0.12f, bool keepCollider = false)
    {
        var g = GameObject.CreatePrimitive(t);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = M(hex, gloss);
        if (!keepCollider) Destroy(g.GetComponent<Collider>());
        return g;
    }
    GameObject Box(Transform p, float x0, float y0, float z0, float x1, float y1, float z1, string hex, float gloss = 0.12f)
    { return Prim(PrimitiveType.Cube, p, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), hex, gloss); }
    GameObject Cyl(Transform p, float x, float z, float y0, float y1, float r, string hex, float gloss = 0.12f)
    { return Prim(PrimitiveType.Cylinder, p, new Vector3(x, (y0 + y1) / 2, z), new Vector3(r * 2, (y1 - y0) / 2, r * 2), hex, gloss); }
    GameObject Sph(Transform p, float x, float y, float z, float rx, float ry, float rz, string hex, float gloss = 0.12f)
    { return Prim(PrimitiveType.Sphere, p, new Vector3(x, y, z), new Vector3(rx * 2, ry * 2, rz * 2), hex, gloss); }

    // Satteldach als eigenes Netz: zwei Dachflächen und zwei Giebel, beidseitig sichtbar
    void Roof(Transform p, float x0, float x1, float z0, float z1, float y, float h, string roofHex, string wallHex)
    {
        float o = 0.14f, zm = (z0 + z1) / 2;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t0 = new List<int>(); var t1 = new List<int>();
        void Tri(List<int> t, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 nn = Vector3.Cross(b - a, c - a).normalized; int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); n.Add(nn); n.Add(nn); n.Add(nn); t.Add(i); t.Add(i + 1); t.Add(i + 2);
            i = v.Count; v.Add(a); v.Add(c); v.Add(b); n.Add(-nn); n.Add(-nn); n.Add(-nn); t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }
        Vector3 R0 = new Vector3(x0 - o, y + h, zm), R1 = new Vector3(x1 + o, y + h, zm);
        Vector3 F0 = new Vector3(x0 - o, y - 0.05f, z1 + o), F1 = new Vector3(x1 + o, y - 0.05f, z1 + o);
        Vector3 B0 = new Vector3(x0 - o, y - 0.05f, z0 - o), B1 = new Vector3(x1 + o, y - 0.05f, z0 - o);
        Tri(t0, F0, F1, R1); Tri(t0, F0, R1, R0); Tri(t0, B0, R1, B1); Tri(t0, B0, R0, R1);
        Tri(t1, new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x0, y + h - 0.02f, zm));
        Tri(t1, new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x1, y + h - 0.02f, zm));
        var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetNormals(n); mesh.subMeshCount = 2;
        mesh.SetTriangles(t0, 0); mesh.SetTriangles(t1, 1); mesh.RecalculateBounds();
        var g = new GameObject("Dach"); g.transform.SetParent(p, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterials = new[] { M(roofHex, 0.2f), M(wallHex) };
    }
    void Window(Transform p, float x0, float x1, float y0, float y1, float z, bool onX)
    {
        if (!onX) { Box(p, x0 - 0.03f, y0 - 0.03f, z, x1 + 0.03f, y1 + 0.03f, z + 0.025f, "#ffffff"); Box(p, x0, y0, z + 0.02f, x1, y1, z + 0.035f, "#8fc8ea", 0.85f); }
        else { Box(p, z, y0 - 0.03f, x0 - 0.03f, z + 0.025f, y1 + 0.03f, x1 + 0.03f, "#ffffff"); Box(p, z + 0.02f, y0, x0, z + 0.035f, y1, x1, "#8fc8ea", 0.85f); }
    }
    void House(Transform p, float X, float Z, float a0, float a1, float b0, float b1, float h, float rh, string wall, string roof, bool chimney)
    {
        Box(p, X + a0, 0, Z + b0, X + a1, h, Z + b1, wall);
        Roof(p, X + a0, X + a1, Z + b0, Z + b1, h, rh, roof, wall);
        float am = (a0 + a1) / 2;
        Box(p, X + am - 0.13f, 0, Z + b1, X + am + 0.13f, Mathf.Min(0.62f, h * 0.62f), Z + b1 + 0.04f, "#7a5230");
        Window(p, X + a0 + (a1 - a0) * 0.12f, X + a0 + (a1 - a0) * 0.28f, h * 0.42f, h * 0.75f, Z + b1, false);
        Window(p, X + a0 + (a1 - a0) * 0.72f, X + a0 + (a1 - a0) * 0.88f, h * 0.42f, h * 0.75f, Z + b1, false);
        Window(p, Z + b0 + (b1 - b0) * 0.35f, Z + b0 + (b1 - b0) * 0.65f, h * 0.42f, h * 0.75f, X + a1, true);
        if (chimney) Box(p, X + a1 - 0.6f, h * 0.8f, Z + b0 + 0.3f, X + a1 - 0.38f, h + rh + 0.25f, Z + b0 + 0.52f, "#9a7a66");
    }
    void Fence(Transform p, float x0, float z0, float x1, float z1)
    {
        int cnt = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(new Vector2(x0, z0), new Vector2(x1, z1)) * 2));
        for (int i = 0; i <= cnt; i++) { float x = Mathf.Lerp(x0, x1, (float)i / cnt), z = Mathf.Lerp(z0, z1, (float)i / cnt); Box(p, x - 0.035f, 0, z - 0.035f, x + 0.035f, 0.3f, z + 0.035f, "#8a5a30"); }
        foreach (float y in new[] { 0.12f, 0.24f })
        {
            if (Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0)) Box(p, Mathf.Min(x0, x1), y, z0 - 0.02f, Mathf.Max(x0, x1), y + 0.04f, z0 + 0.02f, "#b8885a");
            else Box(p, x0 - 0.02f, y, Mathf.Min(z0, z1), x0 + 0.02f, y + 0.04f, Mathf.Max(z0, z1), "#b8885a");
        }
    }
    void Tree(Transform p, float x, float z, bool pine, float s)
    {
        if (pine)
        {
            Cyl(p, x, z, 0, 0.35f * s, 0.07f * s, "#7a5230");
            for (int i = 0; i < 3; i++) { var c = Prim(PrimitiveType.Capsule, p, new Vector3(x, (0.55f + i * 0.38f) * s, z), new Vector3((0.85f - i * 0.2f) * s, 0.45f * s, (0.85f - i * 0.2f) * s), i == 0 ? "#2f7a2a" : i == 1 ? "#3a8a30" : "#4a9a38"); }
            return;
        }
        Cyl(p, x, z, 0, 0.65f * s, 0.08f * s, "#7a5230");
        Sph(p, x, 1.0f * s, z, 0.46f * s, 0.42f * s, 0.46f * s, "#4f9e35");
        Sph(p, x - 0.26f * s, 0.8f * s, z + 0.12f * s, 0.3f * s, 0.28f * s, 0.3f * s, "#5aaa3c");
        Sph(p, x + 0.24f * s, 0.82f * s, z - 0.1f * s, 0.3f * s, 0.28f * s, 0.3f * s, "#468f30");
    }
    Transform Group(string name, Transform parent, string kind = null, int idx = 0, Vector3 colCenter = default, Vector3 colSize = default)
    {
        var g = new GameObject(name).transform; g.SetParent(parent, false);
        if (kind != null)
        {
            var c = g.gameObject.AddComponent<Clickable>(); c.kind = kind; c.idx = idx;
            var bc = g.gameObject.AddComponent<BoxCollider>(); bc.center = colCenter; bc.size = colSize;
        }
        return g;
    }

    // ---------- Welt ----------
    void BuildWorld()
    {
        world = new GameObject("Welt").transform;
        var stat = Group("Statisch", world);
        Box(stat, -20, -0.5f, -20, 24, 0, 44, "#4a8a30");
        Box(stat, 24, -0.5f, -20, 70, -0.18f, 44, "#2f95c8", 0.9f);
        Box(stat, 23.9f, -0.5f, -4, 24.9f, -0.04f, 28, "#f0d9a0");
        for (int x = 6; x < 18; x++) for (int z = 6; z < 18; z++)
        {
            float k = 0.92f + Hash(x, z) * 0.14f;
            var col = "#" + ColorUtility.ToHtmlStringRGB(new Color(0.55f * k, 0.8f * k, 0.34f * k));
            Box(stat, x, -0.04f, z, x + 1, 0.0f, z + 1, col, 0.05f);
        }
        // Wald ringsum
        for (int x = 2; x < 22; x++) for (int z = 2; z < 22; z++)
        {
            if (x >= 6 && x < 18 && z >= 6 && z < 18) continue;
            if (Hash(x, z) > 0.5f) continue;
            Tree(stat, x + 0.5f, z + 0.5f, Hash(z + 3, x) < 0.45f, 0.85f + Hash(z, x) * 0.3f);
        }
        foreach (var t in new[] { new Vector2(16, 17), new Vector2(7, 15), new Vector2(15, 16), new Vector2(9, 17) }) Tree(stat, t.x + 0.5f, t.y + 0.5f, false, 1f);
        Sph(stat, 8.5f, 0.12f, 14.5f, 0.34f, 0.22f, 0.28f, "#a8a29a");

        // Bauernhaus, Scheune mit Silo
        House(stat, 6, 6, 0.35f, 2.45f, 0.4f, 2.35f, 1.05f, 0.8f, "#fff1d6", "#4f7fc4", true);
        var barn = Group("Scheune", world, "barn", 0, new Vector3(11.5f, 1, 7.5f), new Vector3(3, 2, 3));
        House(barn, 10, 6, 0.15f, 2.2f, 0.75f, 2.8f, 1.25f, 0.95f, "#c8402f", "#7a2218", false);
        Box(barn, 10.85f, 0, 8.8f, 11.5f, 0.95f, 8.84f, "#fff4e0"); Box(barn, 10.9f, 0, 8.82f, 11.45f, 0.9f, 8.86f, "#8f2a1f");
        Cyl(barn, 12.5f, 6.5f, 0, 2.4f, 0.38f, "#c3ccd6", 0.6f); Sph(barn, 12.5f, 2.4f, 6.5f, 0.38f, 0.3f, 0.38f, "#a13526");
        Box(barn, 12.3f, 0, 8.3f, 12.8f, 0.28f, 8.8f, "#e8c56a");
        // Auftragstafel
        var board = Group("Tafel", world, "board", 0, new Vector3(15, 0.8f, 6.5f), new Vector3(2, 1.6f, 1));
        Cyl(board, 14.32f, 6.5f, 0, 1.4f, 0.05f, "#6e4a2a"); Cyl(board, 15.68f, 6.5f, 0, 1.4f, 0.05f, "#6e4a2a");
        Box(board, 14.25f, 0.48f, 6.46f, 15.75f, 1.32f, 6.54f, "#a8784a");
        Box(board, 14.4f, 0.65f, 6.54f, 14.7f, 1.15f, 6.56f, "#fffdf2"); Box(board, 14.85f, 0.65f, 6.54f, 15.15f, 1.15f, 6.56f, "#fff4c2"); Box(board, 15.3f, 0.65f, 6.54f, 15.6f, 1.15f, 6.56f, "#fffdf2");
        Box(board, 14.2f, 1.36f, 6.38f, 15.8f, 1.42f, 6.62f, "#8f2a1f");
        // Hofladen
        var shop = Group("Hofladen", world, "barn", 0, new Vector3(15, 0.6f, 9), new Vector3(2, 1.2f, 2));
        foreach (var c in new[] { new Vector2(14.28f, 8.35f), new Vector2(15.72f, 8.35f), new Vector2(14.28f, 9.62f), new Vector2(15.72f, 9.62f) }) Cyl(shop, c.x, c.y, 0, 1.25f, 0.05f, "#6e4a2a");
        Box(shop, 14.32f, 0, 8.95f, 15.7f, 0.45f, 9.55f, "#a8784a");
        for (int i = 0; i < 8; i++) { var a = Box(shop, 14.15f + i * 0.2125f, 1.2f, 8.2f, 14.15f + (i + 1) * 0.2125f, 1.24f, 9.85f, i % 2 == 0 ? "#d6302a" : "#fffaf0"); a.transform.localRotation = Quaternion.Euler(-8, 0, 0); }
        // Hühnerstall
        var coop = Group("Huehnerstall", world, "coop", 0, new Vector3(7.5f, 0.4f, 11.5f), new Vector3(3, 0.8f, 3));
        Box(coop, 6.05f, 0, 10.05f, 8.95f, 0.02f, 12.95f, "#e6c97a");
        Fence(coop, 6.05f, 10.05f, 8.95f, 10.05f); Fence(coop, 6.05f, 10.05f, 6.05f, 12.95f); Fence(coop, 6.05f, 12.95f, 8.95f, 12.95f); Fence(coop, 8.95f, 10.05f, 8.95f, 12.95f);
        House(coop, 6, 10, 0.25f, 1.55f, 0.25f, 1.35f, 0.6f, 0.45f, "#f0c98a", "#c4583a", false);
        // Futtermühle und Bäckerei
        var mill = Group("Futtermuehle", world, "mill", 0, new Vector3(11, 0.8f, 11), new Vector3(2, 1.6f, 2));
        House(mill, 10, 10, 0.22f, 1.78f, 0.3f, 1.8f, 0.85f, 0.6f, "#f0c46a", "#9a6a2a", false);
        for (int i = 0; i < 4; i++) { var s = Box(mill, -0.06f, 0, -0.38f, 0.06f, 0.75f, 0.38f, "#fff8e6"); s.transform.localPosition = new Vector3(11.86f, 1.1f, 11.05f); s.transform.localRotation = Quaternion.Euler(i * 90 + 20, 0, 0); s.transform.localScale = new Vector3(0.03f, 1.5f, 0.24f); }
        var bak = Group("Baeckerei", world, "bakery", 0, new Vector3(13, 0.8f, 11), new Vector3(2, 1.6f, 2));
        House(bak, 12, 10, 0.22f, 1.78f, 0.3f, 1.8f, 0.85f, 0.6f, "#f7d3a0", "#c4583a", true);
        // Felder
        for (int i = 0; i < S.fields.Count; i++)
        {
            var f = S.fields[i];
            var fg = Group("Feld" + i, world, "field", i, new Vector3(f.x + 0.5f, 0.15f, f.y + 0.5f), new Vector3(1, 0.3f, 1));
            Box(fg, f.x + 0.04f, 0, f.y + 0.04f, f.x + 0.96f, 0.07f, f.y + 0.96f, "#7a4a26");
            foreach (float b in new[] { 0.22f, 0.42f, 0.62f, 0.82f }) Box(fg, f.x + 0.08f, 0.07f, f.y + b - 0.025f, f.x + 0.92f, 0.1f, f.y + b + 0.025f, "#5a361b");
        }
        StaticBatchingUtility.Combine(stat.gameObject);
        dyn = new GameObject("Lebendig").transform;
    }

    static float Hash(int a, int b) { float x = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f; return x - Mathf.Floor(x); }

    // ---------- Veränderliche Teile: Pflanzen, Hühner, Fertig-Anzeigen ----------
    string StageKey()
    {
        long t = Now(); var sb = new System.Text.StringBuilder();
        foreach (var f in S.fields) sb.Append(f.c).Append(f.c == "" ? 0 : (t >= f.e ? 3 : (t - f.s) * 2 < (f.e - f.s) ? 1 : 2));
        foreach (var h in S.hens) sb.Append(h.e == 0 ? 'h' : t >= h.e ? 'r' : 'b');
        sb.Append(S.mill.Exists(j => j.e <= t)).Append(S.bakery.Exists(j => j.e <= t));
        return sb.ToString();
    }
    void RefreshDynamic()
    {
        stateKey = StageKey();
        foreach (Transform c in dyn) Destroy(c.gameObject);
        long t = Now();
        Vector2[] spots = { new Vector2(0.28f, 0.28f), new Vector2(0.72f, 0.28f), new Vector2(0.5f, 0.5f), new Vector2(0.28f, 0.72f), new Vector2(0.72f, 0.72f) };
        foreach (var f in S.fields)
        {
            if (f.c == "") continue;
            bool ready = t >= f.e; float p = Mathf.Clamp01((t - f.s) / (float)Mathf.Max(1, f.e - f.s));
            foreach (var sp in spots)
            {
                float x = f.x + sp.x, z = f.y + sp.y;
                if (!ready && p < 0.5f) { Sph(dyn, x, 0.12f, z, 0.07f, 0.05f, 0.07f, "#6ccf45"); continue; }
                float s = ready ? 1f : 0.65f;
                if (f.c == "wheat") { Cyl(dyn, x, z, 0.07f, 0.07f + 0.36f * s, 0.014f, "#c9a44a"); if (ready) Sph(dyn, x, 0.47f, z, 0.04f, 0.1f, 0.04f, "#f0c44a", 0.3f); }
                else { Cyl(dyn, x, z, 0.07f, 0.07f + 0.5f * s, 0.03f, "#5aa832"); if (ready) Sph(dyn, x + 0.04f, 0.42f, z, 0.045f, 0.1f, 0.045f, "#f6c932", 0.3f); }
            }
        }
        Vector2[] hs = { new Vector2(7.9f, 10.95f), new Vector2(8.45f, 11.35f), new Vector2(7.75f, 11.7f), new Vector2(8.5f, 12.2f), new Vector2(7.3f, 12.3f), new Vector2(6.65f, 12.15f) };
        for (int i = 0; i < S.hens.Count && i < 6; i++)
        {
            float x = hs[i].x, z = hs[i].y;
            Sph(dyn, x, 0.15f, z, 0.11f, 0.09f, 0.08f, "#f6f2ea");
            Sph(dyn, x + 0.09f, 0.25f, z, 0.05f, 0.05f, 0.04f, "#f6f2ea");
            Sph(dyn, x + 0.095f, 0.3f, z, 0.03f, 0.022f, 0.01f, "#d6201f");
            Cyl(dyn, x + 0.135f, z, 0.24f, 0.25f, 0.016f, "#f0a020");
            if (S.hens[i].e > 0 && t >= S.hens[i].e) Sph(dyn, x, 0.55f, z, 0.06f, 0.08f, 0.06f, "#fbf1df", 0.4f);
        }
        if (S.mill.Exists(j => j.e <= t)) Sph(dyn, 11f, 2.2f, 11f, 0.18f, 0.18f, 0.18f, "#5cb83a", 0.5f);
        if (S.bakery.Exists(j => j.e <= t)) Sph(dyn, 13f, 2.2f, 11f, 0.18f, 0.18f, 0.18f, "#5cb83a", 0.5f);
    }
    void Tick() { if (StageKey() != stateKey) RefreshDynamic(); }

    // ---------- Spielregeln ----------
    int Has(string k) { var i = S.inv.Find(x => x.k == k); return i == null ? 0 : i.n; }
    int Used() { int u = 0; foreach (var i in S.inv) u += i.n; return u; }
    bool Add(string k, int n)
    {
        if (Used() + n > S.cap) { Toast("Scheune voll!"); return false; }
        var i = S.inv.Find(x => x.k == k); if (i == null) { i = new Item { k = k }; S.inv.Add(i); }
        i.n += n; return true;
    }
    void Take(string k, int n) { var i = S.inv.Find(x => x.k == k); if (i == null) return; i.n -= n; if (i.n <= 0) S.inv.Remove(i); }
    int Need(int l) { return Mathf.RoundToInt(12 * Mathf.Pow(l, 1.5f)) + 8; }
    void GainXP(int n)
    {
        S.xp += n;
        while (S.xp >= Need(S.lv)) { S.xp -= Need(S.lv); S.lv++; S.coins += 10 * S.lv; Toast("Level " + S.lv + "! +" + (10 * S.lv) + " Münzen"); }
    }
    void Toast(string m) { toast = m; toastT = Time.time + 2.6f; }
    void Commit() { FillOrders(); Save(); RefreshDynamic(); }

    void Act(string kind, int idx)
    {
        long t = Now();
        if (kind == "field")
        {
            var f = S.fields[idx];
            if (f.c != "" && t >= f.e) { if (Add(f.c, 2)) { GainXP(f.c == "wheat" ? 1 : 2); Toast("+2 " + NAME[f.c]); f.c = ""; } }
            else if (f.c == "")
            {
                if (Has(seed) > 0) Take(seed, 1); else if (S.coins >= (seed == "wheat" ? 1 : 2)) S.coins -= seed == "wheat" ? 1 : 2; else { Toast("Kein Saatgut und zu wenig Münzen."); return; }
                f.c = seed; f.s = t; f.e = t + GROW[seed] * 1000L;
            }
            else Toast(NAME[f.c] + " wächst noch " + Fmt(f.e - t));
        }
        else if (kind == "coop")
        {
            int got = 0, fed = 0;
            foreach (var h in S.hens) if (h.e > 0 && t >= h.e && Add("egg", 1)) { h.e = 0; got++; }
            foreach (var h in S.hens) if (h.e == 0 && Has("cfeed") > 0) { Take("cfeed", 1); h.s = t; h.e = t + 30000; fed++; }
            if (got > 0) { GainXP(2 * got); Toast("+" + got + " Ei"); }
            else if (fed > 0) Toast(fed + "× gefüttert");
            else Toast(S.hens.Exists(h => h.e == 0) ? "Kein Hühnerfutter – stelle es in der Futtermühle her." : "Die Hühner sind beschäftigt.");
        }
        else if (kind == "mill" || kind == "bakery")
        {
            var q = kind == "mill" ? S.mill : S.bakery; int got = 0;
            while (q.Count > 0 && q[0].e <= t && Add(q[0].o, q[0].q)) { GainXP(Mathf.CeilToInt(VAL[q[0].o] / 5f) * q[0].q); got++; q.RemoveAt(0); }
            if (got == 0) panel = kind; else Toast("Eingesammelt!");
        }
        else if (kind == "board") panel = "orders";
        else if (kind == "barn") panel = "barn";
        Commit();
    }
    void Make(string kind)
    {
        var q = kind == "mill" ? S.mill : S.bakery;
        if (q.Count >= 3) { Toast("Warteschlange voll."); return; }
        if (kind == "mill") { if (Has("wheat") < 2 || Has("corn") < 1) { Toast("Brauche 2 Weizen und 1 Mais."); return; } Take("wheat", 2); Take("corn", 1); }
        else { if (Has("wheat") < 3) { Toast("Brauche 3 Weizen."); return; } Take("wheat", 3); }
        long s = Now(); foreach (var j in q) s = Math.Max(s, j.e);
        q.Add(new Job { o = kind == "mill" ? "cfeed" : "bread", q = kind == "mill" ? 3 : 1, s = s, e = s + (kind == "mill" ? 20000 : 40000) });
        Commit();
    }
    void FillOrders()
    {
        var pool = new List<string> { "wheat", "corn", "egg", "bread" };
        while (S.orders.Count < 3)
        {
            var o = new Order { who = WHO[rng.Next(WHO.Length)] }; int tot = 0; int n = 1 + rng.Next(2);
            for (int i = 0; i < n; i++)
            {
                string k = pool[rng.Next(pool.Count)]; if (o.it.Exists(x => x.k == k)) continue;
                int q = VAL[k] <= 4 ? 2 + rng.Next(4) : 1 + rng.Next(3); o.it.Add(new Item { k = k, n = q }); tot += VAL[k] * q;
            }
            o.coins = Mathf.RoundToInt(tot * 1.35f) + 3; o.xp = Mathf.Max(2, tot / 3); S.orders.Add(o);
        }
    }
    static string Fmt(long ms) { long s = Math.Max(0, (ms + 999) / 1000); return s < 60 ? s + " s" : (s / 60) + " m " + (s % 60).ToString("00") + " s"; }

    // ---------- Speichern ----------
    void Load()
    {
        string j = PlayerPrefs.GetString("sonnenhof", "");
        if (j != "") { try { S = JsonUtility.FromJson<SaveData>(j); } catch { S = null; } }
        if (S == null || S.fields == null || S.fields.Count == 0)
        {
            S = new SaveData();
            S.inv.Add(new Item { k = "wheat", n = 8 }); S.inv.Add(new Item { k = "corn", n = 4 }); S.inv.Add(new Item { k = "cfeed", n = 2 });
            for (int x = 10; x < 13; x++) for (int z = 13; z < 15; z++) S.fields.Add(new FieldS { x = x, y = z });
            S.hens.Add(new Hen()); S.hens.Add(new Hen());
        }
        FillOrders();
    }
    void Save() { PlayerPrefs.SetString("sonnenhof", JsonUtility.ToJson(S)); PlayerPrefs.Save(); }
    void OnApplicationPause(bool p) { if (p) Save(); }

    // ---------- Kamera und Touch ----------
    Vector2 downPos; bool moved; float pinch0, dist0; Vector2 mid0; Vector3 target0;
    void UpdateCam()
    {
        pitch = Mathf.Clamp(pitch, 15f, 80f); dist = Mathf.Clamp(dist, 5f, 45f);
        target.x = Mathf.Clamp(target.x, 2f, 24f); target.z = Mathf.Clamp(target.z, 2f, 24f);
        var rot = Quaternion.Euler(pitch, yaw, 0f);
        cam.transform.position = target + rot * new Vector3(0, 0, -dist);
        cam.transform.LookAt(target);
    }
    bool OverGui(Vector2 screenPos)
    {
        float u = Ui(); var p = new Vector2(screenPos.x / u, (Screen.height - screenPos.y) / u);
        foreach (var r in guiRects) if (r.Contains(p)) return true; return false;
    }
    void Update()
    {
        if (Input.touchCount == 1)
        {
            var tc = Input.GetTouch(0);
            if (tc.phase == TouchPhase.Began) { downPos = tc.position; moved = false; }
            else if (tc.phase == TouchPhase.Moved)
            {
                if ((tc.position - downPos).magnitude > 12f) moved = true;
                if (moved && panel == "") { yaw += tc.deltaPosition.x * 0.25f; pitch -= tc.deltaPosition.y * 0.18f; UpdateCam(); }
            }
            else if (tc.phase == TouchPhase.Ended && !moved && !OverGui(tc.position) && panel == "") Tap(tc.position);
        }
        else if (Input.touchCount >= 2)
        {
            moved = true;
            var a = Input.GetTouch(0); var b = Input.GetTouch(1);
            float d = (a.position - b.position).magnitude; Vector2 m = (a.position + b.position) / 2;
            if (a.phase == TouchPhase.Began || b.phase == TouchPhase.Began) { pinch0 = d; dist0 = dist; mid0 = m; target0 = target; }
            else
            {
                dist = dist0 * pinch0 / Mathf.Max(1f, d);
                Vector2 dm = m - mid0; float k = dist * 0.0022f;
                var right = cam.transform.right; right.y = 0; right.Normalize();
                var fwd = Vector3.Cross(right, Vector3.up);
                target = target0 - right * dm.x * k + fwd * dm.y * k;
                UpdateCam();
            }
        }
        else
        {
            if (Input.GetMouseButtonDown(0)) { downPos = Input.mousePosition; moved = false; }
            if (Input.GetMouseButton(0) && ((Vector2)Input.mousePosition - downPos).magnitude > 6f && panel == "")
            { moved = true; yaw += Input.GetAxis("Mouse X") * 4f; pitch -= Input.GetAxis("Mouse Y") * 3f; UpdateCam(); }
            if (Input.GetMouseButtonUp(0) && !moved && !OverGui(Input.mousePosition) && panel == "") Tap(Input.mousePosition);
            float w = Input.mouseScrollDelta.y; if (w != 0) { dist *= Mathf.Exp(-w * 0.1f); UpdateCam(); }
        }
    }
    void Tap(Vector2 sp)
    {
        if (Physics.Raycast(cam.ScreenPointToRay(sp), out var hit, 300f))
        {
            var c = hit.collider.GetComponentInParent<Clickable>();
            if (c != null) Act(c.kind, c.idx);
        }
    }

    // ---------- Oberfläche ----------
    GUIStyle sBox, sBtn, sLbl, sBig, sToast; Texture2D tCard, tGold, tDark, tGreen;
    float Ui() { return Mathf.Max(1f, Mathf.Min(Screen.width / 420f, Screen.height / 860f)); }
    Texture2D Tex(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }
    void Styles()
    {
        if (sBox != null) return;
        tCard = Tex(new Color(1f, 0.98f, 0.94f, 0.97f)); tGold = Tex(C("#ffc42e")); tDark = Tex(new Color(0.2f, 0.15f, 0.06f, 0.92f)); tGreen = Tex(C("#5cb83a"));
        var ink = C("#33270f");
        sBox = new GUIStyle(GUI.skin.box) { normal = { background = tCard }, padding = new RectOffset(12, 12, 10, 10) };
        sBtn = new GUIStyle(GUI.skin.button) { fontSize = 17, fontStyle = FontStyle.Bold, normal = { background = tGold, textColor = ink }, hover = { background = tGold, textColor = ink }, active = { background = tGreen, textColor = Color.white } };
        sLbl = new GUIStyle(GUI.skin.label) { fontSize = 16, normal = { textColor = ink }, wordWrap = true };
        sBig = new GUIStyle(sLbl) { fontSize = 22, fontStyle = FontStyle.Bold };
        sToast = new GUIStyle(GUI.skin.box) { fontSize = 16, normal = { background = tDark, textColor = Color.white }, wordWrap = true, alignment = TextAnchor.MiddleCenter };
    }
    void OnGUI()
    {
        Styles(); float u = Ui(); GUI.matrix = Matrix4x4.Scale(new Vector3(u, u, 1)); float W = Screen.width / u, H = Screen.height / u;
        guiRects.Clear();
        var top = new Rect(8, 8 + Screen.safeArea.y / u * 0, W - 16, 46); guiRects.Add(top);
        GUI.Box(top, "", sBox);
        GUI.Label(new Rect(20, 18, W - 40, 30), "Münzen " + S.coins + "    Level " + S.lv + " (" + S.xp + "/" + Need(S.lv) + ")    Scheune " + Used() + "/" + S.cap, sLbl);
        var bar = new Rect(8, H - 74, W - 16, 66); guiRects.Add(bar); GUI.Box(bar, "", sBox);
        float bw = (W - 16 - 40) / 3;
        if (GUI.Button(new Rect(18, H - 64, bw, 46), "Aufträge", sBtn)) panel = panel == "orders" ? "" : "orders";
        if (GUI.Button(new Rect(28 + bw, H - 64, bw, 46), "Scheune", sBtn)) panel = panel == "barn" ? "" : "barn";
        if (GUI.Button(new Rect(38 + bw * 2, H - 64, bw, 46), "Saat: " + NAME[seed], sBtn)) seed = seed == "wheat" ? "corn" : "wheat";
        if (panel != "") DrawPanel(W, H);
        if (Time.time < toastT) { var tr = new Rect(W / 2 - 160, 64, 320, 44); GUI.Box(tr, toast, sToast); }
    }
    void DrawPanel(float W, float H)
    {
        var r = new Rect(12, H * 0.32f, W - 24, H * 0.68f - 84); guiRects.Add(r); GUI.Box(r, "", sBox);
        GUILayout.BeginArea(new Rect(r.x + 14, r.y + 10, r.width - 28, r.height - 20));
        long t = Now();
        if (panel == "orders")
        {
            GUILayout.Label("Auftragstafel", sBig);
            for (int i = 0; i < S.orders.Count; i++)
            {
                var o = S.orders[i]; bool ok = o.it.TrueForAll(x => Has(x.k) >= x.n);
                string txt = o.who + ": "; foreach (var x in o.it) txt += x.n + "× " + NAME[x.k] + " (" + Has(x.k) + ")  ";
                GUILayout.Label(txt + "→ " + o.coins + " Münzen, " + o.xp + " EP", sLbl);
                GUILayout.BeginHorizontal();
                GUI.enabled = ok;
                if (GUILayout.Button("Liefern", sBtn, GUILayout.Height(40))) { foreach (var x in o.it) Take(x.k, x.n); S.coins += o.coins; GainXP(o.xp); S.orders.RemoveAt(i); Commit(); GUI.enabled = true; GUILayout.EndHorizontal(); break; }
                GUI.enabled = true;
                if (GUILayout.Button("Ablehnen", sBtn, GUILayout.Height(40), GUILayout.Width(120))) { S.orders.RemoveAt(i); Commit(); GUILayout.EndHorizontal(); break; }
                GUILayout.EndHorizontal(); GUILayout.Space(6);
            }
        }
        else if (panel == "barn")
        {
            GUILayout.Label("Scheune · " + Used() + " von " + S.cap, sBig);
            foreach (var it in S.inv.ToArray())
            {
                GUILayout.BeginHorizontal(); GUILayout.Label(NAME[it.k] + ": " + it.n, sLbl);
                int price = Mathf.CeilToInt(VAL[it.k] * 0.6f);
                if (GUILayout.Button("Verkaufen +" + price, sBtn, GUILayout.Height(38), GUILayout.Width(170))) { Take(it.k, 1); S.coins += price; Commit(); }
                GUILayout.EndHorizontal();
            }
        }
        else if (panel == "mill" || panel == "bakery")
        {
            var q = panel == "mill" ? S.mill : S.bakery;
            GUILayout.Label(panel == "mill" ? "Futtermühle" : "Bäckerei", sBig);
            foreach (var j in q) GUILayout.Label(NAME[j.o] + (j.e <= t ? " – fertig (Gebäude antippen)" : j.s <= t ? " – noch " + Fmt(j.e - t) : " – wartet"), sLbl);
            GUILayout.Label(panel == "mill" ? "3× Hühnerfutter aus 2 Weizen + 1 Mais (20 s)" : "1× Brot aus 3 Weizen (40 s)", sLbl);
            if (GUILayout.Button("Herstellen", sBtn, GUILayout.Height(44))) Make(panel);
        }
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Schließen", sBtn, GUILayout.Height(44))) panel = "";
        GUILayout.EndArea();
    }
}
