# BBA — corrections et mesures après 9c55dac94

- [x] 1. Conserver la demande et établir les références avant modification.
  - [x] Créer `docs/architecture/Bba.Lot2.9c55dac94.md` : demande intégrale, plan ordonné et réserves matérielles.
  - [x] Créer `artifacts/bba-lot2/bench/Bba.Bench.cs` et `Bba.Bench.csproj` : mesures CRC, DMA, RX, TX, allocations et BBA inactif en Debug/Release, oracles binaires ; nettoyage prévu au point 7.
  - [x] Créer les résultats `artifacts/bba-lot2/results/before-*.json` : référence sur le code actuel, cinq passages après chauffe et signatures.
  - [x] Modifier `artifacts/bba-lot2/bench/Bba.Bench.cs` : compléter la référence avant toute production par RX multicast et loopback réellement exécutés, contrôles des franchissements DMA et conservation des binaires avant pour les comparaisons alternées.
  - [x] Créer `artifacts/bba-lot2/taxi/Program.cs` et `Taxi.csproj` à partir du banc cadence existant : Taxi 2 PAL early-race-pal, séquence taxi2-continue, D3D11 WPF sans OIT, rendu synchrone, chauffe 50 puis mesure 200, BBA actif/inactif × Debug/Release × SH-4 interpréteur/dynarec ; fenêtres de 20, cycles/images/PCM, libération complète dans finally.
- [x] 2. Corriger le franchissement DMA GAPS selon le dernier complément utilisateur.
  - [x] Modifier les quatre fichiers `Services/Dma/Gaps.Dma.Read.cs`, `Gaps.Dma.Write.cs`, `Services/Memory/Gaps.Memory.Read.cs` et `Gaps.Memory.Write.cs` : accès circulaires mutualisés du dernier complément autorisé ; conserver explicitement la réserve matérielle.
- [x] 3. Protéger la réception RTL8139.
  - [x] Modifier `src/RetroMediaLab.Chips/Network/Realtek/RTL8139/Services/Receive/Rtl8139.Receive.cs` : rejeter les trames de moins de six octets avant tout accès, réception directe et loopback.
- [x] 4. Mesurer puis conserver seulement le CRC multicast équivalent et plus rapide.
  - [x] Modifier `src/RetroMediaLab.Chips/Network/Realtek/RTL8139/Functions/Rtl8139.Crc.Functions.cs` : table de 256 entrées proposée, comparaison à l’oracle et mesures Debug/Release ; préserver le FCS.
- [x] 5. Valider les paramètres du constructeur RTL8139.
  - [x] Modifier `src/RetroMediaLab.Chips/Network/Realtek/RTL8139/Services/Rtl8139.cs` : bus non nul et MAC de six octets avant enregistrement d’événement.
- [x] 6. Documenter les anomalies à approfondir sans correction spéculative.
  - [x] Modifier ce rapport : réserver les points 6 de l’audit, limites matérielles DMA et trames invalides, aucune modification PCI/timer/file RX/sauvegarde.
- [ ] 7. Valider et nettoyer.
  - [x] Créer `tests/RetroMediaLab.Chips.Tests/Network/Realtek/RTL8139/Rtl8139.Tests.cs` et `Controllers/Sega/GAPS/Gaps.Dma.Tests.cs` : CRC oracle, trames invalides, loopback, IRQ, états et limites RAM ; bus factice autonome sans ressources externes.
  - [x] Modifier `Services/Dma/Gaps.Dma.Read.cs` et `Gaps.Dma.Write.cs` : corriger le surcoût mesuré de la boucle générale en rétablissant la copie directe lorsque la longueur tient dans la RAM restante, sans retirer le bouclage mutualisé ; remesurer et réutiliser les contrôles affectés.
  - [x] Modifier `artifacts/bba-lot2/bench/Bba.Bench.cs` : désactiver le mode promiscuous pour exercer réellement le filtre multicast ; comparer les DLL avant/après dans le même banc compilé avec ordre A/B/B/A, états et allocations identiques, avant d’attribuer les écarts.
  - [x] Créer les journaux Debug/Release ciblés et les résultats après modification dans `artifacts/bba-lot2/results` : mêmes scénarios et protocole, fidélité, allocations et écarts chiffrés.
  - [x] Modifier `artifacts/bba-lot2/taxi/Program.cs` uniquement pour un diagnostic ciblé : enregistrer les empreintes RGB et XRGB par image en Debug interpréteur avec les DLL précédente et corrigée ; déterminer si la divergence est antérieure, limitée à l’octet X, ou réellement visible, sans modifier la production ni ignorer les écarts.
  - [x] Modifier ce rapport : bilan final et résultats, différencier mesures et limites.
  - [x] Supprimer `artifacts/bba-lot2/bench` et `artifacts/bba-lot2/before` et leurs binaires temporaires après conservation des preuves, sans supprimer les tests permanents utiles ni les résultats.

  - [x] Supprimer `artifacts/bba-lot2/taxi` : seuls les quatre fichiers sources du banc, bin et obj ; conserver les dossiers frères distincts `artifacts/bba-lot2/taxi-session/screenshots` (19 fichiers) et `artifacts/bba-lot2/results` (73 fichiers), vérifiés avant/après nettoyage.

