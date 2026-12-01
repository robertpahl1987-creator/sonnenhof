// Sonnenhof – Unity-Version: 3D-Hof mit Echtzeitlicht, Schatten, Touch-Kamera und Spielablauf.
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
[Serializable] public class Animal { public string k; public long s, e; public string name = ""; public long pet; public bool sick; public long born; }
[Serializable] public class Job { public string o; public int q; public long s, e; }
[Serializable] public class Prod { public string id; public int lv = 1; public List<Job> q = new List<Job>(); public string perks = "", last = ""; }
[Serializable] public class Deco { public string k; public float x, z, r; }
[Serializable] public class Order { public string who; public List<Item> it = new List<Item>(); public int coins, xp; }
[Serializable] public class Wish { public string id; public List<Item> it = new List<Item>(); public int coins, xp, hearts; public bool done; public long next; }
[Serializable]
public class SaveData
{
    public int v = 2, coins = 60, xp = 0, lv = 1, cap = 50, capUp = 0;
    public bool pasture, dairy;
    public int areas;                                   // gekaufte Gebiete (Bitmaske)
    public List<string> codes = new List<string>();     // eingelöste Geschenk-Codes
    // Ausbau, Deko, Events, Sammelalbum und Erfolge
    public List<Prod> prods = new List<Prod>();
    public List<Deco> deco = new List<Deco>();
    public bool horse;
    public List<Item> stats = new List<Item>();         // Zähler (z. B. "got:bread", "orders")
    public List<string> album = new List<string>();     // Belohnung im Album schon abgeholt
    public List<string> ach = new List<string>();       // abgeholte Erfolge
    public string title = "";
    public int lastDay, streak, wheelDay, tokens, weekId, weekBase;
    public bool weekDone;
    public List<Item> inv = new List<Item>();
    public List<FieldS> fields = new List<FieldS>();
    public List<Animal> animals = new List<Animal>();
    public List<Job> mill = new List<Job>(), bakery = new List<Job>(), dairyQ = new List<Job>();
    public List<Order> orders = new List<Order>();
    public List<Wish> wishes = new List<Wish>();
    // Großer Ausbau (FarmMore)
    public List<Deco> chests = new List<Deco>();
    public string pet = "", petName = ""; public long petPet, petFind;
    public long helperUntil;
    public List<ShipBox> ship = new List<ShipBox>(); public int shipReward; public long shipBack;
    public List<Item> stall = new List<Item>();
    public List<Item> fishes = new List<Item>();
    public int showMonth, showScore, showPlace;
    public long guestDone;
    public int story;
    public string buff = ""; public long buffUntil;
    public string passId = ""; public int passPts, passClaim;
    public string wishK = ""; public int wishN = 3;
    public int contestClaim;
    public long shelter, water;
    // Komfort und Erlebnis (FarmComfort)
    public int tut;
    public List<string> diary = new List<string>();
    public List<string> miles = new List<string>();
    public int paperDay, paperBase; public bool paperDone;
    public string farmName = "";
    public int night0, night1;
    // Gebäude-Ausbau (FarmUpgrade)
    public int millLv = 1, bakeryLv = 1, dairyLv = 1, coopLv = 1, pastureLv = 1, siloLv;
    public string millPk = "", bakeryPk = "", dairyPk = "", millLast = "", bakeryLast = "", dairyLast = "";
    public bool fWater, fFert, fFoil;
    // Paket 3 (FarmPlus)
    public int sickDay, dogSkill, dogTrain; public long dogTrainAt;
    public long rainUntil, sunUntil; public int weatherDay;
    public List<string> cards = new List<string>();
    public List<string> furniture = new List<string>();
    public int calMonth; public long calOpened;
    public int marketDay; public List<Item> marketSold = new List<Item>();
    public List<Trip> trips = new List<Trip>();
    public List<Item> vfriend = new List<Item>();
    public int swapDay; public List<int> swapDone = new List<int>();
    public int wagonMonth, wagonValue, wagonClaim;
    public int yearId; public List<Item> yearBase = new List<Item>();
    public int raceBest;
    public long workMilker, workBaker, workGardener; public int skillMilker, skillBaker, skillGardener;
    public int nbStart; public List<int> nbDone = new List<int>();
    public int islandLv; public long islandBack;
    public int wellDay, wellStreak;
    public int kidDay, kidHearts; public long kidFeed;
    public int classDay;
}

public class Recipe { public string o; public int q, t, lv; public string[] ink; public int[] inn; }
public class Villager { public string id, name, shirt, pants, skin, hair, hat; public int lv; public string[] say; }

public partial class Farm : MonoBehaviour
{
    // ---------- Spieldaten ----------
    static readonly Dictionary<string, string> NAME = new Dictionary<string, string> {
        {"wheat","Weizen"},{"corn","Mais"},{"carrot","Karotte"},{"egg","Ei"},{"milk","Milch"},
        {"cfeed","Hühnerfutter"},{"kfeed","Kuhfutter"},{"bread","Brot"},{"cream","Sahne"},{"cheese","Käse"},
        {"honey","Honig"},{"apple","Apfel"},{"juice","Apfelsaft"},{"wool","Wolle"},{"fabric","Stoff"},
        {"cake","Kuchen"},{"skewer","Gemüsespieß"},{"fish","Fisch"},{"smoked","Räucherfisch"},
        {"ore","Erz"},{"coal","Kohle"},{"gem","Edelstein"},{"tool","Werkzeug"},{"strawberry","Erdbeere"},{"tomato","Tomate"},{"pumpkin","Kürbis"},
        {"soup","Gemüsesuppe"},{"jam","Erdbeermarmelade"},{"stew","Kürbiseintopf"} };
    static readonly Dictionary<string, int> VAL = new Dictionary<string, int> {
        {"wheat",2},{"corn",4},{"carrot",7},{"egg",6},{"milk",10},{"cfeed",4},{"kfeed",8},{"bread",14},{"cream",26},{"cheese",40},
        {"honey",12},{"apple",5},{"juice",20},{"wool",15},{"fabric",45},{"cake",70},{"skewer",30},{"fish",10},{"smoked",35},
        {"ore",18},{"coal",14},{"gem",120},{"tool",60},{"strawberry",9},{"tomato",8},{"pumpkin",16},{"soup",45},{"jam",40},{"stew",55} };
    static readonly Dictionary<string, int> GROW = new Dictionary<string, int> { {"wheat",15},{"corn",40},{"carrot",80},{"asparagus",120},{"sunflower",100},{"pumpkin",150},{"kale",110} };
    static readonly Dictionary<string, int> CROPLV = new Dictionary<string, int> { {"wheat",1},{"corn",1},{"carrot",2},{"asparagus",3},{"sunflower",3},{"pumpkin",4},{"kale",3} };
    static readonly string[] SEEDS = { "wheat", "corn", "carrot", "asparagus", "sunflower", "pumpkin", "kale" };
    static readonly string[] WHO = { "Oma Hilde", "Opa Kurt", "Lena", "Koch Mario", "Marktfrau Ute", "Café Lotte", "Familie Kaya" };
    static readonly Dictionary<string, Recipe[]> REC = new Dictionary<string, Recipe[]> {
        {"mill", new[]{ new Recipe{o="cfeed",q=3,t=20,lv=1,ink=new[]{"wheat","corn"},inn=new[]{2,1}},
                        new Recipe{o="kfeed",q=3,t=30,lv=2,ink=new[]{"corn","carrot"},inn=new[]{2,1}} }},
        {"bakery", new[]{ new Recipe{o="bread",q=1,t=40,lv=1,ink=new[]{"wheat"},inn=new[]{3}} }},
        {"dairy", new[]{ new Recipe{o="cream",q=1,t=45,lv=3,ink=new[]{"milk"},inn=new[]{2}},
                         new Recipe{o="cheese",q=1,t=90,lv=3,ink=new[]{"milk"},inn=new[]{3}} }} };
    static readonly Villager[] VILL = {
        new Villager{id="hilde",name="Oma Hilde",lv=1,shirt="#c86bb0",pants="#5a4a8a",skin="#f2c9a8",hair="#eeeeee",hat="scarf",say=new[]{"Ich backe heute für meine Enkel – hilfst du mir?","Ach, wie schön dein Hof geworden ist!"}},
        new Villager{id="kurt",name="Opa Kurt",lv=1,shirt="#5b8f4a",pants="#6b5a3a",skin="#e9c09a",hair="#bdbdbd",hat="cap",say=new[]{"Mein Rücken zwickt – bringst du mir das vorbei?","Gute Arbeit, junger Freund!"}},
        new Villager{id="lena",name="Lena",lv=2,shirt="#f2a93b",pants="#3a6ea8",skin="#c98a62",hair="#3a2418",hat="",say=new[]{"Ich plane ein Picknick am Teich!","Danke, du bist die Beste!"}},
        new Villager{id="mario",name="Koch Mario",lv=3,shirt="#ffffff",pants="#333333",skin="#f0c4a0",hair="#2a1a10",hat="chef",say=new[]{"Mein Gasthaus braucht Nachschub!","Perfetto! Das wird ein Festessen."}} };
    static readonly Vector2Int[] FIELD_SLOTS = {
        new Vector2Int(10,13), new Vector2Int(11,13), new Vector2Int(12,13), new Vector2Int(10,14), new Vector2Int(11,14), new Vector2Int(12,14),
        new Vector2Int(13,13), new Vector2Int(13,14), new Vector2Int(10,15), new Vector2Int(11,15), new Vector2Int(12,15), new Vector2Int(13,15),
        new Vector2Int(10,16), new Vector2Int(11,16), new Vector2Int(12,16), new Vector2Int(13,16) };

    // Gebietserweiterungen rund um den Hof: Wald wird gerodet, es gibt Platz für weitere Felder
    class Area { public string name; public RectInt r; public int cost, lv; public Vector2Int[] slots; }
    static Vector2Int[] Grid(int x0, int z0, int w, int h) { var l = new List<Vector2Int>(); for (int z = z0; z < z0 + h; z++) for (int x = x0; x < x0 + w; x++) l.Add(new Vector2Int(x, z)); return l.ToArray(); }
    static readonly Area[] AREAS = {
        new Area{ name = "Nordwiese", r = new RectInt(6, 18, 12, 4), cost = 400, lv = 3, slots = Grid(9, 19, 6, 2) },
        new Area{ name = "Ostkoppel", r = new RectInt(18, 6, 4, 12), cost = 900, lv = 5, slots = Grid(19, 8, 2, 6) },
        new Area{ name = "Westhang", r = new RectInt(2, 6, 4, 12), cost = 1800, lv = 8, slots = Grid(3, 8, 2, 6) },
        new Area{ name = "Südacker", r = new RectInt(6, 2, 12, 4), cost = 3500, lv = 11, slots = Grid(9, 3, 6, 2) } };
    bool AreaOwned(int i) { return (S.areas & (1 << i)) != 0; }
    /// Alle Feldplätze: Grundstock auf dem Hof plus die der gekauften Gebiete
    List<Vector2Int> Slots()
    {
        var l = new List<Vector2Int>(FIELD_SLOTS);
        for (int i = 0; i < AREAS.Length; i++) if (AreaOwned(i) && i != clearingArea) l.AddRange(AREAS[i].slots);
        return l;
    }
    int OwnedAreas() { int n = 0; for (int i = 0; i < AREAS.Length; i++) if (AreaOwned(i)) n++; return n; }

    // ---------- Zustand ----------
    SaveData S;
    Camera cam; Light sun;
    Transform world, opt, dyn, sails, boat;
    List<Vector3> chimneys = new List<Vector3>();
    Material baseMat;
    readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    float yaw = 45f, pitch = 38f, dist = 20f;
    Vector3 target = new Vector3(12f, 0f, 12f);
    string seed = "wheat", panel = "", toast = "", stateKey = "", optKey = "";
    int panelIdx, quality = 2;
    float toastT;
    Vector2 scroll;
    readonly System.Random rng = new System.Random();
    readonly List<Rect> guiRects = new List<Rect>();

    class Walker { public Transform t; public Vector3 a, b; public float t0, t1, wait; public int vi; }
    readonly List<Walker> walkers = new List<Walker>();
    readonly List<Vector3> walkPoints = new List<Vector3>();

