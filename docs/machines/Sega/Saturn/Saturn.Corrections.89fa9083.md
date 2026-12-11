# Saturn et SH7034 — suite de la revue 89fa9083

## Plan concret, ordre fourni

- [x] 1. ITU
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH1/SH7034/Services/ITU/Sh7034.Itu.Timer.cs` : ne pas avancer un timer arrêté ou un budget nul, intervalle de comparaison semi-ouvert et vecteurs/priorités propres au canal, après vérification du manuel.
- [x] 2. DMA SH7034
  - [x] Modifier `SH7034/Services/DMA/Sh7034.Dma.Transfer.cs` : incréments 8/16 bits, référence de canal hors boucle et interruptions propres au canal ; préserver les callbacks et conserver une référence de performances avant modification.
- [x] 3. Dernière entrée TOC
  - [x] Modifier `Hardware/CD/Drive/Services/Saturn.Cd.Drive.Toc.cs` : transmettre la dernière entrée avant de produire le statut Idle à l'appel suivant.
- [x] 4. CDDA invalide
  - [x] Modifier `Hardware/CD/Drive/Services/Saturn.Cd.Drive.Command.cs` : effacer le tampon et ne publier le CDDA que si la lecture a réussi ; conserver FAD/read-ahead.
- [x] 5. Lecteur vide et démontage
  - [x] Modifier `Hardware/CD/Media/Saturn.Disc.Drive.cs` : effacer les secteurs et sous-canaux vides, remettre à zéro les tables et compteurs TOC au démontage et protéger les destinations des lectures TOC.
- [x] 6. Copie DMA lecteur
  - [x] Modifier `Hardware/CD/Drive/Services/Saturn.Cd.Drive.Dma.cs` : copie groupée par inversion des mots, en séparant le segment contigu du bouclage, sans retirer les validations existantes.
- [ ] 7. Validation ciblée et LLE
  - [x] Compléter `tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/SH1/Sh7034.Peripherals.Tests.cs` avec les attentes ITU/DMA indépendantes ; compléter les tests CD existants avec dernière entrée TOC, erreur CDDA, lecteur vide/démontage et copie contiguë/bouclée.
  - [x] Créer `artifacts/saturn-89fa9083-check/` pour les copies de référence et le banc ponctuel DMA/lecture LLE ; conserver les résultats sous `artifacts/saturn-89fa9083-results/`, puis supprimer le banc après validation.
  - [x] Modifier ce document avec les mesures Debug/Release, les contrôles réellement passés et l'essai LLE CDB 1.06 ; ne modifier ni SCI acquis, ni MediaEngine, ni instructions SH2.

## Revue technique fournie
J'ai récupéré le commit [`89fa9083`](https://github.com/overthetop78/Retro-Media-Lab/commit/89fa9083bd965ce4b3dc0fa077f6f036f32a95f5?utm_source=chatgpt.com) — **Corriger le CD Saturn et optimiser les périphériques SH7034**.

Le découpage du SH7034 est maintenant cohérent. Les précédentes corrections sont présentes, mais il reste plusieurs erreurs fonctionnelles, dont certaines pourraient affecter le démarrage LLE.

# **1. SH7034 — Corriger le timer ITU lorsqu'il est arrêté**

Fichier :

`src/RetroMediaLab.Chips/CPU/Hitachi/SH1/SH7034/Services/ITU/Sh7034.Itu.Timer.cs`

Le code actuel initialise `newTcnt` à zéro, même lorsque le timer est arrêté.

```
ushort oldTcnt = timer.Tcnt;
ushort newTcnt = 0;

bool counting = (_itu.Tstr & (1 << channel)) != 0;

if (counting)
    newTcnt = UpdateTcntFast(ref timer, cycles);
