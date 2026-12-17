# ParkingSystem – Architettura

## 1. Visione d'insieme

Architettura a livelli, senza dipendenze esterne. Il cuore è l'astrazione `IParkingLot` con due
implementazioni intercambiabili (`UnsafeParkingLot`, `SafeParkingLot`): gli stessi worker girano su entrambe,
così la differenza di comportamento dipende solo dalla sincronizzazione.

```
 Generator ──► PriorityIntake ──► EntranceWorker ×M ──► IParkingLot ──► (sosta) ──► ExitQueue ──► ExitWorker ×K ──► IParkingLot
 (arrivi)      (coda a priorità   (prendono il            (posti: N)                (Channel)       (liberano il posto)
                con aging)         prossimo veicolo)
                                                  └──► timeout/rinuncia ──► StatisticsCollector
```

## 2. Struttura del progetto

```
Programmazione-Concorrente_Mannu/
├── docs/
│   ├── REQUIREMENTS.md
│   └── ARCHITECTURE.md
├── src/ParkingSystem/
│   ├── Program.cs                      // entry point, loop del menu
│   ├── Models/
│   │   ├── Vehicle.cs                  // Id, Category, ArrivalTicks, Patience, StayDuration, State
│   │   ├── VehicleCategory.cs          // enum: Disabled, Subscriber, Standard
│   │   ├── VehicleState.cs             // Waiting, Entering, Parked, Exiting, Served, TimedOut
│   │   ├── SimulationConfig.cs         // record immutabile con tutti i parametri del menu
│   │   ├── SimulationMode.cs           // Safe, Unsafe, Compare
│   │   └── SimulationReport.cs         // risultato finale con tutte le statistiche
│   ├── Services/
│   │   ├── IParkingLot.cs
│   │   ├── SafeParkingLot.cs           // SemaphoreSlim + Interlocked + Lock
│   │   ├── UnsafeParkingLot.cs         // volutamente non sincronizzato
│   │   ├── IPriorityIntake.cs
│   │   ├── PriorityIntake.cs           // PriorityQueue + Lock + SemaphoreSlim, con aging
│   │   ├── IStatisticsCollector.cs
│   │   ├── SafeStatisticsCollector.cs  // Interlocked
│   │   ├── UnsafeStatisticsCollector.cs// contatori non atomici
│   │   ├── InvariantChecker.cs         // controllo periodico e finale degli invarianti
│   │   └── SimulationRunner.cs         // orchestratore: crea, avvia, attende, produce il report
│   ├── Workers/
│   │   ├── VehicleGenerator.cs         // produce arrivi secondo la distribuzione configurata
│   │   ├── EntranceWorker.cs           // N task ingresso
│   │   ├── ExitWorker.cs               // K task uscita
│   │   └── StatusReporter.cs           // stampa periodica dello stato
│   └── Utilities/
│       ├── ConsoleMenu.cs              // menu, lettura e validazione input
│       ├── ConsoleLogger.cs            // log thread-safe (Channel<string> + singolo consumer)
│       ├── ReportPrinter.cs            // tabella finale e confronto Safe/Unsafe
│       ├── IClock.cs / SystemClock.cs  // Stopwatch.GetTimestamp, testabile
│       └── TimeScale.cs                // fattore di accelerazione delle durate
└── tests/ParkingSystem.Tests/          // xUnit (opzionale): test su PriorityIntake, SafeParkingLot, invarianti
```

## 3. Componenti principali

### 3.1 Models
- `Vehicle`: dati immutabili (Id, categoria, arrivo, pazienza, sosta) + `State` modificabile **solo** con
  `Interlocked.CompareExchange` (evita doppia elaborazione, es. timeout vs ingresso).
- Ogni veicolo possiede un `CancellationTokenSource` creato all'arrivo con `CancelAfter(patience)`:
  il timeout parte dall'istante di arrivo, quindi copre l'intera attesa (RF-14).
