# Suivi d’exécution YM3438

Référence : audit joint cef6c139-3001-44c1-8a62-67432376d9fa, conservé dans `Ym3438-audit.md`. Suivre 1, 2, 3 puis 5 ; le tableau des priorités ne change pas cet ordre. Nomenclature `<chip>.<fonction>.<sous-fonction>`, fichiers et types. Pas de modification d’un autre composant pour compenser ses performances.

Un seul journal de travail : `artifacts/ym3438-validation.log`, résultats consolidés ici puis journal supprimé. Les seules DLL temporaires avant audit sont conservées dans `artifacts/ym3438-work/{Debug,Release}` jusqu’aux comparaisons jeu, puis retirées. Les sources ne sont jamais remplacées pour reconstruire une référence historique.

- [x] 0. Référence avant modification.
  - [x] Modifier le test existant `AudioMixingTests.cs` : scénarios YM3438 des huit algorithmes et quatre combinaisons de flags, PCM et état complets, reprises ; une seule méthode de mesure temporaire ciblée, coût par étape en Debug/Release.
  - [x] Copier les deux DLL Chips/Sega actuelles par build dans `artifacts/ym3438-work`, avant toute modification de production ; enregistrer la révision HEAD et les références locales.
  - [x] Modifier temporairement `AudioStateSourceTests.cs` : même ROM Sonic/Green Hill PAL et séquence de préparation que YM2612, moteur YM3438 activé ; créer `ym3438-reference.state` et sa capture/protocole à côté de la référence YM2612, sans la modifier. Conserver cette référence jouable.
  - [x] Mesurer les quatre modes avant audit, Debug/Release × interpréteur/dynarec natif 68000+Z80, cinq passages, même état, JIT chaud, 50 images fixes puis 200 mesurées en dix fenêtres ; enregistrer les résultats et signatures dans ce document.
- [x] 1. Architecture pure.
  - [x] Déplacer tables, état et déclarations de variante dans Constants/Models/Enums ; conserver provisoirement le nom privé ym3438_t jusqu’au point 3.1 pour ne pas créer un conflit avec la propriété State existante.
  - [x] Répartir toutes les méthodes dans les fichiers de l’audit : Generators (Envelope, Envelope.Ssg, Lfo, Phase), Registers (Registers, Registers.IO, Registers.Pins), Synthesis (Channel, Channel.Output, Operator), et services racine (Ym3438, Context, Configuration, Reset, Timing, Timers, Timers.A, Timers.B). Timers commun accueille l’accesseur public IRQ existant, sans créer de fichier vide.
  - [x] Actualiser les références au namespace racine dans SegaEmu et les tests, supprimer Instruction après répartition, indenter ; comparer les empreintes et coût du découpage sans changer les corps des méthodes.
- [x] 2. Corrections fonctionnelles.
  - [x] Modifier le constructeur Ym3438 pour appeler Reset ; retirer uniquement le reset d’initialisation redondant de EnsureFm et vérifier l’équivalence d’un constructeur à un reset explicite.
  - [x] Modifier ResetFm : effacer accumulateur, échantillons tenus et phase externes, sans changer l’avancement matériel. Contrôler une phase non nulle avant reset.
  - [x] Modifier Configure : refuser les bits hors Ym2612Mode/ReadMode avant mutation, conserver les quatre combinaisons valides ; compléter les contrôles existants.
- [x] 3. Optimisations prescrites, dans l’ordre.
  - [x] 3.1 Modifier l’état et tous les appels du pipeline : objet State unique, renommage ym3438_t → State et retrait de la propriété pointeur, accès directs chip.champ. Mesurer et comparer PCM/états.
  - [x] 3.2 Modifier PhaseCalcIncrement : accès directs pg_lfo_sh1/2 avec indice partagé ; mesurer et comparer.
  - [x] 3.3 Modifier EnvelopePrepare : accès direct eg_stephi avec indice partagé ; mesurer et comparer.
  - [x] 3.4 Modifier FMPrepare : feedbackIndex/algorithmIndex, accès directs fm_op1/fm_algorithm et réutilisation de prevslot ; mesurer et comparer.
  - [x] 3.5 Modifier OPN2_Clock/Clock : Span<short> direct, deux sorties indexées, même contrôle public de longueur ; mesurer et vérifier absence d’ArrayPointer.
  - [x] 3.6 Modifier OPN2_Clock : nextChannel commun aux trois lectures, dans les deux branches ; mesurer sans changer leur ordre.
  - [x] 3.7 Modifier SoundUnit et Context : quatre scalaires stéréo, phase 24 conservée ; sérialiser les deux sommes partielles dans les anciens short sans troncature et reconstruire seulement les cycles déjà accumulés. Contrôler les 24 phases, valeurs extrêmes représentables, compatibilité avec un lecteur historique et reprises PCM. Mesurer séparément le chemin intégré.
- [x] 4. Validation finale des composants.
  - [x] Exécuter uniquement les contrôles YM3438 ci-dessus, variantes/algorithmes/IO en attente/reset/flags/sauvegardes, Debug/Release ; compiler SegaEmu ciblé et vérifier le reset ainsi que les reprises machine avec YM3438.
- [x] 5. Mesures jeu et clôture.
  - [x] Rejouer les quatre modes Sonic après audit sur le même état ; comparer PCM complet, image, cycles et état architectural. Si la représentation des 48 short devient canonique, normaliser uniquement cette zone par ses sommes partielles démontrées équivalentes, sans ignorer d’autres octets.
  - [x] Consigner les FPS minimum/moyen/maximum, les cinq passages, médianes et écarts ainsi que les coûts locaux ; ne pas assimiler coût par étape et FPS machine.
  - [x] Retirer les mesures temporaires des tests existants et les DLL/journal de travail, conserver la scène et les contrôles de non-régression utiles. Vérifier diff, nomenclature, indentation et format historique ; aucun commit sans demande.

## Référence locale, avant production