```

Cela provoque trois problèmes :

- Le compteur peut être remis à zéro alors que le timer est arrêté.
- Des comparaisons GRA/GRB sont effectuées sans progression du compteur.
- Des interruptions peuvent être déclenchées artificiellement.

## **Nouveau code complet de&#x20;**`TickTimerFast()`

```
internal void TickTimerFast(int channel, int cycles)
{
    if (cycles <= 0 ||
        (_itu.Tstr & (1 << channel)) == 0)
    {
        return;
    }

    ref TimerChannel timer = ref _itu.Channels[channel];

    ushort oldTcnt = timer.Tcnt;

    ushort newTcnt = UpdateTcntFast(ref timer, cycles);

    if (oldTcnt == newTcnt)
        return;

    bool graMatch = CheckGrRange(
        timer.Gra, oldTcnt, newTcnt);

    bool grbMatch = CheckGrRange(
        timer.Grb, oldTcnt, newTcnt);

    int vector = 80 + channel * 4;

    int priority = channel switch
    {
        0 => (Iprc >> 4) & 0xF,
        1 => Iprc & 0xF,
        2 => (Iprd >> 12) & 0xF,
        3 => (Iprd >> 8) & 0xF,
        4 => (Iprd >> 4) & 0xF,
        _ => 0
    };

    if ((timer.Tier & 4) != 0 &&
        newTcnt < oldTcnt)
    {
        timer.Tsr |= 4;

        sendInterrupt(vector + 2, priority);
    }

    if (graMatch)
    {
        switch (timer.Tior & 7)
        {
            case 0:
                timer.Tsr |= 1;

                if (((timer.Tcr >> 5) & 3) == 1)
                    newTcnt = 0;

                if ((timer.Tier & 1) != 0)
                    sendInterrupt(vector, priority);

                break;

            case 1:
                timer.Tsr &= 0xFD;
                break;

            case 2:
                timer.Tsr |= 2;
                break;
        }
    }

    if (grbMatch)
    {
        switch ((timer.Tior >> 4) & 7)
        {
            case 0:
                timer.Tsr |= 2;

                if (((timer.Tcr >> 5) & 3) == 2)
                    newTcnt = 0;

                if ((timer.Tier & 2) != 0)
                    sendInterrupt(vector + 1, priority);

                break;

            case 1:
                timer.Tsr &= 0xFD;
                break;

            case 2:
                timer.Tsr |= 2;
                break;
        }
    }

    timer.Tcnt = newTcnt;
}
```

Cette proposition corrige également les vecteurs d'interruption actuellement codés en dur sur le canal 4.

Attention : elle ne constitue pas encore une implémentation complète de l'ITU. Les passages multiples par zéro, les remises à zéro intermédiaires et les modes de sortie doivent encore être confrontés au manuel Hitachi.

## **Précision sur la fidélité matérielle de l'ITU**

Le [manuel Hitachi SH7032/SH7034, section 10](https://www.renesas.com/en/document/mah/sh7032-sh7034-hardware-manual?utm_source=chatgpt.com) confirme un autre défaut : le signal de comparaison est généré lorsque le compteur quitte la valeur correspondant à GRA ou GRB, au cycle suivant. La méthode actuelle inclut les deux extrémités de l'intervalle.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://manuals.plus\&sz=32)

manuals.plus+1



Pour un parcours sans remise à zéro intermédiaire et avec moins de 65 536 incréments, il faut remplacer `CheckGrRange()` par :

```
private static bool CheckGrRange(
    ushort gr,
    ushort oldTcnt,
    ushort newTcnt)
{
    if (newTcnt < oldTcnt)
        return gr >= oldTcnt || gr < newTcnt;

    return gr >= oldTcnt && gr < newTcnt;
}
```

C'est une première correction. Une gestion complète par échéances devra remplacer à terme cette approximation, notamment lorsque le compteur est remis à zéro après une comparaison.

# **2. SH7034 — Corriger le DMA et réduire son coût Debug**

Fichier :

`SH1/SH7034/Services/DMA/Sh7034.Dma.Transfer.cs`

Le code actuel présente plusieurs défauts :

- Les incréments d'adresse sont toujours de deux octets, même pour les transferts de huit bits.
- Le vecteur d'interruption est toujours 74, quel que soit le canal.
- Le canal DMA est recherché dans le tableau à chaque itération.

Il faut distinguer les accès octet et mot et conserver la référence du canal hors de la boucle.

## **Nouveau fichier complet proposé**

```
using static RetroMediaLab.Chips.CPU.Hitachi.SH1
    .SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Services;

