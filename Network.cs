using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;

static class Network
{
    // Hostname --> IP, null wenns den Host nicht gibt
    public static async Task<string?> ResolveHostAsync(string host)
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
    public static async Task<(bool Online, long Ms, string Reason)> PingHostAsync(IPAddress ip, int timeoutMs)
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

    // IP --> Hostname (Reverse-DNS), "" wenns keinen gibt oder es zu lange dauert
    public static async Task<string> LookupHostnameAsync(IPAddress ip, int timeoutMs)
    {
        try
        {
            // Reverse-DNS kann ewig hängen, deshalb gegen einen Timer laufen lassen
            Task<IPHostEntry> lookup = Dns.GetHostEntryAsync(ip);
            if (await Task.WhenAny(lookup, Task.Delay(timeoutMs)) != lookup) return "";

            string name = (await lookup).HostName;
            return name == ip.ToString() ? "" : name; // manchmal kommt einfach die IP zurück
        }
        catch (SocketException)
        {
            return ""; // kein Eintrag
        }
    }
}