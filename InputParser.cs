using System.Net;
using System.Net.Sockets;

static class InputParser
{
    // macht aus "10, 244, 20-25" eine Liste mit allen Ports
    public static bool TryParsePorts(string input, out List<int> ports)
    {
        ports = new List<int>();

        // jedes Stück zwischen den Kommas ist ein Port oder ein Bereich
        foreach (string piece in input.Split(','))
        {
            string part = piece.Trim(); // Leerzeichen nach dem Komma weg

            if (part == "") continue; // z.B. "80," am Schluss einfach ignorieren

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

    // macht aus "192.168.1.5" oder "192.168.1.1-254" eine Liste mit IPs
    public static bool TryParseIpRange(string input, out List<IPAddress> addresses)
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
}