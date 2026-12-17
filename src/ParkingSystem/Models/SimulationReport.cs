namespace ParkingSystem.Models;

public sealed record CategoryStats(
    int Served,
    int TimedOut,
    double AverageWaitMs
);

public sealed record SimulationReport(
    SimulationMode Mode,
    int Capacity,
    int TotalGenerated,
    int Served,
    int TimedOut,
    int PeakOccupied,
    int InvariantViolations,
    TimeSpan TotalDuration,
    IReadOnlyDictionary<VehicleCategory, CategoryStats> ByCategory
)
{
    public double ThroughputPerSecond =>
        TotalDuration.TotalSeconds > 0
            ? Served / TotalDuration.TotalSeconds
            : 0;
}