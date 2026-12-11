using Spectre.Console;


bool nmapRunning = true;

Console.ForegroundColor = ConsoleColor.Magenta;

Console.Clear();
Console.WriteLine("Willkommen bei mini Nmap!");
Console.WriteLine("Hier kannst du Ports scannen und sie beobachten.");

Console.ResetColor();

// erst schauen obs Scannen überhaupt klappt, sonst gar nicht anfangen
if (!await SelfTest.ProgrammTestAsync()) return;

do
{
    // Auswahl mit den Pfeiltasten, Enter bestätigt
    string choice = AnsiConsole.Prompt(
        new SelectionPrompt<string>()
            .Title("Wie kann mini Nmap dir helfen?")
            .AddChoices("Portscan", "Ping-Sweep", "Filter-Diagnose", "Beenden"));

    switch (choice)
    {
        case "Portscan":
            await PortScan.RunPortScanAsync();
            break;
        case "Ping-Sweep":
            await PingSweep.RunPingSweepAsync();
            break;
        case "Filter-Diagnose":
            await FilterDiagnosis.RunFilterDiagnosisAsync();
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