# Holly — corrections fonctionnelles et optimisations DMA

Référence : `f399115f08ea84ec8a6bef17a7e67e9511e221ba`. Deux revues fournies par l’utilisateur, conservées ci-dessous. Leurs propositions non vérifiées ne constituent pas une référence matérielle ; les incertitudes signalées doivent être confirmées avant application. Aucun changement CPU générique, aucune perte d’autonomie de Holly, aucun commit sans demande.

## Revue fournie 1

Je vérifie le commit Holly, notamment l’autonomie réelle de la puce, les DMA et les chemins critiques. Je distinguerai les optimisations de Holly de celles qui relèvent des interpréteurs et dynarecs SH-4.

J'ai récupéré le commit f399115f.

La restructuration de Holly est nettement meilleure. Le passage aux instances est réel dans le code, et pas simplement un changement de façade.
1. Validation architecturale
Élément	État
Emplacement Controllers/Sega/Holly	Correct
Découpage et nommage	Correct
Registres par instance	Correct
Interruptions par instance	Correct
DMA G1, G2, Maple et PVR	Correct
Découplage du SH-4	Correct
Découplage de PowerVR2	Correct
Raccordements dans SegaEmu	Correct
Le constructeur est désormais :
public Holly(
    IHollyHost host,
    IHollyPvrDevice graphics,
    IMapleBus maple)
C'est une architecture cohérente avec l'objectif de réutilisation des puces. Il faut la conserver.
2. Interpréteur et dynarec
Holly n'est pas un processeur programmable. Il ne possède pas de jeu d'instructions à interpréter ou à compiler dynamiquement.

Il ne faut donc pas créer d'interpréteur ou de dynarec spécifique à Holly.

En revanche, son implémentation doit être optimisée pour les deux moteurs SH-4. Les registres, interruptions et DMA doivent utiliser exactement le même moteur Holly, que le CPU soit interprété ou compilé en natif x64.

Les optimisations pertinentes sont les transferts par blocs, les accès directs aux registres, la réduction des appels indirects, la suppression des allocations et le traitement des événements par échéance.
3. Corrections fonctionnelles nécessaires
3.1. G1 DMA — problèmes toujours présents
Fichier :
Services/G1/Holly.G1.Dma.Transfer.cs
J'ai retrouvé les problèmes signalés lors de l'audit GD-ROM.
Problème	Conséquence
Host.Fail() pour une longueur invalide	Arrêt potentiel de l'émulation
DMA inverse non implémenté	Compteurs avancés sans transfert
ReadDma() retournant zéro octet	Boucle infinie possible
Soustraction non protégée de SB_GDLEND	Débordement possible
Longueur nulle représentant 32 Mio	Fin du transfert dépendante du bouclage du compteur
Ancien code problématique :
while (length != 0)
{
    ReadOnlySpan<byte> data = device.ReadDma(length);
    uint size = (uint)data.Length;

    fixed (byte* buffer = data)
        _holly.Host.WriteBlockWithoutMmu(
            source, (uint*)buffer, size);

    source += size;
    length -= size;
}
Nouveau code pour sécuriser le transfert :
uint transferred = 0;
IHollyHost host = _holly.Host;

while (length != 0)
{
    ReadOnlySpan<byte> data = device.ReadDma(length);

    if (data.IsEmpty)
        break;

    uint size = (uint)data.Length;

    if (size > length)
    {
        _holly.SB_GDST = 0;
        _holly.Interrupts.RaiseInterrupt(
            HollyInterruptId.G1Overrun);

        return 0;
    }

    fixed (byte* buffer = data)
    {
        host.WriteBlockWithoutMmu(
            source,
            (uint*)buffer,
            size);
    }

    source += size;
    length -= size;
    transferred += size;
}
Il faut ensuite utiliser la quantité réellement transférée pour actualiser les compteurs.

Le DMA inverse doit être étudié séparément : ne pas inventer son fonctionnement, mais ne plus déclarer réussi un transfert qui n'a pas été effectué.
3.2. G2 DMA — temporisations et état
Fichiers :
Services/G2/Holly.G2.Dma.Control.cs
Services/G2/Holly.G2.Dma.Transfer.cs
Services/G2/Holly.G2.Dma.Timing.cs
Services/G2/Holly.G2.Dma.Address.cs
Les points suivants restent à traiter :
- Débordement possible dans src + len - 1.
- Gestion des longueurs nulles.
- Débordement du calcul des cycles converti en int.
- Annulation des événements DMA lors des resets.
- Registres de progression SB_ADSTAGD, SB_ADSTARD, SB_ADLEND à vérifier.
- Comportement des registres de suspension à compléter.
- Vérification des protections mémoire.
- Différence entre les transferts AICA temporisés et les transferts EXT1, EXT2 et DDEV immédiatement terminés.
Il faut conserver les transferts par blocs : aucune raison de simuler individuellement chaque cycle du G2.
3.3. Maple DMA
Fichier :
Services/Maple/Holly.Maple.Dma.Transfer.cs
La boucle principale dépend exclusivement du dernier descripteur :
while (!last)
Une liste DMA invalide peut donc provoquer une boucle excessivement longue ou un blocage.

Il faut contrôler les limites de la liste, les adresses, les longueurs et les débordements, sans ajouter d'allocation dans les chemins normaux.
3.4. DMA PVR
Fichier :
Services/Pvr/Holly.Pvr.Dma.Transfer.cs
WriteSbPvrDmaStart() lance directement le transfert lorsque le bit de démarrage est écrit.

Il faut vérifier la prise en compte de SB_PDEN, des déclenchements automatiques et des protections mémoire.

Le GPU doit naturellement rester indépendant de Holly.
4. Optimisations prioritaires
4.1. Accès aux registres
Fichier :
Services/Registers/Holly.Registers.Access.cs
Actuellement :
internal IHollyHost Host { get; private set; } = null!;
internal IMapleBus Maple { get; private set; } = null!;
internal IHollyPvrDevice Graphics { get; private set; } = null!;

internal ref uint Register32(uint address) =>
    ref Registers.Registers[(address - SB_BASE) / sizeof(uint)];
Ces trois dépendances étant initialisées dans le constructeur, leurs setters sont inutiles.

À remplacer par :
internal IHollyHost Host { get; }
internal IMapleBus Maple { get; }
internal IHollyPvrDevice Graphics { get; }

[MethodImpl(MethodImplOptions.AggressiveInlining)]
internal ref uint Register32(uint address)
{
    return ref Registers.Registers[
        (address - SB_BASE) / sizeof(uint)];
}
Vérifier ensuite le code JIT généré avant d'envisager la suppression des contrôles de limites. Ne pas introduire d'accès mémoire non sécurisé sans bénéfice mesurable.
4.2. Interruptions
Les méthodes Rl2Pending(), Rl4Pending() et Rl6Pending() relisent chacune les mêmes registres d'état.

Pour les opérations qui recalculent systématiquement les trois niveaux, mutualiser ces lectures.

Nouveau code proposé :
[MethodImpl(MethodImplOptions.AggressiveInlining)]
private void UpdateAllPending()
{
    Holly holly = _holly;
    IHollyHost host = holly.Host;

    uint normal = holly.SB_ISTNRM | holly.SB_ISTNRM1;
    uint error = holly.SB_ISTERR;
    uint external = holly.SB_ISTEXT;

    host.SetPending(
        HollyInterruptLevel.Level2,
        ((normal & holly.SB_IML2NRM) |
         (error & holly.SB_IML2ERR) |
         (external & holly.SB_IML2EXT)) != 0);

    host.SetPending(
        HollyInterruptLevel.Level4,
        ((normal & holly.SB_IML4NRM) |
         (error & holly.SB_IML4ERR) |
         (external & holly.SB_IML4EXT)) != 0);

    host.SetPending(
        HollyInterruptLevel.Level6,
        ((normal & holly.SB_IML6NRM) |
         (error & holly.SB_IML6ERR) |
         (external & holly.SB_IML6EXT)) != 0);
}
Remplacer les séquences :
Rl2Pending();
Rl4Pending();
Rl6Pending();
Par :
UpdateAllPending();
Conserver les méthodes individuelles lorsqu'un seul niveau doit être actualisé. Vérifier également que les callbacks ne nécessitent pas de relire les états entre deux notifications.
4.3. Allocations dans le DMA G2
Le code contient encore des constructions de chaînes pendant les transferts.
Debug.WriteLine(
    $"{logTag}{HollyDiagnostics.DMAWriteTo}{dst:X}" +
    $"{HollyDiagnostics.SourceLabel}{src:X}" +
    $"{HollyDiagnostics.Space}{len}{HollyDiagnostics.Bytes}");
Il faut conditionner la construction des diagnostics à un mode de trace explicitement activé.
#if HOLLY_DMA_TRACE
Debug.WriteLine(
    $"{logTag}{HollyDiagnostics.DMAWriteTo}{dst:X}" +
    $"{HollyDiagnostics.SourceLabel}{src:X}" +
    $"{HollyDiagnostics.Space}{len}{HollyDiagnostics.Bytes}");
#endif
C'est une première piste concrète pour supprimer les 368 octets alloués en Debug. Il faudra mesurer pour confirmer leur origine exacte.
4.4. Sort DMA PVR
Dans Holly.Pvr.Dma.Sort.cs, les propriétés Host.Ram, RamMask et RamSize sont sollicitées plusieurs fois pendant les traitements.

Mettre en cache localement le pointeur et les dimensions de RAM pour chaque transfert, lorsque leur stabilité est garantie.

Conserver le traitement par blocs contigus déjà présent, ainsi que la détection de cycles sans allocation.
4.5. Raccordements DMA
Examiner le chemin :
Holly
  → IHollyHost.CopyBlockWithoutMmu()
    → DreamcastHollyHost
      → Sh4FirmwareMemory
        → Espace mémoire SH-4
