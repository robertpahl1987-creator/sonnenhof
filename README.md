# Sonnenhof – Farm-Spiel als Android-App

Es gibt zwei getrennte Apps, die nebeneinander installiert sein können:

| App | Für wen | Wann sie gebaut wird |
|---|---|---|
| **Sonnenhof Test** (orangenes Icon) | nur zum Testen | automatisch bei jeder Änderung → Release `test-N` (Vorabversion) |
| **Sonnenhof** | für alle | nur auf Knopfdruck: *Actions → Offizielle Version veröffentlichen → Run workflow* → Release `vN` |

Beide Apps aktualisieren sich beim Start selbst (Fortschrittsbalken), jede nur aus ihrem eigenen Kanal.

Das Spiel selbst liegt in `app/src/main/assets/index.html`.
