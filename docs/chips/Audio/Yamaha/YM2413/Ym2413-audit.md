# **Audit YM2413 — RML C#**

**Branche :** [`osd-support`](https://github.com/overthetop78/Retro-Media-Lab/tree/osd-support?utm_source=chatgpt.com)

## **1. Architecture et réorganisation du YM2413**

Structure définitive fournie par l’utilisateur, remplaçant les versions précédentes. Supprimer `Instruction` et les anciens `Operations.cs` après répartition. Les types des moteurs sont `Ym2413.Sample` et `Ym2413.Cycle` ; tous les fichiers conservent leur préfixe moteur.

```text
YM2413/
├── Cycle/
│   ├── Constants/
│   │   ├── Ym2413.Cycle.Tables.cs
│   │   └── Ym2413.Cycle.Instruments.cs
│   ├── Models/
│   │   ├── Ym2413.Cycle.State.cs
│   │   └── Ym2413.Cycle.Patch.cs
│   └── Services/
│       ├── Generators/
│       │   ├── Ym2413.Cycle.Envelope.cs
│       │   ├── Ym2413.Cycle.Lfo.cs
│       │   ├── Ym2413.Cycle.Phase.cs
│       │   └── Ym2413.Cycle.Rhythm.cs
│       ├── Registers/
│       │   ├── Ym2413.Cycle.IO.cs
│       │   └── Ym2413.Cycle.Registers.cs
│       ├── Synthesis/
│       │   ├── Ym2413.Cycle.Channel.cs
│       │   ├── Ym2413.Cycle.Instrument.cs
│       │   └── Ym2413.Cycle.Operator.cs
│       ├── Ym2413.Cycle.cs
│       ├── Ym2413.Cycle.Context.cs
│       ├── Ym2413.Cycle.Reset.cs
│       └── Ym2413.Cycle.Timing.cs
└── Sample/
    ├── Constants/
    │   ├── Ym2413.Sample.Tables.cs
    │   └── Ym2413.Sample.Instruments.cs
    ├── Models/
    │   ├── Ym2413.Sample.State.cs
    │   ├── Ym2413.Sample.ChannelState.cs
    │   └── Ym2413.Sample.OperatorState.cs
    └── Services/
        ├── Generators/
        │   ├── Ym2413.Sample.Envelope.cs
        │   ├── Ym2413.Sample.Lfo.cs
        │   ├── Ym2413.Sample.Noise.cs
        │   ├── Ym2413.Sample.Phase.cs
        │   └── Ym2413.Sample.Rhythm.cs
        ├── Registers/
        │   └── Ym2413.Sample.Registers.cs
        ├── Synthesis/
        │   ├── Ym2413.Sample.Channel.cs
        │   ├── Ym2413.Sample.Frequency.cs
        │   ├── Ym2413.Sample.Instrument.cs
        │   └── Ym2413.Sample.Operator.cs
        ├── Ym2413.Sample.cs
        ├── Ym2413.Sample.Audio.cs
        ├── Ym2413.Sample.Context.cs
        ├── Ym2413.Sample.Initialization.cs
        ├── Ym2413.Sample.Reset.cs
        └── Ym2413.Sample.Timing.cs
```

### Répartition des méthodes Cycle

| Fichier dans Cycle/Services | Méthodes |
|---|---|
| Generators/Ym2413.Cycle.Envelope.cs | OPLL_EnvelopeKSLTL, OPLL_EnvelopeOutput, OPLL_EnvelopeGenerate |
| Generators/Ym2413.Cycle.Lfo.cs | OPLL_DoLFO |
| Generators/Ym2413.Cycle.Phase.cs | OPLL_PhaseGenerate, OPLL_PhaseCalcIncrement |
| Generators/Ym2413.Cycle.Rhythm.cs | OPLL_DoRhythm |
| Registers/Ym2413.Cycle.IO.cs | OPLL_DoIO, OPLL_Write |
| Registers/Ym2413.Cycle.Registers.cs | OPLL_DoModeWrite, OPLL_DoRegWrite |
| Synthesis/Ym2413.Cycle.Channel.cs | OPLL_Channel |
| Synthesis/Ym2413.Cycle.Instrument.cs | OPLL_PreparePatch1, OPLL_PreparePatch2 |
| Synthesis/Ym2413.Cycle.Operator.cs | OPLL_Operator |
| Ym2413.Cycle.Reset.cs | OPLL_Reset, ClearState |
| Ym2413.Cycle.Context.cs | OPLL_Restore, sérialisation existante |
| Ym2413.Cycle.Timing.cs | OPLL_Clock |

### Répartition des méthodes Sample

| Fichier dans Sample/Services | Méthodes |
|---|---|
| Generators/Ym2413.Sample.Envelope.cs | KEY_ON, KEY_OFF, enveloppes extraites de advance |
| Generators/Ym2413.Sample.Lfo.cs | advance_lfo |
| Generators/Ym2413.Sample.Noise.cs | Bruit extrait de advance |
| Generators/Ym2413.Sample.Phase.cs | Phases extraites de advance |
| Generators/Ym2413.Sample.Rhythm.cs | rhythm_calc |
| Registers/Ym2413.Sample.Registers.cs | OPLLWriteReg, YM2413Write, YM2413Read à retirer au point 2 |
| Synthesis/Ym2413.Sample.Channel.cs | chan_calc, MixChannel |
| Synthesis/Ym2413.Sample.Frequency.cs | CALC_FCSLOT |
| Synthesis/Ym2413.Sample.Instrument.cs | set_mul, set_ksl_tl, set_ksl_wave_fb, set_ar_dr, set_sl_rr, load_instrument, update_instrument_zero |
| Synthesis/Ym2413.Sample.Operator.cs | op_calc, op_calc1 |
| Ym2413.Sample.Audio.cs | YM2413Update |
| Ym2413.Sample.Initialization.cs | init_tables, initialisation des compteurs |
| Ym2413.Sample.Reset.cs | YM2413ResetChip |
| Ym2413.Sample.Timing.cs | advance, coordination des générateurs |

Actualiser les références SegaEmu sans modifier les algorithmes ni l’ordre d’exécution. Les données réellement communes ne doivent exister qu’une seule fois.

## **2. Corrections identifiées**

### **2.1. Initialisation de&#x20;**`CycleOpll`

**Fichier :** `Cycle/Services/Ym2413.Cycle.cs`

La classe ne possède aucun constructeur initialisant le moteur. `patchrom` est initialement vide. Un appel à `Clock()` avant `Reset()` peut provoquer un accès invalide.

Ajouter :

```
public CycleOpll()
{
    Reset(Ym2413);
}
```

Modifier également `Reset` pour refuser les types inexistants :

```
public void Reset(uint type)
{
    if (type > Ym2413B)
        throw new ArgumentOutOfRangeException(nameof(type));

    OPLL_Reset(State, type);
}
```

### **2.2. Protection contre les contextes invalides**

**Fichier :** `Sample/Services/Ym2413.Sample.Context.cs`

`ReadYM2413()` restaure directement `eg_timer_overflow`. Une valeur nulle provoque une boucle infinie dans `advance()`.

Dans `LoadContext()`, avant `ReadYM2413()`, ajouter :

```
if (BinaryPrimitives.ReadUInt32LittleEndian(
        state.Slice(1680, 4)) == 0)
{
    throw new InvalidDataException(
        "Invalid YM2413 envelope timer.");
}
```

**Fichier :** `Cycle/Services/Ym2413.Cycle.Context.cs`

Avant `Readopll_t()`, contrôler le type de puce enregistré :

```
uint type = BinaryPrimitives.ReadUInt32LittleEndian(state);

if (type > Ym2413B)
    throw new InvalidDataException("Invalid OPLL chip type.");
```

### **2.3. Supprimer la dépendance matérielle Sega du YM2413**

**Fichiers concernés :**

- `Ym2413.Sample.Registers.cs`
- `Ym2413.Sample.Audio.cs`
- `Ym2413.Sample.State.cs`
- `Ym2413.Sample.Context.cs`

Le registre d'activation FM et la lecture `0xF8 | status` appartiennent à l'interface FM Master System/Mark III, pas au YM2413. Cette dépendance provient directement de Genesis Plus GX.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://sources.debian.org\&sz=32)

Debian Sources



Remplacer `YM2413Write()` par :

```
private void YM2413Write(uint port, uint value)
{
    if ((port & 1) == 0)
        ym2413.address = (byte)value;
    else
        OPLLWriteReg(ym2413.address, (byte)value);
}
```

Supprimer `YM2413Read()` et son accesseur public `Read()`.

Dans `YM2413Update()`, remplacer :

```
sampleOutput =
    (output[0] + output[1] * 2) * 2 * ym2413.status;
```

par :

```
sampleOutput = (output[0] + output[1] * 2) * 2;
```

Déplacer la gestion du registre d'activation FM, sa lecture et son application au mixage dans l'interface audio de la machine Sega concernée.

Supprimer `status` de l'état interne du YM2413 et transférer sa sérialisation vers l'état de la machine. Prévoir la compatibilité des anciens contextes.

**Résultat attendu :** puce utilisable indépendamment sur Sega, MSX et les autres machines équipées du YM2413.

### **2.4. Corriger la synchronisation de l'activation FM dans SegaEmu**

**Fichier :** `SegaEmu/Audio/Sound.Unit.cs`

L'activation FM du moteur Cycle modifie `_opllStatus` sans synchroniser l'audio. Le moteur Sample présente également ce problème lors de la désactivation.

Dans `WriteFm()`, remplacer les deux branches concernant le YM2413 par :

```
else
{
    Synchronize(unchecked((int)cycles));

    if ((address & 2) != 0)
    {
        _opllStatus = (int)data & 1;
    }
    else if (_configuration.UseOpll)
    {
        _opll!.Write(address, (byte)data);
    }
    else
    {
        _ym2413!.Write(address, data);
    }
}
```

Dans `Synchronize()`, remplacer :

```
else _ym2413!.Update(buffer, samples);
```

par :

```
else
{
    _ym2413!.Update(buffer, samples);

    if (_opllStatus == 0)
        buffer.Clear();
}
```

Dans `ReadFm()`, remplacer la branche non-Mega Drive par :

```
if (!_isMd)
    return (uint)(0xF8 | _opllStatus);
```

Renommer ensuite `_opllStatus` en `_fmOutputEnabled` dans l'ensemble de `SoundUnit`.

**Fichier :** `Sound.Unit.Context.cs`

Pour préserver la compatibilité des sauvegardes Sample de 5 984 octets, utiliser l'ancien emplacement du statut (offset 5965 du contexte YM2413) pour sérialiser `_fmOutputEnabled` depuis `SoundUnit`, et non depuis la puce.

### **2.5. Corriger la réinitialisation de l'accumulateur Cycle**

**Fichier :** `SegaEmu/Audio/Sound.Unit.cs`

Dans `ResetFm()`, remplacer :

```
else if (_configuration.UseOpll)
    _opll!.Reset(Opll.Ym2413);
```

par :

```
else if (_configuration.UseOpll)
{
    _opll!.Reset(Opll.Ym2413);
    _opllAccumulator.AsSpan().Clear();
    _opllCycles = 0;
    _opllSample = 0;
}
```

Actuellement, la réinitialisation de la puce ne réinitialise pas son accumulateur externe, entraînant un décalage potentiel entre les deux compteurs de cycles et la réutilisation d'anciens échantillons.

### **2.6. Corriger la sortie Cycle en mode DS1001**

**Fichier :** `Cycle/Services/Ym2413.Cycle.Channel.cs`

Dans `OPLL_Channel()`, la branche DS1001 ne retourne que lorsque `mute_m` est actif. Lorsque celui-ci est inactif, `output_r` n'est pas explicitement remis à zéro.

Remplacer intégralement cette branche par :

```
if (chip[0].chip_type == Ds1001)
{
    chip[0].output_m = ch_out;

    if (chip[0].output_m >= 0)
        chip[0].output_m++;

    if (mute_m != 0)
        chip[0].output_m = 0;

    chip[0].output_r = 0;
    return;
}
```

Correction conforme à l'implémentation de référence [Nuked-OPLL](https://github.com/nukeykt/Nuked-OPLL/blob/master/opll.c?utm_source=chatgpt.com).

## **3. Optimisations**

### **3.1. Supprimer&#x20;**`ArrayPointer<T>`**&#x20;des deux moteurs**

**Priorité élevée.**

`ArrayPointer<T>` reproduit les pointeurs C avec des conversions `Unsafe`, des `Span<byte>`, des calculs d'offsets et des contrôles de limites. Cette abstraction est inutile pour les objets internes du YM2413.

**Fichiers Cycle concernés :** tous les fichiers utilisant `ArrayPointer<opll_t>`.

Dans `Ym2413.Cycle.cs`, remplacer :

```
private readonly opll_t[] _state = [new()];
private ArrayPointer<opll_t> State => new(_state);
```

par :

```
private readonly opll_t _state = new();
```

Dans toutes les méthodes Cycle, remplacer :

```
ArrayPointer<opll_t> chip
```

par :

```
opll_t chip
```

Et tous les accès :

```
chip[0].eg_timer
chip[0].cycles
chip[0].pg_phase[index]
```

par :

```
chip.eg_timer
chip.cycles
chip.pg_phase[index]
```

Dans `Ym2413.Cycle.State.cs`, remplacer :

```
private readonly opll_patch_t[] _patch = [new()];
public opll_patch_t patch => _patch[0];
public ArrayPointer<opll_patch_t> patch_pointer
    => new(_patch);
```

par :

```
public readonly opll_patch_t patch = new();
```

Adapter les méthodes de sélection d'instrument pour manipuler directement les objets `opll_patch_t`.

Dans `OPLL_Clock()`, remplacer `ArrayPointer<int> buffer` par `Span<int> buffer`.

**Moteur Sample :** appliquer la même transformation aux méthodes utilisant `YM2413_OPLL_CH` et `YM2413_OPLL_SLOT`.

Dans `advance()`, remplacer :

```
CH = new ArrayPointer<YM2413_OPLL_CH>(
    ym2413.P_CH, (int)(i >> 1));

op = new ArrayPointer<YM2413_OPLL_SLOT>(
    CH[0].SLOT, (int)(i & 1));
```

par :

```
var channel = ym2413.P_CH[i >> 1];
var slot = channel.SLOT[i & 1];
```

Dans `chan_calc()` et `rhythm_calc()`, utiliser directement les opérateurs modulateur et porteur.

Dans `YM2413Update()`, utiliser un `Span<int>` et remplacer :

```
(buffer++)[0] = sampleOutput;
(buffer++)[0] = sampleOutput;
```

par :

```
buffer[i * 2] = sampleOutput;
buffer[i * 2 + 1] = sampleOutput;
```

**Résultat attendu :** réduction des calculs d'adresses, des abstractions intermédiaires et du coût des accès mémoire, particulièrement en Debug.

### **3.2. Mutualiser les tables immuables**

**Fichiers :** `Ym2413.Sample.Initialization.cs`, `Ym2413.Sample.Tables.cs`, `Ym2413.Sample.State.cs`.

Actuellement, chaque instance alloue et initialise :

| Table     | Mémoire           |
| --------- | ----------------- |
| `tl_tab`  | 22 528 octets     |
| `sin_tab` | 8 192 octets      |
| `fn_tab`  | 4 096 octets      |
| **Total** | **34 816 octets** |

Rendre les trois tables statiques et les initialiser une seule fois.

```
private static readonly int[] tl_tab =
    new int[11 * 2 * 256];

private static readonly uint[] sin_tab =
    new uint[1024 * 2];

private static readonly uint[] fn_tab =
    CreateFrequencyTable();

private static uint[] CreateFrequencyTable()
{
    var result = new uint[1024];

    for (uint i = 0; i < result.Length; i++)
        result[i] = i << 12;

    return result;
}
```

Rendre `init_tables()` statique et l'appeler depuis le constructeur statique de la classe.

Remplacer tous les accès à `ym2413.fn_tab` par `fn_tab`. Adapter la sérialisation pour conserver la compatibilité des anciens contextes sans permettre leur modification des tables partagées.

**Gain mémoire :** 34 Kio de données de tables mutualisables par instance supplémentaire.

### **3.3. Simplifier l'initialisation des compteurs**

**Fichier :** `Ym2413.Sample.Initialization.cs`

Remplacer les calculs flottants de `OPLL_initalize()` par leurs valeurs entières exactes :

```
private void OPLL_initalize()
{
    ym2413.lfo_am_inc = 1u << 18;
    ym2413.lfo_pm_inc = 1u << 14;
    ym2413.noise_f = 1u << 16;
    ym2413.eg_timer_add = 1u << 16;
    ym2413.eg_timer_overflow = 1u << 16;
}
```

### **3.4. Supprimer le parcours de l'accumulateur toutes les 18 périodes**

**Fichier :** `SegaEmu/Audio/Sound.Unit.cs`

Dans `UpdateOpll()`, accumuler progressivement les sorties au lieu de reparcourir les 36 valeurs après chaque groupe de 18 cycles.

Ajouter :

```
private int _opllSum;
```

Remplacer `UpdateOpll()` par :

```
private void UpdateOpll(Span<int> buffer, int length)
{
    Span<int> sample = stackalloc int[2];

    for (int i = 0; i < length; i++)
    {
        _opll!.Clock(sample);

        _opllSum += sample[0] + sample[1];

        if (++_opllCycles == 18)
        {
            _opllSample = _opllSum;
            _opllSum = 0;
            _opllCycles = 0;
        }

        int value = _opllSample * 16 * _fmOutputEnabled;

        buffer[i * 2] = value;
        buffer[i * 2 + 1] = value;
    }
}
```

Adapter `Sound.Unit.Context.cs` pour sérialiser `_opllSum` et reconstruire cette somme depuis les anciens contextes. Réinitialiser également `_opllSum` dans `ResetFm()`.

### **3.5. Dynarec**

Ne pas créer de dynarec : le YM2413 ne possède pas de jeu d'instructions à recompiler.

Optimiser les deux moteurs de synthèse existants et mesurer séparément leurs performances.

**Rectification du point 2.6 :** la relecture des lignes 573–624 confirme que le `return` est déjà correctement placé dans RML. Ne pas appliquer cette correction.

## **4. Tests et mesures**

Créer `tests/RetroMediaLab.Chips.Tests/Yamaha/YM2413/`.

| Fichier de tests             | Contrôles                                            |
| ---------------------------- | ---------------------------------------------------- |
| `Ym2413.RegistersTests.cs`   | Registres, adressage, écritures successives          |
| `Ym2413.TimingTests.cs`      | Horloge, délais d'écriture, synchronisation          |
| `Ym2413.EnvelopeTests.cs`    | Attack, Decay, Sustain, Release, Key ON/OFF          |
| `Ym2413.PhaseTests.cs`       | F-Number, Block, multiplicateurs                     |
| `Ym2413.OperatorTests.cs`    | Modulation, feedback, formes d'onde                  |
| `Ym2413.InstrumentsTests.cs` | 15 instruments prédéfinis et instrument programmable |
| `Ym2413.RhythmTests.cs`      | Cinq instruments de percussion                       |
| `Ym2413.LfoTests.cs`         | Vibrato et modulation d'amplitude                    |
| `Ym2413.NoiseTests.cs`       | Séquence du générateur de bruit                      |
| `Ym2413.ResetTests.cs`       | Réinitialisation après utilisation                   |
| `Ym2413.ContextTests.cs`     | Sauvegarde/restauration, continuité PCM              |
| `Ym2413.PerformanceTests.cs` | Débit, temps CPU, allocations                        |

### **Références temporelles**

À une fréquence d'horloge de 3 579 545 Hz :

| Paramètre                       | Valeur attendue  |
| ------------------------------- | ---------------- |
| Fréquence native                | 49 715,90 Hz     |
| Cycles maître par échantillon   | 72               |
| Cycles maître par slot          | 4                |
| Slots par échantillon           | 18               |
| Délai après écriture d'adresse  | 12 cycles maître |
| Délai après écriture de données | 84 cycles maître |

Sources : manuel Yamaha, sections II-4, II-5 et III-1.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.smspower.org\&sz=32)

