using ParkingSystem.Models;

namespace ParkingSystem.Services;

public sealed class UnsafeParkingLot : IParkingLot
{
    private int _occupied;
    private int _peakOccupied;

    public int Capacity { get; }
    public int Occupied => _occupied;
    public int PeakOccupied => _peakOccupied;

    public UnsafeParkingLot(int capacity)
    {
        Capacity = capacity;
    }

    public async ValueTask<bool> TryEnterAsync(Vehicle vehicle, CancellationToken ct)
    {
        // CHECK-THEN-ACT NON SINCRONIZZATO (RACE CONDITION VOLUTA)
        if (_occupied < Capacity)
        {
            // Allarga la finestra di interleaving tra i task di ingresso
            await Task.Yield();
            _occupied++;

            if (_occupied > _peakOccupied)
            {
                _peakOccupied = _occupied;
            }

            return true;
        }

        // Simula una breve attesa non protetta prima di rinunciare
        try
        {
            await Task.Delay(50, ct);
        }
        catch (OperationCanceledException)
        {
            return false;
        }

        return false;
    }

    public void Leave(Vehicle vehicle)
    {
        // Decremento non atomico
        _occupied--;
    }
}