# **SH7095 — Audit complémentaire complet**

## Appartenance du cœur SH-2 — reprise des sources

Le cœur utilisé par `Sh7095` est déplacé sous `CPU/Hitachi/SH7095/Modules/SH2/`, avec sa table d’opcodes, ses constantes et sa traduction native. Le type du cœur, l’instance `Cpu` et le bus interne `CpuBus` ne sont plus publics. Les accès de la 32X passent par l’API du SH7095 dans `Services/Sh7095.Cpu.Access.cs` ; les échanges entre le cœur, le cache et les périphériques restent internes à la puce.

Les algorithmes et le format des contextes sont conservés. Les références des tests existants sont actualisées pour le déplacement. Aucune compilation, aucun test ni benchmark exécuté pour cette reprise. Les résultats historiques ci-dessous ne valident pas ces modifications.

Référence du code : commit [`5757e7d`](https://github.com/overthetop78/Retro-Media-Lab/commit/5757e7dc3bafcdb1b2dab365b343b11bc3bd5cea?utm_source=chatgpt.com).

Au-delà des corrections précédentes, j'ai identifié des problèmes dans les chemins communs à l'interpréteur et au dynarec, notamment dans le cache matériel, la gestion des versions du code et les accès mémoire.

## **1. Cache — Éviter les invalidations inutiles du dynarec**

**Fichier :** `Services/Cache/Sh7095.Cache.Update.cs`

### **Code actuel**

```
private void UpdateCached(uint address, byte value)
{
    int line = FindLine(address);
    if (line >= 0)
    {
        int offset = line * 16 + (int)(address & 15);
        _codeVersions[line]++;

        if (_cache[offset] != value &&
            (_compiledCacheWords[line] &
                (1 << (offset >> 1 & 7))) != 0)
            _codeEpochCounter++;

        _cache[offset] = value;
    }
}
```

### **Problème**

`_codeVersions[line]` est incrémenté même lorsque la donnée écrite est strictement identique.

Cela peut provoquer des revalidations inutiles du code compilé. De plus, une écriture 32 bits effectue actuellement quatre recherches de cache.

### **Remplacement**

```
private void UpdateCached(uint address, byte value)
{
    int line = FindLine(address);

    if (line < 0)
        return;

    int offset = (line << 4) + (int)(address & 15);

    if (_cache[offset] == value)
        return;

    _cache[offset] = value;
    _codeVersions[line]++;

    if ((_compiledCacheWords[line] &
        (1 << ((offset >> 1) & 7))) != 0)
    {
        _codeEpochCounter++;
    }
}
```

Le comportement matériel reste identique. Seul le suivi logiciel des modifications effectives est optimisé.

## **2. Cache — Optimiser les écritures 16 et 32 bits**

**Fichiers :**

- `Services/Cache/Sh7095.Cache.Update.cs`
- `Services/Memory/Sh7095.Memory.Write.cs`

### **Code actuel pour 32 bits**

```
for (int i = 0; i < 4; i++)
    UpdateCached(
        p + (uint)i,
        (byte)(v >> ((3 - i) * 8)));
```

Une écriture alignée de 32 bits ne traverse jamais deux lignes de cache de 16 octets.

### **Ajouter**

```
private void UpdateCached32(uint address, uint value)
{
    int line = FindLine(address);

    if (line < 0)
        return;

    int offset = (line << 4) + (int)(address & 15);
    var bytes = _cache.AsSpan(offset, 4);

    uint previous =
        System.Buffers.Binary.BinaryPrimitives
            .ReadUInt32BigEndian(bytes);

    uint changed = previous ^ value;

    if (changed == 0)
        return;

    System.Buffers.Binary.BinaryPrimitives
        .WriteUInt32BigEndian(bytes, value);

    _codeVersions[line]++;

    int word = (offset & 15) >> 1;
    int mask = 0;

    if ((changed & 0xffff0000u) != 0)
        mask |= 1 << word;

    if ((changed & 0x0000ffffu) != 0)
        mask |= 1 << (word + 1);

    if ((_compiledCacheWords[line] & mask) != 0)
        _codeEpochCounter++;
}
```

Dans `Write32()` :

```
if ((p & 3) == 0)
{
    UpdateCached32(p, v);
}
else
{
    for (int i = 0; i < 4; i++)
        UpdateCached(
            p + (uint)i,
            (byte)(v >> ((3 - i) * 8)));
}

_external.Write32(p, v);
```

Créer de la même manière `UpdateCached16()` avec `ReadUInt16BigEndian` et `WriteUInt16BigEndian`.

**Réduction du nombre de recherches :**

| Écriture        | Avant | Après |
| --------------- | ----- | ----- |
| 8 bits          | 1     | 1     |
| 16 bits alignés | 2     | 1     |
| 32 bits alignés | 4     | 1     |

Cela bénéficie aux deux moteurs d'exécution. Aucun gain en ns ou FPS ne doit être annoncé avant mesure.

## **3. Cache — L'algorithme LRU est matériellement incorrect**

**Fichiers :** `Sh7095.Cache.Load.cs`, `Sh7095.Cache.Lookup.cs`, `Sh7095.Cache.AddressArray.cs`

Le code actuel utilise une rotation circulaire :

```
int way = first + _lru[set] % (4 - first);

_lru[set] = (byte)((_lru[set] + 1) & 3);
```

Ce n'est pas l'algorithme pseudo-LRU du SH7095, qui possède quatre voies, 64 ensembles et des lignes de 16 octets.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://retrocdn.net\&sz=32)

retrocdn.net+1



Cette erreur concerne autant l'interpréteur que le dynarec.

Il faut remplacer cette rotation par l'état pseudo-LRU matériel, mettre à jour cet état lors des accès concernés et synchroniser son exposition dans l'Address Array.

### **Code proposé pour le remplacement des voies**

Créer `Services/Cache/Sh7095.Cache.Lru.cs` :

```
namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void TouchCacheWay(int set, int way)
    {
        int lru = _lru[set];

        _lru[set] = (byte)(way switch
        {
            0 => lru & 0x07,
            1 => (lru & 0x39) | 0x20,
            2 => (lru & 0x3e) | 0x14,
            3 => lru | 0x0b,
            _ => lru
        });
    }

    private int SelectCacheWay(int set)
    {
        int lru = _lru[set];

        if ((_io[0x92] & 8) != 0)
            return (lru & 1) != 0 ? 2 : 3;

        if ((lru & 0x38) == 0x38)
            return 0;

        if ((lru & 0x26) == 0x06)
            return 1;

        if ((lru & 0x15) == 0x01)
            return 2;

        return 3;
    }
}
```

**Réserve :** cette proposition doit être confrontée bit par bit à la table pseudo-LRU du SH7095 avant application. Je n'ai pas pu vérifier intégralement cette table.

Il faut distinguer la recherche pure `FindLine()` de l'accès matériel mettant à jour le LRU. Les recherches effectuées par le compilateur ne doivent pas modifier l'état matériel du cache.

## **4. Dynarec — Invalidation lors du remplacement d'une ligne**

**Fichier :** `Sh7095.Cache.Load.cs`

Actuellement, le remplacement incrémente `_codeVersions[line]`, mais ne modifie pas directement `_codeEpochCounter`.

Ajouter cette méthode :

```
private void InvalidateCompiledCacheLine(int line)
{
    _codeVersions[line]++;

    if (_compiledCacheWords[line] != 0)
    {
        _compiledCacheWords[line] = 0;
        _codeEpochCounter++;
    }
}
```

L'utiliser lorsque le contenu ou le mappage d'une ligne est effectivement remplacé ou invalidé :

- `LoadCacheLine()`
- `Purge()`
- `WriteAddressArray()`
- Purge générale par CCR.

Il faut toutefois vérifier le contrat de suivi des blocs SH-2 avant d'effacer les masques de mots compilés : un bloc encore conservé par le dynarec doit rester correctement surveillé.

## **5. Dynarec — Dépendance excessive au bus externe**

**Fichier :** `Sh7095.Bus.Cpu.Compilation.cs`

Dans `CodeVersion()` :

```
long external = owner._external.CodeVersion(physical);

if (external < 0)
    return -1;
```

Cette vérification intervient avant la recherche d'une ligne résidente dans le cache.

Une instruction présente dans le cache matériel possède pourtant une version propre, indépendamment de la possibilité de versionner sa mémoire externe.

Il faut réorganiser la méthode pour examiner d'abord la ligne résidente, puis consulter la version externe uniquement si nécessaire.

Cela évite aussi un appel au bus externe sur chaque validation de code résident.

## **6. Interpréteur et dynarec — Adresses réservées**

**Fichiers :** `Sh7095.Memory.Read.cs`, `.Write.cs`, `.Fetch.cs`, `Sh7095.Bus.WaitStates.cs`

Le décodage actuel utilise des régions de 512 Mio alors que plusieurs plages matérielles sont réservées.

| Plage               | Fonction               |
| ------------------- | ---------------------- |
| `00000000–07FFFFFF` | Mémoire cachée         |
| `20000000–27FFFFFF` | Mémoire cache-through  |
| `40000000–47FFFFFF` | Purge associative      |
| `60000000–7FFFFFFF` | Address Array          |
| `C0000000–C0000FFF` | Data Array             |
| `FFFF8000–FFFFBFFF` | Configuration SDRAM    |
| `FFFFFE00–FFFFFFFF` | Périphériques internes |

Les autres régions ne doivent pas être automatiquement converties en accès valides par le masque `0x1fffffff`.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.manualslib.com\&sz=32)

