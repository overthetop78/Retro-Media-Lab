# **SH7095 — Corrections matérielles et optimisations**

L'analyse du commit `125b04d` révèle plusieurs défauts préexistants, indépendants du découpage. Certains périphériques sont seulement partiellement émulés.

La référence matérielle est le [Hitachi SH7095 Hardware User Manual](https://www.manualslib.com/manual/1833111/Hitachi-Sh7095.html?utm_source=chatgpt.com), et non le comportement approximatif d'un autre émulateur.

## **1. INTC — Sélection incorrecte des interruptions FRT**

**Fichier :** `Services/INTC/Sh7095.INTC.cs`

### **Code actuel**

```
if ((_io[0x11] & _io[0x10] & 0x8e) != 0)
    Consider(
        _io[0x60] & 15,
        (_io[0x11] & 0x80) != 0
            ? _io[0x66]
            : (_io[0x11] & 0x0c) != 0
                ? _io[0x67]
                : _io[0x68]);
```

### **Problème**

Le code vérifie correctement qu'au moins une interruption est active et autorisée, mais sélectionne ensuite son vecteur à partir des flags bruts, sans tenir compte des autorisations individuelles.

Par conséquent, un flag Input Capture désactivé peut détourner une interruption Compare Match pourtant autorisée.

### **Code de remplacement**

```
int frtPending = _io[0x11] & _io[0x10] & 0x8e;

if (frtPending != 0)
{
    int vector = (frtPending & 0x80) != 0
        ? _io[0x66]
        : (frtPending & 0x0c) != 0
            ? _io[0x67]
            : _io[0x68];

    Consider(_io[0x60] & 15, vector);
}
```

**Correction indispensable**, sans allocation ni parcours supplémentaire.

## **2. DMAC — Le transfert continue après une erreur DMA**

**Fichier :** `Services/DMAC/Sh7095.DMAC.Transfer.cs`

### **Problème**

`DmaReady()` vérifie DMAOR, mais `TransferDma()` ne le vérifie pas. Si DMAOR est modifié pendant une transaction, la boucle peut poursuivre les transferts.

### **Code à ajouter**

Au début de `TransferDma()` :

```
if ((_io[0x1b3] & 7) != 1)
    return false;
```

Il faut conserver cette vérification dans `DmaReady()` également : les deux méthodes n'ont pas la même responsabilité.

## **3. DMAC — Calculs invariants effectués à chaque transfert**

**Fichier :** `Services/DMAC/Sh7095.DMAC.Transfer.cs`

### **Code actuel**

À l'intérieur de la boucle `for` :

```
int sm = (int)(control >> 12 & 3);
int dm = (int)(control >> 14 & 3);

source = unchecked(source + (uint)(
    sm == 1 ? size : sm == 2 ? -size : 0));

destination = unchecked(destination + (uint)(
    dm == 1 ? size : dm == 2 ? -size : 0));

count--;
```

### **Code de remplacement**

Avant la boucle :

```
int sm = (int)(control >> 12 & 3);
int dm = (int)(control >> 14 & 3);

uint sourceStep = unchecked((uint)(
    sm == 1 ? size : sm == 2 ? -size : 0));

uint destinationStep = unchecked((uint)(
    dm == 1 ? size : dm == 2 ? -size : 0));
```

Dans la boucle :

```
source = unchecked(source + sourceStep);
destination = unchecked(destination + destinationStep);
count--;
```

Cela conserve le comportement actuel et retire les décodages répétitifs, notamment pendant les transferts de 16 octets.

**Gain à mesurer**, particulièrement en Debug.

## **4. DMAC — Fonctionnalités matérielles manquantes**

Le manuel Hitachi confirme que le DMAC possède davantage de fonctionnalités que celles actuellement implémentées.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.manualslib.com\&sz=32)

ManualsLib+1



