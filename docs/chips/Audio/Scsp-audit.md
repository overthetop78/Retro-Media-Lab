# Exécution de l’audit Yamaha SCSP — YMF292

Référence de départ : 541ba0d0d. Les compléments à venir seront ajoutés à la suite ; seuls les comportements confirmés sont modifiés. Les trois moteurs sont conservés. Aucun agent local ou secondaire, aucun commit sans demande.

## Exécution ordonnée

- [x] 1. Références avant modification (§9).
  - [x] Créer docs/chips/Audio/Scsp-audit.md avec l’audit fourni intégral et ce suivi.
  - [x] Créer uniquement le contrôle temporaire nécessaire dans le projet Chips.Tests existant : séquence de registres/PCM déterministe identique Legacy/Pipeline/Scsp2, 1/8/32 slots, DSP128 instructions actif mesuré séparément ; écrire temps Debug/Release, PCM/états/IRQ dans artifacts/scsp-*.log. Prévoir la suppression des sources temporaires à la clôture, conserver les journaux.
  - [x] Écrire ici les références et les conditions du contrôle machine Saturn déterministe existant ; ne pas assimiler le débit de la puce aux FPS de la machine.
    - [x] Créer tests/RetroMediaLab.LocalEmulationTests/ScspMachineMeasurementTemporaryTests.cs : utiliser SaturnMachine existant, Sega Rally PAL local, sans threads, démarrage HLE identique, 5 images de chauffe et 20 images mesurées pour chaque moteur ; conserver les résultats Debug/Release dans artifacts/scsp-machine-*.log. Supprimer cette source temporaire à la clôture et conserver les journaux.
- [x] 2. Renommage et découpage (§1–3), sans modification algorithmique.
  - [x] Déplacer et renommer les quatre fichiers SCSP selon Constants/Contracts/Services et Legacy/Pipeline/Scsp2/Dsp prescrits ; modifier les seuls consommateurs identifiés, conserver les trois moteurs, leurs algorithmes et les formats d’état existants.
  - [x] Écrire les compilations ciblées et comparaison des corps/PCM/états et coûts avant/après ; corriger uniquement une régression introduite par le découpage.
  - [x] Créer temporairement tests/RetroMediaLab.Chips.Tests/SegaEmu/ScspReferenceTemporary/{SaturnScsp.cs,SaturnScsp2.cs,SaturnScspDsp.cs,SaturnScspDspInstruction.cs} depuis HEAD et ajouter le contrôle A/B/B/A Legacy32 au banc temporaire : mêmes appels et même processus, vérifier PCM puis coût Debug ; supprimer les quatre copies après contrôle, conserver le journal.
  - [x] Supprimer tests/RetroMediaLab.Chips.Tests/SegaEmu/ScspMeasurementTemporaryTests.cs et tests/RetroMediaLab.LocalEmulationTests/ScspMachineMeasurementTemporaryTests.cs après les comparaisons du découpage ; conserver les journaux et les protocoles.
- [ ] 3. Séparation d’intégration (§4).
  - [ ] Modifier les propriétaires Saturn/CD/MPEG/audio existants pour déplacer seulement CDDA/MPEG, commandes CD, disponibilité/publication de sortie, PAL/NTSC et propriété du thread ; conserver les entrées/mixage matériels et l’interface M68000 dans SCSP, sans nouvelle abstraction.
  - [ ] Écrire les validations ciblées de continuité/état/sortie et de libération des ressources dans finally ; détailler les fichiers/actions avant ce déplacement.
- [ ] 4. Défauts logiciels (§5, dans leur ordre).
  - [ ] Modifier les chemins DSP byte/long seulement après confirmation des tailles d’accès autorisées ; conserver les réserves non établies et leurs raisons ici.
  - [ ] Modifier le chemin DSP byte SCSP2 pour appeler WriteWordDirect(address & ~1u,word) ; valider uniquement l’écriture DSP8 multithread ciblée.
  - [ ] Modifier le traitement des échéances SCSP2 à zéro après analyse de la source : traiter l’événement courant avant la tranche suivante, aucun Math.Max temporel arbitraire.
  - [ ] Modifier les masques des IRQ sound/main avec leur pending spécifique, conformément aux deux conditions fournies ; valider les deux sources distinctes.
  - [ ] Écrire ici le raccordement DSP effectif des trois moteurs ; préserver Legacy/Scsp2 tant que leurs différences ne justifient aucune suppression, ne pas inventer un DSP commun AICA.
  - [ ] Modifier la génération SCSP2 pour dépendre du sampleCount matériel et limiter uniquement la publication selon le tampon hôte ; comparer état et PCM sur disponibilité variable.
  - [ ] Modifier la copie circulaire MPEG chez son propriétaire lors du déplacement, après politique de débordement explicitée ; aucun choix arbitraire silencieux.