ManualsLib



Le comportement des accès réservés ne doit cependant pas être remplacé par une exception arbitraire : le manuel signale des comportements indéterminés.

## **7. Dynarec — Chemins natifs à contrôler**

Les fichiers suivants doivent également être audités dans le moteur SH-2 générique :

| Fichier                      | Contrôle nécessaire                      |
| ---------------------------- | ---------------------------------------- |
| `Sh2.NativeCachedReads.cs`   | Mise à jour LRU des lectures natives     |
| `Sh2X64Block.Memory.cs`      | Accès directs, alignement, invalidations |
| `Sh2X64Block.Idle.cs`        | Respect des échéances périphériques      |
| `Sh2.NativeIdle.cs`          | Réveil sur DMA et interruptions          |
| `Sh2.NativeTimingProfile.cs` | Comptabilisation des cycles              |
| `Sh2ReadPageMap.cs`          | Validité des mappages directs            |
| `ISh2Bus.cs`                 | Contrats des accès mémoire               |
| `ISh2NativeReadCacheBus.cs`  | Exposition de l'état du cache            |

Une optimisation native ne doit jamais contourner une modification matérielle observable du cache ou d'un périphérique.

## **8. Périmètre matériel restant**

| Unité        | Corrections restant à définir intégralement           |
| ------------ | ----------------------------------------------------- |
| Cache        | Pseudo-LRU, CCR, Address Array, cycles de remplissage |
| DMAC         | DRCR, requêtes internes, arbitrage et cycles bus      |
| DIVU         | Durée des divisions, résultats intermédiaires         |
| FRT          | Horloge externe, sorties compare match                |
| WDT          | RSTCSR, reset matériel, modes                         |
| SCI          | SSR, TDR/TSR, transmission synchrone et asynchrone    |
| BSC          | Attentes, largeur du bus, rafraîchissement            |
| UBC          | Points d'arrêt matériels                              |
| INTC         | NMI, vecteurs externes, masques des registres         |
| CPU          | Exceptions, standby, synchronisation                  |
| Dynarec      | Cohérence du cache, accès natifs, échéances           |
| Interpréteur | Coût des accès, décodage mémoire, exceptions          |