| Fonction                        | État actuel   |
| ------------------------------- | ------------- |
| Deux canaux                     | Implémenté    |
| Transfert 8/16/32 bits          | Implémenté    |
| Transfert 16 octets             | Partiel       |
| Priorité fixe                   | Implémenté    |
| Priorité alternée (round-robin) | Absente       |
| Cycle-steal                     | Partiel       |
| Burst                           | Partiel       |
| Requêtes SCI/FRT                | Absentes      |
| DRCR0/DRCR1                     | Non exploités |
| Durées selon les accès bus      | Absentes      |
| Adressage simple/double         | Incomplet     |

Le coût systématique de deux cycles dans `RunDma()` est notamment une approximation.

Ces éléments nécessitent une correction matérielle complète et pas simplement une optimisation de la boucle existante.

## **5. DIVU — Mauvaise saturation des divisions signées**

**Fichier :** `Services/DIVU/Sh7095.DIVU.cs`

### **Code actuel**

```
if (overflow)
{
    _io[0x10b] |= 1;
    quotient = dividend < 0
        ? int.MinValue
        : int.MaxValue;
}
```

### **Problème**

Lors d'une division non nulle dont le résultat dépasse la capacité du registre, le signe du dividende seul ne permet pas de déterminer le signe du quotient.

Par exemple :

```
-2147483648 / -1 = +2147483648
```

Le résultat déborde positivement, mais l'implémentation actuelle sature négativement.

### **Code proposé pour le signe de saturation**

```
if (overflow)
{
    _io[0x10b] |= 1;

    bool negative = divisor == 0
        ? dividend < 0
        : (dividend < 0) != (divisor < 0);

    quotient = negative
        ? int.MinValue
        : int.MaxValue;
}
```

Il reste à vérifier précisément les valeurs matérielles du reste en cas de débordement et de division par zéro avant de remplacer intégralement `Divide()`.

## **6. Context — Allocations inutiles**

**Fichiers :**

- `Services/Context/Sh7095.Context.Save.cs`
- `Services/Context/Sh7095.Context.Load.cs`

### **Code actuel**

```
int[] words = new int[9];
```

### **Remplacement dans LoadContext**

```
Span<int> words = stackalloc int[9];
```

### **Remplacement dans SaveContext**

```
Span<int> words = stackalloc int[9]
{
    _ocra,
    _ocrb,
    _frtRemainder,
    _wdtRemainder,
    _dmaBudget,
    _externalLevel,
    _externalVector,
    Dreq[0] ? 1 : 0,
    Dreq[1] ? 1 : 0
};
```

Il faut également supprimer le tableau temporaire :

```
new[] { _io, _cache, _valid, _lru }
```

En remplaçant son parcours par les quatre copies successives.

Le format de 6 208 octets reste strictement identique.

## **7. Autres défauts matériels identifiés**

| Unité | Défaut constaté dans le code                                                        |
| ----- | ----------------------------------------------------------------------------------- |
| INTC  | Arbitrage des interruptions de même priorité incomplet                              |
| SCI   | Gestion des interruptions incomplète                                                |
| SCI   | Absence de distinction réelle entre registre de transmission et registre à décalage |
| SCI   | Durée systématique de dix bits                                                      |
| WDT   | Absence de reset matériel sur débordement                                           |
| WDT   | Modes watchdog et intervalle insuffisamment différenciés                            |
| FRT   | Horloge externe non implémentée dans l'avancement du timer                          |
| BSC   | Contrôleur de bus largement absent                                                  |
| UBC   | Contrôleur de points d'arrêt matériels absent                                       |

## **8. Validation et mesures**

Pour chaque correction :

- Tests ciblés du comportement matériel concerné.
- Mesures intrinsèques avant/après en Debug et Release.
- Comparaison des états et contextes pour les optimisations.
- Mesures sur Sega 32X en interprété et dynarec.
- Conservation des résultats en ns/opération et FPS.

**Audit encore partiel :** j'ai inspecté les implémentations DMAC, INTC, DIVU, SCI, WDT, les registres et la synchronisation du commit. Les remplacements proposés n'ont pas été compilés ni testés. Il reste notamment à approfondir le cache, les accès mémoire, le BSC et les détails des registres matériels avant de disposer d'un plan exhaustif.
## Exécution et décisions

