Commit contrôlé : [`871911c` — osd-support](https://github.com/overthetop78/Retro-Media-Lab/commit/871911c0c33f7f47f7c0f4f2b636a6c14b1a5684?utm_source=chatgpt.com).

**La séparation principale est correcte, mais le nettoyage n'est pas entièrement satisfaisant.**

## **1. Architecture**

| Contrôle                                              | Résultat  |
| ----------------------------------------------------- | --------- |
| AIC010 dans Chips                                     | Correct   |
| AIC250 dans Chips                                     | Correct   |
| AIC300 dans Chips                                     | Correct   |
| ACB4000 dans AcornEmu                                 | Correct   |
| Ancienne implémentation principale ACB4000 dans Chips | Supprimée |
| Ancien `Acb4000BufferController.cs`                   | Supprimé  |
| Firmware séparé des ASIC                              | Correct   |
| Arbitrage CLKA/CLKB déplacé dans la carte             | Correct   |
| Pipeline de lecture déplacé dans AIC250               | Correct   |

## **2. Doublons et nettoyage**

### **2.1. Calcul ECC dupliqué**

Fichiers :

- `AIC010/Services/Aic010.Ecc.Byte.cs`
- `ACB4000/Services/Acb4000.ErrorCheck.cs`

Les deux implémentent la génération de tables et le calcul polynomial ECC sur 32 bits.

Il faut mutualiser le noyau mathématique générique, **sans fusionner le codec de piste et les registres physiques de l'AIC010**.

### **2.2. Commentaires abandonnés**

Dans `AIC300/Services/Aic300.cs`, six commentaires XML sont restés seuls après le déplacement des méthodes.

Exemple :

```
/// <summary>Cycle RAM périphérique effectivement
/// accordé par le propriétaire des horloges.</summary>
```

Il faut rattacher ces commentaires aux méthodes déplacées, ou les supprimer s'ils ont déjà été transférés.

### **2.3. Champ inutile dans AIC300**

Fichiers `Aic300.cs` et `Aic300.Buffer.cs`.

Depuis l'optimisation du masque, le champ suivant est devenu redondant :

```
private byte size;
```

Supprimer ce champ et simplifier :

```
private void SetBufferSize(byte value)
{
    _pointerMask =
        (value << Aic300BufferConstants.HighByteShift) |
        Aic300BufferConstants.PointerLowMask;
}
```

### **2.4. Constantes MFM dupliquées**

`Aic250.Mfm.Constants.cs` et `Acb4000.Mfm.Constants.cs` définissent tous deux :

```
BitsPerByte
CellsPerBit
CellsPerByte
MissingClockA1
```

Supprimer les définitions redondantes de la carte et utiliser les constantes de l'AIC250 pour les caractéristiques communes du canal.

### **2.5. Mauvais découpage de&#x20;**`Aic010.Clocks.cs`

Ce fichier contient deux classes :

```
public sealed class Aic010Clocks
```

```
public sealed partial class Aic010
```

Il faut les séparer :

```
AIC010/Services/
├── Aic010.Clocks.cs
└── Aic010.Clocks.Generator.cs
```

- `Aic010.Clocks.cs` : méthodes de la classe principale.
- `Aic010.Clocks.Generator.cs` : classe `Aic010Clocks`.

## **3. Problème de séparation des interfaces**

### **3.1. Accès aux membres internes de Chips**

Dans `RetroMediaLab.Chips.csproj` :

```
<InternalsVisibleTo Include="RetroMediaLab.LocalEmulationTests" />
<InternalsVisibleTo Include="retromedialab.emulation.acorn" />
```

La seconde déclaration permet à AcornEmu d'accéder aux membres internes de toutes les puces.

Il faut définir explicitement les entrées/sorties nécessaires au raccordement matériel dans les interfaces publiques des ASIC, puis supprimer cet accès privilégié lorsque ses autres usages auront été vérifiés.

Une machine ne doit pas avoir besoin de contourner l'encapsulation des puces pour les utiliser.

### **3.2. Interface incomplète du séquenceur**

Dans `IAic010.Sequencer.Bus.cs` :

```
void ConfigureClockedTransfers(bool enabled) { }
void RequestBufferRead() { }

bool TryCompleteBufferRead(out byte value)
{
    value = ReadBuffer();
    return true;
}
```

Ces implémentations par défaut permettent à un raccordement incomplet de simuler immédiatement un transfert censé être horlogé.

Remplacer par un contrat explicite :

```
public interface IAic010SequencerBus
{
    byte ReadBuffer();
    void WriteBuffer(byte value);

    void ConfigureClockedTransfers(bool enabled);
    void RequestBufferRead();
    bool TryCompleteBufferRead(out byte value);
    void RequestBufferWrite(byte value);
    bool TryCompleteBufferWrite();
    void CancelBufferTransfers();
}
```

Le raccordement ACB4000 implémente déjà toutes ces méthodes. Il faudra adapter les autres implémentations et les bancs de tests.

## **4. Autres défauts relevés**

| Fichier                              | Correction                                                                                         |
| ------------------------------------ | -------------------------------------------------------------------------------------------------- |
| `Acb4000.Command.Command.Options.cs` | Renommer en `Acb4000.Command.Options.Tests.cs`.                                                    |
| `Aic010.Ecc.Byte.cs`                 | Remplacer les constantes numériques par les constantes ECC existantes.                             |
| `Aic010.Ecc.Tests.cs`                | Supprimer les imports inutiles AIC250 et AIC300.                                                   |
| `Acb4000.Wiring.Buffer.cs`           | Supprimer les vérifications de nullité inutiles sur `_sequencerBuffer`, obligatoirement instancié. |
| `Acb4000.Wiring.Clocks.cs`           | Supprimer les imports hérités du firmware après découpage.                                         |

Concernant les constantes MFM signalées précédemment, j'ai vérifié leur contenu : ce sont déjà des alias vers les constantes AIC250, et non deux définitions numériques indépendantes. Ce n'est donc pas un défaut fonctionnel.

## **5. Optimisations**

| Optimisation           | Contrôle du code                                       |
| ---------------------- | ------------------------------------------------------ |
| Table ECC programmable | Correcte, actualisée lors des changements de polynôme. |
| Masque AIC300          | Correct, y compris lors du RESET.                      |
| Encodeur MFM           | Expression équivalente à l'ancienne.                   |
| Pipeline AIC250        | Décalage et remises à zéro conservés.                  |

## **6. Validation insuffisante**

Le document `Adaptec.Validation.md` indique :

- ASIC : **153/153** en Debug et Release.
- Carte : **718/718** en Release.
- Carte : **715/718** en Debug, puis correction et relance de cinq tests.

La totalité des 718 tests Debug n'a donc pas été validée en une seule campagne après correction.

Autre réserve : le benchmark du synchroniseur AIC250 retourne systématiquement une somme de **0**. Il faut vérifier qu'il mesure également les acquisitions réussies et la détection des marques, et pas uniquement les chemins d'attente.

## **Conclusion**

La réorganisation est globalement bonne. Les optimisations examinées sont cohérentes. Il reste principalement des défauts de découpage, d'encapsulation et de nettoyage.

Je n'ai pas encore relu exhaustivement tous les fichiers du commit, ni exécuté les tests. Je ne considère donc pas l'audit matériel intégralement clôturé.

---

J'ai maintenant vérifié directement l'arborescence Git du commit [`871911c`](https://github.com/overthetop78/Retro-Media-Lab/commit/871911c0c33f7f47f7c0f4f2b636a6c14b1a5684?utm_source=chatgpt.com) et les **32 fichiers sources des trois ASIC**.

| Puce   | Fichiers | Ancienne implémentation restante |
| ------ | -------- | -------------------------------- |
| AIC010 | 13       | Non                              |
| AIC250 | 8        | Non                              |
| AIC300 | 11       | Non                              |

Le dossier `Chips/Controllers/Adaptec/ACB4000` a effectivement disparu.

## **Défauts supplémentaires constatés**

### **1. AIC250 : absence de composant principal**

Les trois fonctions sont actuellement des objets indépendants :

```
Aic250ReadSynchronizer
Aic250ReadPipeline
Aic250WriteEncoder
```

Il manque une classe `Aic250` représentant la puce physique complète et possédant ces trois fonctions.

Architecture à compléter :

```
AIC250/
├── Interfaces/
│   └── IAic250.cs
└── Services/
    ├── Aic250.cs
    ├── Aic250.Read.Pipeline.cs
    ├── Aic250.Read.Synchronizer.cs
    └── Aic250.Write.Encoder.cs
```

L'ACB4000 doit posséder l'instance de la puce et transmettre ses entrées/sorties aux différents canaux, plutôt que de laisser chaque canal instancier une partie de l'ASIC.

### **2. AIC010 : constantes de registres en double**

Dans `Aic010.Registers.Constants.cs` :

```
public const byte FirstPolynomial = 0x74;
public const byte LastPolynomial = 0x77;
```

Dans `Aic010.Ecc.Constants.cs` :

```
public const int FirstPolynomialRegister = 0x74;
public const int LastPolynomialRegister = 0x77;
```

Conserver une seule définition numérique des adresses et utiliser des références vers celle-ci.

### **3. AIC250 : constante MFM en double**

Dans `Aic250.Write.Encoder.Constants.cs`, remplacer :

```
public const int CellsPerBit = 2;
```

par :

```
public const int CellsPerBit =
    Aic250MfmConstants.CellsPerBit;
```

### **4. AIC010 : séquenceur insuffisamment découpé**

`Aic010.Sequencer.cs` contient encore toutes les fonctions du séquenceur dans un seul fichier.

Découpage proposé, sans modifier les algorithmes :

| Fichier cible                         | Méthodes                                                                     |
| ------------------------------------- | ---------------------------------------------------------------------------- |
| `Aic010.Sequencer.cs`                 | Constructeur, état général                                                   |
| `Aic010.Sequencer.Program.cs`         | `TryReadProgram`, `TryWriteProgram`, `TryProgramOffset`                      |
| `Aic010.Sequencer.Registers.cs`       | `ReadBranch`, `WriteBranch`, `ReadStatus`, `ReadOperation`, `WriteOperation` |
| `Aic010.Sequencer.Buffer.cs`          | Configuration, demandes, annulations et complétions des transferts           |
| `Aic010.Sequencer.Clock.cs`           | `ClockBit`, `FinishByte`                                                     |
| `Aic010.Sequencer.Branch.cs`          | `CheckImmediateBranch`, `TryBranch`                                          |
| `Aic010.Sequencer.Stack.cs`           | `Push`, `TryPop`                                                             |
| `Aic010.Sequencer.State.cs`           | `Start`, `Enter`, `Reset`, `ResetEngine`                                     |
| `Aic010.Sequencer.Synchronization.cs` | `AcceptReadAddressMark`, gestion des entrées INDEX/SECTOR                    |

### **5. AIC250 : duplication matérielle confirmée dans la carte**

Le problème est plus important qu'un simple défaut de nomenclature.

| Fichier dans ACB4000                  | Instance créée                                                |
| ------------------------------------- | ------------------------------------------------------------- |
| `Acb4000.Read.Channel.cs`             | Synchroniseur + pipeline                                      |
| `Acb4000.Parameters.Channel.cs`       | Second canal de lecture, donc second synchroniseur + pipeline |
| `Acb4000.Write.Channel.cs`            | Encodeur MFM                                                  |
| `Acb4000.Format.Channel.Sequencer.cs` | Second encodeur MFM                                           |

**La carte émule donc plusieurs instances des fonctions d'une même puce physique.**

Dans `Acb4000.Wiring.Buffer.cs`, ajouter :

```
private readonly Aic250 _aic250;
```

Dans `Acb4000.cs`, remplacer les instanciations par :

```
_aic250 = new Aic250();

_readChannel = new(_aic, _aic250, ClockReferenceCell);
_parameterChannel = new(_aic, _aic250, ClockReferenceCell);
_writeChannel = new(_aic, _aic250, ClockReferenceCell);
_formatChannel = new(_aic, _aic250, ClockReferenceCell);
```

Les canaux doivent emprunter la même puce. Les remises à zéro doivent ensuite respecter les signaux physiques, et non réinitialiser arbitrairement l'ensemble de l'ASIC lors d'un changement de commande.

### **6. AIC010 : calcul ECC optimisé**

L'optimisation est correctement implémentée, mais elle accélère principalement `TryClockDataByte()`.

Or, le véritable séquenceur appelle :

```
ecc.TryClockDataBit(ReadGate ? nrzInput : NrzOutput);
```

Le gain mesuré par octet ne représente donc pas directement le gain du séquenceur matériel utilisé par l'ACB4000.

Ne pas remplacer les appels bit par bit par des appels par octet : cela pourrait altérer les timings et les états intermédiaires.

## **Bilan**

La priorité restante est **l'unification de l'AIC250**, puis le nettoyage architectural des deux autres ASIC.

Les 32 fichiers des ASIC ont été lus. Les raccordements principaux de la carte ont également été examinés, mais pas l'intégralité des fichiers de commande et de test de l'ACB4000.

Aucun test relancé, aucune modification effectuée.