- [ ] 8. Compléments réseau demandés à la suite.
  - [x] Modifier `artifacts/bba-lot2/bench/Bba.Bench.cs` : trafic multicast et loopback contrôlé, mesurer avant/après sans modifier l’oracle ni la production.
  - [x] Créer `artifacts/bba-lot2/dcload/Dcload-2023-06-22.zip` depuis le lien officiel Dreamcast Wiki, puis copier uniquement l’image dcload-ip CDI dans `G:\Retro\CDROM\Sega\Dreamcast\dcload-ip 2.0.1\dcload-ip-2.0.1.cdi` ; conserver son URL et SHA-256, aucune installation DreamSDK.
  - [x] Créer dans `artifacts/bba-lot2/dcload` les seuls fichiers nécessaires au lancement de dcload-ip avec les mécanismes Dreamcast existants, conserver les échanges et résultats ; libérer cœur/transport/fenêtres/processus dans finally.
  - [x] Modifier ce rapport : résultat de la tentative de validation dcload-ip et limites, puis supprimer les bancs temporaires `bench`, `taxi` et `dcload` devenus inutiles après conservation des preuves.

## Réserve DMA

La source Flycast consultée masque seulement l’adresse avant memcpy et ne confirme pas le bouclage DMA : https://github.com/flyinghead/flycast/blob/master/core/hw/bba/bba.cpp . La mémoire G2 reboucle ; cela ne prouve pas le comportement du DMA PCI. Le dernier complément utilisateur autorise explicitement le bouclage comme hypothèse d’émulation documentée. Il ne constitue pas une confirmation matérielle.

## Demande originale

## **1. Audit du commit**