## **9. Mesures obligatoires**

Pour chaque optimisation, mesurer séparément :

| Configuration          | Avant | Après | Gain |
| ---------------------- | ----- | ----- | ---- |
| Debug — Interpréteur   | —     | —     | —    |
| Debug — Dynarec        | —     | —     | —    |
| Release — Interpréteur | —     | —     | —    |
| Release — Dynarec      | —     | —     | —    |

Mesures intrinsèques en ns/opération, puis mesures FPS sur Sega 32X, avec comparaison des états CPU, mémoire, vidéo et PCM.

**L'audit complet n'est pas terminé.** J'ai inspecté les chemins mémoire, cache, compilation et synchronisation du SH7095, mais pas encore l'intégralité des implémentations natives et interprétées du SH-2. Les points 7 et 8 constituent donc des travaux d'analyse restants, et non des corrections prêtes à appliquer. Aucun changement n'a été effectué dans le dépôt.
## Plan d’exécution du complément, après la revue 5757e7d

- [x] 1 — Versions du cache.
  - [x] Créer `artifacts/sh7095-cache/Bench.csproj` et `Program.cs` : référence locale des écritures de cache et boucle SH-2 exécutée en interpréteur et x64, Debug/Release, états et mémoire ; conserver les résultats ici.
  - [x] Modifier `Services/Cache/Sh7095.Cache.Update.cs` : ne suivre que les octets effectivement changés ; compléter les tests cache existants pour version/epoch inchangées en cas d’écriture identique.
