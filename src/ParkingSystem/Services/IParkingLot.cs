using ParkingSystem.Models;

namespace ParkingSystem.Services;

public interface IParkingLot
{
    int Capacity { get; }
    int Occupied { get; }
    int PeakOccupied { get; }
    ValueTask<bool> TryEnterAsync(Vehicle vehicle, CancellationToken ct);
    void Leave(Vehicle vehicle);
}