public sealed partial class Sh7034<TBus>
{
    private void ExecuteDmaChannel(
        int channelIndex,
        int cycles)
    {
        if (cycles <= 0)
            return;

        ref DmaChannel channel =
            ref _dmac[channelIndex];

        while (cycles-- > 0)
        {
            ushort control = channel.Chcr;

            if ((_dmaor & 7) != 1 ||
                (control & 3) != 1)
            {
                return;
            }

            int mode = (control >> 8) & 0xF;

            if (mode is not (2 or 3))
                return;

            if (!dmaRequest())
                continue;

            bool wordSize = (control & 8) != 0;

            int width = wordSize ? 2 : 1;

            int sourceIncrement =
                ((control >> 12) & 3) switch
                {
                    1 => width,
                    2 => -width,
                    _ => 0
                };

            int destinationIncrement =
                (control >> 14) switch
                {
                    1 => width,
                    2 => -width,
                    _ => 0
                };

            if (wordSize)
            {
                ushort value = Read16(channel.Sar);
                Write16(channel.Dar, value);
            }
            else
            {
                byte value = Read8(channel.Sar);
                Write8(channel.Dar, value);
            }

            unchecked
            {
                channel.Sar += (uint)sourceIncrement;
                channel.Dar += (uint)destinationIncrement;
                channel.Tcr--;
            }

            if (channel.Tcr != 0)
                continue;

            channel.IsActive = false;
            channel.Chcr |= 2;

            if ((channel.Chcr & 4) != 0)
            {
                int vector = 72 + channelIndex * 2;

                int priority = channelIndex switch
                {
                    0 or 1 => (Iprc >> 12) & 0xF,
                    2 or 3 => (Iprc >> 8) & 0xF,
                    _ => 0
                };

                sendInterrupt(vector, priority);
            }
        }
    }

    public void ExecuteDma(int cycles)
    {
        ExecuteDmaChannel(1, cycles);
    }

    internal void AssertDreq(int channelIndex)
    {
        if (!_dmac[channelIndex].IsActive)
            InitializeDma(channelIndex);

        ExecuteDmaChannel(channelIndex, 1);
    }
}
```

Les corrections d'adressage doivent être validées sur les transferts 8/16 bits. Le décodage des priorités et des vecteurs doit être contrôlé contre la table 5.3 du manuel avant intégration définitive.

Ne pas comparer les signatures des transferts huit bits corrigés à celles de l'ancien comportement erroné : il faut utiliser des résultats attendus indépendants.

Pour les performances, le déplacement de la référence du canal hors de la boucle devrait notamment réduire le coût Debug, mais cela reste à mesurer.

Les vecteurs et les priorités DMA proposés sont bien confirmés par la table 5.3 du manuel Hitachi.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://manuals.plus\&sz=32)

manuals.plus



# **3. Saturn LLE — Corriger la dernière entrée de la TOC**

Fichier :

`Hardware/CD/Drive/Services/Saturn.Cd.Drive.Toc.cs`

J'ai identifié une erreur potentiellement importante pour le firmware SH-1.

Dans `DoToc()`, lorsque la dernière entrée est préparée, son contenu est immédiatement écrasé par `MakeStatusData()`.

Le firmware ne reçoit donc jamais normalement cette dernière entrée TOC.

## **Nouveau code complet**

```
private void DoToc()
{
    _communication = CommunicationState.NoTransfer;

    if (_drive.TocEntry >= _drive.NumTocEntries)
    {
        _drive.State.CurrentOperation =
            (byte)StatusOperation.Idle;

        MakeStatusData(
            _drive.State,
            _drive.StateData);

        return;
    }

    _drive.State.CurrentOperation =
        (byte)StatusOperation.ReadToc;

    SaturnCdInterface.Toc10Entry entry =
        _drive.Toc[_drive.TocEntry++];

    Span<byte> data = _drive.StateData;

    data[0] = (byte)StatusOperation.ReadToc;
    data[1] = entry.ControlAddress;
    data[2] = entry.TrackNumber;
    data[3] = entry.Point;
    data[4] = entry.Minute;
    data[5] = entry.Second;
    data[6] = entry.Frame;
    data[7] = entry.Zero;
    data[8] = entry.PointMinute;
    data[9] = entry.PointSecond;
    data[10] = entry.PointFrame;

    SetChecksum(data);
}
```

La transition vers `Idle` intervient désormais lors de l'appel suivant, après transmission de la dernière entrée.

C'est une correction du flux de communication existant. Il faudra confronter cette séquence au protocole réel du lecteur avant d'affirmer qu'elle résout le démarrage LLE.

# **4. Saturn CD — Empêcher la transmission de données audio invalides**

Fichier :

`Hardware/CD/Drive/Services/Saturn.Cd.Drive.Command.cs`

## **Code actuel**

```
if (isAudio)
{
    Span<byte> buffer = stackalloc byte[2448];

    CdInterface.ReadSectorFad(
        _drive.DiscFad, buffer);

    receiveCdda(buffer);

    _drive.DiscFad++;

    CdInterface.ReadAheadFad(_drive.DiscFad);
}
else
    DoDataRead();
