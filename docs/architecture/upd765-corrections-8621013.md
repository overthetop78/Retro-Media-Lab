# UPD765 — premier lot après 8621013

- [x] Référence avant modification
  - [x] Créer artifacts/upd765-corrections/bench/Bench.csproj et Program.cs : banc temporaire échéances, octets DMA/PIO, FM/MFM, précompensation et secteurs complets, réutilisant PinFixture.
  - [x] Créer artifacts/upd765-corrections/results/before-<build>-1.jsonl et copies before-<build> : référence Debug/Release, chauffe et cinq répétitions.
- [x] Corrections dans l'ordre utilisateur
  - [x] Modifier Services/Timing/Upd765.Timing.Event.cs : exclure l'échéance de déchargement du lecteur actif.
  - [x] Modifier Services/Transfers/Upd765.Transfer.cs : terminer les mutations avant SetRequest(false).
  - [x] Modifier Services/Dma/Upd765.Dma.Read.cs et Upd765.Dma.Write.cs : vérifier la génération après l'acquittement.
  - [x] Modifier Services/Signals/Upd765.Signal.Input.cs : protéger SetWriteClock après un callback RESET.
  - [x] Modifier Services/Serial/Write/Upd765.Write.Channel.Encoding.cs : table d'entrelacement et encodage FM/MFM proposés ; conserver le CRC existant.
- [x] Rectification de la formule proposee
  - [x] Modifier Services/Serial/Write/Upd765.Write.Channel.Encoding.cs : remplacer data << 2 par data >> 2 ; le precedent chronologique du bit courant se situe deux positions plus haut dans le mot entrelace. Conserver le masque du precedent externe.
- [x] Validation finale
  - [x] Modifier les tests UPD765 existants : échéance suspendue, traces scalaires/groupées, mutations visibles depuis callback, RESET DMA/porte et oracle exhaustif mot/previous.
  - [x] Créer artifacts/upd765-corrections/results/tests-<build>.log : tests NEC concernés Debug/Release uniquement.
  - [x] Créer artifacts/upd765-corrections/results/after-<build>-*.jsonl et before-<build>-2.jsonl : mesures A/B/B/A, signatures et dispersion.
  - [x] Creer artifacts/upd765-corrections/results/stable-*.jsonl : rejouer uniquement les mesures A/B/B/A avec DOTNET_TieredCompilation=0 pour les deux versions ; conserver les premiers resultats trop disperses.
  - [x] Modifier ce document et docs/chips/Controllers/Upd765.md : résultats chiffrés avant/après et réserves.
  - [x] Supprimer le banc temporaire et ses copies binaires après validation ; conserver résultats et références.

## Résultats du premier lot

Les cinq corrections sont appliquées. Le CRC est strictement inchangé. Aucun câblage, autre composant ou architecture modifié.

**247/247 tests réussis en Debug et Release** : les 237 cas existants plus dix cas ciblés. Ils vérifient l'échéance active suspendue et celle d'un autre lecteur, l'identité des octets/résultats et traces IRQ/DRQ/WDATA/WE en avances scalaire/groupée, l'état final visible avant notification, RESET pendant DACK avec ou sans nouvelle génération, et l'impossibilité de rouvrir l'ancienne porte d'écriture. L'oracle exhaustif contient 5 120 combinaisons (256 octets × cinq kinds × FM/MFM × deux previous), avec mot et previous final identiques.

### Rectification du code proposé

La formule MFM fournie avec `data << 2` provoquait cinq échecs (oracle, sérialisation et précompensation). Elle est remplacée par `data >> 2` : le bit chronologiquement précédent est deux positions plus haut dans le mot entrelacé et doit être ramené sur la position du bit courant. Le premier clock dépend toujours du previous externe via le masque 0x4000. Aucun résultat attendu n'a été changé. Le journal de l'essai incorrect est conservé dans tests-Debug-formule-proposee.log.

### Protocole et limites des coûts

Banc identique avant/après, ordre A/B/B/A par build, une chauffe puis cinq répétitions par processus. Valeur affichée : moyenne des deux médianes de cinq répétitions. DOTNET_TieredCompilation=0 uniquement dans les processus de mesure stabilisée, puis environnement restauré ; aucun réglage permanent. Premières mesures avec JIT par paliers conservées sous tiered-* et dans les journaux initiaux, mais non utilisées pour les conclusions finales à cause de leur dispersion.

