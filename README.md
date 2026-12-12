# NetScan Mini-Nmap in C#

Ein eigener, kleiner Netzwerk-Scanner als Lernprojekt.

> [!Warning]
> Nur das eigene Netz oder Geräte scannen, für die eine Erlaubnis vorliegt.

## Pictures
See the Pictures [here](/Pictures/Pictures.md).

## Version 1

**Download: [V1.0.0 auf GitHub](https://github.com/White-Foxy/mini-Nmap/releases/tag/V1.X.X)**

Das kann Version 1:
- **Selbsttest** beim Start: prüft, ob das Erkennen von offenen und geschlossenen Ports funktioniert
- **Portscan**: einzelne Ports, Bereiche und Listen (`80`, `20-25`, `10, 244, 20-25`), parallel mit max. 200 gleichzeitig
- **Ping-Sweep**: ganze IP-Bereiche anpingen (`192.168.1.1-254`), mit Latenz und Hostname
- **Filter-Diagnose**: Antworttyp eines gefilterten Ports auswerten und mit Vergleichstests eingrenzen, wo blockiert wird

### Ein wichtiger Meilenstein

Mit Version 1 hat Mini-Nmap einen wichtigen Meilenstein erreicht. Die grundlegenden Funktionen sind implementiert und das Programm ist für mich gleichzeitig ein wertvolles Lernprojekt.

Bis zu diesem Stand, insbesondere bis zum Commit [e99064c](https://github.com/White-Foxy/mini-Nmap/commit/e99064ccdd1a84d2cedbceeb17ab5cea55ea8b1e), konnte ich mein Wissen über Netzwerke praktisch anwenden und vertiefen. Dazu gehören unter anderem der `TCP Three-Way Handshake`, die Analyse von `TCP-` und `ICMP-Antworten` sowie die Eingrenzung möglicher Ursachen für gefilterte Verbindungen.

Dieses Projekt ist für mich besonders wertvoll, da ich dadurch praktische Erfahrungen sammeln konnte, die auch für eine spätere berufliche Laufbahn im Bereich Cybersecurity relevant sind, beispielsweise als **Network Security Engineer** oder **SOC Analyst**.

Mini-Nmap werde ich auch nach Version 1 kontinuierlich weiterentwickeln und um zusätzliche Funktionen erweitern.


# Nutzung
## Starten

```
dotnet run
```

## Testen

In einem zweiten Terminal einen Testserver starten:

```
python -m http.server 8000
```

## Projektstruktur

```
Program.cs             Begrüssung, Selbsttest-Aufruf und Hauptmenü
Models.cs              PortState, ResponseKind, ProbeResult
Network.cs             DNS-Auflösung, Reverse-DNS, Ping
PortChecker.cs         Port prüfen, Ports parallel scannen, Antworttyp auswerten
InputParser.cs         Eingaben für Ports und IP-Bereiche einlesen
SelfTest.cs            Selbsttest beim Start
Features/
  PortScan.cs          Menüpunkt Portscan
  PingSweep.cs         Menüpunkt Ping-Sweep
  FilterDiagnosis.cs   Menüpunkt Filter-Diagnose
```

## Roadmap

- [x] 1. Einen einzelnen Port prüfen
- [x] 2. Einen Portbereich scannen
- [x] 3. Parallelisieren und Timeouts
- [x] 4. Ping-Sweep über ein Subnetz
  - [x] Teil 0: Menü mit Pfeiltasten (Spectre.Console)
  - [x] Teil 1: einzelnen Host anpingen
  - [x] Teil 2: IP-Bereich einlesen (`192.168.1.1-254`)
  - [x] Teil 3: alle Adressen parallel pingen
  - [x] Teil 4: Ausgabe mit Latenz und Hostname
- [ ] 5. Filter-Diagnose: herausfinden, wo ein gefilterter Port blockiert wird
  - [x] Antworttyp auswerten (RST, ICMP „administratively prohibited“, Timeout)
  - [x] Vergleichstests (andere Ports am selben Host, gleicher Port zu anderem Ziel)
  - [ ] ICMP-Traceroute mit `Ping` und steigender TTL
  - [ ] Ergebnis: liegts am Ziel, am Weg oder bei mir? (Bei stillem Verwerfen nie 100 % sicher)
- [ ] 6. Banner Grabbing / Dienst-Erkennung
- [ ] 7. Saubere Ausgabe und Export (JSON)

## Changelog

**Session summarys unter [Summarys](Summarys/)**

### next session
- [ ] `Technologie & Funktionsweise` in README einfügen
- [ ] Schritt 5: ICMP-Traceroute mit `Ping` und steigender TTL
- [ ] Schritt 5: Einschätzung mit dem Traceroute zusammenführen
- [ ] Einen echt gefilterten Port testen (z.B. per Firewall-Regel)

### 12.12.2026
- [x] Version 1 fertig dokumentieren
- [x] [Advent of Code](https://adventofcode.com/) Tag 4 und 10 fertig gelöst

### 11.12.2026
- [x] `Program.cs` in mehrere Dateien aufgeteilt (siehe [Projektstruktur](#projektstruktur))
- [x] Gemeinsame Funktionen in `static class`es (`Network`, `PortChecker`, `InputParser`), Menüpunkte unter `Features/`
- [x] Version 1 ([V1.0.0](https://github.com/White-Foxy/mini-Nmap/releases/tag/V1.X.X))

### 01.12.2026
- [x] Ping-Sweep pingt ganze Bereiche parallel (max. 64 gleichzeitig, `PingAllAsync`)
- [x] Tabelle mit den Hosts, die online sind: IP, Latenz und Hostname (Reverse-DNS mit 2 s Timeout)
- [x] Neuer Menüpunkt „Filter-Diagnose“
- [x] Antworttyp auswerten: offen, RST, ICMP unerreichbar, lokal blockiert, Timeout (`ProbePortAsync`)
- [x] Vergleichstests: andere Ports + Ping am selben Host, gleicher Port zu einem Vergleichsziel
- [x] Kurze Einschätzung, ob es am Ziel, am Weg oder bei mir liegt

### 27.11.2026
- [x] Spectre.Console eingebunden, Hauptmenü mit Pfeiltasten: Portscan, Ping-Sweep, Beenden
- [x] Portscan in eigene Funktion `RunPortScanAsync` verschoben, nach „n“ gehts zurück ins Menü
- [x] Selbsttest fehlgeschlagen = Programm endet direkt
- [x] Einzelnen Host anpingen mit `Ping` und Latenz in ms
- [x] IP-Bereich einlesen: `192.168.1.5` oder `192.168.1.1-254`
- [x] Filter-Diagnose als Schritt 5 in die Roadmap aufgenommen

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
