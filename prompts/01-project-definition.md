# Prompt 01 - Definizione del progetto

Voglio sviluppare un'applicazione Console in C# con .NET 10 chiamata `ParkingSystem` (repository: `Programmazione-Concorrente_Mannu`).

L'obiettivo è simulare la gestione di un parcheggio/casello con:
- N posti totali (configurabili da menu).
- Ingressi e uscite multipli che operano in modo concorrente (Task).
- Diverse categorie di veicoli con priorità: Disabili, Abbonati, Standard.
- Timeout di attesa: se un'auto aspetta troppo in coda senza trovare posto, rinuncia (CancellationToken).
- Una modalità "Unsafe" (senza sincronizzazione) e una modalità "Safe" (con SemaphoreSlim e protezioni thread-safe) per dimostrare le race condition.
- Statistiche finali: auto servite, auto perse per timeout, picco massimo di occupazione, tempo medio di attesa per priorità.

Prima di scrivere qualsiasi riga di codice:
1. Analizza il problema e individua requisiti funzionali e non funzionali.
2. Proponi un'architettura pulita (Models, Services, Workers, Utilities).
3. Indica quali primitive di sincronizzazione di .NET 10 useresti (SemaphoreSlim, Interlocked, lock, Channel/PriorityQueue, CancellationToken) e perché.
4. Evidenzia i possibili problemi di concorrenza (race condition, deadlock, starvation delle auto Standard) e come prevenirli.