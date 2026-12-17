using ParkingSystem.Models;

namespace ParkingSystem.Utilities;

public static class ConsoleMenu
{
    public static void Run()
    {
        var config = new SimulationConfig();

        while (true)
        {
            Console.Clear();
            Console.WriteLine("=== ParkingSystem (.NET 10) ===");
            Console.WriteLine($"Modalità attuale : {config.Mode}");
            Console.WriteLine($"Posti (N)        : {config.Capacity}");
            Console.WriteLine($"Ingressi / Uscite: {config.Entrances} / {config.Exits}");
            Console.WriteLine($"Veicoli totali   : {config.TotalVehicles}");
            Console.WriteLine($"Arrivo medio (ms): {config.MeanArrivalMs}");
            Console.WriteLine($"Categorie (%)    : Dis={config.DisabledPercent}, Abb={config.SubscriberPercent}, Std={config.StandardPercent}");
            Console.WriteLine($"Pazienza max (ms): {config.MaxPatienceMs}");
            Console.WriteLine($"Sosta (ms)       : {config.MinStayMs} - {config.MaxStayMs}");
            Console.WriteLine($"Seed             : {(config.Seed.HasValue ? config.Seed.Value.ToString() : "casuale")}");
            Console.WriteLine($"Log verbose      : {(config.VerboseLogging ? "ON" : "OFF")}");
            Console.WriteLine("--------------------------------");
            Console.WriteLine("1. Avvia simulazione");
            Console.WriteLine("2. Cambia modalità (Safe / Unsafe / Compare)");
            Console.WriteLine("3. Configura parametri principali");
            Console.WriteLine("4. Attiva/Disattiva log verbose");
            Console.WriteLine("0. Esci");
            Console.Write("\nScelta: ");

            var choice = Console.ReadLine()?.Trim();

            switch (choice)
            {
                case "1":
                    if (config.Mode == SimulationMode.Compare)
                    {
                        Console.WriteLine("\nAvvio confronto Safe vs Unsafe (stesso seed)...");
                        var safeReport = Services.SimulationRunner.RunAsync(config, SimulationMode.Safe).GetAwaiter().GetResult();
                        var unsafeReport = Services.SimulationRunner.RunAsync(config, SimulationMode.Unsafe).GetAwaiter().GetResult();
                        ReportPrinter.PrintComparison(safeReport, unsafeReport);
                    }
                    else
                    {
                        Console.WriteLine($"\nAvvio simulazione ({config.Mode})...");
                        var report = Services.SimulationRunner.RunAsync(config, config.Mode).GetAwaiter().GetResult();
                        ReportPrinter.Print(report);
                    }
                    Pause();
                    break;
                    
                case "2":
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

                case "3":
                    config = ConfigureParameters(config);
                    break;

                case "4":
                    config = config with { VerboseLogging = !config.VerboseLogging };
                    break;

                case "0":
                    Console.WriteLine("Uscita...");
                    return;

                default:
                    Console.WriteLine("Scelta non valida.");
                    Pause();
                    break;
            }
        }
    }

    private static SimulationConfig ConfigureParameters(SimulationConfig current)
    {
        Console.WriteLine("\n--- Configurazione (invio per mantenere il valore attuale) ---");
        var capacity = ReadInt("Posti totali (N)", current.Capacity);
        var entrances = ReadInt("Numero ingressi", current.Entrances);
        var exits = ReadInt("Numero uscite", current.Exits);
        var totalVehicles = ReadInt("Veicoli totali", current.TotalVehicles);
        var maxPatience = ReadInt("Pazienza massima (ms)", current.MaxPatienceMs);

        var updated = current with
        {
            Capacity = capacity,
            Entrances = entrances,
            Exits = exits,
            TotalVehicles = totalVehicles,
            MaxPatienceMs = maxPatience
        };

        if (!updated.IsValid(out var error))
        {
            Console.WriteLine($"\nConfigurazione non valida: {error}");
            Pause();
            return current;
        }

        return updated;
    }

    private static int ReadInt(string label, int fallback)
    {
        Console.Write($"{label} [{fallback}]: ");
        var input = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(input)) return fallback;
        return int.TryParse(input, out var value) ? value : fallback;
    }

    private static void Pause()
    {
        Console.WriteLine("\nPremi INVIO per continuare...");
        Console.ReadLine();
    }
}