```

Le résultat de `ReadSectorFad()` n'est pas contrôlé. En cas d'échec, des données non initialisées peuvent être transmises au CDDA.

## **Nouveau code**

```
if (isAudio)
{
    Span<byte> buffer = stackalloc byte[2448];

    buffer.Clear();

    if (CdInterface.ReadSectorFad(
        _drive.DiscFad, buffer) != 0)
    {
        receiveCdda(buffer);
    }

    _drive.DiscFad++;

    CdInterface.ReadAheadFad(_drive.DiscFad);
}
else
{
    DoDataRead();
}
```

La progression du lecteur reste inchangée. Aucun nouveau comportement de retry n'est inventé.

# **5. Saturn CD — Nettoyer les sous-canaux du lecteur vide**

Fichier :

`Hardware/CD/Media/Saturn.Disc.Drive.cs`

## **Code actuel**

```
private static int EmptyRead(
    uint fad,
    Span<byte> destination)
{
    destination[..2352].Clear();
    return 1;
}
```

Les 96 octets des sous-canaux restent inchangés lorsque la destination contient 2448 octets.

## **Nouveau code complet**

```
private static int EmptyRead(
    uint fad,
    Span<byte> destination)
{
    if (destination.Length is not (2352 or 2448))
        return 0;

    destination.Clear();

    return 1;
}
```

Cela empêche la réutilisation accidentelle d'anciens sous-canaux lors d'une lecture du périphérique vide.

# **6. Saturn CD — Corriger l'état résiduel après démontage**

Dans le même fichier, `Deinitialize()` libère le disque mais conserve les anciennes tables TOC.

## **Nouveau code complet**

```
private void Deinitialize()
{
    var previous = _disc;

    _disc = null;
    _starts = [];

    Array.Fill(_toc, uint.MaxValue);
    Array.Clear(_toc10);

    _toc10Count = 0;

    previous?.Dispose();
}
```

Remplacer également les méthodes de lecture TOC :

```
private int ReadToc(Span<uint> destination)
{
    if (_disc is null)
        return 0;

    if (destination.Length < _toc.Length)
        return 0;

    _toc.CopyTo(destination);

    return 408;
}