HEAD `de26879e5`. Les 32 combinaisons (4 flags × 8 algorithmes), PCM non nul et reprise après écriture IO en attente, passent en Debug. Les empreintes PCM/état sont figées dans le test existant. Mesure : 5 × 65 536 étapes, tiering désactivé pour ce diagnostic local uniquement.

| Build | ns/étape, cinq passages | Médiane |
| --- | --- | --- |
| Debug avant | 4592,130 ; 4518,098 ; 4637,401 ; 4482,072 ; 4715,811 | 4592,130 |
| Release avant | 152,626 ; 166,235 ; 149,612 ; 190,918 ; 193,297 | 166.235 |

Scène YM3438 : préparation de 900 trames avec les mêmes entrées Sonic, capture Green Hill jouable vérifiée ; état, BMP et protocole conservés sous `artifacts/sessions/Sega/MegaDrive/SonicTheHedgehog`. Les fichiers YM2612 sont inchangés.

### Sonic Debug avant — journal consolidé

Ordre : natif, passage, FPS min/moy/max, cycles, échantillons stéréo, SHA256 PCM/image/état canonique.

```text
YM3438_GAME True 0 7,038722 7,234079 7,334717 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 1 7,025891 7,205940 7,353285 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 2 7,129284 7,245767 7,432281 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 3 7,180334 7,328941 7,484752 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 4 6,940413 7,163796 7,370314 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 0 6,480673 6,894146 7,186321 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 1 6,694415 7,143484 7,488614 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 2 7,122598 7,290678 7,473147 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 3 6,947530 7,199306 7,511483 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 4 6,785009 7,038376 7,274456 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
```

### Sonic Release avant — journal consolidé

```text
YM3438_GAME True 0 161,434442 177,696574 188,242381 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 1 163,315301 179,490178 187,835227 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 2 160,367820 183,149646 193,311985 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 3 152,211403 175,933324 190,426680 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 4 137,267794 163,260282 186,800491 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 0 152,893627 164,413341 178,855521 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 1 155,762148 169,263135 187,350822 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 2 142,517849 167,175856 189,524417 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 3 139,686752 161,639608 182,722158 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 4 173,475734 187,847594 201,982050 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
```

## Demande complémentaire — moteur indépendant de la variante matérielle

Demandée après le relevé des références ; elle ne change pas les réglages du banc déjà mesurés.

- [x] Séparer les options de restitution FM existantes.
  - [x] Conserver `ConfigurationContracts.cs` sans ajout de compatibilité : la détection matérielle existante suit modèle et révision. L’utilisateur a explicitement dispensé de la reprise des anciennes configurations.
  - [x] Modifier `OptionConstants.cs` et `ManagedCore.Options.cs` : exposer Sample/Cycle et Automatique/NMOS/CMOS dans Audio et appliquer le moteur sans forçage. `SettingsFunctions.cs` reste inchangé : son filtre de l’ancien identifiant ne masque pas les nouveaux. Aucun traitement des anciens choix.
  - [x] Modifier les ressources `Resources/*/Option.resx` : libellés/descriptions traduits par Argos ; noms invariants Sample, Cycle et puces dans `00-Base` seulement.
  - [x] Modifier `MachineIntegrationTests.cs` : vérifier les deux moteurs, les variantes forcées/automatiques, MD I VA4/VA7 et MD II VA0/VA2, sans migration des anciens choix ; exécuter uniquement ces contrôles, compilation SegaEmu ciblée. Pas de nouvelle mesure FPS pour le raccordement des options.

Validation du raccordement : build SegaEmu Debug ciblé réussi, 5 tests ciblés réussis (24 combinaisons moteur/variante/révision et quatre défauts, plus quatre descriptions de machines). Défaut moteur Sample, variante Auto ; MD1 VA7 et MD2 VA0 → CMOS, MD1 VA4 et MD2 VA2 → NMOS. Les variantes forcées ne changent pas le moteur. Aucun algorithme de synthèse modifié par ce raccordement, aucune mesure FPS supplémentaire.

### Découpage seul

Debug : 4453,514 ; 4381,654 ; 4445,706 ; 4432,608 ; 4563,582 ns/étape, médiane 4445,706 contre 4592,130 avant (−3,19 %, sans conclure à un gain structurel). Les 32 empreintes PCM/état sont inchangées.

Release découpage : 158,508 ; 146,877 ; 152,206 ; 159,172 ; 153,232 ns/étape, médiane 153,232. Les 32 empreintes restent identiques. La dispersion de la référence Release (149,612 à 193,297) interdit d’attribuer ce petit écart au déplacement des fichiers.

Corrections 2.1–2.3 : contrôles Debug réussis (constructeur/reset, 4 flags valides et 3 invalides sans mutation ; reset externe à phase 17 ; les 32 scénarios PCM/états sont préservés).

3.1 Debug : 676,630 ; 704,091 ; 706,798 ; 709,589 ; 650,815 ns/étape ; médiane 704.091. PCM/états de référence inchangés.

3.1 Release : 80,626 ; 108,606 ; 74,866 ; 94,556 ; 86,838 ns/étape ; médiane 86.838. PCM/états de référence inchangés.

3.2 Debug : 727,065 ; 726,598 ; 683,868 ; 787,444 ; 683,917 ns/etape ; mediane 726.598. PCM/etats de reference inchanges.

3.2 Release : 74,229 ; 80,743 ; 72,951 ; 74,300 ; 80,922 ns/etape ; mediane 74.3. PCM/etats de reference inchanges.

3.2 : baisse du coût Release (86,838 → 74,300), différence Debug de +3,20 % dans les plages de dispersion qui se recouvrent ; aucun gain Debug revendiqué.

3.3 Debug : 556,393 ; 554,968 ; 674,940 ; 584,198 ; 564,938 ns/etape ; mediane 564.938. PCM/etats de reference inchanges.

3.3 Release : 126,726 ; 89,227 ; 77,994 ; 81,496 ; 105,400 ns/etape ; mediane 89.227. PCM/etats de reference inchanges.

