namespace ParkingSystem.Models;

public sealed record SimulationConfig(
    int Capacity = 10,
    int Entrances = 3,
    int Exits = 2,
    int TotalVehicles = 50,
    int MeanArrivalMs = 150,
    int DisabledPercent = 10,
    int SubscriberPercent = 30,
    int StandardPercent = 60,
    int MaxPatienceMs = 2000,
    int MinStayMs = 800,
    int MaxStayMs = 2500,
    int? Seed = 42,
    SimulationMode Mode = SimulationMode.Safe,
    bool VerboseLogging = false
)
{
    public bool IsValid(out string error)
    {
        if (Capacity <= 0) { error = "La capacità deve essere > 0."; return false; }
        if (Entrances <= 0) { error = "Il numero di ingressi deve essere > 0."; return false; }
        if (Exits <= 0) { error = "Il numero di uscite deve essere > 0."; return false; }
        if (TotalVehicles <= 0) { error = "Il numero di veicoli deve essere > 0."; return false; }
        if (MeanArrivalMs < 0) { error = "L'intervallo di arrivo non può essere negativo."; return false; }
        if (DisabledPercent < 0 || SubscriberPercent < 0 || StandardPercent < 0)
        {
            error = "Le percentuali non possono essere negative.";
            return false;
        }
        if (DisabledPercent + SubscriberPercent + StandardPercent != 100)
        {
            error = "La somma delle percentuali deve essere esattamente 100.";
            return false;
        }
        if (MaxPatienceMs <= 0) { error = "La pazienza massima deve essere > 0."; return false; }
        if (MinStayMs <= 0 || MaxStayMs < MinStayMs)
        {
            error = "Intervallo di sosta non valido (Min > 0 e Max >= Min).";
            return false;
        }

        error = string.Empty;
        return true;
    }
}