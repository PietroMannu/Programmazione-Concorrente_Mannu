# Prompt 02 - Modelli dominio e menu Console

Basandoti su `docs/REQUIREMENTS.md` e `docs/ARCHITECTURE.md`, implementa solo la prima parte del progetto `ParkingSystem` (.NET 10, solo BCL):

1. Assicurati che esista la solution e il progetto Console in `src/ParkingSystem/`.
2. Crea nella cartella `Models/`:
   - `VehicleCategory` (enum: `Disabled`, `Subscriber`, `Standard`)
   - `VehicleState` (enum: `Waiting`, `Entering`, `Parked`, `Exiting`, `Served`, `TimedOut`)
   - `Vehicle` (con `Id`, `Category`, `ArrivalTicks`, `Patience`, `StayDuration`, `State` aggiornabile in modo thread-safe con `Interlocked.CompareExchange`, e `CancellationTokenSource` per la pazienza)
   - `SimulationConfig` (record immutabile con tutti i parametri configurabili e valori di default ragionevoli)
   - `SimulationMode` (enum: `Safe`, `Unsafe`, `Compare`)
   - `SimulationReport` (struttura per raccogliere le statistiche finali)
3. Crea in `Utilities/`:
   - `ConsoleMenu.cs` con menu interattivo per visualizzare/modificare i parametri, scegliere la modalità (`Safe`, `Unsafe`, `Compare`), avviare la simulazione (per ora stub/messaggio provvisorio) e uscire.
4. Aggiorna `Program.cs` per avviare il loop del menu.

Verifica che `dotnet build` compili senza errori né warning. Non implementare ancora i worker o la simulazione.