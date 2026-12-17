using ParkingSystem.Models;

namespace ParkingSystem.Services;

public sealed class UnsafeStatisticsCollector : IStatisticsCollector
{
    private int _served;
    private int _timedOut;
    private int _violations;

    private readonly Dictionary<VehicleCategory, int> _servedByCat = new()
    {
        [VehicleCategory.Disabled] = 0,
        [VehicleCategory.Subscriber] = 0,
        [VehicleCategory.Standard] = 0
    };

    private readonly Dictionary<VehicleCategory, int> _timeoutByCat = new()
    {
        [VehicleCategory.Disabled] = 0,
        [VehicleCategory.Subscriber] = 0,
        [VehicleCategory.Standard] = 0
    };

    private readonly Dictionary<VehicleCategory, double> _waitSumByCat = new()
    {
        [VehicleCategory.Disabled] = 0,
        [VehicleCategory.Subscriber] = 0,
        [VehicleCategory.Standard] = 0
    };

    public int ServedCount => _served;
    public int TimedOutCount => _timedOut;
    public int InvariantViolations => _violations;

    public void RecordServed(VehicleCategory category, double waitMs)
    {
        // Operazioni NON thread-safe (possibili lost update)
        _served++;
        _servedByCat[category]++;
        _waitSumByCat[category] += waitMs;
    }

    public void RecordTimeout(VehicleCategory category)
    {
        _timedOut++;
        _timeoutByCat[category]++;
    }

    public void RecordViolation()
    {
        _violations++;
    }

    public IReadOnlyDictionary<VehicleCategory, CategoryStats> GetCategoryStats()
    {
        var result = new Dictionary<VehicleCategory, CategoryStats>();
        foreach (VehicleCategory cat in Enum.GetValues<VehicleCategory>())
        {
            var s = _servedByCat[cat];
            var t = _timeoutByCat[cat];
            var avg = s > 0 ? _waitSumByCat[cat] / s : 0;
            result[cat] = new CategoryStats(s, t, avg);
        }
        return result;
    }
}