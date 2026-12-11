# Complément BBA à traiter après les secteurs optiques

Exécuté après clôture du lot EDC/ECC courant, dans l’ordre demandé. Les points 5 et 6 de la demande sont des réserves/conservations, pas une autorisation d’inventer le cycle EEPROM ou de modifier DMA/CPU.

## Plan d'exécution après clôture du lot optique

- [x] 1. Références ciblées
  - [x] Créer `artifacts/bba-lot4/Bba.Checks.csproj`, `Bba.Checks.cs` et copies temporaires `Baseline.Bba.*.cs`, `Baseline.Gaps.*.cs`, `Baseline.Pci.cs` : sources avant modification, comparaison de la file RX sous producteur concurrent, contrôles des trames/IRQ/sauvegardes et mesures des chemins GAPS/PCI affectés ; fermer les périphériques et joindre le thread dans finally.
- [x] 2. Traces RTL8139
  - [x] Modifier `src/RetroMediaLab.Chips/Network/Realtek/RTL8139/Services/Registers/Rtl8139.Register.Write.Byte.cs` : utiliser Log conditionnel et supprimer l'import Diagnostics ; contrôler les autres appels directs de RTL8139 sans changer le Log central.
- [x] 3. File RX sans perte des buffers
  - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Hardware/Bba/Services/Bba.Network.Receive.cs` et `Bba.Timing.cs` : 64 cases conservées, masque de capacité, copie stackalloc hors callback sous verrou puis livraison hors verrou ; génération/reset et format V63 conservés.
- [x] 4. Écritures GAPS
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Sega/GAPS/Services/Bus/Gaps.Bus.Write.cs` : préparer le tampon seulement pour les registres du pont ; enlever les traces Debug systématiques et ignorer les écritures RTL lorsque le périphérique est détaché, comme demandé.
- [x] 5. Écritures PCI
  - [x] Modifier `src/RetroMediaLab.Chips/Network/Realtek/RTL8139/Services/Pci/Rtl8139.Pci.Configuration.cs` : recalculer seulement les BAR recouverts par l'écriture, conserver masques et W1C.
- [x] 6. Réserves conservées
  - [x] Modifier ce document : EEPROM BUSY/READY différée faute de référence HIT-0400 précise ; ne modifier ni DMA GAPS, ni TX, timer, format V63 ou CPU.
- [x] 7. Validation et clôture
  - [x] Créer `artifacts/bba-lot4-results/bench-*.json` et journaux Debug/Release : mesures avant/après, RX concurrent et séquentiel, allocations, identité des trames/registres/IRQ/états, capacité/ordre, callbacks réentrants et restauration.
  - [x] Créer `artifacts/bba-lot4-results/existing-*.log` : exécuter uniquement les tests existants `PciWritesReachTheDeviceAndRespectIdentityAndBarMasks` et `CpuMemoryAndDmaShareWrappingAndOffset`, Debug/Release ; compiler SegaEmu affecté, sans campagne machine.
  - [x] Modifier ce document : bilan chiffré, limites et décisions réellement livrées.
  - [x] Supprimer `artifacts/bba-lot4` après conservation des preuves, sans supprimer les anciens rapports.

## Demande utilisateur conservée

# **Audit BBA / GAPS / RTL8139**

