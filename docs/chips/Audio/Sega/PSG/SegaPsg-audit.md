# Exécution de l’audit PSG SegaEmu

Référence initiale : b9cf3e374. Périmètre : le PSG SegaEmu et ses raccordements directs. SN76489A, GenesisPlusGXCS, CPU, VDP, scheduler et rééchantillonneur commun restent inchangés. Aucun jeu, FPS ou build global. Journaux de mesures conservés.

## Ordre impératif

- [x] 1. Référence initiale des deux variantes.
  - [x] Créer un contrôle temporaire dans le projet Chips.Tests pour les neuf scénarios de l’audit, deux variantes et deux qualités ; écrire temps, PCM et état dans artifacts/sega-psg-*.log puis consigner les tableaux ici. Aucune source de production modifiée avant ce relevé.
- [x] 2. Identification matérielle.
  - [x] Documenter les machines et variantes depuis les constantes SegaEmu et les sources matérielles ; préparer le remplacement de hardware == 1 par sa constante existante, sans changer la sélection.
- [x] 3. Déplacement et découpage.
  - [x] Déplacer exclusivement l’ancien PSG dans Audio/Sega/PSG, créer Constants/Enums/Services et les fichiers partial demandés ; adapter les références directes sans modifier les algorithmes ni ajouter d’appel dans les boucles de transitions.
- [x] 4. Neutralité du découpage.
  - [x] Mesurer les mêmes scénarios et comparer PCM/état à la référence ; corriger seulement un éventuel surcoût du déplacement.
- [x] 5. Représentation des registres.
  - [x] Modifier Registers, Reset et Configure pour conserver les atténuations 0..15 et le bruit 0..7 ; ajouter uniquement les tests de registres/atténuation manquants.
- [x] 6. Contextes et restauration.
  - [x] Modifier Context pour sauvegarder les huit deltas en attente, supprimer l’injection artificielle dans la restauration complète du tampon, valider avant mutation ; adapter uniquement tailles/signatures dans SoundUnit et ajouter les tests de reprise PCM et de rejet atomique.
- [x] 7. Vérification matérielle.
  - [x] Documenter les périodes 0/1/2/1023, les deux représentations LFSR et leur phase, le mode ton 3 et les différences avec SN76489A, à partir de mesures physiques ; ajouter les cas ciblés manquants sans prétendre qu’un autre émulateur prouve le matériel.
- [x] 8. Corrections matérielles démontrées.
  - [x] Modifier exclusivement les méthodes concernées si les preuves du point 7 établissent une anomalie ; sinon inscrire explicitement les réserves sans inventer de comportement.
- [x] 9. Référence corrigée.
  - [x] Mesurer et enregistrer les scénarios du composant corrigé ; conserver PCM/état comme référence des optimisations.
- [x] 10. Candidats individuels dans l’ordre 6.1 à 6.6.
  - [x] Modifier Audio pour les deltas nuls ; mesurer puis conserver ou retirer.
  - [x] Modifier Tone pour l’avancement arithmétique silencieux ; mesurer et vérifier PCM/phases puis conserver ou retirer.
  - [x] Modifier Tone/Noise pour les variables locales ; mesurer puis conserver ou retirer.
  - [x] Modifier Noise pour la rétroaction directe sans changer les taps ; mesurer et vérifier les séquences puis conserver ou retirer.
  - [x] Modifier l’orchestration Timing pour séparer ton/bruit sans coût d’appel non mesuré ; conserver uniquement un bénéfice reproductible.
  - [x] Inscrire si le profil justifie un regroupement du bruit silencieux ; ne pas le développer sans coût significatif démontré.
- [x] 11. Retrait des expériences inefficaces.
  - [x] Rétablir exactement les seuls candidats sans bénéfice reproductible ; conserver les corrections fonctionnelles et documenter les décisions.
- [x] 12. Validation et clôture.
  - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/SegaPsgTests.cs pour couvrir le routage stéréo Game Gear des quatre canaux et la dépendance de fréquence du mode bruit 3, sans changer sa phase matérielle non établie.
  - [x] Exécuter uniquement les nouveaux tests PSG pertinents et le test de mixage PSG existant ; compiler uniquement Chips et le raccordement Sega nécessaire, jamais les 24 modules.
  - [x] Modifier uniquement l’indentation des boucles déplacées dans SegaPsg.Tone.cs et SegaPsg.Noise.cs, sans changement d’instructions.
  - [x] Supprimer les seules sources/copies temporaires de mesure et reconstruire leurs assemblies sans relancer les suites. Conserver journaux, protocoles et résultats. Ne pas commencer un autre chantier.

## Audit utilisateur original
# **Audit complet — SN76489 de SegaEmu**

**Projet :** RetroMediaLab C#\
**Branche :** `osd-support`\
**Référence :** commit `b9cf3e3`

