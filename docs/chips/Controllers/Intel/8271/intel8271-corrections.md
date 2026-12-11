# Intel 8271 — corrections après 4b746c1

Les cinq documents utilisateur sont conservés dans `artifacts/intel8271-corrections/references/`. Exécution des lots dans leur ordre d'envoi. Les réserves des points 5, 11 et fin du lot 3 sont documentées, sans inventer leurs corrections.

- [x] Lot 1 — points 2 à 6
  - [x] Préparation
    - [x] Créer `docs/architecture/intel8271-audit-utilisateur.md` : copie intégrale des trois documents utilisateur, dans l'ordre d'envoi, sans réécriture du contenu.
    - [x] Créer `artifacts/intel8271-corrections/bench/Bench.csproj` et `Program.cs` : référence des six opérations intrinsèques et machine BBC Model A avec programme 6502 et lectures disque actives, empreintes et libération en finally ; réutiliser MemoryTrackDisk des tests.
    - [x] Créer `artifacts/intel8271-corrections/before-Debug` et `before-Release` : copies du banc et des assemblies actuelles avant modifications.
  - [x] Point 2 — états invalides
    - [x] Créer `Services/State/Intel8271.State.Validation.cs` : invariants numériques proposés, sans mutation.
    - [x] Modifier `Services/State/Intel8271.State.Restore.cs` : appeler ValidateStateValues après les contrôles existants et avant BusData.
  - [x] Point 3 — temps
    - [x] Modifier `Services/Timing/Intel8271.Timing.cs` : MicrosecondsToTicks en 64 bits, champs readonly pour direction, STEP et période série.
    - [x] Modifier `Services/Intel8271.cs` : initialiser les trois valeurs avant Reset.
    - [x] Modifier `Services/Seeking/Intel8271.Seek.cs`, `Intel8271.Seek.Step.cs`, `Intel8271.Seek.Completion.cs`, `Services/Clock/Intel8271.Clock.Serial.cs`, `Services/Serial/Read/Intel8271.Serial.Read.Bit.cs` : utiliser les valeurs précalculées, sans changer l'ordre temporel.
  - [x] Point 4 — CRC
    - [x] Modifier `Functions/ErrorCode/Intel8271.ErrorCode.Crc.Functions.cs` : table partagée de 256 ushort et calcul proposé.
  - [x] Point 6 — validation
    - [x] Modifier les tests existants `tests/RetroMediaLab.Chips.Tests/Controllers/Intel/FDC/8271/StateTests.cs` et `ClockTests.cs` : rejet atomique des valeurs invalides, captures valides et haute fréquence sans débordement intermédiaire.
    - [x] Créer `artifacts/intel8271-corrections/results/lot1-*` : oracle exhaustif CRC 16777216 couples, tests ciblés Debug/Release, six timings avant/après, machine active et modes CPU disponibles ; aucune campagne de profilage.
    - [x] Modifier ce document avec les résultats et réserves du lot 1 avant de passer au lot 2.
- [x] Lot 2 — points 7 à 12
  - [x] Point 7
    - [x] Modifier `Services/Registers/Intel8271.Register.Write.cs` : décoder une fois le registre avant la protection RESET, corps proposé.
  - [x] Point 8
    - [x] Modifier `Services/Dma/Intel8271.Dma.Request.cs`, `Services/Serial/Read/Intel8271.Serial.Read.Byte.cs`, `Services/Serial/Write/Intel8271.Serial.Write.Sector.cs` et `Intel8271.Serial.Write.Word.cs` : propager l'arrêt du séquenceur après Late DMA selon le document.
  - [x] Point 9
    - [x] Modifier `Functions/Encoding/Intel8271.Encoding.FM.Functions.cs` : table d'entrelacement partagée et remplacement proposé.
  - [x] Point 10
    - [x] Modifier `Services/Formatting/Intel8271.Format.cs` : Log2 et saturation équivalente.
  - [x] Point 12
    - [x] Créer `artifacts/intel8271-corrections/results/lot2-machine-confirmation-*` : vérifier uniquement le passage Release anormal à 165 FPS, sans refaire les tests ni les autres bancs.
    - [x] Créer `artifacts/intel8271-corrections/Summarize.ps1` : regrouper les résultats bruts par scénario/build/version, vérifier les empreintes et écrire les synthèses CSV et Markdown sans relancer les mesures.
    - [x] Créer `artifacts/intel8271-corrections/bench/ReadWire.cs` à partir du fil FM déjà validé des tests existants ; ajouter ses références xUnit au projet temporaire, pour mesurer les transferts complets sans nouveau code de puce.
    - [x] Modifier les tests existants 8271 pertinents : adresses RESET 0–7/DMA et arrêt Late DMA au dernier octet.
    - [x] Modifier `artifacts/intel8271-corrections/bench/Program.cs` et créer `results/lot2-*` : oracle FM 65536 couples, code de taille, lecture/écriture/formatage/SCAN/bus/DMA/positionnement/échéances et machine avant/après.
    - [x] Modifier ce document avec résultats et réserves du lot 2, sans anticiper le lot 3.