Validation de la mesure Release 3.3 : les lots de 65 536 étapes ne durent qu’environ 5–10 ms après suppression des pointeurs. Avant de conclure sur leur dispersion, augmenter uniquement le lot temporaire à 1 048 576 étapes et répéter la comparaison 3.2/3.3. Aucune modification des critères fonctionnels.
- [x] Stabiliser la mesure locale Release.
  - [x] Modifier `AudioMixingTests.cs`, mesure temporaire uniquement : 1 048 576 étapes par lot.
  - [x] Mesurer le code 3.3 puis retirer provisoirement sa seule substitution dans `Ym3438.Envelope.cs`, mesurer 3.2, rétablir 3.3 et conserver uniquement si aucun surcoût significatif reproductible n’est confirmé. Consigner les deux lots dans ce suivi.

3.3 Release, lot long initial : 78,506 ; 76,538 ; 76,318 ; 96,414 ; 85,403 ns/étape (médiane 78,506).

3.2 Release, lot long : 79,939 ; 78,301 ; 80,853 ; 77,633 ; 79,076 ns/étape (médiane 79,076).

3.3 Release rétabli, lot long : 86,647 ; 89,776 ; 95,301 ; 83,831 ; 91,596 (médiane 89,776). Le même code 3.3 avait donné 78,506. Différence non isolée de la dispersion ; aucun gain Release revendiqué pour cette substitution. Le gain Debug reste net.

3.4 (lots longs) Debug : 546,451 ; 533,528 ; 559,405 ; 552,546 ; 543,388 ns/etape ; mediane 546.451. PCM/etats de reference inchanges.

3.4 (lots longs) Release : 75,788 ; 77,975 ; 74,109 ; 75,320 ; 74,742 ns/etape ; mediane 75.32. PCM/etats de reference inchanges.

3.5 (lots longs) Debug : 455,496 ; 484,090 ; 478,203 ; 483,240 ; 519,984 ns/etape ; mediane 483.24. PCM/etats de reference inchanges.

3.5 (lots longs) Release : 75,312 ; 82,753 ; 74,567 ; 73,670 ; 75,105 ns/etape ; mediane 75.105. PCM/etats de reference inchanges.

3.6 (lots longs) Debug : 452,532 ; 462,027 ; 516,124 ; 573,998 ; 591,076 ns/etape ; mediane 516.124. PCM/etats de reference inchanges.

3.6 (lots longs) Release : 76,889 ; 79,212 ; 86,405 ; 74,467 ; 77,748 ns/etape ; mediane 77.748. PCM/etats de reference inchanges.

3.6 : écarts +6,80 % Debug et +3,52 % Release contre 3.5, plages recouvrantes et variation dans les lots ; aucun gain individuel revendiqué pour cette factorisation.

Accumulation avant 3.7 Debug : 471,767 ; 589,306 ; 543,961 ; 574,720 ; 496,206 ns/etape ; mediane 543.961 ; PCM 39554577A15A65C06544382D4A986B42A79FCD64039A52136BB5ECC902099BA5

Accumulation avant 3.7 Release : 75,955 ; 82,093 ; 80,340 ; 98,891 ; 110,690 ns/etape ; mediane 82.093 ; PCM 39554577A15A65C06544382D4A986B42A79FCD64039A52136BB5ECC902099BA5

Accumulation apres 3.7 Debug : 465,042 ; 501,174 ; 496,405 ; 499,414 ; 509,238 ns/etape ; mediane 499.414 ; PCM 39554577A15A65C06544382D4A986B42A79FCD64039A52136BB5ECC902099BA5

Accumulation apres 3.7 Release : 77,484 ; 76,680 ; 76,500 ; 83,282 ; 82,758 ns/etape ; mediane 77.484 ; PCM 39554577A15A65C06544382D4A986B42A79FCD64039A52136BB5ECC902099BA5

Validation 3.7 Debug/Release : 48 cas de phase/polarité, lecture des contextes historiques, absence de troncature des sommes, PCM de 96 étapes identique au lecteur historique et à la reprise canonique ; reset externe également validé. La différence de représentation des short est maintenant expliquée et prouvée, pas ignorée arbitrairement.

## Consolidation des timings et validation finale

Les premiers lots Release étant très courts, la comparaison finale doit employer exactement le même lot long pour le binaire d’origine conservé et le code actuel.
- [x] Consolider le coût intrinsèque à protocole identique.
  - [x] Modifier seulement la mesure temporaire de `AudioMixingTests.cs` : même programmation et appels via les mêmes délégués typés pour la DLL d’origine et la DLL actuelle, 1 048 576 étapes, cinq passages, PCM complet. Charger la DLL d’origine dans un contexte collectible libéré en finally, sans remplacer de source ni de DLL du worktree.
  - [x] Mesurer Debug/Release avant/après, enregistrer les médianes et empreintes ; exécuter les contrôles fonctionnels YM3438 finaux. Retirer cette adaptation avec les mesures temporaires lors de la clôture.

Final local Debug avant : 4574,806 ; 4446,948 ; 4667,205 ; 4523,569 ; 4486,910 ns/etape ; mediane 4523.569 ; PCM DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4

Final local Debug apres : 459,355 ; 470,521 ; 479,649 ; 477,783 ; 510,113 ns/etape ; mediane 477.783 ; PCM DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4

Final local Release avant : 158,175 ; 155,305 ; 154,313 ; 158,395 ; 153,959 ns/etape ; mediane 155.305 ; PCM DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4

Final local Release apres : 84,147 ; 80,926 ; 77,156 ; 77,981 ; 80,436 ns/etape ; mediane 80.436 ; PCM DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4

Validation finale du cœur : 32 scénarios PCM/état (8 algorithmes × 4 flags), reprise IO en attente, constructeur/reset, flags invalides sans mutation et tampon court, Debug/Release réussis. Reprise/format externe : 48 scénarios phase/polarité, reset et PCM intégré réussis dans les deux builds. Les tests d’options restent valides : aucun changement de leur raccordement depuis leur exécution.

Comparaison finale locale, 5 × 1 048 576 étapes après chauffe fixe, tiering désactivé :