Mesurer chaque étage pour identifier l'origine du surcoût G2.

Privilégier les copies directes pour les zones mémoire contiguës, en préservant les protections, les invalidations du cache dynarec et les effets secondaires des accès matériels.

Ne pas supprimer les interfaces pour récupérer quelques nanosecondes : l'autonomie de Holly doit rester acquise.
5. Références de performances
Les valeurs du commit constituent désormais la nouvelle référence.
Opération	Debug	Release
Lecture registre	68,36 ns	7,22 ns
Écriture registre	29,60 ns	7,08 ns
DMA G2 2 Kio	25,61 µs	2,84 µs
Allocations DMA G2	368 octets	0 octet
Taxi 2 PAL
Mode SH-4	Avant restructuration	Actuellement
Debug interpréteur	5,48 FPS	5,59 FPS
Debug dynarec	25,88 FPS	26,24 FPS
Release interpréteur	38,34 FPS	38,87 FPS
Release dynarec	68,75 FPS	73,44 FPS
Source : Holly.Architecture.md.
6. Ordre des travaux
1. Corriger le DMA G1.
2. Corriger le DMA G2.
3. Corriger le DMA Maple.
4. Corriger les DMA PVR et Channel 2.
5. Optimiser les accès aux registres.
6. Optimiser les interruptions.
7. Supprimer les allocations inutiles.
8. Optimiser les raccordements mémoire et transferts DMA.
9. Vérifier les contextes et les resets.
10. Effectuer les validations intrinsèques Debug/Release.
11. Effectuer les quatre mesures Taxi 2 interpréteur/dynarec.
12. Documenter et nettoyer les fichiers temporaires.
Objectif : une puce Holly autonome, fonctionnellement complète, sans allocation pendant les opérations courantes, et aussi rapide que possible.

Les extraits proposés sont issus de ma lecture du code, mais n'ont pas été compilés ni mesurés. Les comportements matériels DMA encore incertains doivent être confirmés avant leur modification. Aucun fichier du dépôt n'a été modifié.

## Revue fournie 2

J'ai vérifié la branche `osd-support` : son dernier commit est bien [`f399115f`](https://github.com/overthetop78/Retro-Media-Lab/commit/f399115f08ea84ec8a6bef17a7e67e9511e221ba?utm_source=chatgpt.com), « Réorganiser Holly en composants autonomes et valider Dreamcast ».

Je reprends donc la suite de l'audit sur cette version exacte, avec les anciens blocs de code et leurs remplacements.

## **7. DMA Channel 2**

Fichier : `Services/Pvr/Holly.Pvr.Dma.Channel2.cs`

### **7.1. Accès mémoire non alignés**

Le code actuel accepte potentiellement des longueurs qui ne sont pas multiples de 32 octets.

Cela pose notamment problème ici :

```
_holly.Graphics.WriteTa(
    address & HollyBusConstants.TaBurstAddressMask,
    (MemoryBurst32*)data,
    count / BurstBytes);
```

Si `count` n'est pas un multiple de 32, les octets restants ne sont pas transmis au Tile Accelerator, mais sont pourtant décomptés du DMA.

**Ancien code :**

```
uint count = Math.Min(
    remaining,
    memory.RamSize - (source & memory.RamMask));

count = Math.Min(
    count,
    HollyBusConstants.DmaRamAreaEndUnsigned - source);

byte* data = memory.GetMemoryPointer(source, count);

if (count == 0 || data == null)
    return false;
```

**Nouveau code proposé :**

```
uint ramSize = memory.RamSize;
uint ramOffset = source & memory.RamMask;

if (ramOffset >= ramSize)
    return false;

uint count = Math.Min(
    remaining,
    ramSize - ramOffset);

count = Math.Min(
    count,
    HollyBusConstants.DmaRamAreaEndUnsigned - source);

if (count == 0 || count % BurstBytes != 0)
    return false;

byte* data = memory.GetMemoryPointer(source, count);

if (data == null)
    return false;
```

Il faut confirmer le comportement matériel des longueurs DMA invalides avant de retenir définitivement le rejet. En revanche, il ne faut plus décompter des octets qui n'ont pas réellement été transférés.

### **7.2. Débordement du calcul temporel**

**Ancien code :**

```
uint bursts = dma.Channel2StopRequested
    ? 1u
    : 1u + (uint)jitter / (uint)BurstWriteCycles;

if (!TransferChannel2(
    Math.Min(_holly.SB_C2DLEN, bursts * BurstBytes)))
```

Une valeur négative de `jitter`, si le scheduler l'autorise, devient une très grande valeur après conversion en `uint`. La multiplication peut également déborder.

**Nouveau code proposé :**

```
uint delay = (uint)Math.Max(0, jitter);

ulong bursts = dma.Channel2StopRequested
    ? 1UL
    : 1UL + delay / (uint)BurstWriteCycles;

uint bytes = (uint)Math.Min(
    (ulong)_holly.SB_C2DLEN,
    bursts * BurstBytes);

if (!TransferChannel2(bytes))
```

Et remplacer :

```
_holly.Host.Request(
    dma.Channel2ScheduleId,
    BurstWriteCycles - jitter % BurstWriteCycles);
```

Par :

```
_holly.Host.Request(
    dma.Channel2ScheduleId,
    BurstWriteCycles -
        (int)(delay % (uint)BurstWriteCycles));
```

Cette protection reste conditionnée au contrat réel du scheduler. Si un jitter négatif possède une signification matérielle particulière, il faut la préserver.

### **7.3. Empêcher l'exécution d'un DMA après son arrêt**

`RunChannel2()` ne vérifie pas si le DMA est encore actif avant d'effectuer son transfert.

**Ancien code :**

```
private int RunChannel2(
    int tag, int cycles, int jitter, nint argument)
{
    IHollyMemory memory = _holly.Host;
    IHollyCpuDma dma = _holly.Host.Dma;
    uint[] registers = dma.Registers;
```

**Nouveau code :**

```
private int RunChannel2(
    int tag, int cycles, int jitter, nint argument)
{
    if (_holly.SB_C2DST == 0)
        return 0;

    IHollyCpuDma dma = _holly.Host.Dma;
    uint[] registers = dma.Registers;
```

La variable `memory` était également inutilisée.

### **7.4. Optimisation des accès mémoire**

Dans `TransferChannel2()`, mettre en cache les dépendances invariantes pour éviter les lectures répétées des propriétés et les appels indirects.

**Ancien code :**

```
IHollyMemory memory = _holly.Host;
IHollyCpuDma dma = _holly.Host.Dma;
uint[] registers = dma.Registers;
```

**Nouveau code :**

```
Holly holly = _holly;
IHollyMemory memory = holly.Host;
IHollyCpuDma dma = holly.Host.Dma;
IHollyPvrDevice graphics = holly.Graphics;

uint[] registers = dma.Registers;
uint ramSize = memory.RamSize;
uint ramMask = memory.RamMask;

if (ramSize == 0)
    return false;
```

Utiliser ensuite `ramSize`, `ramMask` et `graphics` dans la boucle.

Cette optimisation doit être mesurée en Debug et Release. Le gain n'est pas garanti, notamment après optimisation par le JIT.

## **8. Correction des resets DMA**

Il y a plusieurs problèmes concrets dans les fichiers actuels.

### **8.1. Maple : état d'occupation non réinitialisé**

Fichier : `Services/Maple/Holly.Maple.Dma.Control.cs`

`SdckbOccupied` est sérialisé et utilisé par le traitement VBlank, mais n'est pas réinitialisé par `Reset()`.

**Ancienne méthode complète :**

```
internal void Reset(bool hard)
{
    DdtPendingReset = false;
    _holly.SB_MDTSEL = 0;
    _holly.SB_MDEN = 0;
    _holly.SB_MDST = 0;
    _holly.SB_MSYS = HollyBusConstants.MapleSystemResetValue;
    _holly.SB_MSHTCL = 0;
    _holly.SB_MDAPRO = HollyBusConstants.DefaultProtectionRange;
    _holly.SB_MMSEL = 1;
    ClearDmaReplies();
}
```

**Nouvelle méthode proposée :**

```
internal void Reset(bool hard)
{
    DdtPendingReset = false;
    SdckbOccupied = false;

    _holly.SB_MDTSEL = 0;
    _holly.SB_MDEN = 0;
    _holly.SB_MDST = 0;
    _holly.SB_MSYS = HollyBusConstants.MapleSystemResetValue;
    _holly.SB_MSHTCL = 0;
    _holly.SB_MDAPRO = HollyBusConstants.DefaultProtectionRange;
    _holly.SB_MMSEL = 1;

    ClearDmaReplies();
}
```

Il faut également annuler l'événement Maple éventuellement programmé, en utilisant le mécanisme existant du scheduler, sans recréer son identifiant.

### **8.2. G2 : callback après réinitialisation**

Fichier : `Services/G2/Holly.G2.Dma.Timing.cs`

`DmaEndScheduled()` modifie les registres et déclenche une interruption même si `SB_ADST` indique que le DMA n'est plus actif.

**Ancienne méthode :**

```
private int DmaEndScheduled(
    int tag, int cycles, int jitter, nint argument)
{
    uint length = _holly.SB_ADLEN
        & HollyBusConstants.DmaLengthMask;

    if ((_holly.SB_ADLEN
        & HollyBusConstants.DmaLengthControlBit) != 0)
        _holly.SB_ADEN = 0;
    else
        _holly.SB_ADEN = 1;

    _holly.SB_ADSTAR += length;
    _holly.SB_ADSTAG += length;
    _holly.SB_ADST = 0;
    _holly.SB_ADLEN = 0;
    _holly.SB_ADSUSP |= HollyBusConstants.SuspendStatusBit;

    _holly.Interrupts.RaiseInterrupt(SpuDma);
    return 0;
}
```