private int ReadToc10(
    Span<SaturnCdInterface.Toc10Entry> destination)
{
    if (_disc is null ||
        destination.Length < _toc10Count)
    {
        return 0;
    }

    _toc10.AsSpan(0, _toc10Count)
        .CopyTo(destination);

    return _toc10Count;
}
```

Les lectures TOC ne retournent plus les informations d'un disque précédemment démonté.

# **7. SH7034 — Optimisation du DMA lecteur CD**

Fichier :

`Hardware/CD/Drive/Services/Saturn.Cd.Drive.Dma.cs`

Le transfert actuel effectue pour chaque mot :

- Deux lectures d'octets.
- Une reconstruction du mot.
- Un masquage de l'adresse.
- Un appel à `WriteWordWordSwapped()`.

La RAM utilise déjà une représentation Word Swapped. Il est donc possible d'effectuer une transformation groupée des données, en séparant le chemin contigu du franchissement de la limite mémoire.

Ajouter :

```
using System.Buffers.Binary;
using System.Runtime.InteropServices;
```

## **Nouvelle méthode complète**

```
private static void CopyDmaWords(
    ReadOnlySpan<byte> source,
    Span<byte> ram,
    int destination)
{
    int firstLength = Math.Min(
        source.Length,
        ram.Length - destination);

    CopyWords(
        source[..firstLength],
        ram.Slice(destination, firstLength));

    if (firstLength < source.Length)
    {
        CopyWords(
            source[firstLength..],
            ram[..(source.Length - firstLength)]);
    }
}

private static void CopyWords(
    ReadOnlySpan<byte> source,
    Span<byte> destination)
{
    if (!BitConverter.IsLittleEndian)
    {
        source.CopyTo(destination);
        return;
    }

    ReadOnlySpan<ushort> input =
        MemoryMarshal.Cast<byte, ushort>(source);

    Span<ushort> output =
        MemoryMarshal.Cast<byte, ushort>(destination);

    BinaryPrimitives.ReverseEndianness(
        input, output);
}
```

## **Remplacer la boucle DMA actuelle**

```
for (int i = 0; i < words * 2; i += 2)
{
    WriteWordWordSwapped(
        memory.Sh1Dram,
        (destination + (uint)i) & 0x7FFFF,
        (ushort)((buffer[12 + i] << 8) |
                  buffer[13 + i]));
}
```

Par :

```
CopyDmaWords(
    buffer.Slice(12, words * 2),
    memory.Sh1Dram,
    (int)destination);
