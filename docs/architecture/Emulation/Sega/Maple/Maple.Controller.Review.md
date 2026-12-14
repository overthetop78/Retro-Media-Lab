# **Contrôle du commit Maple**

Commit vérifié : [`0245ea4ca`](https://github.com/overthetop78/Retro-Media-Lab/commit/0245ea4ca457b9c75a4b432062c9d3c838f049f8?utm_source=chatgpt.com) — « Sécuriser les trames Maple et optimiser les transferts ».

**Les résultats sont bons. Je ne vois aucune raison de refaire les optimisations déjà réalisées.** Il reste néanmoins quelques points ciblés à examiner avant de clôturer définitivement Maple.

## **1. Performances validées**

Release — temps d'exécution, plus faible = meilleur

**Lecture 512 octets**

624.67 ns

16.02 ns

**Écriture 512 octets**

611.10 ns

14.19 ns

**DMA Holly, quatre trames**

833.51 ns

562.95 ns

**Identification manette**

214.64 ns

150.35 ns

**État manette**

72.07 ns

96.31 ns

Avant

Après (gain)

Après (surcoût)

Le surcoût de lecture de manette représente seulement **24,24 ns par appel**. En revanche, j'ai relevé dans le rapport une allocation préexistante de **104 octets par lecture d'état**. C'est beaucoup plus intéressant à éliminer que de retirer des protections mémoire pour gagner quelques nanosecondes.

## **2. Optimisation supplémentaire : zéro allocation pour la manette**

J'ai trouvé la source exacte des 104 octets alloués.

**Fichier :** `Hardware/Maple/Services/Devices/Maple.Sega.Controller.cs`

À chaque commande `MDCF_GetCondition` :

```
PlainJoystickState state = new();
Config.GetInput(state);
```

Cela crée trois objets :

- Une instance `PlainJoystickState`.
- Un tableau `Joy`.
- Un tableau `Trigger`.

### **Correction n°1 — Maple.Joystick.State.cs**

Remplacer intégralement `Hardware/Maple/Contracts/Maple.Joystick.State.cs` par :

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class PlainJoystickState
{
    internal uint Keys = uint.MaxValue;

    internal readonly byte[] Joy =
        new byte[(int)PlainJoystickAxis.Count];

    internal readonly byte[] Trigger =
        new byte[(int)PlainJoystickTrigger.Count];

    internal PlainJoystickState()
    {
        Reset();
    }

    internal void Reset()
    {
        Keys = uint.MaxValue;

        Joy.AsSpan().Fill(0x80);
        Trigger.AsSpan().Clear();
    }
}
```

### **Correction n°2 — Maple.Sega.Controller.cs**

Ajouter ce champ dans `MapleSegaController` :

```
private readonly PlainJoystickState _joystickState = new();
```

**Ancien bloc :**

```
case MDCF_GetCondition:
    PlainJoystickState state = new();
    Config.GetInput(state);
    W32(MFID_0_Input);
    W16(GetButtonState(state));
    for (int i = 0; i < 6; i++)
        W8(GetAnalogAxis(i, state));
    return MDRS_DataTransfer;
```

**Nouveau bloc complet :**

```
case MDCF_GetCondition:
{
    PlainJoystickState state = _joystickState;

    state.Reset();
    Config.GetInput(state);

    W32(MFID_0_Input);
    W16(GetButtonState(state));

    for (int i = 0; i < 6; i++)
        W8(GetAnalogAxis(i, state));

    return MDRS_DataTransfer;
}
```

Le `Reset()` est indispensable : certaines configurations Atomiswave ne renseignent pas tous les axes et gâchettes.

| Indicateur               | Actuellement | Objectif  |
| ------------------------ | ------------ | --------- |
| Allocations par lecture  | 104 octets   | 0 octet   |
| Objets créés par lecture | 3            | 0         |
| Temps Debug              | 372,88 ns    | À mesurer |
| Temps Release            | 96,31 ns     | À mesurer |

L'état est propre à chaque périphérique, jamais statique. Aucun changement dans GameInput ou Holly.

## **3. Holly : dernières réserves**

J'ai relu le contrôleur DMA, notamment `Transfer`, `Timing`, `Control` et `State`.

| Élément                          | État                                     |
| -------------------------------- | ---------------------------------------- |
| Autonomie de Holly               | Correcte                                 |
| Dépendance directe au SH-4       | Absente dans les services Maple examinés |
| Dépendance à SegaEmu             | Aucune                                   |
| Buffers DMA                      | Propres à chaque instance                |
| Protection des réponses          | Présente                                 |
| Allocations DMA en régime établi | 0 octet/op                               |
| Réinitialisation DMA             | Correcte selon les tests                 |

Il reste néanmoins un cas limite dans `Holly.Maple.Dma.Transfer.cs`, sous `STRICT_MODE`.

**Ancien code :**

```
if (!CheckMdapro(unchecked(header2 + outputLength - 1)))
```

**Nouveau code :**

```
if (outputLength != 0
    && !CheckMdapro(unchecked(header2 + outputLength - 1)))
```

Une réponse vide ne doit pas provoquer un calcul d'adresse avec une longueur négative ou un contrôle du dernier octet inexistant. Ce cas mérite un test permanent en mode strict.

## **4. Faut-il continuer à optimiser ?**

Je recommande de terminer uniquement ces points :

| Priorité | Travail                                            |
| -------- | -------------------------------------------------- |
| Haute    | Supprimer les allocations de lecture manette       |
| Moyenne  | Tester les réponses DMA vides en mode strict       |
| Moyenne  | Vérifier les états statiques de Maple côté SegaEmu |
| Séparée  | Sécuriser les commandes internes des cartes JVS    |

Je ne toucherais plus aux primitives de copie mémoire ni aux algorithmes DMA actuellement performants.

**Mon verdict : Holly/Maple est suffisamment avancé pour le moment.** Après les deux petites corrections fournies ci-dessus et leur validation, on pourra passer à une autre puce. Le JVS pourra faire l'objet d'un chantier indépendant.

Code vérifié sur GitHub, corrections proposées non compilées. Aucun fichier modifié, aucun commit créé.