    static long Now() { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); }

    // ---------- Start ----------
    void Start()
    {
        Screen.autorotateToPortrait = true; Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true; Screen.autorotateToLandscapeRight = true;
        Screen.orientation = ScreenOrientation.AutoRotation;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        // Vorlage aus Resources (enthält den Standard-Shader im APK), sonst Rückfall
        baseMat = Resources.Load<Material>("SonnenhofBase");
        if (baseMat == null)
        {
            var sh = Shader.Find("Standard");
            if (sh != null) baseMat = new Material(sh);
            else
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                baseMat = tmp.GetComponent<Renderer>().sharedMaterial;
                Destroy(tmp);
            }
        }
        Creatures.MatMaker = (col, g) => M("#" + ColorUtility.ToHtmlStringRGB(col), g);
        quality = PlayerPrefs.GetInt("quality", 2);
        Load();
        SetupScene();
        ApplyQuality();
        BuildWorld();
        RebuildOptional();
        RefreshDynamic();
        SpawnVillagers();
        StartExtra();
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

        sun = new GameObject("Sonne").AddComponent<Light>();
        sun.type = LightType.Directional;
        // Warmes Nachmittagslicht mit längeren, weichen Schatten
        sun.color = new Color(1f, 0.92f, 0.78f);
        sun.intensity = 1.3f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.72f;
        sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.3f;
        sun.transform.rotation = Quaternion.Euler(36f, -42f, 0f);
        // schwaches Gegenlicht (Himmel), damit Schattenseiten nicht flach wirken
        var fill = new GameObject("Himmelslicht").AddComponent<Light>();
        fill.type = LightType.Directional; fill.color = new Color(0.62f, 0.74f, 0.95f); fill.intensity = 0.22f;
        fill.shadows = LightShadows.None; fill.transform.rotation = Quaternion.Euler(30f, 140f, 0f);

        var sky = Resources.Load<Material>("SonnenhofSky");
        if (sky != null)
        {
            sky = new Material(sky);
            RenderSettings.skybox = sky;
            cam.clearFlags = CameraClearFlags.Skybox;
            RenderSettings.sun = sun;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.56f, 0.66f, 0.82f);
        RenderSettings.ambientEquatorColor = new Color(0.46f, 0.48f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.24f, 0.21f, 0.16f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.74f, 0.82f, 0.88f);
        RenderSettings.fogStartDistance = 35f; RenderSettings.fogEndDistance = 140f;
        UpdateCam();
    }

    // Grafikstufen: 0 Akku sparen, 1 Hoch, 2 Ultra, 3 8K
    void ApplyQuality()
    {
        int[] aa = { 0, 2, 4, 8 };
        float[] scale = { 0.7f, 1f, 1f, 1f };
        float[] sd = { 40f, 60f, 80f, 110f };
        ShadowResolution[] sr = { ShadowResolution.Medium, ShadowResolution.High, ShadowResolution.VeryHigh, ShadowResolution.VeryHigh };
        QualitySettings.antiAliasing = aa[quality];
        QualitySettings.shadows = quality == 0 ? ShadowQuality.HardOnly : ShadowQuality.All;
        QualitySettings.shadowResolution = sr[quality];
        QualitySettings.shadowDistance = sd[quality];
        QualitySettings.shadowCascades = quality >= 3 ? 4 : 2;
        QualitySettings.anisotropicFiltering = quality >= 2 ? AnisotropicFiltering.ForceEnable : AnisotropicFiltering.Enable;
        Application.targetFrameRate = quality == 0 ? 30 : 60;
        if (sun != null) sun.shadows = quality == 0 ? LightShadows.Hard : LightShadows.Soft;
        int w = Display.main.systemWidth, h = Display.main.systemHeight;
        if (w > 0 && h > 0) Screen.SetResolution(Mathf.RoundToInt(w * scale[quality]), Mathf.RoundToInt(h * scale[quality]), true);
        PlayerPrefs.SetInt("quality", quality);
    }

    // ---------- Materialien und Bausteine ----------
    static Color C(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }
    Material M(string hex, float gloss = 0.12f)
    {
        string key = hex + "|" + gloss;
        Material m;
        if (mats.TryGetValue(key, out m)) return m;
        m = new Material(baseMat);
        var kind = Look.KindOf(hex);
        Color col = Look.Natural(C(hex), kind);
        if (kind != Look.Kind.None && quality > 0)
        {
            // Oberfläche mit Struktur; farbige Texturen (Gras, Erde, Wasser …) nur leicht tönen
            m.mainTexture = Look.Texture(kind);
            float tile = 1f / Look.Tile(kind);
            m.mainTextureScale = new Vector2(tile, tile);
            if (Look.Colored(kind)) col = Color.Lerp(Color.white, col, 0.25f) * 1.05f;
            else col *= 1.12f;
            if (kind == Look.Kind.Water) gloss = 0.92f;
            if (kind == Look.Kind.Roof) gloss = 0.18f;
        }
        col.a = 1f;
        m.color = col;
        m.SetFloat("_Glossiness", gloss);
        mats[key] = m; return m;
    }
    GameObject Prim(PrimitiveType t, Transform p, Vector3 pos, Vector3 scale, string hex, float gloss = 0.12f, bool keepCollider = false)
    {
        var g = GameObject.CreatePrimitive(t);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos; g.transform.localScale = scale;
        if (t == PrimitiveType.Cube) g.GetComponent<MeshFilter>().sharedMesh = Look.Cube(scale);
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

    // Satteldach als eigenes Netz (zwei Dachflächen, zwei Giebel, beidseitig)
    void Roof(Transform p, float x0, float x1, float z0, float z1, float y, float h, string roofHex, string wallHex)
    {
        float o = 0.14f, zm = (z0 + z1) / 2;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t0 = new List<int>(); var t1 = new List<int>(); var uvs = new List<Vector2>();
        float yb = y - 0.05f, slope = Mathf.Sqrt(h * h + (zm - z0 + o) * (zm - z0 + o)) / Mathf.Max(0.01f, h + 0.05f);
        Func<Vector3, Vector3, Vector2> UV = (q, nn) => Mathf.Abs(nn.x) > 0.5f ? new Vector2(q.z, q.y) : new Vector2(q.x, (h - (q.y - yb)) * slope);
        Action<List<int>, Vector3, Vector3, Vector3> tri = (t, a, b, c) =>
        {
            Vector3 nn = Vector3.Cross(b - a, c - a).normalized; int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); n.Add(nn); n.Add(nn); n.Add(nn); t.Add(i); t.Add(i + 1); t.Add(i + 2);
            uvs.Add(UV(a, nn)); uvs.Add(UV(b, nn)); uvs.Add(UV(c, nn));
            i = v.Count; v.Add(a); v.Add(c); v.Add(b); n.Add(-nn); n.Add(-nn); n.Add(-nn); t.Add(i); t.Add(i + 1); t.Add(i + 2);
            uvs.Add(UV(a, nn)); uvs.Add(UV(c, nn)); uvs.Add(UV(b, nn));
        };
        Vector3 R0 = new Vector3(x0 - o, y + h, zm), R1 = new Vector3(x1 + o, y + h, zm);
        Vector3 F0 = new Vector3(x0 - o, y - 0.05f, z1 + o), F1 = new Vector3(x1 + o, y - 0.05f, z1 + o);
        Vector3 B0 = new Vector3(x0 - o, y - 0.05f, z0 - o), B1 = new Vector3(x1 + o, y - 0.05f, z0 - o);
        tri(t0, F0, F1, R1); tri(t0, F0, R1, R0); tri(t0, B0, R1, B1); tri(t0, B0, R0, R1);
        tri(t1, new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x0, y + h - 0.02f, zm));
        tri(t1, new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x1, y + h - 0.02f, zm));
        var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uvs); mesh.subMeshCount = 2;
        mesh.SetTriangles(t0, 0); mesh.SetTriangles(t1, 1); mesh.RecalculateBounds();
        var g = new GameObject("Dach"); g.transform.SetParent(p, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterials = new[] { M(roofHex, 0.2f), M(wallHex) };
    }
    void Window(Transform p, float x0, float x1, float y0, float y1, float z, bool onX)
    {
        float sw = (x1 - x0) * 0.45f;
        if (!onX)
        {
            Box(p, x0 - 0.05f, y0 - 0.06f, z, x1 + 0.05f, y0 - 0.025f, z + 0.07f, "#d8d0c4");           // Fensterbank
            Box(p, x0 - 0.03f - sw, y0, z + 0.01f, x0 - 0.03f, y1, z + 0.035f, "#3f6b4a");               // Läden
            Box(p, x1 + 0.03f, y0, z + 0.01f, x1 + 0.03f + sw, y1, z + 0.035f, "#3f6b4a");
        }
        else Box(p, z, y0 - 0.06f, x0 - 0.05f, z + 0.07f, y0 - 0.025f, x1 + 0.05f, "#d8d0c4");
        if (!onX) { Box(p, x0 - 0.03f, y0 - 0.03f, z, x1 + 0.03f, y1 + 0.03f, z + 0.025f, "#ffffff"); Box(p, x0, y0, z + 0.02f, x1, y1, z + 0.035f, "#8fc8ea", 0.85f); }
        else { Box(p, z, y0 - 0.03f, x0 - 0.03f, z + 0.025f, y1 + 0.03f, x1 + 0.03f, "#ffffff"); Box(p, z + 0.02f, y0, x0, z + 0.035f, y1, x1, "#8fc8ea", 0.85f); }
    }
    void House(Transform p, float X, float Z, float a0, float a1, float b0, float b1, float h, float rh, string wall, string roof, bool chimney)
    {
        // Steinsockel, Eckbalken, Fensterbänke und Fensterläden geben dem Haus Tiefe
        Box(p, X + a0 - 0.04f, 0, Z + b0 - 0.04f, X + a1 + 0.04f, 0.14f, Z + b1 + 0.04f, "#a8a29a");
        foreach (var c in new[] { new Vector2(a0, b0), new Vector2(a1, b0), new Vector2(a0, b1), new Vector2(a1, b1) })
            Box(p, X + c.x - 0.035f, 0.14f, Z + c.y - 0.035f, X + c.x + 0.035f, h, Z + c.y + 0.035f, "#6e4a2a");
        Box(p, X + a0 - 0.02f, h - 0.06f, Z + b1, X + a1 + 0.02f, h, Z + b1 + 0.03f, "#6e4a2a");
        if (chimneys != null && chimney) chimneys.Add(new Vector3(X + a1 - 0.49f, h + rh + 0.3f, Z + b0 + 0.41f));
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
    void Pen(Transform p, float x0, float z0, float x1, float z1, string ground)
    {
        Box(p, x0, 0, z0, x1, 0.02f, z1, ground);
        Fence(p, x0, z0, x1, z0); Fence(p, x0, z0, x0, z1); Fence(p, x0, z1, x1, z1); Fence(p, x1, z0, x1, z1);
    }
    void Tree(Transform p, float x, float z, bool pine, float s, int seed = int.MinValue)
    {
        if (pine)
        {
            Cyl(p, x, z, 0, 0.35f * s, 0.07f * s, "#7a5230");
            for (int i = 0; i < 3; i++) Prim(PrimitiveType.Capsule, p, new Vector3(x, (0.55f + i * 0.38f) * s, z), new Vector3((0.85f - i * 0.2f) * s, 0.45f * s, (0.85f - i * 0.2f) * s), i == 0 ? "#2f7a2a" : i == 1 ? "#3a8a30" : "#4a9a38");
            return;
        }
        Cyl(p, x, z, 0, 0.7f * s, 0.07f * s, "#7a5230");
        // Krone aus mehreren unregelmäßigen Laubballen in drei Grüntönen
        string[] g = { "#4f9e35", "#5aaa3c", "#468f30" };
        int seedT = seed != int.MinValue ? seed : Mathf.RoundToInt(x * 13 + z * 7);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 1.05f + Hash(seedT, i) * 0.8f, r = i == 0 ? 0f : 0.22f + Hash(i, seedT) * 0.12f;
            float yy = (0.95f + (i == 0 ? 0.12f : Hash(seedT + 1, i) * 0.25f - 0.1f)) * s;
            float rr = (i == 0 ? 0.42f : 0.26f + Hash(seedT + 2, i) * 0.1f) * s;
            Sph(p, x + Mathf.Cos(a) * r * s, yy, z + Mathf.Sin(a) * r * s, rr, rr * 0.88f, rr, g[(i + seedT) % 3]);
        }
    }
    Transform Group(string name, Transform parent, string kind = null, int idx = 0, Vector3 colCenter = default(Vector3), Vector3 colSize = default(Vector3))
    {
        var g = new GameObject(name).transform; g.SetParent(parent, false);
        if (kind != null)
        {
            var c = g.gameObject.AddComponent<Clickable>(); c.kind = kind; c.idx = idx;
            var bc = g.gameObject.AddComponent<BoxCollider>(); bc.center = colCenter; bc.size = colSize;
        }
        return g;
    }
    static float Hash(int a, int b) { float x = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f; return x - Mathf.Floor(x); }

    // ---------- Wald und Gebiete ----------
    Transform forest; int forestKey = -1;
    void BuildForest()
    {
        if (clearingArea >= 0 && forest != null) return;   // während der Rodung bleibt der Wald stehen
        int fk = S.areas * 1000 + S.prods.Count + (S.horse ? 500 : 0);
        if (forestKey == fk && forest != null) return;
        forestKey = fk;
        if (forest != null) Destroy(forest.gameObject);
        forest = new GameObject("Wald").transform; forest.SetParent(world, false);
        var trees = Group("Baeume", forest);
        for (int i = 0; i < AREAS.Length; i++) { areaTrees[i] = Group("GebietBaeume" + i, forest); signPos[i] = Vector3.zero; }
        for (int x = 2; x < 22; x++) for (int z = 2; z < 22; z++)
        {
            if (x >= 6 && x < 18 && z >= 6 && z < 18) continue;
            if (Hash(x, z) > 0.5f) continue;
            bool cleared = false;
            for (int i = 0; i < AREAS.Length; i++) if (AreaOwned(i) && AREAS[i].r.Contains(new Vector2Int(x, z))) cleared = true;
            if (LotUsed(x + 0.5f, z + 0.5f)) continue;
            if (cleared) { if (Hash(z, x + 5) < 0.12f) Tree(trees, x + 0.5f, z + 0.5f, false, 0.9f); continue; }   // ein paar Schattenbäume bleiben
            int ai = -1;
            for (int i = 0; i < AREAS.Length; i++) if (AREAS[i].r.Contains(new Vector2Int(x, z))) ai = i;
            if (ai >= 0)
            {   // Bäume in käuflichen Gebieten einzeln, damit Holzfäller sie fällen können
                var one = new GameObject("Baum").transform; one.SetParent(areaTrees[ai], false);
                one.localPosition = new Vector3(x + 0.5f, 0, z + 0.5f);
                Tree(one, 0, 0, Hash(z + 3, x) < 0.45f, 0.85f + Hash(z, x) * 0.3f, x * 13 + z * 7);
                continue;
            }
            Tree(trees, x + 0.5f, z + 0.5f, Hash(z + 3, x) < 0.45f, 0.85f + Hash(z, x) * 0.3f);
        }
        StaticBatchingUtility.Combine(trees.gameObject);
        // Schilder "Zu verkaufen" an den noch nicht gekauften Gebieten
        for (int i = 0; i < AREAS.Length; i++)
        {
            if (AreaOwned(i)) continue;
            var a = AREAS[i];
            Vector2 c = a.r.center;
            // Schild an der Hofseite des Gebiets
            Vector2 toYard = (new Vector2(12f, 12f) - c).normalized;
            Vector2 pos = c + toYard * (Mathf.Min(a.r.width, a.r.height) * 0.5f + 0.2f);
            var sg = Group("Gebiet" + i, forest, "area", i, new Vector3(pos.x, 0.7f, pos.y), new Vector3(1.4f, 1.4f, 1.4f));
            Cyl(sg, pos.x - 0.35f, pos.y, 0, 1.0f, 0.04f, "#6e4a2a"); Cyl(sg, pos.x + 0.35f, pos.y, 0, 1.0f, 0.04f, "#6e4a2a");
            var b = Box(sg, pos.x - 0.48f, 0.55f, pos.y - 0.03f, pos.x + 0.48f, 0.98f, pos.y + 0.03f, "#c8925a");
            b.transform.localRotation = Quaternion.Euler(0, Mathf.Atan2(toYard.x, toYard.y) * Mathf.Rad2Deg, 0);
            var mark = Sph(sg, pos.x, 1.2f, pos.y, 0.1f, 0.1f, 0.1f, "#ffc42e", 0.5f); mark.name = "Marke";
            signPos[i] = new Vector3(pos.x, 1.45f, pos.y); signObj[i] = sg;
        }
    }

    void BuyArea(int i)
    {
        var a = AREAS[i];
        if (AreaOwned(i) || S.lv < a.lv || S.coins < a.cost) return;
        S.coins -= a.cost; S.areas |= 1 << i; GainXP(10);
        StartClearing(i);
        Commit();
    }

    // ---------- Wege, Pflanzen, Leben ----------
    void Path(Transform p, Vector2 a, Vector2 b)
    {
        float len = Vector2.Distance(a, b); int n = Mathf.CeilToInt(len / 0.5f);
        for (int i = 0; i <= n; i++)
        {
            var q = Vector2.Lerp(a, b, i / (float)n);
            float w = 0.32f + Hash(Mathf.RoundToInt(q.x * 10), Mathf.RoundToInt(q.y * 10)) * 0.14f;
            var g = Box(p, q.x - w, -0.01f, q.y - w, q.x + w, 0.012f, q.y + w, "#9c7a52");
            g.transform.localRotation = Quaternion.Euler(0, Hash(i, n) * 90f, 0);
        }
    }

    void Decorate(Transform stat)
    {
        // Büsche entlang der Gebäude und am Waldrand
        var bushes = new[] { new Vector2(6.2f, 9.0f), new Vector2(8.8f, 6.3f), new Vector2(9.6f, 9.3f), new Vector2(13.4f, 6.4f), new Vector2(16.6f, 6.2f),
                             new Vector2(5.6f, 13.5f), new Vector2(17.8f, 9.6f), new Vector2(9.4f, 16.9f), new Vector2(13.8f, 17.4f), new Vector2(17.6f, 16.8f) };
        foreach (var b in bushes)
            for (int i = 0; i < 3; i++)
                Sph(stat, b.x + (i - 1) * 0.18f, 0.16f + Hash(i, (int)b.x) * 0.05f, b.y + Hash((int)b.y, i) * 0.14f, 0.2f, 0.17f, 0.2f, i == 1 ? "#468f30" : "#4f9e35");
        // Blumenbeete und einzelne Wildblumen
        string[] flower = { "#e64b5c", "#f5d33b", "#f3f0ea", "#8a5fd1", "#ff8a3d" };
        for (int i = 0; i < 160; i++)
        {
            float x = 4f + Hash(i, 71) * 17f, z = 4f + Hash(73, i) * 17f;
            if (x > 6 && x < 18 && z > 6 && z < 18 && !(x < 7 || z > 17 || x > 17)) continue;
            Cyl(stat, x, z, 0, 0.12f, 0.008f, "#3f7a2a");
            Sph(stat, x, 0.13f, z, 0.035f, 0.025f, 0.035f, flower[i % flower.Length], 0.2f);
        }
        // Heuballen und Holzstapel beleben den Hof
        foreach (var hb in new[] { new Vector2(13.2f, 8.9f), new Vector2(13.6f, 8.6f) })
        { var c = Cyl(stat, hb.x, hb.y, 0, 0.4f, 0.22f, "#e8c56a"); c.transform.localRotation = Quaternion.Euler(0, 0, 90); c.transform.localPosition = new Vector3(hb.x, 0.22f, hb.y); }
        for (int i = 0; i < 4; i++) { var l = Cyl(stat, 9.2f, 6.6f + i * 0.13f, 0, 0.6f, 0.06f, "#8a5a30"); l.transform.localRotation = Quaternion.Euler(0, 0, 90); l.transform.localPosition = new Vector3(9.2f, 0.06f + (i % 2) * 0.1f, 6.6f + i * 0.13f); }
        // Feldsteine
        for (int i = 0; i < 18; i++) { float x = 3f + Hash(i, 5) * 19f, z = 3f + Hash(5, i) * 19f; if (x > 6 && x < 18 && z > 6 && z < 18) continue; Sph(stat, x, 0.04f, z, 0.08f + Hash(i, 9) * 0.1f, 0.06f, 0.07f + Hash(9, i) * 0.08f, "#a8a29a"); }

        // Grashalme als ein einziges Netz (Menge je nach Grafikstufe)
        int count = new[] { 0, 2500, 5000, 8000 }[Mathf.Clamp(quality, 0, 3)];
        if (count > 0)
        {
            var pts = new List<Vector3>();
            int tries = 0;
            while (pts.Count < count && tries++ < count * 4)
            {
                float x = -6f + Hash(tries, 11) * 29.5f, z = -6f + Hash(13, tries) * 34f;
                bool inYard = x > 5.8f && x < 18.2f && z > 5.8f && z < 18.2f;
                if (inYard && Hash(tries, 17) > 0.25f) continue;           // im Hof nur wenig Gras
                if (Blocked(x, z)) continue;
                pts.Add(new Vector3(x, 0, z));
            }
            var gm = new GameObject("Gras"); gm.transform.SetParent(world, false);
            gm.AddComponent<MeshFilter>().sharedMesh = Look.Grass(pts, 7);
            var mr = gm.AddComponent<MeshRenderer>();
            var mat = new Material(baseMat); mat.mainTexture = Look.GrassBlades(); mat.color = Color.white; mat.SetFloat("_Glossiness", 0.05f);
            mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    /// Gebäude, Felder und Wege bekommen kein Gras
    bool Blocked(float x, float z)
    {
        Rect[] r = { new Rect(5.9f, 5.9f, 3f, 3f), new Rect(9.9f, 6.5f, 3.2f, 2.6f), new Rect(13.9f, 6f, 2.2f, 4.2f), new Rect(5.9f, 9.9f, 3.2f, 3.2f),
                     new Rect(9.9f, 9.9f, 4.2f, 2.2f), new Rect(13.9f, 10.9f, 4.2f, 4.2f), new Rect(5.9f, 13.9f, 2.2f, 2.2f), new Rect(23.4f, -30f, 60f, 90f) };
        foreach (var q in r) if (q.Contains(new Vector2(x, z))) return true;
        foreach (var f in FIELD_SLOTS) if (x > f.x - 0.1f && x < f.x + 1.1f && z > f.y - 0.1f && z < f.y + 1.1f) return true;
        foreach (var a in AREAS) foreach (var f in a.slots) if (x > f.x - 0.1f && x < f.x + 1.1f && z > f.y - 0.1f && z < f.y + 1.1f) return true;
        return false;
    }

    // Belebte Welt: Schmetterlinge, Vögel, Rauch aus den Schornsteinen, Enten, Wellen
    readonly List<Transform> butterflies = new List<Transform>(), birds = new List<Transform>(), puffs = new List<Transform>(), ducks = new List<Transform>();
    Material waterMat;
    void SpawnLife()
    {
        var life = new GameObject("Leben").transform; life.SetParent(world, false);
        string[] wing = { "#f5d33b", "#ffffff", "#ff8a3d", "#8fb8ff" };
        for (int i = 0; i < 8; i++)
        {
            var b = new GameObject("Schmetterling").transform; b.SetParent(life, false);
            for (int s = -1; s <= 1; s += 2)
            {
                var w = new GameObject("Fluegel").transform; w.SetParent(b, false);
                var q = Box(w, 0, -0.002f, -0.03f, 0.07f * s, 0.002f, 0.03f, wing[i % wing.Length], 0.3f);
                q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            butterflies.Add(b);
        }
        for (int i = 0; i < 5; i++)
        {
            var b = new GameObject("Vogel").transform; b.SetParent(life, false);
            for (int s = -1; s <= 1; s += 2)
            {
                var w = new GameObject("Fluegel").transform; w.SetParent(b, false);
                Box(w, 0, -0.01f, -0.05f, 0.28f * s, 0.01f, 0.05f, "#3a3a40");
            }
            Sph(b, 0, 0, 0, 0.05f, 0.04f, 0.09f, "#3a3a40");
            birds.Add(b);
        }
        for (int i = 0; i < 12; i++)
        {
            var pf = Sph(life, 0, -10, 0, 0.12f, 0.12f, 0.12f, "#d8d8d4", 0.05f).transform;
            pf.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            puffs.Add(pf);
        }
        for (int i = 0; i < 3; i++)
        {
            var d = new GameObject("Ente").transform; d.SetParent(life, false);
            Sph(d, 0, 0.06f, 0, 0.13f, 0.08f, 0.09f, i == 0 ? "#6b5a3a" : "#f3f0ea");
            Sph(d, 0.12f, 0.16f, 0, 0.06f, 0.06f, 0.055f, i == 0 ? "#2f6b3a" : "#f3f0ea");
            Sph(d, 0.18f, 0.15f, 0, 0.035f, 0.015f, 0.025f, "#f0a020");
            ducks.Add(d);
        }
        foreach (var r in world.GetComponentsInChildren<Renderer>())
            if (r.sharedMaterial != null && r.sharedMaterial == M("#2f95c8", 0.9f)) { waterMat = r.sharedMaterial; break; }
    }

    void UpdateLife()
    {
        float t = Time.time;
        for (int i = 0; i < butterflies.Count; i++)
        {
            var b = butterflies[i];
            float k = i * 1.7f, cx = 7f + (i % 4) * 3.2f, cz = 7f + (i / 4) * 6f;
            b.localPosition = new Vector3(cx + Mathf.Sin(t * 0.35f + k) * 2.2f + Mathf.Sin(t * 1.3f + k) * 0.3f,
                                         0.45f + Mathf.Abs(Mathf.Sin(t * 2.1f + k)) * 0.35f,
                                         cz + Mathf.Cos(t * 0.29f + k) * 2.2f);
            b.localRotation = Quaternion.Euler(0, -(t * 0.35f + k) * Mathf.Rad2Deg, 0);
            float flap = Mathf.Sin(t * 18f + k) * 60f;
            b.GetChild(0).localRotation = Quaternion.Euler(0, 0, flap); b.GetChild(1).localRotation = Quaternion.Euler(0, 0, -flap);
        }
        for (int i = 0; i < birds.Count; i++)
        {
            var b = birds[i];
            float a = t * 0.18f + i * 1.25f, r = 14f + i * 2f;
            b.localPosition = new Vector3(12f + Mathf.Cos(a) * r, 7f + i * 0.6f + Mathf.Sin(t * 0.5f + i) * 0.5f, 12f + Mathf.Sin(a) * r);
            b.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, Mathf.Sin(t + i) * 10f);
            float flap = Mathf.Sin(t * 6f + i) * 30f;
            b.GetChild(0).localRotation = Quaternion.Euler(0, 0, flap); b.GetChild(1).localRotation = Quaternion.Euler(0, 0, -flap);
        }
        if (chimneys.Count > 0)
            for (int i = 0; i < puffs.Count; i++)
            {
                var c = chimneys[i % chimneys.Count];
                float ph = (t * 0.25f + i / (float)puffs.Count) % 1f;
                puffs[i].localPosition = c + new Vector3(ph * 0.6f + Mathf.Sin(t + i) * 0.05f, ph * 1.6f, ph * 0.2f);
                float sc = Mathf.Sin(ph * Mathf.PI) * (0.12f + ph * 0.25f);
                puffs[i].localScale = new Vector3(sc, sc, sc);
            }
        for (int i = 0; i < ducks.Count; i++)
        {
            float a = t * 0.05f + i * 2.1f;
            var d = ducks[i];
            d.localPosition = new Vector3(30f + Mathf.Cos(a) * (3f + i), -0.18f + Mathf.Sin(t * 1.5f + i) * 0.015f, 8f + i * 3f + Mathf.Sin(a) * 2f);
            d.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg - 90f, 0);
        }
        if (waterMat != null) waterMat.mainTextureOffset = new Vector2(t * 0.004f, t * 0.0025f);
    }

    // ---------- Feste Welt ----------
    void BuildWorld()
    {
        world = new GameObject("Welt").transform;
        var stat = Group("Statisch", world);
        Box(stat, -20, -0.5f, -20, 24, 0, 44, "#4a8a30");
        Box(stat, 24, -0.5f, -20, 70, -0.18f, 44, "#2f95c8", 0.9f);
        Box(stat, 23.9f, -0.5f, -4, 24.9f, -0.04f, 28, "#f0d9a0");
        // Hof: durchgehende Wiese mit Struktur statt Schachbrett, dazu Trampelpfade
        for (int x = 6; x < 18; x++) for (int z = 6; z < 18; z++)
            if (Hash(z, x) < 0.35f) walkPoints.Add(new Vector3(x + 0.5f, 0, z + 0.5f));
        Path(stat, new Vector2(8.6f, 8.4f), new Vector2(11.2f, 9.0f));
        Path(stat, new Vector2(11.2f, 9.0f), new Vector2(15.0f, 7.2f));
        Path(stat, new Vector2(11.2f, 9.0f), new Vector2(11.2f, 12.0f));
        Path(stat, new Vector2(15.0f, 9.2f), new Vector2(23.8f, 12.0f));
        foreach (var t in new[] { new Vector2(16, 17), new Vector2(9, 17) }) Tree(stat, t.x + 0.5f, t.y + 0.5f, false, 1f);
        Sph(stat, 8.5f, 0.12f, 14.5f, 0.34f, 0.22f, 0.28f, "#a8a29a");

        House(stat, 6, 6, 0.35f, 2.45f, 0.4f, 2.35f, 1.05f, 0.8f, "#fff1d6", "#4f7fc4", true);
        var barn = Group("Scheune", world, "barn", 0, new Vector3(11.5f, 1, 7.5f), new Vector3(3, 2, 3));
        House(barn, 10, 6, 0.15f, 2.2f, 0.75f, 2.8f, 1.25f, 0.95f, "#c8402f", "#7a2218", false);
        Box(barn, 10.85f, 0, 8.8f, 11.5f, 0.95f, 8.84f, "#fff4e0"); Box(barn, 10.9f, 0, 8.82f, 11.45f, 0.9f, 8.86f, "#8f2a1f");
        Cyl(barn, 12.5f, 6.5f, 0, 2.4f, 0.38f, "#c3ccd6", 0.6f); Sph(barn, 12.5f, 2.4f, 6.5f, 0.38f, 0.3f, 0.38f, "#a13526");
        Box(barn, 12.3f, 0, 8.3f, 12.8f, 0.28f, 8.8f, "#e8c56a");
        var board = Group("Tafel", world, "board", 0, new Vector3(15, 0.8f, 6.5f), new Vector3(2, 1.6f, 1));
        Cyl(board, 14.32f, 6.5f, 0, 1.4f, 0.05f, "#6e4a2a"); Cyl(board, 15.68f, 6.5f, 0, 1.4f, 0.05f, "#6e4a2a");
        Box(board, 14.25f, 0.48f, 6.46f, 15.75f, 1.32f, 6.54f, "#a8784a");
        Box(board, 14.4f, 0.65f, 6.54f, 14.7f, 1.15f, 6.56f, "#fffdf2"); Box(board, 14.85f, 0.65f, 6.54f, 15.15f, 1.15f, 6.56f, "#fff4c2"); Box(board, 15.3f, 0.65f, 6.54f, 15.6f, 1.15f, 6.56f, "#fffdf2");
        Box(board, 14.2f, 1.36f, 6.38f, 15.8f, 1.42f, 6.62f, "#8f2a1f");
        var shop = Group("Hofladen", world, "barn", 0, new Vector3(15, 0.6f, 9), new Vector3(2, 1.2f, 2));
        foreach (var c in new[] { new Vector2(14.28f, 8.35f), new Vector2(15.72f, 8.35f), new Vector2(14.28f, 9.62f), new Vector2(15.72f, 9.62f) }) Cyl(shop, c.x, c.y, 0, 1.25f, 0.05f, "#6e4a2a");
        Box(shop, 14.32f, 0, 8.95f, 15.7f, 0.45f, 9.55f, "#a8784a");
        for (int i = 0; i < 8; i++) { var a = Box(shop, 14.15f + i * 0.2125f, 1.2f, 8.2f, 14.15f + (i + 1) * 0.2125f, 1.24f, 9.85f, i % 2 == 0 ? "#d6302a" : "#fffaf0"); a.transform.localRotation = Quaternion.Euler(-8, 0, 0); }
        var coop = Group("Huehnerstall", world, "coop", 0, new Vector3(7.5f, 0.4f, 11.5f), new Vector3(3, 0.8f, 3));
        Pen(coop, 6.05f, 10.05f, 8.95f, 12.95f, "#e6c97a");
        House(coop, 6, 10, 0.25f, 1.55f, 0.25f, 1.35f, 0.6f, 0.45f, "#f0c98a", "#c4583a", false);
        var mill = Group("Futtermuehle", world, "mill", 0, new Vector3(11, 0.8f, 11), new Vector3(2, 1.6f, 2));
        House(mill, 10, 10, 0.22f, 1.78f, 0.3f, 1.8f, 0.85f, 0.6f, "#f0c46a", "#9a6a2a", false);
        sails = new GameObject("Fluegel").transform; sails.SetParent(world, false); sails.localPosition = new Vector3(11.86f, 1.1f, 11.05f);
        for (int i = 0; i < 4; i++)
        {
            var arm = new GameObject("Arm").transform; arm.SetParent(sails, false); arm.localRotation = Quaternion.Euler(i * 90, 0, 0);
            Box(arm, -0.02f, 0.05f, -0.12f, 0.02f, 0.8f, 0.12f, "#fff8e6");
        }
        var bak = Group("Baeckerei", world, "bakery", 0, new Vector3(13, 0.8f, 11), new Vector3(2, 1.6f, 2));
        House(bak, 12, 10, 0.22f, 1.78f, 0.3f, 1.8f, 0.85f, 0.6f, "#f7d3a0", "#c4583a", true);
        // Hafen mit Boot
        for (int i = 0; i < 5; i++) Box(stat, 24.1f + i * 0.55f, 0.05f, 11.55f, 24.6f + i * 0.55f, 0.12f, 12.45f, "#c8925a");
        boat = new GameObject("Boot").transform; boat.SetParent(world, false); boat.localPosition = new Vector3(28.2f, 0, 12f);
        Box(boat, -1.2f, -0.1f, -0.4f, 1.2f, 0.35f, 0.4f, "#c8402f");
        Box(boat, -1.15f, 0.35f, -0.36f, 1.15f, 0.4f, 0.36f, "#c8925a");
        Cyl(boat, 0, 0, 0.35f, 2.4f, 0.04f, "#7a5230");
        Box(boat, 0.05f, 0.7f, -0.01f, 0.9f, 2.2f, 0.01f, "#fffaf0");
        Decorate(stat);
        StaticBatchingUtility.Combine(stat.gameObject);
        BuildForest();
        dyn = new GameObject("Lebendig").transform;
        SpawnLife();
    }

    // ---------- Kaufbare Teile: Felder, Kuhweide, Molkerei ----------
    void RebuildOptional()
    {
        if (world != null) { BuildForest(); RebuildExtraIfNeeded(); }
        optKey = S.fields.Count + "|" + S.pasture + "|" + S.dairy;
        if (opt != null) Destroy(opt.gameObject);
        opt = new GameObject("Ausbau").transform; opt.SetParent(world, false);
        for (int i = 0; i < S.fields.Count; i++)
        {
            var f = S.fields[i];
            var fg = Group("Feld" + i, opt, "field", i, new Vector3(f.x + 0.5f, 0.15f, f.y + 0.5f), new Vector3(1, 0.3f, 1));
            Box(fg, f.x + 0.04f, 0, f.y + 0.04f, f.x + 0.96f, 0.07f, f.y + 0.96f, "#7a4a26");
            foreach (float b in new[] { 0.22f, 0.42f, 0.62f, 0.82f }) Box(fg, f.x + 0.08f, 0.07f, f.y + b - 0.025f, f.x + 0.92f, 0.1f, f.y + b + 0.025f, "#5a361b");
        }
        if (S.pasture)
        {
            var pa = Group("Kuhweide", opt, "pasture", 0, new Vector3(16, 0.4f, 13), new Vector3(4, 0.8f, 4));
            Pen(pa, 14.05f, 11.05f, 17.95f, 14.95f, "#8fd15a");
            Box(pa, 14.4f, 0, 11.35f, 15.4f, 0.22f, 11.65f, "#7a5230");
            Box(pa, 14.45f, 0.18f, 11.4f, 15.35f, 0.21f, 11.6f, "#7fc4ea", 0.8f);
        }
        if (S.dairy)
        {
            var d = Group("Molkerei", opt, "dairy", 0, new Vector3(7, 0.8f, 15), new Vector3(2, 1.6f, 2));
            House(d, 6, 14, 0.22f, 1.78f, 0.3f, 1.8f, 0.85f, 0.6f, "#ffffff", "#5f96d6", true);
            Cyl(d, 7.3f, 15.95f, 0, 0.3f, 0.07f, "#dfe5ec", 0.7f); Cyl(d, 7.5f, 15.95f, 0, 0.3f, 0.07f, "#dfe5ec", 0.7f);
        }
    }

    // ---------- Veränderliche Teile ----------
    string StageKey()
    {
        long t = Now(); var sb = new System.Text.StringBuilder();
        foreach (var f in S.fields) sb.Append(f.c).Append(f.c == "" ? 0 : (t >= f.e ? 3 : (t - f.s) * 2 < (f.e - f.s) ? 1 : 2));
        foreach (var a in S.animals) sb.Append(a.k[0]).Append(a.e == 0 ? 'h' : t >= a.e ? 'r' : 'b');
        sb.Append(S.mill.Exists(j => j.e <= t)).Append(S.bakery.Exists(j => j.e <= t)).Append(S.dairyQ.Exists(j => j.e <= t));
        foreach (var pr in S.prods) sb.Append(pr.id).Append(pr.lv).Append(pr.q.Exists(j => j.e <= t));
        return sb.ToString();
    }
    void Chicken(Transform p, float x, float z, bool egg)
    {
        Sph(p, x, 0.15f, z, 0.11f, 0.09f, 0.08f, "#f6f2ea");
        Sph(p, x - 0.1f, 0.2f, z, 0.05f, 0.07f, 0.03f, "#ece4d4");
        Sph(p, x + 0.09f, 0.25f, z, 0.05f, 0.05f, 0.04f, "#f6f2ea");
        Sph(p, x + 0.095f, 0.3f, z, 0.03f, 0.022f, 0.01f, "#d6201f");
        Cyl(p, x + 0.135f, z, 0.24f, 0.25f, 0.016f, "#f0a020");
        if (egg) Sph(p, x, 0.55f, z, 0.06f, 0.08f, 0.06f, "#fbf1df", 0.4f);
    }
    void Cow(Transform p, float x, float z, bool milk)
    {
        foreach (var o in new[] { new Vector2(-0.2f, -0.08f), new Vector2(-0.2f, 0.08f), new Vector2(0.18f, -0.08f), new Vector2(0.18f, 0.08f) })
        { Cyl(p, x + o.x, z + o.y, 0.03f, 0.26f, 0.035f, "#f2eee6"); Cyl(p, x + o.x, z + o.y, 0f, 0.05f, 0.034f, "#2a2018"); }
        Sph(p, x, 0.36f, z, 0.3f, 0.15f, 0.15f, "#f6f3ee");
        Sph(p, x - 0.08f, 0.4f, z + 0.1f, 0.12f, 0.08f, 0.06f, "#222222");
        Sph(p, x + 0.12f, 0.37f, z - 0.11f, 0.09f, 0.07f, 0.05f, "#222222");
        Sph(p, x + 0.02f, 0.22f, z, 0.08f, 0.04f, 0.06f, "#f0a8b4");
        Sph(p, x + 0.36f, 0.43f, z, 0.11f, 0.09f, 0.08f, "#f6f3ee");
        Sph(p, x + 0.46f, 0.39f, z, 0.06f, 0.05f, 0.065f, "#ee9aaa");
        Sph(p, x + 0.33f, 0.52f, z + 0.09f, 0.04f, 0.015f, 0.05f, "#efe9de"); Sph(p, x + 0.33f, 0.52f, z - 0.09f, 0.04f, 0.015f, 0.05f, "#efe9de");
        if (milk) Cyl(p, x, z, 0.75f, 0.95f, 0.06f, "#ffffff", 0.6f);
    }
    // Lebende Tiere: bleiben bestehen (laufen, picken, grasen), nur Ei/Milch-Anzeige wechselt
    Transform animalRoot;
    readonly List<ChickenFigure> hens = new List<ChickenFigure>();
    readonly List<CowFigure> cows = new List<CowFigure>();
    void SyncAnimals(long t, Vector2[] hs, Vector2[] cs)
    {
        if (animalRoot == null) { animalRoot = new GameObject("Tiere").transform; animalRoot.SetParent(world, false); }
        int hc = Mathf.Min(Count("chicken"), 6), cc = S.pasture ? Mathf.Min(Count("cow"), 6) : 0;
        string[] feathers = { "#f4efe6", "#a5592a", "#c98a4a", "#f4efe6", "#7a4a2a", "#e8dcc6" };
        while (hens.Count > hc) { Destroy(hens[hens.Count - 1].gameObject); hens.RemoveAt(hens.Count - 1); }
        while (cows.Count > cc) { Destroy(cows[cows.Count - 1].gameObject); cows.RemoveAt(cows.Count - 1); }
        while (hens.Count < hc)
        {
            int i = hens.Count;
            var h = ChickenFigure.Create(animalRoot, new Vector3(hs[i].x, 0, hs[i].y), 0.36f, 0.3f, C(feathers[i]));
            var egg = Sph(h.transform, 0, 0.55f, 0, 0.06f, 0.08f, 0.06f, "#fbf1df", 0.4f); egg.name = "Bereit";
            hens.Add(h);
        }
        while (cows.Count < cc)
        {
            int i = cows.Count;
            var k = CowFigure.Create(animalRoot, new Vector3(cs[i].x, 0, cs[i].y), 1.0f, 0.55f, 17 + i * 31);
            var milk = Cyl(k.transform, 0, 0, 0.8f, 1.0f, 0.06f, "#ffffff", 0.6f); milk.name = "Bereit";
            cows.Add(k);
        }
        int hi = 0, ci = 0;
        foreach (var a in S.animals)
        {
            bool ready = a.e > 0 && t >= a.e;
            Transform who = null;
            if (a.k == "chicken" && hi < hens.Count) who = hens[hi++].transform;
            else if (a.k == "cow" && ci < cows.Count) who = cows[ci++].transform;
            if (who != null) { var m = who.Find("Bereit"); if (m != null) m.gameObject.SetActive(ready); ScaleBaby(who, a); }
        }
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
            bool ready = t >= f.e; float pr = Mathf.Clamp01((t - f.s) / (float)Mathf.Max(1, f.e - f.s));
            foreach (var sp in spots)
            {
                float x = f.x + sp.x, z = f.y + sp.y;
                if (!ready && pr < 0.5f) { Sph(dyn, x, 0.12f, z, 0.07f, 0.05f, 0.07f, "#6ccf45"); continue; }
                float s = ready ? 1f : 0.65f;
                if (f.c == "wheat") { Cyl(dyn, x, z, 0.07f, 0.07f + 0.36f * s, 0.014f, "#c9a44a"); if (ready) Sph(dyn, x, 0.47f, z, 0.04f, 0.1f, 0.04f, "#f0c44a", 0.3f); }
                else if (f.c == "corn") { Cyl(dyn, x, z, 0.07f, 0.07f + 0.5f * s, 0.03f, "#5aa832"); if (ready) Sph(dyn, x + 0.04f, 0.42f, z, 0.045f, 0.1f, 0.045f, "#f6c932", 0.3f); }
                else if (f.c == "asparagus") { for (int q = 0; q < 3; q++) Cyl(dyn, x - 0.06f + q * 0.06f, z + (q % 2) * 0.04f, 0.07f, 0.07f + 0.28f * s, 0.016f, "#8fbf5a"); }
                else if (f.c == "sunflower") { Cyl(dyn, x, z, 0.07f, 0.07f + 0.7f * s, 0.02f, "#4f9e35"); if (ready) { Sph(dyn, x, 0.8f, z, 0.13f, 0.13f, 0.04f, "#f6c932", 0.3f); Sph(dyn, x, 0.8f, z + 0.03f, 0.06f, 0.06f, 0.02f, "#6b4424"); } }
                else if (f.c == "pumpkin") { Sph(dyn, x, 0.1f, z, 0.1f * s, 0.05f, 0.1f * s, "#4f9e35"); if (ready) Sph(dyn, x, 0.11f, z, 0.11f, 0.09f, 0.11f, "#f08a2a", 0.3f); }
                else if (f.c == "kale") { for (int q = 0; q < 3; q++) Sph(dyn, x + (q - 1) * 0.05f, 0.13f + q * 0.03f, z, 0.08f * s, 0.09f * s, 0.08f * s, q == 1 ? "#2f6a2a" : "#3a7a32"); }
                else { Sph(dyn, x, 0.16f, z, 0.09f * s, 0.12f * s, 0.09f * s, "#5cb83a"); if (ready) Sph(dyn, x, 0.09f, z, 0.05f, 0.04f, 0.05f, "#f07a24", 0.3f); }
            }
        }
        Vector2[] hs = { new Vector2(7.9f, 10.95f), new Vector2(8.45f, 11.35f), new Vector2(7.75f, 11.7f), new Vector2(8.5f, 12.2f), new Vector2(7.3f, 12.3f), new Vector2(6.65f, 12.15f) };
        Vector2[] cs = { new Vector2(15.3f, 12.4f), new Vector2(16.8f, 12.0f), new Vector2(15.6f, 13.6f), new Vector2(17.0f, 13.9f), new Vector2(16.2f, 14.5f), new Vector2(14.9f, 14.3f) };
        SyncAnimals(t, hs, cs);
        if (S.mill.Exists(j => j.e <= t)) Sph(dyn, 11f, 2.2f, 11f, 0.18f, 0.18f, 0.18f, "#5cb83a", 0.5f);
        if (S.bakery.Exists(j => j.e <= t)) Sph(dyn, 13f, 2.2f, 11f, 0.18f, 0.18f, 0.18f, "#5cb83a", 0.5f);
        if (S.dairy && S.dairyQ.Exists(j => j.e <= t)) Sph(dyn, 7f, 2.2f, 15f, 0.18f, 0.18f, 0.18f, "#5cb83a", 0.5f);
        RefreshExtra(t);
        foreach (var w in walkers)
        {
            var q = WishFor(VILL[w.vi]);
            var mark = w.t.Find("Wunsch");
            if (mark != null) mark.gameObject.SetActive(!q.done);
        }
    }
    void Tick()
    {
        string ok = S.fields.Count + "|" + S.pasture + "|" + S.dairy;
        if (ok != optKey) RebuildOptional();
        if (StageKey() != stateKey) RefreshDynamic();
        TickExtra();
    }

    // ---------- Dorfbewohner ----------
    void SpawnVillagers()
    {
        foreach (var w in walkers) if (w.t != null) Destroy(w.t.gameObject);
        walkers.Clear();
        for (int i = 0; i < VILL.Length; i++)
        {
            var v = VILL[i]; if (v.lv > S.lv) continue;
            var root = Group("Bewohner_" + v.id, world, "vill", i, new Vector3(0, 0.45f, 0), new Vector3(0.4f, 0.9f, 0.4f));
            var look = new HumanLook
            {
                female = v.id == "hilde" || v.id == "lena",
                skin = C(v.skin), hair = C(v.hair), shirt = C(v.shirt), pants = C(v.pants),
                shoes = C("#3a2a1e"), eyes = Creatures.EyeColors[i % Creatures.EyeColors.Length],
            };
            look.height = look.female ? 1.66f : 1.8f;
            if (v.id == "hilde") { look.hairStyle = 2; look.hat = "scarf"; look.hatColor = C("#e05a7a"); look.skirt = true; look.build = 1.05f; look.height = 1.6f; }
            else if (v.id == "kurt") { look.hairStyle = 3; look.hat = "cap"; look.hatColor = C("#3e5a8a"); look.beard = true; look.build = 1.1f; }
            else if (v.id == "lena") { look.hairStyle = 4; look.longSleeves = false; look.build = 0.92f; }
            else if (v.id == "mario") { look.hat = "chef"; look.hatColor = C("#ffffff"); look.apron = true; look.apronColor = C("#ffffff"); look.beard = true; look.build = 1.12f; }
            HumanFigure.Create(root, look, look.height * 0.55f);
            var mark = Sph(root, 0, 1.25f, 0, 0.09f, 0.09f, 0.09f, "#ffc42e", 0.5f); mark.name = "Wunsch";
            Vector3 p = walkPoints.Count > 0 ? walkPoints[rng.Next(walkPoints.Count)] : new Vector3(12, 0, 12);
            root.localPosition = p;
            walkers.Add(new Walker { t = root, a = p, b = p, t0 = 0, t1 = 0, wait = Time.time + 1 + (float)rng.NextDouble() * 3, vi = i });
        }
    }
    void MoveVillagers()
    {
        foreach (var w in walkers)
        {
            if (w.t == null) continue;
            if (Time.time < w.t1)
            {
                float k = (Time.time - w.t0) / (w.t1 - w.t0);
                var pos = Vector3.Lerp(w.a, w.b, k);
                pos.y = 0f;
                w.t.localPosition = pos;
            }
            else if (Time.time >= w.wait && walkPoints.Count > 0)
            {
                var next = walkPoints[rng.Next(walkPoints.Count)];
                float d = Vector3.Distance(w.t.localPosition, next);
                if (d > 6f || d < 0.5f) { w.wait = Time.time + 0.3f; continue; }
                w.a = new Vector3(w.t.localPosition.x, 0, w.t.localPosition.z); w.b = next;
                w.t0 = Time.time; w.t1 = Time.time + d * 2.8f; w.wait = w.t1 + 3f + (float)rng.NextDouble() * 5f;
                var dir = w.b - w.a; if (dir.sqrMagnitude > 0.001f) w.t.localRotation = Quaternion.LookRotation(dir);
            }
            var mark = w.t.Find("Wunsch");
            if (mark != null) mark.localPosition = new Vector3(0, 1.25f + Mathf.Sin(Time.time * 3f) * 0.05f, 0);
        }
    }
    Wish WishFor(Villager v)
    {
        var w = S.wishes.Find(x => x.id == v.id);
        long t = Now();
        if (w == null) { w = new Wish { id = v.id, done = true, next = 0 }; S.wishes.Add(w); }
        if (w.done && t >= w.next)
        {
            var pool = Unlocked(); w.it.Clear(); int tot = 0, n = 1 + rng.Next(2);
            for (int i = 0; i < n; i++)
            {
                string k = pool[rng.Next(pool.Count)]; if (w.it.Exists(x => x.k == k)) continue;
                int q = VAL[k] <= 6 ? 2 + rng.Next(3) : 1 + rng.Next(2); w.it.Add(new Item { k = k, n = q }); tot += VAL[k] * q;
            }
            w.coins = Mathf.RoundToInt(tot * 1.5f) + 5; w.xp = Mathf.Max(3, tot / 2); w.done = false;
        }
        return w;
    }

    // ---------- Spielregeln ----------
    int Has(string k) { var i = S.inv.Find(x => x.k == k); return i == null ? 0 : i.n; }
    int Used() { int u = 0; foreach (var i in S.inv) if (!InSilo(i.k)) u += i.n; return u; }
    bool Add(string k, int n)
    {
        if (!FitsStore(k, n)) { Toast(InSilo(k) ? "Silo voll! Baue es aus oder verkaufe Feldfrüchte." : "Scheune voll! Verkaufe Waren oder baue aus."); return false; }
        var i = S.inv.Find(x => x.k == k); if (i == null) { i = new Item { k = k }; S.inv.Add(i); }
        i.n += n; Track("got:" + k, n); OnGained(k, n); return true;
    }
    void Take(string k, int n) { var i = S.inv.Find(x => x.k == k); if (i == null) return; i.n -= n; if (i.n <= 0) S.inv.Remove(i); }
    int Need(int l) { return Mathf.RoundToInt(12 * Mathf.Pow(l, 1.5f)) + 8; }
    void GainXP(int n)
    {
        S.xp += n;
        while (S.xp >= Need(S.lv))
        {
            S.xp -= Need(S.lv); S.lv++; S.coins += 10 * S.lv; Toast("Level " + S.lv + "! +" + (10 * S.lv) + " Münzen");
            SpawnVillagers();
        }
    }
    List<string> Unlocked()
    {
        var l = new List<string> { "wheat", "corn", "egg", "bread" };
        if (S.lv >= 2) { l.Add("carrot"); if (S.pasture) l.Add("milk"); }
        if (S.lv >= 3 && S.dairy) { l.Add("cream"); l.Add("cheese"); }
        ExtraGoods(l);
        return l;
    }
    int Count(string k) { int c = 0; foreach (var a in S.animals) if (a.k == k) c++; return c; }
    int MaxFields() { return Mathf.Min(Slots().Count, 6 + S.lv * 2 + OwnedAreas() * 6); }
    Vector2Int NextSlot()
    {
        foreach (var sl in Slots()) if (!S.fields.Exists(f => f.x == sl.x && f.y == sl.y)) return sl;
        return FIELD_SLOTS[0];
    }
    int FieldCost() { return Mathf.Max(10, 10 + 8 * (S.fields.Count - 6)); }
    void Toast(string m) { toast = m; toastT = Time.time + 2.6f; }
    void Commit() { FillOrders(); Save(); RefreshDynamic(); }

    void Act(string kind, int idx)
    {
        long t = Now();
        if (kind == "field")
        {
            var f = S.fields[idx];
            if (f.c != "" && t >= f.e) { int hm = FieldYield(); if (Add(f.c, hm)) { GainXP(f.c == "wheat" ? 1 : f.c == "corn" ? 2 : 3); Toast("+" + hm + " " + NAME[f.c]); f.c = ""; } }
            else if (f.c == "")
            {
                if (CROPLV[seed] > S.lv) { Toast(NAME[seed] + " ab Level " + CROPLV[seed]); return; }
                int price = seed == "wheat" ? 1 : seed == "corn" ? 2 : 4;
                if (Has(seed) > 0) Take(seed, 1); else if (S.coins >= price) S.coins -= price; else { Toast("Kein Saatgut und zu wenig Münzen."); return; }
                f.c = seed; f.s = t; f.e = t + GROW[seed] * 1000L;
            }
            else Toast(NAME[f.c] + " wächst noch " + Fmt(f.e - t));
        }
        else if (kind == "coop" || kind == "pasture")
        {
            string ak = kind == "coop" ? "chicken" : "cow", feed = kind == "coop" ? "cfeed" : "kfeed", outk = kind == "coop" ? "egg" : "milk";
            long dur = kind == "coop" ? 30000 : 60000;
            int got = 0, fed = 0; bool any = false;
            foreach (var a in S.animals) if (a.k == ak) { any = true; if (a.e > 0 && t >= a.e && Add(outk, AnimalYield(a))) { got += AnimalYield(a); a.e = 0; } }
            foreach (var a in S.animals) if (a.k == ak && a.e == 0 && !a.sick && Has(feed) > 0) { Take(feed, 1); a.s = t; a.e = t + (long)(dur * TraitSpeed(a)); fed++; }
            if (!any) { Toast("Kaufe Tiere im Bau-Menü."); panel = "shop"; }
            else if (got > 0) { GainXP((kind == "coop" ? 2 : 3) * got); Toast("+" + got + " " + NAME[outk]); }
            else if (fed > 0) Toast(fed + "× gefüttert");
            else Toast(S.animals.Exists(a => a.k == ak && a.e == 0) ? "Kein " + NAME[feed] + " – stelle es in der Futtermühle her." : "Die Tiere sind beschäftigt.");
        }
        else if (kind == "mill" || kind == "bakery" || kind == "dairy")
        {
            var q = Queue(kind); int got = 0;
            while (q.Count > 0 && q[0].e <= t && Add(q[0].o, q[0].q + JobBonus(kind, q[0]))) { GainXP(Mathf.CeilToInt(VAL[q[0].o] / 5f) * q[0].q); got++; q.RemoveAt(0); }
            if (got == 0) panel = kind; else Toast("Eingesammelt!");
        }
        else if (kind == "vill") { panel = "vill"; panelIdx = idx; }
        else if (kind == "area")
        {   // erstes Antippen zeigt das Preisschild, zweites (oder Tipp aufs Schild) öffnet den Kauf
            if (tagArea == idx && Time.time < tagUntil) { panel = "area"; panelIdx = idx; scroll = Vector2.zero; }
            else { tagArea = idx; tagUntil = Time.time + 8f; }
        }
        else if (ActExtra(kind, idx)) { }
        else if (kind == "board") panel = "orders";
        else if (kind == "barn") panel = "barn";
        Commit();
    }
    List<Job> Queue(string kind) { return kind == "mill" ? S.mill : kind == "bakery" ? S.bakery : S.dairyQ; }
    void Make(string kind, Recipe r)
    {
        var q = Queue(kind);
        if (q.Count >= BSlots(kind)) { Toast("Warteschlange voll."); return; }
        for (int i = 0; i < r.ink.Length; i++) if (Has(r.ink[i]) < r.inn[i]) { Toast("Dir fehlt " + NAME[r.ink[i]] + "."); return; }
        for (int i = 0; i < r.ink.Length; i++) Take(r.ink[i], r.inn[i]);
        long s = Now(); foreach (var j in q) s = Math.Max(s, j.e);
        q.Add(new Job { o = r.o, q = r.q, s = s, e = s + Mathf.RoundToInt(r.t * BSpeed(kind)) * 1000L });
        SetLast(kind, r.o);
        Commit();
    }
    void FillOrders()
    {
        var pool = Unlocked();
        int want = S.lv >= 3 ? 4 : 3;
        while (S.orders.Count < want)
        {
            var o = new Order { who = WHO[rng.Next(WHO.Length)] }; int tot = 0; int n = 1 + rng.Next(Mathf.Min(3, pool.Count));
            for (int i = 0; i < n; i++)
            {
                string k = pool[rng.Next(pool.Count)]; if (o.it.Exists(x => x.k == k)) continue;
                int q = VAL[k] <= 4 ? 2 + rng.Next(4) : VAL[k] <= 14 ? 1 + rng.Next(3) : 1 + rng.Next(2);
                o.it.Add(new Item { k = k, n = q }); tot += VAL[k] * q;
            }
            o.coins = Mathf.RoundToInt(tot * 1.35f) + 3; o.xp = Mathf.Max(2, tot / 3); S.orders.Add(o);
        }
    }
    static string Fmt(long ms) { long s = Math.Max(0, (ms + 999) / 1000); return s < 60 ? s + " s" : (s / 60) + " m " + (s % 60).ToString("00") + " s"; }

    // ---------- Speichern ----------
    void Load()
    {
        AddUpgradeGoods();
        string j = PlayerPrefs.GetString("sonnenhof", "");
        if (j != "") { try { S = JsonUtility.FromJson<SaveData>(j); } catch (Exception e) { Debug.LogWarning("Spielstand defekt: " + e.Message); S = null; } }
        if (S == null || S.fields == null || S.fields.Count == 0)
        {   // Ersatzkopie versuchen
            string b = PlayerPrefs.GetString("sonnenhof_bak", "");
            if (b != "") { try { var sb = JsonUtility.FromJson<SaveData>(b); if (sb != null && sb.fields != null && sb.fields.Count > 0) S = sb; } catch { } }
        }
        if (S == null || S.fields == null || S.fields.Count == 0)
        {
            S = new SaveData(); freshGame = true;
            S.inv.Add(new Item { k = "wheat", n = 8 }); S.inv.Add(new Item { k = "corn", n = 4 }); S.inv.Add(new Item { k = "cfeed", n = 2 });
            for (int i = 0; i < 6; i++) S.fields.Add(new FieldS { x = FIELD_SLOTS[i].x, y = FIELD_SLOTS[i].y });
            S.animals.Add(new Animal { k = "chicken" }); S.animals.Add(new Animal { k = "chicken" });
        }
        if (S.animals == null) S.animals = new List<Animal>();
        if (S.dairyQ == null) S.dairyQ = new List<Job>();
        if (S.wishes == null) S.wishes = new List<Wish>();
        if (S.prods == null) S.prods = new List<Prod>();
        if (S.deco == null) S.deco = new List<Deco>();
        if (S.stats == null) S.stats = new List<Item>();
        if (S.album == null) S.album = new List<string>();
        if (S.ach == null) S.ach = new List<string>();
        if (S.codes == null) S.codes = new List<string>();
        LoadMore();
        FillOrders();
    }
    float lastBak;
    void Save()
    {
        string j = JsonUtility.ToJson(S);
        PlayerPrefs.SetString("sonnenhof", j);
        if (Time.time - lastBak > 30f) { lastBak = Time.time; PlayerPrefs.SetString("sonnenhof_bak", j); }
        PlayerPrefs.Save();
    }
    void OnApplicationPause(bool p) { if (p && S != null) { Save(); PlayerPrefs.SetString("sonnenhof_bak", JsonUtility.ToJson(S)); PlayerPrefs.Save(); BackupNow(); } NotifyPause(p); }

    // ---------- Kamera, Touch und Animation ----------
    Vector2 downPos; bool moved;
    void UpdateCam()
    {
        dist = Mathf.Clamp(dist, 6f, 40f);
        pitch = Mathf.Lerp(40f, 56f, (dist - 6f) / 34f);
        if (!visit3D) { target.x = Mathf.Clamp(target.x, -6f, 34f); target.z = Mathf.Clamp(target.z, 0f, 24f); }
        var rot = Quaternion.Euler(pitch, yaw, 0f);
        cam.transform.position = target + rot * new Vector3(0, 0, -dist);
        cam.transform.LookAt(target);
    }
    bool OverGui(Vector2 screenPos)
    {
        if (Time.time < guiBlockUntil) return true;
        float u = Ui(); var p = new Vector2(screenPos.x / u, (Screen.height - screenPos.y) / u);
        foreach (var r in guiRects) if (r.Contains(p)) return true; return false;
    }
    void Update()
    {
        if (sails != null) sails.localRotation = Quaternion.Euler(Time.time * 40f, 0, 0);
        UpdateLife();
        UpdateExtra();
        if (boat != null) { boat.localPosition = new Vector3(28.2f, Mathf.Sin(Time.time * 1.3f) * 0.05f, 12f); boat.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.1f) * 2.5f, 0, Mathf.Sin(Time.time * 0.9f) * 1.5f); }
        MoveVillagers();
        if (panel != "") return;
        if (Input.touchCount == 0) multi = false;
        if (Input.touchCount == 1)
        {
            // Ein Finger: Karte verschieben (vor, zurück, links, rechts) – der Boden klebt am Finger, beim Loslassen gleitet sie aus
            var tc = Input.GetTouch(0);
            if (tc.phase == TouchPhase.Began) { downPos = tc.position; moved = false; glide = Vector3.zero; SwipeBegin(tc.position); }
            else if (tc.phase == TouchPhase.Moved && !multi && SwipeMove(tc.position)) { }
            else if (tc.phase == TouchPhase.Moved && !multi)
            {
                if ((tc.position - downPos).magnitude > 12f) moved = true;
                Vector3 g0, g1;
                if (moved && Ground(tc.position - tc.deltaPosition, out g0) && Ground(tc.position, out g1))
                {
                    var step = g0 - g1; target += step; UpdateCam();
                    glide = Vector3.Lerp(glide, step / Mathf.Max(0.001f, Time.unscaledDeltaTime), 0.5f);
                }
            }
            else if (tc.phase == TouchPhase.Stationary) { SwipeMove(tc.position); glide = Vector3.Lerp(glide, Vector3.zero, 0.5f); }
            else if ((tc.phase == TouchPhase.Ended || tc.phase == TouchPhase.Canceled) && SwipeEnd()) { }
            else if (tc.phase == TouchPhase.Ended && !moved && !multi && !OverGui(tc.position)) Tap(tc.position);
            if (multi) glide = Vector3.zero;
        }
        else if (Input.touchCount >= 2)
        {
            // Zwei Finger: spreizen = näher ran, zusammen = weiter weg (zum Punkt zwischen den Fingern), im Kreis = drehen
            moved = true; multi = true; glide = Vector3.zero;
            var a = Input.GetTouch(0); var b = Input.GetTouch(1);
            if (a.phase != TouchPhase.Began && b.phase != TouchPhase.Began)
            {
                Vector2 pa = a.position - a.deltaPosition, pb = b.position - b.deltaPosition;
                Vector2 m0 = (pa + pb) * 0.5f, m1 = (a.position + b.position) * 0.5f;
                float d0 = (pa - pb).magnitude, d1 = (a.position - b.position).magnitude;
                Vector3 g0, g1;
                bool ok = Ground(m0, out g0);
                if (d0 > 1f && d1 > 1f) { dist *= d0 / d1; UpdateCam(); }
                // Drehen: Finger im Kreis bewegen dreht die Ansicht nach links/rechts
                if (d0 > 40f && d1 > 40f) { yaw += Vector2.SignedAngle(pb - pa, b.position - a.position); UpdateCam(); }
                if (ok && Ground(m1, out g1)) { target += g0 - g1; UpdateCam(); }
            }
        }
        else if (!Application.isMobilePlatform)
        {
            // Maus (Editor/PC): links ziehen = verschieben, Rad = Zoom
            Vector2 mp = Input.mousePosition;
            if (Input.GetMouseButtonDown(0)) { downPos = mp; lastMouse = mp; moved = false; }
            if (Input.GetMouseButton(0))
            {
                if ((mp - downPos).magnitude > 6f) moved = true;
                Vector3 a, b;
                if (moved && Ground(lastMouse, out a) && Ground(mp, out b)) { target += a - b; UpdateCam(); }
            }
            if (Input.GetMouseButtonUp(0) && !moved && !OverGui(mp)) Tap(mp);
            float w = Input.mouseScrollDelta.y; if (w != 0) { dist *= Mathf.Exp(-w * 0.1f); UpdateCam(); }
            lastMouse = mp;
        }
        if (Input.touchCount == 0 && glide.sqrMagnitude > 0.0004f)
        {
            target += glide * Time.unscaledDeltaTime; UpdateCam();
            glide *= Mathf.Exp(-5f * Time.unscaledDeltaTime);
        }
    }

    Vector3 glide;
    bool multi; Vector2 lastMouse;
    /// Punkt auf dem Boden (Höhe 0) unter einer Bildschirmposition
    bool Ground(Vector2 sp, out Vector3 p)
    {
        var ray = cam.ScreenPointToRay(sp);
        p = Vector3.zero;
        if (ray.direction.y > -0.01f) return false;
        float t = -ray.origin.y / ray.direction.y;
        p = ray.origin + ray.direction * t;
        return true;
    }
    void Tap(Vector2 sp)
    {
        TapFx(sp);
        if (TapPlace(sp)) return;
        RaycastHit hit;
        if (Physics.Raycast(cam.ScreenPointToRay(sp), out hit, 300f))
        {
            var c = hit.collider.GetComponentInParent<Clickable>();
            if (c != null) Act(c.kind, c.idx);
        }
    }

    // ---------- Oberfläche ----------
    GUIStyle sBox, sBtn, sBtnSec, sLbl, sBig, sToast, sPill, sNum, sSmall, sBarBtn, sRound;
    Texture2D tCard, tGold, tDark, tGreen, tSec, tPill, tTrack, tFillG, tFillO, tCoin, tStar, tBarn, tBarBtn, tBarBtnOn;
    float Ui() { return Mathf.Max(0.8f, Mathf.Min(Screen.width / 420f, Screen.height / 860f) * UiScale); }
    Texture2D Tex(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }

    /// Abgerundete Fläche (wird per 9-Slice skaliert), optional mit feinem Rand
    Texture2D Round(Color fill, int r, Color? edge = null)
    {
        int n = r * 2 + 4; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        Color e = edge ?? fill;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float cx = Mathf.Clamp(x + 0.5f, r, n - r), cy = Mathf.Clamp(y + 0.5f, r, n - r);
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
            float a = Mathf.Clamp01(r - d + 0.5f);
            Color c = d > r - 1.6f && edge.HasValue ? e : fill;
            c.a *= a; t.SetPixel(x, y, c);
        }
        t.Apply(); return t;
    }

    /// Kleine runde Symbole: Münze, Stern, Scheune
    Texture2D Icon(int kind)
    {
        const int n = 48; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = x + 0.5f - n / 2f, dy = y + 0.5f - n / 2f, d = Mathf.Sqrt(dx * dx + dy * dy);
            Color c = Color.clear;
            if (kind == 0)
            {   // Münze: Goldrand, heller Kern, Glanz
                if (d < 23f) c = C("#c98a12"); if (d < 19.5f) c = C("#ffc93a"); if (d < 13f) c = C("#ffdb6e");
                if (d < 19.5f && dx < -4 && dy > 4 && d > 13f) c = C("#ffe9a6");
                c.a = Mathf.Clamp01(23.5f - d);
            }
            else if (kind == 1)
            {   // Stern im grünen Kreis
                c = C("#4aa02c"); if (d > 21f) c = C("#2f7a1a"); c.a = Mathf.Clamp01(23.5f - d);
                float ang = Mathf.Atan2(dy, dx), k = Mathf.Cos(5f * (ang - Mathf.PI / 2f));
                float rr = Mathf.Lerp(7f, 15f, (k + 1f) / 2f);
                if (d < rr) c = C("#fff4c2");
            }
            else
            {   // Scheune: rotes Haus mit Dach im hellen Kreis
                c = C("#f3e6c8"); if (d > 21f) c = C("#c9b48a"); c.a = Mathf.Clamp01(23.5f - d);
                float u = x - n / 2f, v = y - 10f;
                if (Mathf.Abs(u) < 11 && v >= 0 && v < 16) c = C("#c8402f");
                if (v >= 16 && v < 27 && Mathf.Abs(u) < 14 - (v - 16) * 1.25f) c = C("#8f2a1f");
                if (Mathf.Abs(u) < 4 && v >= 0 && v < 9) c = C("#fff4e0");
            }
            t.SetPixel(x, y, c);
        }
        t.Apply(); return t;
    }

    void Styles()
    {
        if (sBox != null) return;
        var ink = C("#2e2410");
        tCard = Round(new Color(1f, 0.985f, 0.95f, 1f), 14, new Color(0.83f, 0.76f, 0.62f, 1f));
        tGold = Round(C("#ffc42e"), 10, C("#d99a10")); tGreen = Round(C("#5cb83a"), 10, C("#3f8f25"));
        tSec = Round(C("#f3ead6"), 10, C("#d8c9a6")); tDark = Round(new Color(0.16f, 0.12f, 0.05f, 0.9f), 12);
        tPill = Round(new Color(1f, 0.985f, 0.95f, 0.94f), 16, new Color(0.8f, 0.72f, 0.56f, 1f));
        tTrack = Round(new Color(0.88f, 0.83f, 0.72f, 1f), 3); tFillG = Round(C("#5cb83a"), 3); tFillO = Round(C("#e2672a"), 3);
        tBarBtn = Round(new Color(1f, 0.985f, 0.95f, 0.95f), 14, new Color(0.8f, 0.72f, 0.56f, 1f));
        tBarBtnOn = Round(C("#ffc42e"), 14, C("#d99a10"));
        tCoin = Icon(0); tStar = Icon(1); tBarn = Icon(2);

        sBox = new GUIStyle(GUI.skin.box) { border = new RectOffset(15, 15, 15, 15), padding = new RectOffset(12, 12, 10, 10) };
        sBox.normal.background = tCard;
        sBtn = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold, richText = true, border = new RectOffset(11, 11, 11, 11) };
        sBtn.normal.background = tGold; sBtn.normal.textColor = ink; sBtn.hover.background = tGold; sBtn.hover.textColor = ink;
        sBtn.active.background = tGreen; sBtn.active.textColor = Color.white;
        sBtnSec = new GUIStyle(sBtn); sBtnSec.normal.background = tSec; sBtnSec.hover.background = tSec;
        sLbl = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true, richText = true }; sLbl.normal.textColor = ink;
        sBig = new GUIStyle(sLbl) { fontSize = 20, fontStyle = FontStyle.Bold };
        sToast = new GUIStyle(GUI.skin.box) { fontSize = 14, wordWrap = true, richText = true, alignment = TextAnchor.MiddleCenter, border = new RectOffset(13, 13, 13, 13), padding = new RectOffset(12, 12, 6, 6) };
        sToast.normal.background = tDark; sToast.normal.textColor = Color.white;
        sPill = new GUIStyle { border = new RectOffset(17, 17, 17, 17) }; sPill.normal.background = tPill;
        sNum = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow, wordWrap = false };
        sNum.normal.textColor = ink;
        sSmall = new GUIStyle(sNum) { fontSize = 10, fontStyle = FontStyle.Normal }; sSmall.normal.textColor = C("#7a6a48");
        sBarBtn = new GUIStyle { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, border = new RectOffset(15, 15, 15, 15), richText = true };
        sBarBtn.normal.background = tBarBtn; sBarBtn.normal.textColor = ink; sBarBtn.active.background = tBarBtnOn; sBarBtn.active.textColor = ink;
        sRound = new GUIStyle(sBarBtn);
    }

    void OnGUI()
    {
        Styles(); float u = Ui(); GUI.matrix = Matrix4x4.Scale(new Vector3(u, u, 1)); float W = Screen.width / u, H = Screen.height / u;
        float top0 = (Screen.height - Screen.safeArea.yMax) / u + 8;
        float bot0 = Screen.safeArea.yMin / u;
        guiRects.Clear();
        if (PhotoGUI(W, H, top0)) return;
        // Solange ein Fenster offen ist, reagieren die Knöpfe darunter nicht (kein Durchdrücken)
        bool modal = panel != "";
        GUI.enabled = !modal;
        AreaPriceTags();
        ComfortUnder(W, H, top0, bot0, modal);
        GUI.color = new Color(1f, 1f, 1f, BarAlpha);

        // Obere Leiste: drei schmale Kapseln (Münzen, Level, Scheune) und rundes Menü-Symbol
        float mb = 40f, gap = 6f, pw = (W - 16 - mb - gap * 3) / 3f, y = top0;
        Pill(new Rect(8, y, pw, 40), tCoin, S.coins.ToString("N0"), null, -1f, false);
        float need = Mathf.Max(1, Need(S.lv));
        Pill(new Rect(8 + (pw + gap), y, pw, 40), tStar, "Lv " + S.lv, S.xp + "/" + (int)need, S.xp / need, false);
        float fillB = Used() / (float)Mathf.Max(1, S.cap);
        Pill(new Rect(8 + (pw + gap) * 2, y, pw, 40), tBarn, Used() + "/" + S.cap, "Scheune", fillB, fillB > 0.9f);
        pillCoinR = new Rect(8, y, pw, 40); pillXpR = new Rect(8 + (pw + gap), y, pw, 40); pillBarnR = new Rect(8 + (pw + gap) * 2, y, pw, 40); bottomBarY = H - bot0 - 44f - 8f;
        var mr = new Rect(W - 8 - mb, y, mb, 40); guiRects.Add(mr);
        if (GUI.Button(mr, GUIContent.none, panel == "menu" ? sBtn : sRound)) { panel = panel == "menu" ? "" : "menu"; menuTab = 0; scroll = Vector2.zero; }
        for (int i = 0; i < 3; i++) GUI.DrawTexture(new Rect(mr.x + 11, mr.y + 12 + i * 7, mb - 22, 3), tDarkLine);

        // Untere Leiste: vier kompakte Knöpfe
        float bh = 44f, bg = 6f, bw = (W - 16 - bg * 3) / 4f, by = H - bot0 - bh - 8;
        string[] lab = { "Aufträge", "Scheune", "Bauen", "Saat: " + NAME[seed] };
        string[] key = { "orders", "barn", "shop", "" };
        for (int i = 0; i < 4; i++)
        {
            var r = new Rect(8 + i * (bw + bg), by, bw, bh); guiRects.Add(r);
            bool on = key[i] != "" && panel == key[i];
            if (GUI.Button(r, lab[i], on ? sBtn : sBarBtn))
            {
                if (key[i] != "") panel = on ? "" : key[i];
                else
                {
                    int k = Array.IndexOf(SEEDS, seed);
                    do { k = (k + 1) % SEEDS.Length; } while (CROPLV[SEEDS[k]] > S.lv || !InSeason(SEEDS[k]));
                    seed = SEEDS[k]; Toast("Saatgut: " + NAME[seed] + (SEEDS[k] == "asparagus" || SEEDS[k] == "sunflower" || SEEDS[k] == "pumpkin" || SEEDS[k] == "kale" ? " (nur diese Jahreszeit!)" : ""));
                }
            }
        }
        SideButtons(W, top0 + 48);
        GUI.color = Color.white;
        GUI.enabled = true;
        if (panel != "") DrawPanel(W, H);
        if (panel == "wheel") DrawWheelAbs();
        if (Time.time < toastT) GUI.Box(new Rect(W / 2 - 150, top0 + 50, 300, 38), toast, sToast);
        // Nach dem Schließen eines Fensters den gleichen Fingertipp nicht an Spielfeld/Knöpfe weitergeben
        if (lastPanel != "" && panel == "") guiBlockUntil = Time.time + 0.35f;
        lastPanel = panel;
        ComfortOver(W, H);
    }
    Rect pillCoinR, pillXpR, pillBarnR; float bottomBarY;
    string lastPanel = ""; float guiBlockUntil;
    int menuTab; bool confirmReset; Rect panelRect;
    Texture2D tDimT; Texture2D tDim { get { if (tDimT == null) tDimT = Tex(new Color(0.05f, 0.04f, 0.02f, 0.45f)); return tDimT; } }
    Texture2D tDarkLineT; Texture2D tDarkLine { get { if (tDarkLineT == null) tDarkLineT = Round(C("#4a3a1c"), 1); return tDarkLineT; } }

    /// Kapsel mit Symbol, Wert, kleiner Beschriftung und optionalem Fortschrittsbalken
    void Pill(Rect r, Texture2D icon, string value, string sub, float fill, bool warn)
    {
        guiRects.Add(r);
        GUI.Box(r, GUIContent.none, sPill);
        GUI.DrawTexture(new Rect(r.x + 6, r.y + 8, 24, 24), icon);
        float tx = r.x + 36, tw = r.width - 42;
        if (sub == null) GUI.Label(new Rect(tx, r.y, tw, r.height), value, sNum);
        else
        {
            GUI.Label(new Rect(tx, r.y + 3, tw, 20), value, sNum);
            GUI.Label(new Rect(tx, r.y + 20, tw, 12), sub, sSmall);
        }
        if (fill >= 0f)
        {
            var tr = new Rect(tx, r.y + r.height - 8, tw - 4, 4);
            GUI.DrawTexture(tr, tTrack);
            if (fill > 0.001f) GUI.DrawTexture(new Rect(tr.x, tr.y, Mathf.Max(4f, tr.width * Mathf.Clamp01(fill)), tr.height), warn ? tFillO : tFillG);
        }
    }
    bool Row(string text, string btn, bool enabled = true, float bw = 150)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(text, sLbl);
        GUI.enabled = enabled;
        bool r = btn != null && GUILayout.Button(btn, sBtn, GUILayout.Height(40), GUILayout.Width(bw));
        GUI.enabled = true;
        GUILayout.EndHorizontal(); GUILayout.Space(4);
        return r;
    }
    // ---------- Geschenk-Codes ----------
    string codeInput = "", adminInput = "", lastCode = "";
    int genKind, genAmount = 100;
    static readonly string[] GOODS = { "wheat", "corn", "carrot", "egg", "milk", "cfeed", "kfeed", "bread", "cream", "cheese", "honey", "apple", "juice", "wool" };
    bool IsAdmin { get { return PlayerPrefs.GetInt("sh_admin", 0) == 1; } }
    string GiftName(int kind, int amount)
    {
        if (kind == 0) return amount + " Münzen";
        if (kind == 1) return amount + " EP";
        int g = kind - 2; return g >= 0 && g < GOODS.Length ? amount + "× " + NAME[GOODS[g]] : "?";
    }

    void CodesTab()
    {
        GUILayout.Label("<b>Code einlösen</b>", sLbl);
        codeInput = GUILayout.TextField(codeInput, 20, GUILayout.Height(40));
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Einfügen", sBtnSec, GUILayout.Height(40))) codeInput = GUIUtility.systemCopyBuffer ?? "";
        if (GUILayout.Button("Einlösen", sBtn, GUILayout.Height(40))) Redeem(codeInput);
        GUILayout.EndHorizontal();
        GUILayout.Label("<size=12>Codes bekommst du vom Hofbesitzer. Jeder Code funktioniert pro Spieler nur einmal.</size>", sLbl);
        GUILayout.Space(14);

        if (!IsAdmin)
        {
            GUILayout.Label("<b>Codes erstellen</b> <size=12>(nur für den Hofbesitzer)</size>", sLbl);
            adminInput = GUILayout.TextField(adminInput, 12, GUILayout.Height(40));
            if (GUILayout.Button("Admin freischalten", sBtnSec, GUILayout.Height(40)))
            {
                if (Codes.IsAdminKey(adminInput)) { PlayerPrefs.SetInt("sh_admin", 1); PlayerPrefs.Save(); Toast("Admin freigeschaltet."); }
                else Toast("Falscher Admin-Schlüssel.");
                adminInput = "";
            }
            return;
        }

        GUILayout.Label("<b>Code für Mitspieler erstellen</b>", sLbl);
        GUILayout.BeginHorizontal();
        string[] kinds = { "Münzen", "EP", "Ware" };
        int kSel = genKind <= 1 ? genKind : 2;
        for (int i = 0; i < 3; i++)
            if (GUILayout.Button(kinds[i], kSel == i ? sBtn : sBtnSec, GUILayout.Height(38))) { genKind = i == 2 ? Mathf.Max(2, genKind) : i; if (i == 2 && genKind < 2) genKind = 2; }
        GUILayout.EndHorizontal();
        if (genKind >= 2)
        {
            if (GUILayout.Button("Ware: " + NAME[GOODS[genKind - 2]] + "  (antippen zum Wechseln)", sBtnSec, GUILayout.Height(38)))
                genKind = 2 + (genKind - 2 + 1) % GOODS.Length;
        }
        GUILayout.BeginHorizontal();
        foreach (int d in new[] { -100, -10, 10, 100 })
            if (GUILayout.Button((d > 0 ? "+" : "") + d, sBtnSec, GUILayout.Height(38))) genAmount = Mathf.Clamp(genAmount + d, 1, 4095);
        GUILayout.EndHorizontal();
        GUILayout.Label("Inhalt: <b>" + GiftName(genKind, genAmount) + "</b>", sLbl);
        if (GUILayout.Button("Code erzeugen", sBtn, GUILayout.Height(44)))
        {
            lastCode = Codes.Make(genKind, genAmount);
            GUIUtility.systemCopyBuffer = lastCode;
            Toast("Code erstellt und kopiert.");
        }
        if (lastCode != "")
        {
            GUILayout.Label("<size=22><b>" + lastCode + "</b></size>\n<size=12>" + GiftName(genKind, genAmount) + " · schon in die Zwischenablage kopiert, einfach per WhatsApp schicken</size>", sLbl);
            if (GUILayout.Button("Nochmal kopieren", sBtnSec, GUILayout.Height(38))) { GUIUtility.systemCopyBuffer = lastCode; Toast("Kopiert."); }
        }
    }

    void Redeem(string input)
    {
        int kind, amount; string norm;
        if (!Codes.Read(input, out kind, out amount, out norm)) { Toast("Dieser Code ist ungültig."); return; }
        if (S.codes.Contains(norm)) { Toast("Diesen Code hast du schon eingelöst."); return; }
        if (kind == 0) S.coins += amount;
        else if (kind == 1) GainXP(amount);
        else
        {
            int g = kind - 2;
            if (g < 0 || g >= GOODS.Length) { Toast("Dieser Code ist ungültig."); return; }
            if (Used() + amount > S.cap) { Toast("Zu wenig Platz in der Scheune."); return; }
            Add(GOODS[g], amount);
        }
        S.codes.Add(norm); codeInput = "";
        Toast("Geschenk erhalten: " + GiftName(kind, amount) + "!");
        Commit();
    }

    void DrawPanel(float W, float H)
    {
        // Eigenes Fenster in der Mitte, Hintergrund abgedunkelt; Tippen daneben oder auf ✕ schließt
        var full = new Rect(0, 0, W, H); guiRects.Add(full);
        GUI.DrawTexture(full, tDim);
        float ww = Mathf.Min(W - 24, 420f), wh = Mathf.Min(H * 0.68f, 620f);
        var r = new Rect((W - ww) / 2f, (H - wh) / 2f, ww, wh); panelRect = r;
        if (Event.current.type == EventType.MouseDown && !r.Contains(Event.current.mousePosition)) { panel = ""; Event.current.Use(); return; }
        GUI.Box(r, "", sBox);
        GUILayout.BeginArea(new Rect(r.x + 14, r.y + 10, r.width - 28, r.height - 20));
        scroll = GUILayout.BeginScrollView(scroll);
        long t = Now();
        if (panel == "orders")
        {
            GUILayout.Label("Auftragstafel", sBig);
            for (int i = 0; i < S.orders.Count; i++)
            {
                var o = S.orders[i]; bool ok = o.it.TrueForAll(x => Has(x.k) >= x.n);
                string txt = o.who + ": "; foreach (var x in o.it) txt += x.n + "× " + NAME[x.k] + " (" + Has(x.k) + ")  ";
                if (Row(txt + "→ " + o.coins + " Münzen, " + o.xp + " EP", "Liefern", ok, 110))
                { foreach (var x in o.it) Take(x.k, x.n); S.coins += o.coins; GainXP(o.xp); OnOrderDone(o); S.orders.RemoveAt(i); Commit(); break; }
            }
            if (GUILayout.Button("Ersten Auftrag ablehnen", sBtnSec, GUILayout.Height(38)) && S.orders.Count > 0) { S.orders.RemoveAt(0); Commit(); }
        }
        else if (panel == "barn")
        {
            GUILayout.Label("Scheune · " + Used() + " von " + S.cap, sBig);
            foreach (var it in S.inv.ToArray())
            {
                int price = Mathf.CeilToInt(VAL[it.k] * 0.6f);
                if (Row(NAME[it.k] + ": " + it.n, "Verkaufen +" + price, true, 160)) { Take(it.k, 1); S.coins += price; Commit(); }
            }
            int cost = 60 * (S.capUp + 1);
            if (Row("Scheune ausbauen (+25 Platz)" + (S.capUp == 3 || S.capUp == 7 ? " · mit Anbau" : ""), cost + " Münzen", S.coins >= cost)) { S.coins -= cost; S.capUp++; S.cap += 25; Commit(); if (S.capUp == 4 || S.capUp == 8) StartCoroutine(ConstructionScene(new Vector3(13.3f, 0, 7.4f), () => { RebuildUpgradeLook(); Celebrate("Scheunen-Anbau!", false); })); }
            SiloUI();
        }
        else if (panel == "mill" || panel == "bakery" || panel == "dairy")
        {
            var q = Queue(panel);
            GUILayout.Label(panel == "mill" ? "Futtermühle" : panel == "bakery" ? "Bäckerei" : "Molkerei", sBig);
            foreach (var j in q) GUILayout.Label(NAME[j.o] + (j.e <= t ? " – fertig (Gebäude antippen)" : j.s <= t ? " – noch " + Fmt(j.e - t) : " – wartet"), sLbl);
            foreach (var rc in RecipesFor(panel, REC[panel]))
            {
                string need = ""; bool ok = rc.lv <= S.lv;
                for (int i = 0; i < rc.ink.Length; i++) { need += rc.inn[i] + " " + NAME[rc.ink[i]] + " (" + Has(rc.ink[i]) + ")  "; if (Has(rc.ink[i]) < rc.inn[i]) ok = false; }
                string label = rc.q + "× " + NAME[rc.o] + " aus " + need + "· " + Mathf.RoundToInt(rc.t * BSpeed(panel)) + " s" + (rc.lv > S.lv ? " · ab Level " + rc.lv : "");
                if (Row(label, "Herstellen", ok && q.Count < BSlots(panel), 130)) Make(panel, rc);
            }
            UpgradeUI(panel);
        }
        else if (panel == "shop")
        {
            GUILayout.Label("Bauen", sBig);
            bool fOk = S.fields.Count < MaxFields() && S.coins >= FieldCost();
            if (Row("Feld (" + S.fields.Count + " von " + MaxFields() + ")", FieldCost() + " Münzen", fOk))
            { S.coins -= FieldCost(); var sl = NextSlot(); S.fields.Add(new FieldS { x = sl.x, y = sl.y }); GainXP(1); Toast("Neues Feld!"); Commit(); }
            int hc = Count("chicken"), hcost = 30 + 15 * hc;
            if (Row("Huhn (" + hc + " von " + MaxAnimals("chicken") + ")", hcost + " Münzen", hc < MaxAnimals("chicken") && S.coins >= hcost)) { S.coins -= hcost; S.animals.Add(new Animal { k = "chicken" }); Commit(); }
            if (!S.pasture) { if (Row("Kuhweide · ab Level 2", "200 Münzen", S.lv >= 2 && S.coins >= 200)) { S.coins -= 200; S.pasture = true; GainXP(3); Toast("Kuhweide gebaut!"); Commit(); } }
            else { int cc = Count("cow"), ccost = 120 + 40 * cc; if (Row("Kuh (" + cc + " von " + MaxAnimals("cow") + ")", ccost + " Münzen", cc < MaxAnimals("cow") && S.coins >= ccost)) { S.coins -= ccost; S.animals.Add(new Animal { k = "cow" }); Commit(); } }
            if (!S.dairy && Row("Molkerei · ab Level 3", "150 Münzen", S.lv >= 3 && S.coins >= 150)) { S.coins -= 150; S.dairy = true; GainXP(3); Toast("Molkerei gebaut!"); Commit(); }
            ShopExtra();
            GUILayout.Space(10);
            GUILayout.Label("<b>Gebiet erweitern</b>", sLbl);
            for (int i = 0; i < AREAS.Length; i++)
            {
                var a = AREAS[i];
                if (AreaOwned(i)) { GUILayout.Label("✓ " + a.name + " gehört dir", sLbl); continue; }
                if (Row(a.name + " · " + a.slots.Length + " Feldplätze · ab Level " + a.lv, a.cost + " Münzen", S.lv >= a.lv && S.coins >= a.cost)) BuyArea(i);
            }
        }
        else if (PanelExtra(t)) { }
        else if (panel == "area")
        {
            var a = AREAS[panelIdx];
            GUILayout.Label(a.name, sBig);
            if (AreaOwned(panelIdx)) GUILayout.Label("Dieses Gebiet gehört dir schon.", sLbl);
            else
            {
                GUILayout.Label("Wald roden und das Land kaufen. Danach hast du Platz für <b>" + a.slots.Length + " weitere Felder</b>, und dein Hof wird größer.", sLbl);
                GUILayout.Space(6);
                if (S.lv < a.lv) GUILayout.Label("Ab Level " + a.lv + " (du bist Level " + S.lv + ")", sLbl);
                if (Row("Kaufen", a.cost + " Münzen", S.lv >= a.lv && S.coins >= a.cost)) { BuyArea(panelIdx); panel = ""; }
            }
        }
        else if (panel == "reset")
        {
            GUILayout.Label("Wirklich neu anfangen? Dein Hof wird gelöscht.", sBig);
            if (GUILayout.Button("Ja, neues Spiel", sBtn, GUILayout.Height(44))) { PlayerPrefs.DeleteKey("sonnenhof"); PlayerPrefs.DeleteKey("sonnenhof_bak"); S = null; Load(); SpawnVillagers(); RebuildOptional(); Commit(); panel = ""; }
        }
        else if (panel == "vill")
        {
            var v = VILL[panelIdx]; var w = WishFor(v);
            GUILayout.Label(v.name + "  " + new string('♥', Mathf.Min(5, w.hearts / 3)), sBig);
            GUILayout.Label("„" + (w.done ? v.say[1] : v.say[0]) + "“", sLbl);
            if (w.done) GUILayout.Label("Neuer Wunsch in " + Fmt(w.next - t), sLbl);
            else
            {
                string txt = "Wunsch: "; bool ok = true;
                foreach (var x in w.it) { txt += x.n + "× " + NAME[x.k] + " (" + Has(x.k) + ")  "; if (Has(x.k) < x.n) ok = false; }
                if (Row(txt + "→ " + w.coins + " Münzen, " + w.xp + " EP", "Geben", ok, 100))
                { foreach (var x in w.it) Take(x.k, x.n); S.coins += w.coins; GainXP(w.xp); w.hearts++; w.done = true; w.next = Now() + 180000; Toast(v.name + " freut sich!"); Commit(); }
            }
        }
        else if (panel == "menu")
        {
            GUILayout.Label("Menü", sBig);
            GUILayout.BeginHorizontal();
            string[] tabs = { "Spiel", "Album", "Erfolge", "Grafik", "Codes", "Hilfe", "Optionen" };
            for (int i = 0; i < tabs.Length; i++)
            {
                if (i == 3) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                if (GUILayout.Button(tabs[i], menuTab == i ? sBtn : sBtnSec, GUILayout.Height(38))) { menuTab = i; confirmReset = false; }
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(10);
            if (menuTab == 0)
            {
                GUILayout.Label("Hof von Level " + S.lv + " · " + S.fields.Count + " Felder · " + S.animals.Count + " Tiere", sLbl);
                if (GUILayout.Button("Jetzt speichern", sBtn, GUILayout.Height(44))) { Save(); Toast("Gespeichert."); }
                GUILayout.Label("<size=13>Das Spiel speichert außerdem automatisch.</size>", sLbl);
                GUILayout.Space(14);
                if (!confirmReset) { if (GUILayout.Button("Neues Spiel", sBtnSec, GUILayout.Height(40))) confirmReset = true; }
                else
                {
                    GUILayout.Label("Wirklich neu anfangen? Dein Hof wird gelöscht – das kann man nicht rückgängig machen.", sLbl);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Ja, neu anfangen", sBtn, GUILayout.Height(44))) { PlayerPrefs.DeleteKey("sonnenhof"); PlayerPrefs.DeleteKey("sonnenhof_bak"); S = null; Load(); SpawnVillagers(); RebuildOptional(); Commit(); panel = ""; confirmReset = false; }
                    if (GUILayout.Button("Abbrechen", sBtnSec, GUILayout.Height(44))) confirmReset = false;
                    GUILayout.EndHorizontal();
                }
            }
            else if (menuTab == 1) AlbumTab();
            else if (menuTab == 2) AchTab();
            else if (menuTab == 3)
            {
                string[] names = { "Akku sparen", "Hoch", "Ultra", "8K" };
                string[] info = { "schont den Akku, für ältere Handys", "scharf und flüssig", "beste Schatten und Kanten", "höchste Auflösung, stärkste Kantenglättung, weiteste Schatten" };
                for (int i = 0; i < 4; i++)
                    if (GUILayout.Button((quality == i ? "● " : "○ ") + names[i] + "\n<size=12>" + info[i] + "</size>", quality == i ? sBtn : sBtnSec, GUILayout.Height(54))) { quality = i; ApplyQuality(); Toast("Grafik: " + names[i]); }
                GUILayout.Space(6);
                GUILayout.Label("<size=13>Auflösung " + Screen.width + " × " + Screen.height + " · " + SystemInfo.systemMemorySize + " MB Arbeitsspeicher</size>", sLbl);
            }
            else if (menuTab == 4) CodesTab();
            else if (menuTab == 6) OptionsTab();
            else
            {
                GUILayout.Label("<b>Steuerung</b>\n• Ein Finger ziehen: Hof verschieben\n• Zwei Finger auseinander/zusammen: zoomen\n• Zwei Finger im Kreis: Ansicht drehen\n• Antippen: Feld, Tier, Gebäude oder Bewohner", sLbl);
                GUILayout.Space(8);
                GUILayout.Label("<b>Tipps</b>\n• Unten rechts wählst du das Saatgut, dann leere Felder antippen.\n• Tiere brauchen Futter aus der Futtermühle.\n• Bewohner mit gelbem Punkt haben einen Wunsch.", sLbl);
            }
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
        if (GUI.Button(new Rect(r.xMax - 52, r.y + 8, 42, 38), "X", sBtnSec)) { panel = ""; confirmReset = false; }
    }
}
