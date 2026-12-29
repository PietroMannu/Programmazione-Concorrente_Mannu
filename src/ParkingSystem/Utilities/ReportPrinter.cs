using ParkingSystem.Models;

namespace ParkingSystem.Utilities;

public static class ReportPrinter
{
    private const int BoxWidth = 74;

    public static void Print(SimulationReport report)
    {
        Console.Clear();
        bool isSafe = report.Mode == SimulationMode.Safe;
        ConsoleColor accent = isSafe ? ConsoleColor.Green : ConsoleColor.Yellow;

        PrintCenteredLine("╔" + new string('═', BoxWidth - 2) + "╗", accent);
        PrintCenteredLine($"║{CenterText($"REPORT SIMULAZIONE — MODALITÀ {report.Mode.ToString().ToUpper()}", BoxWidth - 2)}║", accent);
        PrintCenteredLine("╚" + new string('═', BoxWidth - 2) + "╝", accent);
        Console.WriteLine();

        PrintRow("Capacità massima (N)", $"{report.Capacity} posti", ConsoleColor.White);
        PrintRow("Veicoli generati", $"{report.TotalGenerated} auto", ConsoleColor.White);
        PrintRow("Veicoli serviti (parcheggiati)", $"{report.Served} auto", report.Served == report.TotalGenerated ? ConsoleColor.Green : ConsoleColor.Yellow);
        PrintRow("Persi per timeout (andati via)", $"{report.TimedOut} auto", report.TimedOut == 0 ? ConsoleColor.Green : ConsoleColor.Red);
        PrintRow("Picco occupazione raggiunto", $"{report.PeakOccupied} / {report.Capacity}", report.PeakOccupied <= report.Capacity ? ConsoleColor.Green : ConsoleColor.Red);
        PrintRow("Violazioni invarianti (errori)", $"{report.InvariantViolations}", report.InvariantViolations == 0 ? ConsoleColor.Green : ConsoleColor.Red);
        PrintRow("Durata totale simulazione", $"{report.TotalDuration.TotalSeconds:F2} s", ConsoleColor.Cyan);
        PrintRow("Throughput (auto servite/s)", $"{report.ThroughputPerSecond:F2} auto/s", ConsoleColor.Cyan);

        Console.WriteLine();
        PrintCenteredLine("─── DETTAGLIO PER CATEGORIA (PRIORITÀ) ───", ConsoleColor.DarkCyan);
        foreach (var (category, stats) in report.ByCategory)
        {
            string line = $"  {category,-10} | Serviti: {stats.Served,3} | Persi: {stats.TimedOut,3} | Attesa media: {stats.AverageWaitMs,7:F1} ms  ";
            PrintCenteredLine(line, ConsoleColor.Gray);
        }

        PrintLegend();
    }