- [x] 2 — Écritures multi-octets.
  - [x] Modifier `Services/Cache/Sh7095.Cache.Update.cs` et `Services/Memory/Sh7095.Memory.Write.cs` : helpers alignés 16/32 bits, repli existant pour non-aligné, masques des mots réellement changés ; compléter les tests existants aux frontières de lignes et mesurer séparément.
- [ ] 3 — Pseudo-LRU.
  - [ ] Créer `Services/Cache/Sh7095.Cache.Lru.cs` après vérification de la table 8.3 ; modifier `.Load.cs`, `.Lookup.cs`, `.AddressArray.cs` et les seuls accès matériels concernés pour exposer et actualiser les six bits selon le manuel, sans modifier l’état lors des recherches du compilateur.
  - [ ] Modifier les contrats et chemins natifs SH-2 cités au point 7 seulement si indispensables au même LRU matériel ; préciser les fichiers/actions après lecture de leur raccordement, puis compléter les tests existants.
- [ ] 4 — Remplacements et invalidations.
  - [ ] Modifier `Services/Cache/Sh7095.Cache.Load.cs`, `.Purge.cs`, `.AddressArray.cs`, `.Control.cs` et le suivi compilé seulement après vérification de la durée de vie des blocs ; conserver les masques tant que nécessaires aux blocs conservés et tester dans les fichiers natifs existants.
- [ ] 5 — Version du code résident.
  - [ ] Modifier `Services/Bus/Sh7095.Bus.Cpu.Compilation.cs` pour consulter d’abord les lignes résidentes ; compléter les tests existants avec un bus externe non versionnable et mesurer les appels évités.
- [ ] 6 — Adresses réservées.
  - [ ] Modifier ce document avec le décodage constaté dans `Services/Memory/Sh7095.Memory.Read.cs`, `.Write.cs`, `.Fetch.cs`, `Services/Bus/Sh7095.Bus.WaitStates.cs` et les règles matérielles établies ; définir les modifications de fichiers avant toute correction, sans inventer d’exception ni de valeur de bus indéterminée.
- [ ] 7 — Analyse des chemins natifs.
  - [ ] Modifier ce document avec le contrôle des fichiers SH-2 listés par l’audit et les éventuels écarts prouvés (LRU, accès directs, alignement, invalidations, échéances et cycles), sans modifier des comportements non spécifiés.
- [ ] 8 — Périmètre incomplet.
  - [ ] Modifier ce document avec les fonctions qui restent à définir et leur état réel ; ne pas créer d’implémentation approximative des unités manquantes.
- [ ] 9 — Validation et clôture.
  - [ ] Modifier ce document avec les mesures séparées, tests concernés et FPS 32X interpréteur/dynarec Debug/Release, comparaisons CPU/mémoire/vidéo/PCM et limites.
  - [ ] Supprimer `artifacts/sh7095-cache/` et les seules sources/artefacts temporaires après conservation des résultats utiles.

