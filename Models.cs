// was beim Verbindungsversuch zurückkam
enum ResponseKind
{
    Accepted,        // SYN-ACK, Port offen
    Reset,           // RST, Port geschlossen
    IcmpUnreachable, // ICMP Destination Unreachable
    LocalBlocked,    // eigener Rechner blockt
    Timeout,         // gar nichts
    Other
}

record struct ProbeResult(ResponseKind Kind, long Ms, string Detail);

// enum für die möglichen Zustände eines Ports
enum PortState
{
    Open,
    Closed,
    Filtered,
    HostNotFound
}