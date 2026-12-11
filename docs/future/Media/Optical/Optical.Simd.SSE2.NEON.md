# SIMD optique — SSE2 et NEON à traiter ultérieurement

Demande utilisateur : prévoir les chemins SSE2 pour les anciens CPU x86/x64 et NEON pour ARM64, dans un lot distinct. Aucune implémentation dans la restructuration CD Saturn.

- [ ] SSE2 : ajouter et mesurer une variante du calcul ECC P pour les processeurs sans AVX2.
- [ ] NEON / ARM64 : ajouter et mesurer le chemin équivalent avec les intrinsics ARM appropriés.
- [ ] Conserver le repli scalaire ; la sélection actuelle AVX2/scalaire reste fonctionnelle et ne doit pas imposer AVX2.
- [ ] Comparer les secteurs octet par octet aux chemins existants et mesurer séparément puis ensemble, Debug/Release, temps et allocations sur le matériel concerné.

Ne pas extrapoler les gains d'AVX2 vers SSE2 ou NEON. Ce fichier consigne uniquement le travail futur demandé.