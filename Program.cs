using System.Net.Sockets;
using System.Net;
using System.Net.NetworkInformation; // für Ping
using System.Diagnostics; // für die Stoppuhr
using Spectre.Console;


bool nmapRunning = true;

Console.ForegroundColor = ConsoleColor.Magenta;

Console.Clear();
Console.WriteLine("Willkommen bei mini Nmap!");
Console.WriteLine("Hier kannst du Ports scannen und sie beobachten.");

Console.ResetColor();

// erst schauen obs Scannen überhaupt klappt, sonst gar nicht anfangen
if (!await ProgrammTestAsync()) return;

do
{
    // Auswahl mit den Pfeiltasten, Enter bestätigt
    string choice = AnsiConsole.Prompt(
        new SelectionPrompt<string>()
            .Title("Wie kann mini Nmap dir helfen?")
            .AddChoices("Portscan", "Ping-Sweep", "Beenden"));

    switch (choice)
    {
        case "Portscan":
            await RunPortScanAsync();
            break;
        case "Ping-Sweep":
            await RunPingSweepAsync();
            break;
        case "Beenden":
            nmapRunning = false;
            break;
    }

} while (nmapRunning);

Console.ForegroundColor = ConsoleColor.DarkRed;
Console.Clear();
Console.WriteLine();
Console.WriteLine("mini Nmap wird beendet...");
Console.WriteLine();
Console.ResetColor();


// der ganze Portscan, läuft bis man "n" sagt, dann zurück ins Menü
static async Task RunPortScanAsync()
{
    bool portScanRunning = true;

    do
    {
        Console.WriteLine();
        Console.WriteLine("Es braucht ein paar Informationen, um den Port zu prüfen:");

        Console.Write("IP oder Hostname: ");
        string host = (Console.ReadLine() ?? "").Trim();

        if (host == "")
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Keine Adresse eingegeben.");
            Console.ResetColor();
            continue; // nochmal von vorne
        }

        // gleich hier schauen obs den Host gibt, dann muss man nicht erst Ports eintippen
        // (und nur einmal auflösen, sonst fragt jeder Port nochmal beim DNS nach)
        string? ip = await ResolveHostAsync(host);

        if (ip == null)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Host \"{host}\" nicht gefunden.");
            Console.ResetColor();
            continue;
        }

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"  -> {ip}");
        Console.ResetColor();

        Console.Write("Ports (z.B. 80 oder 20-25 oder 10, 244, 20-25): ");
        string portInput = (Console.ReadLine() ?? "").Trim();

        if (!TryParsePorts(portInput, out List<int> ports))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine();
            Console.WriteLine("Ungültige Ports.");
            Console.ResetColor();
            continue;
        }

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"Prüfe {host} ({ip}): {ports.Count} Port(s) ...");
        Console.ResetColor();

        var stopwatch = Stopwatch.StartNew();

        // Windows braucht ~2s bis "abgelehnt" kommt, deshalb 3s Timeout.
        // Dafür laufen bis zu 200 Ports gleichzeitig, dann ists trotzdem schnell
        var results = await ScanPortsAsync(ip, ports, maxParallel: 200, timeoutMs: 3000);

        stopwatch.Stop();

        // bei wenigen Ports jeden einzeln zeigen, bei vielen reicht die Übersicht
        if (results.Count <= 30)
        {
            Console.WriteLine();
            foreach (var r in results)
            {
                PrintResult(r.Port, r.State, r.Reason);
            }
        }

        PrintSummary(results);
        Console.WriteLine($"Dauer: {stopwatch.Elapsed.TotalSeconds:0.0} s");

        // continue springt bei do/while hier runter zur Bedingung die ist dann noch true
        portScanRunning = WantToContinuePortScan();

    } while (portScanRunning);
}

// Ping-Sweep: Bereich einlesen und pingen
static async Task RunPingSweepAsync()
{
    Console.WriteLine();
    Console.Write("IP oder Bereich (z.B. 192.168.1.5 oder 192.168.1.1-254): ");
    string input = (Console.ReadLine() ?? "").Trim();

    if (!TryParseIpRange(input, out List<IPAddress> addresses))
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("Ungültiger Bereich.");
        Console.ResetColor();
        return; // zurück ins Menü
    }

    // bei einer Adresse gleich pingen, das geht ja schnell
    if (addresses.Count == 1)
    {
        var (online, ms, reason) = await PingHostAsync(addresses[0], timeoutMs: 1000);
        PrintPingResult(addresses[0], online, ms, reason);
        Console.WriteLine();
        return;
    }

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"{addresses.Count} Adressen: {addresses[0]} bis {addresses[^1]}");
    Console.ResetColor();

    // Teil 3: alle Adressen parallel pingen (gleich wie ScanPortsAsync)
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine("Bereiche pingen kommt in Teil 3, im Moment geht nur eine einzelne Adresse.");
    Console.ResetColor();
    Console.WriteLine();
}


