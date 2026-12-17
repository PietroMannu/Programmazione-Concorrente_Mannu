using ParkingSystem.Models;

namespace ParkingSystem.Utilities;

public static class ReportPrinter
{
    public static void Print(SimulationReport report)
    {
        Console.WriteLine("\n=== REPORT SIMULAZIONE ===");
        Console.WriteLine($"Modalità            : {report.Mode}");
        Console.WriteLine($"Capacità (N)        : {report.Capacity}");
        Console.WriteLine($"Veicoli generati    : {report.TotalGenerated}");
        Console.WriteLine($"Serviti             : {report.Served}");
        Console.WriteLine($"Persi per timeout   : {report.TimedOut}");
        Console.WriteLine($"Picco occupazione   : {report.PeakOccupied} / {report.Capacity}");
        Console.WriteLine($"Violazioni invarianti: {report.InvariantViolations}");
        Console.WriteLine($"Durata totale       : {report.TotalDuration.TotalSeconds:F2} s");
        Console.WriteLine($"Throughput          : {report.ThroughputPerSecond:F2} auto/s");

        Console.WriteLine("\n--- Dettaglio per categoria ---");
        foreach (var (cat, stat) in report.ByCategory)
        {
            Console.WriteLine($"{cat,-12} | Serviti: {stat.Served,3} | Persi: {stat.TimedOut,3} | Attesa media: {stat.AverageWaitMs,7:F1} ms");
        }
        Console.WriteLine("================================");
    }
}