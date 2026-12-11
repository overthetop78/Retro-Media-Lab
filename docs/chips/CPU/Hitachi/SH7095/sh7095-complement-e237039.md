Le dernier commit accessible est toujours `e237039`. Les corrections plus récentes du pseudo-LRU ne sont donc pas encore vérifiables sur GitHub.

Voici les **compléments à la dernière revue**, sans reprendre les optimisations déjà transmises à Codex ni lancer l'audit du SH-2 générique.

## **1. Memory — Décodage matériel des régions**

Le point précédent identifiait le problème sans fournir de véritable remplacement.

**Créer :**

- `Enums/Sh7095.Memory.Area.cs`
- `Services/Memory/Sh7095.Memory.Decode.cs`

### **Sh7095.Memory.Area.cs**

```
namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

internal enum Sh7095MemoryArea : byte
{
    Cached,
    CacheThrough,
    AssociativePurge,
    AddressArray,
    DataArray,
    SdramMode,
    InternalRegisters,
    Reserved
}
```

### **Sh7095.Memory.Decode.cs**

```
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Sh7095MemoryArea DecodeArea(uint address)
    {
        if (address < 0x08000000)
            return Sh7095MemoryArea.Cached;

        if (address is >= 0x20000000 and < 0x28000000)
            return Sh7095MemoryArea.CacheThrough;

        if (address is >= 0x40000000 and < 0x48000000)
            return Sh7095MemoryArea.AssociativePurge;

        if (address is >= 0x60000000 and < 0x80000000)
            return Sh7095MemoryArea.AddressArray;

        if (address is >= 0xc0000000 and < 0xc0001000)
            return Sh7095MemoryArea.DataArray;

        if (address is >= 0xffff8000 and < 0xffffc000)
            return Sh7095MemoryArea.SdramMode;

        if (address >= 0xfffffe00)
            return Sh7095MemoryArea.InternalRegisters;

        return Sh7095MemoryArea.Reserved;
    }
}
```

Cette cartographie correspond à la table 7.3 du manuel.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.manualslib.com\&sz=32)

ManualsLib+1



Adapter ensuite :

- `Sh7095.Memory.Read.cs`
- `Sh7095.Memory.Write.cs`
- `Sh7095.Memory.Fetch.cs`
- `Sh7095.Compilation.Mapping.cs`
- `Sh7095.Bus.Cpu.Compilation.cs`
- `Sh7095.Bus.WaitStates.cs`

Les régions réservées ne doivent plus être systématiquement redirigées vers le bus externe. Le traitement des comportements indéterminés doit rester explicite, sans inventer une exception matérielle.

## **2. BSC — Accès aux registres incorrects**

Le BSC possède sept registres accessibles en lecture 16/32 bits, mais uniquement en écriture 32 bits. Le code actuel les traite comme de simples octets dans `_io`.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://retrocdn.net\&sz=32)

retrocdn.net



**Créer :** `Services/BSC/Sh7095.BSC.Register.cs`.

Ajouter un décodage spécifique :

```
private static bool IsBscRegister(uint address)
{
    return address is >= 0xffffffe0 and <= 0xfffffff8
        && (address & 3) == 0;
}
```

Dans `Write32()`, intercepter les registres BSC avant la décomposition en deux écritures 16 bits.

```
if (IsBscRegister(a))
{
    SynchronizePeripherals();
    WriteBscRegister(a, v);
    SchedulePeripheralEvent();
    return;
}
```

Il faut également intercepter les accès 16 bits correspondants dans `Write16()` pour qu'ils ne puissent pas modifier ces registres.

Attention : `WriteBscRegister()` doit appliquer les protections et masques propres à chaque registre. Une simple écriture de `v` dans `_io` ne suffit pas.

## **3. WDT — Bits réservés et protection du débordement**

**Fichier :** `Services/WDT/Sh7095.WDT.cs`

Actuellement :

