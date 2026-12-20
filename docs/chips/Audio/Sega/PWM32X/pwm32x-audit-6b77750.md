# Suivi de l’audit PWM32X du commit 6b77750

Les documents utilisateur 1 puis 2 sont reproduits ci-dessous. Le document 1 est traité avant les optimisations du document 2. Aucun gain n’est présumé.

- [x] 1. Traiter les réserves matérielles du document 1.
  - [x] Consigner ici la comparaison A/B/D avec les références avant tout changement d’amplitude, DREQ ou arrêt au cycle 1 ; ne pas imposer des valeurs non établies.
  - [x] Modifier Mega32X.Scheduling.cs : avancer le VDP par différence des deux horloges absolues converties, sans perte à chaque subdivision.
  - [x] Modifier Pwm32X.Registers.cs et Mega32X.Registers.cs : conserver le temps en tiers d’horloge lors des accès SH-2 ; transmettre le masque de bytes ; mémoriser les trois latches FIFO, insérer uniquement sur écriture de l’octet bas ; remettre le compteur à zéro uniquement lors d’une écriture TM permise.
  - [x] Modifier Pwm32X.Context.cs et Pwm32X.cs pour conserver les latches et la phase exacte dans le contexte ; valider ces champs avant restauration.
  - [x] Ajouter dans les tests 32X existants les écritures partielles, l’échéance fractionnaire, le compteur TM, le Busy vidéo indépendant du découpage, les demandes DMA successives et le dépassement de FIFO.
  - [x] Consigner les résultats des tests matériels et PCM ciblés ici.
- [x] 2. Appliquer le document 2 après validation matérielle.
  - [x] Consigner ici le profil/coût du PWM et du scheduler avant optimisation.
  - [x] Consigner pour chaque proposition (conversion, FIFO, deltas, périodes stables, synchronisations et notifications) le changement isolé, son résultat et sa conservation ou son retrait ; appliquer uniquement le code demandé et les adaptations indispensables aux corrections précédentes.

## Document 1 — demande et audit

J'ai retrouvé le commit [`6b77750 — Corriger le PWM 32X et restaurer exactement l'état audio SegaEmu`](https://github.com/overthetop78/Retro-Media-Lab/commit/6b77750bc1705fde2a3fee35da05c4f4be0de71d?utm_source=chatgpt.com), comprenant **24 fichiers modifiés**.

## **1. Architecture et découpage PWM32X**

**Découpage correctement réalisé**

| Fichier                | Verdict |
| ---------------------- | ------- |
| `Pwm32X.cs`            | Correct |
| `Pwm32X.Audio.cs`      | Correct |
| `Pwm32X.Context.cs`    | Correct |
| `Pwm32X.Fifo.cs`       | Correct |
| `Pwm32X.Interrupts.cs` | Correct |
| `Pwm32X.Registers.cs`  | Correct |
| `Pwm32X.Timing.cs`     | Correct |

Les sept fichiers demandés sont présents. Aucune abstraction superflue, aucune dépendance vers AudioPresentation.

## **2. Corrections matérielles**

| Correction                                                | État      |
| --------------------------------------------------------- | --------- |
| FIFO pleine : remplacement de la plus ancienne valeur     | Corrigé   |
| Encodage PWM `(value - 1) & 4095`                         | Corrigé   |
| Protection TM/RTP contre les écritures du 68000           | Corrigé   |
| Séparation de l'état IRQ et DMA                           | Réalisée  |
| Protection contre la réentrance                           | Ajoutée   |
| Mise à zéro audio lorsque les deux canaux sont désactivés | Corrigée  |
| Intégration des échéances PWM au scheduler                | Ajoutée   |
| Validation des savestates PWM                             | Renforcée |

En revanche, la présence de ces corrections ne garantit pas encore leur fidélité matérielle. Je relève notamment des réserves sur le DMA et les échéances temporelles.

## **3. Problèmes encore présents**

### **A. Conversion de l'amplitude PWM**

Dans `Pwm32X.Audio.cs`, il a conservé :

```
Math.Clamp((sample * 2 - period) * 16384 / period,
    -32768, 32767);