Les coûts DMA/PIO mesurent les méthodes d'accès et une réactivation contrôlée de la demande par itération ; ils incluent cette préparation et la boucle commune, sans simuler un transfert série par octet. FM/MFM et précompensation utilisent des délégués directs aux méthodes privées, identiques dans les deux versions. Le secteur de 128 octets utilise le banc physique existant PinFixture, y compris sa génération externe de piste et ses signaux : c'est un coût du scénario complet, pas un temps CPU propre au contrôleur.

Signatures identiques sur les accès aux octets, les mots encodés, la précompensation et les secteurs (données reçues, mots émis, compteurs). L'échéance du lecteur actif diffère volontairement : elle ne doit plus renvoyer le compteur suspendu ; la fidélité des traces est vérifiée séparément par le test scalaire/groupé.

| Build | Scénario | Unité | Avant | Après | Écart du coût | Min–max avant | Min–max après |
|---|---|---|---:|---:|---:|---:|---:|
| Debug | event | ns/op | 50.205 | 52.849 | +5.27 % | 43.712–56.968 | 49.493–56.056 |
| Debug | read-dma | ns/octet | 73.602 | 70.402 | -4.35 % | 64.941–79.788 | 61.241–138.008 |
| Debug | write-dma | ns/octet | 67.899 | 80.509 | +18.57 % | 60.243–90.533 | 70.407–113.874 |
| Debug | read-pio | ns/octet | 49.100 | 53.926 | +9.83 % | 42.567–53.580 | 39.864–86.910 |
| Debug | write-pio | ns/octet | 52.840 | 56.316 | +6.58 % | 45.830–59.976 | 45.350–74.621 |
| Debug | fm | ns/mot | 85.108 | 13.882 | -83.69 % | 77.335–115.874 | 10.529–65.422 |
| Debug | mfm | ns/mot | 89.400 | 14.638 | -83.63 % | 83.474–100.628 | 12.107–28.452 |
| Debug | precompensation | ns/op | 146.048 | 73.088 | -49.96 % | 139.312–155.079 | 64.079–79.368 |
| Debug | sector-read-dma | us/transfert | 3124.706 | 3409.606 | +9.12 % | 2984.238–3502.312 | 2911.419–3993.963 |
| Debug | sector-write-dma | us/transfert | 3334.938 | 3751.903 | +12.50 % | 2983.194–3707.319 | 3270.750–4322.381 |
| Debug | sector-read-pio | us/transfert | 3112.875 | 3173.078 | +1.93 % | 2904.850–3513.456 | 2975.012–3725.981 |
| Debug | sector-write-pio | us/transfert | 3402.897 | 3369.363 | -0.99 % | 3174.012–3688.919 | 3196.412–3566.031 |
| Release | event | ns/op | 12.511 | 11.759 | -6.01 % | 10.292–24.957 | 10.597–14.264 |
| Release | read-dma | ns/octet | 15.518 | 14.560 | -6.17 % | 12.008–18.686 | 13.458–19.002 |
| Release | write-dma | ns/octet | 15.838 | 14.157 | -10.61 % | 13.549–19.109 | 12.017–16.954 |
| Release | read-pio | ns/octet | 11.455 | 10.742 | -6.22 % | 10.181–12.879 | 7.935–13.167 |
| Release | write-pio | ns/octet | 10.624 | 8.586 | -19.19 % | 8.852–11.133 | 7.911–11.882 |
| Release | fm | ns/mot | 12.352 | 3.869 | -68.67 % | 10.064–15.083 | 3.417–4.801 |
| Release | mfm | ns/mot | 14.627 | 5.842 | -60.06 % | 13.842–16.842 | 3.606–11.578 |
| Release | precompensation | ns/op | 19.565 | 9.740 | -50.22 % | 18.567–27.732 | 7.269–12.228 |
| Release | sector-read-dma | us/transfert | 574.859 | 515.600 | -10.31 % | 500.087–647.225 | 488.531–777.562 |
| Release | sector-write-dma | us/transfert | 616.744 | 620.781 | +0.65 % | 482.113–818.913 | 473.975–974.831 |
| Release | sector-read-pio | us/transfert | 836.522 | 625.897 | -25.18 % | 502.369–1141.069 | 489.462–832.569 |
| Release | sector-write-pio | us/transfert | 621.462 | 587.263 | -5.50 % | 478.306–1359.112 | 478.256–817.675 |