```
if ((v >> 8) == 0xa5)
    _io[C.WatchdogControlRegister] = (byte)v;
```

Cela permet d'écrire directement dans OVF et dans les bits réservés.

Le manuel indique que les bits 4 et 3 sont toujours à 1 et qu'OVF ne peut être effacé qu'après lecture.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.manualslib.com\&sz=32)

ManualsLib



Ajouter :

```
private bool _watchdogOverflowRead;
```

Lors de la lecture de WTCSR :

```
byte status = _io[C.WatchdogControlRegister];

_watchdogOverflowRead = (status & 0x80) != 0;

return (byte)(status | 0x18);
```

Remplacer `WriteWatchdog()` par :

```
private void WriteWatchdog(ushort value)
{
    byte key = (byte)(value >> 8);
    byte data = (byte)value;

    if (key == 0xa5)
    {
        byte previous = _io[C.WatchdogControlRegister];
        int overflow = previous & 0x80;

        if (_watchdogOverflowRead &&
            (data & 0x80) == 0)
        {
            overflow = 0;
            _watchdogOverflowRead = false;
        }

        _io[C.WatchdogControlRegister] =
            (byte)(overflow | (data & 0x67) | 0x18);
    }
    else if (key == 0x5a)
    {
        _io[0x81] = data;
    }
}
```

Initialiser WTCSR à `0x18` au reset et intégrer le nouvel état au contexte.

Cette correction ne couvre pas encore RSTCSR et le déclenchement du reset matériel.

## **4. INTC — Optimiser également la DIVU**

**Fichier :** `Services/INTC/Sh7095.INTC.cs`

L'optimisation appliquée aux vecteurs DMA peut également être appliquée à DIVU.

Remplacer :

```
if ((_io[0x10b] & 3) == 3)
    Consider(_io[0xe2] >> 4,
        (int)Io32(0x10c));
```

Par :

```
if ((_io[0x10b] & 3) == 3)
    Consider(_io[0xe2] >> 4,
        _io[0x10f]);
```

Puisque `Consider()` ne conserve que les sept bits inférieurs, la lecture 32 bits est inutile.

## **5. Timing — Éviter les lectures DMA 32 bits inutiles**

**Fichier :** `Services/Timing/Sh7095.Timing.Synchronize.cs`

Actuellement :

```
uint dma0 = Io32(0x18c);
uint dma1 = Io32(0x19c);
```

Le contrôle sert à déterminer si l'état des interruptions DMA a changé.

Remplacer par :

```
int dma0 = _io[0x18f] & 6;
int dma1 = _io[0x19f] & 6;
```

Dans la condition finale, remplacer :

```
dma0 != Io32(0x18c) ||
dma1 != Io32(0x19c)
```

Par :

```
dma0 != (_io[0x18f] & 6) ||
dma1 != (_io[0x19f] & 6)
```

Cela évite quatre lectures 32 bits et limite les recalculs d'interruptions aux changements pertinents de TE/IE.

À mesurer séparément en Debug et Release.

## **6. Autonomie — Signaux matériels manquants**

Le manuel confirme notamment l'existence des broches suivantes.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://retrocdn.net\&sz=32)

retrocdn.net



| Broche | Direction     | Fonction             |
| ------ | ------------- | -------------------- |
| FTCI   | Entrée        | Horloge externe FRT  |
| FTI    | Entrée        | Capture FRT          |
| FTOA   | Sortie        | Comparaison A        |
| FTOB   | Sortie        | Comparaison B        |
| WDTOVF | Sortie        | Débordement watchdog |
| RxD    | Entrée        | Réception série      |
| TxD    | Sortie        | Émission série       |
| SCK    | Entrée/sortie | Horloge série        |

Le SH7095 doit exposer ces connexions indépendamment de la machine utilisatrice. Ne pas introduire de référence à SegaEmu.

