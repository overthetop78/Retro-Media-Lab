# **Audit YM2612 — RML C#**

**Branche :** `osd-support`\
**Sources :** [RetroMediaLab.Chips/Audio/Yamaha/YM2612](https://github.com/overthetop78/Retro-Media-Lab/tree/osd-support/src/RetroMediaLab.Chips/Audio/Yamaha/YM2612?utm_source=chatgpt.com)

## **1. Architecture et réorganisation**

Le YM2612 possède actuellement cinq fichiers dans `Instruction`, dont un `Operations.cs` de 46 949 octets regroupant pratiquement toute l'émulation.

Organisation proposée :

YM2612/\
├── Constants/\
│   └── Ym2612.Tables.cs\
├── Models/\
│   ├── Ym2612.State.cs\
│   ├── Ym2612.ChannelState.cs\
│   ├── Ym2612.OperatorState.cs\
│   ├── Ym2612.TimerState.cs\
│   ├── Ym2612.SpecialChannelState.cs\
│   └── Ym2612.OpnState.cs\
├── Enums/\
│   └── Ym2612.Variant.cs\
└── Services/\
&#x20;   ├── Generators/\
&#x20;   │   ├── Ym2612.Envelope.cs\
&#x20;   │   ├── Ym2612.SsgEnvelope.cs\
&#x20;   │   ├── Ym2612.Lfo.cs\
&#x20;   │   └── Ym2612.Phase.cs\
&#x20;   ├── Registers/\
&#x20;   │   ├── Ym2612.Registers.cs\
&#x20;   │   ├── Ym2612.Mode.cs\
&#x20;   │   └── Ym2612.IO.cs\
&#x20;   ├── Synthesis/\
&#x20;   │   ├── Ym2612.Channel.cs\
&#x20;   │   ├── Ym2612.Operator.cs\
&#x20;   │   ├── Ym2612.Frequency.cs\
&#x20;   │   └── Ym2612.Connection.cs\
&#x20;   ├── Ym2612.cs\
&#x20;   ├── Ym2612.Audio.cs\
&#x20;   ├── Ym2612.Context.cs\
&#x20;   ├── Ym2612.Initialization.cs\
&#x20;   ├── Ym2612.Configuration.cs\
&#x20;   ├── Ym2612.Reset.cs\
&#x20;   └── Ym2612.Timers.cs

### **Répartition des méthodes**

| Fichier        | Méthodes existantes                                                                   |
| -------------- | ------------------------------------------------------------------------------------- |
| Envelope       | `FM_KEYON`, `FM_KEYOFF`, `advance_eg_channels`                                        |
| SsgEnvelope    | `update_ssg_eg_channels`                                                              |
| Lfo            | `advance_lfo`                                                                         |
| Phase          | `update_phase_lfo_slot`, `update_phase_lfo_channel`                                   |
| Registers      | `OPNWriteReg`, `set_det_mul`, `set_tl`, `set_ar_ksr`, `set_dr`, `set_sr`, `set_sl_rr` |
| Mode           | `OPNWriteMode`                                                                        |
| IO             | `YM2612Write`, `YM2612Read`                                                           |
| Channel        | `chan_calc`                                                                           |
| Operator       | `op_calc`, `op_calc1`                                                                 |
| Frequency      | `refresh_fc_eg_slot`, `refresh_fc_eg_chan`                                            |
| Connection     | `setup_connection`                                                                    |
| Timers         | `INTERNAL_TIMER_A`, `INTERNAL_TIMER_B`, `set_timers`, méthodes CSM                    |
| Reset          | `reset_channels`, `YM2612ResetChip`                                                   |
| Initialization | `init_tables`                                                                         |
| Configuration  | `YM2612Config`                                                                        |
| Audio          | `YM2612Update`                                                                        |

## **2. Corrections fonctionnelles**

### **2.1. Constructeur incomplet**

**Fichier :** `Ym2612.cs`

Le constructeur initialise les tables, mais ne configure pas les masques de sortie correspondant au modèle Discrete par défaut et ne réinitialise pas les canaux.

Remplacer :

```
public Ym2612()
{
    ym2612 = new YM2612(_signals);
    init_tables();
}
```

Par :

```
public Ym2612()
{
    ym2612 = new YM2612(_signals);
    init_tables();
    Configure(Discrete);
    Reset();
}
```

La puce devient directement utilisable après construction, indépendamment de SegaEmu.

### **2.2. Validation du type de puce**

**Méthode :** `Configure()`

Les valeurs négatives et supérieures à 2 sont actuellement acceptées.

```
public void Configure(int type)
{
    if ((uint)type > Enhanced)
        throw new ArgumentOutOfRangeException(nameof(type));

    YM2612Config(type);
}
```

### **2.3. Boucle infinie lors du chargement d'un contexte invalide**

**Méthodes :** `LoadContext()`, `INTERNAL_TIMER_B()`.

Le compteur Timer B utilise :

```
do
{
    ym2612.OPN.ST.TBC += ym2612.OPN.ST.TBL;
}
while (ym2612.OPN.ST.TBC <= 0);
```

Or `TBL` est restauré depuis la sauvegarde sans validation. Une valeur nulle peut provoquer une boucle infinie.

Dans `LoadContext()`, avant `ReadYM2612()`, ajouter une validation des temporisations :

```
int tal = BinaryPrimitives.ReadInt32LittleEndian(state[2424..]);
int tbl = BinaryPrimitives.ReadInt32LittleEndian(state[2436..]);

if (tal is < 1 or > 1024 ||
    tbl is < 16 or > 4096 ||
    (tbl & 15) != 0)
{
    throw new InvalidDataException("Invalid YM2612 timer state.");
}
```

Valider également les compteurs `TAC` et `TBC`, ainsi que les valeurs des registres `TA` et `TB`, avant mutation de l'état.

### **2.4. Protection des tables de désaccordage**

**Fichiers :** `Ym2612.State.cs`, `Ym2612.Context.cs`.

La table `dt_tab` de 256 entiers est une constante matérielle, mais elle est actuellement restaurée depuis les sauvegardes.

Un contexte corrompu peut donc modifier les fréquences des opérateurs.

Il faut rendre cette table statique, commune à toutes les instances et non modifiable par `LoadContext()`.

Conserver les 1 024 octets historiques dans la sérialisation, comme pour le YM2413.

## **3. Optimisations prioritaires**

### **3.1. Supprimer intégralement&#x20;**`ArrayPointer<T>`

C'est le principal problème de performances identifié dans le YM2612.

Les méthodes manipulent continuellement des pointeurs C simulés alors qu'elles travaillent sur des objets C#.

Remplacer :

```
ArrayPointer<FM_CH> CH
ArrayPointer<FM_SLOT> SLOT
```

Par :

```
FM_CH channel
FM_SLOT slot
```

Les méthodes parcourant plusieurs canaux utiliseront directement le tableau des canaux.

Exemple pour `advance_eg_channels()` et `update_ssg_eg_channels()` :

```
foreach (FM_CH channel in ym2612.CH)
{
    foreach (FM_SLOT slot in channel.SLOT)
    {
        // Traitement existant de l'opérateur.
    }
}
```

Pour `chan_calc()`, utiliser une boucle indexée sur les cinq ou six canaux concernés. Remplacer la comparaison :

```
CH.Same(new ArrayPointer<FM_CH>(ym2612.CH, 2))
```

Par :

```
channelIndex == 2
```

### **3.2. Supprimer les pointeurs des connexions FM**

**Fichiers :** `Ym2612.State.cs`, `Ym2612.Operations.cs`.

Les propriétés `connect1`, `connect2`, `connect3`, `connect4` et `mem_connect` reconstruisent un `ArrayPointer<int>` à chaque accès.

Les indices de connexion existent déjà. Il suffit de les utiliser directement.

| Code actuel             | Remplacement                         |
| ----------------------- | ------------------------------------ |
| `CH[0].mem_connect[0]`  | `_signals[channel.mem_connectIndex]` |
| `CH[0].connect1.IsNull` | `channel.connect1Index < 0`          |
| `CH[0].connect1[0]`     | `_signals[channel.connect1Index]`    |
| `CH[0].connect2[0]`     | `_signals[channel.connect2Index]`    |
| `CH[0].connect3[0]`     | `_signals[channel.connect3Index]`    |
| `CH[0].connect4[0]`     | `_signals[channel.connect4Index]`    |

Supprimer ensuite ces cinq propriétés et la référence `_signals` conservée dans chaque objet `FM_CH`.

Cette modification préserve les huit algorithmes FM et le routage existant.

### **3.3. Simplifier le désaccordage des opérateurs**

Supprimer la propriété `DT` et la référence `_detune` de chaque `FM_SLOT`.

Dans `set_det_mul()` :

```
slot.DetuneIndex = (v >> 4) & 7;
```

Dans les méthodes de fréquence et de phase :

```
DetuneTable[(slot.DetuneIndex << 5) + kc]
```

Cela supprime la construction des pointeurs, leur soustraction et leurs conversions.

### **3.4. Mutualiser les tables de synthèse**

Actuellement, chaque instance recrée ces tables :

| Table          | Taille      |
| -------------- | ----------- |
| `tl_tab`       | 26 Kio      |
| `sin_tab`      | 4 Kio       |
| `lfo_pm_table` | 128 Kio     |
| `dt_tab`       | 1 Kio       |
| **Total**      | **159 Kio** |

Les déclarer `static readonly` et les initialiser une seule fois dans le constructeur statique.

Supprimer également la copie `lfo_pm_output_data.ToArray()` et exploiter directement les données constantes.

### **3.5. Supprimer les pointeurs du tampon audio**

Dans `YM2612Update()` :

```
private void YM2612Update(Span<int> buffer, int length)
```

Remplacer :

```
(buffer++)[0] = lt;
(buffer++)[0] = rt;
```

Par :

```
buffer[i * 2] = lt;
buffer[i * 2 + 1] = rt;
```

### **3.6. Réduire les accès mémoire dans&#x20;**`chan_calc()`

Récupérer directement les quatre opérateurs une seule fois par canal :

```
FM_SLOT slot1 = channel.SLOT[0];
FM_SLOT slot2 = channel.SLOT[2];
FM_SLOT slot3 = channel.SLOT[1];
FM_SLOT slot4 = channel.SLOT[3];

int maskIndex = channel.ALGO << 2;
```

Employer ensuite ces références pendant la synthèse, le feedback et l'avancement des phases.

Attention à l'ordre physique des opérateurs : **0, 2, 1, 3**.

### **3.7. Regrouper saturation et mixage**

`YM2612Update()` effectue actuellement six saturations séparées, puis un second parcours pour le mixage.

Supprimer les six blocs de saturation et effectuer directement celle-ci dans la boucle de mixage :

```
int value = Math.Clamp(out_fm[channel], -8192, 8191);
```

### **3.8. Simplifier les masques des algorithmes FM**

Remplacer les 16 affectations répétées de `YM2612Config()` par deux tables statiques de 32 masques :

- Une table pour Discrete et Integrated.
- Une table pour Enhanced.

Sélectionner la table lors de `Configure()`.

Les masques restent strictement identiques aux valeurs actuelles.

## **4. Priorités**

| Modification                      | Priorité     |
| --------------------------------- | ------------ |
| Suppression des pointeurs simulés | Très haute   |
| Connexions FM directes            | Très haute   |
| Parcours directs des opérateurs   | Très haute   |
| Mutualisation des tables          | Haute        |
| Désaccordage direct               | Haute        |
| Validation des contextes          | Haute        |
| Saturation et mixage              | Moyenne      |
| Configuration des masques         | Moyenne      |
| Réorganisation et indentation     | Structurelle |

J'ai examiné les cinq fichiers du YM2612 et son raccordement SegaEmu. Ces corrections proviennent directement du code existant. Les gains exacts restent non mesurés et la fidélité matérielle exhaustive reste à vérifier.