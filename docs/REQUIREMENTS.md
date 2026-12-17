# ParkingSystem – Analisi dei requisiti

Repository: `Programmazione-Concorrente_Mannu` · Piattaforma: C# / .NET 10 · Tipo: applicazione Console

## 1. Scopo

Simulare la gestione di un parcheggio/casello con più ingressi e uscite che operano in parallelo,
per mostrare in modo misurabile **cosa succede senza sincronizzazione (modalità Unsafe)** e **come
la sincronizzazione risolve i problemi (modalità Safe)**.

## 2. Glossario

| Termine | Significato |
|---|---|
| Posto | Unità di capacità del parcheggio (N totali) |
| Ingresso (Gate In) | Worker che prende un veicolo in coda e prova a farlo entrare |
| Uscita (Gate Out) | Worker che libera il posto di un veicolo che lascia il parcheggio |
| Pazienza (patience) | Tempo massimo di attesa in coda prima che il veicolo rinunci |
| Persa (timeout) | Veicolo che rinuncia perché non ha trovato posto entro la pazienza |
| Modalità Unsafe | Esecuzione senza sincronizzazione, volutamente scorretta |
| Modalità Safe | Esecuzione con `SemaphoreSlim`, `Interlocked`, `Lock` |

## 3. Requisiti funzionali

### 3.1 Configurazione (menu)
- **RF-01** Il menu permette di impostare: numero di posti totali (N), numero di ingressi, numero di uscite,
  numero totale di veicoli da simulare, intervallo medio di arrivo, percentuali delle categorie
  (Disabili / Abbonati / Standard), pazienza massima, durata della sosta (min–max), seed casuale (opzionale).
- **RF-02** Il menu permette di scegliere la modalità: **Safe**, **Unsafe**, oppure **Confronto** (esegue entrambe con la stessa configurazione/seed e mostra le statistiche affiancate).
- **RF-03** Sono previsti valori di default ragionevoli e validazione dell'input (valori > 0, percentuali che sommano a 100).
- **RF-04** Al termine, il menu consente di rilanciare o uscire senza riavviare il programma.

### 3.2 Veicoli e priorità
- **RF-05** Esistono tre categorie con priorità decrescente: `Disabled` > `Subscriber` > `Standard`.
- **RF-06** Ogni veicolo ha: Id, categoria, istante di arrivo, pazienza, durata della sosta.
- **RF-07** Un veicolo di priorità più alta che arriva dopo può superare uno di priorità più bassa **in coda**,
  ma il sorpasso deve essere limitato (vedi RNF-05, anti-starvation).

### 3.3 Ingressi e uscite concorrenti
- **RF-08** Più ingressi operano contemporaneamente come `Task` indipendenti.
- **RF-09** Più uscite operano contemporaneamente come `Task` indipendenti.
- **RF-10** Un veicolo entra solo se esiste un posto libero; altrimenti attende in coda.
- **RF-11** Dopo l'ingresso il veicolo resta parcheggiato per la sua durata di sosta, poi passa in coda di uscita.
- **RF-12** All'uscita il posto viene liberato e reso disponibile al veicolo successivo in coda.

### 3.4 Timeout di attesa
- **RF-13** Ogni veicolo ha una pazienza; se scade senza aver ottenuto un posto, rinuncia (`CancellationToken`)
  e viene conteggiato come "perso per timeout".
- **RF-14** Il tempo di attesa include **tutta** la permanenza in coda (dall'arrivo all'ingresso), non solo l'attesa sul semaforo.
- **RF-15** Un veicolo che ha rinunciato non deve mai occupare un posto né essere processato da un ingresso.

### 3.5 Modalità Safe / Unsafe
- **RF-16** In modalità **Unsafe** il codice usa contatori e strutture non protette (check-then-act, `++` non atomici, collezioni non thread-safe) così da rendere visibili: overbooking (occupazione > N), contatori incoerenti, eventuali eccezioni.
- **RF-17** In modalità **Safe** le stesse operazioni sono protette e vengono garantiti gli invarianti (vedi §5).
- **RF-18** Un **verificatore di invarianti** controlla periodicamente e a fine run: `occupati <= N`, `occupati >= 0`,
  `entrati - usciti == occupati`, `serviti + persi == veicoli generati`. Le violazioni vengono contate e riportate.