| Build | Avant (ns/étape) | Après (ns/étape) | Réduction du coût |
| --- | ---: | ---: | ---: |
| Debug | 4523,569 | 477,783 | 89,44 % |
| Release | 155,305 | 80,436 | 48,21 % |

Même programme, variantes CMOS, six canaux, algorithme 7, LFO/SSG ; mêmes délégués typés, aucune réflexion dans la boucle mesurée. SHA256 PCM identique : `DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4`. Les timings intermédiaires précédents ont parfois des lots plus courts : ils ne sont pas confondus avec ce comparatif final à protocole identique. L’amélioration globale est démontrée ; les écarts minuscules de certaines factorisations ne sont pas présentés comme des gains isolés.

### Sonic Debug après — journal consolidé

```text
YM3438_GAME True 0 27,997872 29,159161 30,995887 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 1 29,035608 30,213307 31,545005 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 2 27,142482 29,863745 31,573301 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 3 29,450982 30,605717 31,546060 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 4 29,234159 30,268298 31,007569 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 0 24,688298 26,407110 28,436772 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 1 26,257525 27,171686 28,573453 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 2 24,810781 26,335007 27,968773 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 3 25,614032 26,667119 27,620853 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 4 21,697158 24,556648 28,058814 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
```

### Sonic Release après — journal consolidé

```text
YM3438_GAME True 0 294,311546 329,179527 347,291560 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 1 329,124381 340,666405 361,806936 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 2 225,904975 311,107018 365,645419 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 3 221,767845 260,799512 313,192449 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME True 4 246,944677 274,841667 344,155297 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 0 195,574539 256,471612 348,350127 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 1 332,138189 351,136788 367,752517 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 2 276,699801 324,436053 361,950333 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 3 276,182059 334,647438 364,087170 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
YM3438_GAME False 4 337,278366 352,421976 360,346076 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC
```

## Bilan Sonic — YM3438 Cycle exclusivement

Machine SegaEmu complète, sans interface RML, Green Hill PAL 49,701 Hz. Même état et mêmes entrées, 50 images de chauffe, 200 mesurées en dix fenêtres de vingt, cinq passages ; médiane des FPS moyens. Min/max : fenêtres du passage médian. Le tiering est normal pour ces essais machine.

| Mode | Avant min / médiane / max | Après min / médiane / max | Écart des médianes |
| --- | ---: | ---: | ---: |
| Debug interpréteur | 6,694 / 7,143 / 7,489 | 24,688 / 26,407 / 28,437 | +269,67 % |
| Debug dynarec x64 | 7,039 / 7,234 / 7,335 | 29,036 / 30,213 / 31,545 | +317,65 % |
| Release interpréteur | 142,518 / 167,176 / 189,524 | 276,182 / 334,647 / 364,087 | +100,18 % |
| Release dynarec x64 | 161,434 / 177,697 / 188,242 | 225,905 / 311,107 / 365,645 | +75,08 % |

Tous les passages avant/après ont 214 092 000 cycles et 177 460 échantillons stéréo, SHA256 PCM `874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766`, image `0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C`, état canonique `E909D88F9CC45D872ACCAAB164C4177AC295253DDFBBDDB36432488C5F30F7BC`. Les octets de représentation de l’accumulateur peuvent différer ; leur équivalence est démontrée par les contrôles de phase et par la continuité PCM. La comparaison d’état normalise uniquement ces 96 octets par leurs sommes partielles, sans ignorer d’autre champ.

La dispersion Release est large dans certains passages : les pourcentages machine sont ceux des médianes observées, sans prétendre à une précision causale au centième. Tous les passages après restent plus rapides que ceux d’avant. Aucun changement de CPU, scheduler ou rendu n’a été ajouté pour poursuivre ces gains. Le Debug Cycle reste sous la cadence PAL. Les chiffres YM2612 Sample du précédent audit ne sont pas utilisés comme référence YM3438.

Clôture : instruments temporaires retirés des deux fichiers de tests existants ; quatre DLL de comparaison et journal de travail supprimés. Les résultats utiles sont consolidés ici, les scènes YM2612 et YM3438 restent conservées. Les contrôles permanents ne dépendent d’aucun fichier ROM ni d’aucune DLL historique externe. Aucun algorithme hors YM3438 et son accumulation SegaEmu n’a été modifié. Audit original conservé intégralement. Diff sans erreur d’espacement, 21 fichiers YM3438 dans l’arborescence prescrite, aucune référence restante à ArrayPointer/Instruction. Aucune nouvelle compilation générale après nettoyage ; les sources de production n’ont reçu que le formatage après leurs validations. Aucun commit effectué.

## Complément après revue de be2c34fc9

- [x] Traiter les deux remarques sans autre changement.
  - [x] Consigner ici la vérification de l’API : `ReadIrqPin()` est déjà publique dans `Services/Ym3438.Timers.cs`, membre de la classe partial Ym3438. Aucune restauration ni duplication n’est nécessaire.
  - [x] Modifier `AudioMixingTests.cs` : appeler `ReadIrqPin()` dans le contrôle de reset existant ; ajouter une seule mesure temporaire ciblée pour établir le coût avant/après, puis retirer cette mesure.
  - [x] Modifier `Services/Ym3438.Timing.cs` : remplacer uniquement l’affectation finale de channel par `(uint)nextChannel`. Vérifier les empreintes PCM/états existantes et mesurer Debug/Release à protocole identique ; annuler uniquement cette substitution si une régression significative se confirme.
  - [x] Enregistrer les résultats ici, supprimer la méthode et le journal temporaires, vérifier le diff ; aucun benchmark machine ni compilation générale.

NextChannel avant Debug : 561,216 ; 586,851 ; 594,326 ; 558,180 ; 532,980 ns/étape ; médiane 561.216

NextChannel avant Release : 110,893 ; 101,366 ; 93,891 ; 88,016 ; 92,147 ns/étape ; médiane 93.891

NextChannel après Debug : 473,098 ; 513,178 ; 513,264 ; 537,790 ; 538,021 ns/étape ; médiane 513.264