Précision du banc du point 1 : créer aussi `artifacts/sh7095-cache/Game.cs` pour Doom USA (ROM existante), préparation unique d’un état, capture de la seule zone vidéo active et mesures sur la machine complète, sans interface RML. Reprendre cet état pour les comparaisons homologues Debug/Release, interpréteur/dynarec ; 30 trames de chauffe et 60 mesurées (3 fenêtres de 20), PCM/vidéo/état CPU/mémoire contrôlés hors chronométrage. La capture PNG temporaire sert uniquement à identifier la scène. Aucun changement de production pour le banc. Référence historique Doom PAL non assimilée à cette nouvelle référence USA/NTSC.

Action complémentaire du point 2 avant clôture : modifier le seul helper `UpdateCached16` dans `Services/Cache/Sh7095.Cache.Update.cs` pour demander l’inlining si son extraction introduit un surcoût mesuré ; remesurer uniquement les écritures 16 bits concernées. Aucun changement de calcul, de SH-2 générique ou de rendu.

Précision utilisateur : Doom à zone 3D noire est exclu des références FPS de gameplay. Les mesures intrinsèques restent prioritaires. Space Harrier USA, niveau 1 correctement affiché à 320x224, remplace cette référence. Aucun correctif vidéo ni SH-2 générique autorisé. Vérifier les invalidations avec du code automodifiant après chaque changement du cache.

Le banc compare les deux seuls fichiers cache de référence (copie Git 5757e7d), le point 1 seul, puis les fichiers courants, avec restauration dans finally. Pas de modification d’autres composants ni de campagne de commits historiques. Consigner séparément les résultats 0/1/2. Les copies et scripts temporaires seront supprimés avec le banc.


### Mesures intrinsèques — points cache 1 et 2

.NET 10 x64, tiered compilation désactivée. Boucle SH-2 de quatre instructions (écriture, ADD ou NOP, BRA, delay slot), 6000 cycles de chauffe puis cinq passages de 60000 cycles. 12000 écritures par passage, 306000 cycles finaux. Ce sont des ns par écriture **boucle CPU comprise**, pas le temps d’un appel isolé UpdateCached. Le mode natif de ce banc utilise FullX64 et MultiInstruction ; une assertion vérifie FullNativeInstructions > 0. Le banc machine utilise les réglages natifs usuels de SegaEmu (68000 natif et SH-2 X64RegisterBlocks). Les modes sont conservés à l’identique entre versions homologues.

