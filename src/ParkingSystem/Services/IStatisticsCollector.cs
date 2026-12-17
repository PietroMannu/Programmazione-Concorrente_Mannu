using ParkingSystem.Models;

namespace ParkingSystem.Services;

public interface IStatisticsCollector
{
    void RecordServed(VehicleCategory category, double waitMs);
    void RecordTimeout(VehicleCategory category);
    void RecordViolation();
    int ServedCount { get; }
    int TimedOutCount { get; }
    int InvariantViolations { get; }
    IReadOnlyDictionary<VehicleCategory, CategoryStats> GetCategoryStats();
}