```

Conserver impérativement les validations existantes de longueur et d'alignement.

Cette optimisation permet à .NET d'utiliser son implémentation optimisée de `ReverseEndianness`, potentiellement vectorisée, sans écrire nous-mêmes de code SSE2 ou AVX2.

# **8. Bilan des optimisations déjà acquises**

| Opération | Avant Release | Après Release | Gain    |
| --------- | ------------- | ------------- | ------- |
| SCI actif | 2 111 ns      | 97,77 ns      | 95,37 % |
| DMA actif | 7 646 ns      | 5 302 ns      | 30,66 % |

Le SCI est désormais environ **21,6 fois plus rapide** sur le scénario mesuré.

Il ne faut plus modifier ce chemin sans défaut matériel identifié.

# **9. Ordre des prochaines interventions**

| Priorité | Intervention                             |
| -------- | ---------------------------------------- |
| 1        | ITU : compteur arrêté et comparaisons    |
| 2        | DMA : incréments et interruptions        |
| 3        | TOC : dernière entrée écrasée            |
| 4        | CDDA : gestion des erreurs               |
| 5        | Lecteur vide et démontage                |
| 6        | DMA lecteur : copie groupée              |
| 7        | Validation LLE avec le firmware CDB 1.06 |

**Les priorités sont maintenant la fidélité matérielle et le démarrage LLE**, plutôt que la recherche systématique de quelques nanosecondes.

Les codes proposés reposent sur les sources du commit réel, mais je ne les ai pas compilés ni benchmarkés. La correction complète des timers ITU, notamment leurs événements multiples et leurs modes de sortie, reste ouverte. Le surcoût DMA Debug devra également être remesuré.

Aucune modification de MediaEngine ni du SH-2 générique dans ce lot.
## Vérifications préalables et limites

Le [manuel Renesas SH7032/SH7034](https://www.renesas.com/en/document/mah/sh7032-sh7034-hardware-manual), table 5.3 (pages imprimées 72–73), confirme DMAC0/1/2/3 = 72/74/76/78, IPRC[15:12] pour 0/1 et IPRC[11:8] pour 2/3. Les sources ITU suivent 80 + canal × 4, puis +0/+1/+2 pour A/B/overflow, avec IPRC ou IPRD selon le canal. Le §10.3.4, figure 10.22 (page 262), confirme la comparaison à la sortie de la valeur correspondante.

La référence de canal DMA est conservée hors boucle, mais CHCR est relu après le callback DREQ pour préserver le comportement existant en cas de modification réentrante. Les incréments 8 bits sont évalués contre des adresses attendues indépendantes, pas contre le défaut antérieur.

L'ITU reste une correction ciblée : les budgets couvrant un tour complet, les remises à zéro intermédiaires, les modes de sortie et les écritures réentrantes après IRQ ne sont pas déclarés intégralement émulés par ce lot. Le SCI acquis n'est pas modifié.
### Finitions du lot
- [x] Modifier `SH7034/Services/ITU/Sh7034.Itu.Timer.cs` et `SH7034/Services/DMA/Sh7034.Dma.Transfer.cs` : retirer les espaces de fin de ligne introduits par le texte collé, sans changement de code.
- [x] Compléter ce document avec les résultats ciblés et les réserves restantes ; conserver les JSON et la capture native.
- [x] Supprimer `artifacts/saturn-89fa9083-check/` après vérification de l'absence de processus actif, en conservant `artifacts/saturn-89fa9083-results/`.

## Bilan mesuré du lot — 11 décembre 2026

### Validation ciblée

Les compilations concernent Chips, SegaEmu et les projets des contrôles ciblés. Aucune campagne générale, aucune modification de MediaEngine ou des instructions SH2 ; le fichier SCI acquis est inchangé.

- **17 contrôles SH7034 passent dans chaque build** : cinq canaux arrêtés/budgets nuls ou négatifs, cinq canaux comparés aux frontières GRA/GRB/overflow avec leurs propres priorités, préscalers /2 /4 /8, matrice de 72 configurations DMA (quatre canaux × deux largeurs × trois modes source × trois modes destination), modification CHCR depuis DREQ et contrôles précédents de callbacks série/DMA. Le canal en référence hors boucle demeure valide pendant les callbacks : le tableau est conservé par le composant.
- **21 contrôles CD passent dans chaque build** : les fenêtres sectorielles et limites DMA précédentes, copie contiguë et bouclée maximale, dernier paquet TOC (contenu, checksum, puis Idle), succès/échec CDDA avec FAD et read-ahead inchangés, tampons vides de 2352/2448 octets et tailles refusées, TOC après démontage et destinations insuffisantes. Le contrôle de démontage vérifie l'effacement avant l'appel Dispose du disque détenu par le lecteur.
- Les transferts 8 bits sont évalués contre les adresses attendues indépendantes ; aucune conservation du mauvais incrément antérieur n'est demandée aux empreintes.
- La copie CD optimisée produit exactement le même tampon RAM complet que la boucle de référence dans le chemin contigu comme dans le chemin bouclé.

### Protocole intrinsèque

Référence : fichiers exacts du commit 89fa9083 (DMA/ITU), compilés avec les mêmes bus et callbacks synthétiques que le code courant. Debug/Release, tiering désactivé explicitement, chauffe de 100 appels et cinq passages par version alternés A/B/B/A, médiane. Le DMA actif est mesuré en mots de 16 bits, dont le comportement doit rester identique ; configuration des registres comprise dans le lot de 1024 transferts. Les compteurs de traces remplacent les listes d'IRQ du banc précédent : ne pas comparer directement ces nombres aux médianes de l'ancien lot.

La mesure CD isole la phase de copie de 2048 octets : elle exclut lecture du média, décodage, validation et acquittement DMA. Les références ITU utilisent le même état initial, mais le timer arrêté est volontairement corrigé : on ne réclame pas l'identité de son compteur erroné antérieur. Les min/max et les charges sont conservés dans les JSON et journaux `artifacts/saturn-89fa9083-results/`.

| Build | Charge | Avant (ns/lot) | Après (ns/lot) | Réduction du coût |
|---|---|---:|---:|---:|| Debug | CD DMA contiguous / 2048 bytes | 14045,75 | 94,25 | 99,33 % |
| Debug | CD DMA wrapped / 2048 bytes | 14069,29 | 112,53 | 99,20 % |
| Debug | DMA completion / 1 word then idle | 144,78 | 144,97 | -0,13 % |
| Debug | DMA disabled / 1024 cycles | 14,88 | 16,26 | -9,27 % |
| Debug | DMA no DREQ / 1024 cycles | 6913,60 | 6236,20 | 9,80 % |
| Debug | DMA word active / 1024 words | 31272,65 | 35615,70 | -13,89 % |
| Debug | ITU active / 1 cycle | 29,74 | 34,78 | -16,94 % |
| Debug | ITU stopped / 1 cycle | 28,48 | 7,06 | 75,21 % |
| Release | CD DMA contiguous / 2048 bytes | 703,02 | 66,46 | 90,55 % |
| Release | CD DMA wrapped / 2048 bytes | 895,61 | 86,96 | 90,29 % |
| Release | DMA completion / 1 word then idle | 33,65 | 31,89 | 5,23 % |
| Release | DMA disabled / 1024 cycles | 3,67 | 3,88 | -5,72 % |
| Release | DMA no DREQ / 1024 cycles | 2117,10 | 1662,15 | 21,49 % |
| Release | DMA word active / 1024 words | 4566,65 | 4082,05 | 10,61 % |
| Release | ITU active / 1 cycle | 7,40 | 7,66 | -3,50 % |
| Release | ITU stopped / 1 cycle | 8,05 | 3,39 | 57,84 % |

Les coûts des chemins inactifs très courts et de certaines lignes dont les plages se recouvrent ne permettent pas d'annoncer un gain fin. Le DMA actif Debug régresse de **13,89 %** dans ce banc ; l'ITU actif Debug de **16,94 %** et Release de **3,50 %**. Ces différences sont conservées et ne sont pas dissimulées par les gains de copie CD. Les corrections d'adressage, de vecteurs et de timing restent prioritaires ; aucun retrait de correction matérielle pour récupérer les anciens chiffres.

### Essai LLE CDB 1.06

Même image Sega Rally Europe, BIOS EUR, PAL, SCSP Legacy, DSP interprété, CD Block LLE activé ; firmware identifié au lot précédent comme CDB 1.06 par SHA-1 `b3c20fbe57cd2eb595e9edac86817e5948dccae4`. Après 800 images, la capture native 320 × 256 ouverte et inspectée reste uniforme, sans échantillon audio non nul sur les 100 dernières images. Empreinte vidéo `F5E1E648CD717449B4CD55402C6ED9F11BFB6A63A4F2953106A85A59A755EB25`, identique à l'échec du lot précédent.

Les PC et états ITU/DMA/SCI aux images 100, 400 et 800 sont conservés dans `LLE.Release.json`, la capture dans `LLE.Release.png`. Cela ne démontre ni un démarrage réussi, ni la cause exacte du blocage. **La validation du jeu en LLE reste ouverte.** Aucun résultat FPS de gameplay n'est attribué à cette scène uniforme et aucun correctif SH2 générique n'est ajouté pour la masquer.

Les limitations de l'ITU indiquées dans la revue restent ouvertes : événements multiples, tours complets, remises à zéro intermédiaires et modes de sortie. Ce lot ne prétend pas les implémenter intégralement.

Commit demandé le 11 décembre 2026 ; aucun push demandé. Les réserves ci-dessus restent ouvertes.
Nettoyage effectué après vérification de l'absence de processus actif : sources de référence, banc, hôte LLE et DLL temporaires supprimés. Les rapports et captures restent sous artifacts/saturn-89fa9083-results. Aucun test ni build relancé après ce nettoyage. L'étape 7 reste ouverte uniquement pour le démarrage effectif du jeu en LLE.

## Enregistrement demandé
- [x] Préparer le document pour le commit du lot courant.
  - [x] Modifier Saturn.Corrections.89fa9083.md pour consigner la demande sans clôturer les réserves matérielles ou de performances.