| Étape | Build / moteur | Taille / donnée | Min / médiane / max ns |
|---|---|---|---:|
| Référence | Debug / interpreter | 16 / same | 60.483 / 60.675 / 61.775 |
| Référence | Debug / interpreter | 16 / change | 61.325 / 62.467 / 294.167 |
| Référence | Debug / interpreter | 32 / same | 65.758 / 65.967 / 66.142 |
| Référence | Debug / interpreter | 32 / change | 66.625 / 66.725 / 67.067 |
| Référence | Debug / native-x64 | 16 / same | 238.492 / 240.017 / 412.150 |
| Référence | Debug / native-x64 | 16 / change | 239.525 / 239.892 / 412.675 |
| Référence | Debug / native-x64 | 32 / same | 243.150 / 267.100 / 343.450 |
| Référence | Debug / native-x64 | 32 / change | 245.608 / 251.558 / 371.183 |
| Référence | Release / interpreter | 16 / same | 55.442 / 56.542 / 56.942 |
| Référence | Release / interpreter | 16 / change | 55.125 / 56.225 / 68.108 |
| Référence | Release / interpreter | 32 / same | 64.400 / 64.942 / 79.492 |
| Référence | Release / interpreter | 32 / change | 65.283 / 65.550 / 67.850 |
| Référence | Release / native-x64 | 16 / same | 207.992 / 208.550 / 278.508 |
| Référence | Release / native-x64 | 16 / change | 208.033 / 208.467 / 265.975 |
| Référence | Release / native-x64 | 32 / same | 218.517 / 220.900 / 280.750 |
| Référence | Release / native-x64 | 32 / change | 219.417 / 231.733 / 344.850 |
| Point 1 | Debug / interpreter | 16 / same | 58,917 / 76,433 / 82,175 |
| Point 1 | Debug / interpreter | 16 / change | 60,142 / 60,175 / 60,683 |
| Point 1 | Debug / interpreter | 32 / same | 68,733 / 68,950 / 69,675 |
| Point 1 | Debug / interpreter | 32 / change | 70,533 / 73,575 / 104,558 |
| Point 1 | Debug / native-x64 | 16 / same | 248,200 / 253,650 / 331,100 |
| Point 1 | Debug / native-x64 | 16 / change | 236,675 / 266,075 / 470,417 |
| Point 1 | Debug / native-x64 | 32 / same | 247,042 / 247,892 / 352,008 |
| Point 1 | Debug / native-x64 | 32 / change | 247,317 / 269,750 / 497,317 |
| Point 1 | Release / interpreter | 16 / same | 53,233 / 54,183 / 76,542 |
| Point 1 | Release / interpreter | 16 / change | 56,050 / 57,600 / 72,533 |
| Point 1 | Release / interpreter | 32 / same | 63,567 / 63,842 / 65,183 |
| Point 1 | Release / interpreter | 32 / change | 65,525 / 85,350 / 118,308 |
| Point 1 | Release / native-x64 | 16 / same | 206,583 / 212,258 / 396,575 |
| Point 1 | Release / native-x64 | 16 / change | 209,167 / 247,425 / 276,650 |
| Point 1 | Release / native-x64 | 32 / same | 222,492 / 244,967 / 333,550 |
| Point 1 | Release / native-x64 | 32 / change | 222,675 / 234,292 / 281,433 |
| Point 2 avant ajustement inlining | Debug / interpreter | 16 / same | 53,442 / 54,592 / 69,933 |
| Point 2 avant ajustement inlining | Debug / interpreter | 16 / change | 68,642 / 70,100 / 85,608 |
| Point 2 avant ajustement inlining | Debug / interpreter | 32 / same | 52,583 / 54,733 / 66,125 |
| Point 2 avant ajustement inlining | Debug / interpreter | 32 / change | 54,308 / 55,817 / 71,192 |
| Point 2 avant ajustement inlining | Debug / native-x64 | 16 / same | 234,433 / 251,042 / 372,242 |
| Point 2 avant ajustement inlining | Debug / native-x64 | 16 / change | 231,375 / 235,367 / 300,742 |
| Point 2 avant ajustement inlining | Debug / native-x64 | 32 / same | 233,675 / 234,983 / 315,000 |
| Point 2 avant ajustement inlining | Debug / native-x64 | 32 / change | 231,400 / 241,025 / 299,292 |
| Point 2 avant ajustement inlining | Release / interpreter | 16 / same | 47,617 / 48,092 / 50,117 |
| Point 2 avant ajustement inlining | Release / interpreter | 16 / change | 62,550 / 79,942 / 93,342 |
| Point 2 avant ajustement inlining | Release / interpreter | 32 / same | 46,708 / 47,283 / 67,908 |
| Point 2 avant ajustement inlining | Release / interpreter | 32 / change | 48,567 / 48,892 / 51,358 |
| Point 2 avant ajustement inlining | Release / native-x64 | 16 / same | 201,808 / 202,800 / 251,592 |
| Point 2 avant ajustement inlining | Release / native-x64 | 16 / change | 238,583 / 335,558 / 348,567 |
| Point 2 avant ajustement inlining | Release / native-x64 | 32 / same | 199,950 / 200,100 / 204,183 |
| Point 2 avant ajustement inlining | Release / native-x64 | 32 / change | 202,525 / 229,317 / 297,792 |

Les écritures identiques faisaient progresser la version de ligne de 2/4 avant le point 1 ; elles la laissent stable après, sans supprimer l’écriture sur le bus externe. Les deux tests de reproduction échouaient avant, puis réussissent. Les temps ne montrent pas un gain uniforme du point 1 : il corrige le suivi logiciel des versions et réduit les revalidations évitables, sans différence d’état matériel. Les cas 32 bits du point 2 améliorent le débit local ; le helper 16 bits a nécessité l’ajustement suivant.