- [ ] 5. Interpréteur DSP (§6).
  - [ ] Modifier le décodeur/SetMpro/exécution pour le prédécodage128, reconstruction reset/restauration sans sérialisation du cache ; préserver intégralement le pipeline mémoire SCSP.
  - [ ] Modifier les appels DSP internes vers les méthodes directes après contrôle des consommateurs externes ; mesurer séparément et conserver seulement les gains.
  - [ ] Conserver les conversions SCSP ; ne modifier leurs calculs sans mesure justifiant une correction/optimisation demandée.
- [ ] 6. Piste de dynarecs DSP (§7), non engagée : l’audit précise que le code du futur dynarec n’est pas encore définitif.
  - [ ] Ajouter ici les instructions du complément annoncé avant toute création de fichiers natifs ; ne pas transformer l’arborescence « envisageable » de l’audit en implémentation autorisée.
- [ ] 7. Optimisations supplémentaires (§8), dans l’ordre fourni.
  - [ ] Modifier et mesurer uniquement les candidats justifiés sur pipeline7 opérations, paramètres dérivés, registres, RAM et synchronisation ; ne pas fusionner les générateurs spécialisés sans bénéfice mesuré, consigner chaque décision ici.
- [ ] 8. Clôture ciblée (§9).
  - [ ] Écrire les comparatifs finaux, les réserves matérielles et les tests pertinents ; conserver références/journaux, supprimer seulement les sources temporaires et leurs montages, sans campagne générale RML/Dreamcast/backends graphiques.

Les actions complexes seront détaillées avant exécution. Les éléments matériellement incertains du document ne sont pas interprétés comme une autorisation d’inventer leur comportement.

## Références locales mesurées le 5 décembre 2026

Aucune source de production modifiée. Contrôle temporaire : `tests/RetroMediaLab.Chips.Tests/SegaEmu/ScspMeasurementTemporaryTests.cs`.

Protocole : .NET 10 x64, Debug normal puis Release, sans threads SCSP2 ; onde PCM16 déterministe de 4 096 valeurs, boucle, mêmes écritures de registres pour 1/8/32 slots ; chauffe d’au moins une seconde par scénario, reset puis rejeu fixe de 32 lots, cinq fenêtres de 64 × 256 échantillons. Les délégués privés sont liés une seule fois avant mesure. Le DSP séparé exécute 128 instructions actives avec mélange, multiplication, écriture TEMP et sorties d’effet ; cinq fenêtres de 8 192 échantillons après 1 024 appels de chauffe.

Un premier essai du banc était silencieux : le scénario omettait l’initialisation explicite des registres de fréquence et LFO après reset. Seul le scénario a été corrigé. Les premiers relevés Release étaient affectés par la compilation progressive du JIT ; les journaux initiaux sont conservés, mais la référence de comparaison est celle avec chauffe. Le reset et le rejeu fixe après chauffe évitent de comparer des phases différentes.

Temps minimum / moyen / maximum, en **µs par échantillon stéréo** :

| Chemin | Slots | Debug | Release |
| --- | ---: | ---: | ---: |
| Legacy | 1 | 0,033411 / 0,033914 / 0,034338 | 0,003662 / 0,003688 / 0,003772 |
| Legacy | 8 | 0,267767 / 0,278303 / 0,316876 | 0,035486 / 0,036694 / 0,037805 |
| Legacy | 32 | 1,144727 / 1,254293 / 1,309662 | 0,113617 / 0,113807 / 0,114398 |
| Pipeline | 1 | 19,113751 / 19,505199 / 19,919879 | 1,429510 / 1,440656 / 1,457770 |
| Pipeline | 8 | 20,124219 / 20,714116 / 21,331427 | 1,521234 / 1,567043 / 1,611267 |
| Pipeline | 32 | 22,212000 / 22,949811 / 23,857660 | 1,740637 / 2,039255 / 2,167963 |
| Scsp2 | 1 | 0,029541 / 0,030150 / 0,031573 | 0,002747 / 0,002748 / 0,002753 |
| Scsp2 | 8 | 0,219470 / 0,226344 / 0,234497 | 0,016656 / 0,017925 / 0,022577 |
| Scsp2 | 32 | 0,879687 / 0,891652 / 0,907806 | 0,064478 / 0,065151 / 0,067413 |

DSP128 : Debug **19,280408 / 21,466250 / 24,204102** ; Release **1,290161 / 1,379373 / 1,513464 µs/échantillon**. Sortie effet 0 : `FFFF8000` dans les deux builds.

Les empreintes PCM finales sont identiques entre Debug et Release pour chaque scénario ; aucune IRQ n’est activée dans cette référence. Ces vérifications ne constituent pas une validation des interruptions ni de l’intégralité de l’état interne.

| Slots | Legacy et Scsp2 | Pipeline |
| ---: | --- | --- |
| 1 | `297F82C81C61FF45` | `D5A150495FED4ADD` |
| 8 | `8A62DE2AFCC5AB25` | `84957F6C46DBC0FD` |
| 32 | `3453667C06F02225` | `B8357D801DA9A705` |