- [x] 1 — INTC : modifier `Services/INTC/Sh7095.INTC.cs` pour choisir le vecteur dans les seuls flags FRT autorisés ; compléter `Sh7095.Tests.FRT.cs` avec quatre cas de sources masquées/actives.
- [x] 2 — DMAOR : modifier `Services/DMAC/Sh7095.DMAC.Transfer.cs` avec un contrôle au début, conserver DmaReady ; compléter `Sh7095.Tests.DMAC.cs` et `.Shared.cs` avec la désactivation pendant une lecture DMA.
- [x] 3 — Invariants : modifier `Services/DMAC/Sh7095.DMAC.Transfer.cs` pour calculer les pas avant la boucle ; comparer contexte et coût.
- [x] 4 — Corrections DMAC 4.1/4.2 ; 4.3 réservé.
  - [x] Modifier `Services/DMAC/Sh7095.DMAC.Transfer.cs` : quatre lectures de 32 bits par bloc, au plus Min(4,TCR) écritures, décrémentation par mot écrit et adresses conformes au manuel ; compléter `Sh7095.Tests.DMAC.cs` et `.Shared.cs` pour TCR 1–5 et adresses.
  - [x] Modifier `Services/DMAC/Sh7095.DMAC.cs`, `.Transfer.cs`, `Services/Reset/Sh7095.Reset.cs`, `Constants/Sh7095.Context.Constants.cs` et `Services/Context/Sh7095.Context.Save.cs`, `.Load.cs` : arbitrage alterné, premier canal 1 au reset, état restauré dans les octets réservés ; compléter les tests DMAC existants.
  - [x] Modifier ce document pour conserver les réserves 4.3 non encore spécifiées, sans les inventer.
- [x] 5 — DIVU : modifier `Services/DIVU/Sh7095.DIVU.cs` pour le signe du quotient de saturation selon le manuel, sans inventer le reste ; compléter un fichier de tests existant et consigner la réserve matérielle.
- [x] 6 — Contexte : modifier `Services/Context/Sh7095.Context.Save.cs` et `.Load.cs` : stackalloc de neuf mots et copies successives ; comparer les octets et allocations avant/après.
- [ ] 7 — Compléments matériels définis.
  - [x] Modifier `Services/INTC/Sh7095.INTC.cs` : priorité DIVU, DMAC, WDT, BSC lorsqu’implémenté, SCI, FRT ; compléter les tests existants d’arbitrage.
  - [x] Modifier `Services/Reset/Sh7095.Reset.cs` : valeurs BSC prescrites, conserver le bit maître/esclave ; compléter les tests de reset existants.
  - [x] Modifier `Services/SCI/Sh7095.SCI.Receive.cs`, `Constants/Sh7095.SCI.Constants.cs` et `Services/INTC/Sh7095.INTC.cs` : réception avec overrun sans écrasement et quatre interruptions SCI ; compléter les tests existants.
  - [ ] Créer `Services/SCI/Sh7095.SCI.Status.cs`, modifier `.SCI.cs`, `Services/Registers/Sh7095.Register.Read.cs`, `.Write.cs`, `Services/Reset/Sh7095.Reset.cs`, `Services/Context/Sh7095.Context.Save.cs`, `.Load.cs` : protection SSR et sauvegarde du masque de lecture ; tester dans les fichiers existants.
  - [ ] Modifier ce document avec les réserves WDT/reset réentrant, TDR/TSR, BSC/UBC et autres fonctionnalités non définies ; aucun stub ni valeur arbitraire.
- [ ] 8 — Validation.
  - [ ] Créer `artifacts/sh7095-corrections/Bench.csproj` et `Program.cs` pour les mesures intrinsèques séparées ; consigner mesures, tests et comparaisons 32X interpréteur/dynarec dans ce document.
  - [ ] Supprimer `artifacts/sh7095-corrections/` et les seules sources/artefacts temporaires après conservation des résultats.

### Références et décisions utilisateur