NextChannel après Release : 82,255 ; 88,964 ; 83,115 ; 76,684 ; 79,409 ns/étape ; médiane 82.255

Contrôles du complément : les 32 scénarios PCM/état et les reprises IO restent identiques, l’appel public ReadIrqPin compile et retourne zéro après reset, les validations de flags/tampon passent en Debug et Release. Mesure : 5 × 1 048 576 étapes, même programme, chauffe fixe, tiering désactivé ; le PCM complet conserve SHA256 `DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4`.

| Build | Avant (ns/étape) | Après (ns/étape) | Écart observé |
| --- | ---: | ---: | ---: |
| Debug | 561,216 | 513,264 | −8,54 % |
| Release | 93,891 | 82,255 | −12,39 % |

Ces écarts observés ne sont pas attribués intégralement au calcul supprimé : les plages des lots se recouvrent légèrement et une dispersion de charge/fréquence était déjà présente. Aucune régression significative confirmée ; substitution demandée conservée. Le canal reste normalisé par Reset/Restore et aucun appel du pipeline ne le modifie avant l’affectation finale. L’équivalence est `(c + 1) % 24 % 6 == ((c % 6) + 1) % 6` pour les 24 phases valides. Aucun changement de cycles, d’ordre du pipeline ni d’autre registre.

Méthode de mesure et journal temporaires supprimés après consolidation. Seul l’appel ReadIrqPin utile au test existant est conservé. Aucun benchmark machine, aucune compilation générale, aucun commit pour ce complément.

## OutputChannelOrder — tableau statique (après 2ae136622)

- [x] Appliquer uniquement la substitution proposée et mesurer son effet.
  - [x] Modifier temporairement `AudioMixingTests.cs` : mesurer 5 × 1 048 576 étapes YM3438, même état initial, Debug/Release, PCM complet ; réutiliser les contrôles fonctionnels existants.
  - [x] Modifier temporairement `AudioStateSourceTests.cs` : une méthode par lancement parcourt interpréteur puis dynarec x64, sur la scène Sonic Cycle CMOS conservée, PAL commun, 3 s de chauffe JIT, 50 images de chauffe et 200 mesurées en dix fenêtres, cinq passages ; enregistrer immédiatement chaque résultat et ses signatures.
  - [x] Consigner ici les références avant en Debug et Release, sans utiliser les 144 mesures comme substitut à une comparaison avant/après identique.
  - [x] Modifier uniquement `Services/Ym3438.cs` : `private static readonly int[] OutputChannelOrder = [1, 5, 3, 0, 4, 2];` à la place de la propriété ReadOnlySpan ; conserver les valeurs et tous les autres chemins.
  - [x] Mesurer après avec les mêmes protocoles et comparer les 32 scénarios PCM/état, ainsi que PCM/images/cycles/échantillons/états bruts de Sonic ; consigner les résultats et la dispersion, sans attribuer arbitrairement les 16,43 ms globaux à la FM seule.
  - [x] Retirer les mesures, sources et journaux temporaires ; conserver les preuves consolidées ici, sans compilation générale ni nouvelle campagne des 144 configurations. Aucun commit sans demande.

### Tableau de canaux — références avant


Debug, avant (ns/étape ; jeu : natif, passage, FPS min/moy/max, cycles, échantillons, SHA256 PCM/image/état brut) :

```text
TABLE_LOCAL 0 501,206 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 1 558,243 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 2 562,106 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 3 546,052 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 4 538,262 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_GAME False 0 19,166321 24,431324 27,758305 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 1 25,728251 27,049960 28,493576 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 2 21,450985 25,551197 28,086732 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 3 24,670896 27,146705 28,912384 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 4 23,692842 25,848093 28,178488 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 0 27,526567 30,837554 32,066236 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 1 22,927816 27,876843 31,822851 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 2 26,152850 30,436353 33,788156 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 3 26,957244 30,102995 32,768959 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 4 30,590984 32,722368 34,056384 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
```

Release, avant (ns/étape ; jeu : natif, passage, FPS min/moy/max, cycles, échantillons, SHA256 PCM/image/état brut) :

```text
TABLE_LOCAL 0 86,600 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 1 79,660 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 2 74,426 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 3 80,948 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 4 78,881 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_GAME False 0 249,014835 281,929662 322,928053 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 1 222,502823 290,090045 329,137380 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 2 206,869516 254,197952 312,160525 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 3 218,604321 248,922663 292,314326 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 4 243,362293 274,442162 307,589147 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 0 238,630167 265,777835 296,640399 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 1 231,113412 280,606722 313,132135 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 2 286,611379 299,697126 314,882281 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 3 228,517368 263,657074 309,787424 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 4 235,077293 275,485243 302,359614 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
```

Validation complémentaire bornée : le premier lot Release natif passe de 275,485 à 257,983 FPS, avec recouvrement des plages (avant 263,657–299,697 ; après 244,162–287,038). Avant de conclure à une régression, rejouer uniquement Release natif dans l’ordre inverse des deux premières versions : candidat déjà mesuré, référence restaurée, puis candidat rétabli. Aucun autre composant ni protocole modifié.
- [x] Contrôle Release natif de la dispersion.
  - [x] Modifier seulement la mesure temporaire de `AudioStateSourceTests.cs` pour sélectionner le natif par paramètre d’environnement ; restaurer provisoirement la propriété ReadOnlySpan dans `Ym3438.cs`, compiler Chips Release ciblé et relever cinq passages natifs.
  - [x] Rétablir exactement le tableau statique dans `Ym3438.cs` et relever les mêmes cinq passages ; consigner les résultats et ne conserver aucune régression confirmée.

Le contrôle supplémentaire reste dispersé : référence 369,776 FPS, candidat 316,735 FPS, tandis que leurs premiers lots étaient respectivement 275,485 et 257,983. Dernier contrôle borné dans le sens candidat → référence, sans autre modification, afin de ne pas confondre code et dérive temporelle.
- [x] Répéter uniquement la référence Release native après le candidat, puis terminer la décision et remettre le code/les assemblies en accord avec la version conservée ; aucune autre recherche.