Journaux conservés : `artifacts/scsp-baseline-Debug-warm.log`, `artifacts/scsp-baseline-Release-warm.log` et premiers passages `artifacts/scsp-baseline-Debug.log`, `artifacts/scsp-baseline-Release.log`.

### Référence Saturn initiale

Le banc existant de cadence ne permet pas de choisir les trois moteurs : un contrôle temporaire dans LocalEmulationTests utilise donc directement le constructeur SaturnMachine existant, sans modifier la production. Support : `G:/Retro/CDROM/Sega/Saturn/Sega Rally Championship (Europe) (Made in EU)/Sega Rally Championship (Europe) (Made in EU).cue`. Région Europe, PAL50, BIOS HLE, pas de threads, mêmes entrées absentes, 5 images de chauffe et 20 mesurées. **Il s’agit du démarrage, pas d’une scène jouable ni d’une référence de débit stabilisée.** Le contrôle avant/après doit rejouer exactement cette même séquence ; aucune conclusion de gain faible ne sera tirée de ce seul passage.

| Moteur | Debug ms/image min / moy / max | Debug FPS | Release ms/image min / moy / max | Release FPS |
| --- | ---: | ---: | ---: | ---: |
| Legacy | 45,665 / 48,706 / 52,475 | 20,531 | 6,507 / 6,934 / 7,553 | 144,224 |
| Pipeline | 63,207 / 69,926 / 78,725 | 14,301 | 7,949 / 21,916 / 75,431 | 45,630 |
| Scsp2 | 44,379 / 51,235 / 58,028 | 19,518 | 33,923 / 37,190 / 43,440 | 26,889 |

PCM identique entre builds : Legacy/Pipeline `CE083321E9DD1E6D` pour 22 050 échantillons ; Scsp2 `32AD97BBCFB10F5F` pour 22 049 échantillons. Ces empreintes de démarrage ne prouvent pas que les trois moteurs produisent un audio matériellement identique. Journaux : `artifacts/scsp-machine-Debug.log`, `artifacts/scsp-machine-Release.log`.

Le contrôle local a aussi été complété par les empreintes des registres des slots, après mesure, dans `artifacts/scsp-baseline-Debug-final.log` et `artifacts/scsp-baseline-Release-final.log`. Elles complètent le PCM sans prétendre couvrir tout l’état interne, les IRQ actives ou les sauvegardes. Registres 1/8/32 slots : `5E1944918308A19F`, `B102D4A5051E4025`, `6ED0432DAC4A7F25`.

### Découpage à exécuter

Déplacer les membres existants, sans extraction de nouvelles méthodes ni modification des expressions. Conserver les espaces de noms pour ne pas modifier inutilement les API. Les types privés d’état restent privés et imbriqués dans des parties de la même classe ; les fichiers Contracts ne créent aucune interface supplémentaire. Ne pas créer de State.cs ou de constantes d’adresses fictives en l’absence de mécanisme existant correspondant. Remplacer les quatre noms de types prescrits dans leurs seuls consommateurs C#, tests temporaires compris. Préserver l’ordre des initialisateurs dans chaque famille ; comparer les textes des membres avant/après, hors renommage et ajout du mot-clé partial.

### Résultat du renommage et du découpage (§1–3)

Les quatre noms prescrits sont remplacés. Les trois seuls consommateurs de production sont mis à jour : SaturnMemory, SaturnMachine et ManagedCore. Les trois moteurs sont conservés dans Legacy/Pipeline/Scsp2 ; le DSP, ses états, ses conversions et ses registres sont séparés. Aucun nouveau calcul, appel ou mécanisme d’état n’a été ajouté. Comparaison syntaxique avec HEAD : **369 membres strictement identiques après les seuls renommages**, sans compter les commentaires/espaces. Les fichiers d’état inexistants, constantes d’adresses et méthodes de modulation autonomes n’ont pas été inventés pour remplir l’arborescence proposée.

Compilations ciblées Chips et Sega : Debug et Release réussies, zéro erreur. Les avertissements hors SCSP sont conservés. Journaux `artifacts/scsp-split-build-Debug.log`, `artifacts/scsp-split-sega-Debug.log`, `artifacts/scsp-split-build-Release.log`.

Comparaisons locales, temps moyens en µs/échantillon. Les pourcentages concernent le **temps** : positif = plus lent. Passages indépendants, non alternés ; ne pas les présenter comme des gains ou régressions causaux.

