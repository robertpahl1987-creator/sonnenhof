using System.Collections.Generic;
using UnityEngine;

/// Natürlicheres Aussehen: erzeugt beim Start Oberflächen-Texturen (Gras, Erde, Holz, Dachziegel,
/// Putz, Stein, Wasser, Sand, Laub), Würfel mit maßstabsgetreuen Texturkoordinaten und Grashalme.
public static class Look
{
    public enum Kind { None, Grass, Soil, Wood, Boards, Roof, Plaster, Stone, Water, Sand, Leaves, Straw }

    // Farbe → Oberfläche (die Farbcodes stammen aus dem Weltaufbau)
    static readonly Dictionary<string, Kind> byHex = new Dictionary<string, Kind>
    {
        { "#4a8a30", Kind.Grass }, { "#8fd15a", Kind.Grass },
        { "#7a4a26", Kind.Soil }, { "#5a361b", Kind.Soil }, { "#e6c97a", Kind.Straw }, { "#e8c56a", Kind.Straw },
        { "#7a5230", Kind.Wood }, { "#8a5a30", Kind.Wood }, { "#b8885a", Kind.Wood }, { "#a8784a", Kind.Wood },
        { "#c8925a", Kind.Wood }, { "#6e4a2a", Kind.Wood }, { "#7a5a3a", Kind.Wood },
        { "#c8402f", Kind.Boards }, { "#8f2a1f", Kind.Boards },
        { "#4f7fc4", Kind.Roof }, { "#7a2218", Kind.Roof }, { "#9a6a2a", Kind.Roof }, { "#c4583a", Kind.Roof }, { "#5f96d6", Kind.Roof },
        { "#fff1d6", Kind.Plaster }, { "#f0c98a", Kind.Plaster }, { "#f0c46a", Kind.Plaster }, { "#f7d3a0", Kind.Plaster }, { "#ffffff", Kind.Plaster },
        { "#a8a29a", Kind.Stone }, { "#9a7a66", Kind.Stone },
        { "#2f95c8", Kind.Water }, { "#f0d9a0", Kind.Sand }, { "#9c7a52", Kind.Sand },
        { "#4f9e35", Kind.Leaves }, { "#5aaa3c", Kind.Leaves }, { "#468f30", Kind.Leaves },
        { "#2f7a2a", Kind.Leaves }, { "#3a8a30", Kind.Leaves }, { "#4a9a38", Kind.Leaves },
    };

    public static Kind KindOf(string hex) { Kind k; return byHex.TryGetValue(hex.ToLowerInvariant(), out k) ? k : Kind.None; }

    // Natürlichere Farben: etwas weniger knallig, Grün- und Rottöne erdiger
    public static Color Natural(Color c, Kind k)
    {
        float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
        float sat = k == Kind.None ? 0.85f : 0.8f;
        c = Color.Lerp(new Color(l, l, l), c, sat);
        c *= 0.96f; c.a = 1f;
        return c;
    }

    /// Meter pro Texturwiederholung
    public static float Tile(Kind k)
    {
        switch (k)
        {
            case Kind.Grass: return 5f; case Kind.Soil: return 1.2f; case Kind.Wood: return 1.2f; case Kind.Boards: return 1.4f;
            case Kind.Roof: return 0.9f; case Kind.Plaster: return 1.6f; case Kind.Stone: return 0.8f; case Kind.Water: return 6f;
            case Kind.Sand: return 3f; case Kind.Straw: return 1.2f; case Kind.Leaves: return 0.5f; default: return 1f;
        }
    }

