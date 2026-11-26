# NetScan Mini-Nmap in C#

Ein eigener, kleiner Netzwerk-Scanner als Lernprojekt.

> [!Warning]
> Nur das eigene Netz oder Geräte scannen, für die eine Erlaubnis vorliegt.

## Starten

```
dotnet run
```

## Testen

In einem zweiten Terminal einen Testserver starten:

```
python -m http.server 8000
```

## Roadmap

- [x] 1. Einen einzelnen Port prüfen
- [x] 2. Einen Portbereich scannen
- [x] 3. Parallelisieren und Timeouts
- [ ] 4. Ping-Sweep über ein Subnetz
- [ ] 5. Banner Grabbing / Dienst-Erkennung
- [ ] 6. Saubere Ausgabe und Export (JSON)

## Changelog

**Session summarys unter [Summarys](Summarys/)**

### next session
- [ ] Schritt 4: Ping-Sweep über ein Subnetz
- [ ] Einen echt gefilterten Port testen (z.B. per Firewall-Regel)

### 26.11.2026
- [x] Ports werden parallel gescannt, max. 200 gleichzeitig (`SemaphoreSlim` + `Task.WhenAll`)
- [x] `1-1024` auf `127.0.0.1` dauert jetzt ~12 s statt über eine halbe Stunde
- [x] Host wird nur einmal per DNS aufgelöst, IPv4 bevorzugt
- [x] Host wird direkt nach der Eingabe geprüft (mit IP als Bestätigung), nicht erst beim Scan
- [x] Gefilterte Ports zeigen den Grund an: Timeout oder genauer Socket-Fehler (z.B. `AccessDenied` bei Port 137)
- [x] Übersicht listet auch die gefilterten Ports auf
- [x] Fortschrittsanzeige während dem Scan und Dauer am Schluss
- [x] Bei mehr als 30 Ports nur noch die Übersicht statt jede Zeile einzeln

### 20.11.2026
- [x] Mehrere Ports auf einmal eingeben: `80`, `20-25` oder `10, 244, 20-25`
- [x] Doppelte Ports werden entfernt und die Liste sortiert
- [x] Selbsttest beim Start: Testserver auf freiem Port, prüft „offen“ und „geschlossen“, sonst wird nicht gescannt
- [x] Ergebnisse werden gesammelt, am Ende gibts eine Übersicht mit den offenen Ports
- [x] Timeout auf 3000 ms erhöht, weil Windows ~2 s braucht bis ein geschlossener Port gemeldet wird
- [x] Fehlermeldungen in Rot

### 01.11.2026
- [x] Projektidee festgelegt: eigener Mini-Nmap in C#
- [x] Konsolenprojekt aufgesetzt (.NET 8, `RollForward` für neuere Versionen)
- [x] `.gitignore` und Readme erstellt, Git-Repo initialisiert
- [x] Einzelnen Port prüfen mit `TcpClient` und Timeout
- [x] Unterscheidung zwischen offen, geschlossen, gefiltert und Host nicht gefunden
- [x] Farbige Ausgabe je nach Ergebnis
- [x] Schleife eingebaut, damit man mehrere Ports nacheinander prüfen kann
- [x] Getestet mit `python -m http.server 8000` auf `127.0.0.1`