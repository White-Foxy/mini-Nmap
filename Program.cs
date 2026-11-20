using System.Net.Sockets;
using System.Net;


bool nmapRunning = true;
bool scanTestsSucceeded = false;

Console.ForegroundColor = ConsoleColor.Magenta;

Console.Clear();
Console.WriteLine("Willkommen bei mini Nmap!");
Console.WriteLine("Hier kannst du Ports scannen und sie beobachten.");

Console.ResetColor();

// erst schauen obs Scannen überhaupt klappt, sonst gar nicht anfangen
if (!await ProgrammTestAsync())
{
    scanTestsSucceeded = false;
}
else
{
    scanTestsSucceeded = true;
}


if (scanTestsSucceeded)
{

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
        Console.WriteLine($"Prüfe {host}: {ports.Count} Port(s) ...");
        Console.ResetColor();

        // hier kommt jedes Ergebnis rein, damit wir am Schluss eine Übersicht machen können
        var results = new List<(int Port, PortState State)>();

        // jeden Port aus der Liste durchgehen
        foreach (int port in ports)
        {
            // Windows braucht ~2s bis "abgelehnt" kommt, darunter wird alles als gefiltert erkannt
            PortState state = await CheckPortAsync(host, port, timeoutMs: 3000);
            PrintResult(port, state);
            results.Add((port, state)); // innere Klammern = ein Tupel

            // Host gibts nicht, dann bringts nix weiterzumachen
            if (state == PortState.HostNotFound) break;
        }

        PrintSummary(results);

        nmapRunning = WantToContinue();

    } while (nmapRunning);

}

Console.ForegroundColor = ConsoleColor.DarkRed;
Console.Clear();
Console.WriteLine();
Console.WriteLine("mini Nmap wird beendet...");
Console.WriteLine();
Console.ResetColor();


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


// Verbindet sich mit dem Port und schaut was passiert:
static async Task<PortState> CheckPortAsync(string host, int port, int timeoutMs)
{
    using var client = new TcpClient();
    using var cts = new CancellationTokenSource(timeoutMs); // für den Timeout

    try
    {
        await client.ConnectAsync(host, port, cts.Token); // klappt = offen
        return PortState.Open;
    }
    catch (OperationCanceledException)
    {
        // Timeout
        return PortState.Filtered;
    }
    catch (SocketException ex) when (ex.SocketErrorCode == SocketError.ConnectionRefused)
    {
        // Verbindung abgelehnt = Port geschlossen
        return PortState.Closed;
    }
    catch (SocketException ex) when (ex.SocketErrorCode == SocketError.HostNotFound)
    {
        // Host gibts nicht, z.B. vertippt
        return PortState.HostNotFound;
    }
    catch (SocketException)
    {
        return PortState.Filtered; // alles andere = gefiltert (meistens Firewall)
    }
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

// Ergebnis farbig ausgeben
static void PrintResult(int port, PortState state)
{
    Console.ForegroundColor = state switch
    {
        PortState.Open => ConsoleColor.Green,
        PortState.Closed => ConsoleColor.Red,
        _ => ConsoleColor.Yellow
    };
    Console.WriteLine($"Port {port} ist {Describe(state)}");
    Console.ResetColor();
}

// Übersicht nach dem Scan: wie viele offen/zu/gefiltert und welche offen sind
static void PrintSummary(List<(int Port, PortState State)> results)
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
}

static string Describe(PortState state) => state switch
{
    PortState.Open => "OFFEN",
    PortState.Closed => "GESCHLOSSEN",
    PortState.Filtered => "GEFILTERT (keine Antwort / Timeout) ÜBERPRÜFE FIREWALL!",
    PortState.HostNotFound => "nicht prüfbar: Host nicht gefunden",
    _ => "unbekannt"
};

// true = weiter
static bool WantToContinue()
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
