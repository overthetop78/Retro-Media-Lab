# Mesures des machines Acorn utilisant Intel 8271

- [ ] Campagne des machines
  - [ ] Créer artifacts/intel8271-machines/bench/Bench.csproj et Program.cs : réutiliser les machines existantes et MemoryTrackDisk, programme CPU de lecture répétée, configurations Atom/System3 6502 et 6809/System4 deux lecteurs/System5 deux lecteurs et faces/BBC A16 et32/BBC B8271 ; aucun code de production modifié.
  - [ ] Créer artifacts/intel8271-machines/results/Debug.jsonl et Release.jsonl : une compilation et un processus par build, chauffe puis trois passages, FPS et preuve des lectures effectivement réalisées.
  - [ ] Modifier ce document : tableau des mesures, modes CPU disponibles, protocole et limites.
  - [ ] Supprimer artifacts/intel8271-machines/bench et ses binaires temporaires après validation ; conserver résultats et document.

Dynarec : les machines utilisent directement Cpu6502/Cpu6809, sans sélection de backend dans leur raccordement actuel. Aucun backend ne sera ajouté dans cette mesure.
