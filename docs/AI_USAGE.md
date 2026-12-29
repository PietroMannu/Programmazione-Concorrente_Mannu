# Utilizzo dell'AI

Durante lo sviluppo del progetto è stato utilizzato un assistente AI come supporto per:
- definizione dell'architettura iniziale e dei requisiti;
- scaffolding dei modelli di dominio e del menu Console;
- implementazione di `SafeParkingLot`, `UnsafeParkingLot`, `PriorityIntake` e `SimulationRunner`;
- stesura della documentazione finale.

Tutti i prompt principali sono salvati nella cartella `prompts/` in ordine cronologico (`01-project-definition.md` → `05-priority-queue.md`). Il codice generato è stato revisionato, compilato con `dotnet build` e testato localmente in modalità Safe, Unsafe e Compare.