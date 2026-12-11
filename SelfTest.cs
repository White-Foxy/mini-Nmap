using System.Net;
using System.Net.Sockets;

static class SelfTest
{
    // Selbsttest: kleiner Server auf freiem Port
    public static async Task<bool> ProgrammTestAsync()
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

        PortState openResult = await PortChecker.CheckPortAsync("127.0.0.1", testPort, timeoutMs: 3000);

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

        PortState closedResult = await PortChecker.CheckPortAsync("127.0.0.1", testPort, timeoutMs: 3000);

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
}