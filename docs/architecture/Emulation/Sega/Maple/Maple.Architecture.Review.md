J'ai récupéré le dernier commit de `osd-support` : [`852815ef`](https://github.com/overthetop78/Retro-Media-Lab/commit/852815ef31377ec7cfbc31a1e30e1054ca22e840?utm_source=chatgpt.com).

La première restructuration a déjà été appliquée.

| Partie                         | État constaté                     |
| ------------------------------ | --------------------------------- |
| JVS et ses 21 variantes        | Déplacés et découpés              |
| RFID                           | Déplacé et découpé                |
| MIE                            | Déplacé et découpé                |
| Périphériques Dreamcast        | Déplacés                          |
| Configuration Maple            | Déplacée                          |
| Contrôleur DMA Holly           | Toujours dans Holly               |
| `Chips/Controllers/Sega/Maple` | **12 fichiers restent à traiter** |

Il ne faut donc surtout pas recommencer les déplacements déjà réalisés.

## **1. Corriger la dépendance de Holly vers MapleDevice**

C'est la principale erreur restante.

Actuellement, dans `Holly.Maple.Dma.Transfer.cs` :

```
MapleDevice? device =
    _holly.Maple.ResolveDevice(bus, recipient, out uint port);
```

Puis :

```
outputLength = device.RawDma(
    data, payloadLength * sizeof(uint), output);
```

Holly dépend ainsi directement d'une classe de périphérique qui contient également :

- La configuration du joueur.
- Le port logique.
- La sérialisation du périphérique.
- Son type.
- Les données persistantes.
- La gestion de sa connexion.

**Holly n'a pas besoin de connaître tout cela.**

Il lui faut uniquement un contrat de communication avec le périphérique.

### **Nouveau fichier**

`Chips/Controllers/Sega/Holly/Interfaces/IHolly.Maple.Device.cs`

```
namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public unsafe interface IHollyMapleDevice
{
    uint RawDma(
        uint* input,
        uint inputLength,
        uint* output);

    bool GetLightGunPosition();
}
```

### **Remplacement de IMaple.Bus.cs**

Déplacer et renommer vers :

`Chips/Controllers/Sega/Holly/Interfaces/IHolly.Maple.Bus.cs`

```
namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public interface IHollyMapleBus
{
    IHollyMapleDevice? ResolveDevice(
        uint bus,
        uint recipient,
        out uint port);

    IHollyMapleDevice? GetMainDevice(uint bus);

    void PrepareTransfer();
    void Reset(bool hard);
    void Terminate();
}
```

`GetAttachedDevices()` ne concerne pas directement Holly : il sert à construire les réponses des périphériques Maple. Il doit rester dans un contrat spécifique au bus côté SegaEmu.

## **2. Modifications dans Holly**

### `Services/Holly.cs`

Remplacer :

```
public Holly(IHollyHost host, IHollyPvrDevice graphics, IMapleBus maple)
```

Par :

```
public Holly(IHollyHost host, IHollyPvrDevice graphics, IHollyMapleBus maple)
```

Même remplacement pour le type de la propriété `Maple`.

### `Services/Maple/Holly.Maple.Dma.Transfer.cs`

Remplacer les deux occurrences de :

```
MapleDevice? device
```

Par :

```
IHollyMapleDevice? device
```

Supprimer ensuite les imports suivants de tous les fichiers Holly concernés :

```
using RetroMediaLab.Chips.Controllers.Sega.Maple;
```

Le fonctionnement du DMA reste strictement identique.

## **3. Destination définitive des 12 fichiers restants**

Pour simplifier les chemins :

- **Holly** = `src/RetroMediaLab.Chips/Controllers/Sega/Holly/`
- **Maple** = `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Hardware/Maple/`

| Fichier actuel dans Chips/Maple                  | Destination                              |
| ------------------------------------------------ | ---------------------------------------- |
| `Constants/Maple.Bus.Constants.cs`               | À répartir entre Holly et Maple          |
| `Constants/Maple.Protocol.Constants.cs`          | Maple → `Constants/`                     |
| `Contracts/Maple.Message.cs`                     | Maple → `Contracts/`                     |
| `Enums/Maple.Device.Type.cs`                     | Maple → `Enums/`                         |
| `Interfaces/IMaple.Bus.cs`                       | Holly → `Interfaces/IHolly.Maple.Bus.cs` |
| `Services/Devices/Maple.Base.Dma.cs`             | Maple → `Services/Devices/`              |
| `Services/Devices/Maple.Base.cs`                 | Maple → `Services/Devices/`              |
| `Services/Devices/Maple.Device.Helper.cs`        | Supprimer après remplacement             |
| `Services/Devices/Maple.Device.cs`               | Maple → `Services/Devices/`              |
| `Services/Protocol/Maple.Base.Read.cs`           | Maple → `Services/Protocol/`             |
| `Services/Protocol/Maple.Base.Write.cs`          | Maple → `Services/Protocol/`             |
| `Services/Protocol/Maple.Protocol.Endianness.cs` | Maple → `Services/Protocol/`             |

