using ParkingSystem.Models;

namespace ParkingSystem.Services;

public sealed class SafeParkingLot : IParkingLot
{
    private readonly SemaphoreSlim _spots;
    private int _occupied;
    private int _peakOccupied;

    public int Capacity { get; }
    public int Occupied => Volatile.Read(ref _occupied);
    public int PeakOccupied => Volatile.Read(ref _peakOccupied);

    public SafeParkingLot(int capacity)
    {
        Capacity = capacity;
        _spots = new SemaphoreSlim(capacity, capacity);
    }

    public async ValueTask<bool> TryEnterAsync(Vehicle vehicle, CancellationToken ct)
    {
        try
        {
            await _spots.WaitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            return false;
        }

        // Incremento atomico e aggiornamento lock-free del picco (CAS loop)
        int current = Interlocked.Increment(ref _occupied);
        UpdatePeak(current);
        return true;
    }

    public void Leave(Vehicle vehicle)
    {
        Interlocked.Decrement(ref _occupied);
        _spots.Release();
    }

    private void UpdatePeak(int current)
    {
        while (true)
        {
            int snapshot = Volatile.Read(ref _peakOccupied);
            if (current <= snapshot) return;
            if (Interlocked.CompareExchange(ref _peakOccupied, current, snapshot) == snapshot)
                return;
        }
    }
}