- `SimulationConfig` è un `record` immutabile condiviso tra i task senza bisogno di lock.

### 3.2 Services
- **`IParkingLot`**
  ```csharp
  ValueTask<bool> TryEnterAsync(Vehicle v, CancellationToken ct); // true = posto ottenuto
  void Leave(Vehicle v);
  int Occupied { get; }
  int PeakOccupied { get; }
  int Capacity { get; }
  ```
- **`SafeParkingLot`**: `SemaphoreSlim _spots = new(N, N)`; `Interlocked` per `Occupied` e picco (CAS loop).
- **`UnsafeParkingLot`**: `if (_occupied < N) { await Task.Yield(); _occupied++; }` (check-then-act con finestra di race ingrandita
  da `Task.Yield`/`Thread.SpinWait`), `List<Vehicle>` non protetta per i parcheggiati, picco aggiornato senza atomicità.
- **`PriorityIntake`**: coda d'attesa ordinata per priorità con aging (§5.3), consumata in async dagli ingressi.
- **`StatisticsCollector`**: raccoglie servite/perse/attese per categoria; versione Safe con `Interlocked`, versione Unsafe volutamente no.
- **`InvariantChecker`**: confronta i contatori con la verità osservata (`_parked.Count`, conteggio reale) e registra le violazioni.
- **`SimulationRunner`**: costruisce il grafo di oggetti per la modalità scelta, avvia i task, attende il drenaggio, raccoglie il `SimulationReport`.

### 3.3 Workers
- **`VehicleGenerator`**: un solo task produttore; genera veicoli con `Random(seed)` e li inserisce in `PriorityIntake`.
- **`EntranceWorker`** (×M): ciclo `Dequeue → TryEnter → sosta → ExitQueue`:
  ```text
  while (!ct.IsCancellationRequested):
      v = await intake.DequeueAsync(ct)               // salta i veicoli già scaduti
      if v.State != Waiting: continue
      ok = await lot.TryEnterAsync(v, v.PatienceToken)
      if ok: v -> Parked; stats.RecordEntered(wait); schedule stay -> exitQueue
      else:  v -> TimedOut; stats.RecordTimeout(category)
  ```
- **`ExitWorker`** (×K): legge da `Channel<Vehicle>` (uscite), simula il tempo di uscita, chiama `lot.Leave(v)`, registra `Served`.
- **Sosta**: dopo l'ingresso, `Task.Delay(stay)` (scalato da `TimeScale`) seguito dalla scrittura nel canale di uscita
  (task leggero per veicolo, nessun thread bloccato).
- **`StatusReporter`**: timer periodico (`PeriodicTimer`) che stampa occupazione e code.

### 3.4 Utilities
- `ConsoleLogger`: un solo consumer che scrive su `Console`, i produttori scrivono in un `Channel<string>`; evita output interleaved e lock su `Console`.
- `IClock`: wrapper su `Stopwatch.GetTimestamp()` per tempi monotoni e testabili.
- `ConsoleMenu`/`ReportPrinter`: nessuna logica di dominio, solo I/O.

## 4. Flusso di vita di un veicolo

```
Generated ─► Waiting (in PriorityIntake) ─► Entering ─► Parked ─► Exiting ─► Served
                 │                              │
                 └────────── timeout ───────────┴──► TimedOut
```
Le transizioni usano `Interlocked.CompareExchange` sullo stato: **una sola** transizione terminale vince.

## 5. Primitive di sincronizzazione e motivazioni