- [x] Lot 3 — points 13 à 17
  - [x] Point 13
    - [x] Créer `Services/Control/Intel8271.Control.Notification.cs` : transitions et notifications différées limitées, sans regrouper les fronts série.
    - [x] Modifier `Services/Interrupts/Intel8271.Interrupt.cs`, `Services/Control/Intel8271.Control.cs`, `Services/Drives/Intel8271.Drive.Selection.cs`, `Intel8271.Drive.Output.cs`, `Services/Serial/Write/Intel8271.Serial.Write.cs` : notifications proposées.
    - [x] Modifier `Services/Commands/Intel8271.Command.Result.cs` : finaliser l'état avant notifications et publier l'échéance.
  - [x] Point 14
    - [x] Modifier `Services/Control/Intel8271.Control.Reset.cs` : ResetCore cohérent, préserver entrées/position/temps et Count externe.
  - [x] Point 15
    - [x] Modifier `Services/Drives/Intel8271.Drive.Output.cs` : sélection et déplacement avant publication de STEP.
  - [x] Point 16
    - [x] Modifier `Services/Registers/Intel8271.Register.Write.cs`, `Services/Scan/Intel8271.Scan.Compare.cs`, `Services/Serial/Read/Intel8271.Serial.Read.Byte.cs` et `Intel8271.Serial.Read.AddressMark.cs` : comparaison directe du registre et suppression du tampon SCAN, contrat Buffer conservé.
  - [x] Point 17
    - [x] Modifier `Services/Control/Intel8271.Control.Notification.cs` : ne pas différer les fronts FM produits hors transition pendant FlushNotifications ; échec reproduit par la comparaison des fronts depuis un callback.
    - [x] Modifier `Services/Serial/Write/Intel8271.Serial.Write.Bit.cs` : arrêter le mot courant si un callback de front a arrêté le séquenceur, avant l'incrément du compteur ; échec reproduit avec WriteHalfBit = 17 après RESET.
    - [x] Modifier les tests 8271 existants pertinents : callbacks de fin/reset/nouvelle commande, sélection+STEP, SCAN multi-secteurs/wildcard/CRC/ancienne sauvegarde et traces FM intégrales.
    - [x] Modifier `artifacts/intel8271-corrections/bench/Program.cs` et créer `results/lot3-*` : timings, allocations, traces et machine avant/après Debug/Release.
    - [x] Modifier ce document et `docs/chips/Controllers/Intel8271.md` : bilan et limites restantes, sans déclarer l'audit matériel intégral terminé.
