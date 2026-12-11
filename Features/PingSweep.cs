using System.Net;
using System.Diagnostics;
using Spectre.Console;

static class PingSweep
{
    // Ping-Sweep: Bereich einlesen und pingen
    public static async Task RunPingSweepAsync()
    {
        Console.WriteLine();
        Console.Write("IP oder Bereich (z.B. 192.168.1.5 oder 192.168.1.1-254): ");
        string input = (Console.ReadLine() ?? "").Trim();

        if (!InputParser.TryParseIpRange(input, out List<IPAddress> addresses))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Ungültiger Bereich.");
            Console.ResetColor();
            return; // zurück ins Menü
        }

        // bei einer Adresse gleich pingen, das geht ja schnell
        if (addresses.Count == 1)
        {
            var (online, ms, reason) = await Network.PingHostAsync(addresses[0], timeoutMs: 1000);
            string name = online ? await Network.LookupHostnameAsync(addresses[0], timeoutMs: 2000) : "";
            PrintPingResult(addresses[0], online, ms, reason, name);
            Console.WriteLine();
            return;
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"{addresses.Count} Adressen: {addresses[0]} bis {addresses[^1]}");
        Console.ResetColor();

        var stopwatch = Stopwatch.StartNew();

        // Teil 3: alle Adressen parallel pingen (gleiches Muster wie PortChecker.ScanPortsAsync)
        var results = await PingAllAsync(addresses, maxParallel: 64, timeoutMs: 1000);

        // Teil 4: nur für die, die geantwortet haben, den Hostnamen nachschlagen
        var onlineHosts = results.Where(r => r.Online).ToList();
        string[] names = await Task.WhenAll(onlineHosts.Select(r => Network.LookupHostnameAsync(r.Ip, timeoutMs: 2000)));

        stopwatch.Stop();

        PrintPingSweepSummary(onlineHosts, names, addresses.Count);
        Console.WriteLine($"Dauer: {stopwatch.Elapsed.TotalSeconds:0.0} s");
        Console.WriteLine();
    }

    // pingt alle Adressen gleichzeitig, aber nie mehr als maxParallel auf einmal
    static async Task<List<(IPAddress Ip, bool Online, long Ms, string Reason)>> PingAllAsync(List<IPAddress> addresses, int maxParallel, int timeoutMs)
    {
        using var gate = new SemaphoreSlim(maxParallel);
        int done = 0;
        object consoleLock = new();

        async Task<(IPAddress Ip, bool Online, long Ms, string Reason)> PingOneAsync(IPAddress ip)
        {
            await gate.WaitAsync();
            try
            {
                var (online, ms, reason) = await Network.PingHostAsync(ip, timeoutMs);

                Interlocked.Increment(ref done);
                lock (consoleLock)
                {
                    Console.Write($"\rGepingt: {Volatile.Read(ref done)}/{addresses.Count}");
                }

                return (ip, online, ms, reason);
            }
            finally
            {
                gate.Release();
            }
        }

        // Reihenfolge bleibt wie in addresses, also aufsteigend
        var results = await Task.WhenAll(addresses.Select(PingOneAsync));

        Console.WriteLine();
        return results.ToList();
    }

    // Tabelle mit den Hosts, die online sind
    static void PrintPingSweepSummary(List<(IPAddress Ip, bool Online, long Ms, string Reason)> online, string[] names, int total)
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Blue;
        Console.WriteLine($"Fertig: {online.Count} von {total} Hosts online");
        Console.ResetColor();

        if (online.Count == 0)
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("Keine Antworten. Achtung: viele Geräte (z.B. Windows) blocken Pings.");
            Console.ResetColor();
            return;
        }

        var table = new Table().AddColumn("IP").AddColumn(new TableColumn("Latenz").RightAligned()).AddColumn("Hostname");

        for (int i = 0; i < online.Count; i++)
        {
            // Hostnamen können eckige Klammern enthalten, das wäre sonst Markup
            string name = names[i] == "" ? "[grey]-[/]" : Markup.Escape(names[i]);
            table.AddRow(online[i].Ip.ToString(), $"{online[i].Ms} ms", name);
        }

        AnsiConsole.Write(table);
    }

    // Ping-Ergebnis farbig ausgeben
    static void PrintPingResult(IPAddress ip, bool online, long ms, string reason, string name = "")
    {
        if (online)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(name == "" ? $"{ip} ist ONLINE ({ms} ms)" : $"{ip} ({name}) ist ONLINE ({ms} ms)");
        }
        else
        {
            // offline heisst nicht sicher aus, Windows blockt Pings z.B. standardmässig
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"{ip} antwortet nicht -> {reason}");
        }
        Console.ResetColor();
    }
}