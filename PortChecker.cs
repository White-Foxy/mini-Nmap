using System.Net.Sockets;
using System.Diagnostics;

static class PortChecker
{
    // kurze Version, wenn nur der Zustand interessiert (z.B. beim Selbsttest)
    public static async Task<PortState> CheckPortAsync(string host, int port, int timeoutMs)
    {
        var (state, _) = await CheckPortDetailedAsync(host, port, timeoutMs);
        return state;
    }

    // Verbindet sich mit dem Port und schaut was passiert, plus Grund warum
    public static async Task<(PortState State, string Reason)> CheckPortDetailedAsync(string host, int port, int timeoutMs)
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

    // scannt alle Ports gleichzeitig, aber nie mehr als maxParallel auf einmal
    public static async Task<List<(int Port, PortState State, string Reason)>> ScanPortsAsync(string host, List<int> ports, int maxParallel, int timeoutMs)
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
                var (state, reason) = await PortChecker.CheckPortDetailedAsync(host, port, timeoutMs);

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

    // Verbindet sich und merkt sich genau, WAS zurückkam (für die Filter-Diagnose)
    public static async Task<ProbeResult> ProbePortAsync(string host, int port, int timeoutMs)
    {
        using var client = new TcpClient();
        using var cts = new CancellationTokenSource(timeoutMs);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await client.ConnectAsync(host, port, cts.Token);
            return new ProbeResult(ResponseKind.Accepted, stopwatch.ElapsedMilliseconds, "");
        }
        catch (OperationCanceledException)
        {
            return new ProbeResult(ResponseKind.Timeout, stopwatch.ElapsedMilliseconds, "");
        }
        catch (SocketException ex)
        {
            ResponseKind kind = ex.SocketErrorCode switch
            {
                // TCP RST: das Ziel (oder eine Firewall, die RST schickt) lehnt ab
                SocketError.ConnectionRefused => ResponseKind.Reset,
                // ICMP "unreachable", z.B. "administratively prohibited" von einem Router/einer Firewall
                SocketError.HostUnreachable or SocketError.NetworkUnreachable => ResponseKind.IcmpUnreachable,
                // der eigene Rechner lässt die Verbindung gar nicht raus (lokale Firewall/Richtlinie)
                SocketError.AccessDenied => ResponseKind.LocalBlocked,
                // das Betriebssystem hat selbst aufgegeben = auch keine Antwort
                SocketError.TimedOut => ResponseKind.Timeout,
                _ => ResponseKind.Other
            };
            return new ProbeResult(kind, stopwatch.ElapsedMilliseconds, $"{ex.SocketErrorCode}");
        }
    }
}