### Tableau de canaux — résultats après et contrôles natifs


Debug, après :

```text
TABLE_LOCAL 0 343,233 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 1 339,523 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 2 363,208 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 3 402,540 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 4 339,657 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_GAME False 0 26,188297 30,251172 31,238847 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 1 26,032989 29,171025 30,783666 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 2 27,275094 29,564494 30,453749 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 3 27,660115 29,912532 31,278869 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 4 21,797420 25,927154 29,185794 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 0 26,977723 30,690599 33,246079 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 1 26,621857 28,458220 29,985520 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 2 27,709305 29,574502 32,137998 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 3 27,413423 29,278454 31,254053 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 4 29,351542 31,757551 33,189396 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
```

Release, après :

```text
TABLE_LOCAL 0 74,340 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 1 95,689 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 2 87,870 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 3 79,079 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 4 77,660 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_GAME False 0 220,939789 280,197478 324,061922 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 1 231,774956 277,470287 298,896028 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 2 247,258521 275,581128 315,407167 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 3 223,071629 259,636237 308,116086 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 4 259,468323 282,982694 326,194033 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 0 203,538103 244,161548 264,669996 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 1 231,535078 251,441451 281,276150 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 2 232,342007 257,982661 302,331733 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 3 255,944962 287,037694 319,103956 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 4 263,241716 286,453376 320,328529 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
```

Contrôle Release natif before :

```text
TABLE_GAME True 0 333,531785 369,775990 398,498458 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 1 344,832937 377,813863 397,242344 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 2 342,322728 373,642859 393,696137 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 3 242,843700 314,140155 381,083764 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 4 317,107472 347,306034 365,090752 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
```

Contrôle Release natif after :

```text
TABLE_GAME True 0 277,944158 316,735295 342,559605 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 1 275,405845 331,677764 356,557085 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 2 338,516014 360,357439 371,775544 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 3 264,878911 310,935702 366,868138 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 4 241,369531 295,395188 351,146405 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
```

Contrôle Release natif last-reference :

```text
TABLE_GAME True 0 331,247578 357,335244 375,217626 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 1 270,284880 337,128672 362,190893 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 2 277,182605 299,403394 343,062000 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 3 302,451521 334,809228 364,604222 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 4 302,180991 334,069790 370,286027 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
```

Tableau statique : coût local médian Debug 546,052 → 343,233 ns/étape (−37,14 %), Release 79,660 → 79,079 (−0,73 %, dans la dispersion). Les 32 références PCM/état sont préservées.

Sonic Cycle CMOS, médianes initiales : Debug interpréteur 25,848 → 29,564 FPS ; Debug natif 30,436 → 29,575 ; Release interpréteur 274,442 → 277,470 ; Release natif 275,485 → 257,983. Les baisses natives observées sont explicitement conservées ici.

Contrôle natif : la même référence seule varie de 275,485 à 369,776 puis 334,809 FPS, tandis que le candidat varie de 257,983 à 316,735. Plages fortement recouvrantes (dernier candidat 295,395–360,357, dernière référence 299,403–357,335). Ce relevé ne permet pas d’attribuer causalement les écarts natifs à la table ; aucun gain FPS natif revendiqué. La substitution demandée est conservée pour son gain intrinsèque Debug net, sans prétendre avoir supprimé les 16,43 ms/image tous appelants de CreateSpan.

PCM local complet inchangé et PCM/image/cycles/échantillons/état brut identiques sur tous les passages machine, contrôles inclus. Les références du relevé 144 configurations restent intactes.

## Trois optimisations supplémentaires demandées — mesures séparées

- [x] Traiter les trois modifications dans l’ordre, puis valider Sonic. Le Z80 est explicitement exclu de la suite par l’utilisateur.
  - [x] Modifier `Services/Ym3438.cs`, Clock uniquement : lire le volume une fois et éviter les deux multiplications/divisions à 100 %. Ajouter dans le test existant AudioMixingTests un contrôle utile des six volumes et du maintien de l’état matériel. Mesurer Debug/Release contre le tableau statique seul.
  - [x] Modifier `Services/Ym3438.Timing.cs` : replis conditionnels des compteurs channel/cycles, sans autre calcul ; comparer séparément les coûts et les empreintes avec l’étape précédente.
  - [x] Modifier uniquement les rotations `(cycles + constante) % 24` des cinq fichiers listés Operator, Phase, Envelope, Envelope.Ssg, Channel lorsqu’elles existent ; une seule soustraction puisque cycles ∈ [0,23] et constante < 24 ; mesurer séparément et retirer uniquement un candidat défavorable confirmé.
  - [x] Modifier ce suivi avec les trois comparatifs locaux et la validation PCM/états ; rejouer Sonic Cycle dans les quatre modes avec la même scène et le même protocole final, sans repartir sur 144 configurations.
  - [x] Supprimer les seules mesures temporaires de tests et leurs journaux après consolidation, garder le contrôle non-régression utile des volumes. Aucun build global. Aucun travail sur le Z80 dans ce lot.

Les premiers lots séparés de l’optimisation 1 sont dispersés : Debug médian 388,383 ns/étape contre 343,233 pour la table seule, Release 82,772 contre 79,079. Avant toute décision, comparaison appariée dans le même processus pour les trois candidats, afin de réduire le biais entre processus et la dérive de charge ; aucune nouvelle modification de production.
- [x] Stabiliser les trois comparaisons locales appariées.
  - [x] Créer uniquement les DLL temporaires avant/après de chaque étape sous `artifacts/ym3438-paired/<étape>/<Build>/`, à partir des sources exactes, et ajouter une méthode temporaire de mesure dans `AudioMixingTests.cs` : mêmes délégués typés, contextes de chargement libérés en finally, même PCM et état de départ, cinq tours A/B/B/A dans un seul processus.
  - [x] Enregistrer chaque décision ici et supprimer ces DLL/méthodes avec les autres instruments en fin de lot. Les tests fonctionnels existants restent la référence de fidélité ; aucune nouvelle abstraction de production.