// Selbsttest: kleiner Server auf freiem Port
static async Task<bool> ProgrammTestAsync()
{
    Console.ForegroundColor = ConsoleColor.Blue;
    Console.WriteLine();
    Console.WriteLine("Selbsttest gestartet...");
    Console.ResetColor();

    await Task.Delay(1000);

    bool test1 = false;
    bool test2 = false;

    // Port 0 = Windows sucht selbst einen freien aus
    var listener = new TcpListener(IPAddress.Loopback, 0);
    listener.Start();
    int testPort = ((IPEndPoint)listener.LocalEndpoint).Port;

    PortState openResult = await CheckPortAsync("127.0.0.1", testPort, timeoutMs: 3000);

    if (openResult == PortState.Open)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine();
        Console.WriteLine("Selbsttest erfolgreich: Portprüfung funktioniert.");
        Console.ResetColor();
        test1 = true;
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine();
        Console.WriteLine("Selbsttest fehlgeschlagen: Ein offener Port wurde nicht erkannt.");
        Console.ResetColor();
    }

    listener.Stop();

    await Task.Delay(1000);

    PortState closedResult = await CheckPortAsync("127.0.0.1", testPort, timeoutMs: 3000);

    if (closedResult == PortState.Closed)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine();
        Console.WriteLine("Selbsttest erfolgreich: Portprüfung erkennt geschlossene Ports.");
        Console.ResetColor();
        test2 = true;
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine();
        Console.WriteLine("Selbsttest fehlgeschlagen: Portprüfung erkennt geschlossene Ports nicht.");
        Console.ResetColor();
    }

    await Task.Delay(1000);

    if (test1 && test2)
    {
        Console.ForegroundColor = ConsoleColor.Blue;
        Console.WriteLine();
        Console.WriteLine("Selbsttest erfolgreich: mini Nmap kann Ports prüfen.");
        Console.WriteLine("mini Nmap ist bereit für den Einsatz:");
        Console.WriteLine();
        Console.ResetColor();
        await Task.Delay(1000);
        return true;
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine();
        Console.WriteLine("Selbsttest fehlgeschlagen: mini Nmap kann keine Ports prüfen.");
        Console.WriteLine("Bitte überprüfe deine Firewall und Netzwerkverbindung.");
        Console.ResetColor();
        return false;
    }
}


// kurze Version, wenn nur der Zustand interessiert (z.B. beim Selbsttest)
static async Task<PortState> CheckPortAsync(string host, int port, int timeoutMs)
{
    var (state, _) = await CheckPortDetailedAsync(host, port, timeoutMs);
    return state;
}

// Verbindet sich mit dem Port und schaut was passiert, plus Grund warum
static async Task<(PortState State, string Reason)> CheckPortDetailedAsync(string host, int port, int timeoutMs)
{
    using var client = new TcpClient();
    using var cts = new CancellationTokenSource(timeoutMs); // für den Timeout

    try
    {
        await client.ConnectAsync(host, port, cts.Token); // klappt = offen
        return (PortState.Open, "");
    }
    catch (OperationCanceledException)
    {
        // keine Antwort = meistens verwirft eine Firewall die Pakete einfach
        return (PortState.Filtered, $"keine Antwort nach {timeoutMs} ms (Timeout)");
    }
    catch (SocketException ex) when (ex.SocketErrorCode == SocketError.ConnectionRefused)
    {
        // Verbindung abgelehnt = Port geschlossen
        return (PortState.Closed, "");
    }
    catch (SocketException ex) when (ex.SocketErrorCode == SocketError.HostNotFound)
    {
        // Host gibts nicht, z.B. vertippt
        return (PortState.HostNotFound, "");
    }
    catch (SocketException ex)
    {
        // alles andere = gefiltert, aber den genauen Fehler merken wir uns
        return (PortState.Filtered, $"{ex.SocketErrorCode}: {ex.Message}");
    }
}

