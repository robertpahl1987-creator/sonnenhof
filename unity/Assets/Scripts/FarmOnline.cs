using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// Online-Funktionen über Supabase: Spielername, Freunde, Besuche, Geschenke, Tauschmarkt,
/// Nachbarschaft (Dorf) und Wochen-Rangliste. Alle Aufrufe gehen an Datenbank-Funktionen (sh_…),
/// die das Spieler-Geheimnis prüfen; direkter Tabellenzugriff ist gesperrt.
public partial class Farm
{
    const string SB_URL = "https://qoatkmjobrlnqadsfmhs.supabase.co";
    const string SB_KEY = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6InFvYXRrbWpvYnJsbnFhZHNmbWhzIiwicm9sZSI6ImFub24iLCJpYXQiOjE3OTU3MDQzNjksImV4cCI6MjExMTI4MDM2OX0.avIYDRflYpr4a52B1ckqpnVk0B861FIGttLLgCWJFzA";

    // ---------- Antworten (JsonUtility) ----------
    [Serializable] class RResp { public bool ok; public string msg; public string id, code, name; public int likes, coins, qty, used; public string item; }
    [Serializable] class RInbox { public string kind; public string @from; public string item; public int qty, coins; }
    [Serializable] class RSync { public bool ok; public string code, name; public int likes; public RInbox[] items; }
    [Serializable] class RFriend { public string id, name, title; public int level, hearts; public bool online, gift, like, help; }
    [Serializable] class RFriends { public bool ok; public RFriend[] items; }
    [Serializable] class RTrade { public long id; public string seller, give, want; public bool mine; public int gq, wq; }
    [Serializable] class RTrades { public bool ok; public RTrade[] items; }
    [Serializable] class RMember { public string name; public int level, amount; }
    [Serializable] class RVillage { public bool ok, none; public string name, code, goal; public int level, goalq, progress; public RMember[] items; }
    [Serializable] class RBoard { public string name, title; public int level, score; public bool me; }
    [Serializable] class RBoards { public bool ok; public RBoard[] items; }
    [Serializable] class RVisit { public bool ok; public string msg, name, title, farm; public int level, likes; }
    [Serializable] class RFarm { public int lv, fields, deco, areas, chicken, cow; public string crops, prods, title, wish; public bool horse; }