Optimisation 1 appariée Debug : avant 372.18399999999997 ; après 359.828 ns/étape ; écart -3.32 %
```text
PAIR_COST 0 0 371,609
PAIR_COST 1 0 359,419
PAIR_COST 1 0 367,428
PAIR_COST 0 0 366,123
PAIR_COST 0 1 363,101
PAIR_COST 1 1 357,577
PAIR_COST 1 1 380,224
PAIR_COST 0 1 408,908
PAIR_COST 0 2 415,799
PAIR_COST 1 2 387,292
PAIR_COST 1 2 360,237
PAIR_COST 0 2 390,537
PAIR_COST 0 3 347,662
PAIR_COST 1 3 351,210
PAIR_COST 1 3 348,959
PAIR_COST 0 3 372,759
PAIR_COST 0 4 385,553
PAIR_COST 1 4 378,089
PAIR_COST 1 4 350,627
PAIR_COST 0 4 360,943
```

Optimisation 1 appariée Release : avant 98.863 ; après 89.03800000000001 ns/étape ; écart -9.94 %
```text
PAIR_COST 0 0 102,685
PAIR_COST 1 0 88,805
PAIR_COST 1 0 85,830
PAIR_COST 0 0 97,117
PAIR_COST 0 1 97,251
PAIR_COST 1 1 84,882
PAIR_COST 1 1 83,168
PAIR_COST 0 1 93,560
PAIR_COST 0 2 96,817
PAIR_COST 1 2 89,271
PAIR_COST 1 2 91,450
PAIR_COST 0 2 100,914
PAIR_COST 0 3 99,523
PAIR_COST 1 3 95,671
PAIR_COST 1 3 86,601
PAIR_COST 0 3 102,386
PAIR_COST 0 4 115,402
PAIR_COST 1 4 115,408
PAIR_COST 1 4 96,956
PAIR_COST 0 4 98,203
```

Décision optimisation 1 : conservée après comparaison appariée. Le contrôle des six volumes 0/50/100/150/200/75 préserve le routage et l’état matériel, en plus des 32 références existantes.

Optimisation 2 appariée Debug : avant 389.9165 ; après 395.4155 ns/étape ; écart 1.41 %
```text
PAIR_COST 0 0 425,403
PAIR_COST 1 0 449,033
PAIR_COST 1 0 408,131
PAIR_COST 0 0 403,337
PAIR_COST 0 1 387,304
PAIR_COST 1 1 384,693
PAIR_COST 1 1 357,013
PAIR_COST 0 1 345,470
PAIR_COST 0 2 352,031
PAIR_COST 1 2 356,993
PAIR_COST 1 2 394,067
PAIR_COST 0 2 392,529
PAIR_COST 0 3 402,819
PAIR_COST 1 3 410,090
PAIR_COST 1 3 396,764
PAIR_COST 0 3 384,503
PAIR_COST 0 4 372,540
PAIR_COST 1 4 385,133
PAIR_COST 1 4 435,890
PAIR_COST 0 4 418,788
```

Optimisation 2 appariée Release : avant 95.509 ; après 101.726 ns/étape ; écart 6.51 %
```text
PAIR_COST 0 0 90,862
PAIR_COST 1 0 85,824
PAIR_COST 1 0 90,920
PAIR_COST 0 0 93,626
PAIR_COST 0 1 103,797
PAIR_COST 1 1 92,739
PAIR_COST 1 1 93,084
PAIR_COST 0 1 89,133
PAIR_COST 0 2 94,974
PAIR_COST 1 2 110,251
PAIR_COST 1 2 111,998
PAIR_COST 0 2 92,673
PAIR_COST 0 3 107,076
PAIR_COST 1 3 97,686
PAIR_COST 1 3 107,272
PAIR_COST 0 3 96,044
PAIR_COST 0 4 99,580
PAIR_COST 1 4 121,874
PAIR_COST 1 4 105,766
PAIR_COST 0 4 104,264
```

Décision optimisation 2 : retirée, absence de bénéfice. Les cinq comparaisons par tour Debug donnent +3,43 / +1,22 / +0,87 / +2,48 / +3,75 % de coût. Release est irrégulier (−4,20 / −3,68 / +18,44 / +0,90 / +11,67 %) et sa médiane globale augmente de 6,51 %. Les deux expressions originales de modulo sont rétablies, sans supprimer la réutilisation antérieure de nextChannel.

Optimisation 3 : 3 rotations dans Operator, 2 dans Phase, 2 dans Envelope, 1 dans Channel. Aucun calcul correspondant dans Envelope.Ssg : fichier laissé intact. Toutes les valeurs ajoutées sont inférieures à 24 ; une seule soustraction suffit avec cycles normalisé.

Optimisation 3 appariée Debug : avant 352.0375 ; après 359.1785 ns/étape ; écart 2.03 %
```text
PAIR_COST 0 0 403,351
PAIR_COST 1 0 369,987
PAIR_COST 1 0 347,811
PAIR_COST 0 0 342,031
PAIR_COST 0 1 331,183
PAIR_COST 1 1 368,990
PAIR_COST 1 1 332,371
PAIR_COST 0 1 352,582
PAIR_COST 0 2 328,746
PAIR_COST 1 2 356,897
PAIR_COST 1 2 375,691
PAIR_COST 0 2 344,763
PAIR_COST 0 3 351,493
PAIR_COST 1 3 348,252
PAIR_COST 1 3 346,716
PAIR_COST 0 3 432,902
PAIR_COST 0 4 375,512
PAIR_COST 1 4 361,460
PAIR_COST 1 4 378,036
PAIR_COST 0 4 384,118
```