```

Or PicoDrive borne d'abord la largeur d'impulsion à la période, puis applique une conversion différente.

L'encodage des valeurs est désormais correct, mais **la conversion de l'amplitude reste à vérifier**. Il ne faut pas confondre la correction de l'entrée FIFO et celle du signal produit.

### **B. Requêtes DMA maintenues**

Il a effectivement séparé `_dmaRequest` et `InterruptPending`.

Cependant, `_dmaRequest` reste désormais actif jusqu'à la désactivation du bit RTP ou au reset.

Son test vérifie un transfert DMA de trois mots et l'indépendance vis-à-vis de l'acquittement IRQ. Il ne démontre pas que les demandes DMA successives fonctionnent correctement lorsque le canal est reprogrammé.

Il faut vérifier ce comportement contre ares et le manuel matériel, notamment pour des transferts dépassant la capacité de la FIFO.

### **C. Nouvelle erreur potentielle dans le scheduler vidéo**

Dans `Mega32X.Scheduling.cs` :

```
Video.Advance((int)((next - _lastMaster) * 3 / 7));
```

Cette conversion existait déjà. Mais il a ajouté de nouvelles subdivisions temporelles correspondant aux échéances PWM.

Chaque subdivision perd potentiellement une fraction de cycle lors de la division entière.

**Plus le scheduler est subdivisé, plus cette perte risque de devenir importante.** Le calcul devrait conserver le reste fractionnaire ou utiliser la différence entre deux horloges absolues converties.

### **D. Horloge PWM arrêtée**

L'écriture du registre Cycle conserve le redémarrage systématique de l'échéance. Ce point a volontairement été laissé inchangé, faute de référence suffisamment établie.

Par ailleurs, passer au cycle 1 arrête la génération, mais ne publie pas immédiatement une amplitude nulle, contrairement à la désactivation des canaux.

Le comportement matériel exact reste à établir.

### **E. Écritures partielles des registres PWM**

J'ai également identifié un défaut préexistant dans `Mega32X.Registers.cs`.

Pour les écritures 8 bits dans les registres FIFO, le code utilise zéro comme ancienne valeur du registre, puis transmet immédiatement le résultat à `Pwm.Write()`.

Dans ares, l'octet haut est mémorisé et seule l'écriture de l'octet bas déclenche l'insertion dans la FIFO.

RML risque donc d'insérer deux échantillons incorrects au lieu d'un seul lors de deux écritures successives sur 8 bits.

### **F. Compteur d'interruptions**

PicoDrive et ares réinitialisent leur compteur d'interruptions PWM lors de l'écriture du registre de contrôle.

RML conserve `_periods` sans modification.

Ce comportement mérite une correction après confirmation matérielle.

Sources comparées : [ares PWM](https://github.com/ares-emulator/ares/blob/master/ares/md/m32x/pwm.cpp?utm_source=chatgpt.com), [ares registres](https://github.com/ares-emulator/ares/blob/master/ares/md/m32x/io-internal.cpp?utm_source=chatgpt.com), [ares DMA SH-2](https://github.com/ares-emulator/ares/blob/master/ares/component/processor/sh2/sh7604/dma.cpp?utm_source=chatgpt.com) et [PicoDrive PWM](https://github.com/irixxxx/picodrive/blob/master/pico/32x/pwm.c?utm_source=chatgpt.com).

## **4. Sauvegarde audio commune**

Cette partie est correctement conçue.

`BandLimitedBuffer.Context.cs` sauvegarde désormais :

- Le facteur de conversion d'horloge.
- La phase fractionnaire.
- Les intégrateurs gauche et droit.
- L'intégralité des deux tampons.
- La capacité et la signature du contexte.

`Sound.Unit.Output.Context.cs` sauvegarde également les sorties mélangées, les échantillons FM intermédiaires et l'historique du filtre passe-bas.

J'ai vérifié l'ordre dans `SegaBoard.State.cs` : les tampons sont effectivement restaurés **après les composants matériels et leurs réinitialisations**.

Les algorithmes et les coefficients de rééchantillonnage n'ont pas été modifiés.

**Je valide cette partie.** Le rejet des anciennes sauvegardes correspond également à ta décision.

## **5. Performances**

Il n'a finalement pas optimisé la boucle PWM, ce qu'il indique explicitement dans son document.

Les coûts suivants restent présents :

| Opération                       | Optimisation envisageable                                              |
| ------------------------------- | ---------------------------------------------------------------------- |
| Division dans `ConvertSample()` | Précalcul exact ou table de conversion                                 |
| Modulo 3 des FIFO               | Incrément avec retour à zéro                                           |
| Appels à `AddDeltaFast()`       | Éviter les appels lorsque les amplitudes sont inchangées               |
| Périodes sans changement        | Traitement groupé respectant les événements matériels                  |
| Notifications IRQ répétitives   | Éliminer celles dont l'absence ne change aucun comportement observable |

Ce sont des pistes à mesurer, pas des gains démontrés. Aucun dynarec PWM n'est nécessaire.

## **6. Deux dernières anomalies temporelles**

En examinant plus précisément le raccordement, je confirme deux points supplémentaires :

- `Mega32X.Registers.cs` : `Timestamp()` arrondit toujours les cycles SH-2 en horloges maître entières. La précision fractionnaire ajoutée au scheduler n'est donc pas conservée lors des accès aux registres PWM.
- `Vdp32X.cs` : la perte de cycles fractionnaires évoquée précédemment affecte concrètement `_fillCycles`, donc la durée pendant laquelle le VDP signale son état `Busy`.

Ce dernier point constitue une régression possible introduite par les nouvelles subdivisions du scheduler.

## **7. Bilan général**

| Domaine              | Verdict                          |
| -------------------- | -------------------------------- |
| Architecture         | Bon                              |
| Découpage            | Bon                              |
| FIFO                 | Bon, hors écritures partielles   |
| Conversion audio     | À approfondir                    |
| Interruptions        | Incomplet                        |
| DMA                  | À valider davantage              |
| Synchronisation SH-2 | À corriger                       |
| Synchronisation VDP  | À corriger                       |
| Savestates           | Bon                              |
| Reprise PCM          | Validée sur les scénarios testés |
| Optimisations        | Non réalisées                    |

**Je conserverais le commit**, mais je ne considérerais pas encore PWM32X comme terminé.

Les corrections temporelles sont prioritaires sur les optimisations de performances.

J'ai audité les modifications du commit, les principaux raccordements matériels, les tests ajoutés et les sources de référence. Les 202 tests réussis et la compilation des 24 modules sont rapportés dans son [document de suivi](https://github.com/overthetop78/Retro-Media-Lab/blob/osd-support/docs/emulation/pwm32x-corrections.md?utm_source=chatgpt.com), mais je ne les ai pas exécutés personnellement. Aucun fichier modifié.

## Document 2 — code précis et ordre des optimisations

Il faut effectivement lui donner des modifications précises, et pas simplement des pistes d'optimisation qu'il risque d'interpréter à sa manière.

Voici ce que je préconise pour PWM32X, **après correction et validation du comportement matériel**. Le code ci-dessous se base sur les fichiers du commit `6b77750`.

## **1. Supprimer les divisions répétitives dans&#x20;**`ConvertSample()`

**Fichier :** `Pwm32X.Audio.cs`

Actuellement, chaque période PWM peut entraîner deux divisions entières. Pourtant, la période reste généralement constante pendant de nombreux échantillons.

La largeur d'impulsion étant codée sur 12 bits, il n'existe que 4 096 valeurs possibles.

Une table de conversion de 8 Kio permet de remplacer les divisions par des accès mémoire.

```
private readonly short[] _conversionTable = new short[4096];
private int _conversionPeriod = -1;

private void UpdateConversionTable(int period)
{
    if (_conversionPeriod == period)
        return;

    for (int sample = 0; sample < 4096; sample++)
    {
        _conversionTable[sample] = (short)Math.Clamp(
            (sample * 2 - period) * 16384 / period,
            short.MinValue,
            short.MaxValue);
    }

    _conversionPeriod = period;
}

private int ConvertSample(int sample)
{
    return _conversionTable[sample];
}
```

Appeler `UpdateConversionTable(Period)` avant la boucle de génération et après chaque changement effectif de période.

La table étant une donnée dérivée, elle ne doit pas être sérialisée.

**Attention :** cette formule reprend exactement le calcul actuel de RML. Si la comparaison matérielle impose de corriger cette formule, il faudra utiliser la formule corrigée dans la table.

Cette optimisation doit être mesurée : si les jeux changent constamment la période, reconstruire 4 096 valeurs pourrait coûter davantage que les divisions supprimées.

Une alternative moins coûteuse en mémoire consiste à mémoriser le dernier échantillon converti de chaque canal et à ne refaire le calcul que lorsque l'échantillon ou la période change. Je testerais cette solution en premier.

## **2. Supprimer les modulos dans les FIFO**

**Fichiers :** `Pwm32X.Fifo.cs` et `Pwm32X.Timing.cs`

Actuellement, les opérations FIFO utilisent régulièrement `% 3`.

Centraliser l'avancement des indices et la consommation dans `Pwm32X.Fifo.cs` :

```
[MethodImpl(MethodImplOptions.AggressiveInlining)]
private static int NextFifoIndex(int index)
{
    return index == 2 ? 0 : index + 1;
}

