# **Audit YM3438 — RML C#**

**Branche :** `osd-support`\
**Sources :** [RetroMediaLab.Chips/Audio/Yamaha/YM3438](https://github.com/overthetop78/Retro-Media-Lab/tree/osd-support/src/RetroMediaLab.Chips/Audio/Yamaha/YM3438?utm_source=chatgpt.com)

Le YM3438 est le moteur cyclique OPN2, contrairement au YM2612 actuel qui travaille par échantillon. Il traite les 24 opérateurs individuellement, avec leur pipeline matériel.

## **1. Architecture et réorganisation**

```
YM3438/
├── Constants/
│   └── Ym3438.Tables.cs
├── Enums/
│   └── Ym3438.Variant.cs
├── Models/
│   └── Ym3438.State.cs
└── Services/
    ├── Generators/
    │   ├── Ym3438.Envelope.cs
    │   ├── Ym3438.Envelope.Ssg.cs
    │   ├── Ym3438.Lfo.cs
    │   └── Ym3438.Phase.cs
    ├── Registers/
    │   ├── Ym3438.Registers.cs
    │   ├── Ym3438.Registers.IO.cs
    │   └── Ym3438.Registers.Pins.cs
    ├── Synthesis/
    │   ├── Ym3438.Channel.cs
    │   ├── Ym3438.Channel.Output.cs
    │   └── Ym3438.Operator.cs
    ├── Ym3438.cs
    ├── Ym3438.Context.cs
    ├── Ym3438.Configuration.cs
    ├── Ym3438.Reset.cs
    ├── Ym3438.Timing.cs
    ├── Ym3438.Timers.cs
    ├── Ym3438.Timers.A.cs
    └── Ym3438.Timers.B.cs
```

### **Répartition des méthodes**

| Fichier        | Méthodes                                                                           |
| -------------- | ---------------------------------------------------------------------------------- |
| Envelope       | `OPN2_EnvelopeADSR`, `OPN2_EnvelopePrepare`, `OPN2_EnvelopeGenerate`, `OPN2_KeyOn` |
| Envelope.Ssg   | `OPN2_EnvelopeSSGEG`                                                               |
| Lfo            | `OPN2_UpdateLFO`                                                                   |
| Phase          | `OPN2_PhaseCalcIncrement`, `OPN2_PhaseGenerate`                                    |
| Registers      | `OPN2_DoRegWrite`                                                                  |
| Registers.IO   | `OPN2_DoIO`, `OPN2_Write`, `OPN2_Read`                                             |
| Registers.Pins | `OPN2_SetTestPin`, `OPN2_ReadTestPin`, `OPN2_ReadIRQPin`                           |
| Channel        | `OPN2_ChGenerate`                                                                  |
| Channel.Output | `OPN2_ChOutput`                                                                    |
| Operator       | `OPN2_FMPrepare`, `OPN2_FMGenerate`                                                |
| Timers.A       | `OPN2_DoTimerA`                                                                    |
| Timers.B       | `OPN2_DoTimerB`                                                                    |
| Reset          | `ClearState`, `OPN2_Reset`                                                         |
| Context        | Sérialisation, `OPN2_Restore`                                                      |
| Configuration  | `OPN2_SetChipType`                                                                 |
| Timing         | `OPN2_Clock`                                                                       |

Supprimer le dossier `Instruction` après répartition et actualiser les références SegaEmu.

## **2. Corrections fonctionnelles**

### **2.1. Initialisation du constructeur**

**Fichier :** `Ym3438.cs`

Le constructeur implicite laisse les enveloppes, les multiplicateurs et le panoramique dans un état différent du reset matériel.

Ajouter :

```
public Ym3438()
{
    Reset();
}
```

Dans `SoundUnit.EnsureFm()`, supprimer ensuite le reset d'initialisation redondant du YM3438.

### **2.2. Réinitialisation de l'accumulateur SegaEmu**

**Fichier :** `Sound.Unit.cs`\
**Méthode :** `ResetFm()`

Comme précédemment avec le YM2413 Cycle, le reset du circuit ne réinitialise pas l'accumulateur externe.

Remplacer :

```
if (_configuration.UseYm3438)
    _ym3438!.Reset();
```

Par :

```
if (_configuration.UseYm3438)
{
    _ym3438!.Reset();
    _ym3438Accumulator.AsSpan().Clear();
    _ym3438Sample.AsSpan().Clear();
    _ym3438Cycles = 0;
}
```

Sans cette correction, les anciens échantillons et la phase d'accumulation peuvent subsister après un reset.

### **2.3. Validation du type de puce**

Les deux constantes `Ym2612Mode` et `ReadMode` sont des indicateurs binaires combinables.

```
public void Configure(uint type)
{
    if ((type & ~(Ym2612Mode | ReadMode)) != 0)
        throw new ArgumentOutOfRangeException(nameof(type));

    OPN2_SetChipType(type);
}
```

Les quatre combinaisons valides sont ainsi conservées.

## **3. Optimisations prioritaires**

### **3.1. Supprimer intégralement&#x20;**`ArrayPointer<T>`

Le principal problème est identique à celui du YM2413 Cycle : chaque étape du pipeline manipule un pointeur simulé vers un tableau contenant un seul objet.

Dans `Ym3438.cs`, remplacer :

```
private readonly ym3438_t[] _state = [new()];
private ArrayPointer<ym3438_t> State => new(_state);
```

Par :

```
private readonly State _state = new();
```

Renommer la classe `ym3438_t` en `State`.

Dans toutes les méthodes, remplacer :

```
ArrayPointer<ym3438_t> chip
chip[0].cycles
chip[0].pg_phase[slot]
```

Par les accès directs :

```
State chip
chip.cycles
chip.pg_phase[slot]
```

Cette transformation concerne l'intégralité du pipeline.

### **3.2. Supprimer les pointeurs des tables LFO**

**Fichier :** `Ym3438.Phase.cs`\
**Méthode :** `OPN2_PhaseCalcIncrement()`

Remplacer les deux constructions `ArrayPointer<uint>` par :

```
int index = (pms << 3) + lfo_l;

fm = (fnum_h >> (int)pg_lfo_sh1[index])
   + (fnum_h >> (int)pg_lfo_sh2[index]);
```

### **3.3. Supprimer le pointeur de la table d'enveloppe**

**Fichier :** `Ym3438.Envelope.cs`\
**Méthode :** `OPN2_EnvelopePrepare()`

Remplacer l'accès à `eg_stephi` par :

```
int index = ((rate & 3) << 2)
          + chip.eg_timer_low_lock;

inc = unchecked((byte)(
    eg_stephi[index] + (uint)(rate >> 2) - 11u));
```

### **3.4. Accès directs au feedback FM**

**Fichier :** `Ym3438.Operator.cs`\
**Méthode :** `OPN2_FMPrepare()`

Calculer une seule fois :

```
int feedbackIndex = (int)channel * 2;
int algorithmIndex = (int)op * 48 + connect;
```

Utiliser directement :

```
chip.fm_op1[feedbackIndex]
chip.fm_op1[feedbackIndex + 1]
```

Pour les cinq conditions de modulation :

```
fm_algorithm[algorithmIndex]
fm_algorithm[algorithmIndex + 8]
fm_algorithm[algorithmIndex + 16]
fm_algorithm[algorithmIndex + 24]
fm_algorithm[algorithmIndex + 32]
```

Réutiliser également `prevslot` au lieu de recalculer `(cycles + 18) % 24`.

### **3.5. Supprimer le pointeur du tampon audio**

**Fichier :** `Ym3438.Timing.cs`

```
private void OPN2_Clock(State chip, Span<short> buffer)
```

Écrire directement :

```
buffer[0] = chip.mol;
buffer[1] = chip.mor;
```

Adapter l'appel depuis `Clock()`.

### **3.6. Factoriser les accès au canal suivant**

**Méthode :** `OPN2_Clock()`

Le calcul `(channel + 1) % 6` est répété pour la fréquence, le bloc et le code de note.

```
int nextChannel = (int)((chip.channel + 1) % 6);

chip.pg_fnum = chip.fnum[nextChannel];
chip.pg_block = chip.block[nextChannel];
chip.pg_kcode = chip.kcode[nextChannel];
```

Appliquer dans les deux branches concernées.

### **3.7. Optimiser l'accumulation stéréo dans SegaEmu**

**Fichier :** `Sound.Unit.cs`\
**Méthode :** `UpdateYm3438()`

Le code actuel stocke 48 valeurs, puis les reparcourt toutes les 24 étapes.

Remplacer cette accumulation par quatre scalaires :

```
private int _ym3438SumLeft;
private int _ym3438SumRight;
private int _ym3438SampleLeft;
private int _ym3438SampleRight;
```

```
private void UpdateYm3438(Span<int> buffer, int length)
{
    Span<short> sample = stackalloc short[2];

    for (int i = 0; i < length; i++)
    {
        _ym3438!.Clock(sample);

        _ym3438SumLeft += sample[0];
        _ym3438SumRight += sample[1];

        if (++_ym3438Cycles == 24)
        {
            _ym3438SampleLeft = _ym3438SumLeft;
            _ym3438SampleRight = _ym3438SumRight;

            _ym3438SumLeft = 0;
            _ym3438SumRight = 0;
            _ym3438Cycles = 0;
        }

        buffer[i * 2] = _ym3438SampleLeft * 11;
        buffer[i * 2 + 1] = _ym3438SampleRight * 11;
    }
}
```

Adapter le reset et `Sound.Unit.Context.cs` en conservant la taille historique des contextes.

À la restauration, reconstruire les deux sommes depuis les échantillons correspondant aux cycles déjà accumulés. À la sauvegarde, répartir les sommes dans les anciens emplacements `short`, sans troncature.

## **4. Priorités**

| Modification                        | Priorité     |
| ----------------------------------- | ------------ |
| Suppression des pointeurs d'état    | Très haute   |
| Suppression des pointeurs FM et LFO | Très haute   |
| Accumulation stéréo progressive     | Haute        |
| Accès directs au tampon             | Haute        |
| Correction du reset                 | Haute        |
| Factorisation des indices           | Moyenne      |
| Réorganisation et indentation       | Structurelle |

## **5. Mesures finales**

Utiliser la même scène de **Sonic, Green Hill PAL**, avec le moteur YM3438 activé.

| Configuration        | Avant | Après | Gain |
| -------------------- | ----- | ----- | ---- |
| Debug interpréteur   |       |       |      |
| Debug dynarec x64    |       |       |      |
| Release interpréteur |       |       |      |
| Release dynarec x64  |       |       |      |

Mesurer également le coût local par étape du YM3438 et vérifier le PCM complet, les images, les cycles et les états.

**Potentiel d'optimisation important :** le YM3438 exécute 24 étapes par échantillon natif. La suppression des pointeurs simulés devrait donc être particulièrement bénéfique.

Les propositions sont fondées sur la lecture des sources actuelles ; les gains ne sont pas encore mesurés.