// Hostname --> IP, null wenns den Host nicht gibt
static async Task<string?> ResolveHostAsync(string host)
{
    try
    {
        IPAddress[] addresses = await Dns.GetHostAddressesAsync(host);

        // IPv4 lieber, z.B. "localhost" gibt sonst oft ::1 zurück
        IPAddress? ip = addresses.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork)
                        ?? addresses.FirstOrDefault();

        return ip?.ToString();
    }
    catch (Exception ex) when (ex is SocketException || ex is ArgumentException)
    {
        return null; // vertippt oder gibts nicht
    }
}

// schickt einen Ping (ICMP Echo) und schaut ob was zurückkommt
static async Task<(bool Online, long Ms, string Reason)> PingHostAsync(IPAddress ip, int timeoutMs)
{
    using var ping = new Ping();

    try
    {
        PingReply reply = await ping.SendPingAsync(ip, timeoutMs);

        if (reply.Status == IPStatus.Success)
            return (true, reply.RoundtripTime, "");

        // z.B. TimedOut oder DestinationHostUnreachable
        return (false, 0, reply.Status.ToString());
    }
    catch (PingException ex)
    {
        // z.B. kein Netzwerk, dann knallts statt einen Status zu geben
        return (false, 0, ex.InnerException?.Message ?? ex.Message);
    }
}

// Ping-Ergebnis farbig ausgeben
static void PrintPingResult(IPAddress ip, bool online, long ms, string reason)
{
    if (online)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"{ip} ist ONLINE ({ms} ms)");
    }
    else
    {
        // offline heisst nicht sicher aus, Windows blockt Pings z.B. standardmässig
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"{ip} antwortet nicht -> {reason}");
    }
    Console.ResetColor();
}

// macht aus "192.168.1.5" oder "192.168.1.1-254" eine Liste mit IPs
static bool TryParseIpRange(string input, out List<IPAddress> addresses)
{
    addresses = new List<IPAddress>();

    // vorne die Start-IP, hinten (falls da) das Ende vom letzten Block
    string[] parts = input.Split('-');
    if (parts.Length > 2) return false;

    string startText = parts[0].Trim();

    // IPAddress.TryParse nimmt auch "5" als 0.0.0.5, deshalb 4 Blöcke verlangen
    if (startText.Split('.').Length != 4) return false;
    if (!IPAddress.TryParse(startText, out IPAddress? start)) return false;
    if (start.AddressFamily != AddressFamily.InterNetwork) return false; // nur IPv4

    byte[] bytes = start.GetAddressBytes(); // z.B. [192, 168, 1, 1]
    int first = bytes[3];
    int last = first; // ohne "-" nur eine Adresse

    if (parts.Length == 2)
    {
        if (!int.TryParse(parts[1].Trim(), out last)) return false;
        if (last < first || last > 255) return false;
    }

    // nur der letzte Block ändert sich, die ersten drei bleiben gleich
    for (int i = first; i <= last; i++)
    {
        addresses.Add(new IPAddress(new byte[] { bytes[0], bytes[1], bytes[2], (byte)i }));
    }

    return true;
}

// scannt alle Ports gleichzeitig, aber nie mehr als maxParallel auf einmal
static async Task<List<(int Port, PortState State, string Reason)>> ScanPortsAsync(string host, List<int> ports, int maxParallel, int timeoutMs)
{
    // wie ein Türsteher: nur maxParallel Scans dürfen gleichzeitig rein
    using var gate = new SemaphoreSlim(maxParallel);
    int done = 0;
    object consoleLock = new();

    async Task<(int Port, PortState State, string Reason)> ScanOneAsync(int port)
    {
        await gate.WaitAsync(); // warten bis ein Platz frei ist
        try
        {
            var (state, reason) = await CheckPortDetailedAsync(host, port, timeoutMs);

            // mehrere Tasks zählen gleichzeitig hoch, Interlocked macht das sicher
            Interlocked.Increment(ref done);

            // sonst schreiben zwei gleichzeitig in die Konsole und es gibt Salat.
            // Zähler erst hier drin lesen, sonst kann ein langsamer Task mit
            // einem alten Wert die Anzeige wieder zurücksetzen (z.B. 340/347)
            lock (consoleLock)
            {
                Console.Write($"\rGescannt: {Volatile.Read(ref done)}/{ports.Count}");
            }

            return (port, state, reason);
        }
        finally
        {
            gate.Release(); // Platz wieder freigeben, auch wenns knallt
        }
    }

    // startet alle Tasks, der Semaphore bremst sie dann
    var tasks = ports.Select(ScanOneAsync).ToList();

    // warten bis alle fertig sind, die Reihenfolge bleibt wie in ports (also sortiert)
    var results = await Task.WhenAll(tasks);

    Console.WriteLine(); // nach der Fortschrittszeile
    return results.ToList();
}