Maxim’s World of Stuff+1



### **Validation de SegaEmu**

Tester notamment **Phantasy Star** et **Wonder Boy III: The Dragon's Trap**, avec FM activée.

| Configuration  | CPU interpréteur | CPU dynarec si disponible |
| -------------- | ---------------- | ------------------------- |
| Sample Debug   | Test             | Test                      |
| Cycle Debug    | Test             | Test                      |
| Sample Release | Test             | Test                      |
| Cycle Release  | Test             | Test                      |

Relever systématiquement avant/après :

- FPS moyens.
- Temps CPU consacré au YM2413.
- Échantillons générés par seconde.
- Nombre de cycles exécutés.
- Allocations mémoire.
- Comparaison PCM et synchronisation audio.

Effectuer trois lots : **réorganisation, corrections, optimisations**. Comparer les sorties PCM avant/après pour les transformations qui ne doivent pas modifier le comportement.

## **5. Sources de référence**

- [Manuel technique Yamaha YM2413](https://www.smspower.org/maxim/Documents/YM2413ApplicationManual?utm_source=chatgpt.com)
- [Nuked-OPLL — moteur Cycle](https://github.com/nukeykt/Nuked-OPLL?utm_source=chatgpt.com)
- [YM2413 — moteur Sample de référence](https://sources.debian.org/src/genesisplusgx/1.7.4%2Bgit20221128-2/core/sound/ym2413.c?utm_source=chatgpt.com)

**État de l'audit :** les onze fichiers de la puce ont été récupérés, ainsi que les raccordements audio SegaEmu. Les corrections et optimisations proposées n'ont pas été compilées ni mesurées. La comparaison exhaustive des algorithmes internes avec les références reste incomplète ; je ne considère donc pas cet audit comme clôturé.