| Primitiva | Dove | Perché |
|---|---|---|
| `SemaphoreSlim(N, N)` | `SafeParkingLot` | Semaforo contatore: modella esattamente N posti; `WaitAsync(timeout, ct)` è asincrono, non blocca thread e supporta cancellazione. |
| `SemaphoreSlim(0)` | `PriorityIntake` | Conta gli elementi disponibili e permette al consumer di attendere in async senza polling. |
| `System.Threading.Lock` (.NET 9+) | `PriorityIntake`, picco | Sezioni critiche brevissime e **sincrone**; il tipo `Lock` è più veloce/chiaro del vecchio `lock(object)`. Mai `await` dentro. |
| `Interlocked` (`Increment`, `Add`, `CompareExchange`) | Contatori, tempi di attesa, picco, stato veicolo | Operazioni atomiche lock-free per dati semplici; ottime per statistiche ad alta frequenza. |
| `PriorityQueue<Vehicle, long>` | `PriorityIntake` | Ordinamento per priorità; **non** è thread-safe, quindi sempre dietro `Lock`. |
| `Channel<T>` | Coda di uscita, logger | Producer/consumer asincrono thread-safe, FIFO, senza lock manuali. Non supporta priorità: per questo la coda d'ingresso è custom. |
| `CancellationTokenSource` (`CancelAfter`, `CreateLinkedTokenSource`) | Timeout per veicolo, arresto globale | Rinuncia cooperativa; il token linkato combina timeout individuale e Ctrl+C. |
| `Task`/`Task.Delay`/`PeriodicTimer` | Worker, soste, reporter | Concorrenza basata su task, nessun thread dedicato per veicolo. |
| `SemaphoreSlim` vs `lock` | — | Si usa `SemaphoreSlim` quando serve attendere in `await`; `Lock` solo per codice sincrono breve. |

Scartati: `Monitor.Wait/Pulse` (non async-friendly), `ConcurrentQueue` (niente priorità), `Thread` espliciti (poco scalabili),
`BlockingCollection` (blocca thread).

### 5.1 Priorità: come si combina con il semaforo
Un `SemaphoreSlim` non conosce le priorità. La priorità viene quindi applicata **prima** del semaforo, nella
`PriorityIntake`: gli `EntranceWorker` estraggono sempre il veicolo "più urgente" e solo dopo attendono un posto.
Limite noto: al massimo M veicoli (uno per ingresso) possono già attendere sul semaforo; l'inversione di priorità è quindi
limitata a M posizioni. In alternativa, si può sostituire il semaforo con una lista di waiter (`TaskCompletionSource`) ordinata
per priorità sotto `Lock`: è più precisa ma più complessa; è un possibile miglioramento.

### 5.2 Timeout
```csharp
using var cts = CancellationTokenSource.CreateLinkedTokenSource(globalCt, vehicle.PatienceToken);
bool acquired = await _spots.WaitAsync(Timeout.InfiniteTimeSpan, cts.Token); // OperationCanceledException = rinuncia
```
La pazienza è calcolata dall'**arrivo**, quindi il tempo già speso in coda a priorità viene sottratto automaticamente.

### 5.3 Anti-starvation: aging con "vantaggio virtuale"
La chiave della `PriorityQueue` è `ArrivalTicks - Bonus[category]`, con es. `Bonus[Disabled] = 10 s`, `Bonus[Subscriber] = 5 s`, `Bonus[Standard] = 0`.
- Un prioritario può superare uno Standard solo se arriva **entro** il bonus: dopo 10 s di attesa, un Standard supera qualunque nuovo Disabile.
- Il sorpasso è quindi **limitato** e l'attesa di uno Standard ha un tetto teorico: nessuna starvation.
- I bonus sono configurabili; con bonus = ∞ si ottiene priorità stretta (utile per mostrare la starvation).

## 6. Problemi di concorrenza e prevenzione