Manuel : https://retrocdn.net/images/8/88/Hitachi_SH7095_Hardware_User_Manual.pdf . La table DMAOR, page imprimée 233, et la figure 9.5 privilégient le canal 1 au premier transfert ; une phrase de 9.3.3 dit canal 0. L’utilisateur choisit canal 1, hypothèse restant à confirmer sur matériel réel. Priorité fixe : canal 0.

L’utilisateur a corrigé sa proposition 4.1 : suivre 9.2.3 et 9.3.6, quatre lectures, Min(4,TCR) écritures, décrémentation par mot écrit, TE à zéro. Les tableaux de fonctionnalités encore non définies restent ouverts. Le second fichier joint fournit SCI réception/interruptions, SSR, et une correction WDT exigeant encore une gestion sûre du reset CPU et du signal externe.

### Résultats acquis 1–3

Avant correction : deux cas FRT échouent sur le vecteur d’une source masquée ; le test DMAOR exécute huit transferts au lieu d’un. Une première insertion DMAOR n’avait pas trouvé son bloc (fins de ligne) : remplacement corrigé avec assertion de présence. Le contrôle est effectivement présent dans TransferDma et conservé dans DmaReady.

16/16 tests SH7095 Debug (146 ms), 16/16 Release (132 ms), dans les fichiers existants. Quatre nouveaux cas FRT et un cas DMAOR. Aucune attente matérielle modifiée pour faire réussir les tests.

Mesures .NET 10 x64, tiered compilation désactivée, chauffe 20 000 appels, cinq passages de 100 000 appels (10 000 pour contexte), délégués typés sans invocation réflexive dans la mesure. CPU libéré par ClearCodeCache dans finally.

Référence initiale min/médiane/max ns : INTC Debug 62,614/76,909/84,890 et Release 4,759/4,840/6,050 ; DMA 181,989/192,281/204,175 et 27,552/28,546/33,617. SaveContext 3335,720/3718,140/3847,950 et 312,020/323,900/430,220 ; LoadContext 3525,460/3721,550/4034,080 et 365,930/393,240/581,750. Allocations contexte : 272 octets Debug, 152 Release.

Point 3 isolé, contrôle DMAOR présent des deux côtés : DMA Debug 185,851/188,078/228,552 → 174,495/175,853/177,416 ns (médiane −6,50 %) ; Release 26,522/26,613/34,781 → 25,588/25,614/49,671 ns (−3,75 %, maximum dispersé). Aucun gain FPS extrapolé. Les passages exploratoires avant insertion effective DMAOR ou avec timestamp de copie ancien ne sont pas retenus pour cette comparaison.

INTC après points 1–3 : 57,245/59,582/62,220 Debug et 5,002/5,008/5,122 Release. Correction conservée pour son comportement, sans promesse de gain Release. Zéro octet alloué par appel INTC/DMA.

Contexte identique pour les invariants : SHA256 234ABB49A57CFDC52DA16E7C18913A58B2AC58BECC1165568D8B9C067D49EECE, 2 080 000 lectures et autant d’écritures. Aucun commit automatique.

### Compléments appliqués jusqu’au point 7 défini

4.1 : quatre lectures source sont mises en tampon sur la pile avant les écritures, y compris pour un dernier bloc de 1–3 mots. SAR progresse de 16 indépendamment de SM, DAR suit le mode sélectionné pour chaque mot écrit. Les cinq valeurs TCR 1–5 vérifient les adresses, compteurs, nombres de lectures/écritures et TE. Les programmes doivent respecter la limite de 16 octets pour SAR spécifiée en 9.2.1 ; aucun nouveau code d’erreur inventé pour le comportement déclaré indéfini hors de cette limite.

4.2 : premier canal round-robin 1 selon le choix utilisateur, canal 0 en fixe, changement après transfert réussi. Contradiction du manuel documentée dans Reset. Phase sauvegardée dans l’octet réservé 6144, taille du contexte toujours 6208. Tests de priorité fixe, alternée et reprise de phase après restauration réussis. 4.3 reste réservé aux compléments, sans ajout de cycles bus arbitraires.