Après déplacement, remplacer leur namespace par :

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
```

Contrairement au plan précédent, `MapleMessage` et `MapleProtocol` n'ont pas besoin de rejoindre Holly : le code DMA de Holly manipule directement les mots de 32 bits.

## **4. Correction des constantes**

`Maple.Bus.Constants.cs` contient actuellement :

```
public static class MapleBusConstants
{
    public const int PortCount = 4;
    public const int DmaOutputWordCount = 1024 / sizeof(uint);
}
```

Holly possède déjà ses propres constantes DMA.

Conserver uniquement les constantes de topologie du bus côté SegaEmu et vérifier les consommateurs de `DmaOutputWordCount` avant de supprimer une éventuelle duplication.

## **5. Raccordement du bus dans SegaEmu**

Dans Maple, créer :

`Interfaces/IMaple.Bus.cs`

```
using RetroMediaLab.Chips.Controllers.Sega.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public interface IMapleBus : IHollyMapleBus
{
    uint GetAttachedDevices(uint bus);
}
```

Dans `Services/Devices/Maple.Device.cs`, remplacer les deux déclarations de classe partielle par une seule classe regroupant les membres existants, avec :

```
public abstract unsafe partial class MapleDevice
    : IDisposable, IHollyMapleDevice
```

Dans `Services/Maple.Bus.cs`, adapter les signatures de `ProtocolBus` :

```
public IHollyMapleDevice? ResolveDevice(
    uint bus, uint recipient, out uint port)
```

Et :

```
public IHollyMapleDevice? GetMainDevice(uint bus)
    => MapleInterface.Devices[bus, 5];
```

Les corps des méthodes restent inchangés.

### **Supprimer le helper inutile**

Dans `Maple.Base.Dma.cs` :

**Ancien code :**

```
recipient |= MapleDeviceHelper.GetAttachedDevices(Bus, BusId);
```

**Nouveau code :**

```
recipient |= Bus.GetAttachedDevices(BusId);
```

`Maple.Device.Helper.cs` ne contient qu'une redirection. Il peut disparaître après vérification de ses références.

## **6. Dépendances SH-4 restantes**

J'ai constaté que plusieurs fichiers ont conservé des imports copiés lors du découpage précédent, même lorsqu'ils ne les utilisent pas.

| Fichier               | Correction                                             |
| --------------------- | ------------------------------------------------------ |
| `Maple.Base.cs`       | Supprimer les imports inutilisés                       |
| `Maple.Base.Read.cs`  | Conserver uniquement `System.Runtime.CompilerServices` |
| `Maple.Device.cs`     | Conserver les imports réellement utilisés              |
| `Maple.Message.cs`    | Remplacer `Sh4HostRuntime.Verify`                      |
| `Maple.Base.Dma.cs`   | Remplacer `Sh4HostRuntime.Verify`                      |
| `Maple.Base.Write.cs` | Remplacer `Sh4HostRuntime.Verify`                      |

Pour les vérifications, utiliser le service `Sh4Machine.Verify` déjà employé dans SegaEmu par `ProtocolBus`, après vérification de l'équivalence de son comportement.

Les dépendances nécessaires au fonctionnement de la machine, notamment l'horloge de reconnexion et la liaison série MIE, restent provisoirement en place.

**Aucune modification dans&#x20;**`CPU/Hitachi/SH4/`**.**

## **7. Autres problèmes constatés, à reporter**

J'ai aussi repéré plusieurs risques fonctionnels pendant la lecture du code.

| Problème                                                                 | Risque                                |
| ------------------------------------------------------------------------ | ------------------------------------- |
| `MapleMessage.PushData()` sans contrôle explicite de capacité            | Débordement mémoire                   |
| `MapleMessage.ReadData()` sans contrôle d'index                          | Lecture hors limites                  |
| `MapleBase.R8/R16/R32()` sans contrôle de longueur                       | Lecture invalide                      |
| `MapleBase.Skip()` sans contrôle                                         | Débordement du compteur               |
| `MapleBase.RawDma()` sans vérification préalable de la longueur minimale | Sous-dépassement                      |
| Longueur de réponse DMA non bornée explicitement dans Holly              | Débordement potentiel                 |
| `MapleMachine` et `MapleInterface` statiques                             | Risque d'état partagé entre instances |

Ne pas les corriger dans ce lot. Ils feront partie de l'audit fonctionnel suivant.

## **8. Résultat attendu**

```
RetroMediaLab.Chips/
└── Controllers/Sega/Holly/
    ├── Constants/
    ├── Enums/
    ├── Interfaces/
    │   ├── IHolly.Maple.Bus.cs
    │   └── IHolly.Maple.Device.cs
    └── Services/Maple/

RetroMediaLab.Emulation.Sega/
└── Emulators/SegaEmu/Hardware/
    ├── Maple/
    ├── JVS/
    └── RFID/
```

Le dossier `Chips/Controllers/Sega/Maple/` disparaît complètement.

Il restera à adapter les tests Holly utilisant `IMapleBus` ou `MapleDevice`, vérifier tous les consommateurs de l'ancien namespace, compiler en Debug et Release et contrôler les tests de non-régression.

**État :** code du dernier commit consulté. Corrections structurelles identifiées et principales adaptations fournies, mais inventaire exhaustif des consommateurs externes et validation de compilation non réalisés. Aucun fichier modifié, aucun commit créé.