**Nouvelle méthode proposée :**

```
private int DmaEndScheduled(
    int tag, int cycles, int jitter, nint argument)
{
    Holly holly = _holly;

    if (holly.SB_ADST == 0)
        return 0;

    uint control = holly.SB_ADLEN;
    uint length = control & HollyBusConstants.DmaLengthMask;

    holly.SB_ADEN =
        (control & HollyBusConstants.DmaLengthControlBit) != 0
            ? 0u
            : 1u;

    holly.SB_ADSTAR += length;
    holly.SB_ADSTAG += length;
    holly.SB_ADST = 0;
    holly.SB_ADLEN = 0;
    holly.SB_ADSUSP |= HollyBusConstants.SuspendStatusBit;

    holly.Interrupts.RaiseInterrupt(SpuDma);
    return 0;
}
```

Cette version évite également une seconde lecture de `SB_ADLEN`.

La garde ne remplace cependant pas l'annulation des événements lors d'un reset.

### **8.3. Annulation effective des événements DMA**

J'ai vérifié `Sh4.Scheduler.cs` et `Dreamcast.Holly.Bindings.cs`.

Le mécanisme d'annulation existe déjà :

```
Host.Request(schedulerId, -1);
```

Il conserve l'identifiant de l'événement et annule son échéance. Le DMA G1 l'utilise correctement, contrairement aux autres composants.

**G2 — ancienne méthode :**

```
internal void Reset(bool hard)
{
    if (hard)
    {
        _holly.SB_ADST = 0;
        _holly.SB_G2APRO =
            HollyBusConstants.DefaultProtectionRange;
    }
}
```

**Nouvelle méthode proposée :**

```
internal void Reset(bool hard)
{
    if (_schedulerId >= 0)
        _holly.Host.Request(_schedulerId, -1);

    _holly.SB_ADST = 0;

    if (hard)
    {
        _holly.SB_G2APRO =
            HollyBusConstants.DefaultProtectionRange;
    }
}
```

**Maple — ajouter au début du&#x20;**`Reset()`**&#x20;corrigé précédemment :**

```
if (_schedulerId >= 0)
    _holly.Host.Request(_schedulerId, -1);
```

### **8.4. PVR — méthode Reset entièrement vide**

Fichier : `Services/Pvr/Holly.Pvr.Dma.Control.cs`

**Ancien code :**

```
internal void Reset(bool hard)
{
}
```

**Nouveau code proposé :**

```
internal void Reset(bool hard)
{
    IHollyHost host = _holly.Host;
    IHollyCpuDma dma = host.Dma;

    if (dma.Channel2ScheduleId >= 0)
        host.Request(dma.Channel2ScheduleId, -1);

    dma.Channel2StopRequested = false;

    _holly.SB_C2DST = 0;
    _holly.SB_PDST = 0;
    _holly.SB_SDST = 0;
}
```

L'annulation des transferts lors d'un reset logiciel doit être validée par rapport au comportement matériel. Il ne faut pas réinitialiser arbitrairement leurs autres registres.

### **8.5. PVR — terminaison**

**Ancien code :**

```
internal void Term()
{
    _holly.Host.Dma.BindChannel2Service(null);
}
```

**Nouveau code proposé :**

```
internal void Term()
{
    IHollyHost host = _holly.Host;
    IHollyCpuDma dma = host.Dma;

    if (dma.Channel2ScheduleId >= 0)
        host.Request(dma.Channel2ScheduleId, -1);

    dma.Channel2StopRequested = false;
    dma.BindChannel2Service(null);
}
```

Ne pas désenregistrer l'événement Channel 2 depuis Holly : cet événement appartient au DMAC du SH-4.

## **9. Contextes et sauvegardes**

Après lecture du code, je corrige mon constat précédent : **la sérialisation des DMA n'est pas entièrement manquante.**

| État                              | Emplacement actuel           |
| --------------------------------- | ---------------------------- |
| Registres Holly                   | `Holly.Context.Capture.cs`   |
| Banque d'interruptions secondaire | `Holly.Context.Capture.cs`   |
| Réponses DMA Maple                | `Holly.Maple.Dma.Context.cs` |
| Échéances G1, G2, Maple           | `Sh4.Scheduler.cs`           |
| Échéance Channel 2                | `Sh4.Scheduler.cs`           |
| Demande d'arrêt Channel 2         | `Sh4.Scheduler.cs`           |

Il ne faut donc surtout pas sérialiser ces données une seconde fois dans Holly.

### **9.1. Restauration d'un ancien contexte Maple**

Fichier : `Services/Maple/Holly.Maple.Dma.Context.cs`

**Ancien code :**

```
DdtPendingReset = reader.ReadBoolean();

if (version >= HollyBusConstants.MapleOccupancyContextVersion)
    SdckbOccupied = reader.ReadBoolean();

ClearDmaReplies();
```

Pour un ancien contexte, `SdckbOccupied` conserve la valeur de l'émulation précédente.

**Nouveau code :**

```
DdtPendingReset = reader.ReadBoolean();

SdckbOccupied =
    version >= HollyBusConstants.MapleOccupancyContextVersion
    && reader.ReadBoolean();

ClearDmaReplies();
```

Cette correction ne modifie pas le format des sauvegardes et préserve leur compatibilité.