**Fichier actuellement audité :** [`TexasInstruments/SN76489/Instruction/Sn76489.cs`](https://github.com/overthetop78/Retro-Media-Lab/blob/b9cf3e374b970892dc848a72a5223a8e5c2bec19/src/RetroMediaLab.Chips/Audio/TexasInstruments/SN76489/Instruction/Sn76489.cs?utm_source=chatgpt.com)

Le SN76489A précédemment audité est considéré comme terminé. Il ne doit pas être modifié pendant ce chantier.

## **1. Identification des variantes matérielles**

L'implémentation actuelle contient deux variantes :

```
public enum Sn76489Type
{
    Discrete,
    Integrated
}
```

Leur sélection modifie trois paramètres :

```
_zeroFrequencyIncrement =
    (type == Sn76489Type.Discrete ? 0x400 : 1)
    * _clockRatio;

_noiseShiftWidth =
    type == Sn76489Type.Discrete ? 14 : 15;

_noiseBitMask =
    type == Sn76489Type.Discrete ? 6 : 9;
```

| Caractéristique                         | Discrete | Integrated |
| --------------------------------------- | -------- | ---------- |
| Période effective pour une valeur nulle | 1024     | 1          |
| Taille du LFSR                          | 15 bits  | 16 bits    |
| Graine du bruit                         | `0x4000` | `0x8000`   |
| Masque de rétroaction                   | `0x06`   | `0x09`     |

Ces différences sont significatives : il ne faut pas remplacer les deux variantes par le SN76489A précédemment audité sans vérifier leur équivalence matérielle.

Dans [`Sound.Unit.cs`](https://github.com/overthetop78/Retro-Media-Lab/blob/b9cf3e374b970892dc848a72a5223a8e5c2bec19/src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/SoundUnit.cs?utm_source=chatgpt.com), la sélection est actuellement effectuée ainsi :

```
Psg = new(
    output,
    hardware == 1
        ? PsgType.Discrete
        : PsgType.Integrated,
    MachineClockRatios.Psg);
```

### **Travail demandé**

- Identifier précisément les machines correspondant à `hardware == 1`.
- Identifier les variantes physiques équipant chacune des machines Sega concernées.
- Vérifier les paramètres du générateur de bruit, la période zéro et les particularités des versions intégrées.
- Remplacer la sélection numérique `hardware == 1` par la constante matérielle correspondante déjà présente dans SegaEmu, si elle existe.
- Ne pas modifier le comportement de la sélection avant confirmation matérielle.

L'objectif est de savoir exactement ce qui est émulé, et non de simplement renommer les variantes existantes.

Les relevés effectués sur les véritables machines donnent les distinctions suivantes :

| Machine             | Matériel PSG | LFSR    |
| ------------------- | ------------ | ------- |
| SG-1000 I et II     | SN76489AN    | 15 bits |
| SC-3000             | SN76489AN    | 15 bits |
| Othello Multivision | SN76489AN    | 15 bits |
| Sega Mark III       | PSG intégré  | 16 bits |
| Master System       | PSG intégré  | 16 bits |
| Game Gear           | PSG intégré  | 16 bits |
| Mega Drive          | PSG intégré  | 16 bits |

[image](https://www.google.com/s2/favicons?domain=https://www.smspower.org\&sz=32)

SMS Power!+1

**La variante Discrete représente donc vraisemblablement le même circuit que notre SN76489A.** La variante Integrated est en revanche un dérivé Sega.

Cela ne signifie pas que leurs implémentations logicielles actuelles sont interchangeables.

## **2. Organisation des dossiers**

### **Organisation cible**

&#x20;**Chips/Audio/**

&#x20;TexasInstruments/

&#x20;SN764xx/

&#x20;SN76489A/

Implémentation déjà auditée — ne pas modifier

&#x20;Sega/

&#x20;PSG/

Constants/

SegaPsgConstants.cs

Enums/

SegaPsgType.cs

Services/

SegaPsg.cs

SegaPsg.Registers.cs

SegaPsg.Timing.cs

SegaPsg.Tone.cs

SegaPsg.Noise.cs

SegaPsg.Audio.cs

SegaPsg.Context.cs

Je recommande `Sega/PSG` pour l'implémentation actuelle, car elle constitue un moteur PSG destiné aux machines Sega, incluant pour l'instant le profil discret TI.

Ne pas prétendre que le PSG intégré Sega est un véritable SN76489 ou SN76496 de Texas Instruments.

Ne pas supprimer le profil discret tant qu'un remplacement par le SN76489A n'a pas démontré son équivalence.

### **Répartition des responsabilités**

| Fichier                | Méthodes et responsabilités                                |
| ---------------------- | ---------------------------------------------------------- |
| `SegaPsg.cs`           | Constructeur, initialisation, reset                        |
| `Registers.cs`         | `Write()` et décodage latch/data                           |
| `Timing.cs`            | `Synchronize()`, `EndFrame()`, orchestration de `Update()` |
| `Tone.cs`              | Génération des trois tonalités                             |
| `Noise.cs`             | LFSR et génération du bruit                                |
| `Audio.cs`             | Publication des deltas et raccordement audio               |
| `Context.cs`           | `SaveContext()`, `LoadContext()`, validation               |
| `Constants.cs`         | Constantes, niveaux d'atténuation, masques                 |
| `Enums/SegaPsgType.cs` | Variantes matérielles                                      |

Ne pas introduire d'appel supplémentaire dans la boucle de chaque transition sonore sans mesurer son coût. Nous venons précisément de corriger ce problème sur le SN76489A.

## **3. Défauts concrets identifiés dans le code**

### **3.1. Les registres d'atténuation ne contiennent pas leur valeur matérielle**

**Fichier concerné :** `Registers.cs`

Actuellement :

```
default:
    int channel = index >> 1;

    data = (uint)Volumes[(int)data & 15];

    SetVolume(
        channel,
        (int)data,
        channel == 3
            ? (_noiseShiftValue & 1) != 0
            : _polarity[channel] > 0);

    break;
```

Puis :

```
_registers[index] = (int)data;
```

Le registre contient donc une amplitude numérique pouvant atteindre 2800, alors que le véritable registre d'atténuation contient une valeur comprise entre 0 et 15.

Cela mélange l'état matériel et sa représentation audio.

**Correction demandée :**

```
default:
{
    int channel = index >> 1;
    int attenuation = (int)data & 15;

    _registers[index] = attenuation;

    bool high = channel == 3
        ? (_noiseShiftValue & 1) != 0
        : _polarity[channel] > 0;

    SetVolume(channel, Volumes[attenuation], high);

    return;
}
```

Adapter impérativement `Configure()` :

```
SetVolume(
    i,
    Volumes[_registers[i * 2 + 1]],
    i < 3
        ? _polarity[i] > 0
        : (_noiseShiftValue & 1) != 0);
```

Adapter également `Reset()` pour que les registres d'atténuation contiennent 15 si l'état initial retenu est silencieux :

```
for (int i = 0; i < 4; i++)
{
    _registers[i * 2 + 1] = 15;
}
```

Cette dernière modification préserve l'état sonore initial actuel, qui correspond à une amplitude nulle.

Pour la variante discrète, documenter cet état initial comme une convention déterministe, pas comme une garantie matérielle.

### **3.2. Le registre de bruit conserve des bits inexistants**

Dans `Write()`, le registre de bruit finit également par recevoir :

```
_registers[index] = (int)data;
```

Or seuls trois bits sont significatifs.

Corriger le traitement du registre 6 :

```
case 6:
{
    data &= 7;

    // Conserver ensuite le traitement actuel
    // du mode, de la fréquence et du LFSR.

    break;
}
```

Le registre doit contenir uniquement les trois bits effectivement programmés.

### **3.3. Vérifier la période zéro et la période 1**

**Priorité matérielle importante.**

Le code actuel traduit une période nulle du PSG intégré en une période de 1, puis continue d'inverser la polarité.

```
_frequencyIncrement[index >> 1] =
    data != 0
        ? (int)data * _clockRatio
        : _zeroFrequencyIncrement;
```

Or les observations matérielles sur les PSG Sega indiquent un niveau de sortie constant pour les très petites périodes, notamment dans les techniques de lecture d'échantillons PCM par modification rapide des atténuateurs.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.smspower.org\&sz=32)

SMS Power!



Le code actuel ne représente pas explicitement ce comportement.

Il faut vérifier séparément :

| Variante   | Périodes à tester |
| ---------- | ----------------- |
| Discrete   | 0, 1, 2, 1023     |
| Integrated | 0, 1, 2, 1023     |

Si le comportement constant est confirmé, séparer :

- L'évolution interne des compteurs.
- La polarité interne.
- Le niveau effectivement envoyé au mélangeur.

Ne pas simplement arrêter le compteur, notamment lorsque la troisième tonalité sert de source au générateur de bruit.

Les tests doivent vérifier les transitions entre période normale et période constante, ainsi que les écritures successives d'atténuation utilisées pour produire du PCM.

### **3.4. Générateur de bruit Discrete**

Le code utilise une table :

```
private static ReadOnlySpan<byte> NoiseFeedback =>
[
    0, 1, 1, 0, 1, 0, 0, 1, 1, 0
];
```

Avec les masques :

```
_noiseBitMask =
    type == Sn76489Type.Discrete ? 6 : 9;
```

Cela correspond aux bits 1 et 2 pour le profil discret, contre les bits 0 et 3 pour le profil intégré.

Pour le véritable SN76489AN, les mesures matérielles documentent une rétroaction sur les bits 0 et 1 dans la représentation classique sur 15 bits.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.smspower.org\&sz=32)

SMS Power!



**Il existe donc une différence à expliquer.**

Ne pas remplacer directement `6` par `3` sans vérifier si le décalage est volontaire et représente une différence de phase ou d'étages de sortie.

Comparer :

- La séquence complète de bruit périodique.
- La séquence complète de bruit blanc.
- Le délai entre la réinitialisation du LFSR et le premier niveau actif.
- Les séquences produites par notre SN76489A.
- Les relevés du matériel réel.

La comparaison avec le SN76489A doit se faire sur les transitions physiques, en tenant compte des différences de représentation interne.

### **3.5. Synchronisation du bruit sur la troisième tonalité**

Lors de la sélection du mode 3 :

```
_frequencyIncrement[3] = _frequencyIncrement[2];
_frequencyCounter[3] = _frequencyCounter[2];
```

Mais la polarité du compteur de bruit n'est pas synchronisée avec celle de la troisième tonalité.

Les deux compteurs peuvent donc avoir la même échéance sans que leurs fronts actifs correspondent.

Il faut vérifier le front réel qui déclenche le LFSR, puis tester les changements de mode et de fréquence pendant une tonalité active.

Ne modifier cette synchronisation qu'après confirmation matérielle.

## **4. Défaut dans les sauvegardes**

### **4.1. Les deltas audio en attente ne sont pas sauvegardés**

Le contexte actuel contient 31 entiers :

```
public const int ContextSize = 31 * sizeof(int);
```

Il sauvegarde :

| État                    | Sauvegardé |
| ----------------------- | ---------- |
| Horloge `_clocks`       | Oui        |
| Registre sélectionné    | Oui        |
| LFSR                    | Oui        |
| Registres               | Oui        |
| Incréments de fréquence | Oui        |
| Compteurs               | Oui        |
| Polarités               | Oui        |
| Amplitudes de sortie    | Oui        |
| `_channelDelta`         | **Non**    |

Or `SetVolume()` accumule des différences dans `_channelDelta` :

```
_channelDelta[offset] +=
    left - _channelOutput[offset];

_channelDelta[offset + 1] +=
    right - _channelOutput[offset + 1];
```

Ces différences ne sont envoyées au tampon que lors d'un prochain `Update()`.

Une sauvegarde effectuée entre les deux opérations peut donc perdre une partie de l'état audio.

**Correction minimale :**

```
public const int ContextSize = 39 * sizeof(int);
```

Dans `SaveContext()` :

```
WriteArray(state, ref offset, _channelDelta);
```

Dans `LoadContext()` :

```
ReadArray(state, ref offset, _channelDelta);
```

La taille finale pourra être supérieure si une signature de contexte ou d'autres champs indispensables sont ajoutés.

### **4.2. Suppression des deltas artificiels lors de la restauration**

`LoadContext()` calcule actuellement une différence entre l'ancien niveau et le niveau restauré, puis appelle :

```
AddDelta(_clocks, left, right);
```

Or SegaEmu dispose désormais d'une restauration complète du tampon audio commun, introduite lors du chantier PWM32X.

Pour ce chemin de restauration, le PSG ne doit pas injecter artificiellement un nouveau delta.

Il faut vérifier les consommateurs de `LoadContext()`, supprimer cette injection lorsque le propriétaire restaure intégralement le tampon et conserver une seule source de vérité pour l'état audio.

Ne pas modifier `BandLimitedBuffer`.

### **4.3. Validation des contextes**

Actuellement, seule la taille est vérifiée.

Ajouter une validation préalable de tous les champs :

- Registre sélectionné entre 0 et 7.
- Périodes entre 0 et 1023.
- Atténuations entre 0 et 15 après la correction des registres.
- Registre de bruit entre 0 et 7.
- LFSR conforme à la variante active.
- Polarités égales à −1 ou +1.
- Incréments de fréquence strictement positifs.
- Cohérence des compteurs et des dates avec le fonctionnement de `EndFrame()`.

Ne pas imposer arbitrairement des bornes temporelles avant d'avoir vérifié les états réellement produits.

Un contexte malformé ne doit jamais pouvoir provoquer une boucle infinie dans `Update()` avec un incrément nul, ni modifier partiellement l'état de la puce avant d'être rejeté.

Adapter uniquement les tailles et signatures de sauvegarde nécessaires dans SegaEmu. Aucune compatibilité avec les anciennes sauvegardes n'est exigée.

## **5. Séparation de l'émulation et du traitement audio**

L'implémentation contient actuellement :

```
public bool HighQuality { get; set; }

private readonly int[] _channelVolumes =
    [100, 100, 100, 100];

public Span<int> ChannelVolumes => _channelVolumes;
```

Elle possède également son propre raccordement au rééchantillonneur :

```
private readonly BandLimitedBuffer _output;
```

Il faut distinguer précisément les responsabilités.

| Fonction                          | Propriétaire cible   |
| --------------------------------- | -------------------- |
| Registres matériels               | PSG                  |
| Atténuation matérielle            | PSG                  |
| Compteurs et polarités            | PSG                  |
| Générateur de bruit               | PSG                  |
| Routage matériel stéréo Game Gear | Matériel Sega        |
| Préamplification utilisateur      | Mixage audio         |
| Volume utilisateur par canal      | Mixage audio         |
| Choix du rééchantillonnage        | Infrastructure audio |
| Volume général et égaliseur       | AudioPresentation    |

### **Travail concret**

Séparer dans l'implémentation la valeur matérielle des quatre atténuateurs et les coefficients de mixage utilisateur.

Conserver provisoirement le raccordement existant à `BandLimitedBuffer` si son extraction nécessite de modifier l'infrastructure commune.

Ne pas introduire quatre nouveaux rééchantillonneurs, quatre nouveaux flux audio ou des callbacks par échantillon simplement pour obtenir cette séparation.

Ne pas déplacer le panoramique matériel Game Gear dans AudioPresentation : c'est un comportement de la machine, pas un réglage utilisateur.

Les modifications plus générales du mixage seront traitées ultérieurement lors de l'audit audio de SegaEmu.

## **6. Optimisations concrètes**

Toutes les mesures doivent porter directement sur le composant, en Debug et Release, pour les deux variantes.

### **6.1. Éviter les appels de rééchantillonnage pour les deltas nuls**

Actuellement :

```
private void AddDelta(
    int timestamp,
    int left,
    int right)
{
    if (HighQuality)
        _output.AddDelta((uint)timestamp, left, right);
    else
        _output.AddDeltaFast((uint)timestamp, left, right);
}
```

Tester :

```
[MethodImpl(MethodImplOptions.AggressiveInlining)]
private void AddDelta(
    int timestamp,
    int left,
    int right)
{
    if ((left | right) == 0)
        return;

    if (HighQuality)
        _output.AddDelta((uint)timestamp, left, right);
    else
        _output.AddDeltaFast((uint)timestamp, left, right);
}
```

Cela peut supprimer de nombreux appels lorsque :

- Un canal est silencieux.
- Le bit de sortie du bruit reste identique.
- Les deux sorties stéréo sont désactivées.

Le tampon commun possède déjà certains contrôles de deltas nuls. Il faut donc vérifier si cette modification apporte réellement un bénéfice supplémentaire.

### **6.2. Avancer directement les tonalités silencieuses**

Actuellement, même un canal totalement silencieux parcourt toutes ses inversions :

```
while ((uint)timestamp < clocks)
{
    polarity = -polarity;

    AddDelta(
        timestamp,
        polarity * _channelOutput[offset],
        polarity * _channelOutput[offset + 1]);

    timestamp += _frequencyIncrement[i];
}
```

Lorsque les deux amplitudes sont nulles, il est possible de calculer directement le nombre d'inversions.

Tester le code suivant dans le chemin de génération des tonalités :

```
if ((_channelOutput[offset] |
     _channelOutput[offset + 1]) == 0)
{
    if ((uint)timestamp < clocks)
    {
        int increment = _frequencyIncrement[i];

        long remaining = (long)clocks - timestamp;

        long transitions =
            (remaining + increment - 1) / increment;

        if ((transitions & 1) != 0)
            polarity = -polarity;

        timestamp += (int)(transitions * increment);
    }
}
else
{
    // Conserver la boucle actuelle.
}
```

Cette optimisation doit intervenir **après la publication des deltas en attente**.

Vérifier également les bornes arithmétiques et les compteurs issus d'`EndFrame()` avant d'utiliser ce code tel quel.

Elle doit conserver exactement :

- Le nombre d'inversions.
- La polarité finale.
- La prochaine échéance.
- La reprise immédiate lorsque le volume redevient audible.

Pour le troisième générateur, tenir compte des éventuelles corrections de synchronisation du bruit réalisées précédemment.

C'est probablement l'optimisation la plus intéressante à essayer.

### **6.3. Éviter les accès répétitifs aux tableaux**

Dans la boucle de génération des tonalités, les mêmes valeurs sont relues à chaque transition.

Tester leur extraction dans des variables locales :

```
int increment = _frequencyIncrement[i];

int left = _channelOutput[offset];
int right = _channelOutput[offset + 1];

while ((uint)timestamp < clocks)
{
    polarity = -polarity;

    AddDelta(
        timestamp,
        polarity * left,
        polarity * right);

    timestamp += increment;
}
```

Faire de même pour le générateur de bruit :

```
int increment = _frequencyIncrement[3];
int left = _channelOutput[6];
int right = _channelOutput[7];

bool whiteNoise = (_registers[6] & 4) != 0;
int shiftWidth = _noiseShiftWidth;
int noiseMask = _noiseBitMask;
```

Ces valeurs restent constantes pendant l'exécution actuelle d'`Update()`.

Mesurer le bénéfice réel, particulièrement en Debug.

### **6.4. Remplacer la table de rétroaction par un XOR direct**

La table `NoiseFeedback` calcule la parité des bits sélectionnés.

Pour conserver exactement les masques actuels, tester :

```
int feedback;

if (whiteNoise)
{
    int tapped = shift & noiseMask;

    feedback =
        (tapped & (tapped - 1)) == 0
            ? (tapped != 0 ? 1 : 0)
            : 0;
}
else
{
    feedback = shift & 1;
}

shift = (shift >> 1)
    | (feedback << shiftWidth);
```

Une version utilisant directement les deux bits de rétroaction de chaque variante pourra également être évaluée après identification matérielle définitive.

Ne pas modifier les taps pendant cette optimisation.

Comparer les séquences complètes et les performances avant de conserver le changement. Si la table existante reste plus rapide, la conserver.

### **6.5. Séparer la boucle des tonalités de celle du bruit**

`Update()` contient actuellement :

```
for (int i = 0; i < 4; i++)
{
    // Publication des deltas.

    if (i < 3)
    {
        // Tonalités.
    }
    else
    {
        // Bruit.
    }
}
```

Tester une organisation dans laquelle les trois tonalités sont traitées successivement, puis le bruit séparément.

```
private void Update(uint clocks)
{
    UpdateTone(0, clocks);
    UpdateTone(1, clocks);
    UpdateTone(2, clocks);
    UpdateNoise(clocks);
}
```

Chaque méthode doit conserver la publication préalable des deltas du canal concerné.

Cette organisation est plus lisible, mais peut introduire des appels supplémentaires en Debug.

**Ne pas supposer que&#x20;**`AggressiveInlining`**&#x20;suffit.** Vérifier les performances, comme pour le SN76489A.

### **6.6. Bruit silencieux**

Même lorsque le bruit est inaudible, le LFSR doit continuer à évoluer.

Il est possible de regrouper les inversions du compteur et, éventuellement, d'avancer le LFSR de plusieurs étapes.

Toutefois, cette optimisation ne doit être entreprise que si le profilage démontre que ce chemin représente encore un coût significatif.

Ne pas introduire de tables gigantesques ou d'algorithmes complexes sans bénéfice démontré.

### **Récapitulatif**

| Optimisation                                       | Priorité |
| -------------------------------------------------- | -------- |
| Avancement arithmétique des tonalités silencieuses | Haute    |
| Suppression des deltas nuls                        | Haute    |
| Variables locales dans les boucles                 | Haute    |
| Calcul direct de la rétroaction                    | Moyenne  |
| Séparation des boucles ton/bruit                   | Moyenne  |
| Avancement groupé du LFSR                          | Basse    |

## **7. Mutualisation éventuelle avec SN76489A**

**Ne pas fusionner immédiatement les deux implémentations.**

Le SN76489A possède déjà une gestion matérielle détaillée des broches et de l'horloge, tandis que SegaEmu travaille directement avec des dates de transitions et un rééchantillonneur.

Une substitution naïve risquerait de dégrader fortement les performances.

Le travail demandé à ce stade est uniquement de déterminer :

- Si le profil discret représente effectivement le SN76489A.
- Si les registres et séquences matérielles sont équivalents.
- Si les différences temporelles peuvent être expliquées.
- Si le SN76489A peut satisfaire les besoins de SegaEmu sans perte de performances.

Si une mutualisation nécessite de modifier le SN76489A déjà validé, **documenter la proposition et ne pas l'appliquer sans autorisation**.

Ne pas toucher non plus à `GenesisPlusGXCS/Sound/Psg.cs`.

## **8. Tests réellement nécessaires**

Le test PSG actuellement présent dans `AudioMixingTests.cs` contrôle principalement la possibilité de rendre un canal silencieux.

C'est insuffisant pour valider l'ensemble du composant.

Créer des tests ciblés uniquement pour les comportements non couverts.

| Test                     | Ce qu'il doit réellement vérifier                                    |
| ------------------------ | -------------------------------------------------------------------- |
| Registres                | Latch, continuations, masques matériels                              |
| Atténuation              | Les 16 valeurs et leur correspondance audio                          |
| Tonalités                | Fréquences, phases, échéances                                        |
| Périodes limites         | 0, 1, 2 et 1023 pour chaque variante                                 |
| Bruit périodique         | Séquence et période complète                                         |
| Bruit blanc              | Séquence matérielle de chaque variante                               |
| Bruit dépendant du ton 3 | Fréquence et phase                                                   |
| Stéréo Game Gear         | Routage des quatre canaux                                            |
| Fin de trame             | Conservation des échéances                                           |
| Sauvegarde               | Reprise avec deltas en attente                                       |
| Contexte invalide        | Rejet sans mutation                                                  |
| Canal silencieux         | Évolution interne et reprise exacte                                  |
| Qualité audio            | Conservation du fonctionnement des deux chemins de rééchantillonnage |

Ne pas dupliquer les tests existants lorsqu'ils couvrent déjà précisément le comportement demandé.

## **9. Mesures de performances**

Mesurer directement la puce et non les FPS de SegaEmu.

Les scénarios doivent couvrir :

| Scénario                                  | Intérêt                     |
| ----------------------------------------- | --------------------------- |
| Trois tonalités audibles                  | Coût normal de génération   |
| Trois tonalités silencieuses              | Avancement optimisé         |
| Tonalités à haute fréquence               | Boucles critiques           |
| Bruit périodique                          | Coût du LFSR                |
| Bruit blanc                               | Coût de rétroaction         |
| Écritures fréquentes                      | Coût des registres          |
| Petits intervalles                        | Synchronisations fréquentes |
| Grandes périodes                          | Avancement groupé           |
| Rééchantillonnage rapide et haute qualité | Coût des deux chemins       |

Présenter les résultats en nanosecondes par horloge émulée, par écriture ou par transition, selon le scénario.

Comparer avant/après en Debug et Release, avec les mêmes paramètres, puis fournir les pourcentages.

Pour une optimisation pure, le PCM et l'état final doivent rester strictement identiques.

**Aucun benchmark de jeu ou FPS global n'est demandé.**

## **10. Ordre impératif des travaux**

1. Mesurer les performances initiales des deux variantes.
2. Identifier précisément le matériel représenté.
3. Déplacer et réorganiser les fichiers sans modifier les algorithmes.
4. Vérifier que ce découpage ne dégrade pas les performances.
5. Corriger la représentation des registres.
6. Corriger les sauvegardes et leur validation.
7. Vérifier les anomalies matérielles concernant les périodes et le bruit.
8. Corriger uniquement les anomalies matériellement démontrées.
9. Mesurer la version corrigée.
10. Appliquer les optimisations individuellement.
11. Retirer celles qui n'apportent aucun bénéfice reproductible.
12. Effectuer les validations ciblées finales et clôturer.

## **11. Restrictions impératives**

Appliquer intégralement le nouvel `AGENTS.md`.

- Ne pas modifier le SN76489A précédemment validé.
- Ne pas modifier GenesisPlusGXCS.
- Ne pas modifier les CPU, VDP, schedulers ou autres puces.
- Ne pas modifier les algorithmes du rééchantillonneur commun.
- Ne pas lancer de benchmark de jeu.
- Ne pas recompiler les 24 modules.
- Ne pas utiliser d'agent IA local.
- Ne pas inventer de comportement matériel.
- Conserver les journaux de mesures.
- Ne pas poursuivre les optimisations une fois les objectifs atteints.

## **12. Sources**

| Source                                                                                                                                                                                                                           | Utilité                                                   |
| -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------- |
| [Texas Instruments — SN76489AN](https://map.grauw.nl/resources/sound/texas_instruments_sn76489an.pdf?utm_source=chatgpt.com)                                                                                                     | Circuit TI discret                                        |
| [SMS Power — SN76489](https://www.smspower.org/Development/SN76489?utm_source=chatgpt.com)                                                                                                                                       | Mesures matérielles, variantes Sega, bruit, PCM et stéréo |
| [Implémentation SN76489A de RML](https://github.com/overthetop78/Retro-Media-Lab/tree/b9cf3e374b970892dc848a72a5223a8e5c2bec19/src/RetroMediaLab.Chips/Audio/TexasInstruments/SN764xx/SN76489A?utm_source=chatgpt.com)           | Comparaison interne                                       |
| [Code actuel du PSG SegaEmu](https://github.com/overthetop78/Retro-Media-Lab/blob/b9cf3e374b970892dc848a72a5223a8e5c2bec19/src/RetroMediaLab.Chips/Audio/TexasInstruments/SN76489/Instruction/Sn76489.cs?utm_source=chatgpt.com) | Implémentation à corriger                                 |

**Mon verdict :** ce deuxième PSG nécessite davantage de corrections que le SN76489A, particulièrement sur la représentation des registres, les sauvegardes et la génération des périodes très courtes.

Les défauts structurels et de sérialisation sont identifiés directement dans le code GitHub. Les réserves matérielles doivent encore être confirmées. Les exemples d'optimisation proposés n'ont pas été compilés ni benchmarkés.

Le chantier doit rester consacré à ce composant, sans rouvrir celui du SN76489A.
## Référence initiale

PSG seul avec son raccordement actuel BandLimitedBuffer, sans machine ni FPS. Multiplicateur 15, horloge maître 53 693 175 Hz, sortie 44 100 Hz stéréo, trames de 896 040 clocks. Quatre trames de chauffe puis cinq fenêtres de huit trames ; médiane du temps PSG (Write/Configure/EndFrame), drainage PCM hors chronométrage. Deux profils matériels et deux qualités. Les huit scénarios et les deux qualités couvrent les axes du tableau utilisateur. Journaux artifacts/sega-psg-initial-Debug.log et Release.log.

| Build | Profil | HQ | Scénario | ns/clock |
|---|---|---|---|---:|
| Debug | Discrete | False | 3 tons audibles | 0,004101 |
| Debug | Discrete | False | 3 tons silencieux | 0,004604 |
| Debug | Discrete | False | Haute fréquence | 0,240433 |
| Debug | Discrete | False | Bruit périodique | 0,003264 |
| Debug | Discrete | False | Bruit blanc | 0,006208 |
| Debug | Discrete | False | Écritures fréquentes | 0,050151 |
| Debug | Discrete | False | Petits intervalles | 1,283885 |
| Debug | Discrete | False | Grandes périodes | 0,002455 |
| Debug | Discrete | True | 3 tons audibles | 0,022027 |
| Debug | Discrete | True | 3 tons silencieux | 0,003097 |
| Debug | Discrete | True | Haute fréquence | 2,856527 |
| Debug | Discrete | True | Bruit périodique | 0,006598 |
| Debug | Discrete | True | Bruit blanc | 0,020144 |
| Debug | Discrete | True | Écritures fréquentes | 0,106761 |
| Debug | Discrete | True | Petits intervalles | 1,278933 |
| Debug | Discrete | True | Grandes périodes | 0,004659 |
| Debug | Integrated | False | 3 tons audibles | 0,004143 |
| Debug | Integrated | False | 3 tons silencieux | 0,003111 |
| Debug | Integrated | False | Haute fréquence | 0,238396 |
| Debug | Integrated | False | Bruit périodique | 0,004394 |
| Debug | Integrated | False | Bruit blanc | 0,006124 |
| Debug | Integrated | False | Écritures fréquentes | 0,047752 |
| Debug | Integrated | False | Petits intervalles | 1,231572 |
| Debug | Integrated | False | Grandes périodes | 0,002441 |
| Debug | Integrated | True | 3 tons audibles | 0,021818 |
| Debug | Integrated | True | 3 tons silencieux | 0,003083 |
| Debug | Integrated | True | Haute fréquence | 2,785450 |
| Debug | Integrated | True | Bruit périodique | 0,006375 |
| Debug | Integrated | True | Bruit blanc | 0,018331 |
| Debug | Integrated | True | Écritures fréquentes | 0,113764 |
| Debug | Integrated | True | Petits intervalles | 1,242927 |
| Debug | Integrated | True | Grandes périodes | 0,004645 |
| Release | Discrete | False | 3 tons audibles | 0,004143 |
| Release | Discrete | False | 3 tons silencieux | 0,005524 |
| Release | Discrete | False | Haute fréquence | 0,082990 |
| Release | Discrete | False | Bruit périodique | 0,004729 |
| Release | Discrete | False | Bruit blanc | 0,006919 |
| Release | Discrete | False | Écritures fréquentes | 0,028110 |
| Release | Discrete | False | Petits intervalles | 0,460903 |
| Release | Discrete | False | Grandes périodes | 0,002762 |
| Release | Discrete | True | 3 tons audibles | 0,018094 |
| Release | Discrete | True | 3 tons silencieux | 0,005064 |
| Release | Discrete | True | Haute fréquence | 0,530333 |
| Release | Discrete | True | Bruit périodique | 0,006905 |
| Release | Discrete | True | Bruit blanc | 0,015652 |
| Release | Discrete | True | Écritures fréquentes | 0,052969 |
| Release | Discrete | True | Petits intervalles | 0,617244 |
| Release | Discrete | True | Grandes périodes | 0,004687 |
| Release | Integrated | False | 3 tons audibles | 0,004492 |
| Release | Integrated | False | 3 tons silencieux | 0,003209 |
| Release | Integrated | False | Haute fréquence | 0,082502 |
| Release | Integrated | False | Bruit périodique | 0,003613 |
| Release | Integrated | False | Bruit blanc | 0,006222 |
| Release | Integrated | False | Écritures fréquentes | 0,026533 |
| Release | Integrated | False | Petits intervalles | 0,559978 |
| Release | Integrated | False | Grandes périodes | 0,004087 |
| Release | Integrated | True | 3 tons audibles | 0,022725 |
| Release | Integrated | True | 3 tons silencieux | 0,006278 |
| Release | Integrated | True | Haute fréquence | 0,680173 |
| Release | Integrated | True | Bruit périodique | 0,006375 |
| Release | Integrated | True | Bruit blanc | 0,014550 |
| Release | Integrated | True | Écritures fréquentes | 0,051281 |
| Release | Integrated | True | Petits intervalles | 0,527906 |
| Release | Integrated | True | Grandes périodes | 0,008007 |

## Identification matérielle

`SystemHardware.Sg1000` vaut 1. `ManagedCore.Options.HardwareForModel` y rattache SG-1000, SC-3000 et SF-7000 ; les options SG-1000 II / RAM étendue produisent respectivement les identifiants 2 et 3. Le constructeur SoundUnit ne sélectionne aujourd’hui Discrete que pour 1 : les deux autres identifiants passent donc par Integrated. Remplacer d’abord le nombre par SystemHardware.Sg1000 sans changer ce comportement ; traiter l’erreur des identifiants II au point 8.

La [référence matérielle SMS Power](https://www.smspower.org/Development/SN76489) identifie le TI SN76489AN dans SG-1000 I/II, SC-3000 et OMV ; Mark III, Master System, Game Gear et Mega Drive utilisent un PSG intégré. Les profils logiciel actuels restent distincts : 15/16 bits, graines 0x4000/0x8000, périodes nulles 1024/1 et masques 6/9. La différence du masque discret doit être expliquée au point 7 : elle ne constitue pas encore une équivalence avec le SN76489A. Références téléchargées sous artifacts/sega-psg-reference-* ; aucun autre PSG modifié.

Découpage : les boucles de transitions sont déplacées en bloc dans Tone/Noise, jamais découpées par transition. Timing publie les deltas du canal puis appelle le générateur seulement si son échéance est atteinte. Audio conserve SetVolume/Configure/AddDelta, Context les opérations de contexte. Les profils et valeurs de sortie restent inchangés. Le premier passage après déplacement conserve exactement les 32 empreintes PCM/PSG/tampon dans chaque build. Les écarts de temps nécessitent un contrôle alterné : créer une copie temporaire de la source initiale b9cf3e374 dans le projet de tests et comparer A/B/B/A dans le même processus, sans modifier la puce pour compenser une mesure isolée.

Contrôle de neutralité : les signatures concordent dans tous les passages alternés. Les fenêtres des scénarios très courts ne totalisaient que quelques dizaines de microsecondes, et B1/B2 divergeaient fortement. Modifier uniquement le contrôle temporaire : 64 trames par fenêtre pour les scénarios 0/1/3/4/7, huit pour les chemins plus lourds, 16 trames de chauffe. Désactiver le tiering uniquement dans le processus de mesure, de façon identique pour A et B, pour comparer du code JIT stable ; les anciens chiffres de démarrage Release restent conservés mais ne sont pas utilisés pour attribuer un gain. Aucune option de compilation de production ne change.

## Contrôle du découpage A/B/B/A stabilisé

| Build | Profil | HQ | Scénario | A1 | B1 | B2 | A2 |
|---|---|---|---|---:|---:|---:|---:|
| Debug | Discrete | False | 0 | 0,004131 | 0,004269 | 0,004209 | 0,006093 |
| Debug | Discrete | False | 1 | 0,003078 | 0,003174 | 0,003146 | 0,005270 |
| Debug | Discrete | False | 2 | 0,247966 | 0,239540 | 0,241619 | 0,321247 |
| Debug | Discrete | False | 3 | 0,004215 | 0,003367 | 0,003395 | 0,005130 |
| Debug | Discrete | False | 4 | 0,007578 | 0,006021 | 0,006030 | 0,008719 |
| Debug | Discrete | False | 5 | 0,042186 | 0,045492 | 0,045185 | 0,062874 |
| Debug | Discrete | False | 6 | 1,242648 | 1,210353 | 1,164443 | 1,348866 |
| Debug | Discrete | False | 7 | 0,003275 | 0,002544 | 0,003155 | 0,002447 |
| Debug | Discrete | True | 0 | 0,021721 | 0,022160 | 0,023410 | 0,031160 |
| Debug | Discrete | True | 1 | 0,003917 | 0,003224 | 0,003911 | 0,003481 |
| Debug | Discrete | True | 2 | 3,004512 | 2,719605 | 3,079829 | 2,968059 |
| Debug | Discrete | True | 3 | 0,006691 | 0,006975 | 0,008857 | 0,010065 |
| Debug | Discrete | True | 4 | 0,017865 | 0,018920 | 0,020498 | 0,018012 |
| Debug | Discrete | True | 5 | 0,085822 | 0,087705 | 0,134592 | 0,086324 |
| Debug | Discrete | True | 6 | 1,313892 | 1,255008 | 1,311437 | 1,270981 |
| Debug | Discrete | True | 7 | 0,004672 | 0,004876 | 0,007570 | 0,005153 |
| Debug | Integrated | False | 0 | 0,004211 | 0,004208 | 0,005927 | 0,004169 |
| Debug | Integrated | False | 1 | 0,003275 | 0,003134 | 0,003880 | 0,003134 |
| Debug | Integrated | False | 2 | 0,237127 | 0,240600 | 0,269324 | 0,321498 |
| Debug | Integrated | False | 3 | 0,003345 | 0,003357 | 0,005026 | 0,005123 |
| Debug | Integrated | False | 4 | 0,006318 | 0,006037 | 0,008419 | 0,008377 |
| Debug | Integrated | False | 5 | 0,042144 | 0,049872 | 0,066096 | 0,062651 |
| Debug | Integrated | False | 6 | 1,286020 | 1,119063 | 1,163899 | 1,473441 |
| Debug | Integrated | False | 7 | 0,002516 | 0,002511 | 0,002513 | 0,003709 |
| Debug | Integrated | True | 0 | 0,021796 | 0,021616 | 0,029913 | 0,027932 |
| Debug | Integrated | True | 1 | 0,003148 | 0,003801 | 0,003257 | 0,003088 |
| Debug | Integrated | True | 2 | 2,568566 | 2,625915 | 3,335607 | 2,938178 |
| Debug | Integrated | True | 3 | 0,006401 | 0,006642 | 0,010452 | 0,009661 |
| Debug | Integrated | True | 4 | 0,017964 | 0,020988 | 0,025407 | 0,028685 |
| Debug | Integrated | True | 5 | 0,087566 | 0,087775 | 0,087733 | 0,135094 |
| Debug | Integrated | True | 6 | 1,271623 | 1,149823 | 1,222978 | 1,549080 |
| Debug | Integrated | True | 7 | 0,004842 | 0,004865 | 0,007366 | 0,004701 |
| Release | Discrete | False | 0 | 0,000914 | 0,000917 | 0,000917 | 0,000893 |
| Release | Discrete | False | 1 | 0,000663 | 0,000671 | 0,000684 | 0,001052 |
| Release | Discrete | False | 2 | 0,054001 | 0,055131 | 0,055145 | 0,078526 |
| Release | Discrete | False | 3 | 0,000698 | 0,000720 | 0,000717 | 0,000839 |
| Release | Discrete | False | 4 | 0,001301 | 0,001334 | 0,001690 | 0,001304 |
| Release | Discrete | False | 5 | 0,005859 | 0,005720 | 0,006068 | 0,005803 |
| Release | Discrete | False | 6 | 0,439713 | 0,421605 | 0,442768 | 0,435806 |
| Release | Discrete | False | 7 | 0,000516 | 0,000537 | 0,000546 | 0,000645 |
| Release | Discrete | True | 0 | 0,003563 | 0,003685 | 0,003896 | 0,004271 |
| Release | Discrete | True | 1 | 0,000678 | 0,000691 | 0,001132 | 0,000671 |
| Release | Discrete | True | 2 | 0,404014 | 0,434523 | 0,416360 | 0,384330 |
| Release | Discrete | True | 3 | 0,001287 | 0,001313 | 0,001193 | 0,001182 |
| Release | Discrete | True | 4 | 0,003086 | 0,003400 | 0,003106 | 0,003393 |
| Release | Discrete | True | 5 | 0,012653 | 0,011774 | 0,018428 | 0,014020 |
| Release | Discrete | True | 6 | 0,487841 | 0,482233 | 0,457611 | 0,441233 |
| Release | Discrete | True | 7 | 0,000835 | 0,001088 | 0,000886 | 0,001137 |
| Release | Integrated | False | 0 | 0,000882 | 0,000926 | 0,000915 | 0,001106 |
| Release | Integrated | False | 1 | 0,000663 | 0,000671 | 0,000673 | 0,000832 |
| Release | Integrated | False | 2 | 0,054127 | 0,053750 | 0,053904 | 0,059456 |
| Release | Integrated | False | 3 | 0,000706 | 0,000715 | 0,001271 | 0,000704 |
| Release | Integrated | False | 4 | 0,001261 | 0,001262 | 0,001603 | 0,001461 |
| Release | Integrated | False | 5 | 0,005817 | 0,008454 | 0,005971 | 0,005789 |
| Release | Integrated | False | 6 | 0,453133 | 0,431287 | 0,472231 | 0,443925 |
| Release | Integrated | False | 7 | 0,000513 | 0,000530 | 0,000539 | 0,000513 |
| Release | Integrated | True | 0 | 0,004042 | 0,003723 | 0,005353 | 0,003719 |
| Release | Integrated | True | 1 | 0,000942 | 0,000678 | 0,000853 | 0,000799 |
| Release | Integrated | True | 2 | 0,380522 | 0,405869 | 0,455700 | 0,411045 |
| Release | Integrated | True | 3 | 0,001151 | 0,001163 | 0,001161 | 0,001149 |
| Release | Integrated | True | 4 | 0,003039 | 0,003114 | 0,004788 | 0,003029 |
| Release | Integrated | True | 5 | 0,012220 | 0,011676 | 0,011607 | 0,015582 |
| Release | Integrated | True | 6 | 0,464391 | 0,422582 | 0,441387 | 0,461782 |
| Release | Integrated | True | 7 | 0,000842 | 0,000943 | 0,000888 | 0,000842 |

Unités : ns/clock. Toutes les empreintes PCM, contexte et tampon concordent dans les 128 comparaisons par build. Variations médianes par scénario : -1,63 % Debug, +1,08 % Release ; des valeurs isolées restent dispersées, sans ralentissement systématique retrouvé dans les deux passages. Aucun gain du découpage annoncé. Les périodes n’ont pas changé et aucune méthode n’est ajoutée par transition. Les journaux complets sont conservés.

Validation des registres : les deux tests nouveaux contrôlent (pour chaque profil) les seize atténuations sur les quatre canaux, la stabilité de la conversion amplitude après Configure, les octets de continuation et les bits réellement câblés du registre de bruit. La table numérique attendue est indépendante de la valeur stockée dans les registres. Le test PSG de mixage existant reste conservé. Aucun test FM n’est relancé.

Point 5 : cinq contrôles réussis, journal sega-psg-registers-tests.log. Le silence initial est conservé avec des registres d’atténuation à 15 ; la conversion d’amplitude est exclusivement dans Audio. Aucun traitement utilisateur ajouté au matériel.

Actions précises du point 6 : remplacer le contexte par une signature PSG1, le profil et le rapport d’horloge, puis les 39 entiers d’état (dont huit deltas), soit 168 octets. CanLoadContext contrôle chaque valeur structurelle et dérivée avant mutation. Les dates partagent leur phase modulo le rapport d’horloge et les compteurs restent en avance sur la date synchronisée, au plus d’une ancienne période maximale de 1024 pas ; ne pas borner la date par une taille de trame arbitraire. Les deltas conservent leur domaine signé entier. Les sorties restent non négatives mais ne sont pas plafonnées à un gain utilisateur supposé. Le propriétaire du tampon restaure celui-ci intégralement : aucun delta artificiel au chargement du PSG. SoundUnit vérifie aussi le bloc PSG dans son prédicat de validité avant le chargement FM. Les tailles extérieures utilisent déjà Psg.ContextSize.

Validation contexte : six cas PSG réussis (deux variantes, deux qualités, trois restaurations successives, deltas en attente et tampon partiel, absence d’injection, rejets atomiques). Le filtre abrégé a aussi sélectionné dix anciens cas PWM homonymes, réussis mais inutiles à ce lot ; ils ne sont pas inclus dans la preuve PSG et ne seront pas relancés. Journal sega-psg-context-tests.log. Le test de mélange matériel existant n’a pas été modifié.

Point 7, diagnostic algébrique des représentations : graine 0x4000, masque 6, insertion en bit 14 donnent un transitoire d’un pas et un cycle blanc de 11811, contre 32767 pour masque 3. Ce n’est donc pas un simple décalage temporel de la séquence TI mesurée. Le profil intégré masque 9/bit 15 produit un cycle 57337 ; ne pas le remplacer par un polynôme TI. Les mesures de bruit et leur formule dans la référence SMS Power et les relevés de John Kortink justifient le masque discret 3 dans cette représentation classique ; la variante SN76489A existante conserve ses deux étages de sortie supplémentaires, soit un retard de deux pas à comparer séparément. Aucune fusion n’est autorisée ni nécessaire.

## Synthèse chiffrée avant/après découpage

Moyenne des deux médianes A et B du contrôle stabilisé, ns/clock. Écart positif = plus de temps. Ces écarts bruts ne constituent pas tous un effet démontré : les quatre passages détaillés ci-dessus montrent la dispersion. PCM et contextes identiques pour le découpage.

| Build | Profil | HQ | Scénario | Avant | Après | Écart du temps |
|---|---|---|---|---:|---:|---:|
| Debug | Discrete | False | 0 | 0.005112 | 0.004239 | -17.08 % |
| Debug | Discrete | False | 1 | 0.004174 | 0.003160 | -24.29 % |
| Debug | Discrete | False | 2 | 0.284606 | 0.240580 | -15.47 % |
| Debug | Discrete | False | 3 | 0.004672 | 0.003381 | -27.64 % |
| Debug | Discrete | False | 4 | 0.008148 | 0.006025 | -26.05 % |
| Debug | Discrete | False | 5 | 0.052530 | 0.045339 | -13.69 % |
| Debug | Discrete | False | 6 | 1.295757 | 1.187398 | -8.36 % |
| Debug | Discrete | False | 7 | 0.002861 | 0.002849 | -0.40 % |
| Debug | Discrete | True | 0 | 0.026440 | 0.022785 | -13.83 % |
| Debug | Discrete | True | 1 | 0.003699 | 0.003568 | -3.56 % |
| Debug | Discrete | True | 2 | 2.986286 | 2.899717 | -2.90 % |
| Debug | Discrete | True | 3 | 0.008378 | 0.007916 | -5.51 % |
| Debug | Discrete | True | 4 | 0.017938 | 0.019709 | +9.87 % |
| Debug | Discrete | True | 5 | 0.086073 | 0.111148 | +29.13 % |
| Debug | Discrete | True | 6 | 1.292436 | 1.283222 | -0.71 % |
| Debug | Discrete | True | 7 | 0.004913 | 0.006223 | +26.68 % |
| Debug | Integrated | False | 0 | 0.004190 | 0.005067 | +20.94 % |
| Debug | Integrated | False | 1 | 0.003204 | 0.003507 | +9.44 % |
| Debug | Integrated | False | 2 | 0.279313 | 0.254962 | -8.72 % |
| Debug | Integrated | False | 3 | 0.004234 | 0.004191 | -1.00 % |
| Debug | Integrated | False | 4 | 0.007347 | 0.007228 | -1.63 % |
| Debug | Integrated | False | 5 | 0.052397 | 0.057984 | +10.66 % |
| Debug | Integrated | False | 6 | 1.379730 | 1.141481 | -17.27 % |
| Debug | Integrated | False | 7 | 0.003112 | 0.002512 | -19.29 % |
| Debug | Integrated | True | 0 | 0.024864 | 0.025764 | +3.62 % |
| Debug | Integrated | True | 1 | 0.003118 | 0.003529 | +13.18 % |
| Debug | Integrated | True | 2 | 2.753372 | 2.980761 | +8.26 % |
| Debug | Integrated | True | 3 | 0.008031 | 0.008547 | +6.43 % |
| Debug | Integrated | True | 4 | 0.023324 | 0.023197 | -0.54 % |
| Debug | Integrated | True | 5 | 0.111330 | 0.087754 | -21.18 % |
| Debug | Integrated | True | 6 | 1.410351 | 1.186400 | -15.88 % |
| Debug | Integrated | True | 7 | 0.004771 | 0.006116 | +28.17 % |
| Release | Discrete | False | 0 | 0.000904 | 0.000917 | +1.49 % |
| Release | Discrete | False | 1 | 0.000857 | 0.000678 | -20.99 % |
| Release | Discrete | False | 2 | 0.066264 | 0.055138 | -16.79 % |
| Release | Discrete | False | 3 | 0.000769 | 0.000718 | -6.51 % |
| Release | Discrete | False | 4 | 0.001303 | 0.001512 | +16.08 % |
| Release | Discrete | False | 5 | 0.005831 | 0.005894 | +1.08 % |
| Release | Discrete | False | 6 | 0.437760 | 0.432187 | -1.27 % |
| Release | Discrete | False | 7 | 0.000580 | 0.000542 | -6.72 % |
| Release | Discrete | True | 0 | 0.003917 | 0.003791 | -3.23 % |
| Release | Discrete | True | 1 | 0.000674 | 0.000911 | +35.14 % |
| Release | Discrete | True | 2 | 0.394172 | 0.425442 | +7.93 % |
| Release | Discrete | True | 3 | 0.001234 | 0.001253 | +1.50 % |
| Release | Discrete | True | 4 | 0.003240 | 0.003253 | +0.42 % |
| Release | Discrete | True | 5 | 0.013336 | 0.015101 | +13.23 % |
| Release | Discrete | True | 6 | 0.464537 | 0.469922 | +1.16 % |
| Release | Discrete | True | 7 | 0.000986 | 0.000987 | +0.10 % |
| Release | Integrated | False | 0 | 0.000994 | 0.000920 | -7.39 % |
| Release | Integrated | False | 1 | 0.000747 | 0.000672 | -10.10 % |
| Release | Integrated | False | 2 | 0.056792 | 0.053827 | -5.22 % |
| Release | Integrated | False | 3 | 0.000705 | 0.000993 | +40.85 % |
| Release | Integrated | False | 4 | 0.001361 | 0.001433 | +5.25 % |
| Release | Integrated | False | 5 | 0.005803 | 0.007213 | +24.29 % |
| Release | Integrated | False | 6 | 0.448529 | 0.451759 | +0.72 % |
| Release | Integrated | False | 7 | 0.000513 | 0.000535 | +4.19 % |
| Release | Integrated | True | 0 | 0.003880 | 0.004538 | +16.94 % |
| Release | Integrated | True | 1 | 0.000870 | 0.000766 | -12.06 % |
| Release | Integrated | True | 2 | 0.395784 | 0.430785 | +8.84 % |
| Release | Integrated | True | 3 | 0.001150 | 0.001162 | +1.04 % |
| Release | Integrated | True | 4 | 0.003034 | 0.003951 | +30.22 % |
| Release | Integrated | True | 5 | 0.013901 | 0.011641 | -16.25 % |
| Release | Integrated | True | 6 | 0.463087 | 0.431984 | -6.72 % |
| Release | Integrated | True | 7 | 0.000842 | 0.000916 | +8.73 % |

## Vérifications matérielles (points 7 et 8)

Les [captures physiques publiées par Maxim/Flygon en juillet 2025](https://www.smspower.org/forums/20577-PSGEmulationForNotAliasingAndAlsoPlayingSamples), dont GG VA0, montrent encore un signal haute fréquence pour 0/1 ; le filtrage analogique et l’aliasing des captures compliquent sa lecture. Elles ne justifient pas un niveau numérique constant imposé. Conserver les compteurs actifs ; ne pas ajouter un seuil logiciel de silence ni une correction analogique dans la puce. Le [manuel Game Gear Sega](https://www.smspower.org/Development/GGOfficialDocs) confirme registres, routage et division, pas une règle universelle de gel pour ces périodes.

Les deux archives de bruit de SMS Power sont conservées sous artifacts/sega-psg-reference-white-*.zip. La séquence TI publiée est le complément d’une rotation du modèle classique 15 bits à taps 0/1 (correspondance complète sur 32767 bits). La séquence nommée SegaVDP publiée ne correspond pas au modèle 16 bits annoncé par la même page : elle satisfait une récurrence de degré 15. Ne pas modifier le profil intégré sur cette base contradictoire. Le diagnostic algébrique du modèle discret actuel donne 11811, incompatible avec la période TI ; corriger seulement son masque 6 vers 3 en conservant graine, sens du décalage et convention de sortie. Le modèle SN76489A déjà validé possède le même motif classique décalé de deux étapes de sortie, vérifié sur 32768 positions ; aucune substitution appliquée.

Le front absolu en mode bruit lié au ton 3 reste insuffisamment caractérisé. Les compteurs coïncident mais la polarité peut différer : documenter cette limite et conserver ce chemin, plutôt qu’inventer un rephasage. La correction matériellement démontrée de sélection inclut SystemHardware.Sg1000II et Sg1000IIExtendedRam dans le profil discret, conformément au composant TI présent dans cette famille.

Tests complémentaires strictement concernés : limites 0/1/2/1023 et préservation de l’échéance lors d’une écriture ; cycle complet périodique/blanc des profils déclarés avec contrôle du motif et absence de sous-période. Le cas intégré est un contrôle de compatibilité du profil annoncé, pas une nouvelle certification matérielle. Aucun test de machine ou de FPS.

Confirmation utilisateur : conserver les périodes 0/1 et le profil intégré ; corriger le polynôme discret et vérifier son cycle complet. Le changement PCM est une correction de fidélité.

Validation renforcée demandée du bruit : chaque état est comparé dans son ordre à une récurrence indépendante (XOR direct des bits physiques, sans table NoiseFeedback), tous les états sont distincts jusqu’au retour à la graine. Le canal est audible et ses deltas datés sont reproduits dans un tampon de référence ; chaque bloc PCM et le contexte final du tampon sont comparés exactement. Ce contrôle vérifie donc aussi la publication des transitions, pas seulement la longueur du cycle.

Point 8 validé : les quatre cycles complets passent avec vérification de chaque état et de chaque bloc PCM daté ; les huit cas de périodes limites passent. Discrete blanc retrouve 32767 états, périodique 15 ; Integrated reste inchangé avec ses périodes déclarées 57337/16. Journaux sega-psg-hardware-tests.log et sega-psg-noise-sequence-tests.log.

Point 9 : copier temporairement le seul PSG corrigé comme référence indépendante des candidats. Ne plus comparer les empreintes au vieux contexte de 124 octets, mais au nouveau contexte de 168 octets et à son nouveau polynôme. Les comparaisons A/B/B/A vérifient automatiquement les empreintes PCM/PSG/tampon, y compris une reprise audible du scénario silencieux après la fenêtre chronométrée. La source et ses copies seront supprimées à la clôture ; conserver tous les journaux.

## Référence corrigée avant optimisation

| Build | Profil | HQ | Scénario | ns/clock (moyenne A1/A2) |
|---|---|---|---|---:|
| Debug | Discrete | False | 0 | 0.004863 |
| Debug | Discrete | False | 1 | 0.003840 |
| Debug | Discrete | False | 2 | 0.331487 |
| Debug | Discrete | False | 3 | 0.003533 |
| Debug | Discrete | False | 4 | 0.007064 |
| Debug | Discrete | False | 5 | 0.051902 |
| Debug | Discrete | False | 6 | 6.624209 |
| Debug | Discrete | False | 7 | 0.002772 |
| Debug | Discrete | True | 0 | 0.021695 |
| Debug | Discrete | True | 1 | 0.003455 |
| Debug | Discrete | True | 2 | 2.679415 |
| Debug | Discrete | True | 3 | 0.007585 |
| Debug | Discrete | True | 4 | 0.018028 |
| Debug | Discrete | True | 5 | 0.089477 |
| Debug | Discrete | True | 6 | 6.481170 |
| Debug | Discrete | True | 7 | 0.004949 |
| Debug | Integrated | False | 0 | 0.004395 |
| Debug | Integrated | False | 1 | 0.003291 |
| Debug | Integrated | False | 2 | 0.244667 |
| Debug | Integrated | False | 3 | 0.003366 |
| Debug | Integrated | False | 4 | 0.006544 |
| Debug | Integrated | False | 5 | 0.049663 |
| Debug | Integrated | False | 6 | 6.742501 |
| Debug | Integrated | False | 7 | 0.002684 |
| Debug | Integrated | True | 0 | 0.021588 |
| Debug | Integrated | True | 1 | 0.003506 |
| Debug | Integrated | True | 2 | 2.686606 |
| Debug | Integrated | True | 3 | 0.007851 |
| Debug | Integrated | True | 4 | 0.019507 |
| Debug | Integrated | True | 5 | 0.091311 |
| Debug | Integrated | True | 6 | 6.425159 |
| Debug | Integrated | True | 7 | 0.005848 |
| Release | Discrete | False | 0 | 0.000935 |
| Release | Discrete | False | 1 | 0.000692 |
| Release | Discrete | False | 2 | 0.054754 |
| Release | Discrete | False | 3 | 0.000746 |
| Release | Discrete | False | 4 | 0.001329 |
| Release | Discrete | False | 5 | 0.005852 |
| Release | Discrete | False | 6 | 0.476346 |
| Release | Discrete | False | 7 | 0.000561 |
| Release | Discrete | True | 0 | 0.004471 |
| Release | Discrete | True | 1 | 0.000676 |
| Release | Discrete | True | 2 | 0.427799 |
| Release | Discrete | True | 3 | 0.001230 |
| Release | Discrete | True | 4 | 0.003197 |
| Release | Discrete | True | 5 | 0.012207 |
| Release | Discrete | True | 6 | 0.447609 |
| Release | Discrete | True | 7 | 0.000888 |
| Release | Integrated | False | 0 | 0.000936 |
| Release | Integrated | False | 1 | 0.000806 |
| Release | Integrated | False | 2 | 0.059958 |
| Release | Integrated | False | 3 | 0.000789 |
| Release | Integrated | False | 4 | 0.001286 |
| Release | Integrated | False | 5 | 0.005831 |
| Release | Integrated | False | 6 | 0.489146 |
| Release | Integrated | False | 7 | 0.000606 |
| Release | Integrated | True | 0 | 0.004302 |
| Release | Integrated | True | 1 | 0.000679 |
| Release | Integrated | True | 2 | 0.460666 |
| Release | Integrated | True | 3 | 0.001646 |
| Release | Integrated | True | 4 | 0.004042 |
| Release | Integrated | True | 5 | 0.018735 |
| Release | Integrated | True | 6 | 0.443730 |
| Release | Integrated | True | 7 | 0.000907 |

Les deux copies identiques du composant corrigé retrouvent automatiquement les mêmes PCM, contextes PSG et contextes du tampon ; le scénario silencieux comprend une reprise audible hors chronométrage. La différence de PCM du bruit discret avec la référence initiale est attendue et ne sera pas imposée aux optimisations. Journaux sega-psg-corrected-Debug/Release.log.

Candidat 6.1 : ajouter uniquement le retour anticipé de AddDelta pour deux deltas nuls, comme dans le code demandé ; conserver les deux modes de rééchantillonnage et comparer A/B/B/A.

## Candidat 6.1 — retiré

Le tampon commun contrôle déjà les deltas nuls. Aucun bénéfice transversal n’est établi : Integrated silencieux Release passe de 0,000679 à 0,000636 ns/clock (-6,26 %), mais haute fréquence Release passe de 0,054016 à 0,055264 (+2,31 %) et bruit blanc HQ Debug de 0,018627 à 0,025294 (+35,79 %, avec dispersion). Retrait de ce seul ajout ; toutes les empreintes PCM/PSG/tampon concordaient. Journaux sega-psg-opt1-Debug/Release.log conservés.

Candidat 6.2 : ajouter dans Tone le décompte arithmétique demandé seulement pour deux sorties nulles, après la publication des deltas déjà assurée par Timing. Calculer nombre de transitions et date suivante en long, puis convertir la date en int avec contrôle de dépassement ; ne pas modifier la boucle audible ni les phases. Vérifier automatiquement le retour à l’audibilité contre la référence itérative, hors chronométrage.

Premier candidat 6.2 : silencieux Integrated Debug 0,003144 vers 0,002420 ns/clock (-23,01 %) et Discrete Release 0,000700 vers 0,000490 (-29,95 %), signatures identiques, mais haute fréquence Integrated Release 0,053708 vers 0,057029 (+6,18 %). Ne pas conserver ce premier corps en l’état. Le calcul long ajouté au corps partagé peut changer le code JIT du chemin audible : isoler uniquement ce calcul silencieux dans une méthode privée non inlinée de Tone, appelée sur la branche silencieuse, et remettre la boucle audible dans son corps initial. Même algorithme, mêmes champs, même emplacement après publication des deltas ; comparer à nouveau avant conservation.

## Candidat 6.2 — retiré après deux essais

L’isolation du calcul silencieux conserve les gains du scénario muet (Discrete Release 0,000677 vers 0,000492, -27,31 % ; Integrated Debug 0,003662 vers 0,002380, -35,02 %), mais haute fréquence Integrated Release passe de 0,054197 à 0,062316 (+14,98 %, retrouvé dans les deux passages candidats). Le premier corps avait déjà pénalisé ce chemin. Retrait des deux variantes, y compris méthode et attribut NoInlining ajoutés ; ne pas conserver une régression audible pour afficher un gain au repos. Empreintes identiques dans tous les cas, donc problème de performance et non de fidélité. Journaux opt2 et opt2-separated conservés.

Candidat 6.3 : restaurer Tone itératif de référence, puis charger uniquement les invariants de boucle demandés dans des variables locales : incrément et amplitudes pour les tons ; incrément, amplitudes, mode, largeur et masque pour le bruit. Ces valeurs ne changent pas pendant Update, qui n’appelle aucun callback utilisateur. Mesurer ce candidat seul.

Candidat 6.3, premier passage : haute fréquence Integrated Debug 0,241465 vers 0,220372 (-8,74 %) et Discrete Release 0,053618 vers 0,043971 (-17,99 %). Le passage incluant les nouvelles variables de bruit mesure un surcoût sur le blanc HQ de 0,017294 vers 0,018255 (+5,55 %) : retirer cette seule partie de l’essai, garder les invariants de tonalité pour la comparaison suivante.

La référence corrigée révèle également le coût exact de Configure : après rétablissement des registres matériels, l’accès Volumes est maintenant répété quatre fois par invocation, alors qu’avant la correction les amplitudes erronément stockées étaient lues directement. Sans retirer la correction, charger ce même ReadOnlySpan une fois avant la boucle de Configure ; la correspondance des seize niveaux et les coefficients de mixage ne changent pas. Il s’agit du même retrait de lectures invariantes de boucle, sans nouveau cache ni modification du mixage.

## Candidat 6.3 — partie Tone/Configure retenue

Après isolation : Discrete haute fréquence Release 0,054559 vers 0,044592 (-18,27 %), Integrated 0,053967 vers 0,044020 (-18,43 %). Configure fréquent Debug 6,357480 vers 2,653920 (-58,26 %), sans supprimer la correction des registres matériels. Le cache des invariants de bruit a été retiré pour limiter les modifications ; les temps bruit HQ restent dispersés et ne démontrent pas un gain Debug. Aucun effet ne lui est attribué. PCM/état/tampon identiques dans les quatre passages de tous les scénarios, reprise audible comprise. Journaux opt3 et opt3-focused conservés.

Candidat 6.4 : la référence est maintenant cette version validée. Remplacer exclusivement NoiseFeedback par le XOR des deux taps établis : distance 1 pour masque 3, distance 3 pour masque 9, déterminée une fois au début de la génération. Conserver graine, largeur, compteur, polarité et dates. Comparer les signatures et les temps avant conservation ; aucun changement de polynôme dans cette optimisation.

## Candidat 6.4 — retenu

Bruit blanc Discrete rapide Debug 0,005888 vers 0,004239 ns/clock (-28,01 %, deux passages candidats sous les deux références). Integrated rapide Release 0,001355 vers 0,001196 (-11,77 %). HQ : écarts non concluants, aucun gain revendiqué. Les empreintes PCM/PSG/tampon restent strictement identiques dans toute la matrice. Le XOR ne modifie aucun tap ni aucune date. Journal opt4 conservé. La table de rétroaction devenue inutilisée est supprimée.

Candidat 6.5 : garder les générateurs actuels et déplacer la publication préalable du delta dans chacun d’eux. Timing appellera successivement UpdateTone(0), UpdateTone(1), UpdateTone(2), UpdateNoise ; chacun conserve sa garde d’échéance et publie le delta avant cette garde. Aucun appel n’est ajouté dans les boucles de transitions. Mesurer les petits intervalles en particulier et retirer si les appels supplémentaires ne sont pas rentables.


## Candidat 6.5 — retiré

Les signatures restent identiques, mais les écritures fréquentes Release régressent : Discrete 0,005943 vers 0,009807 ns/horloge maître (+65,02 %), Integrated 0,005915 vers 0,008370 (+41,50 %). Le bénéfice haute fréquence ne justifie pas ce surcoût. Timing, Tone et Noise sont rétablis depuis la référence validée 6.3 + 6.4 ; aucun changement matériel retiré. Journaux opt5 conservés.

## Candidat 6.6 — non développé

Les mesures existantes ne démontrent pas un coût significatif du bruit silencieux ; aucune instrumentation dédiée ne justifie un nouvel algorithme. La condition préalable du point 6.6 n’est pas remplie. Conservation de l’évolution exacte du LFSR, sans table ni regroupement supplémentaire.

## Clôture des expériences

Conservés : invariants Tone/Configure et XOR direct. Retirés : garde de delta nulle, avancement arithmétique silencieux, invariants Noise expérimentaux et orchestration 6.5. Corrections des registres, contextes et polynôme Discrete conservées indépendamment de leurs performances. Les durées ci-dessus sont en ns par horloge maître, pas par cycle PSG et pas des FPS machine.


- [x] Réparer dans ce document l’encodage altéré par une lecture Python utilisant la page de codes Windows, sans modifier son contenu.


## Validation finale

27 tests PSG ciblés réussis en Debug et 27 en Release : registres, restauration PCM avec deltas en attente, rejet sans mutation, périodes limites, cycles complets et ordre du LFSR, transitions audio, routage stéréo Game Gear et dépendance de fréquence du mode 3. Ce dernier contrôle préserve le comportement existant ; il ne prétend pas résoudre la phase matérielle encore non établie. Compilation ciblée Sega Debug réussie : zéro erreur, trois avertissements hors du PSG. Aucun autre module ni jeu testé. Journaux final-Debug, final-Release et sega-build conservés.

La mutualisation avec SN76489A n’est pas appliquée : phases de sortie, conventions initiales, amplitudes, horloges et interface stéréo/par canal diffèrent. Les registres et la séquence discrète corrigée sont comparables avec les décalages documentés ; substituer les composants demanderait de modifier l’interface SN76489A et de mesurer cette substitution, hors autorisation actuelle.
