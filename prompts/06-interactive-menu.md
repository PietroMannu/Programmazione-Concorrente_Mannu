# Prompt 06 - Menu Console interattivo con frecce e descrizioni

Migliora `src/ParkingSystem/Utilities/ConsoleMenu.cs` senza dipendenze esterne:
- Navigazione tramite frecce Su/Giù e conferma con Invio (più Esc per uscire).
- Visualizzazione dei parametri attuali in alto con colori e formattazione pulita.
- Riquadro descrittivo dinamico in basso che spiega cosa fa la voce selezionata.
- Sottomenu interattivo per la configurazione dei parametri principali (capacità, ingressi, uscite, veicoli, pazienza, seed) con spiegazione del loro effetto sulla concorrenza.
- Voce dedicata "Guida rapida (Concetti di concorrenza)" per riepilogare SemaphoreSlim, Interlocked/CAS, race condition e aging.