Sources : [contexte Maple](https://github.com/overthetop78/Retro-Media-Lab/blob/f399115f08ea84ec8a6bef17a7e67e9511e221ba/src/RetroMediaLab.Chips/Controllers/Sega/Holly/Services/Maple/Holly.Maple.Dma.Context.cs?utm_source=chatgpt.com) et [scheduler SH-4](https://github.com/overthetop78/Retro-Media-Lab/blob/f399115f08ea84ec8a6bef17a7e67e9511e221ba/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Scheduler.cs?utm_source=chatgpt.com).

## **10. Corrections supplémentaires du DMA Maple**

### **10.1. Limiter la lecture des descripteurs**

Fichier : `Services/Maple/Holly.Maple.Dma.Transfer.cs`

Actuellement, les en-têtes sont lus avant toute vérification de leur adresse.

**Ancien code :**

```
while (!last)
{
    uint header1 = _holly.Host.Read32WithoutMmu(address);

    uint header2 = _holly.Host.Read32WithoutMmu(address + 4)
        & HollyBusConstants.PhysicalBurstAddressMask;
```

**Nouveau code :**

```
while (!last)
{
    if ((address >> 26) != 3 ||
        address > HollyBusConstants.DmaRamAreaEndUnsigned
            - sizeof(uint))
    {
        AbortInvalidDescriptor();
        return;
    }

    uint header1 = _holly.Host.Read32WithoutMmu(address);

    last = (header1 >> 31) == 1;

    uint payloadLength =
        (header1 & HollyBusConstants.ByteMask) + 1;

    var operation = (MaplePattern)((header1 >> 8) & 7);
    uint bus = (header1 >> 16) & 3;

    uint header2 = 0;

    if (operation == MaplePattern.Start)
    {
        uint descriptorSize =
            (2 + payloadLength) * sizeof(uint);

        if (descriptorSize >
            HollyBusConstants.DmaRamAreaEndUnsigned - address)
        {
            AbortInvalidDescriptor();
            return;
        }

        header2 = _holly.Host.Read32WithoutMmu(
            address + sizeof(uint))
            & HollyBusConstants.PhysicalBurstAddressMask;
    }

    // Conserver ensuite le switch existant.
```

Ajouter cette méthode :

```
private void AbortInvalidDescriptor()
{
    if (_schedulerId >= 0)
        _holly.Host.Request(_schedulerId, -1);

    _holly.SB_MDST = 0;
    SdckbOccupied = false;

    ClearDmaReplies();

    _holly.Interrupts.RaiseInterrupt(
        MapleInvalidAddress);
}
```

Cela permet également de supprimer une lecture mémoire inutile pour chaque descripteur `Nop`, `Reset` ou `SdckbOccupy`.

Le choix de l'interruption `MapleInvalidAddress` doit être confirmé pour les descripteurs malformés.

### **10.2. Débordement du calcul temporel Maple**

**Ancien code :**

```
uint cycles = _holly.CyclesForTransfer(
    transferIn, 2_000_000 / 8);

cycles += _holly.CyclesForTransfer(
    transferOut, 740_000 / 8);

cycles = Math.Min(
    cycles, (uint)_holly.Host.Frequency);

_holly.Host.Request(_schedulerId, (int)cycles);
```

**Nouveau code :**

```
ulong frequency = _holly.Host.Frequency;

ulong inputCycles =
    frequency * transferIn / (2_000_000 / 8);

ulong outputCycles =
    frequency * transferOut / (740_000 / 8);

ulong cycles = Math.Min(
    inputCycles + outputCycles,
    frequency);

_holly.Host.Request(
    _schedulerId,
    checked((int)cycles));
```

Utiliser également des compteurs `ulong` pour `transferIn` et `transferOut`.

## **11. Corrections supplémentaires du DMA G2**

Fichier : `Services/G2/Holly.G2.Dma.Transfer.cs`

### **11.1. Protection des plages mémoire**

Le calcul suivant apparaît deux fois :

```
if (!CheckStarOverrun(src) ||
    !CheckStarOverrun(src + len - 1))
```

Il peut déborder lorsque `len` vaut zéro ou lorsque l'adresse finale dépasse `uint.MaxValue`.

Dans `Holly.G2.Dma.Address.cs`, ajouter :

```
private bool CheckStarRange(uint address, uint length)
{
    if (!CheckStarOverrun(address))
        return false;

    if (length == 0)
        return true;

    ulong end = (ulong)address + length - 1;

    return end <= uint.MaxValue
        && CheckStarOverrun((uint)end);
}
```

Puis remplacer les deux conditions par :

```
if (!CheckStarRange(src, len))
```

Cette modification protège le calcul, mais ne définit pas encore la signification matérielle d'une longueur DMA nulle.

### **11.2. Suppression des allocations Debug**

Le code exact du commit contient :

```
Debug.WriteLine(
    $"{logTag}{HollyDiagnostics.DMAWriteTo}{dst:X}" +
    $"{HollyDiagnostics.SourceLabel}{src:X}" +
    $"{HollyDiagnostics.Space}{len}{HollyDiagnostics.Bytes}");
```

Le découpage ci-dessus sert uniquement à la lisibilité.

**À remplacer par :**

```
#if HOLLY_DMA_TRACE
Debug.WriteLine(
    $"{logTag}{HollyDiagnostics.DMAWriteTo}{dst:X}" +
    $"{HollyDiagnostics.SourceLabel}{src:X}" +
    $"{HollyDiagnostics.Space}{len}{HollyDiagnostics.Bytes}");
#endif
```

Appliquer également cette condition aux deux traces AICA dans `WriteSbAdst()` et aux traces courantes des DMA Maple, Channel 2 et PVR.

Ne pas désactiver les diagnostics d'erreurs.

### **11.3. Débordement des cycles DMA AICA**

**Ancien code :**

```
int cycles = unchecked((int)(
    len * (_holly.Host.Frequency / 2 / G2BusClock)));

if (cycles <= 512)
    DmaEndScheduled(0, 0, 0, 0);
else
    _holly.Host.Request(_schedulerId, cycles);
```

Un débordement peut provoquer une fin de DMA immédiate et incorrecte.

Le scheduler SH-4 limite également ses échéances à 200 millions de cycles.

Il faut donc calculer la durée en `ulong` et fractionner les échéances longues, plutôt que tronquer la durée. Cette correction nécessitera de sérialiser la durée restante si elle introduit un nouvel état matériel.

Je ne recommande pas de modifier ce comportement avant d'avoir confirmé les longueurs DMA G2 réellement autorisées.

## **12. DMA PVR**

Fichier : `Services/Pvr/Holly.Pvr.Dma.Transfer.cs`

### **12.1. Registre d'activation ignoré**

`WriteSbPvrDmaStart()` ne consulte ni `SB_PDEN` ni l'état actif du DMA.

**Ancien code :**

```
private void WriteSbPvrDmaStart(uint address, uint data)
{
    if ((data & 1) != 0)
    {
        _holly.SB_PDST = 1;
        DoPvrDma();
    }
}
```

**Nouveau code proposé :**

```
private void WriteSbPvrDmaStart(uint address, uint data)
{
    Holly holly = _holly;

    if ((data & 1) == 0 ||
        (holly.SB_PDEN & 1) == 0 ||
        (holly.SB_PDST & 1) != 0)
        return;

    holly.SB_PDST = 1;

    DoPvrDma();
}
```

Le comportement de `SB_PDTSEL` et les déclenchements automatiques restent à confirmer avant leur implémentation.

## **13. Interpréteur et dynarec**

Il ne faut créer aucun moteur d'exécution supplémentaire dans Holly.

Les optimisations doivent bénéficier aux deux chemins existants :

```
SH-4
├── Interpreter
│   └── Accès mémoire MMIO
│
└── Dynarec X64
    └── Accès mémoire MMIO
             │
             ▼
        Holly commun
        ├── Registers
        ├── Interrupts
        ├── G1 DMA
        ├── G2 DMA
        ├── Maple DMA
        └── PVR DMA
```

Les accès mémoire directs des DMA doivent conserver les effets secondaires matériels et les invalidations du cache du dynarec.

Je ne propose pas encore de modification du code CPU lui-même : il faut identifier le coût réel des raccordements avant de toucher aux chemins natifs SH-4.

## **14. Mesures et validation**

| Opération          | Debug actuel | Release actuel |
| ------------------ | ------------ | -------------- |
| Lecture registre   | 68,36 ns     | 7,22 ns        |
| Écriture registre  | 29,60 ns     | 7,08 ns        |
| DMA G2 2 Kio       | 25 610 ns    | 2 840 ns       |
| Allocations DMA G2 | 368 octets   | 0 octet        |

| Taxi 2 PAL           | FPS actuels |
| -------------------- | ----------- |
| Debug interpréteur   | 5,59        |
| Debug dynarec        | 26,24       |
| Release interpréteur | 38,87       |
| Release dynarec      | 73,44       |

Effectuer les mesures intrinsèques après chaque lot d'optimisations, puis les quatre benchmarks Dreamcast à la fin, sans multiplier inutilement les campagnes globales.

**Aucun commit ni fichier modifié.** Les anciens codes proviennent bien de la branche `osd-support` au commit `f399115f`. Les remplacements proposés n'ont pas été compilés ni benchmarkés, et les comportements matériels incertains restent explicitement à confirmer.

## Plan de réalisation dans l’ordre demandé

- [x] 1. Corriger le DMA G1
  - [x] Modifier ou créer `Services/G1/Holly.G1.Dma.Transfer.cs` : sécuriser les lectures sans progression, les bornes, le décompte réel et la terminaison 32 Mio ; vérifier les réactions aux longueurs invalides et au sens inverse avant modification.
  - [x] Modifier ou créer `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/Holly/Holly.G1.Dma.Tests.cs` : ajouter les contrôles autonomes de progression, données, limites et IRQ.
- [x] 2. Corriger le DMA G2
  - [x] Modifier ou créer `Services/G2/Holly.G2.Dma.{Address,Transfer,Timing,Control}.cs` : protéger les plages et les durées, vérifier longueurs, progression, suspension et protections ; annuler les échéances au reset sans transférer par cycle.
- [x] 3. Corriger le DMA Maple
  - [x] Modifier ou créer `Services/Maple/Holly.Maple.Dma.{Transfer,Control}.cs` : borner les lectures de descripteurs, les longueurs et les calculs temporels ; confirmer les erreurs, annuler les événements et remettre l’occupation à zéro au reset.
- [x] 4. Corriger les DMA PVR et Channel 2
  - [x] Modifier ou créer `Services/Pvr/Holly.Pvr.Dma.{Transfer,Channel2,Control}.cs` : respecter activation, arrêt, protections et rafales réellement transférées ; vérifier jitter et déclenchements ; annuler sans désenregistrer l’événement CPU emprunté.
- [x] 5. Optimiser les accès aux registres
  - [x] Modifier ou créer `Services/Registers/Holly.Registers.Access.cs` : rendre les dépendances en lecture seule et mesurer l’inlining, sans retirer les bornes sans preuve.
  - [x] Modifier ou créer `artifacts/Tests_Chips/Controllers/Sega/Holly/Benchmarks/` : préparer les fichiers de banc à partir des API existantes et les résultats de référence avant les optimisations ; prévoir leur suppression au point 12.
- [x] 6. Optimiser les interruptions
  - [x] Modifier ou créer `Services/Interrupts/Holly.Interrupt.{Pending,Raise,Cancel,Mask}.cs` : mutualiser les lectures lors des trois mises à jour uniquement si les callbacks gardent les mêmes observations ; conserver les mises à jour isolées.
- [x] 7. Supprimer les allocations inutiles
  - [x] Modifier ou créer `Services/{G2,Maple,Pvr}/Holly.*.cs` : conditionner les traces courantes avec HOLLY_DMA_TRACE en conservant les diagnostics d’erreur ; mesurer les allocations.
- [x] 8. Optimiser les raccordements mémoire et transferts DMA
  - [x] Modifier ou créer `Services/Pvr/Holly.Pvr.Dma.{Sort,Channel2}.cs` : mettre en cache les dépendances stables et mesurer chaque changement séparément.
  - [x] Modifier ou créer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Hardware/Holly/Dreamcast.Holly.Bindings.cs` : mesurer les étages du raccordement et ne modifier que les copies dont protections, effets matériels et invalidations sont préservés.
- [x] 9. Vérifier les contextes et les resets
  - [x] Modifier ou créer `Services/Maple/Holly.Maple.Dma.Context.cs` : remettre l’occupation à false pour les anciennes versions sans changer le format.
  - [x] Modifier ou créer `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/Holly/Holly.Dma.State.Tests.cs` : ajouter uniquement les contrôles manquants de restauration, reset et événements annulés, sans sérialisation en double.
- [x] 10. Valider les performances intrinsèques Debug/Release
  - [x] Modifier ou créer `Holly.Dma.Audit.md` : consigner tests ciblés, mesures avant/après, allocations, code JIT et décisions de conservation de chaque optimisation.
- [x] 11. Mesurer Taxi 2 dans les quatre modes
  - [x] Modifier ou créer `artifacts/Tests_Machines/Sega/Dreamcast/Benchmarks/` : réutiliser la sauvegarde permanente et créer uniquement le banc temporaire nécessaire, 50 images de chauffe et 200 mesurées, mêmes paramètres avant/après.
  - [x] Modifier ou créer `Holly.Dma.Audit.md` : consigner les FPS, cycles, vidéo, PCM et moteurs réellement utilisés pour Debug/Release × interpréteur/dynarec.
- [x] 12. Documenter et nettoyer
  - [x] Modifier ou créer `Holly.Dma.Audit.md` : consolider les corrections, références matérielles, limites et résultats définitifs.
  - [x] Modifier ou créer `artifacts/Tests_Chips/Controllers/Sega/Holly/ et artifacts/Tests_Machines/Sega/Dreamcast/` : supprimer les sources, outils, DLL et résultats temporaires créés pour ce lot après consolidation ; conserver la sauvegarde permanente, ses entrées et les références utiles.

## Résultat du point 1 — G1

Huit contrôles autonomes réussis en Debug et Release : source vide sans boucle, copie partielle et reprise, borne finale 32 Mio, compteur restauré incohérent, direction non prise en charge sans progression fictive, longueurs de 1 et 31 octets avec bourrage final nul, réponse trop longue sans copie ni réussite artificielle. Les deux premiers échecs du banc provenaient de sa programmation immédiate des petits transferts avant les assertions : sa configuration FastLoad impose désormais un événement explicite, sans changer les assertions ni le code de production pour les faire réussir.

Le décompte utilise les octets réellement écrits ; la fin 32 Mio est décidée avant le masquage du compteur. Un ReadDma vide rend la main au scheduler. Une réponse de source invalide ne déclenche pas de faux achèvement. Les sous-comptages partiels sont retrouvés par le compteur d’adresse ; les bits réservés de GDLEND restent masqués. Aucun champ de contexte supplémentaire.

Le sens inverse est laissé sans copie, sans progression et sans interruption de réussite ; le diagnostic est conservé sans appel fatal au cœur. Ce traitement défensif n’est pas présenté comme une réaction matérielle documentée. Aucun code d’erreur d’adresse n’est inventé pour ce cas. Le sens inverse nécessite un véritable contrat de destination et une référence matérielle avant implémentation.

Références : [manuel Sega, §2.6.3, pages 44–46](https://segaretro.org/images/7/78/DreamcastDevBoxSystemArchitecture.pdf#page=44), [implémentation Flycast examinée](https://github.com/flyinghead/flycast/blob/master/core/hw/gdrom/gdromv3.cpp). Le manuel confirme les transferts par 32 octets et les erreurs d’adresse/dépassement ; il ne spécifie pas les réactions aux longueurs interdites. La source Flycast conserve les défauts de compteur et le sens inverse non implémenté : elle ne constitue pas un oracle pour ces corrections.

### Référence nécessaire au point G2

- [x] Conserver le manuel Sega complet pour confirmer les temporisations et suspensions.
  - [x] Créer `artifacts/References/Machines/Sega/Dreamcast/Dreamcast.System.Architecture.pdf` et sa version texte depuis le document officiel déjà identifié, sans duplication d’une référence locale.

### Précisions du manuel complet — avant G2

Les pages 308–309 et 318 précisent GDLEN en octets et GDLEND par unités de 32 octets : le contrôle rejetant 1/31 octets est retiré et remplacé par un oracle de rafale finale avec bourrage nul, conformément au chapitre sur les transferts. Les bits réservés du compteur restent masqués ; une progression partielle est retrouvée depuis le compteur d’adresse déjà sérialisé. Aucun nouvel état de contexte. Les passages précédents du compte rendu décrivant les tailles non alignées comme interdites sont donc remplacés par cette définition matérielle.

Les pages 320 et 323–324 définissent zéro comme 32 Mio pour G2, le mode de suspension et les bits de statut. Les pages 327 définissent les compteurs d’adresses et le compteur de longueur restante ; les registres de programmation ne doivent pas être consommés. À 200 MHz, une longueur G2 valide maximale dure 134 217 728 cycles avec la formule historique, moins d’une seconde du scheduler : l’hypothèse de débordement pour les valeurs MMIO valides à cette fréquence ne se confirme pas. Le calcul sera néanmoins effectué en 64 bits, sans inventer de durée ni ajouter un état de délai inutile.

- [x] Compléter la validation G2 dans l’ordre du point 2.
  - [x] Créer `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/Holly/Holly.G2.Dma.Tests.cs` avec les contrôles de protection, bornes, longueurs zéro, compteurs, reset et statut ; réutiliser le faux hôte existant.
  - [x] Modifier `Services/Registers/Holly.Registers.Initialize.cs` pour raccorder les seules différences de registres confirmées (enable, suspension et compteurs), sans modifier les registres d’autres puces.

- [x] Raccorder la suspension G2 au modèle par blocs existant.
  - [x] Créer `Services/G2/Holly.G2.Dma.Suspend.cs` : respecter TSEL bit 2, masquer les bits write-only à la lecture, bloquer un bloc avant son lancement et le reprendre sans double copie ; conserver la granularité atomique des blocs déjà copiés et les échéances existantes.
  - [x] Modifier `Constants/Holly.G2.Constants.cs` et `Services/Registers/Holly.Registers.Initialize.cs` pour nommer les bits/offsets et raccorder les quatre registres SUSP.

## Résultat G2 et suite Maple

Les contrôles G1/G2 Debug passent : 16/16, sans avertissement. G2 conserve les paramètres source/destination/longueur, publie ses compteurs de débogage, interprète zéro comme 32 Mio, calcule sa durée en 64 bits, contrôle les plages et annule l’événement au reset ou à la désactivation. Un callback périmé ne termine plus le transfert. La suspension peut retenir un bloc avant sa copie et le reprendre une fois ; les bits write-only ne sont pas retournés. La granularité de copie reste celle d’un bloc atomique : une copie déjà exécutée n’est pas annulée ni découpée en cycles. Les trois canaux EXT conservent leur terminaison immédiate historique : le manuel décrit leurs fonctions communes mais ne donne pas une formule précise de délai permettant de remplacer cette approximation dans ce lot. Les requêtes physiques externes ne sont pas inventées.

Les contrôles ciblés passent également en Release. Les mesures comparatives finales des points 10–11 figurent dans le bilan ci-dessous.

- [x] Valider les limites Maple du point 3.
  - [x] Créer `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/Holly/Holly.Maple.Dma.Tests.cs` avec des descripteurs sans marque de fin, hors RAM et tronqués ; contrôler l’absence de lecture matérielle invalide et l’annulation des réponses/événements.
  - [x] Modifier `Constants/Holly.Maple.Constants.cs` pour nommer les débits et dimensions utilisés par le traitement sécurisé.

- [x] Contrôler les lectures matérielles du banc Maple.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/Holly/Holly.Test.Context.cs` : ajouter un compteur et la dernière adresse de lecture au faux hôte, uniquement pour vérifier que les descripteurs rejetés ne sont pas lus.

## Résultat Maple — point 3

Huit contrôles Maple Debug réussis. Une liste sans fin est arrêtée après un tour de RAM physique (sans limite arbitraire de nombre de commandes). Les adresses de table et tailles sont contrôlées avant lecture ; NOP ne lit plus le second mot. Les durées sont calculées sans débordement puis plafonnées à la seconde déjà utilisée par le modèle existant. Les protections MDAPRO concernent les réponses reçues, pas la table de commandes ; un dépassement arrête sans fausse interruption de réussite. Reset/désactivation annulent l’échéance, les réponses et l’occupation. Le chemin VBlank occupé reste autorisé.

- [x] Valider les corrections PVR et Channel 2 du point 4.
  - [x] Modifier `Constants/Holly.Pvr.Constants.cs` pour nommer les longueurs et indices CPU utilisés par les corrections confirmées.
  - [x] Créer `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/Holly/Holly.Pvr.Dma.Tests.cs` avec activation, protections, limites de rafales, jitter, arrêt et propriété de l’événement CPU.
  - [x] Modifier `Services/Interrupts/Holly.Interrupt.Raise.cs` uniquement pour raccorder le déclenchement PVR matériel documenté, sans modifier le moteur SH-4.

## Résultat PVR et Channel 2 — point 4

Huit contrôles Debug réussis. PDEN et PDTSEL sélectionnent réellement le démarrage logiciel ou matériel ; le GPU reste un port indépendant. Les champs haut/bas de PDAPRO étaient inversés : leur décodage suit maintenant la page 332. Le dépassement interdit annule sans copie partielle, comme indiqué page 329. Zéro représente 16 Mio pour PVR et Channel 2. Les données non transmises au TA ne sont plus décomptées. Le jitter négatif n’est pas observé dans le scheduler normal ; son traitement défensif évite la conversion unsigned et le produit utilise 64 bits. Reset/Term annulent Channel 2 mais ne désenregistrent pas l’événement emprunté au CPU.

Le déclenchement matériel PVR ne réentre pas pendant la distribution synchrone d’un transfert matériel en cours ; les effets d’une auto-boucle configurée sur sa propre interruption de fin ne sont pas présentés comme une reproduction temporelle du bus. Les copies restent atomiques et les limites temporelles antérieures du modèle restent documentées.

- [x] Préparer les références de mesure des optimisations, avant le point 5.
  - [x] Créer les fichiers de références binaires et leurs empreintes sous `artifacts/Tests_Chips/Controllers/Sega/Holly/Baseline/{Debug,Release}` à partir des binaires identifiés existants, puis les fichiers du banc sous `Benchmarks/`, sans les ajouter à Git.

- [x] Préserver les références exactes nécessaires aux mesures.
  - [x] Copier le binaire Chips Release déjà identifié de f399115f sous `artifacts/Tests_Chips/Controllers/Sega/Holly/Baseline/Release/retromedialab.chips.dll` ; créer uniquement la référence Chips Debug manquante depuis une archive ciblée Git sous `Temporary/Source/`, sans copie complète du dépôt.
  - [x] Créer `Benchmarks/Holly.Benchmark.csproj`, `Holly.Benchmark.cs` et `Holly.Run.ps1` pour mesurer lectures, écritures valides, IRQ, G2 complet et étages mémoire ; sauvegarder la référence fonctionnelle avant toute optimisation, puis produire les JSON nommés par opération et configuration.

### Décision accès registres

Le corps JIT Debug de Register32 reste identique (112 octets) avec AggressiveInlining. En Release, les médianes de lecture sont 6,178 puis 6,197 ns ; le second passage de référence donne 5,982 ns. Les écritures valides passent de 9,535 à 9,222 ns, mais la référence répétée descend également autour de 9 ns. Aucun bénéfice reproductible : attribut retiré, dépendances get-only conservées, bornes préservées.

- [x] Réaliser le point 6 en préservant les callbacks réentrants.
  - [x] Modifier `Services/Interrupts/Holly.Interrupt.Pending.cs` : partager les statuts pour les trois niveaux, abandonner le snapshot après une notification réentrante.
  - [x] Modifier `Services/Interrupts/Holly.Interrupt.{Raise,Cancel,Registers,Controller}.cs` et `Services/State/Holly.Context.Restore.cs` : invalider le snapshot lors des changements, reset et restauration, sans état sérialisé supplémentaire.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/Holly/Holly.Test.Context.cs` et créer `Holly.Interrupt.Reentrancy.Tests.cs` : vérifier l’acquittement et le reset depuis le callback de niveau 2.
  - [x] Ajouter les résultats ciblés Debug/Release et les mesures IRQ dans ce document ; retirer l’optimisation si son gain n’est pas établi.

### Interruptions — mesure isolée

Cinq passages, tiering désactivé pour ce banc intrinsèque, même état et mêmes données : paire lever/acquitter 668,515 → 518,305 ns en Debug (−22,47 %, plage après 508,950–520,689 ns), 31,735 → 32,281 ns en Release (+1,72 %, plages qui se recouvrent). Aucun gain Release revendiqué. Deux contrôles réentrants réussis en Debug : acquittement et reset depuis le callback niveau 2, aucune publication obsolète aux niveaux 4/6. Leur premier échec provenait de l’absence d’Initialize/Reset dans la fixture neuve ; l’initialisation a été ajoutée, assertions conservées. Empreintes état et données identiques à la référence fonctionnelle. Optimisation conservée pour son gain Debug, sous réserve de la validation finale Release et machine.

### Traces DMA

La suppression conditionnelle des traces courantes (`HOLLY_DMA_TRACE`) conserve les diagnostics d’erreur. Transfert G2 complet 2048 octets : Debug 19 592,340 → 15 377,425 ns (−21,51 %), allocations 368 → 0 octet ; Release 2 681,820 → 2 721,675 ns (+1,49 %, plages qui se recouvrent), zéro allocation. Données et état identiques. Les copies mémoire seules ne démontrent pas un coût reproductible de chaque étage : interfaces conservées, aucune invalidation contournée.

- [x] Compléter la mesure du point 8.
  - [x] Modifier `Benchmarks/Holly.Benchmark.cs` pour ajouter le transfert Channel 2 linéaire et le parcours Sort complets et un filtre d’opération, puis enregistrer leurs références avant modification.
  - [x] Modifier `Services/Pvr/Holly.Pvr.Dma.Channel2.cs` et `Holly.Pvr.Dma.Sort.cs` pour charger une fois les invariants mémoire par transfert synchrone ; mesurer séparément et retirer tout changement sans gain.

### Mise en cache des invariants DMA

Banc autonome avec hôte mémoire 64 Kio et sorties graphiques factices, cinq passages de 20 000 transferts complets de 2048 octets, sans coût du rendu. Sort : 599,000 → 538,395 ns Debug (−10,12 %), 55,325 → 46,915 ns Release (−15,20 %), aucune allocation. Changement conservé. Channel 2 linéaire : 169,640 → 174,885 ns Debug (+3,09 %), 41,150 → 40,275 ns Release (−2,13 %, dispersion) : aucun bénéfice démontré, mise en cache retirée. La copie Channel 2 complète est vérifiée octet par octet ; aucun raccourci de transfert n’a été introduit.

- [x] Compléter la preuve de transfert Sort.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/Holly/Holly.Test.Context.cs` pour capturer les octets transmis à SubmitSort et créer `Holly.Sort.Dma.Tests.cs` vérifiant le paquet complet, les registres et l’interruption de fin.

### Contrôle final de la classification PVR

Le manuel Sega p.332 distingue une adresse hors zone matérielle d’une adresse RAM exclue par PDAPRO ; cette dernière doit produire PVR overrun. Le contrôle final est ajouté après les campagnes déjà en cours, avant clôture.

- [x] Consolider la classification des erreurs PVR.
  - [x] Modifier `Services/Pvr/Holly.Pvr.Dma.Transfer.cs` pour réserver InvalidAddress aux zones matérielles interdites et produire Overrun pour les bornes PDAPRO ; conserver le rejet avant toute copie.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/Holly/Holly.Pvr.Dma.Tests.cs` pour vérifier une source avant et après la plage protégée, puis consigner ces contrôles ciblés Debug/Release dans ce document.

## Bilan définitif du lot

Avant : `f399115f08ea84ec8a6bef17a7e67e9511e221ba`. Après : worktree non commité. Seuls Holly, ses tests et ce document sont modifiés. Chips conserve son indépendance : aucun ProjectReference vers un projet supérieur, aucun appel SH-4, PowerVR2 concret ou média dans Holly.

### Validation

226 contrôles ciblés passent en Debug et Release, puis 10 contrôles PVR passent dans chaque build après la précision finale de classification des erreurs, dont deux nouveaux cas : **228 contrôles distincts validés par configuration**. Les deux nouveaux cas vérifient également une source non nulle pour prouver le rejet sans copie. Aucune assertion affaiblie. Compilations ciblées sans avertissement de code ; les bancs temporaires ont signalé NU1900 (service de vulnérabilités NuGet inaccessible), aucun diagnostic désactivé.

Contrôles : G1 vide/partiel/reprise/bourrage/32 Mio, G2 plages/statuts/programmation/reset/désactivation/suspension, Maple descripteurs/limites/protections/reset, PVR activation/déclenchement/plages/overrun sans copie, Channel 2 arrêt/jitter/rafales, Sort 2048 octets identiques transmis au GPU, IRQ réentrantes, instances isolées, contexte G2 suspendu et contexte Maple ancien. Les échéances sont déjà conservées par le scheduler : aucune sérialisation en double ni changement de format.

### Mesures intrinsèques finales

Même hôte synthétique, même charge, tiering désactivé, chauffe de chaque opération puis cinq échantillons. IRQ : 500 000 paires lever/acquitter par échantillon ; G2 : 20 000 transferts complets de 2048 octets, vérifiés octet par octet. Coût en ns par paire ou transfert.

| Opération | Build | Avant médiane | Après médiane | Réduction du coût |
| --- | --- | ---: | ---: | ---: |
| G2 2048 octets | Debug | 19 711,240 | 14 689,895 | 25,47 % |
| IRQ lever/acquitter | Debug | 675,991 | 547,475 | 19,01 % |
| G2 2048 octets | Release | 2 719,225 | 2 775,720 | −2,08 % |
| IRQ lever/acquitter | Release | 31,332 | 30,926 | 1,30 % |

Le gain Debug des IRQ est confirmé. Les faibles écarts Release des IRQ et G2 recouvrent la dispersion : aucun gain ou régression Release démontré. G2 passe de **368 à zéro octet alloué en Debug** ; zéro allocation Release avant/après. Données transférées identiques ; les registres de programmation G2 corrigés restent conservés, leur différence avec le fonctionnement ancien est intentionnelle. Les optimisations seules conservent les mêmes empreintes état/données que la référence fonctionnelle corrigée.

Inlining forcé retiré (pas de gain démontré), cache Channel 2 retiré, interfaces mémoire conservées (pas de surcoût reproductible attribuable à leurs étages). Cache Sort conservé, mesuré séparément : −10,12 % Debug et −15,20 % Release, zéro allocation. Les traces courantes G2/Maple/PVR sont sous HOLLY_DMA_TRACE ; les erreurs restent diagnostiquées. Aucun profileur supplémentaire nécessaire.

### Taxi 2 PAL — A/B/B/A

Même sauvegarde permanente SHA-256 `AAE776AD054A3BE7EE3827A11D1A1197B2C385F29F746AFE583787649656F580`, mêmes entrées (masque hôte 1), BIOS du dossier utilisateur indiqué, même image GDI. 50 images de chauffe et 200 mesurées, D3D11/WPF sans OIT, rendu synchrone, aucune limitation, tiering .NET par défaut identique. Un nouveau processus et un même chemin de session vide par passage ; mêmes assemblies SDK/Sega selon le build, seule Chips varie entre A et B. Les anciens FPS provenant de sauvegardes différentes ne sont pas directement comparables.

Tableau : moyenne des deux passages de chaque version (également médiane à deux valeurs), **pas une médiane de cinq passages**.

| Build | SH-4 | Avant FPS | Après FPS | Écart |
| --- | --- | ---: | ---: | ---: |
| Debug | Interpréteur | 5,412 | 5,445 | +0,61 % |
| Debug | Dynarec | 27,088 | 26,937 | −0,56 % |
| Release | Interpréteur | 39,569 | 39,746 | +0,45 % |
| Release | Dynarec | 67,384 | 69,077 | +2,51 % |

Les seize passages produisent chacun 200 images, **667 274 944 cycles SH-4** et **146 944 échantillons audio stéréo**. PCM identique avant/après dans les quatre modes. Vidéo identique sur toute la séquence dans trois modes ; en Debug interpréteur, les empreintes de séquence diffèrent aussi entre A1 et A2, donc sur la référence. Les quatre captures finales Debug interpréteur ont exactement les mêmes pixels RGB, à 640 × 480. La capture actuelle Release dynarec a également été ouverte et vérifiée : cockpit et scène 3D visibles, chrono 6, aucune surface noire surdimensionnée. Cette réserve sur la séquence vidéo reste explicite, sans correction du moteur graphique.

SH-4 sélectionné : Sh4Interpreter ou Sh4RecompilerDriver selon le passage. ARM7 : UseDynarec=True ; son chemin RunDynarec appelle ArmMainLoop et CompileX64Backend, sans sélection alternative dans ce build. DSP : UseDynarec=True, NativeBackend=X64. Pas de sondes par instruction. Le large intervalle Release dynarec (57,68–77,08 avant, 59,65–78,50 après) empêche toute conclusion de gain global certain. Aucune régression FPS reproductible établie.

PCM interpréteur : `F22435425A986B3C913D0BE1276E692DC2CF1D88757E493963612EFF1F536B3D` ; dynarec : `CDBF2CD7D1FA793DEDEDC33FABE2DF7B4DFAF5C6862D0FD7A5F81FFF794F0794`. Vidéo dynarec : `44AC5550C915B058703E9439AC03564ED1BD4DC3F94DEA5DDBAD3EC101822A03` ; Release interpréteur : `7D647865C69B6DB4D3E13518CFEC54B14B15C14A408585338B0D6908E499CA57`.

La classification finale PVR a été précisée après les passages machine et validée par les tests PVR ciblés : adresse RAM hors PDAPRO = Overrun, adresse hors zone matérielle = InvalidAddress. Les FPS correspondent aux corrections précédant cette dernière distinction sur le seul chemin des erreurs avant copie ; ils ne sont pas présentés comme une mesure de cette dernière précision.

### Limites conservées

- G1 inverse : absence de destination dans le contrat courant, aucun faux transfert ni succès inventé.
- G2 : copie par bloc atomique, suspension avant bloc et reprise unique ; pas de préemption électrique du bloc déjà copié. Les canaux EXT conservent leur terminaison immédiate historique faute de délai matériel établi.
- Déclenchement PVR sur les IRQ correspondantes ; la garde réentrante empêche une boucle synchrone sur sa propre fin.
- Vidéo Debug interpréteur : réserve sur les séquences agrégées, déjà variable avant modification.

Aucun changement CPU, vidéo ou machine pour masquer une erreur. Manuel : Dreamcast/Dev.Box System Architecture, 03/09/1999, G1 pp.308–318, G2 pp.320–327, Maple pp.305–306, PVR pp.329–332, Channel 2 pp.286–287 ; PDF conservé sous artifacts/References/Machines/Sega/Dreamcast. La sauvegarde et ses entrées restent sous artifacts/Tests_Machines/Sega/Dreamcast/References, protégées des nettoyages.

### Détail des mesures intrinsèques (ns)

| Opération | Build | Version | Minimum | Moyenne | Médiane | Maximum | Allocation octets |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| G2.Dma.2048.Bytes | Debug | Baseline | 19429,970 | 19831,434 | 19711,240 | 20707,615 | 368 |
| G2.Dma.2048.Bytes | Debug | Current | 14528,050 | 14709,174 | 14689,895 | 14909,615 | 0 |
| Interrupt.Raise.Cancel | Debug | Baseline | 667,492 | 676,322 | 675,991 | 685,314 | 0 |
| Interrupt.Raise.Cancel | Debug | Current | 523,244 | 563,169 | 547,475 | 631,315 | 0 |
| G2.Dma.2048.Bytes | Release | Baseline | 2679,600 | 2779,550 | 2719,225 | 3051,540 | 0 |
| G2.Dma.2048.Bytes | Release | Current | 2684,315 | 2761,914 | 2775,720 | 2851,370 | 0 |
| Interrupt.Raise.Cancel | Release | Baseline | 30,858 | 33,172 | 31,332 | 40,458 | 0 |
| Interrupt.Raise.Cancel | Release | Current | 30,459 | 31,334 | 30,926 | 32,390 | 0 |

### Tous les passages Taxi 2

| Build | SH-4 | Passage | FPS |
| --- | --- | --- | ---: |
| Debug | Dynarec | Baseline.A1 | 26,742 |
| Debug | Dynarec | Baseline.A2 | 27,435 |
| Debug | Dynarec | Current.B1 | 27,056 |
| Debug | Dynarec | Current.B2 | 26,819 |
| Debug | Interpreter | Baseline.A1 | 5,222 |
| Debug | Interpreter | Baseline.A2 | 5,602 |
| Debug | Interpreter | Current.B1 | 5,583 |
| Debug | Interpreter | Current.B2 | 5,307 |
| Release | Dynarec | Baseline.A1 | 57,685 |
| Release | Dynarec | Baseline.A2 | 77,083 |
| Release | Dynarec | Current.B1 | 59,652 |
| Release | Dynarec | Current.B2 | 78,502 |
| Release | Interpreter | Baseline.A1 | 39,639 |
| Release | Interpreter | Baseline.A2 | 39,499 |
| Release | Interpreter | Current.B1 | 39,110 |
| Release | Interpreter | Current.B2 | 40,382 |

### Identité des assemblies

- Taxi Debug, Current : `B7F5B36BEBE797EEF185E452EB28B1846885BC035DB91F42B7BA9DF855CC3EC0`.
- Taxi Debug, Baseline : `DFE5C79D32BFBBBF7E0502AA6600870417410C5F0184C60151DDF1F1152C7081`.
- Taxi Release, Baseline : `06D5584BED0B1135CC9082387803DA8A549F0A0EB53AA52BD391E1EFE573A12A`.
- Taxi Release, Current : `C65ABCE7F287B88422D6E14796A7B67351372033BF0D520711BC994838B6CEB9`.
- Version finale Debug, après classification PVR : `2C3A16B9ECC596061AB67EE194D6B40213728656DE62A890185C1F3F6C1F96E9`.
- Version finale Release, après classification PVR : `94956486EA496D19B9E5E59BCD34D0A69B05FCF0D7B8F5AC1A3A8083378C2360`.

### Nettoyage du lot

- [x] Déplacer `artifacts/Tests_Machines/Sega/Dreamcast/Results/Dreamcast.Taxi2.Holly.Current.B2.Release.Dynarec.json.png` vers `Captures/Dreamcast.Taxi2.Holly.Current.Release.Dynarec.png` : conserver une preuve native de la scène vérifiée.
- [x] Supprimer les fichiers temporaires créés dans `artifacts/Tests_Chips/Controllers/Sega/Holly/{Baseline,Current,Benchmarks,Profiling/JIT,Results,Temporary}` et les trois fichiers du banc Dreamcast avec leurs `bin/obj`, les JSON/PNG de travail `Dreamcast.Taxi2.Holly.*` et la session `Temporary/Holly.Session`, après consolidation. Conserver les dossiers normalisés, les références et les sauvegardes préexistantes.

Nettoyage effectué après consolidation : bancs temporaires, références binaires, archives sources ciblées, désassemblages et résultats bruts supprimés. Dossiers normalisés conservés, manuels et sauvegarde permanente intacts (SHA-256 revérifié). Une capture native utile est conservée sous `artifacts/Tests_Machines/Sega/Dreamcast/Captures/Dreamcast.Taxi2.Holly.Current.Release.Dynarec.png`. Aucun fichier artifacts ajouté à Git et aucune modification du gitignore. Aucun commit créé.

## Revue complémentaire de 1ef7ad32

J'ai récupéré le dernier commit de `osd-support` : [`1ef7ad32`](https://github.com/overthetop78/Retro-Media-Lab/commit/1ef7ad32b93d88178f24c88a65a214a5e1794319?utm_source=chatgpt.com), « Fiabiliser les DMA et optimiser les chemins critiques de Holly ».

Il contient 35 fichiers modifiés ou ajoutés.

Les corrections précédentes sont bien présentes dans le code. **Je ne vois aucune raison de reprendre les optimisations déjà validées**, notamment les interruptions, les allocations et le Sort DMA.

En revanche, j'ai encore relevé quelques points fonctionnels à examiner avant de clôturer Holly.

## **1. G2 — redémarrage d'un DMA suspendu**

**À corriger.**

Fichier : `Services/G2/Holly.G2.Dma.Transfer.cs`

La méthode `WriteDmaStart()` utilisée par EXT1, EXT2 et DDEV ne vérifie pas si un DMA est déjà actif, contrairement au canal AICA.

**Code actuel :**

```
if ((data & 1) == 0 || enableReg == 0)
    return;
```

**Code proposé :**

```
if ((data & 1) == 0 ||
    (enableReg & 1) == 0 ||
    (startReg & 1) != 0)
{
    return;
}
```

Cela évite de réinitialiser les compteurs d'un transfert suspendu lors d'une nouvelle écriture dans son registre de démarrage.

La reprise existante dans `WriteSuspend()` remet déjà le registre de démarrage à zéro avant de rappeler `WriteDmaStart()` : elle reste donc compatible.

Ajouter les tests pour les trois canaux EXT1, EXT2 et DDEV.

## **2. G1 — traces Debug encore présentes**

**À optimiser si le gain est mesurable.**

Fichier : `Services/G1/Holly.G1.Dma.Transfer.cs`

Les traces courantes de G1 n'ont pas bénéficié du même traitement que G2, Maple et PVR.

**Code actuel :**

```
Debug.WriteLine(string.Format(
    StartTransfer,
    _holly.SB_GDSTAR,
    _holly.SB_GDLEN,
    Device?.CurrentReadFad));
```

**Nouveau code :**

```
#if HOLLY_DMA_TRACE
Debug.WriteLine(string.Format(
    StartTransfer,
    _holly.SB_GDSTAR,
    _holly.SB_GDLEN,
    Device?.CurrentReadFad));
#endif
```

Même traitement pour :

```
#if HOLLY_DMA_TRACE
Debug.WriteLine(AbortedTransfer);
#endif
```

Mesurer les allocations et le coût intrinsèque d'un démarrage G1 avant/après. Conserver les diagnostics d'erreurs.

## **3. Maple — incohérence avec le mode STRICT_MODE**

**À corriger.**

Fichier : `Services/Maple/Holly.Maple.Dma.Transfer.cs`

La documentation indique que la protection MDAPRO concerne les réponses et non la table des commandes. Pourtant, il reste :

```
#if STRICT_MODE
if (!CheckMdapro(header2) ||
    !CheckMdapro(address + (2 + payloadLength)
        * sizeof(uint) - 1))
```

La seconde condition contrôle encore la table des commandes.

**Correction proposée :**

```
#if STRICT_MODE
if (!CheckMdapro(header2))
```

Il faut également vérifier la cohérence du reste de ce chemin conditionnel avec les contrôles désormais effectués lors de l'écriture des réponses Maple.

Tester avec `STRICT_MODE` activé et désactivé.

## **4. Fonctionnalités encore incomplètes**

Il reste des approximations, dont plusieurs sont déjà documentées.

| Fonctionnalité                  | État                                 | Priorité  |
| ------------------------------- | ------------------------------------ | --------- |
| G1 DMA inverse                  | Non implémenté                       | Faible    |
| G2 suspension pendant une copie | Copie atomique                       | Faible    |
| G2 déclenchements matériels     | À compléter                          | À étudier |
| G2 EXT1/EXT2/DDEV               | Fin immédiate                        | Faible    |
| PVR DMA                         | Copie atomique                       | Faible    |
| Sort DMA                        | Détection des cycles sans allocation | Correct   |
| Interruptions réentrantes       | Corrigées                            | Terminé   |
| Isolation des instances         | Validée                              | Terminé   |
| Contextes                       | Compatibilité conservée              | Terminé   |

Je ne recommande pas d'inventer une temporisation ou de complexifier les transferts pour traiter les approximations matérielles dont le comportement exact n'est pas établi.

## **5. Bilan des performances**

Réduction du coût intrinsèque

G2 Debug

−25,47 %

IRQ Debug

−19,01 %

Sort Debug

−10,12 %

Sort Release

−15,20 %

Allocations G2 Debug

# **368 → 0 octet**

| Taxi 2               | Avant | Après | Gain    |
| -------------------- | ----- | ----- | ------- |
| Debug interpréteur   | 5,41  | 5,45  | +0,74 % |
| Debug dynarec        | 27,09 | 26,94 | −0,55 % |
| Release interpréteur | 39,57 | 39,75 | +0,45 % |
| Release dynarec      | 67,38 | 69,08 | +2,52 % |

## **Verdict**

**Holly est suffisamment aboutie pour clôturer son chantier après les trois petites corrections ci-dessus.**

Inutile de consacrer davantage de temps à chercher des gains hypothétiques. L'architecture est bonne, les performances sont satisfaisantes et les principales corrections fonctionnelles sont présentes.

Faire les tests ciblés Debug/Release, mesurer uniquement les traces G1, puis passer à la puce suivante.

Sources : [dernier commit](https://github.com/overthetop78/Retro-Media-Lab/commit/1ef7ad32b93d88178f24c88a65a214a5e1794319?utm_source=chatgpt.com) · [documentation de l'audit](https://github.com/overthetop78/Retro-Media-Lab/blob/1ef7ad32b93d88178f24c88a65a214a5e1794319/docs/chips/Controllers/Sega/Holly/Holly.Dma.Audit.md?utm_source=chatgpt.com).

Les corrections proposées reposent sur la lecture du code et de sa documentation. Je ne les ai ni compilées ni mesurées. Aucun fichier modifié.

### Plan du complément

- [x] 1. Empêcher le redémarrage G2 actif.
  - [x] Modifier `Services/G2/Holly.G2.Dma.Transfer.cs` : vérifier les bits enable et start avant toute remise à zéro des compteurs.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/Holly/Holly.G2.Dma.Tests.cs` : contrôler EXT1, EXT2 et DDEV suspendus puis repris sans nouvelle copie.
- [x] 2. Mesurer puis conditionner les traces G1.
  - [x] Créer les fichiers temporaires `artifacts/Tests_Chips/Controllers/Sega/Holly/Benchmarks/Holly.G1.Benchmark.csproj`, `Holly.G1.Benchmark.cs` et `Holly.G1.Context.cs` : mesurer cinq passages après chauffe, temps et allocations par démarrage, avant/après Debug/Release, ressources libérées.
  - [x] Modifier `Services/G1/Holly.G1.Dma.Transfer.cs` : placer les deux traces courantes sous HOLLY_DMA_TRACE et conserver les erreurs ; retenir uniquement si bénéfice mesuré.
- [x] 3. Harmoniser Maple STRICT_MODE.
  - [x] Modifier `Services/Maple/Holly.Maple.Dma.Transfer.cs` : retirer le contrôle MDAPRO de la table et confronter le contrôle conditionnel de réponse au contrôle commun existant.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/Holly/Holly.Maple.Dma.Tests.cs` : vérifier une table hors plage MDAPRO avec une réponse protégée valide, dans les deux modes.
- [x] 4. Validation finale et nettoyage.
  - [x] Compléter ce document avec les tests ciblés Debug/Release, STRICT_MODE activé/désactivé, et les mesures G1 uniquement ; conserver les résultats précédents sans relancer Taxi 2.
  - [x] Supprimer les trois sources temporaires du banc et leurs bin/obj après consolidation, en conservant les dossiers normalisés et les références.

- [x] Valider STRICT_MODE sans écraser les binaires normaux.
  - [x] Créer les binaires ciblés sous `artifacts/Tests_Chips/Controllers/Sega/Holly/Temporary/Strict/Debug` et `Strict/Release` avec STRICT_MODE et les symboles DEBUG/TRACE appropriés ; consigner les résultats dans ce document.
  - [x] Supprimer `artifacts/Tests_Chips/Controllers/Sega/Holly/Temporary/Strict` après validation et consolidation.

### Résultat du complément

Les trois modifications ciblées sont appliquées. EXT1, EXT2 et DDEV ignorent un nouveau démarrage pendant leur suspension : le test marque les compteurs pour détecter une réinitialisation indue, reprend le transfert et vérifie que les données ne sont pas recopiées à la seconde reprise. Les traces courantes G1 sont conditionnées par HOLLY_DMA_TRACE, diagnostics conservés. En STRICT_MODE, MDAPRO ne contrôle plus la fin de la table des commandes ; les contrôles de réponse restent cohérents avec la vérification complète du début et de la fin de réponse dans Schedule, commune aux deux modes avant écriture.

28 tests ciblés réussis par configuration : Debug normal, Release normal, Debug STRICT_MODE, Release STRICT_MODE. Les builds stricts emploient DEBUG/TRACE en Debug, TRACE en Release, et des répertoires de sortie distincts des binaires normaux. Quatre nouveaux cas permanents : trois canaux G2 et une table Maple hors protection avec une réponse valide. Aucun test machine ni ancien benchmark relancé.

Mesure G1 autonome : cinq échantillons de 500 000 opérations après chauffe équivalente, tiering désactivé, même fixture avant/après. Le port est en FastLoad (échéance 512 cycles), sans lecteur attaché ni transfert de données : on mesure le démarrage et la demande au scheduler, ou son annulation, avec remise du flag actif avant chaque opération. Ces chiffres ne mesurent ni une lecture disque ni les FPS.

| Opération | Build | Avant ns médiane | Après ns médiane | Réduction du coût | Allocation avant → après |
| --- | --- | ---: | ---: | ---: | --- |
| G1.Start | Debug | 4264,573 | 164,298 | 96,15 % | 272 → 0 octets |
| G1.Abort | Debug | 3917,669 | 115,234 | 97,06 % | 56 → 0 octets |
| G1.Start | Release | 20,487 | 20,612 | -0,61 % | 0 → 0 octets |
| G1.Abort | Release | 17,256 | 19,318 | -11,95 % | 0 → 0 octets |

Le bénéfice Debug est net et les allocations sont supprimées. En Release, Debug.WriteLine est déjà élidé par le compilateur via Conditional(DEBUG) : aucun gain attribué aux traces. Les écarts bruts Release sont conservés dans le tableau, sans les transformer en optimisation démontrée ni lancer une nouvelle campagne pour quelques nanosecondes. Les résultats G2, IRQ, Sort et Taxi 2 du lot précédent restent acquis. Aucune approximation matérielle supplémentaire introduite, aucun nouveau commit.

| Opération | Build | Version | Minimum ns | Moyenne ns | Médiane ns | Maximum ns |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| G1.Start | Debug | Before | 4225,216 | 4284,773 | 4264,573 | 4357,913 |
| G1.Abort | Debug | Before | 3900,044 | 3916,371 | 3917,669 | 3942,605 |
| G1.Start | Debug | After | 163,307 | 165,102 | 164,298 | 169,558 |
| G1.Abort | Debug | After | 111,310 | 126,285 | 115,234 | 168,336 |
| G1.Start | Release | Before | 19,993 | 20,801 | 20,487 | 21,649 |
| G1.Abort | Release | Before | 17,095 | 17,238 | 17,256 | 17,473 |
| G1.Start | Release | After | 20,168 | 20,864 | 20,612 | 21,980 |
| G1.Abort | Release | After | 17,456 | 19,689 | 19,318 | 22,379 |

- [x] Supprimer `artifacts/Tests_Chips/Controllers/Sega/Holly/Results/Holly.G1.{Before,After}.{Debug,Release}.json` après consolidation des mesures ci-dessus.

Nettoyage effectué : sources et binaires temporaires du banc, sorties STRICT_MODE et JSON bruts supprimés après consolidation. Sauvegardes, références et captures précédentes conservées. Aucun artifact ajouté à Git.