| 16 bits changeant, ajustement inlining seul | Avant min/médiane/max | Après min/médiane/max |
|---|---:|---:|
| Debug interpréteur | 69.992 / 79.108 / 96.733 | 53.025 / 53.617 / 80.517 |
| Debug x64 | 232.575 / 234.050 / 272.792 | 230.308 / 231.392 / 281.000 |
| Release interpréteur | 61.133 / 61.683 / 81.258 | 47.183 / 47.275 / 47.742 |
| Release x64 | 200.592 / 200.808 / 254.467 | 198.800 / 198.867 / 242.733 |

Le corps des helpers reste celui prévu ; seul UpdateCached16 demande l’inlining. Pas de modification du SH-2 générique. Les empreintes restent identiques pour chaque taille/scénario, dans les deux moteurs et builds :
- 16same : contexte `CF093F9B6915FF7B52FEE3D9422BB6862FFCCF09EE3D607C380A4994817329DE`, mémoire `10D277B0FBEB75CD5B067C97227DEF432D013D518A479BF4FF6C9F8FC5F3CB8A`.
- 16change : contexte `ECE733246988A199DCC95B0F274DA5657AEC1335B990A637DF6F40C043809AE6`, mémoire `79BD28D804FF199EBA8A59B4983BDA2341C3183BD2C98E78CF92A92FF8817D1B`.
- 32same : contexte `207373BD30A9A849D15966A9FCC9E6C188E901DB6C895BCC5AF8B57FD3A9AE31`, mémoire `D6FAAE524EEFF3C9DBC6EE5E75ABD15C6854049253CA7D2AA6A02D94910F6D30`.
- 32change : contexte `C365014E29FB3CE6716DB82FC01E3CD2B3F00AB72B391B88CBBD872D4DCA8DB5`, mémoire `092DE47E0E16F26E8042414FCF6C77311E78F9FE32FF22950926DBC876DEADBA`.

Validation des deux points : 12 tests ciblés d’écritures/masques/franchissements réussis en Debug ; les quatre cas de code automodifiant ont ensuite été renforcés et réussissent avec 40 cycles et un compteur X64RegisterBlockExecutions > 0, afin de vérifier une exécution native réelle, pas seulement la construction d’un bloc. Validation finale des mêmes chemins à faire après restauration du banc FPS.



### Space Harrier — références FPS homologues

Doom est exclu comme demandé : sa zone 3D noire n’est pas une référence de gameplay complet. Aucun correctif vidéo ou SH-2 générique n’est réalisé. Space Harrier USA, niveau 1 correctement affiché à 320x224, rendu logiciel, machine SegaEmu complète hors RML, audio actif à 44100 Hz. État de départ unique, 30 trames de chauffe, 60 trames mesurées en trois fenêtres de 20. Débit du seul RunFrame chronométré ; empreintes calculées hors chronométrage. Le dynarec machine correspond aux réglages natifs usuels 68000/SH-2 du module. Les comparaisons 0/1/2 ne changent que les deux fichiers cache, restaurés dans finally ; sources courantes vérifiées identiques aux copies de sauvegarde après exécution.

| Point | Build / moteur | FPS min / moyen / max |
|---|---|---:|
| 0 | Debug / interpreter | 22,904 / 24,255 / 27,198 |
| 0 | Debug / native-x64 | 13,357 / 15,587 / 18,014 |
| 0 | Release / interpreter | 108,816 / 110,823 / 113,645 |
| 0 | Release / native-x64 | 33,087 / 43,966 / 56,764 |
| 1 | Debug / interpreter | 21,891 / 23,206 / 25,950 |
| 1 | Debug / native-x64 | 12,409 / 14,780 / 18,157 |
| 1 | Release / interpreter | 108,612 / 111,052 / 115,691 |
| 1 | Release / native-x64 | 31,075 / 44,996 / 58,894 |
| 2 | Debug / interpreter | 22,425 / 24,037 / 27,907 |
| 2 | Debug / native-x64 | 13,685 / 15,655 / 17,194 |
| 2 | Release / interpreter | 106,298 / 110,056 / 117,139 |
| 2 | Release / native-x64 | 31,335 / 44,707 / 58,317 |