    // ---------- Zustand ----------
    string OnId { get { return PlayerPrefs.GetString("sh_on_id", ""); } }
    string OnSecret
    {
        get
        {
            string s = PlayerPrefs.GetString("sh_on_secret", "");
            if (s == "") { s = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"); PlayerPrefs.SetString("sh_on_secret", s); PlayerPrefs.Save(); }
            return s;
        }
    }
    bool Online => OnId != "";
    string onName = "", onCode = "", onTab = "friends", onBusy = "", onError = "";
    int onLikes;
    RFriend[] friends = new RFriend[0];
    RTrade[] trades = new RTrade[0];
    RVillage village;
    RBoard[] board = new RBoard[0];
    RVisit visiting; string visitingId = "";
    string inName = "", inFriend = "", inVillage = "";
    int tGive, tGiveQ = 2, tWant, tWantQ = 4, vGiveQ = 5;
    float nextSync;

    static string J(string s)
    {
        if (s == null) return "null";
        var sb = new StringBuilder("\"");
        foreach (char c in s)
        {
            if (c == '"' || c == '\\') sb.Append('\\').Append(c);
            else if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4"));
            else sb.Append(c);
        }
        return sb.Append('"').ToString();
    }
    string Me() { return "\"p_id\":" + J(OnId) + ",\"p_secret\":" + J(OnSecret); }

    // ---------- Aufruf einer Datenbank-Funktion ----------
    void Rpc(string fn, string body, Action<string> done, string busy = "")
    {
        StartCoroutine(RpcCo(fn, body, done, busy));
    }
    IEnumerator RpcCo(string fn, string body, Action<string> done, string busy)
    {
        if (busy != "") onBusy = busy;
        var req = new UnityWebRequest(SB_URL + "/rest/v1/rpc/" + fn, "POST");
        req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{" + body + "}"));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("apikey", SB_KEY);
        req.SetRequestHeader("Authorization", "Bearer " + SB_KEY);
        req.timeout = 15;
        yield return req.SendWebRequest();
        if (busy != "") onBusy = "";
        if (req.result != UnityWebRequest.Result.Success)
        {
            string t = req.downloadHandler != null ? req.downloadHandler.text : "";
            if (t.Contains("\"message\":\"auth\"")) { onError = "Anmeldung ungültig – bitte neu registrieren."; PlayerPrefs.DeleteKey("sh_on_id"); }
            else onError = "Keine Verbindung zum Server.";
            done?.Invoke(null);
        }
        else { onError = ""; done?.Invoke(req.downloadHandler.text); }
        req.Dispose();
    }
    static T Parse<T>(string s) where T : class { if (string.IsNullOrEmpty(s)) return null; try { return JsonUtility.FromJson<T>(s); } catch { return null; } }
    void Say(string s) { var r = Parse<RResp>(s); if (r != null && !string.IsNullOrEmpty(r.msg)) Toast(r.msg); }

    // ---------- Anmelden ----------
    void Register(string name)
    {
        Rpc("sh_register", "\"p_name\":" + J(name) + ",\"p_secret\":" + J(OnSecret), s =>
        {
            var r = Parse<RResp>(s);
            if (r == null) return;
            if (!r.ok) { Toast(r.msg); return; }
            PlayerPrefs.SetString("sh_on_id", r.id); PlayerPrefs.Save();
            onName = r.name; onCode = r.code; Toast("Willkommen, " + r.name + "!");
            SyncNow(); LoadTab();
        }, "Anmelden …");
    }

    // ---------- Abgleich: Hof-Stand hochladen, Postfach abholen ----------
    string FarmJson()
    {
        var crops = new StringBuilder(); foreach (var f in S.fields) if (f.c != "") crops.Append(f.c).Append(',');
        var prods = new StringBuilder(); foreach (var p in S.prods) prods.Append(p.id).Append(':').Append(p.lv).Append(',');
        return "{\"lv\":" + S.lv + ",\"fields\":" + S.fields.Count + ",\"crops\":" + J(crops.ToString()) + ",\"prods\":" + J(prods.ToString()) +
               ",\"deco\":" + S.deco.Count + ",\"areas\":" + OwnedAreas() + ",\"chicken\":" + Count("chicken") + ",\"cow\":" + Count("cow") +
               ",\"horse\":" + (S.horse ? "true" : "false") + ",\"title\":" + J(S.title) + ",\"wish\":" + J(S.wishK != "" ? S.wishK + ":" + S.wishN : "") + "}";
    }
    void SyncNow()
    {
        if (!Online) return;
        CheckWeek();
        nextSync = Time.time + 60f;
        string body = Me() + ",\"p_level\":" + S.lv + ",\"p_title\":" + J(S.title) + ",\"p_farm\":" + FarmJson() + ",\"p_week_id\":" + WeekNow() + ",\"p_week_score\":" + Mathf.Max(0, WeekProgress());
        Rpc("sh_sync", body, s =>
        {
            var r = Parse<RSync>(s); if (r == null || !r.ok) return;
            onName = r.name; onCode = r.code; onLikes = r.likes;
            if (r.items == null || r.items.Length == 0) return;
            var msgs = new List<string>();
            foreach (var it in r.items)
            {
                switch (it.kind)
                {
                    case "gift": case "trade":
                        if (NAME.ContainsKey(it.item))
                        {
                            if (Used() + it.qty <= S.cap) Add(it.item, it.qty); else S.coins += VAL[it.item] * it.qty;
                            msgs.Add((it.kind == "gift" ? "Geschenk von " : "Tausch mit ") + it.@from + ": " + it.qty + "× " + NAME[it.item]);
                        }
                        break;
                    case "like": S.coins += it.coins; msgs.Add(it.@from + " gefällt dein Hof (+" + it.coins + " Münzen)"); break;
                    case "village": S.coins += it.coins; msgs.Add("Dorf-Belohnung von " + it.@from + ": +" + it.coins + " Münzen"); break;
                    case "friend": msgs.Add(it.@from + " ist jetzt dein Freund"); break;
                    case "wish":
                        if (NAME.ContainsKey(it.item))
                        {
                            if (Used() + it.qty <= S.cap) Add(it.item, it.qty); else S.coins += VAL[it.item] * it.qty;
                            msgs.Add(it.@from + " hat deinen Wunsch erfüllt: " + it.qty + "× " + NAME[it.item]);
                            if (S.wishK == it.item) S.wishK = "";
                        }
                        break;
                    case "help":
                        long t = Now(); bool sped = false;
                        foreach (var f in S.fields) if (f.c != "" && f.e > t) { f.e = t + (f.e - t) / 2; sped = true; }
                        if (!sped) S.coins += 10;
                        msgs.Add(it.@from + " hat beim Gießen geholfen" + (sped ? " – Felder wachsen schneller!" : " (+10 Münzen)"));
                        break;
                }
            }
            Commit();
            Toast(msgs.Count == 1 ? msgs[0] : msgs.Count + " Neuigkeiten von Freunden – siehe Freunde-Fenster");
            inboxLog.InsertRange(0, msgs); if (inboxLog.Count > 20) inboxLog.RemoveRange(20, inboxLog.Count - 20);
        });
    }
    readonly List<string> inboxLog = new List<string>();

    void UpdateOnline()
    {
        if (Online && Time.time > nextSync) SyncNow();
    }

    void LoadTab()
    {
        if (!Online) return;
        if (onTab == "friends") Rpc("sh_friends_list", Me(), s => { var r = Parse<RFriends>(s); if (r != null && r.items != null) friends = r.items; }, "Lade Freunde …");
        else if (onTab == "market") Rpc("sh_trades_list", Me(), s => { var r = Parse<RTrades>(s); if (r != null && r.items != null) trades = r.items; }, "Lade Markt …");
        else if (onTab == "village") Rpc("sh_village_info", Me(), s => { village = Parse<RVillage>(s); }, "Lade Nachbarschaft …");
        else if (onTab == "contest") LoadContest();
        else if (onTab == "board") Rpc("sh_leaderboard", Me() + ",\"p_week\":" + WeekNow(), s => { var r = Parse<RBoards>(s); if (r != null && r.items != null) board = r.items; }, "Lade Rangliste …");
    }

    // ---------- Fenster ----------
    bool OnlinePanel()
    {
        if (panel == "visit") { VisitPanel(); return true; }
        if (panel != "online") return false;
        GUILayout.Label("Freunde & Nachbarn", sBig);
        if (onBusy != "") GUILayout.Label("<size=12>" + onBusy + "</size>", sLbl);
        if (onError != "") GUILayout.Label("<size=12><color=#b03020>" + onError + "</color></size>", sLbl);

        if (!Online)
        {
            GUILayout.Label("Wähle deinen <b>Spielernamen</b>. Unter diesem Namen sehen dich deine Freunde.", sLbl);
            inName = GUILayout.TextField(inName, 16, GUILayout.Height(40));
            if (GUILayout.Button("Los geht's", sBtn, GUILayout.Height(44)) && onBusy == "") Register(inName);
            GUILayout.Label("<size=12>Du brauchst keine E-Mail und kein Passwort. Dein Hof bleibt auf deinem Handy, nur Name, Level und ein kurzer Hof-Überblick gehen an den Server.</size>", sLbl);
            return true;
        }

        GUILayout.BeginHorizontal();
        string[] keys = { "friends", "market", "village", "board", "contest" }, labels = { "Freunde", "Markt", "Dorf", "Liste", "Höfe" };
        for (int i = 0; i < 5; i++)
            if (GUILayout.Button(labels[i], onTab == keys[i] ? sBtn : sBtnSec, GUILayout.Height(38))) { onTab = keys[i]; LoadTab(); }
        GUILayout.EndHorizontal();
        GUILayout.Space(6);
        if (onTab == "friends") FriendsTab();
        else if (onTab == "market") MarketTab();
        else if (onTab == "village") VillageTab();
        else if (onTab == "contest") ContestTab();
        else BoardTab();
        return true;
    }

    void FriendsTab()
    {
        GUILayout.Label("Du bist <b>" + onName + "</b> · dein Freundes-Code: <size=20><b>" + onCode + "</b></size> · " + onLikes + " Daumen", sLbl);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Code kopieren", sBtnSec, GUILayout.Height(38))) { GUIUtility.systemCopyBuffer = "Spiel mit mir Sonnenhof! Mein Freundes-Code: " + onCode; Toast("Kopiert – schick ihn per WhatsApp."); }
        if (GUILayout.Button("Neu laden", sBtnSec, GUILayout.Height(38))) { SyncNow(); LoadTab(); }
        GUILayout.EndHorizontal();
        GUILayout.Space(6);
        GUILayout.Label("<b>Freund hinzufügen</b>", sLbl);
        GUILayout.BeginHorizontal();
        inFriend = GUILayout.TextField(inFriend, 8, GUILayout.Height(40));
        if (GUILayout.Button("Hinzufügen", sBtn, GUILayout.Height(40), GUILayout.Width(130)) && inFriend.Trim() != "")
        { Rpc("sh_add_friend", Me() + ",\"p_code\":" + J(inFriend), s => { Say(s); inFriend = ""; LoadTab(); }, "Suche …"); }
        GUILayout.EndHorizontal();

        if (inboxLog.Count > 0)
        {
            GUILayout.Space(6); GUILayout.Label("<b>Neuigkeiten</b>", sLbl);
            for (int i = 0; i < Mathf.Min(5, inboxLog.Count); i++) GUILayout.Label("<size=12>· " + inboxLog[i] + "</size>", sLbl);
        }
        WishEditor();
        GUILayout.Space(8);
        GUILayout.Label("<b>Deine Freunde</b> (" + friends.Length + ")", sLbl);
        if (friends.Length == 0) GUILayout.Label("<size=13>Noch keine Freunde. Schick deinen Code an Freunde oder gib ihren Code oben ein.</size>", sLbl);
        foreach (var f in friends)
        {
            string hearts = f.hearts >= 50 ? "♥♥♥" : f.hearts >= 20 ? "♥♥" : "♥";
            GUILayout.Label("<b>" + f.name + "</b>" + (f.title != "" ? " · " + f.title : "") + " · Level " + f.level + " · " + hearts + " " + f.hearts + (f.online ? " · <color=#3f8f25>online</color>" : ""), sLbl);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Besuchen", sBtn, GUILayout.Height(36))) Visit(f.id);
            GUI.enabled = f.gift; if (GUILayout.Button(f.gift ? "Geschenk" : "✓", sBtnSec, GUILayout.Height(36))) Act2(f.id, "gift");
            GUI.enabled = f.like; if (GUILayout.Button(f.like ? "Daumen" : "✓", sBtnSec, GUILayout.Height(36))) Act2(f.id, "like");
            GUI.enabled = f.help; if (GUILayout.Button(f.help ? "Gießen" : "✓", sBtnSec, GUILayout.Height(36))) Act2(f.id, "help");
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Space(4);
        }
        GUILayout.Label("<size=12>Mit mehr Herzen werden Geschenke größer: ab 20 doppelt, ab 50 dreifach.</size>", sLbl);
    }

    void Act2(string friend, string kind)
    {
        Rpc("sh_action", Me() + ",\"p_friend\":" + J(friend) + ",\"p_kind\":" + J(kind), s =>
        {
            var r = Parse<RResp>(s); if (r == null) return;
            Toast(r.msg);
            if (r.ok && r.coins > 0) { S.coins += r.coins; Commit(); }
            if (r.ok) Track("social", 1);
            LoadTab();
            if (panel == "visit" && visitingId == friend) Visit(friend);
        }, "…");
    }

    void Visit(string friend)
    {
        visitingId = friend;
        Rpc("sh_visit", Me() + ",\"p_friend\":" + J(friend), s => { visiting = Parse<RVisit>(s); if (visiting != null && visiting.ok) { panel = "visit"; scroll = Vector2.zero; } else Say(s); }, "Besuche …");
    }

    void VisitPanel()
    {
        if (visiting == null) { panel = "online"; return; }
        var f = Parse<RFarm>(visiting.farm) ?? new RFarm();
        GUILayout.Label("Hof von " + visiting.name, sBig);
        GUILayout.Label((visiting.title != "" ? visiting.title + " · " : "") + "Level " + visiting.level + " · " + visiting.likes + " Daumen", sLbl);
        GUILayout.Space(6);
        GUILayout.Label("Felder: " + f.fields + "" + (string.IsNullOrEmpty(f.crops) ? "" : " · wächst gerade: " + CropsText(f.crops)), sLbl);
        GUILayout.Label("Tiere: " + f.chicken + " Hühner, " + f.cow + " Kühe" + (f.horse ? ", ein Pferd" : ""), sLbl);
        GUILayout.Label("Gebäude: " + (string.IsNullOrEmpty(f.prods) ? "noch keine besonderen" : ProdsText(f.prods)), sLbl);
        GUILayout.Label("Deko: " + f.deco + " Deko-Stücke · " + f.areas + " von 4 Gebieten gekauft", sLbl);
        GUILayout.Space(8);
        var fr = Array.Find(friends, x => x.id == visitingId);
        GUILayout.BeginHorizontal();
        GUI.enabled = fr == null || fr.like; if (GUILayout.Button("Daumen hoch", sBtn, GUILayout.Height(42))) Act2(visitingId, "like");
        GUI.enabled = fr == null || fr.help; if (GUILayout.Button("Beim Gießen helfen", sBtn, GUILayout.Height(42))) Act2(visitingId, "help");
        GUI.enabled = true;
        GUILayout.EndHorizontal();
        GUI.enabled = fr == null || fr.gift; if (GUILayout.Button("Geschenk schicken", sBtnSec, GUILayout.Height(40))) Act2(visitingId, "gift"); GUI.enabled = true;
        if (GUILayout.Button("Hof in 3D ansehen", sBtn, GUILayout.Height(42)) && onBusy == "") LoadVisit3D();
        VisitWish(f.wish);
        VisitVote();
        GUILayout.Space(6);
        if (GUILayout.Button("Zurück", sBtnSec, GUILayout.Height(38))) { panel = "online"; LoadTab(); }
        if (GUILayout.Button("<size=12>Freundschaft beenden</size>", sBtnSec, GUILayout.Height(32)))
            Rpc("sh_remove_friend", Me() + ",\"p_friend\":" + J(visitingId), s => { Toast("Freundschaft beendet."); panel = "online"; LoadTab(); });
    }
    string CropsText(string csv)
    {
        var cnt = new Dictionary<string, int>();
        foreach (var c in csv.Split(',')) if (c != "") cnt[c] = cnt.ContainsKey(c) ? cnt[c] + 1 : 1;
        var l = new List<string>(); foreach (var kv in cnt) l.Add(kv.Value + "× " + (NAME.ContainsKey(kv.Key) ? NAME[kv.Key] : kv.Key));
        return string.Join(", ", l);
    }
    string ProdsText(string csv)
    {
        var l = new List<string>();
        foreach (var c in csv.Split(',')) { if (c == "") continue; var p = c.Split(':'); var d = BDefOf(p[0]); if (d != null) l.Add(d.name + (p.Length > 1 && p[1] != "1" ? " (St. " + p[1] + ")" : "")); }
        return string.Join(", ", l);
    }

    // ---------- Tauschmarkt ----------
    List<string> AllGoods() { return new List<string>(NAME.Keys); }
    void MarketTab()
    {
        var goods = AllGoods();
        var mine = new List<string>(); foreach (var it in S.inv) if (it.n > 0) mine.Add(it.k);
        GUILayout.Label("<b>Neues Angebot</b> – deine Freunde und Nachbarn sehen es", sLbl);
        if (mine.Count == 0) GUILayout.Label("Deine Scheune ist leer.", sLbl);
        else
        {
            tGive = Mathf.Clamp(tGive, 0, mine.Count - 1); tWant = Mathf.Clamp(tWant, 0, goods.Count - 1);
            string g = mine[tGive], w = goods[tWant];
            tGiveQ = Mathf.Clamp(tGiveQ, 1, Mathf.Max(1, Has(g)));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Ich gebe: " + tGiveQ + "× " + NAME[g], sBtnSec, GUILayout.Height(38))) tGive = (tGive + 1) % mine.Count;
            if (GUILayout.Button("−", sBtnSec, GUILayout.Height(38), GUILayout.Width(44))) tGiveQ--;
            if (GUILayout.Button("+", sBtnSec, GUILayout.Height(38), GUILayout.Width(44))) tGiveQ++;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Ich will: " + tWantQ + "× " + NAME[w], sBtnSec, GUILayout.Height(38))) tWant = (tWant + 1) % goods.Count;
            if (GUILayout.Button("−", sBtnSec, GUILayout.Height(38), GUILayout.Width(44))) tWantQ = Mathf.Max(1, tWantQ - 1);
            if (GUILayout.Button("+", sBtnSec, GUILayout.Height(38), GUILayout.Width(44))) tWantQ = Mathf.Min(999, tWantQ + 1);
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Anbieten", sBtn, GUILayout.Height(42)) && g != w && Has(g) >= tGiveQ && onBusy == "")
            {
                int q = tGiveQ; Take(g, q); Commit();      // Ware liegt beim Markt, bis jemand tauscht oder du zurückziehst
                Rpc("sh_trade_post", Me() + ",\"p_give\":" + J(g) + ",\"p_give_qty\":" + q + ",\"p_want\":" + J(w) + ",\"p_want_qty\":" + tWantQ, s =>
                {
                    var r = Parse<RResp>(s);
                    if (r == null || !r.ok) { Add(g, q); Commit(); }
                    Say(s); LoadTab();
                }, "Stelle ein …");
            }
        }
        GUILayout.Space(8);
        GUILayout.Label("<b>Angebote</b>", sLbl);
        if (trades.Length == 0) GUILayout.Label("<size=13>Gerade keine Angebote von Freunden oder Nachbarn.</size>", sLbl);
        foreach (var t in trades)
        {
            if (!NAME.ContainsKey(t.give) || !NAME.ContainsKey(t.want)) continue;
            string txt = (t.mine ? "Dein Angebot: " : t.seller + " gibt ") + t.gq + "× " + NAME[t.give] + " für " + t.wq + "× " + NAME[t.want] + (t.mine ? "" : " (du hast " + Has(t.want) + ")");
            if (t.mine)
            {
                if (Row(txt, "Zurückziehen", onBusy == "", 130))
                    Rpc("sh_trade_cancel", Me() + ",\"p_trade\":" + t.id, s => { var r = Parse<RResp>(s); if (r != null && r.ok) { AddOrCoins(r.item, r.qty); Commit(); } Say(s); LoadTab(); }, "…");
            }
            else if (Row(txt, "Tauschen", Has(t.want) >= t.wq && onBusy == "", 120))
            {
                var tt = t; Take(tt.want, tt.wq); Commit();
                Rpc("sh_trade_accept", Me() + ",\"p_trade\":" + tt.id, s =>
                {
                    var r = Parse<RResp>(s);
                    if (r != null && r.ok) { AddOrCoins(r.item, r.qty); Track("trades", 1); }
                    else { Add(tt.want, tt.wq); }
                    Commit(); Say(s); LoadTab();
                }, "Tausche …");
            }
        }
    }
    void AddOrCoins(string k, int n)
    {
        if (string.IsNullOrEmpty(k) || !NAME.ContainsKey(k)) return;
        if (Used() + n <= S.cap) Add(k, n); else { S.coins += VAL[k] * n; Toast("Scheune voll – als Münzen gutgeschrieben."); }
    }

    // ---------- Nachbarschaft ----------
    void VillageTab()
    {
        if (village == null) { GUILayout.Label("…", sLbl); return; }
        if (village.none)
        {
            GUILayout.Label("Gemeinsam mit Nachbarn große Dorf-Aufträge erfüllen. Ist ein Auftrag voll, steigt das Dorf auf, und <b>alle</b> bekommen Münzen.", sLbl);
            inVillage = GUILayout.TextField(inVillage, 24, GUILayout.Height(40));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Beitreten (Code)", sBtn, GUILayout.Height(42)) && inVillage.Trim() != "") Rpc("sh_village_join", Me() + ",\"p_code\":" + J(inVillage), s => { Say(s); LoadTab(); }, "…");
            if (GUILayout.Button("Neu gründen (Name)", sBtnSec, GUILayout.Height(42)) && inVillage.Trim() != "") Rpc("sh_village_create", Me() + ",\"p_name\":" + J(inVillage), s => { Say(s); LoadTab(); }, "…");
            GUILayout.EndHorizontal();
            GUILayout.Label("<size=12>Oben entweder den Code einer Nachbarschaft eingeben oder einen Namen für eine neue.</size>", sLbl);
            return;
        }
        GUILayout.Label("<b>" + village.name + "</b> · Dorf-Stufe " + village.level + " · Code: <b>" + village.code + "</b>", sLbl);
        if (GUILayout.Button("Code kopieren", sBtnSec, GUILayout.Height(36))) { GUIUtility.systemCopyBuffer = "Komm in meine Sonnenhof-Nachbarschaft! Code: " + village.code; Toast("Kopiert."); }
        string gname = NAME.ContainsKey(village.goal) ? NAME[village.goal] : village.goal;
        GUILayout.Label("Dorf-Auftrag: <b>" + village.goalq + "× " + gname + "</b> · geschafft: " + village.progress + " / " + village.goalq, sLbl);
        var bar = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true));
        GUI.DrawTexture(bar, tTrack); GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(village.progress / (float)Mathf.Max(1, village.goalq)), bar.height), tFillG);
        int have = Has(village.goal);
        vGiveQ = Mathf.Clamp(vGiveQ, 1, Mathf.Max(1, have));
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("−", sBtnSec, GUILayout.Height(40), GUILayout.Width(44))) vGiveQ--;
        if (GUILayout.Button("+", sBtnSec, GUILayout.Height(40), GUILayout.Width(44))) vGiveQ++;
        GUI.enabled = have >= vGiveQ && onBusy == "";
        if (GUILayout.Button(vGiveQ + "× " + gname + " beitragen (du hast " + have + ")", sBtn, GUILayout.Height(40)))
        {
            int q = vGiveQ; string g = village.goal; Take(g, q); Commit();
            Rpc("sh_village_give", Me() + ",\"p_item\":" + J(g) + ",\"p_qty\":" + q, s =>
            {
                var r = Parse<RResp>(s);
                if (r == null || !r.ok) { Add(g, q); }
                else { if (r.used < q) Add(g, q - r.used); GainXP(r.used); Track("village", r.used); }
                Commit(); Say(s); LoadTab(); SyncNow();
            }, "…");
        }
        GUI.enabled = true;
        GUILayout.EndHorizontal();
        GUILayout.Space(6);
        GUILayout.Label("<b>Nachbarn</b> (" + (village.items != null ? village.items.Length : 0) + "/20)", sLbl);
        if (village.items != null) foreach (var m in village.items) GUILayout.Label("· " + m.name + " · Level " + m.level + " · beigetragen: " + m.amount, sLbl);
        GUILayout.Space(8);
        if (GUILayout.Button("<size=12>Nachbarschaft verlassen</size>", sBtnSec, GUILayout.Height(32))) Rpc("sh_village_leave", Me(), s => { Say(s); LoadTab(); });
    }

    // ---------- Rangliste ----------
    void BoardTab()
    {
        CheckWeek();
        GUILayout.Label("Wochen-Aufgabe: <b>" + WEEK_AMOUNT[WeekIdx()] + "× " + NAME[WEEK_GOODS[WeekIdx()]] + "</b> – wer sammelt am meisten?", sLbl);
        int i = 1;
        foreach (var b in board)
        {
            string line = i + ". " + b.name + (b.title != "" ? " (" + b.title + ")" : "") + " · " + b.score;
            GUILayout.Label(b.me ? "<b>" + line + "  ← du</b>" : line, sLbl);
            i++;
        }
        if (board.Length <= 1) GUILayout.Label("<size=12>Füge Freunde hinzu oder tritt einer Nachbarschaft bei, um dich mit ihnen zu messen.</size>", sLbl);
    }
}
