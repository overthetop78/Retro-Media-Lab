# Dynarecs 6502/6502A et 6809 — plan de réalisation

- [ ] Bus Acorn sans effets matériels
  - [ ] Modifier les partials AtomMachine et créer AtomMachine.Compilation.cs : accès direct aux seules mémoires stables, versions et invalidations après écritures/reset/restauration.
  - [ ] Modifier les partials AcornSystemMachine et créer AcornSystemMachine.Compilation.cs : accès direct aux seules mémoires stables, versions et invalidations après écritures/reset/restauration.
  - [ ] Modifier SystemFastCpuBus.cs : transmettre le contrat de compilation du bus propriétaire sans passer par Read.
  - [ ] Modifier les partials BbcMicroMachine et créer BbcMicroMachine.Compilation.cs : respecter les banques mémoire et invalider les traductions lors de leurs changements.
  - [ ] Modifier les tests Acorn existants : absence de cycles, d'acquittement et d'accès périphérique pendant TryPeekCode ; écritures automodifiantes et changements de banques/restauration.
- [ ] Moteur natif 6502/6502A
  - [ ] Créer les fichiers Mos.6502.Dynarec.<Fonction>.cs pour les architectures confirmées : réutiliser les descriptions d'instructions existantes, produire les opérations natives et gérer les blocs/code automodifiant.
  - [ ] Modifier Mos.6502.cs et les points d'entrée du séquenceur : sélection du mode, maintien de RDY/RESET/SYNC et des phases valides après interruption au milieu d'une instruction ; libération des ressources natives.
  - [ ] Modifier les tests 6502 existants : comparer registres, mémoire, cycles et signaux interpréteur/dynarec, instructions particulières et reprise interrompue.
- [ ] Moteur natif 6809
  - [ ] Créer les fichiers Motorola.6809.Dynarec.<Fonction>.cs pour les architectures confirmées : compilation des opérations et indicateurs sans appel systématique à Execute(opcode,page), réutilisation des descriptions existantes.
  - [ ] Modifier Motorola.6809.cs et les points d'entrée matériels : sélection du mode, maintien de MRDY/HALT/DMA/E/Q, exceptions et libération des ressources natives.
  - [ ] Modifier les tests 6809 existants : comparer registres, mémoire, cycles et signaux interpréteur/dynarec, préfixes et interruptions.
- [ ] Raccordement et mesures machine
  - [ ] Modifier le raccordement des CPU Acorn et les réglages existants : sélection explicite du mode sans modifier le comportement interpréteur par défaut.
  - [ ] Créer un banc temporaire dans artifacts/intel8271-machines/bench : sept configurations et variantes, lectures 8271 actives, preuve des données/cycles, Debug/Release × modes disponibles.
  - [ ] Créer les résultats sous artifacts/intel8271-machines/results et modifier docs/architecture/intel8271-machines.md : FPS, dispersion, timings CPU et limites.
  - [ ] Supprimer le banc temporaire et ses binaires ; conserver les résultats utiles.

## Contraintes utilisateur

Aucune lecture bus.Read pendant la compilation. Réutiliser les décodeurs existants, les méthodes de cycles matériels et l'infrastructure native commune. Les contrats seuls ne constituent pas deux moteurs fonctionnels. Les architectures natives à livrer font l'objet de la question en cours ; aucun choix arbitraire ne sera fait.




