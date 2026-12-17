# Prompt 03 - Simulazione concorrente base e modalità Unsafe

Basandoti su `docs/ARCHITECTURE.md` e sui modelli esistenti, implementa il motore di simulazione in modalità **Unsafe** per dimostrare le race condition:

1. In `Services/`:
   - `IParkingLot.cs` (contratto comune per Safe e Unsafe)
   - `UnsafeParkingLot.cs` (check-then-act non sincronizzato su `_occupied` con `Task.Yield()` per rendere osservabile la race condition e l'overbooking > N)
   - `IStatisticsCollector.cs` e `UnsafeStatisticsCollector.cs` (contatori non atomici)
   - `SimulationRunner.cs` per orchestrare generatore, ingressi multipli, sosta e uscite tramite `Task` e `Channel<Vehicle>`.
2. In `Utilities/`:
   - `ReportPrinter.cs` per stampare a console il riepilogo finale (`SimulationReport`) e le eventuali violazioni degli invarianti.
3. Collega l'opzione `1. Avvia simulazione` in `ConsoleMenu.cs`.

Verifica che `dotnet build` compili senza errori.