Optimisation 3 appariée Release : avant 110.4785 ; après 109.42150000000001 ns/étape ; écart -0.96 %
```text
PAIR_COST 0 0 109,154
PAIR_COST 1 0 100,766
PAIR_COST 1 0 106,150
PAIR_COST 0 0 106,124
PAIR_COST 0 1 103,381
PAIR_COST 1 1 105,260
PAIR_COST 1 1 154,247
PAIR_COST 0 1 109,363
PAIR_COST 0 2 117,051
PAIR_COST 1 2 106,792
PAIR_COST 1 2 115,633
PAIR_COST 0 2 128,155
PAIR_COST 0 3 136,697
PAIR_COST 1 3 124,829
PAIR_COST 1 3 112,051
PAIR_COST 0 3 109,924
PAIR_COST 0 4 111,033
PAIR_COST 1 4 106,274
PAIR_COST 1 4 127,140
PAIR_COST 0 4 123,145
```

Décision optimisation 3 : retirée. Debug +2,03 % de coût ; Release −0,96 %, sans gain significatif permettant de justifier la complexification et la perte Debug. Les huit expressions modulo d’origine sont rétablies. Seule l’optimisation 1 est conservée parmi les trois candidats supplémentaires. Le tableau statique reste conservé séparément pour son gain local Debug établi.

### Résultat final conservé — tableau statique et Clock optimisé, compteurs/modulos originaux


Debug, final :

```text
TABLE_LOCAL 0 355,005 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 1 348,926 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 2 351,079 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 3 360,687 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 4 367,102 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_GAME False 0 22,992457 24,935682 28,030311 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 1 22,988537 24,721288 25,923509 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 2 22,733168 24,756350 26,985116 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 3 24,749921 26,151955 27,964945 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 4 26,137631 26,819431 28,099655 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 0 30,320520 31,737924 33,166632 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 1 31,495631 32,618726 33,563658 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 2 30,345882 32,474107 33,622306 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 3 27,758821 30,973509 33,324980 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 4 30,224118 31,655947 33,653921 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
```

Release, final :

```text
TABLE_LOCAL 0 79,317 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 1 84,645 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 2 88,767 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 3 75,652 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_LOCAL 4 75,778 DA32D982FC1896CF82E2742EF5B7670518A55AB90136F29BC7039AEC0C364FA4
TABLE_GAME False 0 248,546315 317,803293 379,012559 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 1 286,470158 356,057518 381,869595 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 2 356,223038 381,568560 392,808463 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 3 348,391390 378,950943 394,061493 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME False 4 369,808125 382,365093 394,511555 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 0 240,120252 319,641643 377,095235 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 1 250,207359 313,716189 366,433249 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 2 312,346267 337,856557 385,389870 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 3 318,187603 352,340022 384,082839 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
TABLE_GAME True 4 327,601937 369,514124 385,616504 214092000 177460 874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766 0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C 32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A
```

| Build | Avant direct (ns/étape) | Final direct (ns/étape) | Écart |
| --- | ---: | ---: | ---: |
| Debug | 546.052 | 355.005 | -34.99 % |
| Release | 79.660 | 79.317 | -0.43 % |

Comparaison appariée isolée des trois candidats (ns/étape, contextes collectibles et mêmes délégués ; ne pas additionner ces pourcentages aux mesures directes) :

| Candidat | Debug avant → après | Release avant → après | Décision |
| --- | ---: | ---: | --- |
| Clock / volume 100 | 372,184 → 359,828 (−3,32 %) | 98,863 → 89,038 (−9,94 %) | Conservé |
| Compteurs cycliques | 389,917 → 395,416 (+1,41 %) | 95,509 → 101,726 (+6,51 %) | Retiré |
| Huit rotations de slots | 352,038 → 359,179 (+2,03 %) | 110,479 → 109,422 (−0,96 %) | Retiré : perte Debug, gain Release négligeable |

| Sonic Cycle CMOS | Avant min / médiane / max | Final min / médiane / max | Écart observé |
| --- | ---: | ---: | ---: |
| Debug interpréteur | 23.693 / 25.848 / 28.178 | 22.992 / 24.936 / 28.030 | -3.53 % |
| Debug natif x64 | 26.153 / 30.436 / 33.788 | 30.321 / 31.738 / 33.167 | +4.28 % |
| Release interpréteur | 243.362 / 274.442 / 307.589 | 348.391 / 378.951 / 394.061 | +38.08 % |
| Release natif x64 | 235.077 / 275.485 / 302.360 | 312.346 / 337.857 / 385.390 | +22.64 % |

Validation : 32 scénarios algorithmes/flags inchangés ; routage de six volumes 0/50/100/150/200/75 et état matériel vérifiés en Debug et Release ; comparaisons A/B/B/A avec PCM complet et état final identiques. Tous les passages Sonic conservent 214 092 000 cycles, 177 460 échantillons stéréo, PCM `874F44A78926033CD010BBB144D0C64826896862AE98482BEC2E0A6C64008766`, image `0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C`, état brut `32B8E5CC1E60E37BDD17EA0BFD070EC6881840BE17BAB35230BC189DBE34926A`. Aucune normalisation ni exclusion d’octets n’est nécessaire dans cette comparaison.

Le coût direct final du YM3438 diminue de 34,99 % en Debug et est pratiquement neutre en Release (−0,43 %, dans la dispersion). Les écarts FPS globaux, positifs comme négatifs, sont publiés sans les attribuer entièrement à ces seules modifications ; les fortes variations de la référence et les plages recouvrantes ne permettent pas cette conclusion. Aucun réglage d’un autre composant n’a été utilisé pour compenser les résultats. Les 16,43 ms/image de CreateSpan du précédent profil restent une mesure historique tous appelants, pas un gain mesuré intégralement supprimé ici.

Le Z80 est exclu de la suite conformément à la correction explicite de l’utilisateur. Seuls OutputChannelOrder et Clock sont modifiés en production ; aucun changement conservé dans les compteurs ou les quatre fichiers de rotations. Les profils et les 144 références historiques ne sont pas modifiés.

Clôture du complément : toutes les mesures, délégués et sources temporaires ainsi que les DLL/logs de comparaison sont supprimés après consolidation. Le test de volumes autonome est conservé dans le fichier existant. Aucun benchmark, profilage ou build global supplémentaire, aucun travail sur le Z80, aucun commit.