private void Push(int channel, ushort value)
{
    int head = _head[channel];
    int count = _count[channel];

    if (count == 3)
    {
        head = NextFifoIndex(head);
        _head[channel] = head;
        count--;
    }

    int index = head + count;

    if (index >= 3)
        index -= 3;

    _fifo[channel * 3 + index] =
        (ushort)((value - 1) & 4095);

    _count[channel] = count + 1;
}

[MethodImpl(MethodImplOptions.AggressiveInlining)]
private void ConsumeFifo(int channel)
{
    if (_count[channel] == 0)
        return;

    int head = _head[channel];

    _sample[channel] = _fifo[channel * 3 + head];
    _head[channel] = NextFifoIndex(head);
    _count[channel]--;
}
```

Ajouter l'import :

```
using System.Runtime.CompilerServices;
```

Dans `Pwm32X.Timing.cs`, remplacer la boucle de consommation actuelle par :

```
ConsumeFifo(0);
ConsumeFifo(1);
```

Cela conserve exactement le comportement des FIFO, notamment le remplacement de la plus ancienne donnée lorsqu'elles sont pleines.

Le gain reste à mesurer, car le JIT optimise déjà certaines divisions et certains modulos constants.

## **3. Éviter les appels inutiles à&#x20;**`AddDeltaFast()`

**Fichier :** `Pwm32X.Audio.cs`

Remplacer `PublishOutput()` par :

```
[MethodImpl(MethodImplOptions.AggressiveInlining)]
private void PublishOutput(uint tick, int left, int right)
{
    int deltaLeft = left - _lastLeft;
    int deltaRight = right - _lastRight;

    if ((deltaLeft | deltaRight) == 0)
        return;

    _output.AddDeltaFast(tick, deltaLeft, deltaRight);

    _lastLeft = left;
    _lastRight = right;
}
```

`BandLimitedBuffer.AddDeltaFast()` possède déjà une vérification des deltas nuls. Le bénéfice éventuel est donc uniquement d'éviter l'appel et les écritures redondantes.

Si le JIT produit déjà un code équivalent, ne pas conserver cette modification pour rien.

## **4. Regrouper les périodes PWM sans changement**

**Fichier :** `Pwm32X.Timing.cs`

C'est potentiellement l'optimisation la plus intéressante.

Actuellement, chaque période PWM est traitée individuellement, même lorsque :

- Les deux FIFO sont vides.
- L'amplitude reste constante.
- Aucun registre n'a changé.
- Aucune interruption ne doit encore être déclenchée.

Il faut calculer directement le nombre de périodes pouvant être ignorées avant le prochain événement observable.

```
private long SkipStablePeriods(long targetTime, int period)
{
    if (_count[0] != 0 || _count[1] != 0)
        return 0;

    long periodTime = period * 7L;

    long availablePeriods =
        (targetTime - _nextTick) / periodTime + 1;

    int timer = (_control >> 8) & 15;
    int irqInterval = timer == 0 ? 16 : timer;

    // Ne jamais franchir une échéance IRQ/DMA.
    int beforeInterrupt = irqInterval - _periods - 1;

    long skipped = Math.Min(
        availablePeriods,
        beforeInterrupt);

    if (skipped <= 0)
        return 0;

    _periods += (int)skipped;
    _nextTick += skipped * periodTime;

    return skipped;
}
```

Cette méthode doit être appelée dans la boucle **après le traitement normal d'une première période**, lorsque l'amplitude correspondant aux registres actuels a effectivement été publiée.

Elle ne doit jamais franchir :

- Une échéance IRQ ou DMA.
- Une écriture de registre.
- Une modification de FIFO.
- Une modification de période ou de routage audio.

Le scheduler doit également être adapté pour ne pas réveiller systématiquement les SH-2 à chaque période PWM si aucun changement matériel observable ne peut se produire avant l'échéance suivante.

C'est cette dernière optimisation qui pourrait apporter le gain le plus significatif, car elle réduirait également les synchronisations entre les deux processeurs.

## **5. Supprimer les notifications IRQ redondantes**

**Fichier :** `Pwm32X.Interrupts.cs`

Pour les acquittements, remplacer :

```
public void Acknowledge()
{
    InterruptPending = false;
    InterruptChanged?.Invoke();
}
```

par :

```
public void Acknowledge()
{
    if (!InterruptPending)
        return;

    InterruptPending = false;
    InterruptChanged?.Invoke();
}
```

En revanche, **ne pas supprimer automatiquement les notifications périodiques dans&#x20;**`Timing.cs` lorsque l'IRQ est déjà active.

Ces notifications peuvent participer au renouvellement des requêtes DMA et à la remise en attente de l'interruption d'un des deux SH-2.

Il faut d'abord distinguer correctement les changements de niveau des IRQ, les événements périodiques PWM et les requêtes DMA. Ensuite seulement, éliminer les notifications réellement redondantes.

## **6. Optimisations supplémentaires**

| Optimisation          | Action précise                                                                          |
| --------------------- | --------------------------------------------------------------------------------------- |
| `Period` recalculé    | Mémoriser la période effective lors de l'écriture du registre Cycle                     |
| Routage gauche/droite | Décoder les modes lors de l'écriture du registre Control                                |
| Horloge cible         | Calculer une seule fois les conversions nécessaires avant la boucle                     |
| Sérialisation         | Remplacer les petits tableaux temporaires `int[]` par des `Span<int>` avec `stackalloc` |
| Dynarec PWM           | Ne pas en créer                                                                         |
| SIMD                  | Inutile à ce stade pour seulement deux canaux                                           |

Toutes les valeurs dérivées doivent être recalculées lors du reset et de la restauration, sans ajouter inutilement des données aux savestates.

## **7. Ordre de réalisation**

| Ordre | Modification                                               |
| ----- | ---------------------------------------------------------- |
| 1     | Terminer les corrections matérielles relevées dans l'audit |
| 2     | Mesurer les coûts réels du PWM et du scheduler             |
| 3     | Optimiser la conversion des amplitudes                     |
| 4     | Optimiser les opérations FIFO                              |
| 5     | Optimiser la publication des deltas                        |
| 6     | Regrouper les périodes stables                             |
| 7     | Réduire les synchronisations SH-2 inutiles                 |
| 8     | Optimiser les notifications IRQ/DMA                        |

**Consigne importante pour Codex :** appliquer et mesurer chaque optimisation séparément, conserver uniquement celles apportant un bénéfice démontré, avec PCM, cycles, FIFO, IRQ, DMA et états identiques.

Le code proposé est basé sur l'implémentation actuelle, mais n'a pas été compilé ni benchmarké. Il ne faut donc pas considérer les gains de performances comme acquis.
## Analyse matérielle avant application

A : PicoDrive utilise un gain fixe précalculé, borne la largeur à la période et centre sur 32768 ; ares emploie une représentation signée et un filtre DC. Ces conventions de normalisation ne sont pas équivalentes. Les sources ne suffisent pas à imposer une échelle PCM différente dans RML ; conserver la formule tant qu’aucune preuve matérielle de conversion n’est établie, comme demandé par l’audit.
B : le DREQ maintenu correspond au chemin ares PWM/DMAC (demande indépendante de l’IRQ). Ajouter une validation de reprogrammation et de dépassement FIFO, sans inventer une impulsion ou un acquittement DMA absent des références.
D : ares suspend la consommation au cycle 1 sans mettre explicitement le sample à zéro ; PicoDrive retourne sans consommer. Ne pas ajouter de silence instantané ou changer la phase du registre Cycle sans preuve supplémentaire.
C/E/F : corrections confirmées par le code et ares io-internal.cpp. Pour F, préserver la distinction entre écriture TM (octet haut SH-2) et modification du routage/octet bas/68000.
Références : https://github.com/ares-emulator/ares/blob/master/ares/md/m32x/io-internal.cpp ; https://github.com/ares-emulator/ares/blob/master/ares/md/m32x/pwm.cpp ; https://github.com/ares-emulator/ares/blob/master/ares/component/processor/sh2/sh7604/dma.cpp ; https://github.com/irixxxx/picodrive/blob/master/pico/32x/pwm.c .

Contexte PWM : utiliser les octets réservés 78–83 pour les trois latches et 88–95 pour la dernière date exacte ; signature interne 0x32a0002 afin de rejeter l’ancien contexte plutôt que restaurer une phase ou des latches manquants. Taille maintenue à 96 octets.

Validation document 1 : 79 tests puces et 31 tests d’intégration réussis. Les deux transferts DMA successifs (8 mots puis reprogrammation de 2 mots avant la période suivante) sont couverts dans les trois modes SH-2 ; les trois dernières entrées de FIFO sont vérifiées dans l’ordre. Le Busy VDP est vérifié après chaque subdivision d’un clock maître. La reprise PCM active et les contextes restent identiques. Journaux : artifacts/pwm32x-audit-chips-tests.log et artifacts/pwm32x-audit-machine-tests.log.

## Mesures isolées prévues pour le document 2

- [x] Créer temporairement `tests/RetroMediaLab.Chips.Tests/_PwmAuditReference/Pwm32X.*.cs` avec une copie de la version matérielle validée dans un espace de noms de référence, et `PwmAuditMeasurement.cs` dans le même dossier : comparer les deux versions dans le même processus, après chauffe, ordre A/B/B/A, sur flux stable, FIFO alimentées et périodes modifiées ; comparer empreinte PCM, contexte et compteurs IRQ. Mesurer des durées de composant, pas inventer des FPS de jeu.
- [x] Modifier séparément Audio (cache des deux conversions), Fifo/Timing (code fourni), Audio (publication conditionnelle), Timing (SkipStablePeriods fourni), NextEventTime (réveils limités aux événements observables), Interrupts (Acknowledge fourni). Mettre à jour la référence après chaque modification conservée, retirer uniquement le candidat non bénéfique.
- [x] Supprimer les seuls fichiers temporaires du dossier `_PwmAuditReference` après les mesures ; conserver les résultats dans ce document et les journaux de mesures utiles.
- [x] Relancer les tests permanents PWM/PCM et le build Debug complet, puis consigner les résultats.

Les mesures isolées sont synthétiques : aucune transposition à des FPS de jeu ne sera faite. Les suggestions « supplémentaires » (période/modes/stackalloc) ne sont pas un ordre de modifier ces chemins sans gain démontré et restent hors des huit étapes explicites si elles ne sont pas nécessaires.

Candidat 1 (alternative explicitement recommandée dans le document 2) : modifier Audio.cs pour mémoriser sample/période/résultat de chaque canal ; modifier Reset et LoadContext pour invalider ces deux caches dérivés ; conserver exactement la formule et les arrondis. Aucun cache dans les savestates.

### Mesures initiales (Debug, composant synthétique)

- Contrôle identique, scénario 0 : référence 27.996 ms, candidat 27.610 ms ; débit +1.40 %.
- Contrôle identique, scénario 1 : référence 72.823 ms, candidat 70.644 ms ; débit +3.08 %.
- Contrôle identique, scénario 2 : référence 32.939 ms, candidat 30.468 ms ; débit +8.11 %.
- Cache des deux dernières conversions — retiré, scénario 0 : référence 30.006 ms, candidat 29.611 ms ; débit +1.34 %.
- Cache des deux dernières conversions — retiré, scénario 1 : référence 75.336 ms, candidat 76.383 ms ; débit -1.37 %.
- Cache des deux dernières conversions — retiré, scénario 2 : référence 31.400 ms, candidat 34.131 ms ; débit -8.00 %.

Ces fenêtres initiales de 10000 trames synthétiques montrent une dispersion importante ; aucune optimisation faible n’est conservée sur ces résultats. Allonger les fenêtres suivantes à 100000 trames pour les changements peu coûteux. Tester d’abord la table proposée sur les mêmes 10000 trames : la reconstruction en période variable doit être évaluée avant d’engager une mesure longue.

Table de conversion : testée avec mise à jour avant la génération et à l’écriture Cycle, comme fourni. Les changements fréquents de période imposent la reconstruction de 4096 valeurs et dégradent fortement ce scénario ; table retirée, formule originale conservée. Journal : artifacts/pwm32x-opt-1-table-final.log.

FIFO : retirée après confirmation prolongée (8 paires de 200000 trames stables). Des gains existent sur le scénario de périodes variables, mais le flux stable donne des résultats de signes différents ; pas de bénéfice suffisamment uniforme/reproductible pour conserver ce changement arithmétique. Journaux opt-2-fifo et opt-2-fifo-stable-confirm.

Action de mesure supplémentaire demandée : créer temporairement `LocalEmulationTests/_PwmAuditReference/PwmSchedulerMeasurement.cs` pour chronométrer la machine 32X synthétique, avec/sans PWM et avec DMA effectif, relever cycles des deux SH-2, transferts DMA, IRQ, phase VDP et empreintes PCM/contexte. Comparer les journaux avant et après réduction des réveils ; supprimer ce fichier temporaire après usage.

Publication conditionnelle : retirée. Sur 100000 trames et 4 paires, les durées augmentent en moyenne dans les trois scénarios (flux stable, FIFO alimentées, période variable), sans gain reproductible. Journal artifacts/pwm32x-opt-3-publish.log. Les vérifications de delta nul restent centralisées dans le rééchantillonneur.

Profil de raccordement (machine synthétique, Debug, 200 trames après chauffe) : environ 3,3 s pour les trois passages avec/sans PWM et avec DMA. Les notifications PWM/IRQ mesurées représentent environ 3 ms cumulées, contre 200000 transferts DMA observés dans le scénario DMA. Les traitements des callbacks ne dominent donc pas ce scénario ; aucune promesse de gain global.

Regroupement : appliquer SkipStablePeriods après une période normale, avec deux précautions indispensables au code fourni : retourner zéro si targetTime < _nextTick (la division négative C# tronque vers zéro), et ne pas grouper après une écriture réentrante de registre/FIFO. Utiliser un numéro de modification dérivé non sérialisé pour cette dernière condition. Ne supprimer aucune notification périodique.

Premier regroupement : gain net sur les grandes avancées stables, mais aucun gain lorsque l’appelant réveille encore chaque période. Le contrôle réentrant ne doit pas compter chaque écriture FIFO : SkipStablePeriods vérifie déjà qu’elles sont vides. Limiter la version aux écritures Control/Cycle et contrôler la version uniquement autour du callback périodique ; éviter un travail supplémentaire par échantillon FIFO. L’adaptation des échéances du scheduler est donc nécessaire et sera mesurée séparément.

Étape synchronisations : comparer séparément à la version avec regroupement déjà mesurée. Modifier NextEventTime pour proposer l’IRQ/DMA suivante uniquement après publication normale d’une période, FIFO vides et réglages inchangés. Un indicateur dérivé est invalidé aux écritures Control/Cycle, Reset et LoadContext ; il n’est pas sérialisé. Toutes les périodes occupées restent des échéances ; les accès registres mettent toujours le PWM à jour à leur date exacte. La boucle SkipStablePeriods ne franchit pas la prochaine interruption.

Validation structurelle supplémentaire (demande de comparaison DMA/cycles/VDP) : modifier Mega32XChipTests pour comparer une avance fine à une avance groupée avec événements IRQ/DREQ datés, remplissages et changements de période réentrants, PCM et contexte de buffer complets. Activer le PWM dans le test Busy VDP. Ajouter les compteurs d’événements DMA et réveils aux mesures temporaires. Tester ensuite Acknowledge fourni, isolément, sans toucher les notifications périodiques ; retirer ce candidat sans bénéfice reproductible.

Acknowledge conditionnel : testé seul puis retiré, résultats de signes différents sur les quatre paires. Aucune notification périodique ni remise en attente d’IRQ/DMA n’est supprimée. Journal opt-6-ack.

Dernière comparaison : reconstruire dans les seuls fichiers temporaires la référence matérielle sans regroupement ni réduction des réveils (retirer uniquement ces ajouts dérivés), puis comparer le résultat final à cette référence et relever explicitement événements DMA/réveils. Aucune modification du code matériel de production pour cette référence.

Contrôle final : les compteurs DMA, cycles SH-2, IRQ, PCM et VDP concordent, mais l’empreinte complète de la machine diffère dans le scénario DMA. Ne pas masquer cette différence ni conclure au gain machine : capturer temporairement les deux contextes dans artifacts (pwm32x-profile-before-2.state / after-2.state), identifier les offsets concernés puis supprimer ces deux fichiers. La version candidate des sept sources PWM est conservée en mémoire pendant la mesure de référence, sans modifier les autres sources. Restaurer ensuite exactement ces sources candidates. Les autres optimisations rejetées ne sont pas réintroduites.

### Localisation de la divergence demandée

- [x] Modifier temporairement `Mega32X.Polling.cs` et `Mega32X.Scheduling.cs` pour exposer une trace bornée des lectures détectées, entrées/sorties de polling, tranches SH-2, PC/cycles/branche et échéance PWM ; modifier le test temporaire `PwmSchedulerMeasurement.cs` pour recueillir cette trace au premier transfert DMA. Comparer les versions avec et sans coalescence, sans modifier les assertions.
- [x] Modifier les seuls fichiers responsables de la cause démontrée et ajouter le test autonome de non-régression correspondant ; conserver les protections, dates et états architecturaux.
- [x] Supprimer cette instrumentation des sources et du test temporaire après diagnostic, ainsi que les deux captures binaires temporaires ; consigner la cause et les validations ici.

Les trois octets distincts sont le PC SH-2 maître (0x0600020a/0x06000208), son état de branche (2/0) et le PC mémorisé par le détecteur (0x06000206/0x06000204). Ce ne sont pas des champs à exclure de la comparaison. Le DMAC appelle actuellement le même `Read16/Read32` externe que les lectures CPU ; dans le bus 32X, ces appels alimentent `PollRead`. Cette chaîne doit être vérifiée par la trace avant toute correction.

Trace confirmée : dès le cycle 7344179, le DMAC lit 0x06000300 alors que le CPU exécute BRA/NOP à 0x06000204/206 ; au cycle 7344203, ces seules lectures déclenchent `enter-polling`. Première différence des tranches dans la trace au cycle 20016762 : cible 20017000 sans coalescence, 20017014 avec. Au cycle commun 20017014, la lecture DMA observe PC=0x06000206/branche=2 contre PC=0x06000204/branche=0. `CompleteInstruction()` consomme une demande `_yield` issue du DMA et remplit artificiellement le reste de sa tranche. Journaux : pwm32x-divergence-every-edge.log / pwm32x-divergence-coalesced.log. Ne modifier ni les attentes ni le PC pour les faire concorder.

Sous-actions de correction de cette cause, dans l’ordre :

- [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Contracts/ISh2Bus.cs` : ajouter `ReadDma8/16/32`, dont les implémentations par défaut délèguent aux lectures existantes ; modifier `Controllers/Hitachi/SH7095/Sh7095.cs/TransferDma` pour appeler ces méthodes. Les écritures DMA continuent à réveiller les CPU concernés ; aucune durée ni convention de DREQ modifiée.
- [x] Modifier `Mega32X.Bus.cs/Sh2Bus` : implémenter ces lectures sans détecteur de boucle, réutiliser `Read16Core(..., false)` et extraire `Read32Core(address, bool poll)` pour partager exactement les décodages et effets de registre existants. Préserver les lectures CPU avec `poll=true`.
- [x] Modifier `Sh7095TimerTests.cs` pour vérifier la sélection du chemin DMA selon la largeur ; modifier `Mega32XIntegrationTests.cs` pour vérifier qu’un DMA RAM répété ne suspend pas une boucle BRA/NOP dans les trois moteurs SH-2. Ajouter, conformément à la précision utilisateur, un contrôle autonome de lecture CPU dans un delay slot : résolution du branchement avant suspension et réveil par une écriture mémoire DMA. Exécuter ces tests avant de comparer de nouveau les deux variantes de l’échéance PWM avec le même protocole et toutes les empreintes intactes.
- [x] Restaurer le getter candidat `Pwm32X.Timing.cs/NextEventTime`, supprimer les trois ajouts de trace dans Polling/Scheduling et le raccordement de trace du test temporaire après comparaison ; conserver uniquement la correction validée.