### 3.6 Statistiche finali
- **RF-19** Auto servite (entrate e uscite correttamente).
- **RF-20** Auto perse per timeout (totale e per categoria).
- **RF-21** Picco massimo di occupazione osservato.
- **RF-22** Tempo medio di attesa per categoria (solo per i veicoli serviti; opzionalmente anche per i persi).
- **RF-23** Numero di violazioni di invarianti rilevate (utile per il confronto Safe vs Unsafe).
- **RF-24** Durata totale della simulazione e throughput (veicoli/secondo).

### 3.7 Output a console
- **RF-25** Log degli eventi principali (arrivo, ingresso, uscita, timeout) con timestamp relativo e Id del thread/task, attivabile/disattivabile (modalità verbose).
- **RF-26** Indicatore di stato periodico (occupazione corrente, lunghezza code).

## 4. Requisiti non funzionali

- **RNF-01 Correttezza** (Safe): nessuna race condition osservabile; invarianti sempre rispettati.
- **RNF-02 Assenza di deadlock**: la simulazione termina sempre; nessun lock annidato, nessun `await` dentro un `lock`.
- **RNF-03 Terminazione pulita**: arresto cooperativo tramite `CancellationToken` globale; nessun task orfano; nessuna eccezione non osservata.
- **RNF-04 Nessun busy-waiting**: attese solo con primitive async (`WaitAsync`, `Task.Delay`, `Channel`).
- **RNF-05 Equità / anti-starvation**: i veicoli Standard non devono attendere indefinitamente per effetto dei prioritari (aging).
- **RNF-06 Riproducibilità**: con lo stesso seed, la sequenza di arrivi/categorie/durate è identica (la schedulazione dei thread no).
- **RNF-07 Manutenibilità**: architettura a livelli (Models, Services, Workers, Utilities), dipendenze verso interfacce, codice commentato dove si illustra la concorrenza.
- **RNF-08 Prestazioni**: gestione di decine di migliaia di veicoli simulati senza crescita anomala di memoria; durate scalabili con un fattore di velocità.
- **RNF-09 Testabilità**: orologio e generatore casuale astratti (`IClock`, `Random` con seed) per test deterministici.
- **RNF-10 Portabilità**: solo BCL, nessuna dipendenza esterna; eseguibile con `dotnet run` su Windows/Linux/macOS.
- **RNF-11 Usabilità**: menu chiaro, tabella finale leggibile, confronto Safe/Unsafe affiancato.

## 5. Invarianti di sistema

1. `0 <= Occupati <= N` in ogni istante (Safe).
2. `Entrati - Usciti == Occupati`.
3. `Generati == Serviti + PersiPerTimeout + (ancora in volo)`; a fine run `in volo == 0`.
4. Ogni veicolo ha **un solo esito** finale (Served oppure TimedOut), mai entrambi.
5. Un posto viene rilasciato **esattamente una volta** per ogni ingresso riuscito.

## 6. Casi limite

- N = 1 (massima contesa); N molto grande (nessuna attesa).
- Più ingressi che posti.
- Pazienza molto breve (quasi tutti perdono) o molto lunga (nessuno perde).
- Tutti i veicoli della stessa categoria.
- Timeout che scade esattamente mentre si libera un posto (race cancellazione/acquisizione).
- Arresto dell'utente (Ctrl+C) durante la simulazione.

## 7. Fuori ambito

Interfaccia grafica, persistenza su database, pagamenti/tariffe, rete.

## 8. Criteri di accettazione

- In **Safe**, 10 run consecutive con carico alto producono 0 violazioni di invarianti.
- In **Unsafe**, con carico alto, almeno una violazione (overbooking o contatori incoerenti) è osservata in una porzione significativa di run.
- Le statistiche (RF-19…RF-24) sono stampate al termine di ogni run.
- Il programma termina da solo, senza deadlock, e responde a Ctrl+C.