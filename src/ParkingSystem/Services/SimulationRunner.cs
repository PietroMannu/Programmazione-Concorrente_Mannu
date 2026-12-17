using System.Diagnostics;
using System.Threading.Channels;
using ParkingSystem.Models;

namespace ParkingSystem.Services;

public static class SimulationRunner
{
    public static async Task<SimulationReport> RunAsync(
        SimulationConfig config,
        SimulationMode mode,
        CancellationToken globalCt = default)
    {
        // Per ora usiamo solo la versione Unsafe; nella prossima Issue aggiungiamo Safe
       IParkingLot lot = mode == SimulationMode.Safe
            ? new SafeParkingLot(config.Capacity)
            : new UnsafeParkingLot(config.Capacity);

        IStatisticsCollector stats = mode == SimulationMode.Safe
            ? new SafeStatisticsCollector()
            : new UnsafeStatisticsCollector();

        var intakeChannel = Channel.CreateUnbounded<Vehicle>();
        var exitChannel = Channel.CreateUnbounded<Vehicle>();
        var stayTasks = new List<Task>();
        var stayLock = new object();

        var stopwatch = Stopwatch.StartNew();

        // 1. Producer: genera i veicoli
        var generatorTask = Task.Run(async () =>
        {
            var rng = config.Seed.HasValue ? new Random(config.Seed.Value) : new Random();
            for (int i = 1; i <= config.TotalVehicles && !globalCt.IsCancellationRequested; i++)
            {
                var cat = PickCategory(rng, config);
                var stay = TimeSpan.FromMilliseconds(rng.Next(config.MinStayMs, config.MaxStayMs + 1));
                var patience = TimeSpan.FromMilliseconds(config.MaxPatienceMs);

                var vehicle = new Vehicle(i, cat, Stopwatch.GetTimestamp(), patience, stay);
                await intakeChannel.Writer.WriteAsync(vehicle, globalCt);

                if (config.MeanArrivalMs > 0)
                {
                    await Task.Delay(config.MeanArrivalMs, globalCt);
                }
            }
            intakeChannel.Writer.Complete();
        }, globalCt);

        // 2. Entrance workers (M ingressi concorrenti)
        var entranceTasks = Enumerable.Range(1, config.Entrances).Select(gateId => Task.Run(async () =>
        {
            await foreach (var vehicle in intakeChannel.Reader.ReadAllAsync(globalCt))
            {
                using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(globalCt, vehicle.PatienceToken);
                bool entered = await lot.TryEnterAsync(vehicle, linkedCts.Token);

                if (entered)
                {
                    if (lot.Occupied > lot.Capacity || lot.Occupied < 0)
                    {
                        stats.RecordViolation();
                    }

                    double waitMs = Stopwatch.GetElapsedTime(vehicle.ArrivalTicks).TotalMilliseconds;
                    if (config.VerboseLogging)
                    {
                        Console.WriteLine($"[IN {gateId}] Auto #{vehicle.Id} ({vehicle.Category}) entrata. Occupati: {lot.Occupied}/{lot.Capacity}");
                    }

                    var stayTask = Task.Run(async () =>
                    {
                        try
                        {
                            await Task.Delay(vehicle.StayDuration, globalCt);
                        }
                        catch (OperationCanceledException) { }
                        finally
                        {
                            await exitChannel.Writer.WriteAsync(vehicle);
                        }
                    });

                    lock (stayLock)
                    {
                        stayTasks.Add(stayTask);
                    }
                }
                else
                {
                    stats.RecordTimeout(vehicle.Category);
                    if (config.VerboseLogging)
                    {
                        Console.WriteLine($"[TIMEOUT] Auto #{vehicle.Id} ({vehicle.Category}) andata via.");
                    }
                    vehicle.Dispose();
                }
            }
        }, globalCt)).ToArray();

        // 3. Exit workers (K uscite concorrenti)
        var exitTasks = Enumerable.Range(1, config.Exits).Select(exitId => Task.Run(async () =>
        {
            await foreach (var vehicle in exitChannel.Reader.ReadAllAsync())
            {
                lot.Leave(vehicle);
                double waitMs = Stopwatch.GetElapsedTime(vehicle.ArrivalTicks).TotalMilliseconds;
                stats.RecordServed(vehicle.Category, waitMs);

                if (config.VerboseLogging)
                {
                    Console.WriteLine($"[OUT {exitId}] Auto #{vehicle.Id} uscita. Occupati: {lot.Occupied}/{lot.Capacity}");
                }
                vehicle.Dispose();
            }
        })).ToArray();

        // Attendi fine arrivi, ingressi, soste e uscite
        await generatorTask;
        await Task.WhenAll(entranceTasks);

        Task[] pendingStays;
        lock (stayLock)
        {
            pendingStays = stayTasks.ToArray();
        }
        await Task.WhenAll(pendingStays);

        exitChannel.Writer.Complete();
        await Task.WhenAll(exitTasks);

        stopwatch.Stop();

        return new SimulationReport(
            Mode: mode,
            Capacity: config.Capacity,
            TotalGenerated: config.TotalVehicles,
            Served: stats.ServedCount,
            TimedOut: stats.TimedOutCount,
            PeakOccupied: lot.PeakOccupied,
            InvariantViolations: stats.InvariantViolations,
            TotalDuration: stopwatch.Elapsed,
            ByCategory: stats.GetCategoryStats()
        );
    }

    private static VehicleCategory PickCategory(Random rng, SimulationConfig config)
    {
        int roll = rng.Next(100);
        if (roll < config.DisabledPercent) return VehicleCategory.Disabled;
        if (roll < config.DisabledPercent + config.SubscriberPercent) return VehicleCategory.Subscriber;
        return VehicleCategory.Standard;
    }
}