Correction DMA vérifiée : 11 tests SH7095, puis 6 nouveaux cas machine (3 moteurs pour chaque scénario). Les écritures DMA continuent à réveiller l’adresse surveillée. Le test CPU lit dans le delay slot de BRA : le branchement est complètement résolu avant la suspension. Aucune modification du moteur SH-2 n’était nécessaire pour ce dernier comportement.

Les deux variantes avec la même correction DMA donnent désormais exactement le même contexte machine SHA256 `3AF31A65FF2C893B3D30F3E3EEDA110B4C4878E5807DB12153619C1E3301476F`, PCM `11710060858734244373`, cycles `84147595/84147595`, IRQ `25601`, DMA `200000` et VDP `245AC85910A178127CFE3C3B2DE792230F8172A94361FA0B0978FDC969B1246A`. Assertions ajoutées à la mesure temporaire pour comparer tous ces résultats. Durées 4445,982/4475,183 ms : ce passage ne démontre aucun gain machine. Journaux : pwm32x-dma-polling-corrected-every-edge.log et pwm32x-dma-polling-corrected-coalesced.log. Traces retirées, deux captures binaires supprimées.

### Bilan des propositions du document 2 avant mesure du jeu

| Proposition | Décision / résultat |
| --- | --- |
| Cache des deux conversions / table de 4096 valeurs | Retirés ; absence de gain reproductible pour le cache, reconstruction de table fortement défavorable aux changements de période. |
| Indices FIFO sans modulo | Retirés ; signes divergents lors de la confirmation prolongée. |
| Publication conditionnelle | Retirée ; durées moyennes supérieures dans les trois scénarios. |
| Regroupement des périodes stables | Candidat conservé : 316,229 → 239,537 ms sur flux stable, 305,637 → 250,018 ms sur période variable ; 751,468 → 749,015 ms avec FIFO alimentées, sans gain établi dans ce dernier cas. 4 paires, 100000 trames synthétiques, Debug. |
| Échéance limitée aux événements observables | 4285714 → 1428572 appels de réveil dans le scénario synthétique (−66,7 %), événements DMA inchangés 1428571. 384,680 → 378,750 ms en moyenne, signes différents selon les paires : aucun gain de temps reproductible établi pour ce scénario. Validation sur jeu encore nécessaire. |
| Acknowledge conditionnel | Retiré ; résultats de signes différents. Notifications périodiques conservées. |