Point 0 = avant les deux modifications du cache ; 1 = écritures identiques ne modifiant plus les versions ; 2 = helpers 16/32 alignés, avec inlining du helper 16. Les moyennes n’établissent pas de gain global reproductible, compte tenu des plages recouvrantes et de la variation de charge selon la fenêtre. Les mesures intrinsèques restent la référence principale conformément à la consigne utilisateur.

Les 12 passages conservent exactement PCM `FE0516007756F223977E3E8489370028EC9974E34DD709F4E5DC652CD2D72315`, vidéo `6B908972236DF3116DA8BC91AD97AEC0A218806626EED062396EF1D7D134D49C`, état CPU/mémoire/contexte `A6FABAF1F95BBF11D21D5E8DCF3D4FDD8971E7BC06C094EFCA05AAA73D71A0EF`, PC master/slave `0600A11A/060002A2`, cycles `194367181/194367182`. Les compteurs de versions logiciels ne font pas partie des données matérielles sérialisées.

Validation après les modifications cache 1/2 et l’ajustement d’inlining : **173/173 Debug (346 ms), 173/173 Release (322 ms)**. Quatre nouveaux cas d’automodification (16/32 bits, blocs gérés/x64) exécutent effectivement les blocs, vérifient la nouvelle instruction après modification, le retour à l’ancien opcode et la conservation de la donnée cachée jusqu’à purge après une écriture externe. Les autres cas contrôlent masques de mots compilés, écritures identiques/write-through et franchissements non alignés. Aucun nouveau fichier permanent de tests.

Dernier contrôle 16 bits identique avec inlining : Debug interpréteur 52,617/66,058/78,742 ns, x64 229,750/233,250/269,200 ; Release interpréteur 70,825/81,650/82,392, x64 231,058/311,750/354,600. Ce passage est plus lent que la série précédente, y compris le coût natif majoritairement hors helper : il est conservé comme mesure défavorable et ne permet pas de revendiquer une amélioration universelle. Les empreintes restent strictement identiques.

### Point 3 — vérification matérielle et dépendance de périmètre

Tables 8.3/8.4 du manuel, pages imprimées 212–213 : les masques proposés de mise à jour des six bits et de sélection des voies sont conformes pour les états définis. Le manuel exige la mise à jour aux lectures, écritures et remplacements, et le zéro des bits LRU après CP. La rotation courante n’est pas ce pseudo-LRU.

Le contrat `CPU/Hitachi/SH2/Contracts/ISh2NativeReadCacheBus.cs` n’expose que Cache, Tags, Valid, Control et Policy ; il décrit expressément des lectures sans effet LRU. `_lru` est un tableau distinct propre au SH7095, inaccessible au chemin rapide natif actuel (`Sh2.NativeCachedReads.cs`). Une correction SH7095 seule ne peut donc pas produire le même état LRU lors des lectures natives rapides. Conformément à la nouvelle interdiction, aucun fichier du SH-2 générique n’est modifié et aucun chemin natif n’est désactivé pour contourner cette dépendance. Aucune correction partielle LRU n’est appliquée. Décision de report du seul point 3 demandée avant de passer au point 4.


Répétition ciblée, sans compilation ni changement du binaire, du cas 16 bits identique après inlining : Debug interpréteur 51,908/52,008/87,017 ns, x64 230,600/238,700/299,933 ; Release interpréteur 45,925/47,017/87,733, x64 207,108/233,317/260,125. La forte hausse de la série précédente n’est donc pas reproduite. Aucun gain dynarec uniforme n’est revendiqué. Les empreintes restent exactement identiques ; ces répétitions servent à distinguer la dispersion d’une régression de code, pas à sélectionner uniquement les meilleurs chiffres.


### Suite après revue e237039

L’utilisateur a autorisé l’évolution du contrat SH-2 générique nécessaire au pseudo-LRU. Ce motif de report est levé : correction et validations consignées dans [sh7095-revue-e237039.md](sh7095-revue-e237039.md). Le profilage et l’essai de préparation différée sont également documentés ; le surcoût global du dynarec et les périphériques non spécifiés restent ouverts.
