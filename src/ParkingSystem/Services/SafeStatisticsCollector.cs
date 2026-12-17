using ParkingSystem.Models;

namespace ParkingSystem.Services;

public sealed class SafeStatisticsCollector : IStatisticsCollector
{
    private int _served;
    private int _timedOut;
    private int _violations;

    private readonly object _catLock = new();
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

    public int ServedCount => Volatile.Read(ref _served);
    public int TimedOutCount => Volatile.Read(ref _timedOut);
    public int InvariantViolations => Volatile.Read(ref _violations);

    public void RecordServed(VehicleCategory category, double waitMs)
    {
        Interlocked.Increment(ref _served);
        lock (_catLock)
        {
            _servedByCat[category]++;
            _waitSumByCat[category] += waitMs;
        }
    }

    public void RecordTimeout(VehicleCategory category)
    {
        Interlocked.Increment(ref _timedOut);
        lock (_catLock)
        {
            _timeoutByCat[category]++;
        }
    }

    public void RecordViolation()
    {
        Interlocked.Increment(ref _violations);
    }

    public IReadOnlyDictionary<VehicleCategory, CategoryStats> GetCategoryStats()
    {
        var result = new Dictionary<VehicleCategory, CategoryStats>();
        lock (_catLock)
        {
            foreach (VehicleCategory cat in Enum.GetValues<VehicleCategory>())
            {
                var s = _servedByCat[cat];
                var t = _timeoutByCat[cat];
                var avg = s > 0 ? _waitSumByCat[cat] / s : 0;
                result[cat] = new CategoryStats(s, t, avg);
            }
        }
        return result;
    }
}