Référence du tableau : `artifacts/pwm32x-opt-final-component.log`. Les résultats temporels concernent le composant synthétique, pas des FPS de jeu ni des FPS affichés dans RML. La correction fonctionnelle des lectures DMA est indépendante de la décision de conserver ou de retirer la coalescence.

### Mesure sur jeu demandée après résolution de la divergence

L’utilisateur signale pendant cette mesure qu’il joue simultanément sur la machine. Les valeurs sont donc relevées sous charge concurrente : ne pas attribuer une baisse absolue à cette modification et ne pas conclure à un gain ou une régression de faible amplitude. Les contrôles exacts PCM/état/cycles restent obligatoires.

Premier passage réel : la capture confirme le menu de Doom, pas une partie. Résultats provisoires à ne pas qualifier de gameplay : A 9,538 / 11,103 / 12,329 ; B 11,522 / 12,516 / 14,857 ; B 10,820 / 12,285 / 14,415 ; A 9,683 / 12,405 / 13,946 FPS (min/moy/max). Les quatre états complets sont identiques (`694D56B440EA3AD85CD099C565DA5B9410D12170267AE9338909AEDF37B2D790`) et PCM identique (`57633132674157741`). A = toutes périodes ; B = échéances observables. Pas de conclusion de gain sous charge concurrente.

