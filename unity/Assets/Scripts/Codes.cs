using System;
using System.Security.Cryptography;
using System.Text;

/// Geschenk-Codes für Mitspieler: Der Hofbesitzer (Admin) erzeugt einen Code mit Münzen, EP oder Waren,
/// Mitspieler lösen ihn im Menü ein. Jeder Code geht pro Spieler nur einmal.
/// Format: SH-XXXX-XXXX-XXX (Crockford-Base32, mit Prüfsumme gegen Tippfehler und erfundene Codes)
public static class Codes
{
    // Prüfschlüssel für Codes und Fingerabdruck des Admin-Schlüssels (der Schlüssel selbst steht nicht im Code)
    const string Secret = "f2bdb369e953f8d360cc5550d67bfb14";
    const string AdminHash = "703f3a468ab52e094a269cc8322b29428e6de26ed1c6866d6b39a96be2898dbc";
    const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    public static bool IsAdminKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        key = key.Trim().ToUpperInvariant();
        using (var sha = SHA256.Create())
        {
            var h = sha.ComputeHash(Encoding.UTF8.GetBytes(key));
            var sb = new StringBuilder(); foreach (var b in h) sb.Append(b.ToString("x2"));
            return sb.ToString() == AdminHash;
        }
    }

    static uint Check(ulong payload)
    {
        using (var mac = new HMACSHA256(Encoding.UTF8.GetBytes(Secret)))
        {
            var h = mac.ComputeHash(BitConverter.GetBytes(payload));
            return (uint)(h[0] | (h[1] << 8) | ((h[2] & 0x0f) << 16));   // 20 Bit
        }
    }

    /// kind: 0 = Münzen, 1 = EP, 2+ = Ware (Index in der Warenliste); amount 1..4095
    public static string Make(int kind, int amount)
    {
        var rnd = new Random();
        ulong serial = (ulong)rnd.Next(0, 65536);
        ulong payload = ((ulong)(kind & 0xf) << 28) | ((ulong)(amount & 0xfff) << 16) | serial;   // 32 Bit
        ulong full = (payload << 20) | Check(payload);                                             // 52 Bit
        var sb = new StringBuilder();
        for (int i = 10; i >= 0; i--) sb.Append(Alphabet[(int)((full >> (i * 5)) & 31)]);
        string s = sb.ToString();   // 11 Zeichen
        return "SH-" + s.Substring(0, 4) + "-" + s.Substring(4, 4) + "-" + s.Substring(8, 3);
    }

    /// Prüft einen Code; liefert false bei Tippfehler oder ungültigem Code
    public static bool Read(string code, out int kind, out int amount, out string norm)
    {
        kind = amount = 0; norm = "";
        if (string.IsNullOrEmpty(code)) return false;
        var sb = new StringBuilder();
        foreach (char ch0 in code.ToUpperInvariant())
        {
            char ch = ch0 == 'O' ? '0' : (ch0 == 'I' || ch0 == 'L') ? '1' : ch0;
            if (Alphabet.IndexOf(ch) >= 0) sb.Append(ch);
        }
        string s = sb.ToString();
        if (s.Length == 13 && s.StartsWith("SH")) s = s.Substring(2);   // Vorsatz "SH-" weglassen
        if (s.Length != 11) return false;
        ulong full = 0;
        foreach (char ch in s) full = (full << 5) | (ulong)Alphabet.IndexOf(ch);
        ulong payload = full >> 20;
        if ((uint)(full & 0xfffff) != Check(payload)) return false;
        kind = (int)((payload >> 28) & 0xf);
        amount = (int)((payload >> 16) & 0xfff);
        norm = s;
        return amount > 0;
    }
}