Toujours sur le [commit `9f5e0ec5`](https://github.com/overthetop78/Retro-Media-Lab/commit/9f5e0ec5c686e6e2a14eb20f39a0ab31118e7ecc?utm_source=chatgpt.com).

J'ai examiné les nouveaux chemins PCI, EEPROM, timer, transmission réseau, réception et sérialisation.

## **1. RTL8139 — Trace Debug non conditionnelle**

**Fichier :**

`src/RetroMediaLab.Chips/Network/Realtek/RTL8139/Services/Registers/Rtl8139.Register.Write.Byte.cs`

La classe dispose déjà d'une méthode de journalisation conditionnelle :

```
[Conditional("DEBUG_RTL8139")]
private static void Log(string message)
    => Debug.WriteLine(message);
```

Mais `WriteByte()` ne l'utilise pas systématiquement.

**Code actuel :**

```
default:
    Debug.WriteLine(
        $"not implemented write(b) addr=0x{address:x} val=0x{value:x2}");
    break;
```

**Nouveau code :**

```
default:
    Log(
        $"not implemented write(b) addr=0x{address:x} val=0x{value:x2}");
    break;
```

Supprimer ensuite :

```
using System.Diagnostics;
```

Cela évite la construction de chaînes et les appels de diagnostic en Debug lorsque `DEBUG_RTL8139` n'est pas activé.

Il faut appliquer cette règle aux autres fichiers RTL8139 qui appelleraient directement `Debug.WriteLine()`.

## **2. BBA — Allocation résiduelle pendant la réception**

**Fichiers :**

```
Hardware/Bba/Services/
├── Bba.Network.Receive.cs
└── Bba.Timing.cs
```

La nouvelle file RX réutilise bien ses tampons, mais le mécanisme présente encore une faiblesse.

Dans `DeliverReceive()` :

```
packet = _rxBuffers[slot]!;
_rxBuffers[slot] = null;
```

Puis, après livraison :

```
if (generation == _rxGeneration &&
    _rxBuffers[slot] is null)
{
    _rxBuffers[slot] = packet;
}
```

Si le producteur réseau réutilise cette case avant la fin du callback, il alloue un nouveau tableau de 1 514 octets et l'ancien tampon est abandonné.

Le chemin RX n'est donc pas garanti sans allocation en situation concurrente.

La solution consiste à utiliser une file de 64 tampons permanents et un tampon de livraison indépendant. Cela ajoute une copie, mais évite la perte des tampons lors de la réutilisation concurrente des cases.

### **Remplacer intégralement&#x20;**`Bba.Network.Receive.cs`

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu
    .Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba
{
    private readonly object RxLock = new();

    private readonly byte[]?[] _rxBuffers =
        new byte[RxQueueMax][];

    private readonly int[] _rxLengths =
        new int[RxQueueMax];

    private int _rxHead;
    private int _rxCount;
    private uint _rxGeneration;
    private bool _rxPending;
    private int _rxSchedulerId = -1;

    private void ClearReceive(bool releaseBuffers = false)
    {
        lock (RxLock)
        {
            _rxGeneration++;
            _rxHead = 0;
            _rxCount = 0;

            if (releaseBuffers)
                Array.Clear(_rxBuffers);

            Volatile.Write(ref _rxPending, false);
        }
    }

    public int ReceiveFrame(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < 6 ||
            packet.Length > MaxEthernetFrameSize)
        {
            return 0;
        }

        lock (RxLock)
        {
            if (_rxCount >= RxQueueMax)
                return 0;

            int slot =
                (_rxHead + _rxCount) & (RxQueueMax - 1);

            byte[] buffer = _rxBuffers[slot] ??=
                new byte[MaxEthernetFrameSize];

            packet.CopyTo(buffer);

            _rxLengths[slot] = packet.Length;
            _rxCount++;

            Volatile.Write(ref _rxPending, true);
        }

        return 1;
    }
}
```

### **Remplacer&#x20;**`DeliverReceive()`**&#x20;dans&#x20;**`Bba.Timing.cs`

```
private int DeliverReceive(
    int tag,
    int cycles,
    int jitter,
    nint argument)
{
    if (!Volatile.Read(ref _rxPending) ||
        _device is not { } device)
    {
        return RxPollCycles;
    }

    Span<byte> packet =
        stackalloc byte[MaxEthernetFrameSize];

    while (device.CanReceive())
    {
        int length;
        uint generation;

        lock (RxLock)
        {
            if (_rxCount == 0)
                break;

            int slot = _rxHead;

            length = _rxLengths[slot];
            generation = _rxGeneration;

            _rxBuffers[slot]!
                .AsSpan(0, length)
                .CopyTo(packet);

            _rxHead =
                (_rxHead + 1) & (RxQueueMax - 1);

            _rxCount--;

            Volatile.Write(
                ref _rxPending,
                _rxCount != 0);
        }

        device.Receive(packet[..length]);

        if (generation != _rxGeneration ||
            !ReferenceEquals(device, _device))
        {
            break;
        }
    }

    return RxPollCycles;
}
```

Cette version conserve :

- La capacité de 64 trames.
- L'ordre FIFO.
- L'appel au RTL8139 hors verrou.
- La protection contre les resets réentrants.
- La compatibilité avec la sérialisation actuelle.

Les tampons sont toujours alloués lors de leur première utilisation, mais ne sont plus abandonnés durant la livraison.

Le masque `& (RxQueueMax - 1)` suppose impérativement une capacité puissance de deux, ce qui est actuellement le cas.

**Optimisation à mesurer :** la copie supplémentaire peut pénaliser le Release. Il faut comparer les deux versions sous charge concurrente, pas uniquement avec une file RX alimentée séquentiellement.

## **3. GAPS — Travail inutile sur le chemin d'écriture RAM**

**Fichier :**

`src/RetroMediaLab.Chips/Controllers/Sega/GAPS/Services/Bus/Gaps.Bus.Write.cs`

Le code prépare systématiquement un tampon de quatre octets avant même de déterminer si l'accès concerne la RAM, le PCI ou les registres du RTL8139.

Seules les écritures des registres du pont GAPS utilisent effectivement ce tampon.

### **Nouveau code complet de&#x20;**`WriteMem()`

```
public void WriteMem(
    uint address,
    uint data,
    uint size)
{
    if ((address & GapsRamBaseMask) == GapsRamBase)
    {
        WriteMemory(address, data, size);
        return;
    }

    switch (address & 0xFFFF00)
    {
        case GapsBridge:
        case GapsBridge + 0x100:
        {
            address &= GapsBridgeSize - 1;

            Span<byte> bytes = stackalloc byte[4];

            BinaryPrimitives.WriteUInt32LittleEndian(
                bytes, data);

            bytes[..(int)size].CopyTo(
                Registers.AsSpan((int)address));

            switch (address)
            {
                case GapsInterruptEnable:
                    SetInterrupt();
                    break;

                case GapsReset:
                    if ((data & 1) != 0)
                    {
                        Trace.TraceInformation(
                            "BBA: GAPS reset");

                        _resetDevice();
                    }
                    break;

                case GapsDmaOffset:
                    _dmaOffset = data & GapsRamMask;
                    break;
            }

            break;
        }

        case GapsPciConfig:
            _device?.WritePciConfiguration(
                address & (GapsPciConfigSize - 1),
                data,
                size);
            break;

        case GapsRtlRegisters:
            _device?.WritePort(
                address & (GapsRtlRegistersSize - 1),
                data,
                size);
            break;

        default:
            Trace.TraceInformation(
                $"bba_WriteMem<{size}> address " +
                $"{address:x} unknown (data {data:x})");
            break;
    }
}
```

J'ai également supprimé les traces Debug systématiques et remplacé `_device!` par `_device?` pour éviter un plantage lorsque le périphérique est détaché. Ignorer ces écritures en l'absence du périphérique constitue un choix de robustesse logicielle, pas un comportement matériel démontré.

## **4. RTL8139 — Optimiser les écritures PCI**

**Fichier :**

`Network/Realtek/RTL8139/Services/Pci/Rtl8139.Pci.Configuration.cs`

La méthode `WritePciConfiguration()` parcourt systématiquement les deux BAR, même lorsque l'écriture concerne uniquement le registre de commande ou le statut PCI.

Il faut limiter leur recalcul aux écritures qui les concernent.

### **Nouveau code complet**

```
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    public void WritePciConfiguration(
        uint address,
        uint value,
        uint size)
    {
        if (size is not (1 or 2 or 4) ||
            address > 256u - size)
        {
            throw new ArgumentOutOfRangeException(
                nameof(address));
        }

        var pci = _state.Pci;
        uint end = address + size;

        for (int i = 0; i < size; i++)
        {
            int index = (int)address + i;

            byte data = (byte)(value >> (i * 8));
            byte mask = pci.WriteMask[index];

            if (index == 5 && (_state.Config3 & 1) != 0)
                mask |= 2;

            byte updated = (byte)(
                (pci.Config[index] & ~mask) |
                (data & mask));

            if (index == 7)
                updated &= (byte)~(data & 0xF9);

            pci.Config[index] = updated;
        }

        if (address < 0x14 && end > 0x10)
        {
            uint stored =
                BinaryPrimitives.ReadUInt32LittleEndian(
                    pci.Config.AsSpan(0x10, 4));

            pci.Regions[0].Address =
                stored & 0xFFFFFFFCu;
        }

        if (address < 0x18 && end > 0x14)
        {
            uint stored =
                BinaryPrimitives.ReadUInt32LittleEndian(
                    pci.Config.AsSpan(0x14, 4));

            pci.Regions[1].Address =
                stored & 0xFFFFFFF0u;
        }
    }
}
```

Cela conserve les masques PCI existants. Le gain sera probablement faible, car ces écritures sont relativement peu fréquentes.

## **5. RTL8139 — EEPROM encore incomplète matériellement**

**Fichiers concernés :**

```
RTL8139/
├── Contracts/
│   └── Rtl8139.Eeprom.State.cs
└── Services/
    ├── Eeprom/
    │   ├── Rtl8139.Eeprom.Clock.cs
    │   └── Rtl8139.Eeprom.Command.cs
    └── State/
        ├── Rtl8139.Context.Capture.cs
        └── Rtl8139.Context.Restore.cs