Action concrète pour atteindre la partie dans le même test temporaire : modifier la séquence avec Start à la trame 180 puis A aux trames 300 et 420, préparer 480 trames au total et déplacer la capture avant les passages chronométrés pour identifier la scène. Ne modifier aucun code de production pour démarrer le jeu. ROM SHA256 : `12275E2B18CCF5606B97A6C26BF9A8B206AF385C43343977DEDAD6A37C66AB7B`.

Contrôle d’affichage demandé par l’utilisateur : la capture de préparation montre le tampon hôte complet 1024×626 et le menu, alors que la mesure a lieu 170 trames plus tard. Modifier uniquement le test temporaire pour capturer la fin de la fenêtre réellement mesurée, aux dimensions et à l’origine du viewport VDP. Rejouer une seule fois la référence jusqu’à cette trame, avec l’assertion du SHA256 complet déjà obtenu `50A10E143E0314A9E4152CC7E604B0BED38DAEDB7E51F53EC16D68BC577C0C9C`, sans réinterpréter un menu comme du gameplay ni masquer une anomalie 3D. Ce contrôle ne constitue pas un nouveau comparatif de performances.

Contrôle terminé : l’assertion du contexte complet a réussi et la capture recadrée est 320×240 (PAL). Le décor 3D est visible derrière le menu. Le noir extérieur provenait du tampon hôte 1024×626, sans anomalie de présentation RML démontrée. La seconde séquence atteint encore un menu superposé au décor : ne pas qualifier cette mesure de partie jouable. Aucun autre code de jeu, d’entrée ou de rendu n’est modifié pour forcer le résultat.

| Passage, Debug normal, moteurs natifs 68000/SH-2, PAL, machine SegaEmu complète hors présentation RML | Min / Moy / Max FPS |
| --- | --- |
| A — chaque période PWM | 1,267 / 3,165 / 7,976 |
| B — événements observables | 1,286 / 2,949 / 7,117 |
| B — événements observables | 1,148 / 2,682 / 6,690 |
| A — chaque période PWM | 1,025 / 2,490 / 6,472 |