| Chemin | Slots | Debug avant → après | Écart temps | Release avant → après | Écart temps |
| --- | ---: | ---: | ---: | ---: | ---: |
| Legacy | 1 | 0.067218 → 0.054229 | -19.32 % | 0.003829 → 0.005427 | +41.73 % |
| Legacy | 8 | 0.302642 → 0.403217 | +33.23 % | 0.052896 → 0.049156 | -7.07 % |
| Legacy | 32 | 1.146097 → 1.602432 | +39.82 % | 0.159982 → 0.122979 | -23.13 % |
| Pipeline | 1 | 20.582920 → 22.182318 | +7.77 % | 1.709810 → 1.670095 | -2.32 % |
| Pipeline | 8 | 21.903093 → 22.118615 | +0.98 % | 1.777721 → 1.601448 | -9.92 % |
| Pipeline | 32 | 24.015320 → 25.405707 | +5.79 % | 2.298613 → 1.938622 | -15.66 % |
| Scsp2 | 1 | 0.030802 → 0.028597 | -7.16 % | 0.002184 → 0.003984 | +82.42 % |
| Scsp2 | 8 | 0.236088 → 0.222383 | -5.81 % | 0.029685 → 0.025258 | -14.91 % |
| Scsp2 | 32 | 0.952150 → 0.999552 | +4.98 % | 0.087861 → 0.068752 | -21.75 % |

Les neuf empreintes PCM et les neuf empreintes des registres de slots sont identiques avant/après, dans les deux builds. Sortie DSP128 `FFFF8000` inchangée. Temps DSP Debug 18,238618 → 18,414897 µs (+0,97 %) ; Release 1,576724 → 1,411392 µs (−10,49 %), sans conclusion causale sur ces passages isolés.

Le ralentissement apparent de Legacy Debug a motivé **un seul contrôle ciblé A/B/B/A**, avec les quatre sources originales de HEAD compilées temporairement dans le projet de tests. Même processus, mêmes registres/onde/32 slots, chauffe fixe de 4 096 lots par version, dix séries A/B/B/A de 64 × 256 échantillons ; méthodes liées par les mêmes délégués dans les deux versions. PCM strictement identique. Résultats :

| Legacy32 | Avant | Après | Écart de temps |
| --- | ---: | ---: | ---: |
| Debug | 1,201506 | 1,161708 µs/échantillon | −3,31 % |
| Release | 0,128057 | 0,116668 µs/échantillon | −8,89 % |

Le contrôle ne reproduit donc pas la baisse apparente. Ce découpage n’est pas présenté comme une nouvelle optimisation. Journaux : `artifacts/scsp-split-legacy32-abba-Debug.log`, `artifacts/scsp-split-legacy32-abba-Release.log`.

Rejeu Saturn, même protocole court de démarrage :

| Moteur | Debug FPS avant → après | Écart | Release FPS avant → après | Écart |
| --- | ---: | ---: | ---: | ---: |
| Legacy | 20,531 → 19,377 | −5,62 % | 144,224 → 98,326 | −31,83 % |
| Pipeline | 14,301 → 14,028 | −1,91 % | 45,630 → 38,899 | −14,75 % |
| Scsp2 | 19,518 → 18,963 | −2,84 % | 26,889 → 23,153 | −13,89 % |

PCM et nombre d’échantillons du démarrage strictement identiques avant/après et entre builds. **Ces baisses brutes restent visibles ; le protocole de démarrage court, notamment sous compilation progressive Release, ne démontre ni leur cause ni une absence de régression de la machine complète.** Le contrôle alterné local ci-dessus n’identifie aucune régression du chemin Legacy32. Aucune modification du scheduler, des CPU, de l’intégration ou d’un autre composant n’est faite pour compenser ces valeurs. Journaux machine avant/après conservés.

Les six sources temporaires (deux contrôles et quatre copies de référence) sont supprimées après validation. Aucun test permanent ajouté, aucune compilation générale des modules.

**Limite de ce lot :** §1–3 réalisés. Les déplacements d’intégration, corrections matérielles et optimisations suivantes restent ouverts ; l’audit original précise qu’il n’est pas définitif et qu’il ne faut pas lancer l’ensemble des modifications sur cette seule analyse. Aucun dynarec SCSP n’est inventé en attendant les compléments annoncés.

## Audit original fourni

# **Audit Yamaha SCSP — YMF292**