L'optimisation de l'encodage est conservée : gains répétés sur FM, MFM et la prévisualisation de précompensation ; table partagée de 256 ushort (512 octets de données plus l'en-tête du tableau), aucune allocation dans EncodeWord.

Le lot combiné présente des surcoûts moyens Debug : écriture DMA par octet +18,57 %, secteur écrit DMA +12,50 %, secteur lu DMA +9,12 %. Les plages se chevauchent et le premier passage après est plus lent que le second : les mesures ne permettent pas d'attribuer intégralement ces écarts à une méthode. Les vérifications de génération après callback sont des corrections fonctionnelles nécessaires et restent présentes. Aucun gain global ni absence de régression de performances n'est revendiqué. Aucun autre chantier d'optimisation ouvert.

Les canaux série, commandes, positionnement et sauvegarde/restauration restent à examiner lors des lots ultérieurs ; ce premier lot ne constitue pas un audit complet. Journaux, mesures et signatures conservés dans artifacts/upd765-corrections/results/. Aucun commit automatique.

## Document utilisateur original
# **NEC µPD765 — Audit des corrections**

Commit : [`8621013` — Réorganiser le contrôleur NEC UPD765 par responsabilité](https://github.com/overthetop78/Retro-Media-Lab/commit/862101336f24a97a97f8ac7df1237cbe7f9edb38?utm_source=chatgpt.com)

La nouvelle organisation est correcte :

```
Controllers/NEC/FDC/UPD765/
```

Les canaux de lecture et d'écriture, la gestion des lecteurs, les commandes, le DMA et les signaux disposent désormais de leurs dossiers respectifs.

Le commit annonce **237 tests réussis en Debug et Release**, ainsi que la compilation des consommateurs Acorn et Sega.

**Pas besoin de refaire le découpage.**

## **1. Correction confirmée : échéance de déchargement d'un lecteur actif**

Fichier : `Services/Timing/Upd765.Timing.Event.cs`

Dans `Advance()`, le compteur de déchargement du lecteur actif est volontairement suspendu :

```
if (_unload[unit] <= 0 ||
    Active && unit == _unit)
    continue;
```

Mais `NextEventTicks` continue de prendre en compte cette échéance suspendue.

Cela peut provoquer des découpages temporels inutiles et répétés pendant un transfert.

### **Remplacer intégralement&#x20;**`NextEventTicks`

```
public long NextEventTicks
{
    get
    {
        if (PowerClockStopped)
        {
            return _powerState == Upd765PowerState.Standby
                ? long.MaxValue
                : _powerDelay;
        }

        long next = Math.Min(
            _delay > 0 ? _delay : long.MaxValue,
            _drives.NextEventTicks);

        bool active = Active;

        for (int unit = 0; unit < C.DriveCount; unit++)
        {
            long unload = _unload[unit];

            if (unload > 0 &&
                !(active && unit == _unit) &&
                unload < next)
            {
                next = unload;
            }
        }

        next = Math.Min(next, _writer.NextEventClocks);

        if (_indexSkipClocks > 0)
            next = Math.Min(next, _indexSkipClocks);

        if (_powerState == Upd765PowerState.EnteringStandby)
            next = Math.Min(next, _powerDelay);

        return next;
    }
}
```

Cette correction fait correspondre le calcul des échéances aux compteurs réellement avancés.

Tester un lecteur dont le déchargement est suspendu pendant un transfert, avec comparaison des traces physiques en avance scalaire et groupée.

## **2. Correction : réentrance pendant les transferts**

Fichier : `Services/Transfers/Upd765.Transfer.cs`

Actuellement, `SetRequest(false)` peut déclencher un callback provoquant un RESET. Pourtant, le code continue ensuite de modifier `_terminalCount`.

Il faut terminer toutes les mutations internes avant de publier la notification.

### **Remplacer intégralement&#x20;**`ConsumeRead()`

```
private byte ConsumeRead()
{
    if (_phase != Upd765Phase.Reading || !_request)
        return C.OpenBus;

    byte value = _dataLatch;

    _readBytes[_unit]++;
    _hostOffset++;
    _terminalCount |= _tcPin;

    SetRequest(false);

    return value;
}
```

### **Remplacer intégralement&#x20;**`ConsumeWrite()`

```
private void ConsumeWrite(byte value)
{
    if (_phase != Upd765Phase.Writing || !_request)
        return;

    if (Scanning)
    {
        _readBytes[_unit]++;

        if (_dataLatch != C.ScanMask &&
            value != C.ScanMask)
        {
            _scanEqual &= _dataLatch == value;

            _scanSatisfied &= _command switch
            {
                Upd765Command.ScanLowEqual =>
                    _dataLatch <= value,

                Upd765Command.ScanHighEqual =>
                    _dataLatch >= value,

                _ => _dataLatch == value
            };
        }
    }
    else
    {
        _hostData = value;
        _hostDataReady = true;
    }

    _hostOffset++;

    if (!Formatting)
        _terminalCount |= _tcPin;

    SetRequest(false);
}
```

Aucune allocation ni vérification supplémentaire dans le chemin courant.

## **3. Correction : RESET depuis un acquittement DMA**

Fichiers :

- `Services/Dma/Upd765.Dma.Read.cs`
- `Services/Dma/Upd765.Dma.Write.cs`

`AcknowledgeDma()` déclenche potentiellement `DataRequestChanged`. Le contrôleur peut donc être réinitialisé pendant cette notification.

### **Nouveau&#x20;**`ReadDma()`

```
public byte ReadDma()
{
    if (_resetAsserted ||
        PowerClockStopped ||
        _drives.NonDma)
    {
        return C.OpenBus;
    }

    uint generation = _generation;

    AcknowledgeDma();

    if (generation != _generation ||
        _resetAsserted)
    {
        return C.OpenBus;
    }

    return _phase == Upd765Phase.Result
        ? ReadFifo()
        : ConsumeRead();
}
```

### **Nouveau&#x20;**`WriteDma()`

```
public void WriteDma(byte value)
{
    if (_resetAsserted ||
        PowerClockStopped ||
        _drives.NonDma)
    {
        return;
    }

    uint generation = _generation;

    AcknowledgeDma();

    if (generation != _generation ||
        _resetAsserted)
    {
        return;
    }

    ConsumeWrite(value);
}
```

Conserver le comportement particulier des résultats et du DRQ persistant du µPD765A. Ne pas reproduire aveuglément les restrictions DMA appliquées au 8271.

## **4. Correction : ouverture de la porte d'écriture après RESET**

Fichier : `Services/Signals/Upd765.Signal.Input.cs`

`_writer.SetClock()` peut provoquer une notification qui entraîne une réinitialisation. Le code peut ensuite rouvrir la porte d'écriture de l'ancienne commande.

### **Remplacer intégralement&#x20;**`SetWriteClock()`

```
public void SetWriteClock(bool high)
{
    if (_resetAsserted || PowerClockStopped)
        return;

    bool rising = high && !_writeClockPin;

    _writeClockPin = high;

    if (!rising)
    {
        _writer.SetClock(high);
        return;
    }

    if (_syncGapCells > 0)
        _syncGapCells--;

    if (_writeGapCells <= 0)
    {
        _writer.SetClock(high);
        return;
    }

    _writeGapCells--;

    uint generation = _generation;

    _writer.SetClock(high);

    if (generation != _generation ||
        _resetAsserted)
    {
        return;
    }

    if (_writeGapCells == 0)
        _writer.SetGate(true);
}
```

Le calcul du front montant est également effectué une seule fois.

## **5. Optimisation importante : encodage FM/MFM**

Fichier : `Services/Serial/Write/Upd765.Write.Channel.Encoding.cs`

L'encodeur exécute actuellement une boucle de huit itérations par octet, y compris lors de la prévisualisation des mots suivants pour la précompensation.

Il est possible de supprimer entièrement cette boucle.

### **Remplacer intégralement le fichier**

```
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Enums;

using C = RetroMediaLab.Chips.Controllers.NEC.FDC
    .UPD765.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC
    .UPD765.Services;

internal sealed partial class Upd765WriteChannel
{
    private static readonly ushort[] InterleaveTable =
        CreateInterleaveTable();

    private static ushort[] CreateInterleaveTable()
    {
        var table = new ushort[256];

        for (int i = 0; i < table.Length; i++)
        {
            uint value = (uint)i;

            value = (value | value << 4) & 0x0F0F;
            value = (value | value << 2) & 0x3333;
            value = (value | value << 1) & 0x5555;

            table[i] = (ushort)value;
        }

        return table;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ushort EncodeWord(
        byte value,
        Upd765WriteWordKind kind,
        ref bool previous)
    {
        if (_doubleDensity)
        {
            if (kind is Upd765WriteWordKind.SyncA1
                     or Upd765WriteWordKind.SyncC2)
            {
                ushort sync =
                    kind == Upd765WriteWordKind.SyncA1
                        ? C.MfmA1Word
                        : C.MfmC2Word;

                previous = (sync & C.LowBit) != 0;

                return sync;
            }

            uint data = InterleaveTable[value];

            uint clocks =
                ~(data | (data << 2)) & 0x5555u;

            // Le premier bit dépend du dernier bit
            // de données du mot précédent.
            if (previous)
                clocks &= ~0x4000u;

            previous = (value & 1) != 0;

            return (ushort)(data | (clocks << 1));
        }

        int fmClocks = kind switch
        {
            Upd765WriteWordKind.FmAddress =>
                C.FmAddressClock,

            Upd765WriteWordKind.FmIndex =>
                C.FmIndexClock,

            _ => C.FmOrdinaryClock
        };

        previous = (value & 1) != 0;

        return (ushort)(
            InterleaveTable[value] |
            (InterleaveTable[fmClocks] << 1));
    }
}
```

| Caractéristique                 | Avant     | Après      |
| ------------------------------- | --------- | ---------- |
| Itérations par mot              | 8         | 0          |
| Mémoire partagée supplémentaire | 0         | 512 octets |
| Allocation par transfert        | 0         | 0          |
| Synchronisation A1/C2           | Conservée | Conservée  |
| Continuité MFM entre mots       | Conservée | Conservée  |

Tester exhaustivement toutes les combinaisons :

- 256 valeurs d'octet.
- Tous les `Upd765WriteWordKind`.
- FM et MFM.
- Les deux valeurs de `previous`.

Comparer le mot produit **et** la valeur finale de `previous`.

## **6. CRC : ne pas remplacer inutilement l'existant**

Contrairement au 8271, le µPD765 possède déjà un calcul CRC par octet sans boucle :

```
internal static ushort Add(ushort crc, byte value)
{
    var folded = (crc >> C.BitsPerByte) ^ value;
    folded ^= folded >> C.CrcFoldNibbleShift;

    return (ushort)(
        (crc << C.BitsPerByte) ^
        (folded << C.CrcFoldHighShift) ^
        (folded << C.CrcFoldMiddleShift) ^
        folded);
}
```

**Conserver cette implémentation pour le moment.** Une table CRC n'apporterait pas nécessairement un gain comparable au 8271.

## **7. Validation du premier lot**

| Scénario                    | Mesures Debug et Release |
| --------------------------- | ------------------------ |
| Échéances                   | ns/op                    |
| Lecture DMA/non-DMA         | ns/octet                 |
| Écriture DMA/non-DMA        | ns/octet                 |
| Encodage FM                 | ns/mot                   |
| Encodage MFM                | ns/mot                   |
| Précompensation             | ns/op                    |
| Transfert sectoriel complet | µs/transfert             |

Relancer les 237 tests existants et ajouter uniquement les contrôles ciblés des corrections ci-dessus.

**Premier lot uniquement.** Aucun changement de câblage, d'architecture ou d'autre puce.

Il reste à examiner les canaux série, la gestion des commandes, le positionnement et l'absence de sauvegarde/restauration du contrôleur. Le code proposé n'a pas encore été compilé ni testé ; aucun gain chiffré n'est revendiqué.