Même ROM, état initial en mémoire, entrées et chauffe de 50 trames ; 120 trames mesurées en 6 fenêtres de 20. Les quatre passages retrouvent exactement le même contexte complet `50A10E143E0314A9E4152CC7E604B0BED38DAEDB7E51F53EC16D68BC577C0C9C`, PCM `1910377621835846637`, cycles des deux SH-2 et contexte VDP. Journal : `pwm32x-doom-gameplay-debug-abba.log` (le nom du journal ne constitue pas une confirmation de gameplay). Contrôle visuel : `pwm32x-doom-measured-frame.log`. Le replay de contrôle n’entre pas dans le comparatif temporel.

Sélection effective : `MachineResources.UseDynamicCpuBlocks=true`, `UseNative68000Blocks=true`, donc SH-2 `UseCompiledBlocks=true` et `UseX64RegisterBlocks=true` via le constructeur existant Mega32X ; autres options CPU à leurs valeurs par défaut. Ne pas assimiler cette sélection à toutes les options expérimentales Full/Multi/InlineIdle des anciens relevés. Ressources de la fixture machine existante, fournisseur de firmware retournant zéro : bootstrap 32X de remplacement déjà présent dans SegaEmu, sans BIOS externe ajouté. Ces différences font partie des limites du rapprochement historique.

Charge concurrente signalée par l’utilisateur : aucune conclusion causale de gain/régression de FPS sur ces passages. La correction fonctionnelle DMA est validée indépendamment ; la réduction déterministe des réveils est démontrée sur le scénario synthétique. Le gain en pleine partie et sans charge concurrente reste non établi. Ne pas supprimer la correction DMA pour retrouver l’ancienne suspension erronée du CPU.

- [x] Modifier temporairement `Pwm32X.Timing.cs` avec un sélecteur privé de mesure qui remet seulement NextEventTime à chaque période ; modifier `PwmSchedulerMeasurement.cs` pour exécuter Doom (32X) (E) [!], en machine SegaEmu complète, Debug normal, moteurs natifs 68000/SH-2, PAL, rendu logiciel actif et PCM actif, sans présentation RML ni limiteur. Les deux variantes incluent la correction DMA et le regroupement ; comparer uniquement la réduction des réveils dans le même processus, A/B/B/A depuis un même état en mémoire, avec chauffe identique, fenêtres de 20 trames et comparaisons exactes PCM/état/VDP/cycles. Préparer une séquence Start identique ; sauvegarder une capture temporaire pour identifier la scène réellement mesurée.
- [x] Modifier ce document pour consigner la scène réellement atteinte, les FPS min/moy/max et les limites de la mesure. Ne pas qualifier un écran de démarrage de partie jouable. Retirer un candidat qui présente une régression confirmée ; ne pas annoncer un bénéfice absent des mesures.
- [x] Supprimer le sélecteur temporaire, les deux dossiers de tests temporaires et leur seule capture temporaire après inspection, puis reconstruire les tests permanents et le build Debug complet avec tous les modules.

### Repères Debug interpréteur retrouvés à la demande utilisateur

Le relevé [SegaEmu-tests-autres-jeux.md](../projects/emulations/Sega/SegaEmu-tests-autres-jeux.md), section « Debug - FPS finaux » du diagnostic des attentes natives SH-2 (17 novembre), donne pour Doom : **18,30 FPS interpréteur**, **15,76 FPS natif précédent**, **16,23 FPS natif avec attentes x64**, sur 900 trames après 60 de chauffe. Un relevé plus ancien dans [SegaEmu-32X-recherche.md](../projects/emulations/Sega/SegaEmu-32X-recherche.md) donne 16,12 puis 14,22 FPS Debug sur 600 trames depuis le démarrage.

Ces repères permettent bien une appréciation grossière, même sous charge concurrente : les derniers 2,49–3,17 FPS ne sont pas un niveau satisfaisant face aux 18,30 FPS interpréteur historiques. En revanche, la scène, les entrées, la fenêtre et les sélections natives diffèrent ; cet écart brut n’identifie pas la correction PWM comme responsable. Aucun « gain de FPS validé » n’est annoncé sur cette base. Inversement, dépasser une référence antérieure malgré la charge concurrente serait un indice favorable, et ne serait pas écarté pour ce seul motif.

Nettoyage effectué : neuf sources de tests temporaires et leurs deux dossiers, sélecteur de comparaison, traces, deux captures binaires et PNG temporaire supprimés. Tests permanents puces reconstruits : **52 réussites, zéro échec**, journal `artifacts/pwm32x-final-chips-tests.log`. Validation machine et build final en cours.

### Dernier contrôle de réentrance avant clôture

