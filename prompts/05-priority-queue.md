# Prompt 05 - Coda con priorità e anti-starvation

Implementa `PriorityIntake` in `Services/` usando `PriorityQueue<Vehicle, long>` protetta da `lock` e `SemaphoreSlim(0)` per risvegli asincroni.
Applica un bonus temporale (aging) alla chiave di priorità per garantire precedenza a Disabled e Subscriber senza causare starvation agli Standard.
Collega `PriorityIntake` dentro `SimulationRunner.cs`.