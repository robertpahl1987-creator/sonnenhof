using System;
using UnityEngine;

/// Spielstand in der Cloud: automatische Sicherung, Wiederherstellungs-Schlüssel,
/// Wiederherstellen nach Neuinstallation oder auf einem neuen Handy.
public partial class Farm
{
    [Serializable] class RCloud { public bool ok; public string msg, id, name, code, recovery, data; }
    bool freshGame;
    float nextBackup = 20f, nextRegTry = 6f; string lastBackupJson = "";
    string inRestoreCode = "", inRestoreKey = "", inNewName = "";
    string RecoveryKey { get { return PlayerPrefs.GetString("sh_recovery", ""); } }
    string LastBackupText { get { return PlayerPrefs.GetString("sh_backup_at", ""); } }

    void StartCloud()
    {
        if (freshGame && !Online) { panel = "welcome"; scroll = Vector2.zero; }
    }

    void UpdateCloud()
    {
        if (S == null) return;
        // Ohne Konto: still ein Konto anlegen, damit der Hof gesichert werden kann
        if (!Online && panel != "welcome" && Time.time > nextRegTry)
        {
            nextRegTry = Time.time + 120f;
            string nm = "Landwirt" + UnityEngine.Random.Range(1000, 9999);
            Rpc("sh_register", "\"p_name\":" + J(nm) + ",\"p_secret\":" + J(OnSecret), s =>
            {
                var r = Parse<RResp>(s); if (r == null || !r.ok) return;
                PlayerPrefs.SetString("sh_on_id", r.id); PlayerPrefs.Save();
                onName = r.name; onCode = r.code;
                FetchRecovery(); BackupNow();
            });
            return;
        }
        if (Online && RecoveryKey == "" && Time.time > nextBackup - 10f && Time.time > 5f) FetchRecovery();
        if (Online && Time.time > nextBackup) { nextBackup = Time.time + 120f; BackupNow(); }
    }

    void FetchRecovery()
    {
        if (!Online) return;
        Rpc("sh_recovery", Me(), s =>
        {
            var r = Parse<RCloud>(s); if (r == null || !r.ok) return;
            PlayerPrefs.SetString("sh_recovery", r.recovery); PlayerPrefs.SetString("sh_code", r.code); PlayerPrefs.Save();
            if (onCode == "") onCode = r.code;
        });
    }

    void BackupNow(bool force = false)
    {
        if (!Online || S == null) return;
        string json = JsonUtility.ToJson(S);
        if (!force && json == lastBackupJson) return;
        lastBackupJson = json;
        Rpc("sh_backup", Me() + ",\"p_data\":" + J(json) + ",\"p_level\":" + S.lv, s =>
        {
            var r = Parse<RCloud>(s);
            if (r != null && r.ok) { PlayerPrefs.SetString("sh_backup_at", DateTime.Now.ToString("dd.MM. HH:mm")); PlayerPrefs.Save(); if (force) Toast("Hof in der Cloud gesichert."); }
            else lastBackupJson = "";
        });
    }

    void Restore(string code, string key)
    {
        string newSecret = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
        Rpc("sh_restore", "\"p_code\":" + J(code.Trim()) + ",\"p_recovery\":" + J(key.Trim()) + ",\"p_new_secret\":" + J(newSecret), s =>
        {
            var r = Parse<RCloud>(s);
            if (r == null) { Toast("Keine Verbindung zum Server."); return; }
            if (!r.ok) { Toast(r.msg); return; }
            PlayerPrefs.SetString("sh_on_id", r.id); PlayerPrefs.SetString("sh_on_secret", newSecret);
            PlayerPrefs.SetString("sh_recovery", key.Trim().ToUpper()); PlayerPrefs.SetString("sh_code", r.code);
            onName = r.name; onCode = r.code;
            if (!string.IsNullOrEmpty(r.data))
            {
                PlayerPrefs.SetString("sonnenhof", r.data); PlayerPrefs.Save();
                S = null; Load(); SpawnVillagers(); forestKey = -1; RebuildOptional(); RebuildExtra(); RebuildMore(); Commit();
                lastLv = S.lv; lastProds = S.prods.Count; lastAreas = OwnedAreas(); lastStory = S.story; lastTrophy = Stat("trophy"); lastChests = Stat("chests"); lastCoins = S.coins;
                Celebrate("Willkommen zurück!", true);
            }
            else { PlayerPrefs.Save(); Toast("Konto übernommen – es war noch kein Spielstand gesichert."); }
            panel = "";
        }, "Hole Spielstand …");
    }