```

Les opérations WRITE, ERASE, WRAL et ERAL modifient immédiatement le contenu de l'EEPROM.

Or, la documentation Microchip distingue notamment :

- Le déclenchement de la programmation.
- La phase BUSY.
- Le retour à l'état READY.
- Les différences entre les variantes 93C46 et 93LC46.&#x20;

  [image](https://www.google.com/s2/favicons?domain=https://ww1.microchip.com\&sz=32)

  ww1.microchip.com+1



Je ne modifierais pas encore cette partie sans identifier précisément la référence EEPROM montée sur le HIT-0400. Il ne faut pas inventer des temporisations ou appliquer celles d'une variante différente.

## **6. Ce qu'il faut conserver**

Les éléments suivants ne nécessitent pas de nouvelle optimisation immédiate d'après les chemins examinés :

| Élément               | Décision                 |
| --------------------- | ------------------------ |
| GAPS DMA Read         | Conserver                |
| GAPS DMA Write        | Conserver                |
| Chemins DMA Wrapped   | Conserver                |
| RTL8139 TX stackalloc | Conserver                |
| Timer déterministe    | Conserver provisoirement |
| Sérialisation RX V63  | Conserver                |
| SH-4                  | Ne pas modifier          |
| SH-2                  | Ne pas modifier          |

## **7. Mesures avant/après à réaliser**

Les références du dernier commit sont :

| Opération      | Debug         | Release    |
| -------------- | ------------- | ---------- |
| GAPS DMA Read  | 24,087 ns     | 3,302 ns   |
| GAPS DMA Write | 22,658 ns     | 3,297 ns   |
| RTL8139 TX     | 10 073,410 ns | 41,847 ns  |
| BBA RX         | 10 392,433 ns | 105,494 ns |
| Allocations RX | 383,78 o      | 0 o        |

Mesurer les nouveaux chemins séparément, avec comparaison des trames, registres, interruptions et états sauvegardés.

**Le chantier n'est pas encore totalement finalisé.** Les corrections ci-dessus proviennent des sources réellement consultées, mais le nouveau code n'a pas été compilé ni benchmarké. L'audit exhaustif des registres matériels, du Modem et de l'ensemble des comportements PCI reste incomplet.

## Bilan réalisé

### Code livré

- RTL8139 : seul appel direct résiduel hors Log central remplacé par le Log conditionnel dans WriteByte. Aucun changement du décodage des registres.
- BBA : les 64 buffers paresseux restent attachés à leur case ; la livraison utilise un stackalloc de 1514 octets copié sous verrou puis transmis au RTL hors verrou. La capacité est toujours 64 (puissance de deux), l'ordre FIFO et le contrôle de génération sont conservés. Le format de sauvegarde V63 est inchangé.
- GAPS : préparation du mot uniquement sur le chemin des registres du pont ; traces Debug systématiques retirées ; écriture RTL détachée ignorée, choix de robustesse demandé et non preuve matérielle.
- PCI : tests directs de recouvrement des BAR 0/1 à 0x10/0x14, masques et statut W1C conservés.
- EEPROM : aucune modification BUSY/READY ni temporisation inventée. Référence exacte de l'EEPROM HIT-0400 toujours nécessaire avant ce travail. DMA Read/Write/Wrapped, TX, timer et CPU inchangés.

### Mesures appariées

Sources du commit 9f5e0ec5 conservées dans le seul banc temporaire : BBA et GAPS complets, ancienne méthode PCI avec son état explicite et GetPciBar inchangé. Le microbenchmark PCI compare donc un ancien corps de méthode statique à la méthode d'instance livrée ; les écarts de quelques ns ne doivent pas être surinterprétés. Six passages alternés par version, chauffe préalable, tiering désactivé de façon identique ; aucun benchmark machine.

| Chemin | Debug avant → après (ns) | Gain | Release avant → après (ns) | Gain |
| --- | ---: | ---: | ---: | ---: |
| GAPS-RAM-write | 72,90 → 60,83 | 16,56 % | 7,78 → 7,56 | 2,86 % |
| GAPS-register-write | 8 103,82 → 36,47 | 99,55 % | 7,83 → 7,70 | 1,66 % |
| PCI-command-write | 36,45 → 35,10 | 3,73 % | 6,35 → 5,70 | 10,22 % |
| PCI-BAR-write | 82,75 → 49,71 | 39,93 % | 8,87 → 8,66 | 2,26 % |
| RX-sequential | 789,06 → 790,62 | -0,20 % | 429,69 → 428,12 | 0,36 % |
| RX-concurrent | 12 982,38 → 12 599,65 | 2,95 % | 10 943,14 → 8 262,33 | 24,50 % |

GAPS/PCI : ns par écriture ; RX : ns par trame. Les minima/maxima sont conservés dans les JSON. La quasi-égalité RX séquentielle et les petits écarts Release GAPS/PCI ne démontrent pas un gain significatif. Le gain Debug des registres GAPS provient essentiellement du retrait de la trace non conditionnelle, pas d'un changement du bus matériel.

Le banc RX concurrent comporte 64 trames initiales et 512 réinjections par un producteur distinct, volontairement synchronisées pendant le callback IRQ de livraison. Chaque trame fait 1514 octets. Il inclut la synchronisation entre threads, les contrôles du contenu et l'acquittement des IRQ ; ce n'est pas le coût intrinsèque de ReceiveFrame seul ni un protocole comparable aux anciennes références à ~105 ns. Les plages concurrentes se chevauchent largement : aucune accélération universelle du réseau n'est affirmée.

Allocations RX après chauffe des 64 cases :

| Scénario | Debug o/trame avant → après | Release o/trame avant → après |
| --- | ---: | ---: |
| RX-sequential | 0,00 → 0,00 | 0,00 → 0,00 |
| RX-concurrent | 1 372,71 → 0,26 | 1 372,71 → 0,26 |

Le compteur RX additionne les allocations du consommateur et du producteur, démarrage du producteur compris. Le nouveau banc mesure encore environ 152 octets sur l'ensemble des 576 trames ; cette valeur n'est ni soustraite ni présentée comme zéro. Les tableaux RX ne sont plus détachés de leur case durant les callbacks : la réallocation de 1514 octets constatée dans l'ancien chemin concurrent est supprimée. Les premières utilisations et Term(releaseBuffers) peuvent toujours allouer/libérer les 64 tableaux comme prévu.

### Vérifications et limites

- 764 recouvrements PCI de taille 1/2/4 : configuration et adresses des deux BAR identiques à l'ancienne méthode ; contrôle RAM GAPS et état sérialisé identiques, écriture détachée sans exception.
- Capacité 64, rejet des trames hors bornes et du 65e élément, sauvegarde de la file pleine identique avant/après, restauration exacte et lecture complète du flux.
- Reset depuis le callback IRQ : une livraison puis arrêt de l'ancienne continuation, aucune reprise de la file abandonnée.
- Réception séquentielle : 64 trames et 64 IRQ ; réception concurrente : 576 trames et 576 IRQ. Le contenu complet de chaque trame est comparé dans l'ordre FIFO. Les empreintes de l'état final sérialisé sont identiques avant/après et entre passages.
- Les threads producteurs sont arrêtés et joints dans finally, les événements sont fermés et Term libère le périphérique. Aucun socket ou service réseau extérieur n'est lancé.
- Les deux tests existants PciWritesReachTheDeviceAndRespectIdentityAndBarMasks et CpuMemoryAndDmaShareWrappingAndOffset passent en Debug et Release ; ils contrôlent notamment masques PCI/W1C et cohérence RAM CPU/DMA. Aucun test CRC, EEPROM, timer ou campagne complète déjà acquise n'est relancé.
- Compilations ciblées SegaEmu Debug/Release réussies via le banc. Aucun FPS, image ou PCM n'est mesuré dans ce lot réseau synthétique ; aucune identité d'image/PCM de machine n'est revendiquée.

Le premier essai du banc échouait car sa fixture n'avait pas effectué le reset logiciel du RTL avant de l'activer : ClockEnabled restait à zéro. L'invocation de préparation a été corrigée en réutilisant la séquence des tests existants, sans modification de production ni affaiblissement de l'assertion. Le processus du banc ayant conservé son handle après l'exception non interceptée a été arrêté après vérification de son chemin ; le banc intercepte ensuite ses erreurs et garde le nettoyage dans finally.

Rapports et journaux : `artifacts/bba-lot4-results/bench-Debug.json`, `bench-Release.json`, `existing-Debug.log`, `existing-Release.log`. Pas de commit. Les réserves matérielles EEPROM et le caractère non exhaustif de l'audit Modem/PCI restent explicites.

Banc temporaire supprimé après conservation des preuves ; aucun processus du banc ni testhost restant au contrôle final. Aucun test ni build relancé après nettoyage.
