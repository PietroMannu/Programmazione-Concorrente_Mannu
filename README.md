# ParkingSystem — Simulatore Concorrente in C# (.NET 10)

Progetto di Programmazione Concorrente che simula un parcheggio con capacità limitata (`N`), ingressi multipli (`M`), uscite multiple (`K`) e gestione delle priorità con anti-starvation.

## Requisiti
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

## Compilazione ed Esecuzione
    dotnet build
    dotnet run --project src/ParkingSystem

Dal menu interattivo è possibile:
1. Avviare la simulazione in modalità **Safe**, **Unsafe** o **Compare** (confronto affiancato con stesso seed).
2. Configurare capacità, numero di ingressi/uscite, veicoli totali e tempi.
3. Attivare/disattivare il log verbose.

## Architettura e Concorrenza
- **Safe mode (`SafeParkingLot` / `SafeStatisticsCollector`):** utilizza `SemaphoreSlim` per garantire il rispetto della capacità massima, `Interlocked` e un loop CAS (`Interlocked.CompareExchange`) per aggiornare in modo atomico occupazione e picco, e `lock` minimi per le statistiche aggregate.
- **Unsafe mode (`UnsafeParkingLot` / `UnsafeStatisticsCollector`):** implementa volutamente un pattern *check-then-act* non sincronizzato con `Task.Yield()` per rendere osservabili le *race condition* e le violazioni di invarianti.
- **Coda con priorità e anti-starvation (`PriorityIntake`):** `PriorityQueue<Vehicle, long>` protetta da `lock` con risveglio asincrono tramite `SemaphoreSlim(0)`. Applica un bonus temporale (*aging*) che favorisce `Disabled` e `Subscriber` senza causare starvation agli `Standard`.

## Documentazione aggiuntiva
- `docs/REQUIREMENTS.md` — Requisiti funzionali e non funzionali
- `docs/ARCHITECTURE.md` — Architettura e primitive di sincronizzazione
- `docs/EXPERIMENTS.md` — Risultati dei test Safe vs Unsafe
- `docs/AI_USAGE.md` — Tracciamento dell'uso dell'AI e prompt utilizzati (`prompts/`)

#### `docs/EXPERIMENTS.md`
```markdown
# Esperimenti e Confronto Safe vs Unsafe

## Configurazione base (N = 10, 50 veicoli, stesso seed)

| Metrica | SAFE | UNSAFE |
| :--- | ---: | ---: |
| Capacità (N) | 10 | 10 |
| Serviti | 50 | 47 |
| Persi per timeout | 0 | 3 |
| Picco occupazione | 10 | 10 |
| Violazioni invarianti | 0 | 0 |
| Durata (s) | 9,99 | 9,96 |
| Throughput (auto/s) | 5,00 | 4,72 |

## Osservazioni
- In modalità **Safe**, il controllo tramite `SemaphoreSlim` e gli aggiornamenti atomici tramite `Interlocked` garantiscono il rispetto costante dell'invariante `0 <= occupied <= capacity` e statistiche coerenti.
- In modalità **Unsafe**, il pattern *check-then-act* (`if (_occupied < Capacity)` + `await Task.Yield()`