    void RestoreFields()
    {
        GUILayout.Label("Hof-Code (6 Zeichen):", sLbl);
        inRestoreCode = GUILayout.TextField(inRestoreCode, 8, GUILayout.Height(40));
        GUILayout.Label("Schlüssel (z. B. AB12-CD34):", sLbl);
        inRestoreKey = GUILayout.TextField(inRestoreKey, 10, GUILayout.Height(40));
        GUI.enabled = onBusy == "" && inRestoreCode.Trim().Length >= 4 && inRestoreKey.Trim().Length >= 8;
        if (GUILayout.Button("Spielstand wiederherstellen", sBtn, GUILayout.Height(46))) Restore(inRestoreCode, inRestoreKey);
        GUI.enabled = true;
        if (onBusy != "") GUILayout.Label("<size=12>" + onBusy + "</size>", sLbl);
    }

    bool CloudPanel()
    {
        if (panel != "welcome") return false;
        GUILayout.Label("Willkommen auf dem Sonnenhof!", sBig);
        GUILayout.Label("Bist du neu hier, oder hast du schon einen Hof, den du zurückholen möchtest?", sLbl);
        GUILayout.Space(6);
        if (GUILayout.Button("Neu anfangen", sBtn, GUILayout.Height(48))) { panel = S.lastDay != Today() ? "daily" : ""; freshGame = false; nextRegTry = Time.time + 3f; }
        GUILayout.Space(10);
        GUILayout.Label("<b>Hof wiederherstellen</b>", sLbl);
        RestoreFields();
        return true;
    }

    void CloudOptions()
    {
        GUILayout.Space(10);
        GUILayout.Label("<b>Spielstand-Sicherung</b>", sLbl);
        if (!Online) { GUILayout.Label("Dein Hof wird gleich automatisch in der Cloud gesichert (Internet nötig).", sLbl); }
        else
        {
            string code = onCode != "" ? onCode : PlayerPrefs.GetString("sh_code", "");
            GUILayout.Label("Dein Hof wird alle 2 Minuten automatisch gesichert" + (LastBackupText != "" ? " · zuletzt " + LastBackupText : "") + ".", sLbl);
            if (RecoveryKey != "")
                GUILayout.Label("Hof-Code: <size=18><b>" + code + "</b></size>\nSchlüssel: <size=18><b>" + RecoveryKey + "</b></size>\n<size=12>Mach davon einen Screenshot! Damit holst du deinen Hof zurück, falls die App neu installiert wird oder du ein neues Handy hast.</size>", sLbl);
            else if (GUILayout.Button("Schlüssel anzeigen", sBtnSec, GUILayout.Height(38))) FetchRecovery();
            if (GUILayout.Button("Jetzt sichern", sBtnSec, GUILayout.Height(40))) BackupNow(true);
            GUILayout.Space(6);
            GUILayout.Label("Spielername: <b>" + onName + "</b>", sLbl);
            GUILayout.BeginHorizontal();
            inNewName = GUILayout.TextField(inNewName, 16, GUILayout.Height(40));
            if (GUILayout.Button("Ändern", sBtnSec, GUILayout.Height(40), GUILayout.Width(90)) && inNewName.Trim().Length >= 3)
                Rpc("sh_rename", Me() + ",\"p_name\":" + J(inNewName), s => { var r = Parse<RResp>(s); if (r != null && r.ok) { onName = r.name; inNewName = ""; } Say(s); });
            GUILayout.EndHorizontal();
        }
        GUILayout.Space(8);
        GUILayout.Label("<b>Hof von einem anderen Handy holen</b> <size=12>(ersetzt den Hof auf diesem Handy)</size>", sLbl);
        RestoreFields();
    }
}
