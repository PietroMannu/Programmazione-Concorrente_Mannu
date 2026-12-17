using System.Diagnostics;
using ParkingSystem.Models;

namespace ParkingSystem.Services;

public sealed class PriorityIntake
{
    private readonly PriorityQueue<Vehicle, long> _queue = new();
    private readonly object _lock = new();
    private readonly SemaphoreSlim _signal = new(0);
    private bool _completed;

    // Bonus in secondi (aging): dopo 10s un auto Standard supera un nuovo Disabile
    private static readonly long DisabledBonus = 10 * Stopwatch.Frequency;
    private static readonly long SubscriberBonus = 5 * Stopwatch.Frequency;

    public void Enqueue(Vehicle vehicle)
    {
        long priorityKey = vehicle.ArrivalTicks - vehicle.Category switch
        {
            VehicleCategory.Disabled => DisabledBonus,
            VehicleCategory.Subscriber => SubscriberBonus,
            _ => 0
        };

        lock (_lock)
        {
            _queue.Enqueue(vehicle, priorityKey);
        }
        _signal.Release();
    }

    public void Complete()
    {
        lock (_lock)
        {
            _completed = true;
        }
        _signal.Release(1000); // Sveglia tutti i worker in attesa
    }

    public async ValueTask<Vehicle?> DequeueAsync(CancellationToken ct)
    {
        while (true)
        {
            await _signal.WaitAsync(ct);

            lock (_lock)
            {
                if (_queue.TryDequeue(out var vehicle, out _))
                    return vehicle;

                if (_completed)
                    return null;
            }
        }
    }
}