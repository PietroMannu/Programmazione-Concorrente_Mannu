namespace ParkingSystem.Models;

public sealed class Vehicle : IDisposable
{
    private int _state = (int)VehicleState.Waiting;
    private readonly CancellationTokenSource _patienceCts;

    public int Id { get; }
    public VehicleCategory Category { get; }
    public long ArrivalTicks { get; }
    public TimeSpan Patience { get; }
    public TimeSpan StayDuration { get; }

    public VehicleState State => (VehicleState)Volatile.Read(ref _state);
    public CancellationToken PatienceToken => _patienceCts.Token;

    public Vehicle(
        int id,
        VehicleCategory category,
        long arrivalTicks,
        TimeSpan patience,
        TimeSpan stayDuration)
    {
        Id = id;
        Category = category;
        ArrivalTicks = arrivalTicks;
        Patience = patience;
        StayDuration = stayDuration;

        _patienceCts = new CancellationTokenSource();
        _patienceCts.CancelAfter(patience);
    }

    /// <summary>
    /// Transizione atomica di stato: garantisce che solo un thread vinca la transizione
    /// (es. evita che un veicolo venga contato sia come Parked che come TimedOut).
    /// </summary>
    public bool TryTransitionState(VehicleState expected, VehicleState next)
    {
        return Interlocked.CompareExchange(ref _state, (int)next, (int)expected) == (int)expected;
    }

    public void Dispose()
    {
        _patienceCts.Dispose();
    }
}