| Problema | Dove si manifesta | Effetto in Unsafe | Prevenzione in Safe |
|---|---|---|---|
| **Race check-then-act** | `if (occ < N) occ++` | Overbooking: occupati > N | `SemaphoreSlim.WaitAsync` come unica porta d'ingresso |
| **Lost update** | `occupied++`, `served++`, somma tempi | Contatori sbagliati, `entrati - usciti != occupati` | `Interlocked.Increment/Add` |
| **Picco non atomico** | `if (occ > peak) peak = occ` | Picco sottostimato/incoerente | CAS loop con `Interlocked.CompareExchange` |
| **Collezione non thread-safe** | `List<Vehicle>`, `PriorityQueue` | Eccezioni, elementi persi/duplicati | `Lock` attorno alle operazioni, oppure `Channel`/`ConcurrentDictionary` |
| **Doppio rilascio** | `Leave` chiamato due volte | `SemaphoreFullException`, posti "fantasma" | Transizione di stato con CAS: solo il vincitore rilascia; `try/finally` |
| **Race timeout vs ingresso** | `WaitAsync` riesce mentre il token scade | Veicolo contato sia come servito sia come perso, o posto non rilasciato | Se `WaitAsync` ha ottenuto il posto ma lo stato non è più `Waiting` → rilascio immediato del posto; stato deciso con CAS |
| **Deadlock** | Lock annidati, `await` dentro `lock`, `.Result`/`.Wait()` | Simulazione bloccata | Un solo lock per sezione, mai annidati, mai `await` dentro, nessun `.Wait()`; ordine di acquisizione documentato |
| **Starvation Standard** | Priorità stretta con flusso continuo di prioritari | Standard sempre perdenti | Aging con bonus limitato (§5.3) + verifica nelle statistiche per categoria |
| **Priority inversion** | Veicoli già sul semaforo | Prioritario attende dietro uno Standard | Limitata a M posizioni; vedi §5.1 |
| **Lost wake-up / consumer bloccato** | Coda vuota con consumer in attesa | Ingresso fermo | `SemaphoreSlim(0)` rilasciato **dopo** l'inserimento; `Complete`/cancellazione all'arresto |
| **Output interleaved** | `Console.WriteLine` concorrente | Righe mescolate | Logger con singolo consumer su `Channel<string>` |
| **Eccezioni non osservate** | Task fire-and-forget | Errori silenziosi | Tutti i task sono tracciati e attesi con `Task.WhenAll`; `try/catch` nel ciclo worker |
| **Shutdown race** | Ctrl+C a metà | Task orfani, report incoerente | Token globale, drenaggio ordinato: generatore → ingressi → sosta → uscite → report |

## 7. Modalità Unsafe: come si rende osservabile il problema

- Si inserisce una piccola finestra di race tra controllo e modifica (`await Task.Yield()` o `Thread.SpinWait`).
- L'`InvariantChecker` campiona `Occupied` e la lista reale dei veicoli parcheggiati ogni pochi ms.
- Il report finale mostra: massimo di occupazione > N, numero di violazioni, differenza tra contatori e realtà.
- Le eccezioni attese (`InvalidOperationException` su collezioni) vengono **catturate e contate**, non fatte crashare il programma.

## 8. Spegnimento e drenaggio

1. Il generatore termina dopo aver prodotto tutti i veicoli (o su cancellazione).
2. Gli ingressi continuano finché `PriorityIntake` non è vuota **e** il generatore ha finito.
3. Si attende che ogni veicolo parcheggiato abbia lasciato il parcheggio.
4. Si completa il canale di uscita; gli `ExitWorker` terminano.
5. `Task.WhenAll` su tutti i worker, quindi `ReportPrinter`.

## 9. Statistiche raccolte

- Serviti, persi (totale e per categoria), picco di occupazione.
- Somma e conteggio dei tempi di attesa per categoria (media = somma / conteggio, calcolata a fine run).
- Violazioni di invarianti, durata totale, throughput.

## 10. Piano di sviluppo suggerito (prompt successivi)

1. Scaffold progetto, `Models`, `SimulationConfig`, menu.
2. `UnsafeParkingLot` + generatore + worker → mostrare le race.
3. `SafeParkingLot` + `Interlocked` + `InvariantChecker`.
4. `PriorityIntake` con aging e timeout per veicolo.
5. Statistiche, `ReportPrinter`, modalità Confronto.
6. Test (xUnit) e rifinitura/README.