Dépôt : [Retro-Media-Lab C# — SCSP](https://github.com/overthetop78/Retro-Media-Lab/tree/541ba0d0d241f1de60025111f5abfeb3c6f57b96/src/RetroMediaLab.Chips/Audio/Yamaha/SCSP?utm_source=chatgpt.com), branche `osd-support`, révision `541ba0d`.

## **1. Emplacement et nomenclature**

Le classement dans `Chips/Audio/Yamaha/SCSP` est correct.

En revanche, la nomenclature actuelle utilise systématiquement le préfixe `Saturn`. Le SCSP est un composant Yamaha également utilisé dans d'autres systèmes Sega, notamment le Model 2 et le Model 3.

Il est préférable de le dissocier du nom de la console.

| Nom actuel                 | Nom proposé          |
| -------------------------- | -------------------- |
| `SaturnScsp`               | `Scsp`               |
| `SaturnScspDsp`            | `ScspDsp`            |
| `SaturnScspDspInstruction` | `ScspDspInstruction` |
| `SaturnScspDspInterface`   | `ScspDspInterface`   |

Conserver le dossier `SCSP`.

## **2. Organisation actuelle**

La situation est nettement moins propre que celle de l'AICA avant son audit.

Nombre de lignes par fichier

SaturnScsp.cs

**4 206**

SaturnScsp2.cs

**2 572**

SaturnScspDsp.cs

**268**

SaturnScspDspInstruction.cs

**48**

Le fichier principal atteint **146 Ko**, et le second **106 Ko**.

Plus problématique encore : il existe trois chemins de génération sonore dans la même classe, issus de différentes implémentations de Yabause :

- Le moteur historique (`Legacy`).
- Le moteur `NewScsp`.
- Le moteur `Scsp2`.

Le DSP dispose d'un interpréteur séparé, dont le cœur actuel est issu de Mednafen.

Il ne faut pas fusionner ou supprimer arbitrairement ces moteurs. Il faut d'abord déterminer leurs différences de fidélité, leurs fonctionnalités respectives et leurs performances.

## **3. Découpage proposé**

Il faut conserver les trois moteurs existants dans un premier temps, mais les séparer clairement. Le code commun au circuit ne doit pas être dupliqué entre les moteurs.

```
Yamaha/SCSP/
├── Constants/
│   ├── ScspConstants.cs
│   ├── ScspRegisterAddresses.cs
│   └── ScspTables.cs
├── Contracts/
│   ├── ScspRegisters.cs
│   ├── ScspSlotRegisters.cs
│   ├── ScspSlotState.cs
│   ├── ScspTimerState.cs
│   ├── ScspDspState.cs
│   ├── ScspDspInstruction.cs
│   └── ScspConnections.cs
└── Services/
    ├── Scsp.cs
    ├── Scsp.Lifecycle.cs
    ├── Scsp.Registers.cs
    ├── Scsp.Memory.cs
    ├── Scsp.Interrupts.cs
    ├── Scsp.Timers.cs
    ├── Scsp.Dma.cs
    ├── Scsp.Midi.cs
    ├── Scsp.Monitor.cs
    ├── Scsp.SoundCpu.cs
    ├── Scsp.Timing.cs
    ├── Scsp.State.cs
    ├── Dsp/
    │   ├── ScspDsp.cs
    │   ├── ScspDsp.Interpreter.cs
    │   ├── ScspDsp.Decoder.cs
    │   ├── ScspDsp.Registers.cs
    │   ├── ScspDsp.SampleFormat.cs
    │   └── ScspDsp.State.cs
    └── SoundGenerator/
        ├── Legacy/
        │   ├── Scsp.Legacy.cs
        │   ├── Scsp.Legacy.Registers.cs
        │   ├── Scsp.Legacy.Slots.cs
        │   ├── Scsp.Legacy.Envelope.cs
        │   ├── Scsp.Legacy.Pitch.cs
        │   ├── Scsp.Legacy.Lfo.cs
        │   ├── Scsp.Legacy.Mixer.cs
        │   └── Scsp.Legacy.Tables.cs
        ├── Pipeline/
        │   ├── Scsp.Pipeline.cs
        │   ├── Scsp.Pipeline.Registers.cs
        │   ├── Scsp.Pipeline.Slots.cs
        │   ├── Scsp.Pipeline.Envelope.cs
        │   ├── Scsp.Pipeline.Lfo.cs
        │   ├── Scsp.Pipeline.Modulation.cs
        │   └── Scsp.Pipeline.Mixer.cs
        └── Scsp2/
            ├── Scsp.Scsp2.cs
            ├── Scsp.Scsp2.Registers.cs
            ├── Scsp.Scsp2.Slots.cs
            ├── Scsp.Scsp2.Envelope.cs
            ├── Scsp.Scsp2.Pitch.cs
            ├── Scsp.Scsp2.Mixer.cs
            ├── Scsp.Scsp2.Generators.cs
            └── Scsp.Scsp2.Tables.cs
```

Les fichiers `State.cs` correspondent à une responsabilité à isoler ou à implémenter après vérification des mécanismes de sauvegarde existants.

### **Répartition des méthodes**

| Fichier                    | Méthodes actuelles à déplacer                                                                                |
| -------------------------- | ------------------------------------------------------------------------------------------------------------ |
| `Scsp.Interrupts.cs`       | `TriggerSoundInterrupt`, `CheckSoundInterrupts`, `CheckMainInterrupts`, `MainInterrupt`, `SoundInterrupt`    |
| `Scsp.Timers.cs`           | `UpdateTimers`, `UpdateLegacyTimer`, `UpdateNewTimer`, `TimerCyclesLeft`                                     |
| `Scsp.Dma.cs`              | `CompleteLegacyDma`, `ExecuteScsp2Dma`                                                                       |
| `Scsp.Midi.cs`             | `SendMidiInput`, `SendMidiOutput`, `ReadMidiInput`, `ReadMidiOutput`, `ReadScsp2MidiInput`                   |
| `Scsp.Registers.cs`        | `ReadByte`, `ReadWord`, `ReadLong`, `WriteByte`, `WriteWord`, `WriteLong`                                    |
| `Scsp.Memory.cs`           | `SoundRamRead*`, `SoundRamWrite*`                                                                            |
| `Scsp.SoundCpu.cs`         | `SoundCpuRead*`, `SoundCpuWrite*`, `StartSoundCpu`, `StopSoundCpu`, `ExecuteSoundCpu`, `UpdateSoundCpuFetch` |
| `Scsp.Monitor.cs`          | `UpdateMonitor`                                                                                              |
| `Scsp.Pipeline.cs`         | `Op1` à `Op7`, orchestration du pipeline                                                                     |
| `Scsp.Pipeline.Mixer.cs`   | `GenerateSample`                                                                                             |
| `Scsp.Legacy.Mixer.cs`     | `UpdateLegacySamples` et `MixLegacySlot*`                                                                    |
| `Scsp.Scsp2.Generators.cs` | Les 25 variantes `Generate*`                                                                                 |
| `ScspDsp.Interpreter.cs`   | `ExecuteInstruction`, `Execute`                                                                              |
| `ScspDsp.SampleFormat.cs`  | `FloatToInt`, `IntToFloat`                                                                                   |
| `ScspDsp.Registers.cs`     | Accès aux registres DSP                                                                                      |

Le premier découpage doit conserver strictement les trois comportements existants.

## **4. Éléments qui ne devraient pas appartenir au SCSP**

Comme pour l'AICA, la puce contient des responsabilités propres à son intégration dans la console.

| Élément actuel            | Destination appropriée       |
| ------------------------- | ---------------------------- |
| Tampons de secteurs CDDA  | Lecteur CD de la Saturn      |
| Réception audio MPEG      | Intégration du décodeur MPEG |
| `SetCdAudioPlaying`       | Contrôleur CD                |
| `SetCdTiming`             | Contrôleur CD                |
| `GetAudioSpace`           | Infrastructure audio         |
| `UpdateAudio`             | Infrastructure audio         |
| Gestion PAL/NTSC          | Intégration Saturn           |
| Gestion des threads SCSP2 | Scheduler de la machine      |
| Entrées audio externes    | À conserver dans SCSP        |
| Interface avec le M68000  | À conserver dans SCSP        |
| Implémentation du M68000  | À conserver dans Chips/CPU   |

Ne pas déplacer le mixage matériel des entrées externes avec les tampons CDDA.

## **5. Défauts logiciels identifiés**

### **5.1. Écritures DSP sur 8 et 32 bits incohérentes**

**Fichier :** `SaturnScsp.cs`.

Les écritures 16 bits dans COEF, MADRS et MPRO modifient effectivement le DSP.

En revanche, dans `WriteByteDirect()`, les moteurs autres que SCSP2 utilisent :

```
T1WriteByte(
    _registerRam,
    0x700 + ((address & 0x3FF) ^ 3),
    data);
return;
```

Ces écritures modifient un tampon de registres, mais pas les données utilisées par le DSP.

Le même problème existe dans `WriteLong()` :

```
if (!_useScsp2 && address >= 0x440)
{
    if (address is >= 0x700 and < 0xEE4)
        BitConverter.TryWriteBytes(
            _registerRam.AsSpan(
                0x700 + (int)(address & 0x3FF)),
            data);

    return;
}
```

Les lectures suivantes utilisent pourtant les véritables registres DSP.

**Il existe donc une incohérence entre les différents chemins d'accès aux registres.**

Pour les registres DSP dont l'accès sur 8 bits est autorisé, utiliser un chemin commun :

```
uint alignedAddress = address & ~1u;
int shift = (int)((address & 1) ^ 1) << 3;

ushort current = ReadWord(alignedAddress);

ushort updated = (ushort)(
    (current & ~(0xFF << shift)) |
    (data << shift));

WriteWordDirect(alignedAddress, updated);
```

Pour les écritures longues autorisées :

```
WriteWordDirect(address, (ushort)(data >> 16));
WriteWordDirect(address + 2, (ushort)data);
```

Il faut confirmer la taille des accès autorisés par le bus matériel avant de généraliser ces corrections.

### **5.2. Risque de blocage du thread SCSP2**

Dans `WriteByteDirect()`, le chemin DSP de SCSP2 termine par :

```
WriteWord(address, word);
```

Or `WriteWord()` appelle `QueueScsp2Write()`.

Lorsque `WriteByteDirect()` est déjà exécuté par le thread SCSP2, celui-ci peut soumettre une commande à sa propre file et attendre qu'il la traite lui-même.

C'est une erreur de réentrance susceptible de provoquer un blocage.

Remplacer :

```
WriteWord(address, word);
```

par :

```
WriteWordDirect(address & ~1u, word);
```

**Résultat attendu :** aucune attente du thread SCSP2 sur sa propre file d'écriture.

Tester uniquement une écriture DSP sur 8 bits avec le mode multithread activé.

### **5.3. Boucle infinie potentielle du scheduler SCSP2**

Dans `SaturnScsp2.cs` :

```
private static uint TimerCyclesLeft(Timer timer)
    => unchecked((0xFF00u - timer.Counter)
        << timer.Control);
```

Après reset, les timers sont initialisés à `0xFF00`.

Dans `ExecuteScspCycles()`, un timer activé peut donc produire une tranche de zéro cycle.

```
cyclesLeft -= sliceCycles;
```

Si la tranche reste nulle, la boucle ne progresse plus.

Il faut définir précisément le traitement d'une échéance de timer déjà atteinte : traiter l'événement à la date courante avant de recalculer la prochaine tranche.

Ne pas contourner le problème avec un `Math.Max(1, sliceCycles)` qui introduirait artificiellement un décalage temporel.

### **5.4. Interruptions SCSP2 : mauvais masque**

Dans `CheckSoundInterrupts()` :

```
if ((id & mask & _soundInterruptEnable) != 0
    && _soundInterruptPending != 0)
{
    SoundInterrupt(id);
}
```

La condition vérifie qu'une interruption quelconque est en attente, au lieu de vérifier que l'interruption `id` est précisément en attente.

Même défaut dans `CheckMainInterrupts()`.

Remplacer respectivement par :

```
if ((id & mask &
     _soundInterruptEnable &
     _soundInterruptPending) != 0)
{
    SoundInterrupt(id);
}
```

Et :

```
if ((id & mask &
     _mainInterruptEnable &
     _mainInterruptPending) != 0)
{
    MainInterrupt(id);
}
```

**Résultat attendu :** l'activation d'une interruption B ne doit pas créer artificiellement son état pending lorsque seule l'interruption A est en attente.

### **5.5. Le DSP n'est pas exécuté par tous les moteurs**

| Moteur             | Exécution du DSP dans le chemin examiné |
| ------------------ | --------------------------------------- |
| Pipeline / NewScsp | Oui                                     |
| Legacy             | Non                                     |
| SCSP2              | Non                                     |

Dans `UpdateLegacySamples()`, le code remplace même les volumes directs par les niveaux d'effets lorsque les sorties directes sont silencieuses.

Cela constitue une approximation, pas une véritable exécution des effets DSP.

Le moteur Pipeline est donc le seul des trois chemins examinés qui dispose actuellement d'un raccordement complet au DSP.

Il faut privilégier la fidélité de ce moteur avant d'envisager la suppression des deux autres.

### **5.6. Progression sonore dépendante du tampon de sortie**

Dans `ExecuteScspCycles()`, lorsque `_scspFrameAccurate` est faux :

```
else if ((audioFree = _registers.GetAudioSpace()) > 0)
{
    audioFree = Math.Min(
        audioFree, ScspSoundBufferSize);

    GenerateScsp2Audio(...);
}
```

Le nombre d'échantillons générés dépend de la place disponible dans le tampon audio de l'hôte et non des cycles matériels réellement écoulés.

Cela peut rendre l'évolution des enveloppes, des phases et des LFO dépendante de la consommation audio du PC.

Il faut découpler la progression matérielle de la disponibilité de la sortie audio.

Le nombre d'échantillons matériels doit être déterminé par `sampleCount`. Le tampon hôte doit uniquement déterminer combien d'échantillons peuvent être publiés.

### **5.7. Dépassement possible du tampon MPEG**

Dans `ReceiveMpeg()` :

```
samples.CopyTo(
    _cdda.AsSpan(_cddaNextIn));
```

La copie est effectuée avant le traitement de la fin du tampon circulaire.

Si les données dépassent la place restante, `CopyTo()` peut lever une exception.

Utiliser une copie en deux segments lorsque la fin du tampon est franchie, en définissant explicitement la politique de débordement.

Cette correction doit idéalement être effectuée lors du déplacement du tampon CDDA/MPEG hors du SCSP.

## **6. Interpréteur DSP**

Le SCSP dispose actuellement d'un interpréteur exécutant les 128 instructions de son microprogramme.

Contrairement à l'AICA, il conserve déjà plusieurs éléments du pipeline dans son état DSP :

```
Inputs
Shifted
YReg
FrcReg
AdrsReg
MrdValue
NeedRead
NeedWrite
IoAddr
WriteData
```

Il ne faut pas remplacer ce fonctionnement par celui de l'AICA : le pipeline et le format des instructions présentent des différences importantes.

### **6.1. Prédécodage des instructions**

L'optimisation effectuée sur l'AICA est également pertinente ici.

Actuellement :

```
var instruction =
    new SaturnScspDspInstruction(
        dsp.Mpro[addressIndex]);
```

Chaque propriété de cette structure effectue ensuite un masquage et un décalage.

À 44,1 kHz, cela représente jusqu'à 5 644 800 instructions DSP traitées par seconde.

Créer une structure contenant les champs déjà décodés et un tableau de 128 instructions.

Dans `SetMpro()` :

```
private void SetMpro(ulong input, uint address)
{
    if (_dsp.Mpro[address] == input)
        return;

    _dsp.Mpro[address] = input;
    _decodedProgram[address] = Decode(input);
}
```

Lors de l'exécution :

```
ref readonly var instruction =
    ref _decodedProgram[addressIndex];
```

Ne pas sérialiser le tableau décodé. Le reconstruire lors de la restauration et de la réinitialisation.

### **6.2. Supprimer l'indirection par delegates interne**

`SaturnScspDspInterface` contient treize delegates, alors que le DSP appartient directement à la classe SCSP.

Par exemple :

```
Dsp.SetMix(...);
Dsp.SetRblRbp(...);
Dsp.SetExternalInputs(...);
Dsp.Execute();
```

Une fois les consommateurs externes identifiés, mesurer une version utilisant directement les méthodes de `_dsp`.

```
_dsp.SetMix(...);
_dsp.SetRblRbp(...);
_dsp.SetExternalInputs(...);
_dsp.Execute();
```

Rendre les méthodes nécessaires `internal` plutôt que créer une nouvelle abstraction.

L'intérêt principal est la réduction des appels indirects, particulièrement en Debug.

### **6.3. Conversions DSP**

Les fonctions `FloatToInt()` et `IntToFloat()` utilisent déjà des opérations entières et `BitOperations.LeadingZeroCount()`.

Il ne faut pas les remplacer par les fonctions AICA : leur représentation des résultats peut différer.

Aucune optimisation de ces fonctions n'est justifiée sans mesure préalable.

## **7. Dynarec DSP**

**Le SCSP ne possède actuellement aucun dynarec DSP dans RML.**

Sa création est pertinente, contrairement à un dynarec pour les générateurs PCM.

Arborescence supplémentaire envisageable :

```
Dsp/
├── ScspDsp.Dynarec.cs
├── ScspDsp.X86.cs
└── ScspDsp.X64.cs
```

L'architecture mise en place pour l'AICA peut servir de référence technique pour :

- Les caches exécutables.
- La gestion RW/RX.
- La sélection du backend.
- L'invalidation du programme.
- L'émission native des conversions.
- La restauration des états.

En revanche, les algorithmes DSP doivent être ceux du SCSP.

Les opérations mémoire différées et les états `NeedRead`, `NeedWrite` et `MrdValue` doivent notamment être préservés entre les instructions et les échantillons.

Il ne faut pas commencer l'écriture du dynarec avant d'avoir établi une référence interprétée fiable.

## **8. Optimisations supplémentaires**

| Optimisation                                   | Priorité  |
| ---------------------------------------------- | --------- |
| Prédécodage DSP                                | Haute     |
| Suppression des delegates DSP internes         | Haute     |
| Dynarecs DSP x86/x64                           | Haute     |
| Optimisation des sept opérations du pipeline   | Haute     |
| Cache des paramètres dérivés des slots         | Moyenne   |
| Réduction des lectures répétées de registres   | Moyenne   |
| Optimisation des accès RAM PCM                 | Moyenne   |
| Optimisation de la synchronisation multithread | Moyenne   |
| Mutualisation des 25 générateurs SCSP2         | À mesurer |
| Mutualisation des générateurs Legacy           | À mesurer |

Les fonctions génératrices très répétitives ne doivent pas être fusionnées simplement pour réduire le nombre de lignes : leur spécialisation peut avoir un intérêt réel pour les performances.

## **9. Mesures et validation**

Avant toute modification, mesurer les trois moteurs sur une même séquence Saturn déterministe, puis mesurer indépendamment le DSP.

| Mesure                                  | Unité          |
| --------------------------------------- | -------------- |
| Génération PCM                          | µs/échantillon |
| Génération avec 1, 8 et 32 slots actifs | µs/échantillon |
| Pipeline complet                        | µs/échantillon |
| DSP interprété                          | µs/échantillon |
| DSP dynarec, lorsqu'il sera créé        | µs/échantillon |
| Compilation du DSP                      | µs ou ms       |
| Temps SCSP par image                    | ms             |
| Cadence Saturn                          | FPS            |

Pour chaque correction ou optimisation, publier immédiatement les résultats avant/après en Debug normal et Release lorsque pertinent.

Réutiliser les tests existants. Ne créer des bancs temporaires que lorsqu'aucun contrôle existant ne convient, puis supprimer leurs sources.

Inutile de relancer toutes les machines RML, de tester la Dreamcast ou de comparer les backends graphiques.

## **État de cet audit**

**Le SCSP nécessite un chantier sensiblement plus important que l'AICA.** Il contient trois moteurs concurrents, plusieurs incohérences d'intégration et aucun dynarec DSP.

J'ai identifié des défauts logiciels concrets à partir du dépôt. Cependant, je n'ai pas encore terminé la comparaison avec le manuel matériel Yamaha SCSP, les sources Yabause, Mednafen et MAME, ni l'examen exhaustif des milliers de lignes des générateurs spécialisés.

Je ne considère donc pas encore cet audit comme définitif, notamment concernant les corrections matérielles et le code du futur dynarec. Il ne faut pas lancer l'ensemble des modifications sur la seule base de cette première analyse.