Mesures après corrections DMAC 4, min/médiane/max ns : Debug 214,549/218,180/238,325 ; Release 31,988/34,411/64,111. Une répétition avant DIVU donne 204,550/216,714/219,219 et 31,965/32,332/39,873. Le surcoût par rapport au point 3 est conservé comme coût de correction matérielle (tampon et lectures complètes), aucun gain annoncé sur cette correction. Contexte du banc à ce stade : 2800E7E4BC2984C6DF4E0E2BE3613F5FC43D00FB0899A4033B697AC98CDBEDBA ; changement attendu par ajout de l’état round-robin.

5 : correction du signe de saturation, cinq cas couvrant 32/32, 64/32, débordements positifs/négatifs et diviseur zéro. Le reste n’est pas réinventé : le manuel décrit un résultat intermédiaire après six cycles et distingue OVFIE ; cette fidélité complète n’est pas revendiquée par le seul patch du signe. Benchmark du chemin overflow avant/après : Debug 156,617/162,737/169,989 → 152,539/162,803/191,135 ns ; Release 6,786/7,834/8,648 → 7,035/8,271/39,839 ns. Dispersion, pas une optimisation revendiquée. Le contexte change légitimement avec le quotient corrigé.

6 : copies successives et Span stackalloc, sans modification du contexte existant. Avant/après point 6, SHA256 strictement identique C1A2B34F6C11CA71FA9A9C3C11A43319EFF1D393E1BD6ABBB5CFF9835906FEE8, y compris après restauration. SaveContext Debug 3276,020/3391,550/3624,200 → 3319,530/3324,350/3463,140 ns ; Release 309,620/310,850/834,780 → 304,060/306,780/348,830. LoadContext Debug 3454,870/3617,160/4034,910 → 3299,610/3480,020/3812,760 ; Release 363,320/433,000/589,150 → 367,860/369,910/561,200 ns. Allocations retirées : 120 octets/appel Debug (272 → 152) ; Release inchangé à 152 octets, les anciennes allocations étant déjà optimisées en partie par le JIT. Les allocations résiduelles des autres méthodes restent hors de ce nettoyage.

7.1/7.2 et réception SCI : ordre des sources INTC selon table 5.4, comparaison stricte conservée, pas de fausse source BSC refresh. Valeurs BSC selon table 7.2 avec bit maître/esclave conservé. Réception SCI conforme au complément : ancienne donnée conservée en overrun, blocage sur erreur et quatre sources ERI/RXI/TXI/TEI séparées. La protection SSR et le reset WDT sûr restent en attente de clarification affichée ; aucun handler WDT vide ajouté ni Reset réentrant.

Validation intermédiaire : 137/137 contrôles Debug (354 ms), comprenant les tests SH7095, puces 32X, cache natif SH2 et idle concernés. Le total inclut les tests préexistants, pas uniquement les nouveaux cas. Pas de validation globale finale ni de FPS annoncés à ce stade.

Mesures après le point 7 défini, min/médiane/max ns : INTC Debug 62,159/62,559/67,194 et Release 4,955/4,956/5,038 ; DMA 203,193/204,097/212,475 et 32,383/32,692/38,979 ; DIVU 151,235/164,019/177,159 et 6,910/6,925/8,741 ; Save 3249,100/3271,140/3442,280 et 301,620/304,640/518,770 ; Load 3214,430/3742,360/3773,650 et 357,350/361,580/421,170. Contexte du banc 5C2EA04A06B377B79EEC54461B5F20D24B1EC0972E6E6486C4B1E20DDEC0E7CB, différence attendue des valeurs BSC initiales. 2 080 000 lectures et autant d’écritures.

Validation Release du même état intermédiaire : 137/137 (323 ms). Le bloc SSR/WDT attend la réponse à la clarification ; aucun test ou FPS de clôture annoncé tant que ce choix n’est pas arrêté. Les bancs temporaires restent nécessaires à la suite du lot. Aucun commit.