- [x] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/Mega32XChipTests.cs` : ajouter un cas autonome où le callback IRQ appelle Reset uniquement lorsque l’IRQ est pendante ; comparer le contexte PWM complet à celui d’une puce réinitialisée. Le regroupement ne doit jamais poursuivre avec la période d’avant Reset. Exécuter ce cas pour vérifier le défaut identifié à la lecture.
- [ ] Modifier `Pwm32X.Timing.cs/SkipStablePeriods` pour refuser le regroupement si `_outputReady` a été invalidé par Reset/LoadContext réentrant ; ne modifier ni Reset ni les délais matériels. Relancer le groupe permanent PWM/SH7095/buffer et les tests machine concernés, puis refaire le build final après gel des sources.

Sans suite dans la version livrée : ce garde a été testé, puis supprimé avec le regroupement sur demande explicite de l’utilisateur. Cette case historique n’est pas déclarée livrée et ne constitue pas un travail restant à reprendre. Le test matériel de Reset est conservé et réussit sans regroupement.

### Nouveau contrôle FPS demandé après arrêt du jeu concurrent

Le contrôle de Reset a reproduit la différence prévue : compteur de périodes 15 au lieu de 0, premier écart à l’octet 36 du contexte. Preuve : `artifacts/pwm32x-reset-before-guard.log`. Le garde utilise l’indicateur de validité déjà existant `_outputReady`, invalidé par Reset/LoadContext, sans nouvelle synchronisation. Premier build complet réussi avant ce dernier garde : `pwm32x-final-debug-build.log`, code 0, application et 24 modules annoncés par le script ; ce n’est pas encore la validation du code final après le garde.

- [x] Modifier le suivi avec le protocole et créer uniquement `tests/RetroMediaLab.LocalEmulationTests/Pwm32XFpsTemporaryTests.cs` pour mesurer Doom PAL en Debug normal, interpréteur puis natif ; réintroduire uniquement le sélecteur privé temporaire `_auditEveryEdge` dans Timing.cs pour comparer les échéances dans un même processus, puis le retirer. Utiliser un même état préparé, la même chauffe et des fenêtres identiques. Comparer les moteurs homologues avant/après la réduction des réveils avec la même correction DMA. Ne pas exiger une égalité entre interpréteur et natif pour masquer leurs différences propres ; exiger PCM/états/cycles identiques entre homologues. Capturer la trame mesurée aux dimensions du viewport, pas le tampon hôte entier.
- [x] Modifier ce document avec les FPS min/moy/max sans charge concurrente et les repères historiques, puis supprimer ce seul test et ses artefacts temporaires ; reconstruire les tests permanents pour ne pas conserver l’instrumentation dans leurs DLL.

Protocole du contrôle supplémentaire : scène préparée en interpréteur jusqu’à la trame 480 avec la séquence déjà décrite (Start 180, A 300/420), puis état partagé en mémoire. Pour chaque moteur, quatre passages A/B/B/A, 50 trames de chauffe et 60 mesurées en trois fenêtres de 20. Source et formule PWM identiques dans A et B ; seule l’échéance de réveil change. Captures temporaires `artifacts/pwm32x-fps-interpreter.png` et `pwm32x-fps-native.png`, à supprimer après inspection. Aucune valeur issue de cette fenêtre ne sera présentée comme une comparaison causale avec les 900 trames historiques.

Le garde Reset est validé par les **53 tests puces** après correction, zéro échec. La comparaison FPS supplémentaire passe ensuite ; les reconstructions de clôture se feront après retrait du sélecteur.

## Clôture PWM32X demandée après les mesures sans jeu concurrent

- [x] Modifier `Pwm32X.Timing.cs` : retirer le regroupement `SkipStablePeriods`, l’échéance coalescée et le sélecteur temporaire ; revenir à chaque échéance PWM interne. Modifier `Pwm32X.cs`, `Pwm32X.Registers.cs` et `Pwm32X.Context.cs` pour retirer uniquement les champs et invalidations dérivés `_registerVersion`/`_outputReady`. Conserver les latches, les temps exacts, les corrections TM et la sérialisation validée.
- [x] Modifier uniquement les noms des deux tests de réentrance/granularité dans `Mega32XChipTests.cs` pour décrire le comportement matériel désormais conservé sans regroupement ; supprimer `Pwm32XFpsTemporaryTests.cs` et ses deux PNG temporaires. Ne modifier aucun moteur SH-2/68000 ni retirer la correction DMA validée.
- [x] Modifier ce suivi avec les FPS définitifs, la décision de retrait et le problème natif observé ; le documenter seulement. Exécuter uniquement les tests PWM concernés par le retrait et construire Debug avec les modules, vérifier l’exécutable et les 24 modules. Ne pas relancer les campagnes machine/audio déjà réussies, ni les benchmarks.
- [x] Clôturer ce lot dans ce document ; attendre l’indication utilisateur de la prochaine puce, sans choisir ni commencer un autre chantier.

Mesures après arrêt du jeu concurrent, Debug normal, même état initial, 50 trames de chauffe puis 60 mesurées (3 fenêtres de 20), ordre A/B/B/A pour chaque moteur :

| Moteur | Chaque période : min / moy / max | Réveils réduits : min / moy / max | Écart du débit moyen |
| --- | --- | --- | --- |
| Interpréteur | 17,474 / 18,047 / 18,627 | 17,609 / 18,043 / 18,432 | −0,022 % |
| Sélection native testée | 4,151 / 6,657 / 9,967 | 3,979 / 6,570 / 9,694 | −1,314 % |

Les moyennes agrégées sont calculées sur les mêmes 120 trames par variante ; min/max sur fenêtres de 20. Source : `artifacts/pwm32x-fps-debug-idle-abba.log`. Les huit passages donnent exactement le même PCM `13473266495340614455` et le même contexte complet `D5F0561E13FFC4AA7802AB3FF608235E619AFC62728E97628335A7570E278A53`. Aucun gain FPS démontré : retrait de la coalescence **et** du regroupement, malgré le bénéfice synthétique isolé de ce dernier. Les autres prototypes ont déjà été retirés.

Problème natif à conserver comme constat, hors périmètre de correction PWM32X : la sélection native testée atteint 6,657 FPS contre 18,047 en interpréteur sur cette fenêtre. Cela ne justifie aucun changement SH-2, 68000, bus ou dynarec dans ce lot. Les anciennes sélections Full/Multi/InlineIdle ne sont pas assimilées à ces réglages. La correction fonctionnelle séparant lectures DMA et polling CPU reste conservée ; aucune suppression de fidélité pour retrouver artificiellement des FPS.

Retrait effectué : les tests matériels conservés restent utiles sans regroupement (réinitialisation depuis IRQ, indépendance de la granularité des appels, PCM et dates IRQ/DMA). **36 tests PWM réussis, zéro échec**, journal `artifacts/pwm32x-closure-tests.log`. Aucune campagne machine/audio ni benchmark supplémentaire n’a été relancé pour cette clôture.

Action de nettoyage binaire comprise dans la suppression des instruments : après la compilation des modules, reconstruire uniquement le projet `RetroMediaLab.LocalEmulationTests` sans exécuter de test ni reconstruire ses dépendances, afin que sa DLL ne conserve pas la classe temporaire supprimée.

**Clôture du 4 décembre 2026 :** aucun prototype d’optimisation PWM conservé. Les corrections matérielles et leurs tests restent en place. Les FPS ci-dessus comparent les candidats avant leur retrait ; aucun nouveau FPS n’est attribué à la version finale après retrait.

`scripts/local-building.cmd --building=debug --modules=A` réussit (code 0), journal `artifacts/pwm32x-closure-debug-build.log`. Présence vérifiée de `build/Debug/Retro Media Lab/retromedialab.exe`, des 24 manifestes et de chaque assembly de module déclaré. Reconstruction de nettoyage du seul projet de tests avec `dotnet build ... -c Debug --no-restore --no-dependencies` : code 0, aucune exécution de tests, journal `artifacts/pwm32x-closure-tests-build.log`. Le test temporaire et ses PNG ont été supprimés ; les journaux de résultats sont conservés.

**PWM32X clôturé.** Prochaine puce : l’utilisateur a indiqué qu’il la précisera plus tard. Aucun chantier SH-2/68000 ni traitement d’une autre puce n’est lancé.