// macht aus "10, 244, 20-25" eine Liste mit allen Ports
static bool TryParsePorts(string input, out List<int> ports)
{
    ports = new List<int>();

    // jedes Stück zwischen den Kommas ist ein Port oder ein Bereich
    foreach (string piece in input.Split(','))
    {
        string part = piece.Trim(); // Leerzeichen nach dem Komma weg

        if (part == "") continue; // z.B. "80," am Schluss einfach ignorieren

        // fürs einzelne Stück gibts ja schon TryParseRange
        if (!TryParseRange(part, out int start, out int end)) return false;

        for (int port = start; port <= end; port++)
        {
            ports.Add(port);
        }
    }

    // doppelte raus und sortieren, z.B. bei "80, 79-81"
    ports = ports.Distinct().Order().ToList();

    return ports.Count > 0; // nur Kommas eingegeben = ungültig
}

// macht aus "80" oder "20-25" einen Start und ein Ende
static bool TryParseRange(string input, out int start, out int end)
{
    // out-Variablen müssen immer einen Wert haben, auch wenns schiefgeht
    start = 0;
    end = 0;

    string[] parts = input.Split('-');

    if (parts.Length == 1)
    {
        if (!int.TryParse(parts[0], out start)) return false;
        end = start; // nur ein Port, also start = end
    }
    else if (parts.Length == 2)
    {
        if (!int.TryParse(parts[0], out start) || !int.TryParse(parts[1], out end)) return false;
    }
    else
    {
        return false; // sowas wie "1-2-3"
    }

    // gültiger Bereich und nicht verkehrt herum
    return start >= 1 && end <= 65535 && start <= end;
}

// Ergebnis farbig ausgeben, bei gefiltert mit Grund
static void PrintResult(int port, PortState state, string reason = "")
{
    Console.ForegroundColor = state switch
    {
        PortState.Open => ConsoleColor.Green,
        PortState.Closed => ConsoleColor.Red,
        _ => ConsoleColor.Yellow
    };

    string text = $"Port {port} ist {Describe(state)}";
    if (reason != "") text += $" -> {reason}";

    Console.WriteLine(text);
    Console.ResetColor();
}

// Übersicht nach dem Scan: wie viele offen/zu/gefiltert und welche offen/gefiltert sind
static void PrintSummary(List<(int Port, PortState State, string Reason)> results)
{
    // Host nicht gefunden = es gibt nix zusammenzufassen
    if (results.Any(r => r.State == PortState.HostNotFound)) return;

    int open = results.Count(r => r.State == PortState.Open);
    int closed = results.Count(r => r.State == PortState.Closed);
    int filtered = results.Count(r => r.State == PortState.Filtered);

    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Blue;
    Console.WriteLine($"Fertig: {open} offen, {closed} geschlossen, {filtered} gefiltert");
    Console.ResetColor();

    // die offenen nochmal extra, sonst muss man sie bei vielen Ports suchen
    if (open > 0)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("Offene Ports:");
        foreach (var r in results.Where(r => r.State == PortState.Open))
        {
            Console.WriteLine($"  {r.Port}");
        }
        Console.ResetColor();
    }

    // bei gefilterten will man wissen warum, Timeout und Fehler sind was anderes
    if (filtered > 0)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("Gefilterte Ports:");
        foreach (var r in results.Where(r => r.State == PortState.Filtered))
        {
            Console.WriteLine($"  {r.Port} -> {r.Reason}");
        }
        Console.ResetColor();
    }
}

static string Describe(PortState state) => state switch
{
    PortState.Open => "OFFEN",
    PortState.Closed => "GESCHLOSSEN",
    PortState.Filtered => "GEFILTERT", // Grund kommt separat dazu
    PortState.HostNotFound => "nicht prüfbar: Host nicht gefunden",
    _ => "unbekannt"
};

// true = weiter
static bool WantToContinuePortScan()
{
    while (true)
    {
        Console.WriteLine();
        Console.Write("Möchtest du einen weiteren Port prüfen? (j/n): ");
        string answer = (Console.ReadLine() ?? "").Trim().ToLower();

        if (answer == "j" || answer == "ja") return true;
        if (answer == "n" || answer == "nein") return false;

        Console.WriteLine("Ungültige Eingabe.");
    }
}

// enum für die möglichen Zustände eines Ports
enum PortState
{
    Open,
    Closed,
    Filtered,
    HostNotFound
}
