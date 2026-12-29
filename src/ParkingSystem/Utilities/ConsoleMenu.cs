using ParkingSystem.Models;
using ParkingSystem.Services;

namespace ParkingSystem.Utilities;

public static class ConsoleMenu
{
    private sealed record MenuItem(string Label, string Description);

    private const int BoxWidth = 74;

    public static void Run()
    {
        var config = new SimulationConfig();
        int selectedIndex = 0;

        while (true)
        {
            var items = new[]
            {
                new MenuItem(
                    "Avvia simulazione",
                    $"Esegue subito la simulazione in modalità [{config.Mode}]. " +
                    (config.Mode == SimulationMode.Compare
                        ? "Lancia prima SAFE e poi UNSAFE con lo stesso seed per confrontarli fianco a fianco."
                        : "Al termine mostra il report con serviti, timeout, picco di occupazione e violazioni.")),
                new MenuItem(
                    $"Cambia modalità (attuale: {config.Mode})",
                    "Scorre tra SAFE (protetta da SemaphoreSlim + Interlocked), UNSAFE (senza protezioni, per far vedere le race condition) e COMPARE (confronto diretto)."),
                new MenuItem(
                    "Configura parametri",
                    "Modifica posti (N), ingressi/uscite, veicoli, tempi e seed. Usa il preset STRESS per far emergere l'overbooking in UNSAFE."),
                new MenuItem(
                    $"Log dettagliato / Verbose (attuale: {(config.VerboseLogging ? "ON" : "OFF")})",
                    "'Verbose' significa dettagliato: se ON stampa in diretta ogni auto che entra, esce o scade. Se OFF mostra solo il report finale."),
                new MenuItem(
                    "Guida rapida (Concetti chiave)",
                    "Riepilogo da tenere pronto per l'orale: produttori/consumatori, SemaphoreSlim, Interlocked/CAS loop, race condition e aging."),
                new MenuItem(
                    "Esci",
                    "Chiude l'applicazione Console.")
            };

            int choice = ShowInteractiveMenu(
                "PARKINGSYSTEM (.NET 10) — SIMULATORE CONCORRENTE",
                () => PrintConfigBanner(config),
                items,
                ref selectedIndex,
                showIntro: true);

            switch (choice)
            {
                case 0:
                    RunSimulation(config);
                    break;
                case 1:
                    config = config with
                    {
                        Mode = config.Mode switch
                        {
                            SimulationMode.Safe => SimulationMode.Unsafe,
                            SimulationMode.Unsafe => SimulationMode.Compare,
                            _ => SimulationMode.Safe
                        }
                    };
                    break;
                case 2:
                    config = ConfigureParameters(config);
                    break;
                case 3:
                    config = config with { VerboseLogging = !config.VerboseLogging };
                    break;
                case 4:
                    ShowQuickGuide();
                    break;
                case 5:
                case -1: // Esc
                    Console.Clear();
                    PrintCentered("Chiusura di ParkingSystem. In bocca al lupo per l'esame!", ConsoleColor.Cyan);
                    return;
            }
        }
    }

    private static void RunSimulation(SimulationConfig config)
    {
        Console.Clear();

        if (config.Mode == SimulationMode.Compare)
        {
            PrintCentered("Avvio confronto SAFE vs UNSAFE in corso (stesso seed)...", ConsoleColor.Cyan);
            Console.WriteLine();

            var safeReport = SimulationRunner.RunAsync(config, SimulationMode.Safe).GetAwaiter().GetResult();
            var unsafeReport = SimulationRunner.RunAsync(config, SimulationMode.Unsafe).GetAwaiter().GetResult();
            ReportPrinter.PrintComparison(safeReport, unsafeReport);
        }
        else
        {
            PrintCentered($"Avvio simulazione ({config.Mode}) in corso...", ConsoleColor.Cyan);
            Console.WriteLine();

            var report = SimulationRunner.RunAsync(config, config.Mode).GetAwaiter().GetResult();
            ReportPrinter.Print(report);
        }

        Pause();
    }