Commit examiné : [`9c55dac94`](https://github.com/overthetop78/Retro-Media-Lab/commit/9c55dac9402eaa37155300fa75fdce8c0954ef95?utm_source=chatgpt.com), branche `osd-support`.

La séparation architecturale demandée est bien présente.

| Composant              | Emplacement                               | Verdict |
| ---------------------- | ----------------------------------------- | ------- |
| RTL8139                | `Chips/Network/Realtek/RTL8139`           | Correct |
| GAPS                   | `Chips/Controllers/Sega/GAPS`             | Correct |
| BBA                    | `SegaEmu/Machines/Dreamcast/Hardware/Bba` | Correct |
| Découpage des fichiers | Par responsabilité                        | Correct |

En revanche, j'ai déjà identifié des problèmes dans le traitement des trames Ethernet, ainsi qu'une possibilité d'optimisation du CRC multicast.

Les 289 relevés identiques démontrent la non-régression sur les scénarios testés, **pas l'exactitude matérielle de l'implémentation initiale**.

## **2. GAPS — corriger les accès DMA**

**Priorité haute : risque d'exception en franchissant la limite de la RAM.**

### `Gaps.Dma.Read.cs`

Code actuel :

```
public void ReadDma(ulong address, Span<byte> destination) =>
    Ram.AsSpan((int)(address & GapsRamMask), destination.Length)
        .CopyTo(destination);
```

L'adresse est masquée, mais pas la longueur. Une lecture franchissant les 32 Kio provoque une `ArgumentOutOfRangeException`.

En cohérence avec le comportement circulaire déjà implémenté dans `Gaps.Memory.Read.cs`, voici le remplacement proposé.

**Nouveau fichier complet :**

```
namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public void ReadDma(ulong address, Span<byte> destination)
    {
        int offset = (int)(address & GapsRamMask);
        int available = GapsRamSize - offset;

        if (destination.Length <= available)
        {
            Ram.AsSpan(offset, destination.Length)
                .CopyTo(destination);
            return;
        }

        while (!destination.IsEmpty)
        {
            int length = Math.Min(destination.Length, available);

            Ram.AsSpan(offset, length).CopyTo(destination);

            destination = destination[length..];
            offset = 0;
            available = GapsRamSize;
        }
    }
}
```

### `Gaps.Dma.Write.cs`

Même problème à l'écriture.

Code actuel :

```
public void WriteDma(ulong address, ReadOnlySpan<byte> source) =>
    source.CopyTo(
        Ram.AsSpan((int)(address & GapsRamMask), source.Length));
```

**Nouveau fichier complet :**

```
namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public void WriteDma(ulong address, ReadOnlySpan<byte> source)
    {
        int offset = (int)(address & GapsRamMask);
        int available = GapsRamSize - offset;

        if (source.Length <= available)
        {
            source.CopyTo(Ram.AsSpan(offset, source.Length));
            return;
        }

        while (!source.IsEmpty)
        {
            int length = Math.Min(source.Length, available);

            source[..length].CopyTo(Ram.AsSpan(offset, length));

            source = source[length..];
            offset = 0;
            available = GapsRamSize;
        }
    }
}
```

Le chemin normal conserve une copie directe, sans allocation. Le chemin lent traite les franchissements de limite.

**Réserve matérielle :** le bouclage DMA doit être confirmé par la documentation ou une référence matérielle fiable. L'exception actuelle est certaine ; le comportement de remplacement reste à valider.

## **3. RTL8139 — sécuriser la réception Ethernet**

Fichier : `Services/Receive/Rtl8139.Receive.cs`

La méthode `DoReceive()` utilise directement :

```
buffer[..6]
buffer[0]
```

Le BBA filtre les trames de moins de six octets, mais le RTL8139 peut désormais être utilisé indépendamment. De plus, le mode loopback appelle directement `DoReceive()` sans passer par ce filtre.

Il faut donc protéger la puce elle-même.

**Code à ajouter au début de&#x20;**`DoReceive()`**&#x20;:**

```
int originalSize = buffer.Length;

if (originalSize < 6)
    return -1;

int size = originalSize;
```

Le reste de la méthode est conservé pour ce correctif.

Il faudra ensuite déterminer le comportement matériel exact pour les trames Ethernet invalides et les compteurs d'erreurs associés.

## **4. RTL8139 — optimiser le CRC multicast**

Fichier : `Functions/Rtl8139.Crc.Functions.cs`

Le CRC actuel effectue huit itérations par octet, soit **48 itérations pour chaque adresse MAC multicast**.

On peut conserver exactement le même algorithme avec une table de 256 entrées.

**Nouveau fichier complet :**

```
namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static readonly uint[] NetCrc32Table =
        CreateNetCrc32Table();

    private static uint[] CreateNetCrc32Table()
    {
        var table = new uint[256];

        for (int i = 0; i < table.Length; i++)
        {
            uint crc = (uint)i << 24;

            for (int bit = 0; bit < 8; bit++)
            {
                crc = (crc << 1) ^
                    ((crc & 0x80000000u) != 0
                        ? 0x04c11db7u
                        : 0u);
            }

            table[i] = crc;
        }

        return table;
    }

    internal static uint NetCrc32(ReadOnlySpan<byte> packet)
    {
        uint crc = uint.MaxValue;

        foreach (byte value in packet)
        {
            uint reversed =
                ((uint)value * 0x0802u & 0x22110u) |
                ((uint)value * 0x8020u & 0x88440u);

            reversed = ((reversed * 0x10101u) >> 16) & 0xffu;

            crc = (crc << 8) ^
                NetCrc32Table[(crc >> 24) ^ reversed];
        }

        return crc;
    }
}
```

- 48 itérations → 6 itérations par MAC.
- Table partagée de 1 Kio.
- Aucune allocation par appel.
- Conserver impérativement le CRC Ethernet FCS existant (`Crc32.HashToUInt32`), qui ne correspond pas au même format de résultat.

Le gain temporel devra être mesuré en Debug et Release, et l'équivalence vérifiée avant intégration.

## **5. RTL8139 — validation de l'adresse MAC**

Fichier : `Services/Rtl8139.cs`

Le constructeur accepte n'importe quelle longueur d'adresse MAC, alors que `Realize()` accède directement aux six premiers octets.

**Code actuel :**

```
public Rtl8139(ReadOnlySpan<byte> macAddress, IRtl8139Bus bus)
{
    _state = Init(new Rtl8139NicConfig(macAddress.ToArray()), bus);
    try { Realize(_state); }
    catch { Destroy(_state); throw; }
}
```

**Nouveau constructeur complet :**

```
public Rtl8139(ReadOnlySpan<byte> macAddress, IRtl8139Bus bus)
{
    ArgumentNullException.ThrowIfNull(bus);

    if (macAddress.Length != 6)
    {
        throw new ArgumentException(
            "An Ethernet MAC address must contain six bytes.",
            nameof(macAddress));
    }

    _state = Init(
        new Rtl8139NicConfig(macAddress.ToArray()),
        bus);

    try
    {
        Realize(_state);
    }
    catch
    {
        Destroy(_state);
        throw;
    }
}
```

La validation doit appartenir au RTL8139, et pas uniquement à l'assemblage Sega.

## **6. Autres anomalies à approfondir**

J'ai également relevé ces points dans les fichiers consultés. Ils nécessitent une validation supplémentaire avant de modifier leur comportement.

| Composant | Problème                                               | Priorité     |
| --------- | ------------------------------------------------------ | ------------ |
| GAPS      | Dépendance directe à `IRtl8139`                        | Architecture |
| GAPS      | Écritures PCI Configuration ignorées                   | Haute        |
| GAPS      | Accès aux registres pouvant dépasser leur tableau      | Haute        |
| GAPS      | Utilisation de `_device!` sans contrôle                | Haute        |
| RTL8139   | Timer conditionné par `RTL8139_TIMER`                  | Haute        |
| RTL8139   | Allocation de 8 Kio sur la pile à chaque transmission  | Optimisation |
| BBA       | Allocation d'un tableau par trame reçue                | Optimisation |
| BBA       | Verrou maintenu pendant le traitement des trames       | Optimisation |
| BBA       | Résultat de `device.Receive()` ignoré                  | Haute        |
| BBA       | File de réception absente du contexte sauvegardé       | À vérifier   |
| BBA       | Interrogation périodique du scheduler même sans trafic | Optimisation |

Il ne faut pas corriger ces points à l'aveugle, notamment les comportements matériels et les sauvegardes.

## **7. Validation et mesures obligatoires**

| Mesure                      | Debug        | Release      |
| --------------------------- | ------------ | ------------ |
| CRC multicast               | ns/op        | ns/op        |
| Lecture/écriture DMA        | ns/op        | ns/op        |
| Réception Ethernet          | µs/trame     | µs/trame     |
| Transmission Ethernet       | µs/trame     | µs/trame     |
| BBA inactif                 | ns/op        | ns/op        |
| Allocations réseau          | octets/trame | octets/trame |
| Dreamcast BBA actif/inactif | FPS          | FPS          |

Ajouter des tests permanents pour les franchissements de RAM, les trames invalides, le CRC, le loopback, les interruptions et les restaurations de contexte.

## **8. Interpréteur et dynarec ?**

**Non.** Ni le RTL8139 ni le GAPS ne nécessitent d'interpréteur ou de dynarec. Ce sont des circuits spécialisés, pas des processeurs exécutant un jeu d'instructions.

## **Verdict**

&#x20;Emplacement des composants correct

&#x20;Découpage architectural réalisé

&#x20;Corrections fonctionnelles nécessaires

&#x20;Optimisations à mesurer

&#x20;Fidélité matérielle non entièrement validée

&#x20;EEPROM 9346 restant à auditer

**Le BBA n'est donc pas finalisé.** Cet audit couvre une partie des nouvelles sources du commit, pas encore l'intégralité des registres, de l'EEPROM et des mécanismes PCI. Les codes proposés n'ont pas été compilés ni benchmarkés, et je n'ai effectué aucune modification sur GitHub.

## Références locales avant modification

Cinq passages après 10 000 opérations de chauffe, tiering désactivé ; tableau des médianes, données min/max et allocations dans les JSON. Réception broadcast de 96 octets ; lecture et acquittement CAPR inclus pour empêcher la saturation. TX alterne les quatre descripteurs, avec assertion de 110 000 trames réellement émises (chauffe et cinq passages). Le premier banc TX ne sollicitait que le premier descripteur : ses résultats ont été remplacés avant toute modification de production.

| Mesure (ns/op) | Debug | Release |
| --- | ---: | ---: |
| crc | 210.630 | 35.146 |
| dma-read-96 | 21.304 | 4.624 |
| dma-write-96 | 20.117 | 4.449 |
| rx-96 | 194.335 | 64.305 |
| tx-96 | 196.600 | 71.320 |
| bba-idle | 10.162 | 3.031 |
| bba-rx-96 | 9903.010 | 124.710 |

Tous les chemins directs CRC/DMA/RX/TX/inactif mesurés sont sans allocation par opération. Le parcours BBA RX complet (file, livraison, lecture/écriture des registres GAPS) alloue 503,781 octets/trame en Debug, contre 120 en Release. Les diagnostics Debug du bus sont inclus ; ces chiffres ne représentent pas uniquement l'allocation de la file. Cette différence ne sera pas corrigée hors périmètre.

Aucun code de production modifié à ce stade. Le bouclage DMA reste en attente de décision ; les FPS en attente de choix du scénario. Le CRC et les autres correctifs ne sont pas déclarés appliqués.

## Complément utilisateur DMA et scénarios (prioritaire sur les réserves précédentes)

## **1. GAPS — comportement DMA**

La documentation matérielle disponible confirme que le GAPS est un pont G2/PCI propriétaire de Sega, dont plusieurs comportements restent imparfaitement documentés, y compris dans les pilotes open source.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://dreamcast.wiki\&sz=32)

dreamcast.wiki+1



Il faut notamment distinguer deux mécanismes :

- Le bouclage du tampon de réception du RTL8139.
- Le comportement physique des adresses DMA à la limite des 32 Kio de RAM du GAPS.

Le premier ne prouve pas le second.

J'ai vérifié également le [code source de Flycast — bba.cpp](https://github.com/flyinghead/flycast/blob/master/core/hw/bba/bba.cpp?utm_source=chatgpt.com).

Il présente exactement le même défaut :

| Accès               | Comportement Flycast                |
| ------------------- | ----------------------------------- |
| Lecture mémoire G2  | Bouclage explicite                  |
| Écriture mémoire G2 | Bouclage explicite                  |
| Lecture DMA PCI     | Adresse initiale masquée uniquement |
| Écriture DMA PCI    | Adresse initiale masquée uniquement |

En C++, le DMA peut donc déborder du tableau. En C#, cela provoque une exception.

### **Correction à implémenter**

Puisque le masquage de l'adresse initiale est déjà établi et que le comportement au franchissement reste indéterminé, je recommande une mémoire circulaire comme **hypothèse d'émulation documentée**, sans prétendre qu'elle est matériellement validée.

Il est possible de mutualiser les accès mémoire et DMA afin d'éviter de dupliquer leur implémentation.

`Gaps.Dma.Read.cs`**&#x20;— fichier complet**

```
namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public void ReadDma(ulong address, Span<byte> destination)
    {
        while (!destination.IsEmpty)
        {
            int offset = (int)(address & GapsRamMask);
            int length = Math.Min(
                destination.Length,
                GapsRamSize - offset);

            Ram.AsSpan(offset, length).CopyTo(destination);

            destination = destination[length..];
            address += (uint)length;
        }
    }
}
```

`Gaps.Dma.Write.cs`**&#x20;— fichier complet**

```
namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public void WriteDma(
        ulong address,
        ReadOnlySpan<byte> source)
    {
        while (!source.IsEmpty)
        {
            int offset = (int)(address & GapsRamMask);
            int length = Math.Min(
                source.Length,
                GapsRamSize - offset);

            source[..length].CopyTo(
                Ram.AsSpan(offset, length));

            source = source[length..];
            address += (uint)length;
        }
    }
}
```

`Gaps.Memory.Read.cs`**&#x20;— fichier complet**

```
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private uint ReadMemory(uint address, uint size)
    {
        if ((address & 0x8000) != 0)
            address += _dmaOffset;

        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        bytes.Clear();

        ReadDma(address, bytes[..(int)size]);

        return BinaryPrimitives.ReadUInt32LittleEndian(bytes);
    }
}
```

`Gaps.Memory.Write.cs`**&#x20;— fichier complet**

```
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private void WriteMemory(
        uint address,
        uint data,
        uint size)
    {
        if ((address & 0x8000) != 0)
            address += _dmaOffset;

        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, data);

        WriteDma(address, bytes[..(int)size]);
    }
}
```

Ces quatre fichiers constituent une proposition cohérente, sans duplication, sans allocation sur le tas et sans débordement de RAM.

Je n'ai toutefois pas trouvé de preuve matérielle confirmant le bouclage DMA PCI. Il faut donc conserver cette réserve dans le rapport d'audit.

## **2. Scénarios de performances**

Pour réellement mesurer le BBA, Taxi 2 seul est insuffisant.

| Scénario                  | Objectif                    |
| ------------------------- | --------------------------- |
| Taxi 2 PAL, BBA désactivé | Référence                   |
| Taxi 2 PAL, BBA activé    | Surcoût au repos            |
| Banc RTL8139 RX/TX        | Performances du contrôleur  |
| Banc GAPS DMA             | Performances mémoire        |
| Loopback RTL8139          | Chaîne réseau interne       |
| Homebrew dcload-ip        | Validation réseau Dreamcast |

[dcload-ip](https://github.com/KallistiOS/dcload-ip?utm_source=chatgpt.com) est particulièrement intéressant puisqu'il exploite réellement le BBA.

Pour Taxi 2, conserver notre protocole habituel : D3D11 WPF, sans OIT, rendu synchrone, 50 images de chauffe et 200 mesurées.

**Aucun nouveau choix à demander pour les benchmarks.** Les mesures seront effectuées en Debug et Release, interpréteur et dynarec, avant et après correction. Les résultats restent à mesurer sur ta machine.
Le dernier complément autorise explicitement le bouclage comme hypothèse documentée. Aucun choix supplémentaire de benchmark n’est requis. Les points 6 de l’audit restent à approfondir sans correction aveugle.

## Points réservés

Les onze points du tableau 6 de l’audit (PCI, nullabilité, timer, allocations, verrou RX, résultat Receive, file hors contexte et interrogation périodique) ne sont pas modifiés dans ce lot. Le bouclage DMA est désormais explicitement autorisé comme hypothèse d’émulation, pas une preuve matérielle. Le rejet des trames de moins de six octets ne prétend pas modéliser leurs compteurs d’erreur matériels. Le FCS Ethernet demeure Crc32.HashToUInt32.

Les 84 tests ciblés passent dans les deux builds. Après rétablissement du chemin DMA direct, les 72 contrôles affectés passent également dans les deux builds. Le protocole multicast a été corrigé pour désactiver AcceptAllPhys : il exerce désormais réellement le CRC. Les quatre passages A/B/B/A utilisent le même exécutable de banc, seule la DLL Chips change ; les empreintes des états complets sont identiques.

## Résultats intrinsèques définitifs — A/B/B/A

Même exécutable, même stimulus et tiering désactivé ; les deux mesures A encadrent les deux mesures B. Chaque passage comprend cinq fenêtres après chauffe. Valeurs ci-dessous : médiane des dix fenêtres A et des dix fenêtres B ; gain = réduction du coût `(avant-après)/avant`. Les plages min/max et les allocations sont conservées dans `artifacts/bba-lot2/results/abba-*.json`.

| Mesure | Debug avant → après (ns/op) | Gain | Release avant → après (ns/op) | Gain |
| --- | ---: | ---: | ---: | ---: |
| crc | 211.777 → 51.443 | +75.71 % | 35.475 → 10.561 | +70.23 % |
| dma-read-96 | 22.382 → 27.251 | -21.75 % | 4.675 → 6.015 | -28.65 % |
| dma-write-96 | 21.874 → 26.870 | -22.84 % | 4.247 → 5.925 | -39.53 % |
| rx-96 | 190.380 → 247.923 | -30.23 % | 39.415 → 39.392 | +0.06 % |
| tx-96 | 254.387 → 221.178 | +13.05 % | 90.558 → 80.263 | +11.37 % |
| bba-idle | 5.950 → 6.319 | -6.20 % | 3.341 → 2.846 | +14.81 % |
| bba-rx-96 | 9836.737 → 9952.725 | -1.18 % | 141.085 → 115.403 | +18.20 % |
| rx-multicast-96 | 423.665 → 302.648 | +28.56 % | 104.032 → 51.220 | +50.77 % |
| loopback-96 | 454.605 → 485.972 | -6.90 % | 153.485 → 111.453 | +27.39 % |

Le CRC multicast et la réception filtrée progressent. La correction fonctionnelle DMA ajoute des contrôles de frontière : surcoût conservé et publié, aucun retrait de la protection. Les variations sur BBA inactif ne sont pas attribuées à une optimisation, puisque son code est inchangé. Les réceptions broadcast Debug ralentissent ; ne pas masquer cette réserve derrière le gain CRC. Le chemin RX/TX direct reste sans allocation ; le parcours BBA complet conserve ses allocations historiques.

L’état complet GAPS + RTL reste identique entre les quatre passages de chaque build, SHA-256 `DBC0FCAE9F4EDB9EC3D873F11B53331ED1793C0AAC3CAA346C7438EEF6DAAF73`. Les tests fonctionnels établissent séparément les nouveaux cas de franchissement, d’arguments invalides et de trames courtes. Ces cas corrigés ne sont pas présentés comme une équivalence avec l’ancienne exception.

## Taxi 2 PAL — comparaison avant/après

Même état `taxi2-early-race-pal.state`, mêmes entrées `taxi2-continue.json`, D3D11 WPF sans OIT, rendu synchrone, SH-4 selon la ligne et ARM7/DSP dynarec fixes. Chauffe 50 appels puis 200 mesurés en dix fenêtres de 20. L’option BBA est explicitement réappliquée après restauration, car la sauvegarde contient son propre statut BBA. Le code de production de sauvegarde n’est pas modifié.

| Build | SH-4 | BBA | FPS avant → après | Écart | Images des 200 appels identiques |
| --- | --- | --- | ---: | ---: | --- |
| Debug | interpreter | disabled | 4.26 → 4.21 | -1.17 % | Non : diagnostic requis |
| Debug | interpreter | enabled | 4.29 → 4.24 | -1.17 % | Non : diagnostic requis |
| Debug | dynarec | disabled | 20.97 → 20.44 | -2.53 % | Oui |
| Debug | dynarec | enabled | 20.39 → 20.71 | +1.57 % | Oui |
| Release | interpreter | disabled | 27.38 → 26.83 | -2.01 % | Non : diagnostic requis |
| Release | interpreter | enabled | 27.68 → 26.82 | -3.11 % | Oui |
| Release | dynarec | disabled | 71.19 → 70.58 | -0.86 % | Oui |
| Release | dynarec | enabled | 70.32 → 68.38 | -2.76 % | Oui |

Sur les huit configurations : **799 999 872 cycles, 200 images/VBlank et 176 640 trames PCM** avant/après, PCM strictement identique pour chaque configuration. Les FPS seuls ne prouvent aucun gain BBA : Taxi 2 ne sollicite pas le réseau, et les écarts sont du même ordre que la dispersion des fenêtres. Les min/max détaillés et les identités de binaires/firmware/média sont conservés dans les journaux et `taxi-summary.json`.

**Réserve image :** le flux complet des images diverge dans trois comparaisons interpréteur ; les quatre comparaisons dynarec et Release interpréteur BBA activé sont identiques. La capture finale Debug interpréteur BBA désactivé est identique pixel par pixel (0/307 200 pixels différents), mais cela ne valide pas ses images intermédiaires. Le diagnostic utilise maintenant RGB et XRGB image par image sur les DLL précédente et corrigée ; aucun écart n’est ignoré et aucune modification vidéo/SH-4 n’est engagée pour masquer ce résultat.

## Diagnostic de la réserve image — terminé, pas de correction vidéo

Deux exécutions avec la **même DLL précédente** et une avec la DLL corrigée ont été rejouées en Debug interpréteur, BBA désactivé, même sauvegarde et mêmes entrées. Le banc de diagnostic conserve pour chacun des 200 appels mesurés les empreintes des composantes BGR visibles et des octets XRGB complets. Ses FPS avec sondes ne remplacent pas les mesures de cadence normales.

- old1-old2 : 77 images différentes temporellement, premier écart à l’appel 60.
- old1-new : 78 images différentes temporellement, premier écart à l’appel 53.
- old2-new : 83 images différentes temporellement, premier écart à l’appel 53.

Les trois exécutions produisent exactement les mêmes **deux variantes de contenu**, sans nouvelle variante dans la version corrigée. Le rapprochement des empreintes de ces contenus avec les deux PNG de référence permet de localiser la différence : **un seul pixel sur 307 200, en (75,157), rouge 235 ou 236, vert 243 et bleu 234 identiques**. Il s’agit donc d’une variation visible de 1/255 déjà reproductible sans la correction BBA, pas d’un simple octet X ignoré.

Les 200 images ne sont **pas strictement identiques** dans ce scénario interpréteur. La cause exacte de cette non-déterminisme de rendu n’est pas démontrée ; aucune attribution arbitraire au GPU ou au SH-4, aucune tolérance ajoutée aux assertions, aucune correction hors périmètre. Les cycles et le PCM restent strictement identiques dans les trois diagnostics. Les journaux, les deux PNG identifiés, les traces par image et `image-diagnostic-summary.json` sont conservés.

## État de livraison

Les sept fichiers de production corrigent les accès mémoire/DMA, la protection des trames courtes, le CRC multicast et les arguments du constructeur. Les 84 tests autonomes réussissent en Debug/Release, et les 72 contrôles affectés ont été vérifiés après rétablissement du chemin DMA rapide. Le contexte complet et les flux synthétiques sont identiques sur les scénarios valides avant/après. Aucune modification du format de sauvegarde, du timer, de PCI, du scheduler BBA ni d’autres puces.

Les huit mesures Taxi 2 avant/après sont disponibles, mais la réserve d’identité stricte des images interpréteur reste explicitement ouverte. Le diagnostic établit son existence avec l’ancienne DLL ; il ne prétend pas l’avoir corrigée.

**dcload-ip reste non exécuté** : aucun binaire/image local ni compilateur SH-4 trouvé dans les outils disponibles. La fourniture d’un binaire, l’installation de DreamSDK ou le report de ce seul scénario ont été demandés ; aucun de ces choix n’est présumé. Aucune nouvelle sélection de protocole de benchmark n’est demandée.

## Nettoyage et attente finale

Les trois bancs temporaires `bench`, `before` et `taxi` ont été supprimés après terminaison effective de leurs processus. Les 19 captures du dossier frère `taxi-session/screenshots` et les 73 fichiers de résultats sont conservés, ainsi que les deux tests autonomes permanents. La vérification finale confirme les résumés JSON, les 84 tests réussis par build et les trois traces diagnostiques de 200 images. Aucune compilation ni campagne de tests relancée pour ce nettoyage.

Le point 7 reste ouvert uniquement au titre de l’identité stricte des images interpréteur, qui n’est pas acquise et dont la non-répétabilité avec l’ancienne DLL est documentée. Le point 8 attend le binaire dcload-ip ou la décision utilisateur sur la chaîne SH-4 ; aucune installation ni substitution de homebrew n’est effectuée sans réponse. Aucun commit créé.

## Reprise dcload-ip — image disque fournie par la documentation

Consigne utilisateur : télécharger l’image CDI précompilée dcload-ip 2.0.1 depuis Dreamcast Wiki et la placer dans le dossier Dreamcast de G:\Retro. Monter ce média dans SegaEmu ; vérifier BBA, MAC, ARP, RX/TX et interruptions. Comparer à Flycast si un dysfonctionnement apparaît. Ne pas installer DreamSDK, ne relancer ni les 84 tests ni les huit benchmarks. Le blocage relatif à l’absence d’image est levé par ce lien ; la réserve de rendu précédente reste indépendante.

### Contrôle fonctionnel dcload-ip prévu

- [x] Créer `artifacts/bba-lot2/dcload/Dcload.Validation.cs` et `Dcload.Validation.csproj` : monter le CDI réel dans ManagedCore SegaEmu Release, observer le même Bba avec un hôte traçant les callbacks réels SH-4/Holly et un transport Ethernet virtuel isolé, utiliser le serveur DHCP existant de Network, envoyer ARP et vérifier la réponse, capturer MAC/registres et écran. Contrôle IRQ séparé CPU arrêté via le callback RX réel, puis restauration des masques ; aucun changement de production. Libérer cœur, port, serveur et périphérique dans finally.
- [x] Créer `artifacts/bba-lot2/results/dcload-validation.json`, traces et capture : résultat de la tentative SegaEmu et comparaison Flycast. Les contrôles BBA/MAC/ARP/RX/TX/IRQ SegaEmu ne sont pas atteints et restent reportés par décision utilisateur.
- [x] Supprimer `artifacts/bba-lot2/dcload` après les tentatives de validation ; conserver le CDI installé dans G:\Retro et toutes les preuves utiles dans results.

### Échec de montage CDI dans SegaEmu — comparaison demandée

La première exécution avec l’image originale reste au BIOS, sans trafic et sans initialisation du RTL par le programme. Analyse : `StorageConstants.DreamcastDiscExtensions` ne contient que GDI/CUE/CHD ; `ManagedCore.Initialize` ne classe donc pas le CDI comme disque. De plus, `MediaEngine/Images/Reading/Optical/GdRomDisc.OpenAsync` exige deux zones GD-ROM dont la piste 3 à LBA 45000 ; l’adaptation MIL-CD/CDI n’existe pas dans ce raccordement. Aucun défaut réseau ne peut être déduit de ce démarrage sans média.

- [x] Modifier `artifacts/bba-lot2/dcload/Dcload.Validation.cs` : mode comparatif Flycast avec la même image CDI originale, firmware identique, option BBA activée et capture de démarrage ; libérer le cœur natif dans finally. Consigner ce résultat sans changer la reconnaissance de média ni ajouter de contournement dans SegaEmu.

## Résultat dcload-ip 2.0.1 — CDI original

Image officielle : https://www.dreamcast.wiki/Dcload-ip → archive https://www.dreamcast.wiki/wiki/images/d/d2/Dcload-2023-06-22.zip . Seule l’image dcload-ip a été extraite, pas dcload-serial.

- Emplacement conservé : `G:\Retro\CDROM\Sega\Dreamcast\dcload-ip 2.0.1\dcload-ip-2.0.1.cdi`.
- Taille : 809 750 280 octets.
- SHA-256 CDI : `39672BC4A3FCB04AD8BCE799B575F43909CC2F1C8004E4F316CFAF297B96C965`.
- SHA-256 archive : `5C3503C20E08E4DEBF20AACBF18F35E4958A29EE032773E5C43EBF5EA3EC9E08`.

| Contrôle | SegaEmu actuel | Flycast de comparaison |
| --- | --- | --- |
| Montage et démarrage du CDI | Non : CDI exclu de la liste des disques, démarrage sans disque | Oui : 900 appels terminés code 0 |
| Exécution dcload-ip | Non : BIOS affiché | Oui : écran dcload-ip 2.0.1 |
| Détection BBA par dcload | Non exécutable sans lancement du programme | Écran « Broadband Adapter (HIT-0400) » |
| MAC affichée | Non vérifiée | `0c:0a:0f:0e:00:00` |
| DHCP | Aucun trafic dcload | Écran « Waiting for IP... (DHCP Mode) » |
| ARP / RX / TX / IRQ dans SegaEmu | Non exécutés, pas validés | La comparaison établit le démarrage et la détection, pas la validation réseau complète |

Preuves : `dcload-image.json`, `dcload-validation.json`, `dcload-validation.log`, `dcload-sega.png`, `dcload-flycast.json`, `dcload-flycast.log` et captures `dcload-flycast-100.png` à `-900.png`. La dernière capture a été ouverte et vérifiée visuellement. Le champ MAC du premier diagnostic Sega représentait la valeur attendue par le banc ; il est explicitement renommé `expectedMac`, et aucune MAC observée n’est inventée. L’assertion de fin échouait avant toute validation réseau parce que le programme n’avait pas démarré.

**Cause vérifiée dans le code :** `Common/Machines/Common/Constants/StorageConstants.cs` limite `DreamcastDiscExtensions` aux GDI/CUE/CHD. `ManagedCore.Initialize` ne range donc pas le CDI dans `_disks`, et `StartDreamcast` reçoit `DreamcastDiscPath = null`. Le lecteur SDK délègue à `GdRomDisc.OpenAsync`, qui exige de son côté les deux zones GD-ROM et une piste 3/session 2/LBA 45000 ; son contrat actuel ne couvre pas ce disque MIL-CD. Aucun simple ajout d’extension aveugle, conversion, renommage de format ou chargement du programme en RAM n’est effectué pour contourner ce défaut.

La poursuite demande une extension propre CDI/MIL-CD du média et de son raccordement, hors corrections RTL8139/GAPS. Accord demandé à l’utilisateur ; aucune production modifiée pour ce point. Aucun DreamSDK installé, aucun des 84 tests ni des huit benchmarks relancé. Les deux cœurs et leurs ressources natives ont été libérés dans finally ; les processus de validation sont terminés.

## Clôture documentaire BBA — décision utilisateur

- [x] Modifier `docs/architecture/Bba.Lot2.9c55dac94.md` : séparer le format CDI (MediaEngine) du démarrage MIL-CD (SegaEmu), consigner la vérification du code et reporter la validation réseau réelle à un chantier indépendant. Aucun commit avant demande explicite.

### Vérification séparée du format et du démarrage

- **CDI / MediaEngine :** aucun lecteur DiscJuggler trouvé dans les sources et les formats optiques. Une constante d'extension dans Sega ne constitue pas un lecteur MediaEngine.
- **Raccordement SegaEmu :** `StorageConstants.DreamcastDiscExtensions` accepte GDI/CUE/CHD et exclut CDI. La liste Flycast accepte CDI mais appartient à cet autre moteur. Le raccordement GD-ROM actuel exige les deux zones de densité ; cela ne prouve pas une absence générale du mécanisme MIL-CD.
- **MIL-CD / SegaEmu :** `Dreamcast.Reios.Contracts.cs` possède déjà `IsMilCd()` (identifiant MIL CD) ; `Dreamcast.Emulator.cs` utilise cette détection pour imposer le BIOS réel. Cette présence partielle ne valide pas toute la chaîne de démarrage MIL-CD.

Décision finale utilisateur : format CDI (MediaEngine) et démarrage MIL-CD (SegaEmu) sont deux sujets distincts, à traiter dans un chantier indépendant. Aucune implémentation dans ce lot BBA. Les mentions antérieures d'attente de binaire ou d'autorisation d'une extension combinée sont remplacées par cette décision ; le CDI est disponible.

La validation dcload de BBA/MAC/ARP/RX/TX/IRQ dans SegaEmu reste **non réalisée**. Le CDI a été validé au démarrage dans Flycast seulement. Les corrections BBA, tests, mesures et réserves restent disponibles dans le worktree ; aucun nouveau test ou benchmark relancé. **Aucun commit créé, conformément à la dernière instruction utilisateur.**

État final du lot autorisé : corrections et preuves conservées, réserve réseau réelle reportée au chantier indépendant. Les cases de validation globale ouvertes ne signifient pas une réussite implicite. Aucun commit ni push. Attente des prochaines instructions conformément à la demande utilisateur.