    public static void PrintComparison(SimulationReport safe, SimulationReport unsafeReport)
    {
        Console.Clear();
        PrintCenteredLine("╔" + new string('═', BoxWidth - 2) + "╗", ConsoleColor.Cyan);
        PrintCenteredLine($"║{CenterText("CONFRONTO DIRETTO: SAFE vs UNSAFE (stesso seed)", BoxWidth - 2)}║", ConsoleColor.Cyan);
        PrintCenteredLine("╚" + new string('═', BoxWidth - 2) + "╝", ConsoleColor.Cyan);
        Console.WriteLine();

        string header = $"{"Metrica",-30} | {"SAFE",12} | {"UNSAFE",12}";
        PrintCenteredLine(header, ConsoleColor.White);
        PrintCenteredLine(new string('─', 60), ConsoleColor.DarkGray);

        PrintCompareRow("Capacità (N)", $"{safe.Capacity}", $"{unsafeReport.Capacity}", true);
        PrintCompareRow("Serviti (parcheggiati)", $"{safe.Served}", $"{unsafeReport.Served}", safe.Served == unsafeReport.Served);
        PrintCompareRow("Persi per timeout", $"{safe.TimedOut}", $"{unsafeReport.TimedOut}", unsafeReport.TimedOut == 0);
        PrintCompareRow("Picco occupazione", $"{safe.PeakOccupied}", $"{unsafeReport.PeakOccupied}", unsafeReport.PeakOccupied <= unsafeReport.Capacity);
        PrintCompareRow("Violazioni invarianti", $"{safe.InvariantViolations}", $"{unsafeReport.InvariantViolations}", unsafeReport.InvariantViolations == 0);
        PrintCompareRow("Durata totale (s)", $"{safe.TotalDuration.TotalSeconds:F2}", $"{unsafeReport.TotalDuration.TotalSeconds:F2}", true);
        PrintCompareRow("Throughput (auto/s)", $"{safe.ThroughputPerSecond:F2}", $"{unsafeReport.ThroughputPerSecond:F2}", true);

        PrintCenteredLine(new string('═', 60), ConsoleColor.DarkGray);
        Console.WriteLine();

        if (unsafeReport.InvariantViolations > 0 || unsafeReport.TimedOut > safe.TimedOut)
        {
            PrintCenteredLine("RISULTATO: UNSAFE ha mostrato anomalie da race condition!", ConsoleColor.Red);
            PrintCenteredLine("SAFE ha protetto i posti con SemaphoreSlim e Interlocked.", ConsoleColor.Green);
        }
        else
        {
            PrintCenteredLine("SUGGERIMENTO: prova il preset STRESS (N=5, M=10, 100 auto)", ConsoleColor.Yellow);
            PrintCenteredLine("per far esplodere ancora di più la differenza in UNSAFE!", ConsoleColor.Yellow);
        }

        PrintLegend();
    }

    private static void PrintLegend()
    {
        Console.WriteLine();
        PrintCenteredLine("─── COSA SIGNIFICANO QUESTI DATI? ───", ConsoleColor.Yellow);
        PrintCenteredLine("Serviti      : auto che sono riuscite a entrare e parcheggiare.", ConsoleColor.DarkGray);
        PrintCenteredLine("Timeout      : auto stufe di aspettare oltre la pazienza max.", ConsoleColor.DarkGray);
        PrintCenteredLine("Picco        : massimo di auto dentro contemporaneamente (<= N).", ConsoleColor.DarkGray);
        PrintCenteredLine("Violazioni   : quante volte il parcheggio ha sforato N (overbooking).", ConsoleColor.DarkGray);
        PrintCenteredLine("Throughput   : velocità di smaltimento (auto servite al secondo).", ConsoleColor.DarkGray);
    }

    private static void PrintRow(string label, string value, ConsoleColor valueColor)
    {
        string left = $"  {label,-32}: ";
        int pad = GetLeftPadding(left.Length + value.Length + 2);
        Console.Write(new string(' ', pad) + left);
        Console.ForegroundColor = valueColor;
        Console.WriteLine(value);
        Console.ResetColor();
    }

    private static void PrintCompareRow(string label, string safeVal, string unsafeVal, bool unsafeOk)
    {
        int totalLen = 60;
        int pad = GetLeftPadding(totalLen);
        Console.Write(new string(' ', pad));
        Console.Write($"{label,-30} | ");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write($"{safeVal,12}");
        Console.ResetColor();
        Console.Write(" | ");
        Console.ForegroundColor = unsafeOk ? ConsoleColor.Gray : ConsoleColor.Red;
        Console.WriteLine($"{unsafeVal,12}");
        Console.ResetColor();
    }

    private static void PrintCenteredLine(string text, ConsoleColor color)
    {
        int pad = GetLeftPadding(text.Length);
        Console.ForegroundColor = color;
        Console.WriteLine(new string(' ', pad) + text);
        Console.ResetColor();
    }

    private static string CenterText(string text, int width)
    {
        if (text.Length >= width) return text[..width];
        int left = (width - text.Length) / 2;
        return new string(' ', left) + text + new string(' ', width - text.Length - left);
    }

    private static int GetLeftPadding(int contentWidth)
    {
        int winWidth = 80;
        try { winWidth = Console.WindowWidth; } catch { }
        return Math.Max(0, (winWidth - contentWidth) / 2);
    }
}