Non, je n'avais pas tout traité. Il manque encore des parties importantes dans les huit unités, et certaines propositions précédentes sont trop partielles pour être directement exploitables.

La bonne approche est de croiser **le manuel Hitachi, les implémentations d'émulateurs existantes et le code actuel de RetroMediaLab**, en privilégiant les sources qui implémentent réellement le SH7095 ou un périphérique matériel compatible.

Il faut également distinguer les fonctionnalités du SH7095 de celles des autres variantes SH-2 : une implémentation existante n'est pas nécessairement exacte pour cette puce.

# **1. Sources de référence à exploiter**

## **Documentation matérielle Hitachi**

| Document                                  | Lien                                                                                                              |
| ----------------------------------------- | ----------------------------------------------------------------------------------------------------------------- |
| SH7095 Hardware User Manual — PDF complet | [RetroCDN](https://retrocdn.net/images/8/88/Hitachi_SH7095_Hardware_User_Manual.pdf?utm_source=chatgpt.com)       |
| Manuel consultable page par page          | [ManualsLib](https://www.manualslib.com/manual/1833111/Hitachi-Sh7095.html?utm_source=chatgpt.com)                |
| Manuel intégral sous forme de texte       | [Manuzoid](https://manuzoid.com/manuals/dmlNe-Hitachi%20SH7095%20Hardware%20User%20Manual?utm_source=chatgpt.com) |
| Table des matières détaillée              | [Index du manuel](https://www.manualslib.com/products/Hitachi-Sh7095-11000981.html?utm_source=chatgpt.com)        |

La version Manuzoid constitue une autre source intéressante : elle contient le texte du manuel et permet de rechercher directement les noms de registres.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://manuzoid.com\&sz=32)

manuzoid.com+1



## **Codes sources d'émulateurs**

**Mednafen — C++ — SH7095**

C'est la référence à privilégier, car son cœur Saturn cible explicitement le **SH7095**, et pas seulement un SH-2 générique.

- [sh7095.inc — implémentation principale](https://sources.debian.org/src/mednafen/1.32.1%2Bdfsg-2/src/ss/sh7095.inc/?utm_source=chatgpt.com)
- [sh7095.h — structures et états](https://sources.debian.org/src/mednafen/1.32.1%2Bdfsg-2/src/ss/sh7095.h/?utm_source=chatgpt.com)
- [sh7095_ops.inc — instructions](https://sources.debian.org/src/mednafen/1.32.1%2Bdfsg-2/src/ss/sh7095_ops.inc/?utm_source=chatgpt.com)
- [Dossier Saturn complet](https://sources.debian.org/src/mednafen/1.32.1%2Bdfsg-2/src/ss/?utm_source=chatgpt.com)

L'implémentation principale représente environ **125 Ko de code source**.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://sources.debian.org\&sz=32)

Debian Sources



**ares — C++ — SH7604**

Référence complémentaire pour les périphériques, le cache et le raccordement des interruptions.

[Dépôt ares](https://github.com/ares-emulator/ares?utm_source=chatgpt.com)

Attention aux différences matérielles SH7604/SH7095 et à son architecture privilégiant parfois la simplicité plutôt que les performances.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://github.com\&sz=32)

GitHub



**MAME — C++ — famille SH7600**

Particulièrement intéressant pour comparer la gestion des exceptions entre interpréteur et recompilateur dynamique.

- [sh2.cpp](https://github.com/mamedev/mame/blob/master/src/devices/cpu/sh/sh2.cpp?utm_source=chatgpt.com)
- [Dossier SuperH](https://github.com/mamedev/mame/tree/master/src/devices/cpu/sh?utm_source=chatgpt.com)

Licence BSD-3-Clause pour le fichier SH-2 consulté.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://github.com\&sz=32)

GitHub



**Attention aux licences :** Mednafen est sous GPL. Il faut étudier son comportement et réimplémenter les algorithmes matériels conformément au manuel, plutôt que copier aveuglément son code dans RetroMediaLab.

# **2. UBC — Compléter le contrôleur de points d'arrêt**

### **Documentation**

| Section | Pages imprimées | Fonction              |
| ------- | --------------- | --------------------- |
| 6.2.3   | 100–101         | BBRA                  |
| 6.2.8   | 104             | BBRB                  |
| 6.2.9   | 105–107         | BRCR                  |
| 6.3.2   | 109             | Break sur instruction |
| 6.3.3   | 109             | Break sur données     |
| 6.3.4   | 110             | Break sur bus externe |
| 6.3.5   | 110             | PC sauvegardé         |
| 6.3.8   | 114             | Compatibilité SH7000  |

[Accéder au chapitre UBC du manuel](https://www.manualslib.com/manual/1833111/Hitachi-Sh7095.html?page=106\&utm_source=chatgpt.com).

### **Ce qui manque réellement**

Les comparateurs présents dans le dernier commit ne constituent qu'une petite partie de l'UBC. Il manque le moteur qui les utilise, notamment les séquences A→B, la qualification des événements et l'exception matérielle.

### **Architecture à utiliser**

Créer un contrat générique dans SH-2 pour notifier l'exécution effective d'une instruction, indépendamment de la lecture utilisée pour construire les blocs compilés.

Exemple de contrat à intégrer :

```
public interface ISh2InstructionObserver
{
    bool InstructionObservationEnabled { get; }

    bool BeforeInstruction(uint pc);

    void AfterInstruction(
        uint instructionPc,
        uint nextPc);
}
```

Le SH7095 doit rester propriétaire des registres UBC, de leurs comparateurs et de leurs conditions.

Le moteur SH-2 doit rester propriétaire de la prise d'exception, de la sauvegarde de SR/PC et de l'état des delay slots.

### **Comment ne pas se tromper**

- Ne jamais déclencher un breakpoint depuis une simple prélecture de compilation.
- Ne pas assimiler un breakpoint matériel à un breakpoint du débogueur RML.
- Ne pas implémenter l'UBC exclusivement dans l'interpréteur.
- Ne pas injecter systématiquement des callbacks dans tous les blocs natifs lorsque l'UBC est désactivé.
- Lors d'un changement effectif des conditions UBC, invalider les blocs concernés ou changer leur politique de compilation.
- Tester les instructions exécutées en delay slot et les branchements non pris.

Le manuel donne une priorité de **15** au user break, distincte du NMI de priorité 16.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://retrocdn.net\&sz=32)

retrocdn.net



Les mécanismes d'exceptions interprétées et dynamiques de MAME constituent une référence de raccordement, mais ne remplacent pas les règles UBC du SH7095.

### **BRCR — Masques exacts retrouvés**

J'ai maintenant retrouvé la table du **SH7095**, et non celle du SH7750, qui est différente.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://retrocdn.net\&sz=32)

retrocdn.net



| Bit | Masque   | Fonction |
| --- | -------- | -------- |
| 15  | `0x8000` | CMFCA    |
| 14  | `0x4000` | CMFPA    |
| 13  | `0x2000` | EBBE     |
| 12  | `0x1000` | UMD      |
| 10  | `0x0400` | PCBA     |
| 7   | `0x0080` | CMFCB    |
| 6   | `0x0040` | CMFPB    |
| 4   | `0x0010` | SEQ      |
| 3   | `0x0008` | DBEB     |
| 2   | `0x0004` | RWAB     |

Ajouter les constantes suivantes :

```
public const ushort UbcCmfca = 0x8000;
public const ushort UbcCmfpa = 0x4000;
public const ushort UbcEbbe  = 0x2000;
public const ushort UbcUmd   = 0x1000;
public const ushort UbcPcba  = 0x0400;

public const ushort UbcCmfcb = 0x0080;
public const ushort UbcCmfpb = 0x0040;
public const ushort UbcSeq   = 0x0010;
public const ushort UbcDbeb  = 0x0008;
public const ushort UbcRwab  = 0x0004;

public const ushort UbcConditionFlags = 0xc0c0;
public const ushort UbcDefinedBits = 0xf4dc;
```

Il faut encore appliquer les droits d'écriture individuels de ces bits, et pas simplement autoriser l'écriture de l'intégralité du masque `0xf4dc`.

**Découverte importante : Mednafen reconnaît explicitement dans ses commentaires que SCI, UBC et BSC sont largement non émulés.** Il ne peut donc pas servir d'implémentation complète pour ces trois unités.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://sources.debian.org\&sz=32)

Debian Sources



# **3. DMAC — Référence C++ directement exploitable**

Mednafen possède un moteur DMA beaucoup plus développé que le SH7095 actuel de RetroMediaLab.

Dans [sh7095.inc](https://sources.debian.org/src/mednafen/1.32.1%2Bdfsg-2/src/ss/sh7095.inc/?utm_source=chatgpt.com), rechercher notamment :

| Fonction                  | Utilité                                   |
| ------------------------- | ----------------------------------------- |
| `DMA_DoTransfer`          | Exécution des transferts                  |
| `DMA_RunCond`             | Conditions d'activation                   |
| `DMA_RecalcRunning`       | Recalcul après modification des registres |
| `DMA_CheckEnterBurstHack` | Gestion du mode burst                     |
| `DMA_StartSG`             | Gestion temporelle                        |

Le moteur utilise également une horloge DMA distincte et un état d'arbitrage round-robin.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://sources.debian.org\&sz=32)

Debian Sources



Attention : les méthodes dont le nom contient `Hack` ne doivent pas être portées telles quelles. Elles peuvent représenter des compromis spécifiques à l'émulation Saturn.

### **Fonctionnalités à terminer**

| Fonctionnalité                    | Manuel       |
| --------------------------------- | ------------ |
| SAR/DAR et modes d'incrémentation | 9.2.1–9.2.2  |
| TCR et compteur nul               | 9.2.3        |
| CHCR et protections               | 9.2.4        |
| DRCR                              | Chapitre 9.2 |
| DMAOR                             | 9.2.7        |
| Requêtes de transfert             | 9.3          |
| Priorités fixe et alternée        | 9.3.3        |
| Transferts simples/doubles        | 9.3          |
| Transferts 16 octets              | 9.3.6        |
| Timing et arbitrage               | 9.3–9.5      |

### **Architecture recommandée pour le transfert**

Ne plus représenter systématiquement un transfert par deux cycles.

Introduire un état décrivant la transaction en cours :

```
private enum DmaTransferPhase : byte
{
    Idle,
    AwaitingBus,
    Reading,
    Writing,
    Completing
}

private struct DmaTransferState
{
    public DmaTransferPhase Phase;

    public int Channel;
    public uint Source;
    public uint Destination;
    public uint Remaining;

    public byte Size;
    public byte WordsRead;
    public byte WordsWritten;

    public ulong NextEvent;

    public uint Data0;
    public uint Data1;
    public uint Data2;
    public uint Data3;
}
```

Ce modèle permettra de suspendre et restaurer un transfert, de gérer le bus occupé et de ne pas effectuer quatre lectures et quatre écritures matériellement distinctes au même instant.

Le stockage des quatre mots directement dans la structure évite une allocation par transaction.

Les échéances doivent être calculées par le BSC, selon la configuration matérielle et les réponses du bus externe.

**Ne pas remplacer les lectures DMA par les lectures CPU ordinaires**, car elles ne doivent pas déclencher les mécanismes de polling propres à l'exécution CPU.

# **4. BSC — Bus State Controller**

C'est probablement **le plus gros chantier restant**. Il ne suffit pas de simuler le compteur de rafraîchissement.

## **Documentation précise**

| Section  | Fonction                               |
| -------- | -------------------------------------- |
| 7.2.1    | BCR1                                   |
| 7.2.2    | BCR2 et largeurs du bus                |
| 7.2.3    | WCR et wait states                     |
| 7.2.4    | MCR et configuration mémoire           |
| 7.3      | Alignement et découpage des accès      |
| 7.4      | Accès mémoire ordinaires               |
| 7.5      | SDRAM                                  |
| 7.6      | DRAM                                   |
| 7.7      | Rafraîchissement                       |
| 7.8–7.11 | Autres fonctions du bus et précautions |

[Chapitre BSC du manuel Hitachi](https://www.manualslib.com/manual/1833111/Hitachi-Sh7095.html?page=128\&utm_source=chatgpt.com).

## **Architecture à mettre en place**

Le SH7095 doit déterminer le déroulement des transactions physiques. La machine externe doit uniquement fournir les données, les signaux et les caractéristiques électriques/logiques des périphériques raccordés.

Créer un contrat générique de transaction, par exemple :

```
public enum Sh7095BusCycleType : byte
{
    InstructionFetch,
    DataRead,
    DataWrite,
    DmaRead,
    DmaWrite,
    Refresh,
    SdramModeSet
}

public readonly record struct Sh7095BusCycle(
    uint Address,
    int Width,
    Sh7095BusCycleType Type,
    uint Data,
    ulong StartCycle);

public readonly record struct Sh7095BusResponse(
    uint Data,
    int AdditionalWaitStates);
```

Le contrat externe doit permettre de représenter les transactions physiques, les états WAIT et l'arbitrage :

```
public interface ISh7095ExternalBus
{
    bool BusAvailable { get; }

    Sh7095BusResponse Transfer(
        in Sh7095BusCycle cycle);

    void Refresh(
        int area,
        uint rowAddress);
}
```

Ce contrat est une proposition architecturale, pas une interface déjà présente dans RML.

### **Comment coder correctement**

Le BSC doit décoder l'adresse en zone CS, déterminer la largeur configurée, découper l'opérande en transactions physiques et calculer les délais.

Par exemple, une lecture 32 bits sur un bus 16 bits nécessite deux transactions physiques. Elle ne doit pas être considérée comme une seule transaction simplement parce que l'API C# utilise `Read32()`.

Le moteur de rafraîchissement doit gérer :

```
private enum RefreshPhase : byte
{
    Idle,
    Requested,
    AwaitingBus,
    Precharge,
    Refreshing,
    Completing
}
```

La demande `_refreshPending` déjà implémentée doit être acquittée lorsqu'elle est effectivement prise en charge par le contrôleur.

### **Erreurs à éviter**

- Ajouter deux fois les wait states, dans le SH7095 et dans la machine externe.
- Introduire les adresses de RAM spécifiques à la Saturn ou à la 32X dans le BSC.
- Rafraîchir la mémoire à chaque cycle CPU.
- Ignorer la priorité des transactions déjà engagées.
- Considérer DRAM et SDRAM comme identiques.
- Supprimer les états intermédiaires lors des sauvegardes.

**Aucun des émulateurs inspectés jusqu'ici ne constitue une référence exhaustive du BSC.** Mednafen reconnaît notamment que cette unité reste largement non émulée.

# **5. DIVU — Unité de division**

## **Documentation**

[Chapitre DIVU du manuel](https://www.manualslib.com/manual/1833111/Hitachi-Sh7095.html?page=288\&utm_source=chatgpt.com).

| Section  | Fonction                 |
| -------- | ------------------------ |
| 10.2.1   | DVSR                     |
| 10.2.2   | DVDNT                    |
| 10.2.3   | DVCR                     |
| 10.2.4   | VCRDIV                   |
| 10.2.5–6 | DVDNTH/DVDNTL            |
| 10.3.1–2 | Divisions 64/32 et 32/32 |
| 10.3.3   | Débordements             |
| 10.4.1–2 | Accès et flag OVF        |

## **Sources C++**

- [Mednafen — sh7095.inc](https://sources.debian.org/src/mednafen/1.32.1%2Bdfsg-2/src/ss/sh7095.inc/?utm_source=chatgpt.com)
- [MAME — périphériques SuperH](https://github.com/mamedev/mame/tree/master/src/devices/cpu/sh?utm_source=chatgpt.com)

## **État à ajouter**

```
private struct DivisionState
{
    public bool Active;
    public bool Wide;
    public bool Overflow;

    public int Divisor;
    public long Dividend;

    public uint Quotient;
    public uint Remainder;

    public ulong StartedAt;
    public ulong CompletesAt;
}
```

La division doit être déclenchée par l'écriture matérielle autorisée, puis terminer à l'échéance prévue.

Il faut distinguer :

- Les résultats finaux.
- Les résultats intermédiaires lors d'une lecture anticipée.
- La division par zéro.
- Le débordement positif et négatif.
- Le cas `long.MinValue / -1`, qui provoquerait une exception dans le code C# si mal traité.
- Les écritures dans les registres pendant une division.
- Le déclenchement de l'interruption OVFIE.

Ne pas confondre la DIVU avec l'instruction CPU `DIV1`, qui appartient au cœur SH-2 générique.

La protection hypothétique de DVCR.OVF reste abandonnée conformément à ta décision.

**Les valeurs exactes de latence et les résultats intermédiaires n'ont pas encore été suffisamment vérifiés pour fournir ici le moteur définitif.**

# **6. INTC — Vectorisation externe**

Cette partie est désormais beaucoup mieux documentée.

Le manuel confirme :

- IRL1 à IRL15 représentent directement les priorités 1 à 15.
- En mode automatique, les vecteurs vont de 64 à 71.
- En mode externe, le vecteur est fourni lors de l'acquittement par D7–D0, avec assertion d'IVECF.&#x20;

  [image](https://www.google.com/s2/favicons?domain=https://retrocdn.net\&sz=32)

  retrocdn.net+1



## **Code du vecteur automatique**

```
private static int GetAutoVector(int level)
{
    if (level is < 1 or > 15)
        throw new ArgumentOutOfRangeException(
            nameof(level));

    return 64 + (level >> 1);
}
```

## **Décodage des broches IRL**

```
public void SetIrlInputs(byte pins)
{
    int level = 15 - (pins & 0x0f);

    SetExternalInterrupt(
        level,
        level == 0 ? 0 : GetAutoVector(level));
}
```

## **Vectorisation externe**

Créer un contrat permettant au périphérique externe de répondre pendant l'acquittement :

```
public interface ISh7095InterruptVectorBus
{
    byte FetchInterruptVector(int level);
}
```

Dans le SH7095 :

```
private int ResolveExternalVector(int level)
{
    if ((_io[0xe1] & 1) == 0)
        return GetAutoVector(level);

    if (_external is ISh7095InterruptVectorBus bus)
        return bus.FetchInterruptVector(level) & 0x7f;

    throw new InvalidOperationException(
        "External interrupt vector bus is not connected.");
}
```

L'exception ci-dessus constitue une erreur de configuration de l'émulateur, et non une exception matérielle SH7095.

**Attention :** il faut appeler cette résolution au moment de l'acceptation effective de l'interruption. Le contrat actuel du SH-2, qui acquitte un niveau et un vecteur déjà sélectionnés, devra donc être adapté.

Mednafen possède précisément un raccordement de récupération des vecteurs externes entre ses SH7095 et la machine Saturn.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://github.com\&sz=32)

GitHub



# **7. SCI — Mode multiprocesseur**

## **Documentation**

- [Section SCI du manuel](https://www.manualslib.com/manual/1833111/Hitachi-Sh7095.html?page=334\&utm_source=chatgpt.com)
- Sections 13.2.5 à 13.2.7 : SMR, SCR, SSR.
- Section 13.3.3 : communication multiprocesseur.
- Section 13.4 : interruptions et DMA.

## **État supplémentaire**

```
private bool _serialTxMultiprocessorBit;
private bool _serialRxMultiprocessorBit;
```

Ces valeurs doivent représenter les bits réellement présents dans les registres de décalage, indépendamment des modifications ultérieures de SSR.

## **Helpers**

```
private bool SerialMultiprocessorEnabled =>
    (_io[0] & 0x84) == 0x04;

private bool SerialMultiprocessorInterruptEnabled =>
    (_io[2] & 0x08) != 0;

private void LatchTransmitMultiprocessorBit()
{
    _serialTxMultiprocessorBit =
        (_io[4] & 1) != 0;
}
```

Au chargement du TSR, mémoriser MPBT.

Lors de la réception, mémoriser le bit MP après les bits de données.

Il faut intégrer le filtrage des trames dans le moteur existant, avant RDRF, RXI et la requête DMA.

### **Tests indispensables**

| Cas                          | Vérification                         |
| ---------------------------- | ------------------------------------ |
| MP désactivé                 | Comportement SCI actuel              |
| MP activé                    | Bit MP à la place de la parité       |
| MPIE actif, MP reçu = 0      | Filtrage de la trame                 |
| MPIE actif, MP reçu = 1      | Réception de l'adresse               |
| Modification MPBT pendant TX | Aucun changement de la trame engagée |
| Framing error                | Comportement d'erreur conforme       |
| Double buffering             | Bits MP indépendants                 |
| Save/Load                    | Restauration au milieu du bit MP     |

Il ne faut pas réécrire le SCI existant : le moteur bit par bit et par échéances est déjà opérationnel.

# **8. Cache — Cycles de remplissage**

Le pseudo-LRU, les invalidations et les accès larges ont déjà été largement corrigés.

Le principal manque est désormais le **coût matériel des transactions de remplissage**.

## **Sources**

- [Mednafen — cache SH7095](https://sources.debian.org/src/mednafen/1.32.1%2Bdfsg-2/src/ss/sh7095.inc/?utm_source=chatgpt.com)
- [ares — composants processeurs](https://github.com/ares-emulator/ares/tree/master/ares/component/processor?utm_source=chatgpt.com)
- [Manuel Hitachi, chapitre 8](https://www.manualslib.com/manual/1833111/Hitachi-Sh7095.html?page=214\&utm_source=chatgpt.com)

## **Code à modifier**

`Services/Cache/Sh7095.Cache.Load.cs`

Actuellement, la ligne est remplie par quatre appels `Fetch32()`.

Il faut déterminer les délais à partir du BSC, notamment si les quatre longwords peuvent être lus en burst SDRAM.

Introduire un résultat de remplissage :

```
private readonly record struct CacheFillResult(
    int Line,
    int WaitStates);
```

Puis faire remonter le nombre réel de cycles aux chemins CPU concernés.

### **Précautions**

- Un cache hit ne doit pas produire de transaction externe.
- Un cache miss doit produire les transactions nécessaires.
- Un remplissage SDRAM burst ne possède pas forcément le même coût que quatre lectures indépendantes.
- `TryMapFetch()` utilisé pour compiler ne doit pas provoquer artificiellement des cycles matériels.
- L'interpréteur et le dynarec doivent comptabiliser les mêmes cycles.
- Les lectures natives doivent conserver leur chemin rapide en cas de hit valide.

Cette correction dépend directement du moteur BSC. Il ne faut donc pas définir des délais arbitraires dans `LoadCacheLine()`.

# **9. Standby — Sleep, software standby et module stop**

## **Documentation**

[Chapitre 14 du manuel Hitachi](https://www.manualslib.com/manual/1833111/Hitachi-Sh7095.html?page=386\&utm_source=chatgpt.com).

Le tableau 2.19 confirme les différences entre les trois mécanismes d'arrêt.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.manualslib.com\&sz=32)

ManualsLib+1



## **États**

```
public enum Sh7095PowerState : byte
{
    Running,
    Sleep,
    Standby,
    Stabilizing
}
```

```
private Sh7095PowerState _powerState;
private ulong _standbyWakeDeadline;
```

SBYCR se trouve à `FFFFFE91`, adresse également utilisée par Mednafen.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://sources.debian.org\&sz=32)

Debian Sources



```
private const int StandbyControlRegister = 0x91;
private const byte StandbySelect = 0x80;

private bool SoftwareStandbySelected =>
    (_io[StandbyControlRegister] & StandbySelect) != 0;
```

## **Contrat CPU**

```
public interface ISh2PowerControlBus
{
    void EnterSleepInstruction();

    bool CanResumeExecution { get; }
}
```

Ce raccordement doit être appelé lors de l'exécution réelle de `SLEEP`, dans les moteurs interprété et recompilé.

Le SH7095 décide alors quels périphériques continuent de fonctionner.

| Mode        | CPU    | Périphériques            |
| ----------- | ------ | ------------------------ |
| Running     | Actif  | Selon configuration      |
| Sleep       | Arrêté | Actifs                   |
| Standby     | Arrêté | Arrêtés                  |
| Stabilizing | Arrêté | Selon séquence de réveil |

En module standby, seuls les périphériques sélectionnés doivent être arrêtés. Les règles de conservation ou de réinitialisation de leurs registres diffèrent selon le module.

**Ne pas implémenter le standby comme un simple booléen&#x20;**`Sleeping`**&#x20;dans le SH-2 générique.** Ce booléen ne suffit pas à représenter les effets sur les périphériques et les horloges du SH7095.

# **10. Sources de validation supplémentaires**

Pour éviter de reproduire les approximations d'émulateurs existants, voici également des projets utiles à examiner :

| Projet    | Intérêt                                | Source                                                                                            |
| --------- | -------------------------------------- | ------------------------------------------------------------------------------------------------- |
| Mednafen  | SH7095, cache, DMA, exceptions         | [Sources](https://sources.debian.org/src/mednafen/1.32.1%2Bdfsg-2/src/ss/?utm_source=chatgpt.com) |
| ares      | Périphériques SH-2 et cache            | [GitHub](https://github.com/ares-emulator/ares?utm_source=chatgpt.com)                            |
| MAME      | Interpréteur, DRC et exceptions        | [SuperH](https://github.com/mamedev/mame/tree/master/src/devices/cpu/sh?utm_source=chatgpt.com)   |
| Yabause   | Émulation Saturn et périphériques SH-2 | [GitHub](https://github.com/Yabause/yabause?utm_source=chatgpt.com)                               |
| PicoDrive | DMA et intégration 32X                 | [GitHub](https://github.com/notaz/picodrive?utm_source=chatgpt.com)                               |
| Kronos    | Émulation Saturn et ST-V               | [GitHub](https://github.com/FCare/Kronos?utm_source=chatgpt.com)                                  |
| 5thPlanet | Implémentation SH-2 en Rust            | [GitHub](https://github.com/hiroshiyui/5thPlanet?utm_source=chatgpt.com)                          |

Les trois premiers ont été examinés au moins partiellement. Les autres sont des pistes complémentaires dont je n'ai pas vérifié exhaustivement les implémentations.

# **11. Ordre technique pour terminer toutes les unités**

L'ordre doit respecter les dépendances matérielles :

Les optimisations doivent être effectuées sur les unités correspondantes et non dans la machine Sega.

# **12. Bilan exhaustif de la couverture**

| Unité               | Documentation retrouvée | Code de référence   | Implémentation C# intégrale fournie |
| ------------------- | ----------------------- | ------------------- | ----------------------------------- |
| UBC                 | Oui                     | Partiel             | Non                                 |
| DMAC                | Oui                     | Oui, Mednafen       | Non                                 |
| BSC                 | Oui                     | Partiel             | Non                                 |
| DIVU                | Oui                     | Sources identifiées | Non                                 |
| INTC                | Oui                     | Oui                 | Partielle                           |
| SCI multiprocesseur | Oui                     | Partiel             | Partielle                           |
| Cache               | Oui                     | Oui                 | Partielle                           |
| Standby             | Oui                     | Partiel             | Non                                 |

**Je n'ai oublié aucune des huit unités dans ce complément. En revanche, je n'ai pas terminé leur implémentation complète.**

Les sources et liens ci-dessus permettent de poursuivre les recherches beaucoup plus précisément, mais plusieurs fichiers sources et tables matérielles restent à examiner en détail. Les interfaces et structures proposées sont des bases architecturales, pas des remplacements directement compilables.

Je ne considère donc toujours pas le SH7095 comme terminé, et je ne prétends pas avoir livré l'intégralité du code que tu avais initialement demandé.

## Ordre transmis par l'utilisateur dans l'image

BSC (transactions physiques) → DMAC (arbitrage/transferts) → cache (remplissage/timings) → INTC (vectorisation externe) → UBC (exceptions matérielles) → DIVU et SCI multiprocesseur → standby et validation générale.

Ce second complément sera exécuté après les points du premier document, conformément à la dernière instruction utilisateur. Aucun point du premier document n'est supprimé.


# Exécution dans l'ordre technique transmis

Les chemins des actions de production sont relatifs à `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/`, sauf SH-2 explicitement indiqué. Le premier document a été traité avant ce complément. Aucune unité de ce complément n'est encore déclarée complète.

- [x] 1 — BSC : transactions physiques
  - [x] Créer Enums/Sh7095.Bus.Cycle.Type.cs, Models/Sh7095.Bus.Cycle.cs, Models/Sh7095.Bus.Response.cs et Interfaces/ISh7095.External.Bus.cs avec les contrats de transaction proposés, les unités de largeur explicites et la largeur CS0 fournie par le raccordement matériel.
  - [x] Modifier ce document avec les tableaux Hitachi vérifiés et la distinction entre bus logique existant et contrat physique explicite : aucune caractéristique électrique ou largeur CS0 supposée pour les machines actuelles.
  - [x] Modifier les quatre contrats BSC préparés pour séparer la connaissance des WAIT avant la fin d'un beat de l'effet de transfert à sa fin ; ajouter Models/Sh7095.BSC.Transaction.cs et Enums/Sh7095.BSC.Phase.cs avec les données des transactions interrompues.
  - [x] Créer Services/BSC/Sh7095.BSC.WaitStates.cs, .SDRAM.cs et .DRAM.cs avec décodage de largeur/mémoire, waits ordinaires et périodes mémoire d'après les tableaux vérifiés.
  - [x] Créer artifacts/sh7095-physical-bus/Bench.csproj et Program.cs pour relever le coût du raccordement logique existant avant l'ajout du chemin physique ; conserver les mesures Debug/Release.
  - [x] Compléter tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/SH7095/Sh7095.Tests.Shared.cs avec les tableaux légaux de décodage mémoire/largeur, séparément des mesures.
  - [x] Créer les captures de référence des figures BSC nécessaires dans artifacts/sh7095-physical-bus/manual-bsc/ à partir du manuel PDF déjà disponible ; modifier ce document avec les cycles vérifiés graphiquement.
  - [x] Modifier Models/Sh7095.BSC.Transaction.cs et Services/BSC/Sh7095.BSC.SDRAM.cs, .DRAM.cs, .Bus.cs et .Arbitration.cs : banques actives, précharge/récupération, cycles SDRAM vides et pseudo-SRAM.
  - [x] Créer Services/BSC/Sh7095.BSC.Refresh.Physical.cs et .Command.cs pour les commandes mémoire, leurs masques CS et leurs phases ; modifier Models/Sh7095.Bus.Cycle.cs, Sh7095.BSC.Transaction.cs et le contexte pour ces états sans écraser un résultat CPU non encore consommé.
  - [x] Modifier Services/Reset/Sh7095.Reset.cs, Services/Execution/Sh7095.Execution.Transition.cs, BSC/Arbitration.cs, .Bus.cs et .State.cs : différer le reset manuel jusqu’à la fin de l’accès engagé, conserver cette demande dans le contexte et empêcher une reprise du cadre CPU antérieur ; compléter Shared.cs sur les largeurs physiques et les callbacks de reset.
  - [x] Modifier Services/BSC/Sh7095.BSC.State.cs et les constantes de contexte pour les banques et nouvelles phases ; compléter les tests Shared existants sur les transitions et la restauration de ces phases.
  - [x] Créer Services/BSC/Sh7095.BSC.Clock.cs et modifier Timing/Sh7095.Timing.Synchronize.cs : conserver les durées des phases BSC pendant l’arrêt Standby et sa stabilisation, sans arrêter l’arbitrage BSC pendant le reset WDT manuel ; compléter Shared.cs avec restauration en plein arrêt et reprise des phases.
  - [x] Modifier Reset/Sh7095.Reset.cs, WDT/Sh7095.WDT.Overflow.cs, .Reset.cs, Timing/Sh7095.Timing.Event.cs et .Synchronize.cs : dater le signal WDT de 512 cycles à l’overflow même si un accès physique doit se terminer, publier WDTOVF à cet instant et différer seulement la reprise CPU ; compléter Shared.cs sur les pulses et les transactions longues, avec restauration.
  - [x] Modifier Services/BSC/Sh7095.BSC.Refresh.cs, .Request.cs et .Register.cs : commandes mode-set, auto/self-refresh, priorité et acquittement de la demande réelle ; préserver les états requis lors du reset manuel/standby.
  - [x] Modifier Services/BSC/Sh7095.BSC.Bus.cs, .Arbitration.cs, .WaitStates.cs, .SDRAM.cs, .DRAM.cs et .Refresh.cs avec les phases réellement définies par le manuel ; modifier Context/Reset pour sauvegarder les transactions et échéances intermédiaires, puis les chemins mémoire CPU pour ce raccordement.
  - [x] Compléter les tests SH7095 existants et créer un banc intrinsèque temporaire dans artifacts/sh7095-physical-bus/ : largeur 8/16/32, alignement, waits, arbitrage, rafraîchissement, états interrompus et coûts Debug/Release ; consigner les résultats.
  - [x] Modifier si nécessaire le raccordement des lectures logiques après analyse du surcoût Debug introduit, puis mesurer avant/après sans supprimer le chemin physique ni élargir aux machines.
- [x] 2 — DMAC : arbitrage et transferts
  - [x] Modifier artifacts/sh7095-physical-bus/Program.cs avec un relevé de référence DMA par mot transféré sur le bus logique existant, compteur et TE contrôlés hors mesure ; conserver les résultats Debug/Release avant modification de production.
  - [x] Créer Enums/Sh7095.DMAC.Phase.cs, Models/Sh7095.DMAC.Transaction.cs et Services/DMAC/Sh7095.DMAC.State.cs : canal, requête mémorisée, sources/destinations, compteurs, quatre données, phase et échéance ; réserver explicitement ces champs dans le contexte.
  - [x] Modifier Services/DMAC/Sh7095.DMAC.Register.cs, Memory/Read.cs et .Write.cs pour les accès 32 bits documentés : TCR limité à 24 bits, CHCR à 16 bits, TE effaçable seulement après lecture à 1 puis écriture à 0 ; intégrer le masque d’acquittement au reset, standby et contexte, et compléter les tests DMAC existants. Conserver les anciens accès de taille interdite comme comportement indéfini isolé, sans inventer leur réponse matérielle.
  - [x] Créer Services/DMAC/Sh7095.DMAC.Arbitration.cs et modifier .Transfer.cs : extraire la sélection du canal et la capture SAR/DAR/TCR/CHCR dans le modèle transactionnel commun, afin que le futur moteur par phases réutilise cet arbitrage sans seconde implémentation ; conserver les règles actuelles tant que leurs remplacements matériels ne sont pas raccordés.
  - [x] Créer Services/DMAC/Sh7095.DMAC.Transfer.Physical.cs et .Timing.Physical.cs : raccorder les phases du bus physique aux données persistantes, puis modifier Timing/Synchronize.cs, .Event.cs, BSC/Arbitration.cs, .Refresh.Physical.cs et DMAC/State.cs pour leurs échéances, propriété du bus et restauration. Cette étape de raccordement ne clôt pas les modes DACK/simple adresse ni le remplacement final du chemin logique atomique.
  - [x] Créer artifacts/sh7095-physical-bus/manual-dmac/ avec les figures 9.2 et 9.49 du manuel local pour vérifier les frontières d’arrêt avant de modifier les phases ; modifier ce document avec les règles établies.
  - [x] Créer Services/DMAC/Sh7095.DMAC.Stop.cs et modifier .Timing.Physical.cs, .Transfer.Physical.cs, BSC/Arbitration.cs, .Bus.cs, .SDRAM.cs, .State.cs et Models/Sh7095.BSC.Transaction.cs : arrêt forcé DME/DE à la fin du cycle engagé, état d’abandon mémorisé, compteurs des seules écritures complètes et arrêt NMI/AE à la frontière de l’unité ; compléter les tests Shared existants sur les effets, les registres et la restauration.
  - [x] Modifier Services/DMAC/Sh7095.DMAC.Timing.cs et .Transfer.cs pour utiliser le même moteur de phases avec le bus logique ; déplacer le driver générique depuis .Timing.Physical.cs, créer .Transfer.Logical.cs comme adaptateur ReadDma/Write/WaitStates et conserver .Transfer.Physical.cs pour le BSC. Supprimer le transfert atomique et le budget fixe, sérialiser le type d’accès avec une nouvelle signature de contexte, puis adapter uniquement les durées des contrôles 16 octets aux accès séparés (mêmes effets et assertions de données).
  - [x] Modifier Services/Execution/Sh7095.Execution.Transition.cs, DMAC/Sh7095.DMAC.Timing.cs et BSC/Sh7095.BSC.Arbitration.cs pour différer également les vecteurs de reset demandés depuis un callback SCI du DMA jusqu’à sa sortie ; compléter Shared.cs sur le bus physique, sans reprise de l’ancien transfert.
  - [x] Modifier Services/DMAC/Sh7095.DMAC.cs, .Transfer.cs et .State.cs, Services/Reset/Sh7095.Reset.cs, Services/Standby/Sh7095.Standby.cs et Constants/Sh7095.Context.Constants.cs pour alterner les canaux cycle-steal en priorité fixe après le premier transfert du canal 0 (§9.3.3), conserver la priorité des bursts et sauvegarder cette phase ; compléter Sh7095.Tests.DMAC.cs sur les ordres mixtes et la restauration.
  - [x] Modifier Enums/Sh7095.Bus.Cycle.Type.cs, Models/Sh7095.Bus.Cycle.cs, Interfaces/ISh7095.External.Bus.cs, Services/BSC/Sh7095.BSC.Bus.cs, .Refresh.Physical.cs et .State.cs, Services/DMAC/Sh7095.DMAC.Arbitration.cs, .Timing.cs, .Transfer.cs, .Stop.cs et .State.cs : représenter le transfert simple adresse dans une seule transaction physique avec le canal DACK, ne pas accéder au registre SAR/DAR ignoré, conserver les modes non raccordés comme erreurs explicites de l’hôte et sauvegarder la phase ; compléter Sh7095.Tests.Shared.cs et actualiser la signature du contexte.
  - [x] Créer artifacts/sh7095-physical-bus/manual-dmac/dack-sdram-*.png à partir des pages 263–265 du manuel local et modifier ce document avec les fenêtres DACK vérifiées sur les chronogrammes, avant leur raccordement aux phases BSC.
  - [x] Créer Models/Sh7095.DMAC.Signal.cs et Services/DMAC/Sh7095.DMAC.Pins.cs ; modifier Services/Timing/Sh7095.Timing.cs, BSC/Sh7095.BSC.Bus.cs, .SDRAM.cs, .DRAM.cs, DMAC/Sh7095.DMAC.State.cs, .Timing.cs, .Stop.cs, Reset/Sh7095.Reset.cs, Standby/Sh7095.Standby.cs Context/Sh7095.Context.Save.cs, .Load.cs et Execution/Sh7095.Execution.Transition.cs pour exposer les fronts DACK datés à la demi-clock, conserver leur continuité et restaurer leur échéance sans rejouer un front ; compléter Sh7095.Tests.Shared.cs et actualiser la signature du contexte.
  - [x] Mesurer le coût du raccordement DACK et du bus physique DMA avant/après.
    - [x] Créer artifacts/sh7095-physical-bus/dma-dack-before-Debug/RetroMediaLab.Chips.dll et dma-dack-before-Release/RetroMediaLab.Chips.dll en copiant les assemblies de référence encore présentes dans bin/Debug et bin/Release du banc avant son prochain build ; consigner leurs empreintes SHA256 dans dma-dack-reference-assemblies.log.
    - [x] Modifier artifacts/sh7095-physical-bus/Program.cs avec le cas DMA physique 32 bits, mêmes compteurs et données, et l’identification de la signature de contexte de l’assembly réellement chargée.
    - [x] Créer dans dma-dack-before-Debug/ et dma-dack-before-Release/ les fichiers RetroMediaLab.Tests.dll, RetroMediaLab.Tests.deps.json et RetroMediaLab.Tests.runtimeconfig.json issus du nouveau banc compilé, sans remplacer leur assembly Chips de référence.
    - [x] Créer artifacts/sh7095-physical-bus/dma-dack-cost-{Debug,Release}.log avec les passages alternés avant/après/après/avant, bus logique et physique séparés, puis modifier ce document avec les résultats.
    - [x] Supprimer uniquement les copies temporaires dma-dack-before-Debug/ et dma-dack-before-Release/ après leurs mesures ; conserver les empreintes et journaux.
  - [x] Simplifier l’exécution DMA entre échéances, conformément au recentrage demandé.
    - [x] Créer Services/DMAC/Sh7095.DMAC.Batch.cs et modifier Services/Timing/Sh7095.Timing.Event.cs, .cs et DMAC/Sh7095.DMAC.Transfer.cs pour regrouper la progression du bus logique jusqu’au prochain événement observable, conserver les accès et callbacks à leurs dates et ne synchroniser/recalculer les périphériques qu’aux frontières nécessaires.
    - [x] Compléter les tests DMAC existants sur les collisions d’échéance et callbacks ; créer les journaux Debug/Release ciblés et les mesures avant/après dans artifacts/sh7095-physical-bus/, avec copies temporaires dma-batch-before-{Debug,Release}/ des quatre fichiers du banc puis suppression de ces copies après mesure.
    - [x] Modifier ce document avec les résultats et ne conserver le regroupement que si la fidélité est préservée et le gain démontré.
  - [x] Modifier Services/Timing/Sh7095.Timing.cs, DMAC/Sh7095.DMAC.Pins.cs et BSC/Sh7095.BSC.Bus.cs pour ne programmer les demi-clocks DACK que lorsqu’un hôte écoute leurs fronts, tout en conservant le niveau aux clocks entières et le contexte ; compléter Sh7095.Tests.Shared.cs et consigner la validation Debug/Release et le coût DMA physique avant/après, puis supprimer les copies temporaires du banc.
  - [x] Modifier Services/DMAC/Sh7095.DMAC.Batch.cs pour rétablir l’échéance DMA avant la synchronisation finale lorsqu’un callback a déjà matérialisé les périphériques au même tick ; valider avec le contrôle de requête en attente ajouté à Sh7095.Tests.DMAC.cs.
  - [x] Modifier Services/DMAC/Sh7095.DMAC.Request.cs, .Arbitration.cs, .Register.cs, .Transfer.cs et .State.cs, Reset/Sh7095.Reset.cs et Standby/Sh7095.Standby.cs : mémoriser les demandes logiques par front, consommer une demande par unité cycle-steal et conserver celle du burst jusqu’à sa fin, avec restauration ; garder la détection par niveau existante dans les fenêtres indéterminées.
  - [x] Créer Services/DMAC/Sh7095.DMAC.Transfer.Internal.cs et modifier .Transfer.cs, .Timing.cs et .State.cs pour raccorder les autres registres internes autorisés par la table 9.7 aux accès existants du SH7095, sans lecture CPU sur le bus externe ; compléter Sh7095.Tests.DMAC.cs et .Shared.cs sur les requêtes, transferts et restaurations, puis consigner Debug/Release et le coût du chemin courant (copies temporaires des quatre fichiers du banc dans dma-requests-before-{Debug,Release}/, à supprimer après A/B/B/A).
  - [x] Modifier Services/DMAC/Sh7095.DMAC.Arbitration.cs, .Register.cs, .Request.cs, .Transfer.cs et .Timing.cs pour utiliser les phases de bus BSC, les requêtes matérielles et les protections du manuel ; ajouter le nouvel état transactionnel au contexte.
  - [x] Compléter les tests DMAC existants et le banc temporaire : chaque phase, TCR 0/1/2/3/4/5, modes, délais, arrêt/reprise et restauration ; consigner les mesures Debug/Release.
- [x] 3 — Cache : remplissage et timings
  - [x] Modifier artifacts/sh7095-physical-bus/Program.cs avec le coût intrinsèque des hits et miss de cache logiques, et créer les relevés de référence cache-before-{Debug,Release}.log avant modification.
  - [x] Modifier ce document avec les règles des §8.3/8.4.5 et 7.5.3 : longword demandé lu en dernier avec retour dans la ligne, remplissage 16 octets, et hits conservés sous ID/OD ; répartir les modifications concrètes de cache/BSC avant leur réalisation.
  - [x] Modifier Services/Cache/Sh7095.Cache.Load.cs, Memory/Sh7095.Memory.Fetch.cs, BSC/Sh7095.BSC.Bus.cs, .SDRAM.cs et .DRAM.cs : remplir une ligne par un opérande physique de 16 octets, commencer au longword suivant et reboucler dans la ligne pour livrer le longword demandé en dernier ; préserver les données de restauration et compléter Sh7095.Tests.Shared.cs.
  - [x] Modifier Sh7095.Tests.Shared.cs avec un hôte physique traçable pour exécuter le même programme cache en interpréteur et x64, comparer registres/clocks, vérifier l’absence de remplissage spéculatif et l’invalidation après écriture de code en cache.
  - [x] Créer Services/Cache/Sh7095.Cache.Load.Logical.cs et modifier .Load.cs, Bus/Sh7095.Bus.WaitStates.cs et Memory/Sh7095.Memory.Fetch.cs : propager les quatre coûts de lecture logique, les regrouper seulement pour des accès déclarés non temporels sans événement intermédiaire, et éviter leur double comptage.
  - [x] Modifier Memory/Sh7095.Memory.Read.cs et .Fetch.cs, Compilation/Sh7095.Compilation.Mapping.cs, Bus/Sh7095.Bus.Cpu.Compilation.cs, Compilation/Sh7095.Compilation.Tracking.cs et SH2/Compilation/Sh2X64Block.Memory.cs pour conserver les hits ID/OD et inhiber seulement le remplacement ; compléter les tests cache existants.
  - [x] Modifier les contrôles cache de SegaEmu/Mega32XChipTests.cs pour vérifier le coût payé au remplissage (et non une seconde attente) et les hits ID/OD selon le §8.4.5 ; compléter CPU/Hitachi/Sh2NativeCachedReadTests.cs et Sh2MappedMemoryTests.cs sur ces modes, et Sh7095.Tests.Shared.cs sur les échéances et accès groupés logiques.
  - [x] Modifier Cache/Sh7095.Cache.Load.cs, .Update.cs, Memory/Sh7095.Memory.Read.cs, .Write.cs et .Fetch.cs, Compilation/Sh7095.Compilation.Mapping.cs et .Tracking.cs, Bus/Sh7095.Bus.Cpu.Memory.cs et BSC/Sh7095.BSC.Register.cs pour conserver, lors du nouveau remplissage physique, la conversion CS2 little-endian déjà fournie par le BSC, les sous-accès et invalidations ; compléter les contrôles physiques et natifs existants sans modifier l’algorithme de conversion BSC.
  - [x] Modifier Services/Cache/Sh7095.Cache.Load.cs et les chemins fetch/CPU pour faire remonter les délais BSC réels sans transactions lors de la compilation ; conserver le chemin natif des hits, les invalidations et le pseudo-LRU.
  - [x] Modifier artifacts/sh7095-physical-bus/Program.cs pour distinguer RAM groupable et accès temporels ; créer cache-final-cost-{Debug,Release}.log avec le même banc exécuté avant/après, puis supprimer les copies temporaires cache-before-assembly-{Debug,Release}/ et consigner les résultats.
  - [x] Compléter les tests cache existants et le banc temporaire : hits/misses, largeur, burst et code automodifiant, interpréteur/x64, Debug/Release ; consigner les résultats.
- [x] 4 — INTC : vectorisation externe
  - [x] Créer Interfaces/ISh7095.Interrupt.Vector.Bus.cs et modifier Services/INTC/Sh7095.INTC.External.cs, .Vector.cs ainsi que le contrat d'acceptation SH-2 : broches IRL, vecteurs automatiques et résolution externe à l'acceptation effective.
  - [x] Compléter les tests INTC existants sur les quinze niveaux, ICR, masquage, moment de récupération du vecteur et erreurs de raccordement ; consigner les résultats.
- [x] 5 — UBC : exceptions matérielles
  - [x] Modifier Constants/Sh7095.UBC.Constants.cs et Services/UBC/Sh7095.UBC.Register.cs, .Sequence.cs et .Exception.cs avec les droits BRCR vérifiés ; créer le contrat d'observation des instructions réellement exécutées dans SH-2 et ses chemins interprété/x64, sans coût systématique si désactivé.
  - [x] Compléter les tests UBC existants : conditions indépendantes/A→B, CPU/DMA/externe, avant/après, SR/PC, delay slots, compilation sans break et restauration ; consigner les mesures.
- [x] 6 — DIVU et SCI multiprocesseur
  - [x] Reporter explicitement dans ce document le moteur temporel DIVU : latences et résultats intermédiaires non établis dans le complément. Conserver le calcul existant et OVF R/W, conformément à l’autorisation de conserver l’existant pour les comportements indéterminés.
  - [x] Consigner dans ce document la réutilisation des contrôles DIVU/SCI existants lors de la validation finale ; les nouvelles mesures sont reportées à la demande de l’utilisateur.
- [x] 7 — Standby et validation générale
  - [x] Modifier Enums/Sh7095.Power.State.cs et Services/Standby/Sh7095.Standby*.cs pour exposer Stabilizing et achever les raccordements requis par les nouvelles transactions ; actualiser la sérialisation et les validations.
  - [x] Modifier ce document avec la validation ciblée finale Debug/Release et l'état exact des huit unités.
  - [x] Supprimer uniquement les sources/projets temporaires ajoutés et leurs bin/obj, conserver les journaux de mesures utiles et vérifier le diff final.

## BSC : données vérifiées avant raccordement

- 7.2.2 : CS0 dépend des broches de mode ; sa largeur ne peut pas être déduite de BCR2. CS1/2/3 ordinaires : codes BCR2 1/2/3 = 8/16/32 bits, code 0 réservé. DRAM/SDRAM/pseudo-SRAM : MCR.SZ détermine 16/32 bits.
- 7.2.1 : BCR1.DRAM 0 = ordinary, 1 = SDRAM CS3, 2 = DRAM CS3, 3 = pseudo-SRAM CS3, 4 = SDRAM CS2, 5 = SDRAM CS2/CS3 ; 6/7 réservés. Aucun décodage réservé inventé.
- 7.4 : accès ordinary minimum deux cycles ; WCR sélectionne 0/1/2 waits ou 3 + champ long-wait BCR1. Les réponses WAIT ne sont prises en compte que lorsque le mode les autorise, sans ajout des anciens délais logiques une seconde fois.
- 7.9 : pauses fondées sur la zone et le sens de l'accès précédent ; les cycles déjà libres doivent être déduits. Read→write impose au moins un cycle même si IW=0. Pas de pause ajoutée arbitrairement après write→read.
- 7.5 : SDRAM distincte de DRAM ; CAS latency 1–4, RCD et TRP 1/2, cycle burst de 16 octets, huit beats sur bus 16 bits, quatre sur 32 bits. Les lectures simples laissent des cycles SDRAM vides ; elles ne sont pas assimilables à quatre lectures indépendantes.
- 7.6 : DRAM minimum trois cycles, RCD/TRP et CAS assert séparés, page mode et RAS-down conditionnels. Le rafraîchissement doit respecter la transaction déjà engagée.
- 7.10 : priorité refresh > requête externe > DMAC > CPU ; pas de cession au milieu d'un opérande découpé, d'un remplissage cache ou d'un bloc DMA 16 octets. L'acquittement de vecteur, la sauvegarde PC et celle de SR restent des accès distincts.
- Le source Mednafen `src/ss/sh7095.inc` contient bien des fonctions BSC_BusRead/BSC_BusWrite et des échéances SDRAM, mais avec des cas et délais propres à la Saturn. Il ne faut pas copier ses constantes de machine ni ses chemins nommés Hack comme timings universels du SH7095. Référence consultée : https://sources.debian.org/src/mednafen/1.32.1%2Bdfsg-2/src/ss/sh7095.inc/.

Les quatre fichiers de contrat sont préparés, sans activation d'un nouveau chemin mémoire. La décision sur le raccordement des hôtes existants est en attente ; aucun mode CS0 ou signal matériel absent n'a été inventé pour les machines actuelles. Aucun point DMAC/cache/INTC/UBC/DIVU du second complément n'a été anticipé.

## Raccordement retenu pour poursuivre sans hypothèse matérielle

Le moteur physique sera raccordé lorsqu'un hôte fournit le contrat physique explicite proposé. Le contrat logique ISh2Bus existant reste utilisable ; il ne prétend pas décrire des broches absentes ni ajouter une seconde fois les waits déjà produits par cet hôte. Aucun adaptateur ne devine les caractéristiques des machines existantes. Ce choix conserve leur fonctionnement et laisse le SH7095 autonome avec un véritable bus physique fourni par son propriétaire. Les raccordements machine non renseignés ne seront pas présentés comme une validation des timings physiques.

Le contrat proposé doit préciser le moment de l'effet d'une lecture/écriture : demander les WAIT après avoir déjà modifié le périphérique placerait les effets trop tôt. Le coût externe est donc annoncé sans effet de transfert, puis le transfert est effectué à son échéance. Le BSC reste propriétaire des cycles internes et de leur ordonnancement.

## Avancement BSC — chemin ordinary et transactions interrompues

Le groupe BSC reste ouvert. Le chemin ordinary physique est désormais raccordé aux lectures/écritures CPU et aux fetchs hors cache des hôtes qui fournissent le contrat explicite. Les bus logiques existants ne sont pas rebaptisés bus physiques et ne reçoivent pas de timings matériels supposés.

Réalisé et vérifié :
- Deux clocks minimales par beat ordinary, waits logiciels WCR/BCR1, WAIT externes autorisés seulement dans les modes documentés, largeur 8/16/32, byte-enable, assemblage des opérandes et retournement read→write.
- Les effets de lecture/écriture surviennent à l'échéance du beat ; la requête de WAIT préalable reste sans effet de transfert. La requête externe de bus n'interrompt pas un opérande déjà découpé ; le prochain opérande attend son événement de disponibilité.
- En sauvegarde/restauration après le premier beat d'un opérande découpé, les trois beats restants sont repris sans réexécuter le premier, en lecture et écriture. Les données externes sont restaurées par le propriétaire du média/mémoire dans le test ; le SH7095 ne prétend pas sérialiser le périphérique qu'il emprunte.
- Contexte de travail v7, `0x70950007`, actuellement 6 324 octets : transaction, données partielles, échéance et historique du bus explicitement sérialisés. Vérification du type de raccordement avant LoadContext et rejet des champs invalides sans mutation. Format encore susceptible d'être étendu pendant ce lot non commité.
- SaveContext refuse une capture depuis une instruction CPU non encore terminée ou depuis l'intérieur du callback de transfert atomique. Les phases périphériques hors de ce cadre peuvent être sauvegardées. La reprise CPU à une frontière d'instruction reste un point à vérifier dans le raccordement final ; aucune prise d'exception matérielle n'est inventée pour ces erreurs d'utilisation de l'hôte.

Validation : 14 cas ordinary/WAIT/arbitrage réussis en Debug et Release ; deux cas de reprise partielle et sept cas de contexte invalide passent dans la sélection ciblée complète de **498/498 Debug et 498/498 Release** (602/569 ms, durées de suite uniquement). Ensuite, 22 cas supplémentaires des tableaux BCR1/BCR2/MCR/CS0 passent en Debug ; leur Release sera inclus lors de la prochaine modification pertinente, sans répéter la suite juste pour ce compte rendu.

Coût du raccordement logique existant, ns/Read32 min/médiane/max, même banc et sept lots après chauffe :
- Debug : 20,486/20,985/21,995 → 21,678/23,251/25,874, médiane **+10,80 %**. Ce surcoût reste à analyser avant clôture BSC ; aucun gain annoncé.
- Release : 3,668/3,695/4,696 → 3,668/3,672/4,404, médiane −0,62 %, différence non significative revendiquée.

Journaux : `artifacts/sh7095-physical-bus/`. Banc encore utilisé par le travail BSC en cours ; suppression de ses sources/bin/obj prévue à la clôture, journaux conservés.

### Prochaine action, sans passer au DMAC

Achever BSC : états de banques et récupération DRAM/SDRAM, cycles vides SDRAM, pseudo-SRAM, commandes mode-set, auto/self-refresh avec acquittement de la demande réelle, arbitrage et sérialisation des nouveaux états. Le moteur actuel contient encore un refus explicite pour le timing pseudo-SRAM non implémenté et ne prétend pas exécuter les rafraîchissements physiques. Les blocs natifs hors cache ne reçoivent pas de mapping qui contournerait les transferts ; les probes de boucles et le remplissage cache doivent encore être revus dans le raccordement prévu. Ne cocher ni le groupe BSC ni les unités suivantes avant satisfaction de leurs exigences.

## Chronogrammes BSC vérifiés graphiquement

Les figures du PDF local ont été rendues dans `artifacts/sh7095-physical-bus/manual-bsc/` et examinées, notamment 7.15, 7.18, 7.20, 7.22, 7.24–7.27, 7.31, 7.33–7.35, 7.39–7.42. Les dates entières correspondent aux frontières de fin des états du bus dans l'API d'horloges SH-2 existante.

- SDRAM lecture : Tr=tRCD, puis Tc/latence CAS et Td1 ; les Td suivants durent un cycle chacun. Pour tRCD=1/CAS=1, le premier beat complet est reçu après trois cycles, pas deux. Un accès simple conserve les cycles Td inutilisés de la rafale matérielle.
- Banque active même ligne/CAS=1 : Tnop requis avant Tc pour DQM. Pas de Tnop lorsque CAS>=2. Un changement de ligne exige PRE puis tRP avant ACTV.
- Écriture SDRAM : données en Tc, récupération Trwl puis Tap en auto-précharge. Les autres banques peuvent être utilisées pendant cette récupération ; elle n'est pas ajoutée arbitrairement à toute instruction CPU.
- DRAM : Tr+Tc1+Tc2 minimum trois cycles, Tp de l'accès suivant peut chevaucher Tc2 ; en page mode, les accès de colonne suivants gardent Tc1+Tc2 sans nouveau Tr.
- Pseudo-SRAM : Tr+Tc1+Tc2 minimum trois cycles ; colonne statique en burst sans nouveau Tr. Les valeurs WCR de 3 sont réservées pour DRAM et pseudo-SRAM.
- Auto-refresh SDRAM : Tp, Trr, puis interdiction des commandes mémoire pendant TRAS+2 ; mode-set : Tp puis Tmw. Les initialisations spécifiques au fabricant (attente 100 µs, nombre de refresh de démarrage) restent à la charge du firmware, comme l'indique 7.5.8.

## Contrôles BSC — commandes mémoire

Le mode-register SDRAM est transmis aux CS sélectionnés (CS2, CS3 ou les deux), avec sa valeur issue de l’adresse et non des données CPU. Les cinq contrôles ciblés Debug de rafraîchissement réussissent : acquittement après obtention du bus, CMF indépendant, restauration des phases attente/précharge/commande et maintien du self-refresh après reset manuel. Les cycles DRAM/SDRAM précédemment contrôlés restent acquis. Le groupe BSC reste ouvert, notamment pour la validation Release, les limites de transaction et les mesures.

### Résultats des commandes BSC

- Mode-register : deux cas (16/32 bits), mode dérivé de l’adresse, CS2 et CS3 sélectionnés ensemble, données CPU ignorées.
- Rafraîchissement : demande conservée pendant l’attente du bus ; acquittement à l’acceptation ; CMF indépendant ; restauration en attente, précharge et émission de commande ; self-refresh conservé au reset manuel.
- Régression détectée et corrigée : le contrôleur était libéré au début de la récupération du refresh. Il reste désormais occupé jusqu’à la fin de cette récupération, et une nouvelle demande produite entre-temps reste en attente. L’attendu du contrôle n’a pas été modifié.
- Lecture terminée puis restaurée avant consommation : réponse réutilisée sans second effet mémoire.
- Dernier passage Debug limité aux commandes : **9/9 réussis** (`commands-final-Debug.log`). Passage Release de l’ensemble des contrôles physiques SH7095 : **64/64 réussis** (`physical-final-Release.log`). Ces durées de tests ne constituent pas une mesure de performances.

La suite reste dans le BSC : vérifier les limites de transaction au reset manuel (§4.2.3 et §7.11.1), puis les autres validations et mesures inscrites ci-dessus. Le DMAC n’est pas commencé.

### Diagnostic du chemin logique Debug

Le JIT produit `Read32` en MinOpts, avec une pile de 320 octets. L’appel à `IsPhysicalAddress` et le transfert physique sont bien évités lorsque le bus physique est absent ; le diagnostic n’indique donc pas un double transfert ou un appel physique caché. Essai ciblé prévu : exprimer le retour conditionnel en branches à retours explicites, sans retirer le contrôle du bus ; comparer le coût et le code JIT, conserver uniquement si bénéfique.

L’essai de retours explicites est retiré : 22,806 → 23,564 ns/lecture (médianes Debug, +3,32 %, distributions chevauchantes), pile JIT 320 → 336 octets et code natif 1 287 → 1 340 octets. Aucun gain démontré ; aucune modification de syntaxe conservée pour cet essai.

### Reset et validation du raccordement CPU

Le reset manuel demandé pendant un accès physique est mémorisé jusqu’à la fin de cet accès (§4.2.3 et §7.11.1). Cette demande est sérialisée avec la transaction ; un power-on garde son comportement d’abandon des beats restants. Un reset issu du callback de transfert ne relit pas récursivement les vecteurs dans ce callback. Le cadre d’exécution CPU antérieur est abandonné après la transition.

- **7/7 Debug** : reset manuel/power-on sur 8/16/32 bits et restauration du reset manuel en attente au milieu d’une écriture.
- **2/2 Debug** : abandon du cadre CPU antérieur, interpréteur et vrai natif x64.
- Validation associée SH7095, 32X et raccordements natifs existants : **555/555 Debug, 555/555 Release**, sans compilation globale.
- **2/2 Debug** : self-refresh conservé pendant standby et stabilisation, puis commande de sortie après réveil, interpréteur et natif x64.
- **5/5 Debug** : refus de contextes de commande incohérents sans mutation.
- Ensemble physique après ces ajouts : **80/80 Release**. Puis **6/6 Debug et 6/6 Release** : une instruction MOV.L réelle facture une seule fois les cycles BSC ; bus 8/16/32 bits, interpréteur et natif x64, contenu mémoire identique.

### Mesures intrinsèques BSC

Minimale / médiane / maximale de sept lots de 20 000 lectures 32 bits après chauffe. Horloge hôte mesurée avec Stopwatch ; nombre de cycles émulés contrôlé séparément. Pas de machine complète, de FPS ou d’interface graphique dans ce banc.

| Bus physique | Debug, ns/lecture | Release, ns/lecture | Cycles émulés/lecture |
|---|---:|---:|---:|
| 8 bits | 2128,245 / 2149,790 / 2337,445 | 268,320 / 283,900 / 357,740 | 8 |
| 16 bits | 1341,585 / 1374,750 / 1399,495 | 174,930 / 186,235 / 257,425 | 4 |
| 32 bits | 951,890 / 1032,780 / 1141,310 | 126,585 / 133,145 / 229,290 | 2 |

Le chemin physique n’existait pas avant ce lot : aucune comparaison artificielle avec un accès logique sans simulation des beats. Pour le chemin logique inchangé fonctionnellement, référence historique Debug **20,985 ns**, relevé courant **22,806 ns** (+8,68 %) ; Release **3,695 → 3,268 ns** (−11,56 %). Ces relevés historiques/courants ne sont pas un protocole alterné et ne prouvent pas à eux seuls un gain reproductible. Les journaux et le désassemblage sont conservés dans `artifacts/sh7095-physical-bus/`.

Le groupe BSC reste ouvert pour l’audit des échéances conservées pendant les phases d’arrêt et la clôture de ses exigences ; le DMAC attend toujours son tour.

## Clôture du point 1 — moteur de transactions BSC

Les phases physiques, largeurs, WAIT, banques, précharges, récupérations, commandes SDRAM, auto/self-refresh, partage du bus et états intermédiaires sont raccordés et validés sur le bus de contrôle explicite. Les accès logiques existants restent disponibles ; aucun paramètre électrique propre à une machine n’a été inventé. Les fonctions de registres/compteur/requête préexistantes sont conservées lorsque leur rôle est déjà correct : les nouveaux fichiers Command/Refresh.Physical et le scheduler assurent leur raccordement, sans modification artificielle de ces fonctions.

Derniers compléments :
- L’horloge BSC est arrêtée en Standby/stabilisation : la phase de fin de burst et la récupération des banques gardent leurs cycles restants, y compris après restauration. Les signaux de propriété du bus externe sont réévalués au réveil. **3/3 Debug**, puis ces trois cas et le contrôle préexistant RTCNT du reset manuel **4/4 Release**.
- Reset WDT : signal interne démarré à l’overflow pour **512 cycles**, WDTOVF pour **128 cycles** ; seul le terme de l’accès engagé retarde la reprise CPU. Les accès longs terminent sans relancer ces délais. Les états avant et après expiration du signal, pendant un WAIT de 600 cycles, sont restaurables sans rejouer les effets mémoire ni les notifications déjà passées.
- Une demande de refresh non encore acceptée reste en attente pendant le reset WDT manuel. Aucune nouvelle commande refresh n’y démarre ; le cycle déjà engagé peut finir.
- Validation associée SH7095, 32X et raccordements natifs après ces changements : **575/575 Debug et 575/575 Release**.
- Partage intégral/partiel, maître/esclave et sélection de la zone partagée : **5/5 Debug et 5/5 Release**, sans changement de production supplémentaire.

Les coûts intrinsèques et le surcoût Debug observé sur le chemin logique sont conservés dans le tableau précédent. L’essai syntaxique sans bénéfice est retiré ; aucun gain de performances n’est attribué à ce nettoyage. Le nouveau moteur ajoute une simulation physique qui n’existait pas et ne remplace pas ses corrections par une durée arbitraire.

Les consommateurs explicitement prévus ensuite restent à traiter dans leur ordre : **DMAC (point 2)**, remplissage du cache (point 3), puis les autres unités. La clôture du moteur BSC n’annonce pas le raccordement anticipé de ces consommateurs ni la fin de l’audit SH7095. Les sources du banc restent nécessaires aux mesures des points suivants ; leur suppression demeure inscrite à la fin du lot, avec conservation des résultats.

## Début du point 2 — DMAC

Le code actuel consomme systématiquement deux cycles dans RunDma et réalise toutes les lectures/écritures d’un bloc de 16 octets dans le même appel TransferDma. Il ne dispose pas de phase DMA restaurable. La référence suivante mesure cet existant avant tout remplacement ; elle ne prétend pas simuler un transfert physique BSC ni justifier ses deux cycles.

### Référence avant modification du DMAC

Bus logique existant, mots de 32 bits, mode auto-request, adresses fixes. Un lot de chauffe puis sept lots de **65 536 mots** ; configuration et lecture des registres hors mesure. Tous les lots vérifient **65 536 lectures DMA**, **65 536 écritures**, TCR=0 et TE=1. Somme des données : `56780000` ; compteur actuel : deux cycles émulés par mot.

| Configuration | Minimum | Médiane | Maximum |
|---|---:|---:|---:|
| Debug | 325,009 ns/mot | **336,032 ns/mot** | 344,359 ns/mot |
| Release | 46,452 ns/mot | **52,184 ns/mot** | 67,697 ns/mot |

Journaux : `artifacts/sh7095-physical-bus/dma-before-Debug.log` et `dma-before-Release.log`. Ces valeurs précèdent la modification du moteur DMA ; elles ne valident pas son modèle temporel. Aucune modification du moteur DMAC n’a encore été effectuée dans cette étape de référence.

### Registres DMA et préparation du contexte transactionnel

Selon 9.2.3/9.2.4, les accès 32 bits documentés limitent TCR à 24 bits et CHCR à 16 bits. Le logiciel ne peut pas fabriquer TE=1. TE ne s’efface qu’après lecture du flag à 1 puis écriture de 0 ; l’acquittement est distinct pour chaque canal, conservé dans le contexte et effacé au reset/standby. Les accès de taille interdite par 9.5 conservent leur ancienne route indéfinie : aucune réaction matérielle ou valeur de retour n’est inventée pour eux.

Le contexte devient **0x70950008, 6 500 octets**, avec un bloc DMA de 64 octets après les 6 436 octets précédents. Ce bloc contient le schéma transactionnel proposé, les quatre données sans allocation et le masque d’acquittement TE. À cette étape, le moteur existant reste atomique ; seules les phases Idle sont acceptées au chargement, en attendant le raccordement des phases réelles. La création du schéma et sa sérialisation ne sont pas présentées comme l’achèvement du moteur DMA.

- **22/22 Debug** sur les nouvelles protections de registres et les contrôles de version/contexte ciblés.
- La validation associée a révélé un ancien montage de test qui tentait d’établir TE par une écriture logicielle. La fixture établit désormais ce résultat matériel comme elle le faisait déjà pour AE/NMIF ; les résultats attendus et les assertions restent inchangés.
- Validation associée SH7095, 32X et raccordements natifs après cette correction de fixture : **586/586 Debug, 586/586 Release**.

Mesures après protection des registres, protocole DMA et compteurs identiques à la référence :

| Configuration | Avant, médiane | Après registres, médiane | Écart | Après min/max |
|---|---:|---:|---:|---:|
| Debug | 336,032 ns/mot | 342,763 ns/mot | +2,00 % | 321,997 / 376,540 |
| Release | 52,184 ns/mot | 42,888 ns/mot | −17,81 % | 41,682 / 61,401 |

Le moteur de transfert chronométré n’a pas encore changé : ces différences chevauchent les dispersions et ne sont pas attribuées à une optimisation. Lecture logique 32 bits au même relevé : Debug **22,098 ns**, Release **3,957 ns**. Tous les lots DMA gardent les mêmes compteurs, TCR/TE et somme `56780000`.

La suite reste le raccordement effectif des phases DMA au BSC, les requêtes/adresses/arbitrages et leurs validations. Le cache et les unités suivantes ne sont pas commencés.

### Raccordement des phases DMA au bus physique — étape intermédiaire

La sélection du canal et la capture SAR/DAR/TCR/CHCR sont désormais communes dans `Sh7095.DMAC.Arbitration.cs`. Le moteur physique utilise le modèle persistant : lecture source, données conservées, écriture destination, mises à jour des compteurs et fin de l’unité. Les lectures physiques n’appellent pas les lectures CPU ; les cycles et récupérations viennent du BSC. Le RDR et le TDR SCI possèdent leurs phases internes distinctes.

- **8/8 contrôles Debug** initiaux : bus 8/16/32 bits, lecture et écriture séparées, TCR 16 octets initialisé à 1/2/3/4/5, quatre lectures par bloc, nombre exact d’écritures, adresses finales et contenu mémoire.
- Pour un mot 32 bits en mémoire ordinaire sans WAIT : **17 cycles** sur bus 8 bits, **9 cycles** sur bus 16 bits, **5 cycles** sur bus 32 bits (deux sens de transfert et retournement lecture→écriture inclus). Ce sont des cycles matériels simulés, pas des nanosecondes CPU.
- **7/7 contrôles Debug** supplémentaires : restauration pendant lecture/écriture, entre deux blocs et dans les phases internes RDR/TDR. Les traces futures (adresse, données et instant de chaque effet), la mémoire et le contexte final sont strictement identiques.
- Validation associée SH7095, 32X et raccordements natifs après ce raccordement : **601/601 Debug et 601/601 Release**.

Le point 2 reste ouvert. Le chemin logique historique est encore atomique pendant cette transition ; il doit être remplacé/raccordé au même moteur avant clôture. Restent notamment les conditions précises d’arrêt, les requêtes DREQ/DACK, le mode simple adresse, les arbitrages complets et leurs validations/mesures finales. Le mode simple adresse physique non encore raccordé est explicitement refusé par l’état de travail, sans inventer un transfert dual ou une erreur matérielle ; ce refus ne satisfait pas l’exigence finale et doit disparaître avec son raccordement.

### Frontières d’arrêt vérifiées avant modification

Les figures 9.2 (page imprimée 236) et 9.49 (page 273) sont conservées dans `artifacts/sh7095-physical-bus/manual-dmac/`. La boucle interne de la figure 9.2 traite les mots d’une unité de 16 octets avant le contrôle d’abandon ordinaire ; 9.3.8 spécifie la fin de l’écriture suivant une lecture pour NMI/AE. DME constitue une annulation forcée à la fin du cycle de bus courant ; DE arrête le canal sans produire artificiellement TE. Les écritures partielles restent des effets mémoire visibles, mais ne sont pas comptées comme un mot livré.

### Arrêts du DMA physique

Selon les figures 9.2/9.49 et 9.3.8 :
- DME/DE interrompent le cycle en cours à son terme, sans lancer les beats suivants. Une écriture partielle reste visible en mémoire, mais ne décrémente pas TCR comme un mot complet livré.
- Avant obtention du bus, l’annulation ne produit aucun beat ni nouvel historique d’accès. L’historique est comparé après la libération réelle du bus, qui l’invalide déjà ; la fixture initiale le comparait à tort avant cette libération. Aucune assertion sur les effets n’a été supprimée.
- Pendant le retournement lecture→écriture, un arrêt forcé empêche l’écriture encore non commencée.
- Un NMI ne supprime pas l’écriture suivant la lecture acceptée. Deux premiers contrôles ont révélé un filtre appliqué trop largement au nouveau cycle d’écriture ; ce filtre a été corrigé, avec les mêmes attendus. La figure 9.2 conserve la boucle interne de l’unité 16 octets avant le contrôle d’abandon ordinaire.
- Après NMI, SAR/DAR/TCR reflètent l’unité terminée ; la reprise exige la lecture de NMIF avant son effacement. Aucun TE artificiel n’est ajouté lors d’un abandon de canal ; une dernière écriture complète sous arrêt DME conserve la fin normale indiquée par le manuel.
- Lorsqu’une lecture SDRAM est déjà commandée, ses cycles vides restants ne provoquent aucune lecture DMA ni écriture supplémentaire. L’abandon est mémorisé dans l’état BSC et restaurable pendant cette fin de burst.

**20 nouveaux cas ciblés**, intégrés aux fichiers existants. Validation associée après correction : **621/621 Debug et 621/621 Release** (`dma-stop-validation-*.log`). Le modèle temporel des unités non interrompues reste celui validé auparavant ; aucune valeur FPS ou nouveau benchmark intermédiaire n’est présentée pour ces corrections de fidélité.

Étape suivante du point 2 : retirer le moteur logique atomique et faire passer les deux contrats de bus par le même driver de phases, avant les derniers raccordements DREQ/DACK et simple adresse.

### Unification effective du driver DMA

Le moteur atomique `TransferDma()` et son budget fixe `_dmaBudget` ont disparu. `Sh7095.DMAC.Timing.cs` pilote les mêmes phases pour le BSC, l’adaptateur logique et le SCI ; `Transfer.Logical.cs` fournit seulement les opérations `ReadDma*`/Write et les attentes. Le BSC garde la responsabilité des largeurs et des timings physiques. Sur le contrat logique préexistant, chaque accès possède sa propre échéance d’un cycle logique plus les attentes fournies par `ISh2Bus` ; aucune largeur CS0 ou durée électrique ne lui est attribuée artificiellement.

Le contexte devient **0x70950009, toujours 6 500 octets**. Le type d’accès est sérialisé ; l’ancien emplacement du budget est réservé à zéro. Les formats précédents sont refusés. Les captures pendant les callbacks de périphérique non terminés sont rejetées avant d’écrire le tampon ; les captures entre accès restent restaurables.

Validation :
- Deux traces vérifient explicitement les lectures et écritures à des instants distincts, y compris les quatre lectures d’un bloc 16 octets.
- Cinq restaurations logiques comparent les traces futures, adresses et contextes entre lecture/écriture et blocs.
- Attentes logiques : lectures aux cycles 3/10, écritures aux cycles 7/14, avec restauration d’une échéance en cours.
- TCR=0 : état initial de **16 777 216 mots**, puis **0xFFFFFF** après le premier mot complet, sur les deux contrats et en modes scalaire/16 octets.
- Les 17 contrôles anciens qui s’arrêtaient avant les accès 16 octets séparés ont reçu la durée correspondant aux opérations réellement vérifiées ; leurs assertions d’effets et de données sont conservées. Le contrôle DME est aligné sur 9.3.8, déjà validé sur le contrat physique : pas d’écriture après l’abandon au terme de la lecture, TCR inchangé.
- Reset demandé par le callback TxD pendant un DMA vers TDR : les vecteurs sont récupérés après sortie du cadre DMA, sans reprise de l’ancien transfert.
- Validation associée finale de cette étape : **637/637 Debug et 637/637 Release** (`dma-unified-reset-*.log`).

### Coût du driver unifié — régression visible

Même protocole logique scalaire qu’avant : 65 536 lectures et écritures, deux cycles logiques par mot, TCR=0, TE=1 et somme `56780000` identiques. Sept lots après chauffe :

| Configuration | Avant portage, médiane | Driver unifié, médiane | Écart | Nouveau min/max |
|---|---:|---:|---:|---:|
| Debug | 336,032 ns/mot | 830,072 ns/mot | +147,02 % | 801,183 / 872,450 |
| Release | 52,184 ns/mot | 103,613 ns/mot | +98,55 % | 99,123 / 120,753 |

Ce surcoût ne constitue pas un gain et reste à traiter. Le chemin ajoute deux événements distincts par mot au lieu d’un, consulte les attentes et conserve les données intermédiaires. Le code comporte aussi une replanification dans les démarrages de phases, puis une autre en fin de synchronisation ; son coût doit être examiné après les derniers raccordements fonctionnels, sans supprimer les instants observables ou les états restaurables pour revenir artificiellement au modèle atomique.

Les modes DREQ/DACK/simple adresse et l’arbitrage complet restent ouverts au point 2. Aucune clôture du DMAC, du cache ou de l’audit complet n’est annoncée.


## DMAC — priorité fixe en cycle-steal

Les §9.3.3 et 9.3.4 du manuel imposent une alternance entre les deux canaux cycle-steal, après la première unité du canal 0 en priorité fixe. Le sélecteur précédent choisissait toujours le canal 0. La priorité après une unité cycle-steal utilise désormais le prochain canal ; après une unité burst, la priorité fixe reste au canal 0. Le choix round-robin initial du canal 1 reste inchangé, conformément à la décision déjà documentée.

La phase est sauvegardée dans l’octet 48 de l’état DMAC, avec validation 0/1 et effacement au reset/standby. Signature de contexte de travail `0x7095000A`, taille toujours 6 500 octets ; les formats intermédiaires précédents sont refusés.

Validation ciblée : **511/511 contrôles SH7095 en Debug et 511/511 en Release**. Cinq nouveaux cas vérifient les deux cycle-steal, les deux combinaisons mixtes, les deux bursts fixes et les bursts round-robin, avec reprise après sauvegarde et rejet d’une phase invalide. Le contrôle préexistant de priorité/restauration attend désormais le canal 1 après la première unité du canal 0 en mode fixe cycle-steal, conformément au §9.3.3 ; les assertions de données ne sont pas affaiblies.

Coût intrinsèque du même banc DMA logique, un canal, 65 536 mots, sept lots après chauffe, tiered compilation désactivée :

| Build | Avant min/médiane/max (ns/mot) | Après min/médiane/max (ns/mot) | Écart des médianes |
|---|---:|---:|---:|
| Debug | 801,183 / 830,072 / 872,450 | 858,525 / 871,294 / 986,494 | +4,97 % |
| Release | 99,123 / 103,613 / 120,753 | 101,994 / 122,997 / 155,093 | +18,71 % |

Chaque passage : deux clocks simulées par mot, 65 536 lectures et écritures, somme `56780000`, TCR nul et TE positionné. Mesures successives non alternées : aucun gain annoncé, ni attribution certaine de cette variation à la correction de priorité. La hausse et la régression plus importante introduite par le moteur par phases restent visibles et à traiter avant clôture du DMAC. Journaux `artifacts/sh7095-physical-bus/dma-priority-{Debug,Release}.log` et `dma-priority-cost-{Debug,Release}.log` conservés.

### DREQ/DACK — constat documentaire avant implémentation

Le §9.3.7 précise que DREQ est échantillonné au front montant CKIO, avec un premier cycle DMAC au plus tôt trois clocks après détection. Les fenêtres suivantes dépendent de DS, TB, AM, de la taille et des waits. Les figures 9.35–9.48 ne justifient pas un simple latch de fronts sans fenêtre. Certains intervalles sont expressément indéterminés dans le manuel : ils ne seront pas présentés comme une valeur matérielle certaine.

Le §9.3.6 place normalement DACK au début de l’adresse et sa désactivation une demi-clock avant la fin ; les opérandes découpés ont plusieurs impulsions. Le raccordement n’est pas encore réalisé. L’API logique `SetDreq(channel, asserted)` existante ne doit pas être réinterprétée silencieusement comme un niveau électrique brut. Les demandes physiques, DACK et le mode simple adresse restent ouverts dans le point 2 ; aucune clôture du DMAC ni anticipation du cache.


## DMAC — raccordement simple adresse

Les types de cycles physiques `DmaSingleRead` et `DmaSingleWrite` décrivent le couplage direct entre la mémoire adressée et le périphérique DACK. Le même callback de beat physique traite les deux extrémités, avec le canal et la polarité AL : aucun accès logiciel supplémentaire n’est réalisé à SAR/DAR lorsqu’il désigne l’extrémité ignorée. La source ou destination ignorée reste inchangée, y compris si elle est non alignée. Le BSC conserve largeur, byte-enable, attentes et retournement du bus ; le DMAC compte une unité après son transfert complet.

L’hôte physique possède les deux extrémités du bus et leur état. Un hôte logique sans raccordement DACK ne simule pas ce mode avec deux accès indépendants : l’erreur de raccordement reste explicite avant d’engager une transaction. Les configurations interdites (16 octets, auto-request/SCI, SDRAM) ne reçoivent pas de comportement matériel inventé.

Validation : **533/533 SH7095 Debug et 533/533 Release**. Les 18 combinaisons taille 1/2/4, bus 8/16/32 et deux sens vérifient les données, le seul adressage mémoire, les byte-enable, le canal, la polarité, TCR/TE et les deux clocks ordinaires par beat sans waits. Quatre reprises vérifient l’état avant/après un premier beat, les effets futurs, les données externes restaurées par leur propriétaire et le contexte binaire final. Les premières exécutions du nouveau contrôle comptaient les lectures des vecteurs de construction et supposaient zéro wait sans programmer WCR : la fixture a été corrigée (trace démarrée avant DMA et WCR explicitement sans waits), sans modifier les attentes matérielles ni le code de production pour masquer cet échec.

Contexte de travail `0x7095000B`, toujours 6 500 octets, validation des nouveaux types et phases simples. Journaux `dma-single-final-Debug.log` et `dma-single-final-Release.log` conservés. Les deux clocks sont un délai matériel simulé, pas une mesure de coût CPU ; le bilan intrinsèque du DMAC reste prévu à la fin de son groupe. L’intervalle électrique DACK et les fenêtres de détection DREQ restent à implémenter ; les métadonnées du callback de fin ne prétendent pas les remplacer.


### DACK SDRAM — lecture directe des figures 9.18–9.23

Figures conservées dans `artifacts/sh7095-physical-bus/manual-dmac/dack-sdram-263.png` à `265.png` (pages imprimées 252–254). Les chronogrammes confirment :

- Ordinary découpé : une impulsion par adresse physique, pas une impulsion unique pour tout le longword.
- SDRAM burst : la première impulsion englobe les phases row/read/attente jusqu’à Read1 ; chaque beat suivant possède sa propre impulsion, invalidée une demi-clock avant la prochaine adresse.
- SDRAM bank-active, même row : la première impulsion commence au read command. Changement de row : elle englobe aussi le precharge et la nouvelle row.
- SDRAM lecture scalaire, AM=0 : après l’impulsion de lecture utile, une autre commence pendant les lectures invalides du burst et se prolonge sur le cycle d’écriture suivant (figure 9.20). Il serait incorrect de la terminer simplement quand le BSC quitte sa phase Discarding.
- SDRAM écriture, AM=1 : l’impulsion couvre row et column lorsque la row doit être fournie.

Ces sorties nécessitent une représentation explicite des demi-clocks et de la continuité entre les cycles DMA. Les simples métadonnées du callback de transfert complet ne suffisent pas. Aucun timing de pin n’est déclaré terminé à ce stade.


## DMAC — fronts électriques DACK

`DackChanged` publie désormais le canal, le niveau électrique, la clock CKIO et son front montant/descendant. `ReadDackPin()` expose le niveau courant. Les échéances sont traitées dans l’ordre physique : une désactivation à N + 0,5 précède le transfert achevé à N + 1. Les compteurs CPU/périphériques gardent leurs clocks entières ; les callbacks de signal identifient explicitement la demi-clock. Une capture de contexte depuis un callback ou au milieu de cette demi-clock est refusée avant toute écriture du buffer de destination.

Raccordements vérifiés : une impulsion par beat ordinary/nibble, prolongation par les WAIT autorisés, polarités AL, sélection lecture/écriture AM, activation row DRAM/pseudo-SRAM, row/precharge SDRAM et impulsions des beats suivants. La lecture SDRAM scalaire AM=0 conserve le second niveau actif pendant les données invalides puis jusqu’à la fin de la première adresse d’écriture suivante, selon la figure 9.20. Le mode simple adresse réutilise les mêmes broches.

L’état DACK et son échéance sont sérialisés ; le chargement rétablit le niveau sans rejouer le front déjà effectué. Les incohérences de canal, polarité, type de mémoire, phase et échéance sont rejetées. Signature de travail `0x7095000C`, taille 6 500 octets. Les resets des callbacks abandonnent l’ancien transfert et différèrent les vecteurs jusqu’à la sortie des cadres actifs ; le garde d’exécution DMA appartient à son bloc finally et n’est plus effacé prématurément par Reset/LoadContext.

Validation ciblée : **684/684 Debug et 684/684 Release**, sélection SH7095, puces Mega32X, cache natif SH-2 et idle natif. Aucun FPS machine mesuré à cette étape. Les contrôles ajoutés portent sur les niveaux et les dates exactes, la restitution après sauvegarde, les waits, les captures partielles refusées et les resets depuis les fronts. Les premières assertions temporelles des nouvelles fixtures omettaient le temps des vecteurs de construction ou la fin du burst de préchauffe ; elles utilisent désormais un départ relatif et une préchauffe explicitement terminée, sans modifier les timings de production pour satisfaire un test. Journaux `dma-dack-final-{Debug,Release}.log`.

### Coût du raccordement simple adresse + DACK

Référence réellement chargée identifiée par réflexion : assembly de contexte `7095000A` encore présente dans les bin du banc ; après : `7095000C`. La comparaison inclut donc le raccordement simple adresse et les fronts DACK. Les empreintes SHA256 des deux assemblies sont consignées dans `dma-dack-reference-assemblies.log`. Le même nouveau banc s’exécute contre les deux versions sans recompiler Chips entre passages.

A/B/B/A, sept lots mesurés après chauffe par passage, 65 536 mots, tiered compilation désactivée. Tableau des 14 lots par version : min / médiane / max, en ns/mot.

| Build et bus | Avant | Après | Écart des médianes |
|---|---:|---:|---:|
| Debug logique | 823,943 / 870,072 / 976,427 | 845,305 / 864,991 / 952,472 | -0.58 % |
| Debug physique | 1887,355 / 1926,119 / 1977,623 | 2118,851 / 2148,130 / 2205,066 | +11.53 % |
| Release logique | 101,060 / 111,789 / 142,267 | 105,734 / 115,278 / 129,388 | +3.12 % |
| Release physique | 197,141 / 212,794 / 225,729 | 255,048 / 264,669 / 284,038 | +24.38 % |

Chaque passage confirme 65 536 lectures, autant d’écritures, somme `56780000`, TCR nul, TE positionné et deux clocks simulées par mot sur le contrat logique ou cinq sur le bus physique 32 bits sans waits. Les logs complets `dma-dack-cost-{Debug,Release}.log` conservent tous les lots. Le surcoût physique accompagne de nouvelles transitions observables ; aucun gain d’optimisation n’est annoncé. La dispersion du Release logique reste visible. La réduction des appels/sélections redondants du moteur par phases reste à traiter dans le DMAC, en conservant ses nouvelles échéances et sorties matérielles.

Les fenêtres de détection DREQ sont l’action suivante ; elles ne sont pas déclarées réalisées par le raccordement DACK.


## Recentrage demandé — émulation fonctionnelle et performante

La poursuite vise les comportements logiciels et les timings observables, sans reproduction systématique du silicium. Aucun nouvel étage électrique DREQ n’est ajouté. Pour les fenêtres indéterminées du §9.3.7, l’utilisateur autorise explicitement le maintien provisoire de l’existant avec réserve documentaire. Les échéances, interruptions, DMA, registres et restaurations nécessaires restent conservés ; l’exécution peut être groupée lorsque rien ne l’observe. Priorité immédiate : éliminer le surcoût architectural du moteur DMA avant de poursuivre les autres unités dans leur ordre.


## DMA — exécution groupée entre événements observables

Le bus logique utilise désormais le driver partagé en boucle jusqu’au prochain événement FRT/WDT/SCI/BSC ou à une limite annoncée par l’hôte. Les mêmes lectures, écritures, attentes, données intermédiaires et arrêts restent exécutés à leurs dates. Le moteur évite la synchronisation complète et la recherche de toutes les échéances après chaque accès : les compteurs périphériques sont matérialisés à la frontière du lot ou lors d’un accès public qui les observe. Les IRQ de fin DMA restent publiées dès leur changement, avant le callback suivant. Aucun second algorithme de transfert n’a été ajouté et aucun état matériel n’a été supprimé.

Les demi-clocks DACK ne réveillent plus le scheduler en l’absence d’abonné à `DackChanged`. Leur niveau reste correct aux clocks entières ; les hôtes qui observent les fronts conservent leurs événements précis. Le nouveau contrôle compare directement données, niveaux et contextes binaires avec et sans abonné : identiques à chaque frontière contrôlée. Les contrôles de collision timer/DMA conservent l’ordre timer puis écriture déjà engagée au même tick. L’assertion initiale attendait quatre lectures ; le même contrôle exécuté contre l’assembly d’avant regroupement produit déjà cinq lectures (log `dma-batch-collision-before.log`) : la synchronisation de l’écriture de DMAOR engage la lecture suivante avant l’arrêt. L’attente couvre donc les cinq lectures engagées, les quatre écritures et TCR=12 ; les contrôles d’écriture, de compteur et d’ordre restent actifs.

Validation finale de cette étape : **686/686 Debug et 686/686 Release**, sélection ciblée SH7095, puces Mega32X, cache natif et idle natif. Aucun benchmark machine ni chantier SH-2 générique lancé.

Mesures A/B/B/A, sept lots par passage après chauffe, 65 536 mots, tiered compilation désactivée. Min / médiane / max sur les 14 lots par version, en ns/mot :

| Configuration | Avant | Après | Écart des médianes |
|---|---:|---:|---:|
| Debug, logique | 837,218 / 907,687 / 1070,345 | 434,555 / 447,994 / 536,606 | -50.64 % |
| Release, logique | 105,426 / 119,840 / 171,011 | 50,816 / 54,707 / 71,959 | -54.35 % |
| Debug, physique sans observateur DACK | 2153,955 / 2219,347 / 2296,365 | 2106,383 / 2202,880 / 2329,547 | -0.74 % |
| Release, physique sans observateur DACK | 255,011 / 286,325 / 337,041 | 259,125 / 271,474 / 338,615 | -5.19 % |

Chaque passage confirme les mêmes lectures, écritures, somme `56780000`, TCR, TE et clocks simulées (deux par mot logique, cinq physiques). Le gain logique du regroupement est net dans les deux builds ; le Release revient près des 52 ns/mot historiques, malgré les validations fonctionnelles ajoutées. Le Debug reste au-dessus des 336 ns historiques ; cette ancienne version ne possédait pas toutes les frontières de lecture/écriture et restaurations actuelles. Aucun gain physique important n’est revendiqué compte tenu de la dispersion ; la suppression des réveils non observés répond aussi au recentrage demandé.

Journaux conservés : `dma-batch-final-*`, `dma-fast-final-*`, `dma-batch-cost-*`, `dma-fast-physical-*` et empreintes `dma-fast-assemblies.log`. Les deux assemblages temporaires de comparaison sont supprimés après mesure. La nouvelle frontière d’échéance est dérivée, sans changement du format de contexte `7095000C`.


## Fin du groupe DMAC — requêtes fonctionnelles et registres internes

L’interface existante `SetDreq(channel, asserted)` conserve son entrée logique déjà qualifiée. En sélection DS par front, une nouvelle assertion est mémorisée : une unité en cycle-steal, ou le burst complet jusqu’à sa fin. Les requêtes en attente survivent au contexte et sont effacées lors d’un arrêt DE/DME ou reset. Aucune entrée électrique brute ni pipeline de demi-clocks supplémentaire n’est introduit. DL relève de la qualification de l’entrée ; l’API reçoit déjà un état « asserted ». La détection par niveau conserve le comportement antérieur dans les fenêtres indéterminées du §9.3.7, réserve explicitement autorisée par l’utilisateur.

Les transferts vers/depuis les autres registres internes autorisés passent par les accès existants du SH7095, avec leurs effets et protections, plutôt que par une adresse masquée envoyée au bus externe. Le traitement spécifique RDR/TDR SCI est conservé. Les registres DMAC/BSC/UBC restent exclus selon la table 9.7. Les accès internes réutilisent l’absence de wait du contrat actuel ; aucune temporisation physique nouvelle n’est inventée. Les lectures externes restent `ReadDma*`, jamais `Read*` du bus CPU.

Le contrôle d’une demande du canal 1 émise depuis le callback du canal 0 a révélé un défaut du regroupement précédent : une synchronisation imbriquée pouvait laisser seulement l’échéance non-DMA en file. La frontière DMA est maintenant rétablie avant la synchronisation finale, même si celle-ci peut retourner immédiatement au même tick. Le contrôle vérifie les dates des deux transferts et leur restauration ; les attentes n’ont pas été diminuées pour masquer ce défaut. Les nouveaux contrôles de compteur CPU excluent les deux lectures de vecteurs de construction, sans exclure aucun accès DMA.

**691/691 contrôles ciblés Debug et 691/691 Release** : requête cycle-steal par assertion, burst indépendant du niveau ultérieur, attente d’un second canal et restauration, lecture/écriture FRT 16 bits sans détour par le bus CPU externe, plus contrôles acquis des modes, TCR 0–5, arbitrage, attentes, arrêts, IRQ, états partiels, SCI et bus physique. Format de contexte `7095000D`, taille 6 500 octets ; les deux masques logiques de requêtes occupent des octets déjà réservés.

Coût du chemin DMA logique courant, avant ces raccordements → après, même A/B/B/A, 14 lots par version : min / médiane / max en ns/mot.

| Build | Avant | Après | Écart des médianes |
|---|---:|---:|---:|
| Debug | 405,150 / 434,338 / 461,658 | 425,313 / 471,068 / 519,524 | +8.46 % |
| Release | 51,140 / 59,903 / 74,243 | 50,897 / 52,305 / 82,716 | -12.68 % |

Chaque passage garde 65 536 lectures et écritures, somme `56780000`, TCR nul, TE et deux clocks simulées par mot. Le Debug présente une hausse et une dispersion entre les deux passages après (médianes 479,727 et 442,552) ; aucun gain n’est revendiqué pour cet ajout fonctionnel. Le Release reste proche de 52 ns/mot. Aucun nouveau cycle de micro-optimisations n’est engagé : le gain architectural précédent est conservé et les raccordements fonctionnels sont validés. Journaux `dma-requests-internal-*` et `dma-requests-cost-*` conservés ; copies de comparaison supprimées.

Le groupe DMAC est clôturé selon le périmètre fonctionnel et performant recentré par l’utilisateur, avec la réserve documentée sur les fenêtres matérielles indéterminées. Étape suivante : cache, sans repartir sur une simulation électrique.


## Cache — références avant raccordement

Le §8.3 impose un remplissage commençant au longword suivant celui demandé, puis +4 avec rebouclage dans la ligne, afin que le longword demandé arrive en dernier. Le §7.5.3 confirme cet ordre pour le burst SDRAM ; le DMA 16 octets conserve au contraire son ordre linéaire. Le §8.4.5 précise que ID/OD inhibent le remplacement lors d’un miss, mais ne suppriment pas les hits déjà présents. Ces règles concernent le comportement logiciel et les délais du remplissage ; aucun simulateur électrique supplémentaire n’est prévu.

Référence intrinsèque logique, ns/Read32 min/médiane/max, sept lots après chauffe :
- Debug hit : 47,900 / 49,971 / 54,478 ; miss : 109,860 / 110,600 / 135,260.
- Release hit : 6,213 / 7,776 / 11,206 ; miss : 18,935 / 19,185 / 24,860.

Les contrôles confirment les données et quatre Fetch32 par miss, aucune lecture externe par hit. Le chemin actuel ne fait avancer aucune clock au remplissage logique ; ces temps CPU ne valident donc pas encore ses timings matériels. Le remplissage physique appelle actuellement Fetch32 sur le bus logique au lieu du BSC : il ne constitue pas un avant fonctionnel exploitable. Journaux `cache-before-{Debug,Release}.log` conservés.


## Cache — clôture fonctionnelle

Le remplissage passe désormais par un opérande BSC de 16 octets sur un bus physique, avec le longword demandé en dernier et rebouclage dans la ligne. Le bus logique paie les quatre lectures et leurs waits ; les accès déclarés non temporels sont groupés lorsqu’aucun événement intermédiaire ne l’interdit. Les hits restent sans transfert externe. Les quatre coûts ne sont pas facturés une seconde fois par le CPU. La compilation continue d’utiliser exclusivement les vues mappées sans remplissage spéculatif.

ID/OD empêchent désormais seulement le remplacement, conformément au §8.4.5 : un hit résident reste servi par le cache. Les anciennes attentes qui considéraient ces bits comme un contournement total ont été remplacées par les valeurs du manuel, avec vérification supplémentaire de miss non installés. Le routage natif des lectures mappées respecte également OD. Les sous-accès CS2 little-endian conservent la conversion déjà fournie par le BSC, les écritures traversantes et les invalidations ; le BSC de conversion n’a pas été réécrit.

**730/730 contrôles ciblés Debug et 730/730 Release** : largeurs et ordres, hit/miss, délais et événement pendant le remplissage, regroupement RAM, restauration partielle sans relecture, ID/OD, x64/interpréteur aux mêmes clocks et registres, code automodifiant, CS2 16/32 bits et accès byte/word/long. Pas de campagne machine supplémentaire.

Mesures déjà lancées, médianes A/B/B/A en ns/Read32 (14 lots par version) :

| Configuration | Avant | Après | Écart |
|---|---:|---:|---:|
| Debug, hit | 53.224 | 51.057 | -4.07 % |
| Debug, miss RAM groupé | 105.368 | 303.553 | +188.09 % |
| Debug, miss temporel | 119.243 | 550.528 | +361.69 % |
| Release, hit | 9.424 | 6.175 | -34.47 % |
| Release, miss RAM groupé | 23.808 | 58.655 | +146.37 % |
| Release, miss temporel | 21.170 | 76.365 | +260.72 % |

Les miss avant ne faisaient avancer aucune clock ; après, quatre clocks logiques sans waits (ou la durée du burst BSC physique) sont effectivement propagées. Leur hausse CPU accompagne cette correction fonctionnelle ; aucune neutralité de performances ni optimisation du miss n’est revendiquée. Les données et comptes d’accès sont vérifiés dans le banc. Les hits ne subissent pas de régression démontrée dans ces relevés dispersés. Conformément à la demande récente, aucune optimisation supplémentaire ni nouvelle mesure n’est entreprise ; ce coût est conservé comme point à reprendre ultérieurement. Détails et min/max dans `cache-final-cost-{Debug,Release}.log`, validations dans `cache-final-{Debug,Release}.log`. Les copies d’assemblies de comparaison sont supprimées, les journaux conservés.


## Enchaînement final demandé

Les mesures intermédiaires s’arrêtent ici. Le code des unités restantes est posé dans l’ordre INTC → UBC → DIVU/SCI → standby ; leurs contrôles sont regroupés à la fin. Les détails matériels indéterminés conservent leur comportement existant avec réserve, sans retarder la complétion fonctionnelle ni lancer d’optimisations supplémentaires.

### Actions concrètes restantes — mise en place avant validation groupée
- [x] UBC
  - [x] Créer SH2/Contracts/ISh2InstructionObserver.cs et SH2/Sh2.Instruction.Observation.cs ; modifier Sh2.cs, Sh2.NativeBlocks.cs et Sh2.LiveNativeBlocks.cs pour observer les instructions exécutées en interpréteur et x64, sans instrumenter les blocs inactifs.
  - [x] Créer Services/UBC/Sh7095.UBC.Sequence.cs et .Exception.cs ; modifier .Register.cs, .Address.cs (bits hauts non masqués du comparateur externe), Constants/Sh7095.UBC.Constants.cs, Memory.Write.cs, Bus.Cpu.Memory.cs, INTC.cs, DMAC.Timing.cs et les fichiers Context/Reset pour les conditions, droits, interruptions et état sauvegardé.
- [x] DIVU/SCI
  - [x] Modifier le présent document pour consigner les fonctionnalités existantes et les seules réserves restant indéterminées, sans inventer de résultats intermédiaires DIVU.
- [x] Standby
  - [x] Modifier Enums/Sh7095.Power.State.cs et Services/Standby/Sh7095.Standby.cs, .Wakeup.cs et .State.cs pour distinguer la stabilisation et préserver le gel des unités.
- [x] Validation groupée
  - [x] Modifier les tests SH7095 existants et ce document pour les contrôles ciblés des unités restantes et le format final du contexte, puis consigner les résultats Debug/Release.

### Mise en place des unités restantes
- INTC : broches IRL et résolution du vecteur externe à l’acceptation effective ; anciens raccordements conservés.
- UBC : conditions CPU/DMA/externe, séquence A→B, flags BRCR, interruption 15/vecteur 12, observation avant/après des instructions réellement exécutées. En mode observé, le x64 utilise ses instructions natives individuelles ; aucun callback n’est injecté dans les blocs lorsque les conditions UBC sont désactivées. Cette voie est fonctionnelle avant toute optimisation.
- DIVU : conservation du calcul existant et de DVCR.OVF R/W. Le complément reconnaît explicitement que les latences et résultats intermédiaires ne sont pas établis ; aucun moteur temporel ni résultat arbitraire ajouté. Réserve maintenue conformément à la consigne sur les comportements indéterminés.
- SCI multiprocesseur : code déjà posé dans le premier document, sans seconde implémentation.
- Standby : état Stabilizing distinct, unités toujours gelées jusqu’à l’échéance WDT de réveil ; format de contexte actualisé.
Ces ajouts ont passé la validation ciblée finale ; aucune nouvelle mesure de performances intermédiaire n’a été lancée.

UBC/DMA simple adresse : l’adresse et le sens réellement utilisés sont observés. Les données effectives sont déjà renvoyées dans `Sh7095BusResponse.Data` par le contrat physique existant ; elles sont désormais conservées aussi pour l’écriture simple adresse et utilisées par le comparateur B. Aucun nouveau contrat ni valeur de substitution. Les 18 combinaisons de largeur, taille et sens du transfert existantes vérifient également ce match de données.

- [x] Finition UBC/DMA : modifier Services/BSC/Sh7095.BSC.Bus.cs pour conserver les données déjà renvoyées par le contrat physique lors d’une écriture simple adresse ; modifier DMAC.Timing.cs et les contrôles SingleAddressDma existants pour valider la comparaison de la donnée effective.

## Bilan final du lot — 8 décembre 2026

Le code des unités est posé dans l’ordre demandé. Le traitement des comportements indéterminés reste celui autorisé par l’utilisateur : conserver l’existant et documenter, sans inventer ni bloquer.

| Unité | Livraison / réserve |
|---|---|
| BSC | Transactions, arbitrage et refresh raccordés ; validations précédentes conservées. |
| DMAC | Moteur commun, requêtes, unités et transferts internes/physiques ; regroupement logique conservé. Fenêtres DREQ par niveau indéterminées : comportement existant conservé. |
| Cache | Remplissage, délais, ID/OD, endian CS2 et invalidations raccordés ; surcoût des miss explicitement conservé pour reprise ultérieure. |
| INTC | IRL 1–15, vecteurs automatiques/externes, récupération à l’acceptation, hôte absent rejeté avant mutation de pile. |
| UBC | Comparaisons CPU/DMA/externe, A→B, BRCR, exception 15/vecteur 12, avant/après, delay slots, contexte ; exécution interprétée et x64, y compris contexte x64 direct et copié. La voie observée utilise les opcodes natifs individuels et n’est pas optimisée davantage. |
| DIVU | Calcul existant conservé avec OVF R/W ; moteur temporel reporté faute de valeurs établies dans le complément. |
| SCI | Multiprocesseur et broches déjà validés dans le premier document, sans seconde implémentation. |
| Standby | Running/Sleep/Standby/Stabilizing, échéance de réveil et gel des unités préservés. |

### Vérifications réellement effectuées

- 743 cas ciblés validés en Debug et en Release, par groupes sans relancer les cas déjà acquis après une simple modification de test. Le premier passage Debug a donné 736 réussites et un échec dans un nouveau test ; celui-ci demandait une instruction native alors que le breakpoint arrêtait le CPU avant l’instruction. Le contrôle utilise maintenant une tranche supplémentaire pour exécuter le handler sans supprimer ses assertions SR/PC/registre.
- Les dernières finitions UBC ont été revérifiées seules : 30 cas UBC puis 18 cas DMA simple adresse dans chaque configuration. Ces cas appartiennent aux 743, ils ne sont pas additionnés artificiellement.
- Sauvegarde/restauration machine 32X et rejet de corruption avant mutation : 3/3 Debug et 3/3 Release. Compilation ciblée Sega uniquement, avec dépendances déjà construites ; aucune compilation des 24 modules.
- Format courant : signature `0x7095000E`, taille 6 503 octets ; mode IRL, séquence/requête UBC et état de stabilisation sauvegardés. Anciens états intermédiaires refusés.
- Journaux : `remaining-final-*`, `remaining-boundaries-*`, `ubc-final-*`, `ubc-single-final-*`, `ubc-external-address-*`, `sega-context-*` dans `artifacts/sh7095-physical-bus/`.
- Aucun nouveau benchmark FPS ni timing CPU des dernières unités : report explicite conformément à la demande de poser le code rapidement. Les anciens résultats restent historiques, aucun gain supplémentaire n’est revendiqué.
- Sources/projets des bancs temporaires et leurs `bin/obj` supprimés ; journaux et références techniques conservés. Aucun nouveau fichier de tests permanent créé pour ce lot final.

Les réserves matérielles documentées ne constituent pas une preuve de conformité complète au silicium. Ce lot livre le code fonctionnel et les contrôles ciblés ; les optimisations supplémentaires restent reportées.
