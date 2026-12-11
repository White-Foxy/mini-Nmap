using System.Net;

static class FilterDiagnosis
{
    // Filter-Diagnose: wo wird ein gefilterter Port blockiert?
    public static async Task RunFilterDiagnosisAsync()
    {
        Console.WriteLine();
        Console.Write("IP oder Hostname: ");
        string host = (Console.ReadLine() ?? "").Trim();

        string? ip = host == "" ? null : await Network.ResolveHostAsync(host);
        if (ip == null)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Host \"{host}\" nicht gefunden.");
            Console.ResetColor();
            return;
        }

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"  -> {ip}");
        Console.ResetColor();

        Console.Write("Port: ");
        if (!int.TryParse((Console.ReadLine() ?? "").Trim(), out int port) || port < 1 || port > 65535)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Ungültiger Port.");
            Console.ResetColor();
            return;
        }

        // --- Punkt 1: Antworttyp auswerten ---
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Blue;
        Console.WriteLine($"1) Antworttyp von {ip}:{port}");
        Console.ResetColor();

        var target = await PortChecker.ProbePortAsync(ip, port, timeoutMs: 3000);
        PrintProbe(port, target);

        if (target.Kind == ResponseKind.Accepted || target.Kind == ResponseKind.Reset)
        {
            // es kam eine echte Antwort vom Ziel, da wird nix (still) gefiltert
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("Der Port wird nicht gefiltert, das Ziel hat selbst geantwortet.");
            Console.ResetColor();
            Console.WriteLine();
            return;
        }

        // --- Punkt 2a: andere Ports am selben Host ---
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Blue;
        Console.WriteLine("2) Vergleich: andere Ports am selben Host");
        Console.ResetColor();

        // ein paar übliche Ports, die oft offen oder wenigstens sauber geschlossen sind
        int[] otherPorts = new[] { 22, 53, 80, 443, 445, 3389 }.Where(p => p != port).ToArray();
        var others = await Task.WhenAll(otherPorts.Select(p => PortChecker.ProbePortAsync(ip, p, timeoutMs: 3000)));

        for (int i = 0; i < otherPorts.Length; i++)
        {
            PrintProbe(otherPorts[i], others[i]);
        }

        // hat überhaupt irgendwas am Host geantwortet (offen oder RST)?
        bool hostAnswers = others.Any(o => o.Kind == ResponseKind.Accepted || o.Kind == ResponseKind.Reset);

        // Ping als Zusatzinfo, aber Achtung: viele Hosts blocken Pings
        var (pingOk, pingMs, _) = await Network.PingHostAsync(IPAddress.Parse(ip), timeoutMs: 1000);
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(pingOk ? $"  Ping: Antwort in {pingMs} ms" : "  Ping: keine Antwort");
        Console.ResetColor();

        // --- Punkt 2b: gleicher Port zu einem anderen Ziel ---
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Blue;
        Console.WriteLine("3) Vergleich: gleicher Port zu einem anderen Ziel");
        Console.ResetColor();
        Console.Write($"Vergleichsziel, bei dem Port {port} sicher erreichbar ist (leer = überspringen): ");
        string otherHost = (Console.ReadLine() ?? "").Trim();

        ProbeResult? compare = null;
        if (otherHost != "")
        {
            string? otherIp = await Network.ResolveHostAsync(otherHost);
            if (otherIp == null)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Host \"{otherHost}\" nicht gefunden, Vergleich wird übersprungen.");
                Console.ResetColor();
            }
            else
            {
                compare = await PortChecker.ProbePortAsync(otherIp, port, timeoutMs: 3000);
                Console.Write($"  {otherIp}: ");
                PrintProbe(port, compare.Value);
            }
        }

        // --- Einschätzung aus den Tests ---
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine("Einschätzung:");
        foreach (string line in ExplainDiagnosis(target, hostAnswers, pingOk, compare))
        {
            Console.WriteLine($"  - {line}");
        }
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("  (Bei stillem Verwerfen ist das nie 100 % sicher.)");
        Console.ResetColor();
        Console.WriteLine();
    }

    // eine Zeile pro Test, Farbe je nach Antworttyp
    static void PrintProbe(int port, ProbeResult probe)
    {
        Console.ForegroundColor = probe.Kind switch
        {
            ResponseKind.Accepted => ConsoleColor.Green,
            ResponseKind.Reset => ConsoleColor.Red,
            _ => ConsoleColor.Yellow
        };

        string text = probe.Kind switch
        {
            ResponseKind.Accepted => "OFFEN (Verbindung angenommen)",
            ResponseKind.Reset => "GESCHLOSSEN (RST: das Ziel hat abgelehnt)",
            ResponseKind.IcmpUnreachable => "ICMP unerreichbar (ein Gerät auf dem Weg meldet sich, evtl. \"administratively prohibited\")",
            ResponseKind.LocalBlocked => "LOKAL BLOCKIERT (der eigene Rechner lässt es nicht raus)",
            ResponseKind.Timeout => "TIMEOUT (keine Antwort, Pakete werden still verworfen)",
            _ => "unbekannter Fehler"
        };

        if (probe.Detail != "") text += $" [{probe.Detail}]";
        Console.WriteLine($"  Port {port}: {text}, {probe.Ms} ms");
        Console.ResetColor();
    }

    // aus allen Tests eine Einschätzung machen: liegts am Ziel, am Weg oder bei mir?
    static List<string> ExplainDiagnosis(ProbeResult target, bool hostAnswers, bool pingOk, ProbeResult? compare)
    {
        var lines = new List<string>();

        // Antworttyp sagt oft schon viel
        switch (target.Kind)
        {
            case ResponseKind.LocalBlocked:
                lines.Add("Die Verbindung kommt gar nicht erst raus -> liegt bei DIR (lokale Firewall, Antivirus, Richtlinie).");
                break;
            case ResponseKind.IcmpUnreachable:
                lines.Add("Ein Gerät hat aktiv mit ICMP abgelehnt -> eine Firewall/ein Router hat sich gemeldet (am Weg oder direkt vor dem Ziel).");
                break;
            case ResponseKind.Timeout:
                lines.Add("Keine Antwort -> irgendwo werden die Pakete still verworfen.");
                break;
            default:
                lines.Add("Unklarer Fehler, die Vergleichstests helfen beim Eingrenzen.");
                break;
        }

        // Vergleich mit anderen Ports am selben Host
        if (hostAnswers)
            lines.Add("Andere Ports am Host antworten -> der Host ist erreichbar, nur dieser Port wird gefiltert (wahrscheinlich Firewall beim ZIEL).");
        else if (pingOk)
            lines.Add("Keine TCP-Antworten, aber Ping geht -> der Host lebt, TCP wird aber allgemein gefiltert.");
        else
            lines.Add("Nichts am Host antwortet (auch kein Ping) -> Host aus, ganz abgeschirmt oder schon der Weg dorthin ist blockiert.");

        // Vergleich mit gleichem Port zu einem anderen Ziel
        if (compare is ProbeResult c)
        {
            if (c.Kind == ResponseKind.Accepted || c.Kind == ResponseKind.Reset)
                lines.Add("Der gleiche Port geht zu einem anderen Ziel -> bei DIR ist er nicht gesperrt, das Problem liegt am Weg zum Ziel oder beim Ziel.");
            else
                lines.Add("Der gleiche Port geht auch zu einem anderen Ziel nicht -> wahrscheinlich bei DIR oder in deinem Netz (Router, Provider) blockiert.");
        }
        else
        {
            lines.Add("Ohne Vergleichsziel lässt sich \"bei mir\" nicht sicher ausschliessen.");
        }

        return lines;
    }
}