- [x] Lot 4 — points 18 à 25
  - [x] Points 18–20
    - [x] Modifier `Services/Dma/Intel8271.Dma.Request.cs`, `Services/Registers/Intel8271.Register.Read.cs`, `Intel8271.Register.Write.cs`, `Services/Bus/Intel8271.Bus.Read.cs`, `Intel8271.Bus.Write.cs` : sens des transferts, DACK qualifié et résultat non-DMA selon le document.
  - [x] Points 21–22
    - [x] Modifier `Services/Serial/Read/Intel8271.Serial.Read.Bit.cs` : mémoriser le niveau physique mais ignorer les impulsions pendant l'écriture ; saturation du compteur de zéros.
  - [x] Point 23
    - [x] Modifier le banc temporaire pour mesurer les impulsions reçues pendant l'écriture et les échéances actives ; créer `artifacts/intel8271-corrections/point23-before-main.txt`, `point23-before-clock.txt` et `point23-base-Debug/Release` avant le candidat, puis `results/point23-*` pour sa comparaison isolée.
    - [x] Modifier `Services/Intel8271.cs` et `Services/Clock/Intel8271.Clock.Serial.cs` : essayer la division plafond spécialisée proposée ; ne pas conserver `_equalClocks` inutilisé, retirer le candidat sans gain mesuré.
  - [x] Point 24
    - [x] Modifier ce document pour conserver la réserve sur les limites physiques de formatage, sans ajouter de limite arbitraire.
  - [x] Point 25
    - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Intel8271/RegisterTransferTests.cs` : remplacer l'acquittement DACK en non-DMA par la vérification explicite de son rejet, puis l'acquittement CPU autorisé, conformément aux points 19–20.
    - [x] Modifier les tests 8271 existants pertinents : sens CPU/DMA, DACK, RESET, non-DMA, resynchronisation, horloges et restauration.
    - [x] Modifier le banc temporaire et créer `artifacts/intel8271-corrections/results/lot4-*` : validation et mesures intrinsèques et machine Debug/Release, modes CPU disponibles.
    - [x] Modifier ce document et `docs/chips/Controllers/Intel8271.md` avec résultats et réserves restantes ; conserver l'audit utilisateur complet.
- [ ] Lot 5 — points 26 à 32
  - [x] Point 26
    - [x] Créer `Services/Clock/Intel8271.Clock.Ratio.cs` et modifier `Services/Intel8271.cs`, `Services/Timing/Intel8271.Timing.cs`, `Services/Clock/Intel8271.Clock.Serial.cs`, `Services/Serial/Read/Intel8271.Serial.Read.Bit.cs`, `Services/Serial/Write/Intel8271.Serial.Write.Bit.cs`, `Services/Bus/Intel8271.Bus.Buffer.cs`, `Services/State/Intel8271.State.Capture.cs`, `Intel8271.State.Restore.cs` et `Intel8271.State.Validation.cs` : normalisation PGCD de toutes les utilisations des quatre fractions, unités de sauvegarde conservées, divisibilité vérifiée avant mutation.
  - [x] Point 27
    - [x] Modifier `Services/Bus/Intel8271.Bus.Buffer.cs` : chemin de fréquences égales, invariant de fraction nulle validé.
  - [x] Point 28
    - [x] Modifier `Services/Formatting/Intel8271.Format.Index.cs` : ne décompter que les index postérieurs à la fin de commande.
  - [x] Point 29
    - [x] Modifier `Services/Clock/Intel8271.Clock.Advance.cs` : revérifier RESET après le bus.
  - [x] Point 30
    - [x] Modifier `Services/Timing/Intel8271.Timing.Mechanical.cs` : chemin 100 % équivalent, autres vitesses préservées.
  - [ ] Points 31–32
    - [x] Modifier `Services/Clock/Intel8271.Clock.Serial.cs` : essayer l'identité de division 1:1 directement aux deux appels fréquents, sans changer l'algorithme ; conserver `artifacts/intel8271-corrections/lot5-clock-before-fast.txt` et écrire `results/lot5-fast-*`, retirer uniquement cet essai s'il n'aide pas.
    - [x] Modifier les tests 8271 existants pertinents : horloges égales/différentes, restes et anciennes sauvegardes, index/rotations, reset bus et vitesses mécaniques.
    - [x] Modifier le banc temporaire et créer `artifacts/intel8271-corrections/results/lot5-*` : mesures avant/après, référence scalaire/groupée et machine active Debug/Release, conserver uniquement les candidats bénéfiques.
    - [x] Modifier ce document et `docs/chips/Controllers/Intel8271.md` : bilan des cinq lots et réserves du point 32, sans annoncer un audit intégral terminé.
- [x] Référence des machines utilisatrices
  - [x] Modifier `docs/architecture/intel8271-audit-utilisateur.md` : ajouter en fin de document la liste utilisateur des sept configurations, variantes et exclusions, sans présenter cette liste comme une validation exécutée.
- [x] Nettoyage final
  - [x] Supprimer `artifacts/intel8271-corrections/bench`, les copies d'assemblies avant/après et les scripts temporaires ; conserver références, rapports et résultats.
  - [x] Modifier ce document pour consigner le bilan des cinq lots et la validation SystemFloppyBoard manquante, sans commit automatique.







## Résultats du lot 1

171 tests de puce et 153 tests intégrés réussis dans chaque build. Oracle exhaustif CRC : 16 777 216 couples dans chaque build, tous identiques à la boucle originale. Les états invalides sont rejetés avant mutation/notification ; captures de lecture et écriture et échéances à 500 MHz validées.

Timings intrinsèques : A/B/B/A contemporain, une chauffe puis cinq répétitions de 1 000 000 itérations (20 000 pour le positionnement), tiered/PGO désactivés. Moyenne des deux médianes de chaque version, ns/itération ; inférieur = meilleur.

| Build | Opération | Avant | Après | Écart du coût |
|---|---|---:|---:|---:|
| Debug | crc | 56,401 | 7,273 | -87,10 % |
| Debug | read | 97,264 | 86,134 | -11,44 % |
| Debug | write | 66,100 | 61,075 | -7,60 % |
| Debug | seek | 585,832 | 560,530 | -4,32 % |
| Debug | events | 39,538 | 38,325 | -3,07 % |
| Debug | idle | 39,158 | 32,543 | -16,89 % |
| Release | crc | 26,330 | 3,132 | -88,10 % |
| Release | read | 20,556 | 19,258 | -6,32 % |
| Release | write | 12,642 | 12,065 | -4,56 % |
| Release | seek | 85,870 | 84,602 | -1,48 % |
| Release | events | 8,567 | 9,658 | +12,73 % |
| Release | idle | 8,385 | 8,432 | +0,56 % |

BBC Model A complet : programme 6502 de lectures répétées, disque FM physique issu de MemoryTrackDisk, 20 images de chauffe et 100 mesurées. Le programme est synthétique, sans firmware commercial ni scène de jeu. Le CPU6502 de cette carte expose seulement l’interpréteur : aucun dynarec disponible à mesurer. Ressources et disque détachés/réinitialisés en finally.

| Build | FPS avant | FPS après | Écart | Octets lus / passage |
|---|---:|---:|---:|---:|
| Debug | 44,332 | 44,896 | +1,27 % | 1280 |
| Release | 196,424 | 199,805 | +1,72 % | 1280 |

Empreintes des états, résultats CRC et signaux des bancs intrinsèques identiques ; images, PCM, PC, compteur et octets disque identiques avant/après sur la machine. Les FPS ont une dispersion de processus ; aucun gain individuel de la validation des états n’est revendiqué. La présence des commandes n’est pas assimilée à une validation matérielle exhaustive (point 5).









## Résultats du lot 2

Référence : lot 1. Ordre A/B/B/A, mêmes entrées et builds. Moyenne des deux médianes de cinq répétitions après chauffe. Valeurs ns/itération (intrinsic) ou ns/transfert complet sur fil FM (transfers). Les min/max et allocations du banc complet sont conservés dans les résultats bruts.

| Build | Banc | Opération | Avant | Après | Écart du coût | Empreintes distinctes |
|---|---|---|---:|---:|---:|---:|
| Debug | intrinsic | bus | 208,292 | 209,741 | +0,70 % | 1 |
| Debug | intrinsic | crc | 20,808 | 20,820 | +0,06 % | 1 |
| Debug | intrinsic | events | 60,270 | 61,544 | +2,11 % | 1 |
| Debug | intrinsic | fm | 37,220 | 16,550 | -55,54 % | 1 |
| Debug | intrinsic | idle | 42,602 | 50,193 | +17,82 % | 1 |
| Debug | intrinsic | read | 108,776 | 109,464 | +0,63 % | 1 |
| Debug | intrinsic | seek | 557,075 | 589,163 | +5,76 % | 1 |
| Debug | intrinsic | size | 41,790 | 26,715 | -36,07 % | 1 |
| Debug | intrinsic | write | 96,736 | 81,220 | -16,04 % | 1 |
| Debug | transfers | format | 2 036 950,000 | 2 431 750,000 | +19,38 % | 1 |
| Debug | transfers | read | 1 956 800,000 | 1 833 150,000 | -6,32 % | 1 |
| Debug | transfers | scan | 1 914 200,000 | 1 810 450,000 | -5,42 % | 1 |
| Debug | transfers | scan-nondma | 2 095 350,000 | 1 994 850,000 | -4,80 % | 1 |
| Debug | transfers | write | 1 857 950,000 | 2 075 350,000 | +11,70 % | 1 |
| Release | intrinsic | bus | 33,569 | 35,184 | +4,81 % | 1 |
| Release | intrinsic | crc | 3,539 | 3,489 | -1,41 % | 1 |
| Release | intrinsic | events | 7,383 | 8,398 | +13,75 % | 1 |
| Release | intrinsic | fm | 7,205 | 3,527 | -51,05 % | 1 |
| Release | intrinsic | idle | 6,708 | 7,820 | +16,59 % | 1 |
| Release | intrinsic | read | 18,923 | 21,216 | +12,12 % | 1 |
| Release | intrinsic | seek | 82,388 | 81,865 | -0,63 % | 1 |
| Release | intrinsic | size | 5,793 | 4,701 | -18,84 % | 1 |
| Release | intrinsic | write | 12,233 | 12,707 | +3,87 % | 1 |
| Release | transfers | format | 419 000,000 | 427 500,000 | +2,03 % | 1 |
| Release | transfers | read | 354 600,000 | 355 150,000 | +0,16 % | 1 |
| Release | transfers | scan | 370 750,000 | 350 600,000 | -5,43 % | 1 |
| Release | transfers | scan-nondma | 423 250,000 | 347 700,000 | -17,85 % | 1 |
| Release | transfers | write | 384 100,000 | 386 050,000 | +0,51 % | 1 |

BBC Model A 6502 interpréteur, 20 images de chauffe et 100 mesurées, lectures disque actives. Aucun dynarec disponible pour ce CPU dans cette carte.

| Build | FPS avant | FPS après | Écart | Octets lus |
|---|---:|---:|---:|---:|
| Debug | 43,412 | 43,365 | -0,11 % | 1280 |
| Release | 200,083 | 182,121 | -8,98 % | 1280 |


Validation lot 2 : 175 tests de puce et 153 tests intégrés réussis dans chaque build. Oracle FM : 65 536 couples ; code de taille : 20 094 valeurs (plage utile et bornes int/puissances de deux), tous identiques à l'ancienne implémentation. Empreintes complètes et traces des cinq transferts identiques. Les mesures de boucle incluent l'appel délégué et le dispatch commun du banc : elles se comparent avant/après au sein de chaque lot, pas entre bancs différents.

La première série machine Release contient un passage après à 165,06 FPS et un autre à 199,18 FPS (avant : 199,29 et 200,87). La vérification ciblée A/B/B/A donne avant 188,51 / 190,70 et après 197,57 / 203,78 FPS, empreintes et 1 280 octets lus identiques. La baisse de 8,98 % de la moyenne initiale n'est donc pas reproductible ; aucun gain machine garanti revendiqué. Les petits bancs idle/events varient également ; les chiffres bruts, y compris les résultats défavorables, sont conservés.

FM et taille : gains intrinsèques démontrés dans cette série (Debug −55,54 / −36,07 %, Release −51,05 / −18,84 %). Lot conservé, sans nouvelle optimisation du scheduler ou du CPU. Le point 11 demeure une réserve, abordée uniquement par les lots suivants fournis par l'utilisateur.

Précision point 7 : avec RegisterMask = 7, l'adresse directe 6 était déjà rejetée pendant RESET. Le nouveau décodage unifie les contrôles ; le test 0–7/DMA valide la protection, sans prétendre avoir reproduit ce cas précis comme une panne antérieure.




## Résultats du lot 3

Référence : lot 2. Ordre A/B/B/A, mêmes entrées et builds. Moyenne des deux médianes de cinq répétitions après chauffe. Valeurs ns/itération (intrinsic) ou ns/transfert complet sur fil FM (transfers). Les min/max et allocations du banc complet sont conservés dans les résultats bruts.

| Build | Banc | Opération | Avant | Après | Écart du coût | Empreintes distinctes |
|---|---|---|---:|---:|---:|---:|
| Debug | intrinsic | active-events | 218,556 | 210,853 | -3,52 % | 1 |
| Debug | intrinsic | bus | 198,460 | 228,777 | +15,28 % | 1 |
| Debug | intrinsic | crc | 20,397 | 20,634 | +1,16 % | 1 |
| Debug | intrinsic | events | 57,333 | 58,436 | +1,92 % | 1 |
| Debug | intrinsic | fm | 17,207 | 16,778 | -2,49 % | 1 |
| Debug | intrinsic | idle | 40,117 | 41,906 | +4,46 % | 1 |
| Debug | intrinsic | read | 106,400 | 107,984 | +1,49 % | 1 |
| Debug | intrinsic | seek | 593,092 | 650,977 | +9,76 % | 1 |
| Debug | intrinsic | size | 26,081 | 25,881 | -0,77 % | 1 |
| Debug | intrinsic | write | 80,017 | 81,591 | +1,97 % | 1 |
| Debug | transfers | format | 2 124 750,000 | 2 100 000,000 | -1,16 % | 1 |
| Debug | transfers | read | 1 864 550,000 | 1 981 600,000 | +6,28 % | 1 |
| Debug | transfers | scan | 2 013 950,000 | 1 956 100,000 | -2,87 % | 1 |
| Debug | transfers | scan-nondma | 1 843 950,000 | 1 987 000,000 | +7,76 % | 1 |
| Debug | transfers | write | 2 028 650,000 | 1 875 800,000 | -7,53 % | 1 |
| Release | intrinsic | active-events | 42,786 | 42,263 | -1,22 % | 1 |
| Release | intrinsic | bus | 38,246 | 40,149 | +4,98 % | 1 |
| Release | intrinsic | crc | 4,670 | 5,101 | +9,22 % | 1 |
| Release | intrinsic | events | 8,388 | 7,741 | -7,71 % | 1 |
| Release | intrinsic | fm | 3,575 | 3,438 | -3,83 % | 1 |
| Release | intrinsic | idle | 6,709 | 10,656 | +58,84 % | 1 |
| Release | intrinsic | read | 21,484 | 20,715 | -3,58 % | 1 |
| Release | intrinsic | seek | 86,222 | 106,030 | +22,97 % | 1 |
| Release | intrinsic | size | 4,029 | 3,589 | -10,93 % | 1 |
| Release | intrinsic | write | 12,605 | 14,419 | +14,39 % | 1 |
| Release | transfers | format | 437 550,000 | 463 750,000 | +5,99 % | 1 |
| Release | transfers | read | 378 500,000 | 473 500,000 | +25,10 % | 1 |
| Release | transfers | scan | 421 750,000 | 369 850,000 | -12,31 % | 1 |
| Release | transfers | scan-nondma | 389 600,000 | 499 100,000 | +28,11 % | 1 |
| Release | transfers | write | 529 500,000 | 409 000,000 | -22,76 % | 1 |

BBC Model A 6502 interpréteur, 20 images de chauffe et 100 mesurées, lectures disque actives. Aucun dynarec disponible pour ce CPU dans cette carte.

| Build | FPS avant | FPS après | Écart | Octets lus |
|---|---:|---:|---:|---:|
| Debug | 43,848 | 43,352 | -1,13 % | 1280 |
| Release | 177,862 | 189,747 | +6,68 % | 1280 |

Validation lot 3 : 181 tests de puce et 153 tests intégrés réussis dans chaque build. Six nouveaux contrôles utiles : état final observé depuis NMI, nouvelle commande depuis ce callback, RESET cohérent sans mouvement physique ni faux front Count, sélection+STEP, reprise d'un ancien SCAN avec octet en attente, et égalité de tous les fronts FM lorsqu'un formatage démarre depuis le callback.

Deux adaptations limitées ont été nécessaires après échec des nouveaux tests : le code proposé regroupait les fronts produits pendant le flush, et TickSerialWrite poursuivait le mot après un RESET sur WriteData (WriteHalfBit devenait 17). NotifyWriteDataChanged ne diffère désormais que pendant une transition critique ; les fronts produits hors transition sont immédiatement transmis, même pendant un flush. TickSerialWrite s'arrête après le callback si la phase Writing a été abandonnée. Les attendus n'ont pas été modifiés pour masquer ces défauts. La protection universelle contre tout RESET suivi d'une nouvelle commande réentrante reste hors de la garantie de ce lot (réserve utilisateur).

SCAN : pour un secteur de 128 octets, les allocations totales du banc passent de 688 à 536 octets en Debug et de 616 à 464 en Release, en DMA comme en non-DMA. Réduction de 152 octets : tableau de 128 octets et son en-tête ; les allocations restantes appartiennent au fil/aux listes du banc. Aucun tableau sectoriel SCAN n'est créé par le contrôleur. Buffer reste dans le contrat et l'ancienne sauvegarde avec donnée en attente est validée.

Les empreintes complètes et traces physiques restent identiques dans tous les scénarios A/B normaux ; les comportements nouvellement corrigés sont vérifiés séparément. Les petits écarts de temps restent des mesures du banc, pas des gains attribués à des méthodes inchangées. Aucun gain FPS garanti déduit de ces séries courtes.





### Décision isolée du point 23

Échéances actives : Debug **219,097 → 240,179 ns/itération (+9,62 %)** ; Release **40,405 → 27,041 ns/itération (−33,07 %)**. États identiques dans les huit passages. Le gain Release s'accompagne d'une régression Debug reproductible entre les deux séries de médianes : **candidat retiré**, y compris son champ `_chipClockShift`. `_equalClocks` n'a pas été ajouté puisqu'il serait inutilisé. Les corrections DMA et série des points 18–22 sont conservées. La normalisation PGCD du cinquième lot sera évaluée séparément selon sa propre proposition, sans conserver ce candidat intermédiaire.

Point 24 : aucune limite arbitraire de taille de piste ou de nombre de secteurs n'est ajoutée. La réserve documentaire sur la capacité physique reste ouverte.


## Résultats du lot 4

Référence : lot 3. Ordre A/B/B/A, mêmes entrées et builds. Moyenne des deux médianes de cinq répétitions après chauffe. Valeurs ns/itération (intrinsic) ou ns/transfert complet sur fil FM (transfers). Les min/max et allocations du banc complet sont conservés dans les résultats bruts.

| Build | Banc | Opération | Avant | Après | Écart du coût | Empreintes distinctes |
|---|---|---|---:|---:|---:|---:|
| Debug | intrinsic | active-events | 233,048 | 244,213 | +4,79 % | 1 |
| Debug | intrinsic | bus | 248,856 | 246,809 | -0,82 % | 1 |
| Debug | intrinsic | crc | 20,131 | 22,976 | +14,13 % | 1 |
| Debug | intrinsic | events | 69,927 | 61,738 | -11,71 % | 1 |
| Debug | intrinsic | fm | 17,532 | 18,480 | +5,41 % | 1 |
| Debug | intrinsic | idle | 42,506 | 41,378 | -2,65 % | 1 |
| Debug | intrinsic | read | 114,794 | 112,494 | -2,00 % | 1 |
| Debug | intrinsic | seek | 734,395 | 673,565 | -8,28 % | 1 |
| Debug | intrinsic | size | 26,153 | 28,915 | +10,56 % | 1 |
| Debug | intrinsic | write | 87,561 | 87,752 | +0,22 % | 1 |
État modifié à expliquer : Debug / intrinsic / write-pulses : PreviousPulseWasClock, ReadPulseSeen, ReadPulseGap, ReadFullCellRun, ClockPulse, SerialClockStarted.
| Debug | intrinsic | write-pulses | 173,114 | 120,170 | -30,58 % | 2 |
| Debug | transfers | format | 2 274 250,000 | 2 383 700,000 | +4,81 % | 1 |
| Debug | transfers | read | 1 838 800,000 | 2 195 600,000 | +19,40 % | 1 |
| Debug | transfers | scan | 1 757 500,000 | 1 887 800,000 | +7,41 % | 1 |
| Debug | transfers | scan-nondma | 1 762 350,000 | 1 925 850,000 | +9,28 % | 1 |
| Debug | transfers | write | 1 963 950,000 | 2 055 500,000 | +4,66 % | 1 |
| Release | intrinsic | active-events | 41,824 | 23,436 | -43,97 % | 1 |
| Release | intrinsic | bus | 42,241 | 42,619 | +0,89 % | 1 |
| Release | intrinsic | crc | 3,917 | 3,783 | -3,40 % | 1 |
| Release | intrinsic | events | 8,359 | 9,644 | +15,37 % | 1 |
| Release | intrinsic | fm | 3,239 | 3,529 | +8,95 % | 1 |
| Release | intrinsic | idle | 8,642 | 7,669 | -11,25 % | 1 |
| Release | intrinsic | read | 21,953 | 13,591 | -38,09 % | 1 |
| Release | intrinsic | seek | 106,930 | 109,953 | +2,83 % | 1 |
| Release | intrinsic | size | 4,254 | 5,445 | +28,01 % | 1 |
| Release | intrinsic | write | 13,933 | 12,963 | -6,96 % | 1 |
État modifié à expliquer : Release / intrinsic / write-pulses : PreviousPulseWasClock, ReadPulseSeen, ReadPulseGap, ReadFullCellRun, ClockPulse, SerialClockStarted.
| Release | intrinsic | write-pulses | 21,425 | 17,390 | -18,83 % | 2 |
| Release | transfers | format | 575 650,000 | 478 850,000 | -16,82 % | 1 |
| Release | transfers | read | 523 150,000 | 297 300,000 | -43,17 % | 1 |
| Release | transfers | scan | 427 550,000 | 311 800,000 | -27,07 % | 1 |
| Release | transfers | scan-nondma | 362 900,000 | 391 700,000 | +7,94 % | 1 |
| Release | transfers | write | 518 250,000 | 428 800,000 | -17,26 % | 1 |

BBC Model A 6502 interpréteur, 20 images de chauffe et 100 mesurées, lectures disque actives. Aucun dynarec disponible pour ce CPU dans cette carte.

| Build | FPS avant | FPS après | Écart | Octets lus |
|---|---:|---:|---:|---:|
| Debug | 41,853 | 40,932 | -2,20 % | 1280 |
| Release | 183,859 | 175,797 | -4,38 % | 1280 |

Validation lot 4 : 196 tests de puce et 153 tests intégrés réussis par build. L'ancien test intégré utilisait DACK en non-DMA ; il vérifie désormais explicitement son rejet, la conservation de NMI lors d'une lecture du résultat, puis l'acquittement CPU autorisé, conformément aux nouveaux critères des points 19–20. Le test de bus au repos attend également une haute impédance pour un DACK non qualifié ; aucune assertion n'a été désactivée.

Les valeurs des lectures sont capturées avant les callbacks : deux cas dédiés confirment que RESET peut vider les registres sans modifier rétroactivement l'octet déjà lu. Le transfert de mauvais sens laisse sa demande active jusqu'à Late DMA, vérifié séparément.

Impulsions reçues pendant l'écriture : Debug **173,114 → 120,170 ns/itération (−30,58 %)** ; Release **21,425 → 17,390 ns/itération (−18,83 %)**. Le niveau d'entrée reste mémorisé. Seuls six champs dérivés du récepteur diffèrent dans ce scénario corrigé : PreviousPulseWasClock, ReadPulseSeen, ReadPulseGap, ReadFullCellRun, ClockPulse et SerialClockStarted. Le récepteur n'est plus artificiellement activé pendant TX ; ces différences sont attendues et expliquées, pas ignorées comme des erreurs inconnues. Le nombre de fronts TX est identique ; toutes les traces FM des transferts complets restent strictement identiques.

Les autres empreintes intrinsèques et de transferts, ainsi que les images/PCM/PC/octets de la machine, restent identiques. Les FPS mesurés sont conservés sans promettre un gain global : la série donne −2,20 % Debug / −4,38 % Release, dans un contexte où des méthodes inchangées présentent aussi une dispersion sensible. Les corrections de fidélité sont conservées ; le candidat 23 défavorable en Debug est retiré. Le point 24 reste documentaire.


## Résultats du lot 5

Référence : lot 4. Ordre A/B/B/A, mêmes entrées et builds. Moyenne des deux médianes de cinq répétitions après chauffe. Valeurs ns/itération (intrinsic) ou ns/transfert complet sur fil FM (transfers). Les min/max et allocations du banc complet sont conservés dans les résultats bruts.

| Build | Banc | Opération | Avant | Après | Écart du coût | Empreintes distinctes |
|---|---|---|---:|---:|---:|---:|
| Debug | intrinsic | active-events | 258,020 | 222,103 | -13,92 % | 1 |
| Debug | intrinsic | bus | 235,042 | 222,573 | -5,31 % | 1 |
| Debug | intrinsic | crc | 20,127 | 19,207 | -4,57 % | 1 |
| Debug | intrinsic | events | 65,109 | 59,461 | -8,68 % | 1 |
| Debug | intrinsic | fm | 18,656 | 17,135 | -8,15 % | 1 |
| Debug | intrinsic | idle | 44,457 | 41,606 | -6,41 % | 1 |
| Debug | intrinsic | read | 110,814 | 107,420 | -3,06 % | 1 |
| Debug | intrinsic | seek | 696,880 | 626,277 | -10,13 % | 1 |
| Debug | intrinsic | size | 25,897 | 26,547 | +2,51 % | 1 |
| Debug | intrinsic | write | 87,496 | 95,043 | +8,63 % | 1 |
| Debug | intrinsic | write-pulses | 123,465 | 115,909 | -6,12 % | 1 |
| Debug | transfers | format | 2 218 750,000 | 2 169 950,000 | -2,20 % | 1 |
| Debug | transfers | read | 1 932 550,000 | 1 959 000,000 | +1,37 % | 1 |
| Debug | transfers | scan | 1 868 900,000 | 2 105 050,000 | +12,64 % | 1 |
| Debug | transfers | scan-nondma | 1 871 550,000 | 1 986 100,000 | +6,12 % | 1 |
| Debug | transfers | write | 1 947 850,000 | 1 991 300,000 | +2,23 % | 1 |
| Release | intrinsic | active-events | 21,368 | 19,325 | -9,56 % | 1 |
| Release | intrinsic | bus | 36,901 | 37,404 | +1,36 % | 1 |
| Release | intrinsic | crc | 3,494 | 3,591 | +2,78 % | 1 |
| Release | intrinsic | events | 8,335 | 7,483 | -10,23 % | 1 |
| Release | intrinsic | fm | 3,297 | 3,439 | +4,29 % | 1 |
| Release | intrinsic | idle | 6,831 | 6,904 | +1,07 % | 1 |
| Release | intrinsic | read | 12,090 | 12,004 | -0,71 % | 1 |
| Release | intrinsic | seek | 95,700 | 90,995 | -4,92 % | 1 |
| Release | intrinsic | size | 3,896 | 4,059 | +4,18 % | 1 |
| Release | intrinsic | write | 12,054 | 12,096 | +0,35 % | 1 |
| Release | intrinsic | write-pulses | 13,931 | 14,042 | +0,80 % | 1 |
| Release | transfers | format | 431 650,000 | 420 000,000 | -2,70 % | 1 |
| Release | transfers | read | 298 900,000 | 304 650,000 | +1,92 % | 1 |
| Release | transfers | scan | 339 850,000 | 376 900,000 | +10,90 % | 1 |
| Release | transfers | scan-nondma | 341 800,000 | 296 700,000 | -13,19 % | 1 |
| Release | transfers | write | 378 800,000 | 371 000,000 | -2,06 % | 1 |

BBC Model A 6502 interpréteur, 20 images de chauffe et 100 mesurées, lectures disque actives. Aucun dynarec disponible pour ce CPU dans cette carte.

| Build | FPS avant | FPS après | Écart | Octets lus |
|---|---:|---:|---:|---:|
| Debug | 42,482 | 44,582 | +4,94 % | 1280 |
| Release | 202,341 | 203,210 | +0,43 % | 1280 |


### Vérification ciblée de l'identité 1:1

L'essai de branche 1:1 aux deux appels fréquents n'apporte pas de bénéfice convaincant : échéances actives Debug **228,93 → 227,95 ns (−0,43 %)**, Release **19,54 → 20,08 ns (+2,76 %)** ; lecture complète +6,12 % / +6,92 %. **Ces deux modifications expérimentales sont retirées.** La normalisation PGCD et les corrections du lot 5 restent en place, dans la version déjà validée par les 213 tests de puce et 153 tests intégrés par build.

La référence inchangée de cette vérification donne le SCAN à 1,856 ms Debug et 0,301 ms Release, contre 2,105 ms / 0,377 ms dans la première série du même code : l'écart défavorable initial n'est pas stable. Tous les résultats sont conservés, sans retirer les mesures défavorables. Les seuls gains revendiqués de la normalisation concernent les chemins mesurés avec bénéfice ; aucun gain universel garanti.

Les quatre accumulateurs internes sont normalisés ; CaptureState restitue leurs unités historiques par multiplication du PGCD, RestoreState vérifie leur divisibilité avant toute mutation. La fraction de bus non nulle du rapport 1:1 est rejetée. Aucun changement de version ou de contrat de sauvegarde. Temps absolu, fréquences publiques, délais mécaniques et échéances DMA restent non normalisés.


- [ ] Complément de validation finale
  - [x] Créer les journaux results/final-SystemFloppyBoard-Debug.log et Release.log avec les tests existants SystemFloppyBoardTests omis par le filtre précédent.



## Bilan final du lot livré
Les cinq lots de code sont appliqués. Validation acquise par build : 213 tests de puce et 153 tests intégrés. Compilation ciblée Acorn Debug/Release : aucune erreur, 158 avertissements de dépendances par build. Les mesures détaillées ci-dessus et tous les journaux sont conservés.

Complément SystemFloppyBoard : 55/63 réussis dans chaque build, huit échecs. Les transferts sectoriels complets passent ; les échecs observés portent sur des assertions utilisant des écritures de données au repos ou DACK non qualifié, en contradiction avec les nouveaux critères des lots 2/4. Les assertions sont conservées sans modification. Ce complément ne doit pas être annoncé validé. Journaux : results/final-SystemFloppyBoard-Debug.log et Release.log.

Couverture machine complète mesurée : BBC Model A 16 Kio, 6502 interpréteur, lectures actives. La liste des sept configurations est une référence de couverture à réaliser, pas sept machines validées. Les réserves matérielles du point 32 restent ouvertes. Aucun commit automatique.

