# Prompt 04 - Modalità Safe (SemaphoreSlim + Interlocked) e Confronto

Basandoti su `docs/ARCHITECTURE.md`, aggiungi l'implementazione thread-safe e il confronto diretto:

1. In `Services/`:
   - `SafeParkingLot.cs`: usa `SemaphoreSlim(capacity, capacity)` con `WaitAsync(ct)` per limitare i posti a N, `Interlocked` per `_occupied` e un CAS loop (`Interlocked.CompareExchange`) per aggiornare `_peakOccupied` senza race condition.
   - `SafeStatisticsCollector.cs`: usa `Interlocked` per i contatori e `lock` solo dove serve per le somme `double` dei tempi di attesa.
2. Aggiorna `SimulationRunner.cs` per istanziare `SafeParkingLot`/`SafeStatisticsCollector` quando `mode == Safe` e `UnsafeParkingLot`/`UnsafeStatisticsCollector` quando `mode == Unsafe`.
3. Aggiorna `ReportPrinter.cs` con un metodo `PrintComparison(SimulationReport safe, SimulationReport unsafe)` per mostrare i risultati affiancati.
4. Aggiorna `ConsoleMenu.cs` per gestire anche la modalità `Compare` (esegue entrambe con lo stesso seed).