**Ce complément n'est pas encore exhaustif.** Les sections détaillées du DMAC, du DIVU, du BSC, de l'UBC, du SCI et du FRT nécessitent encore une analyse plus approfondie pour fournir leur code complet. Le PDF original n'a pas pu être ouvert ; seules certaines pages indexées du manuel étaient accessibles.

Les modifications ci-dessus n'ont pas été compilées ni testées. Aucune optimisation supplémentaire du SH-2 générique n'est demandée ici.

## Exécution

Décision utilisateur : conserver provisoirement le comportement existant des accès réservés/indéterminés en l’isolant explicitement, sans nouvelle valeur ni exception. Aucun chantier d’optimisation SH-2 générique.

- [x] 1. Décodage mémoire
  - [x] Créer `Enums/Sh7095.Memory.Area.cs` et `Services/Memory/Sh7095.Memory.Decode.cs` avec le décodage fourni et une conversion de compatibilité explicitement limitée aux anciennes régions réservées/SDRAM mode.
  - [x] Modifier `Sh7095.Memory.Read.cs`, `.Write.cs`, `.Fetch.cs`, `Sh7095.Compilation.Mapping.cs`, `Sh7095.Bus.Cpu.Compilation.cs`, `Sh7095.Bus.WaitStates.cs` et `.Bus.Cpu.Timing.cs` pour utiliser ce décodage sans modifier le traitement indéterminé existant.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/SH7095/Sh7095.Tests.Shared.cs` : vérifier les frontières des régions et consigner validation/mesures ici.
- [x] 2. BSC
  - [x] Créer `Services/BSC/Sh7095.BSC.Register.cs` : clé A55A, masques BCR1/BCR2/WCR/MCR/RTCSR/RTCNT/RTCOR, MASTER en lecture seule et acquittement CMF après lecture ; modifier les accès mémoire et registres pour respecter les largeurs permises.
  - [x] Modifier les fichiers Context/Reset et constantes de contexte pour préserver le suivi de lecture CMF dans les octets libres ; ajouter les contrôles ciblés au fichier de tests existant et consigner les résultats ici.
- [x] 3. WDT
  - [x] Modifier `Services/WDT/Sh7095.WDT.cs`, `Services/Registers/Sh7095.Register.Read.cs`, Reset et Context : bits 4/3 fixés à 1, OVF non inscriptible et effacement après lecture, suivi sérialisé ; tests dans le fichier existant.
- [x] 4. INTC DIVU
  - [x] Modifier `Services/INTC/Sh7095.INTC.cs` : lire le seul octet VCRDIV bas ; contrôler les autres bits du vecteur et mesurer Debug/Release dans le banc temporaire existant, résultats ici.
- [x] 5. Synchronisation DMA
  - [x] Modifier `Services/Timing/Sh7095.Timing.Synchronize.cs` : comparer uniquement les bits TE/IE des deux CHCR ; mesures indépendantes Debug/Release et contrôles IRQ dans les tests existants, résultats ici.
- [ ] 6. Connexions matérielles
  - [ ] Modifier les fichiers FRT/WDT/SCI concernés après lecture des mécanismes existants pour exposer les broches documentées ; inscrire précisément les actions et limites avant implémentation.
- [ ] Validation finale
  - [ ] Compléter ce document avec les validations ciblées, les coûts avant/après et les réserves ; retirer les instruments temporaires ajoutés et conserver les résultats utiles.

### Point 1 — résultat

Table 7.3 du manuel local vérifiée. Le classificateur exact est séparé du sélecteur de compatibilité historique ; les accès réservés et SDRAM mode gardent leurs anciennes routes/alias, selon décision utilisateur. Le premier raccordement classifiant chaque accès ajoutait un surcoût inutile en Debug : retiré au profit du sélecteur historique explicite. 122/122 contrôles Debug (399 ms) avant cette simplification ; données, cycles et contextes identiques dans les bancs avant/après. Aucun changement de code SH-2 générique.

| Build / mode / cas | Avant min/médiane/max ns/écriture | Après | Écart médiane |
|---|---:|---:|---:|
| Debug interpreter 16bit same | 59,692/59,775/60,192 | 62,492/75,433/79,458 | +26.19 % |
| Debug interpreter 16bit change | 61,192/77,325/108,467 | 61,417/68,775/94,333 | -11.06 % |
| Debug interpreter 32bit same | 61,408/61,725/123,133 | 61,675/62,492/65,250 | +1.24 % |
| Debug interpreter 32bit change | 63,133/63,133/63,508 | 63,342/63,642/63,842 | +0.81 % |
| Debug native-x64 16bit same | 236,250/237,308/292,808 | 237,525/239,117/316,100 | +0.76 % |
| Debug native-x64 16bit change | 236,183/237,975/284,758 | 249,517/297,075/341,917 | +24.83 % |
| Debug native-x64 32bit same | 239,983/240,200/282,025 | 239,400/244,208/314,758 | +1.67 % |
| Debug native-x64 32bit change | 241,883/249,092/393,450 | 238,558/239,658/331,767 | -3.79 % |
| Release interpreter 16bit same | 53,917/65,683/138,392 | 53,233/53,525/53,917 | -18.51 % |
| Release interpreter 16bit change | 54,300/57,617/58,583 | 54,517/54,517/55,067 | -5.38 % |
| Release interpreter 32bit same | 54,300/54,317/63,825 | 54,725/58,050/67,925 | +6.87 % |
| Release interpreter 32bit change | 57,058/71,592/94,058 | 56,025/60,500/80,058 | -15.49 % |
| Release native-x64 16bit same | 207,375/211,825/428,033 | 213,783/222,533/299,550 | +5.06 % |
| Release native-x64 16bit change | 213,117/216,425/263,425 | 217,267/248,042/316,692 | +14.61 % |
| Release native-x64 32bit same | 207,575/208,100/270,967 | 208,467/231,342/327,867 | +11.17 % |
| Release native-x64 32bit change | 207,742/239,525/271,225 | 210,092/213,942/462,942 | -10.68 % |

### Point 2 — BSC

Manuel 7.1.4 et 7.2.1–7.2.7 : protection A55A, lectures mot à base+2 et long à base, rejet des écritures byte/word, masques 1FF7/00FC/FFFF/FEFC/0078/00FF/00FF ; bit MASTER préservé et RFSH non actif en esclave. CMF ne peut pas être créé par une écriture et ne s’efface qu’après lecture puis écriture de zéro. Aucun moteur de refresh ou IRQ BSC inventé. 132/132 Debug (396 ms). Contexte 6208 octets, signature 70950003, suivi de lecture CMF à l’octet libre 6145 ; anciennes signatures refusées, comme la politique utilisateur précédente.

### Point 3 — WDT

135/135 Debug (376 ms). WTCSR reset/lecture = 18, écriture logicielle OVF impossible, débordement préservé sans lecture préalable, effacement après lecture puis écriture de zéro, acquittement conservé après sauvegarde/restauration, clés A5/5A et refus de clé incorrecte. L’état de lecture WTCSR occupe l’octet libre 6146 du contexte v3 ; les deux nouveaux booléens sont validés à 0/1. RSTCSR et le déclenchement du reset ne sont pas modifiés.

### Point 4 — DIVU

Coût de UpdateInterrupt avec DIVU active, délégué lié une fois, 100000 appels de chauffe puis 7 × 1000000 appels. Debug min/médiane/max : 44,306/45,950/49,542 → 35,270/37,779/38,768 ns (-17,78 % médiane). Release : 4,562/4,580/7,242 → 4,681/5,287/7,619 ns (+15,44 % médiane, plages recouvrantes : aucun gain Release revendiqué). État SHA256 identique E24BC9186E20D3DBDF0CC7E71F5497F959A3B3AB2A7D4463A6B656663CDC3C41. 3/3 tests Debug (95 ms), octets hauts et bit 7 du vecteur correctement ignorés.

### Extension du point 6 demandée explicitement

SCI complet bit par bit : RxD/TxD/SCK, TDR/TSR et RDR/RSR, modes synchrone/asynchrone, parité, stop, horloges, états intermédiaires sauvegardés ; conserver le raccordement par octets lorsque compatible. Mesurer Debug/Release. Les actions détaillées seront inscrites après analyse des sections 13.2–13.5 du manuel, avant modification des fichiers SCI.

### Point 5 — synchronisation DMA

Banc indépendant du point 4, 100000 appels de chauffe puis 7 × 1000000 synchronisations effectives, horloge avancée d’un cycle à chaque appel. Debug min/médiane/max 143,086/146,179/150,383 → 73,064/77,474/82,511 ns (-47,00 %). Release 15,165/17,179/17,941 → 13,944/14,639/15,790 ns (-14,79 %). État SHA256 identique 2A7C82A57C62F823EDB1E4A93E30A9B172DC2C22348A0967FFCF6179D27C57D4. 64/64 contrôles SH7095 Debug (169 ms), notamment transferts, TE/IE, priorités et requêtes DMA.

### Actions détaillées du point 6

- [x] Broches FRT/WDT
  - [x] Modifier `Services/FRT/Sh7095.FRT.Timing.cs` pour partager la progression par pas avec FTCI ; créer `Services/FRT/Sh7095.FRT.Pins.cs` pour FTCI/FTI et FTOA/FTOB, selon les fronts et niveaux du manuel 11.2/11.4.
  - [x] Modifier `Services/WDT/Sh7095.WDT.Timing.cs` et créer `Services/WDT/Sh7095.WDT.Pins.cs` pour WDTOVF selon le manuel 12.3, sans raccorder de reset machine ni inventer RSTCSR.
  - [x] Modifier Reset/Context/constantes et le fichier de tests FRT existant pour préserver et vérifier les niveaux/intermédiaires des broches.
- [x] SCI complet
  - [x] Modifier `Services/SCI/Sh7095.SCI.cs`, `.Timing.cs`, `.Transmit.cs`, `.Receive.cs` ; créer `.Pins.cs`, `.Registers.cs`, `.State.cs` : horloges internes/externes, trames sync/async, TDR/TSR/RDR/RSR, erreurs, SSR protégé, multiprocesseur et événements matériels.
  - [x] Modifier `Services/Registers/Sh7095.Register.Read.cs`, `.Write.cs`, `Services/Timing/Sh7095.Timing.Event.cs`, `.Synchronize.cs`, `.cs`, Reset/Context : raccorder les événements et les états intermédiaires sans dépendance de machine.
  - [x] Modifier les tests SCI/FRT existants et le banc temporaire `artifacts/sh7095-cache/ServiceBench.cs` : frontières de bits, double buffering, erreurs, IRQ, états intermédiaires, chemins par octets, mesures Debug/Release ; consigner les résultats et retirer le banc ajouté après utilisation.

Précisions matérielles vérifiées avant point 6 : FTCI compte sur front montant ; FTI suit IEDG ; FTOA/B prennent OLVLA/B au compare match (manuel 11.2.6/11.4). WDTOVF est une assertion de 128 cycles (12.3.1), sans OVF/IRQ d’intervalle en mode watchdog. La table 12.2.2 confirme les diviseurs 2/64/128/256/512/1024/4096/8192, incompatibles avec l’ancienne formule : la corriger dans `Sh7095.WDT.Timing.cs` est nécessaire au signal demandé. Modifier `Sh7095.Timing.cs` pour avancer jusqu’aux événements successifs et publier les fronts à leur date, en conservant le chemin sans événement. Ajouter un jeton de reset/chargement interne dans Reset/Context pour interrompre une publication réentrante après remplacement de l’état.

Demande complémentaire utilisateur : vérifier le duplex simultané et les requêtes DMA SCI. Les sections 9.2.6, 9.3.2 et 13.4 définissent RXI/TXI comme sources, avec RIE/TIE obligatoires, et l’acquittement automatique de RDRF/TDRE à l’accès DMA.

- [x] Raccordement des seules requêtes DMA SCI
  - [x] Créer `Services/SCI/Sh7095.SCI.DMA.cs` : demandes RXI/TXI et accès RDR/TDR acquittés. Modifier `Services/DMAC/Sh7095.DMAC.cs`, `.Transfer.cs` et `Services/Registers/Sh7095.Register.Write.cs` : sélection DRCR 1/2, masques DRCR et transfert byte interne SCI ; conserver les autres modes existants, sans inventer cycle-steal/BSC/UBC.
  - [x] Modifier `Sh7095.Tests.Shared.cs` : duplex, horloge externe asynchrone, restauration des compteurs de bits et transferts DMA TX/RX réellement exécutés, enables et acquittements.

Validation intermédiaire SCI : 181/181 cas Debug (355 ms), dont duplex synchrone, RxD/TxD avec horloge externe asynchrone /16 et restauration des compteurs, horloge SCK indépendante, TSR retenu après overrun, IRQ TEND au début du stop, DMA TX/RX avec DRCR et acquittement automatique, et absence de crédit DMA pour les cycles précédant l’apparition d’une requête. Le coût DMA de deux cycles reste le modèle existant, pas une nouvelle affirmation de timing bus matériel.

La variante par octets sans observateurs TxD saute directement aux échéances observables (TEND si interruption requise, préchargement si TXI requis, fin de trame). Aucun balayage bit × cycle CPU. Les propriétés/états sérialisés matérialisent les niveaux réels même lorsque les fronts n’avaient aucun observateur. Les bits RxD ne sont échantillonnés qu’aux échéances du générateur ou aux fronts SCK externes.

Correction de fidélité confirmée par les tables 13.3–13.6 : BRR=0/CKS=0 donne 128 cycles/bit asynchrone et 16 cycles/bit synchrone, contre 32 dans l’ancienne formule. Le banc TX passe donc de 320 à 1280 cycles pour une trame 8N1 ; ses résultats comparent un coût par trame, avec correction de timing et fonctionnalités supplémentaires, pas une optimisation pure à comportement identique.

- [x] Réduire le travail inutile de l’interface par octets après mesure
  - [x] Modifier `Services/SCI/Sh7095.SCI.Receive.cs` pour ne recalculer les échéances après un octet décodé que si une horloge synchrone, une réception physique ou un canal DMA SCI peuvent changer ; conserver la synchronisation et les IRQ. Étendre le contrôle DMA existant à une nouvelle arrivée après activation du canal, puis mesurer RX séparément avant/après Debug/Release.

- [x] Chemin SCI inactif et reset des broches
  - [x] Modifier `Services/SCI/Sh7095.SCI.Timing.cs` : isoler le traitement actif avec finally derrière une garde sans événements, afin que le chemin inactif reste intégrable par le JIT ; mesurer la synchronisation inactive avant/après Debug/Release.
  - [x] Modifier `Services/Reset/Sh7095.Reset.cs` pour publier les niveaux de reset documentés FTOA/FTOB, WDTOVF logique et TxD après remise à zéro complète, avec garde contre les resets réentrants ; ajouter le contrôle TxD dans le fichier de tests existant.

- [x] Mesurer explicitement le SCI complètement inactif (demande utilisateur)
  - [x] Modifier le banc temporaire `artifacts/sh7095-cache/ServiceBench.cs` : mesurer séparément la garde SCI et la contribution au choix d’échéance, avec témoins vides, protocole A/B/B/A après chauffe, Debug/Release ; consigner coûts bruts et différentiels ici.
  - [x] Modifier `Sh7095.Tests.Shared.cs` : vérifier absence d’échéance SCI et de fronts pendant une longue avance alors que le SCI est désactivé ; ne pas lancer de benchmark de jeu pour cette mesure locale.

- [x] Mesurer les nouveaux chemins physiques
  - [x] Modifier le banc temporaire `artifacts/sh7095-cache/ServiceBench.cs` : paires de SCI reliés par RxD/TxD, et SCK en synchrone, avec vérification de chaque octet ; coût absolu par trame Debug/Release, aucune comparaison fictive avec l’ancien moteur qui ne simulait pas ces broches.

### Résultats finaux SCI

Validation ciblée : **241/241 Debug (368 ms), 241/241 Release (395 ms)**. Les contrôles couvrent notamment duplex, parité, framing, overrun, IRQ, requêtes DMA et acquittements, restauration au milieu des trames, niveaux de reset et absence d’événement SCI pendant 1 000 000 cycles désactivés.

Réception par octet décodé, min/médiane/max en ns/octet :

| Build | Avant optimisation ciblée | Après | Écart médian |
|---|---:|---:|---:|
| Debug | 289,924 / 322,541 / 617,392 | 217,607 / 231,785 / 244,184 | −28,14 % |
| Release | 60,277 / 66,328 / 84,508 | 55,442 / 57,139 / 62,917 | −13,85 % |

État strictement identique avant/après cette optimisation : SHA256 `A803C9A24BB5D4F69E2D58704E7BE1E1E6A71EF15FA3EDA6970DFF03A28D8BCC`.

SCI complètement inactif : chauffe puis 7 tours A/B/B/A, 10 millions d’appels par branche, témoins liés à la même instance. Les différentiels sont les médianes des différences appariées, et non la différence des médianes brutes.

| Mesure (ns/appel) | Debug brut médian | Debug surcoût apparié | Release brut médian | Release surcoût apparié |
|---|---:|---:|---:|---:|
| Garde inactive | 3,144 | 0,500 | 1,681 | 0,119 |
| Sélection d’échéance | 4,703 | 1,851 | 2,382 | 0,544 |

Aucune échéance ni aucun front SCI n’est créé lorsqu’il est désactivé. Ces gardes s’exécutent lors de la synchronisation des périphériques, pas à chaque cycle CPU. Ce résultat ne constitue pas une mesure de FPS. Journaux : `artifacts/sh7095-cache/serial-idle-Debug.log` et `serial-idle-Release.log`.

La synchronisation globale, qui comprend également FRT/WDT/DMA, passe après isolation de la garde de 102,097 à 92,385 ns en Debug et de 25,096 à 23,135 ns en Release (médianes). Ce coût global ne doit pas être attribué au SCI seul, ni confondu avec la mesure isolée du point 5 antérieure à l’extension matérielle SCI.

Nouveaux chemins physiques, min/médiane/max en ns/trame, 71 000 octets vérifiés par configuration :

| Chemin | Debug | Release |
|---|---:|---:|
| Asynchrone RxD/TxD | 7621,800 / 7731,570 / 7896,450 | 1246,630 / 1310,260 / 1353,930 |
| Synchrone RxD/TxD/SCK | 10131,390 / 10236,900 / 10390,870 | 1800,850 / 1837,150 / 1950,120 |

Ces coûts incluent les deux périphériques et les callbacks de raccordement. Aucune référence avant n’existe pour les broches absentes de l’ancien moteur. Journaux conservés : `serial-pins-Debug.log`, `serial-pins-Release.log`.

- [x] Nettoyage du banc ajouté
  - [x] Restaurer `artifacts/sh7095-cache/Program.cs` depuis `Program.before-service.txt`, puis supprimer cette sauvegarde et `ServiceBench.cs` ; conserver les journaux de mesures.

Réserves conservées : régions réservées au comportement historique isolé ; refresh BSC et RSTCSR/reset interne non inventés. Le présent lot ne clôture pas l’ensemble des fonctionnalités matérielles SH7095 et n’optimise pas le SH-2 générique.
