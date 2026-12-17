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

    public static void PrintComparison(SimulationReport safe, SimulationReport @unsafe)
    {
        Console.WriteLine("\n=== CONFRONTO SAFE vs UNSAFE ===");
        Console.WriteLine($"{"Metrica",-24} | {"SAFE",12} | {"UNSAFE",12}");
        Console.WriteLine(new string('-', 56));
        Console.WriteLine($"{"Capacità (N)",-24} | {safe.Capacity,12} | {@unsafe.Capacity,12}");
        Console.WriteLine($"{"Serviti",-24} | {safe.Served,12} | {@unsafe.Served,12}");
        Console.WriteLine($"{"Persi per timeout",-24} | {safe.TimedOut,12} | {@unsafe.TimedOut,12}");
        Console.WriteLine($"{"Picco occupazione",-24} | {safe.PeakOccupied,12} | {@unsafe.PeakOccupied,12}");
        Console.WriteLine($"{"Violazioni invarianti",-24} | {safe.InvariantViolations,12} | {@unsafe.InvariantViolations,12}");
        Console.WriteLine($"{"Durata (s)",-24} | {safe.TotalDuration.TotalSeconds,12:F2} | {@unsafe.TotalDuration.TotalSeconds,12:F2}");
        Console.WriteLine($"{"Throughput (auto/s)",-24} | {safe.ThroughputPerSecond,12:F2} | {@unsafe.ThroughputPerSecond,12:F2}");
        Console.WriteLine("================================");
    }
}