    // ---------- Rauschen ----------
    static float H(int x, int y, int seed) { unchecked { int n = x * 374761393 + y * 668265263 + seed * 1442695041; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xffff) / 65535f; } }
    static float Smooth(float t) { return t * t * (3f - 2f * t); }
    /// Kachelbares Wertrauschen (Periode p in Gitterzellen)
    static float Noise(float x, float y, int p, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y); float fx = Smooth(x - x0), fy = Smooth(y - y0);
        int ax = ((x0 % p) + p) % p, ay = ((y0 % p) + p) % p, bx = (ax + 1) % p, by = (ay + 1) % p;
        return Mathf.Lerp(Mathf.Lerp(H(ax, ay, seed), H(bx, ay, seed), fx), Mathf.Lerp(H(ax, by, seed), H(bx, by, seed), fx), fy);
    }
    static float Fbm(float u, float v, int baseP, int oct, int seed)
    {
        float s = 0, a = 0.5f, n = 0; int p = baseP;
        for (int i = 0; i < oct; i++) { s += a * Noise(u * p, v * p, p, seed + i * 17); n += a; a *= 0.5f; p *= 2; }
        return s / n;
    }

    static readonly Dictionary<Kind, Texture2D> cache = new Dictionary<Kind, Texture2D>();
    public static Texture2D Texture(Kind k)
    {
        Texture2D t;
        if (cache.TryGetValue(k, out t)) return t;
        const int N = 256;
        t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                px[y * N + x] = Sample(k, u, v, x, y);
            }
        t.SetPixels(px); t.Apply(true, true);
        cache[k] = t; return t;
    }

    /// Ob die Textur schon eigene Farben hat (dann Materialfarbe nur leicht tönen)
    public static bool Colored(Kind k) { return k == Kind.Grass || k == Kind.Soil || k == Kind.Water || k == Kind.Sand || k == Kind.Straw; }

    static Color Sample(Kind k, float u, float v, int x, int y)
    {
        float n, d;
        switch (k)
        {
            case Kind.Grass:
            {
                float big = Fbm(u, v, 3, 3, 1), mid = Fbm(u, v, 12, 3, 2), fine = H(x, y, 3);
                Color lush = new Color(0.30f, 0.50f, 0.18f), dry = new Color(0.56f, 0.58f, 0.30f), dark = new Color(0.20f, 0.36f, 0.13f);
                Color c = Color.Lerp(lush, dry, Mathf.Clamp01((big - 0.45f) * 2.2f));
                c = Color.Lerp(c, dark, Mathf.Clamp01((0.5f - mid) * 1.6f));
                c *= 0.88f + fine * 0.24f;                              // einzelne Halme
                if (H(x / 3, y / 3, 9) > 0.992f) c = Color.Lerp(c, new Color(0.95f, 0.92f, 0.7f), 0.6f); // kleine Blüten
                return c;
            }
            case Kind.Soil:
            {
                n = Fbm(u, v, 8, 4, 4); float clod = H(x / 2, y / 2, 5);
                Color c = Color.Lerp(new Color(0.30f, 0.20f, 0.12f), new Color(0.46f, 0.32f, 0.20f), n);
                return c * (0.85f + clod * 0.25f);
            }
            case Kind.Straw:
            {
                float fib = Noise(u * 64, v * 6, 64, 6) * 0.6f + Noise(u * 128, v * 10, 128, 7) * 0.4f;
                Color c = Color.Lerp(new Color(0.62f, 0.50f, 0.28f), new Color(0.86f, 0.74f, 0.45f), fib);
                return c * (0.9f + H(x, y, 8) * 0.15f);
            }
            case Kind.Sand:
            {
                n = Fbm(u, v, 6, 3, 10);
                return Color.Lerp(new Color(0.78f, 0.70f, 0.52f), new Color(0.92f, 0.85f, 0.66f), n) * (0.94f + H(x, y, 11) * 0.1f);
            }
            case Kind.Water:
            {
                float w1 = Fbm(u + 0.1f, v, 4, 3, 12), w2 = Noise(u * 32 + w1 * 6, v * 16, 32, 13);
                Color c = Color.Lerp(new Color(0.10f, 0.32f, 0.42f), new Color(0.22f, 0.50f, 0.60f), w1);
                return Color.Lerp(c, new Color(0.62f, 0.80f, 0.86f), Mathf.Pow(w2, 6f) * 0.8f);
            }
            case Kind.Wood:
            case Kind.Boards:
            {
                // Bretter: Fugen + Maserung (bei Boards senkrecht)
                float a = k == Kind.Boards ? u : v, b = k == Kind.Boards ? v : u;
                int plank = Mathf.FloorToInt(a * 6); float pa = a * 6 - plank;
                float grain = Noise(b * 4 + plank * 3.1f, pa * 24 + Noise(b * 8, pa * 2, 8, 14) * 3, 64, 15);
                float val = 0.78f + grain * 0.22f + (H(plank, 0, 16) - 0.5f) * 0.14f;
                if (pa < 0.05f || pa > 0.97f) val *= 0.55f;           // Fuge
                if (H(plank, Mathf.FloorToInt(b * 3), 17) > 0.93f && Vector2.Distance(new Vector2(pa, b * 3 % 1), new Vector2(0.5f, 0.5f)) < 0.08f) val *= 0.6f; // Astloch
                return Gray(val);
            }
            case Kind.Roof:
            {
                // Dachziegel in versetzten Reihen mit Schattenkante unten
                int row = Mathf.FloorToInt(v * 8); float rv = v * 8 - row;
                float uu = u * 6 + (row % 2) * 0.5f; int col = Mathf.FloorToInt(uu); float ru = uu - col;
                float val = 0.82f + (H(col, row, 18) - 0.5f) * 0.18f + Noise(u * 32, v * 32, 32, 19) * 0.08f;
                val *= Mathf.Lerp(0.62f, 1.05f, Mathf.Clamp01(rv * 3.2f));  // untere Kante dunkler
                if (ru < 0.04f || ru > 0.97f) val *= 0.7f;
                return Gray(val);
            }
            case Kind.Plaster:
            {
                n = Fbm(u, v, 8, 4, 20); d = H(x, y, 21);
                float stain = Mathf.Clamp01((Fbm(u, v * 0.5f, 2, 2, 22) - 0.6f) * 2f);
                return Gray((0.9f + n * 0.1f + (d - 0.5f) * 0.05f) * (1f - stain * 0.12f));
            }
            case Kind.Stone:
            {
                float cell = Noise(u * 8, v * 8, 8, 23);
                n = Fbm(u, v, 16, 3, 24);
                return Gray(0.7f + cell * 0.2f + n * 0.15f);
            }
            case Kind.Leaves:
            {
                n = Fbm(u, v, 8, 3, 25); float leaf = H(x / 2, y / 2, 26);
                float val = 0.68f + n * 0.3f + (leaf - 0.5f) * 0.25f;
                if (leaf > 0.9f) val += 0.15f;  // Lichtreflexe
                return Gray(val);
            }
        }
        return Color.white;
    }
    static Color Gray(float v) { v = Mathf.Clamp01(v); return new Color(v, v, v, 1f); }

    // ---------- Würfel mit Texturkoordinaten in Metern ----------
    static readonly Dictionary<Vector3Int, Mesh> cubes = new Dictionary<Vector3Int, Mesh>();
    public static Mesh Cube(Vector3 size)
    {
        var key = new Vector3Int(Mathf.RoundToInt(size.x * 50), Mathf.RoundToInt(size.y * 50), Mathf.RoundToInt(size.z * 50));
        Mesh m;
        if (cubes.TryGetValue(key, out m)) return m;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
        Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        foreach (var d in dirs)
        {
            // Achsen auf der Fläche: oben/unten → x,z ; Seiten x → z,y ; Seiten z → x,y
            Vector3 a = d.x != 0 ? Vector3.forward : Vector3.right;
            Vector3 b = d.y != 0 ? Vector3.forward : Vector3.up;
            float la = Mathf.Abs(Vector3.Dot(a, size)), lb = Mathf.Abs(Vector3.Dot(b, size));
            int i0 = v.Count;
            for (int k = 0; k < 4; k++)
            {
                float sa = (k == 1 || k == 2) ? 0.5f : -0.5f, sb = k >= 2 ? 0.5f : -0.5f;
                v.Add(d * 0.5f + a * sa + b * sb); n.Add(d);
                uv.Add(new Vector2(sa * la, sb * lb));   // Texturkoordinaten in Metern
            }
            // Vorderseite zeigt nach außen (Unity: Normale = Kreuzprodukt (b-a)×(c-a))
            Vector3 nrm = Vector3.Cross(v[i0 + 1] - v[i0], v[i0 + 2] - v[i0]);
            if (Vector3.Dot(nrm, d) > 0) { tr.Add(i0); tr.Add(i0 + 1); tr.Add(i0 + 2); tr.Add(i0); tr.Add(i0 + 2); tr.Add(i0 + 3); }
            else { tr.Add(i0); tr.Add(i0 + 2); tr.Add(i0 + 1); tr.Add(i0); tr.Add(i0 + 3); tr.Add(i0 + 2); }
        }
        m = new Mesh { name = "Quader" };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tr, 0);
        m.RecalculateBounds(); m.RecalculateTangents();
        cubes[key] = m; return m;
    }

    // ---------- Grashalme (ein einziges Netz) ----------
    public static Mesh Grass(List<Vector3> tufts, int seed)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
        var rnd = new System.Random(seed);
        foreach (var t in tufts)
        {
            int blades = 3 + rnd.Next(3);
            float hue = (float)rnd.NextDouble();
            for (int b = 0; b < blades; b++)
            {
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2f, h = 0.12f + (float)rnd.NextDouble() * 0.16f, w = 0.012f + (float)rnd.NextDouble() * 0.01f;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)), side = new Vector3(-dir.z, 0, dir.x);
                Vector3 bas = t + new Vector3(((float)rnd.NextDouble() - 0.5f) * 0.12f, 0, ((float)rnd.NextDouble() - 0.5f) * 0.12f);
                Vector3 lean = dir * h * (0.2f + (float)rnd.NextDouble() * 0.4f);
                Vector3 p0 = bas - side * w, p1 = bas + side * w, p2 = bas + Vector3.up * h + lean;
                int i = v.Count;
                v.Add(p0); v.Add(p1); v.Add(p2);
                Vector3 up = (Vector3.up * 2f + dir * 0.4f).normalized;  // Licht wie von oben, wirkt natürlich
                n.Add(up); n.Add(up); n.Add(up);
                uv.Add(new Vector2(hue, 0.02f)); uv.Add(new Vector2(hue, 0.02f)); uv.Add(new Vector2(hue, 0.98f));
                tr.Add(i); tr.Add(i + 2); tr.Add(i + 1);   // beide Seiten
                tr.Add(i); tr.Add(i + 1); tr.Add(i + 2);
            }
        }
        var m = new Mesh { name = "Gras", indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateBounds();
        return m;
    }

    /// Farbverlauf für Halme: x = Farbvariante, y = vom Boden (dunkel) zur Spitze (hell)
    public static Texture2D GrassBlades()
    {
        const int W = 32, Hh = 32;
        var t = new Texture2D(W, Hh, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < Hh; y++)
            for (int x = 0; x < W; x++)
            {
                float hv = x / (float)(W - 1), tip = y / (float)(Hh - 1);
                Color baseC = Color.Lerp(new Color(0.16f, 0.30f, 0.10f), new Color(0.30f, 0.36f, 0.14f), hv);
                Color tipC = Color.Lerp(new Color(0.42f, 0.62f, 0.24f), new Color(0.70f, 0.70f, 0.38f), hv * hv);
                t.SetPixel(x, y, Color.Lerp(baseC, tipC, tip));
            }
        t.Apply(); return t;
    }
}
