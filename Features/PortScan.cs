using System.Diagnostics;

static class PortScan
{
    // der ganze Portscan, läuft bis man "n" sagt, dann zurück ins Menü
    public static async Task RunPortScanAsync()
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
            string? ip = await Network.ResolveHostAsync(host);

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

            if (!InputParser.TryParsePorts(portInput, out List<int> ports))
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
            var results = await PortChecker.ScanPortsAsync(ip, ports, maxParallel: 200, timeoutMs: 3000);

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

    static string Describe(PortState state) => state switch
    {
        PortState.Open => "OFFEN",
        PortState.Closed => "GESCHLOSSEN",
        PortState.Filtered => "GEFILTERT", // Grund kommt separat dazu
        PortState.HostNotFound => "nicht prüfbar: Host nicht gefunden",
        _ => "unbekannt"
    };
}