    private static SimulationConfig ConfigureParameters(SimulationConfig config)
    {
        int selected = 0;

        while (true)
        {
            var items = new[]
            {
                new MenuItem(
                    $"Posti totali (N)  : {config.Capacity}",
                    "Capacità massima del parcheggio. In SAFE non viene mai superata grazie a SemaphoreSlim(N, N)."),
                new MenuItem(
                    $"Ingressi (M)      : {config.Entrances}",
                    "Numero di Task consumer che prelevano auto dalla coda e provano a farle entrare in parallelo."),
                new MenuItem(
                    $"Uscite (K)        : {config.Exits}",
                    "Numero di Task che liberano i posti occupati e rilasciano il permesso nel semaforo."),
                new MenuItem(
                    $"Veicoli totali    : {config.TotalVehicles}",
                    "Numero complessivo di auto generate dal produttore durante la simulazione."),
                new MenuItem(
                    $"Arrivo medio (ms) : {config.MeanArrivalMs}",
                    "Intervallo medio tra un arrivo e l'altro. Più è basso, più la contesa aumenta."),
                new MenuItem(
                    $"Pazienza max (ms) : {config.MaxPatienceMs}",
                    "Timeout massimo di attesa in coda prima che un veicolo abbandoni il parcheggio."),
                new MenuItem(
                    $"Seed casuale      : {(config.Seed.HasValue ? config.Seed.Value.ToString() : "casuale")}",
                    "Fissa la sequenza casuale così SAFE e UNSAFE ricevono esattamente le stesse auto."),
                new MenuItem(
                    "Applica preset STRESS (N=5, M=10, 100 auto)",
                    "Aumenta la contesa per rendere evidenti race condition e overbooking in UNSAFE."),
                new MenuItem(
                    "Ripristina valori default",
                    "Riporta tutti i parametri alla configurazione iniziale bilanciata."),
                new MenuItem(
                    "Torna al menu principale",
                    "Salva le modifiche e torna alla schermata principale.")
            };

            int choice = ShowInteractiveMenu(
                "CONFIGURAZIONE PARAMETRI SIMULAZIONE",
                () => PrintConfigBanner(config),
                items,
                ref selected,
                showIntro: false);

            switch (choice)
            {
                case 0:
                    config = config with { Capacity = ReadPositiveInt("Nuova capacità (N)", config.Capacity) };
                    break;
                case 1:
                    config = config with { Entrances = ReadPositiveInt("Nuovi ingressi (M)", config.Entrances) };
                    break;
                case 2:
                    config = config with { Exits = ReadPositiveInt("Nuove uscite (K)", config.Exits) };
                    break;
                case 3:
                    config = config with { TotalVehicles = ReadPositiveInt("Nuovo totale veicoli", config.TotalVehicles) };
                    break;
                case 4:
                    config = config with { MeanArrivalMs = ReadNonNegativeInt("Nuovo arrivo medio (ms)", config.MeanArrivalMs) };
                    break;
                case 5:
                    config = config with { MaxPatienceMs = ReadPositiveInt("Nuova pazienza max (ms)", config.MaxPatienceMs) };
                    break;
                case 6:
                    config = config with { Seed = ReadOptionalInt("Nuovo seed (Invio per mantenere)", config.Seed) };
                    break;
                case 7:
                    config = config with { Capacity = 5, Entrances = 10, Exits = 2, TotalVehicles = 100, MeanArrivalMs = 40 };
                    break;
                case 8:
                    config = new SimulationConfig();
                    break;
                case 9:
                case -1:
                    return config;
            }
        }
    }

    private static void ShowQuickGuide()
    {
        Console.Clear();
        Console.WriteLine();
        PrintHeader("GUIDA RAPIDA — CONCETTI DI CONCORRENZA");
        Console.WriteLine();

        WriteGuideSection("1. Flusso Produttore -> Consumatori", ConsoleColor.Yellow,
            "Generatore -> PriorityIntake -> M ingressi -> sosta -> K uscite");

        WriteGuideSection("2. SafeParkingLot (Corretto)", ConsoleColor.Green,
            "SemaphoreSlim(N,N) limita i posti; WaitAsync gestisce il timeout;",
            "Interlocked e CAS loop (CompareExchange) evitano errori sui contatori.");

        WriteGuideSection("3. UnsafeParkingLot (Race condition voluta)", ConsoleColor.Red,
            "Check-then-act: if (_occupied < Capacity) + Task.Yield() + _occupied++.",
            "Due task possono passare insieme e causare overbooking (> N).");

        WriteGuideSection("4. PriorityIntake (Anti-Starvation / Aging)", ConsoleColor.Cyan,
            "PriorityQueue con lock + bonus temporale (10s Disabled, 5s Subscriber).",
            "Uno Standard in attesa da >10s supera un nuovo Disabled.");

        Pause();
    }

    private static void WriteGuideSection(string title, ConsoleColor titleColor, params string[] lines)
    {
        PrintCentered(title, titleColor);

        foreach (var line in lines)
            PrintCentered(line, ConsoleColor.Gray);

        Console.WriteLine();
    }

    private static void PrintConfigBanner(SimulationConfig config)
    {
        PrintCentered(
            $"Modalità: {config.Mode} | Posti: {config.Capacity} | Ingressi/Uscite: {config.Entrances}/{config.Exits} | Auto: {config.TotalVehicles}",
            ConsoleColor.Gray);
        PrintCentered(
            $"Arrivo: ~{config.MeanArrivalMs}ms | Pazienza: {config.MaxPatienceMs}ms | Seed: {(config.Seed.HasValue ? config.Seed.Value.ToString() : "rand")} | Verbose: {(config.VerboseLogging ? "ON" : "OFF")}",
            ConsoleColor.DarkGray);
    }

    private static int ShowInteractiveMenu(
        string title,
        Action drawBanner,
        MenuItem[] items,
        ref int selectedIndex,
        bool showIntro)
    {
        bool prevCursorVisible = true;

        if (OperatingSystem.IsWindows())
        {
            try
            {
                prevCursorVisible = Console.CursorVisible;
                Console.CursorVisible = false;
            }
            catch { }
        }

        try
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine();
                PrintHeader(title);

                if (showIntro)
                {
                    PrintCentered("Simula un parcheggio con N posti, più ingressi/uscite paralleli", ConsoleColor.DarkGray);
                    PrintCentered("e coda a priorità (Disabili, Abbonati, Standard) con anti-starvation.", ConsoleColor.DarkGray);
                }

                Console.WriteLine();
                drawBanner();
                PrintCentered(new string('─', BoxWidth - 2), ConsoleColor.DarkGray);
                Console.WriteLine();

                int menuPad = GetLeftPadding(BoxWidth - 4);

                for (int i = 0; i < items.Length; i++)
                {
                    Console.Write(new string(' ', menuPad));

                    if (i == selectedIndex)
                    {
                        Console.BackgroundColor = ConsoleColor.DarkCyan;
                        Console.ForegroundColor = ConsoleColor.White;
                        Console.Write($" ▶ {items[i].Label,-(BoxWidth - 8)}");
                        Console.ResetColor();
                        Console.WriteLine();
                    }
                    else
                    {
                        Console.WriteLine($"   {items[i].Label}");
                    }
                }

                Console.WriteLine();
                PrintCentered(new string('─', BoxWidth - 2), ConsoleColor.DarkGray);
                PrintCentered("A COSA SERVE QUESTA VOCE:", ConsoleColor.Yellow);
                PrintWrappedCentered(items[selectedIndex].Description, BoxWidth - 6);
                Console.WriteLine();
                PrintCentered("[↑/↓] Muovi   [Invio] Conferma   [Esc] Indietro / Esci", ConsoleColor.DarkGray);

                var key = Console.ReadKey(true).Key;

                switch (key)
                {
                    case ConsoleKey.UpArrow:
                        selectedIndex = (selectedIndex - 1 + items.Length) % items.Length;
                        break;
                    case ConsoleKey.DownArrow:
                        selectedIndex = (selectedIndex + 1) % items.Length;
                        break;
                    case ConsoleKey.Enter:
                        return selectedIndex;
                    case ConsoleKey.Escape:
                        return -1;
                }
            }
        }
        finally
        {
            if (OperatingSystem.IsWindows())
            {
                try { Console.CursorVisible = prevCursorVisible; }
                catch { }
            }
        }
    }

    private static int ReadPositiveInt(string label, int current)
    {
        Console.WriteLine();
        Console.Write($"  {label} (attuale {current}, Invio per lasciare invariato): ");
        string? input = Console.ReadLine();
        return int.TryParse(input, out int value) && value > 0 ? value : current;
    }

    private static int ReadNonNegativeInt(string label, int current)
    {
        Console.WriteLine();
        Console.Write($"  {label} (attuale {current}, Invio per lasciare invariato): ");
        string? input = Console.ReadLine();
        return int.TryParse(input, out int value) && value >= 0 ? value : current;
    }

    private static int? ReadOptionalInt(string label, int? current)
    {
        Console.WriteLine();
        Console.Write($"  {label} (attuale {(current.HasValue ? current.Value.ToString() : "casuale")}): ");
        string? input = Console.ReadLine();
        return int.TryParse(input, out int value) ? value : current;
    }

    private static void PrintHeader(string title)
    {
        PrintCentered("╔" + new string('═', BoxWidth - 2) + "╗", ConsoleColor.Cyan);
        PrintCentered($"║{CenterText(title, BoxWidth - 2)}║", ConsoleColor.Cyan);
        PrintCentered("╚" + new string('═', BoxWidth - 2) + "╝", ConsoleColor.Cyan);
    }

    private static void PrintWrappedCentered(string text, int maxWidth)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string line = "";

        foreach (var word in words)
        {
            if (line.Length > 0 && line.Length + word.Length + 1 > maxWidth)
            {
                PrintCentered(line, ConsoleColor.White);
                line = word;
            }
            else
            {
                line = line.Length == 0 ? word : $"{line} {word}";
            }
        }

        if (line.Length > 0)
            PrintCentered(line, ConsoleColor.White);
    }

    private static void PrintCentered(string text, ConsoleColor color)
    {
        int pad = GetLeftPadding(text.Length);
        Console.ForegroundColor = color;
        Console.WriteLine(new string(' ', pad) + text);
        Console.ResetColor();
    }

    private static string CenterText(string text, int width)
    {
        if (text.Length >= width)
            return text[..width];

        int left = (width - text.Length) / 2;
        return new string(' ', left) + text + new string(' ', width - text.Length - left);
    }

    private static int GetLeftPadding(int contentWidth)
    {
        int winWidth = 80;

        try { winWidth = Console.WindowWidth; }
        catch { }

        return Math.Max(0, (winWidth - contentWidth) / 2);
    }

    private static void Pause()
    {
        Console.WriteLine();
        PrintCentered("Premi INVIO per tornare al menu...", ConsoleColor.DarkGray);
        Console.ReadLine();
    }
}