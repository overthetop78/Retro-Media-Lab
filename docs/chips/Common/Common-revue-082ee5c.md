# **Revue externe de Common**

Commit : [`082ee5c – Réorganiser et valider les composants Common et l’infrastructure dynarec`](https://github.com/overthetop78/Retro-Media-Lab/commit/082ee5c9fd5d2f647f1d9ba7fc485c30a9af859c?utm_source=chatgpt.com)

La nouvelle organisation est cohérente. Cependant, il reste plusieurs points à corriger avant de considérer l'infrastructure comme entièrement multiplateforme et optimisée.

## **1. État de l'architecture**

| Composant                                 | État                                       |
| ----------------------------------------- | ------------------------------------------ |
| Common/Dynarec                            | Bonne organisation                         |
| Séparation Windows/Linux                  | Effectuée                                  |
| Encodeur x64                              | Réorganisé                                 |
| Encodeur x86                              | Créé                                       |
| Encodeur ARM64                            | Créé                                       |
| Mémoire exécutable commune                | Créée                                      |
| ABI Windows/Linux                         | Créées                                     |
| Mutualisation des buffers de compilation  | Effectuée partiellement                    |
| Exécution des anciens dynarecs sous Linux | Pas encore disponible via `X64.CodeBuffer` |

La présence du support Linux dans Common ne signifie pas que les dynarecs existants fonctionnent déjà sous Linux : `X64.CodeBuffer.Create()` impose encore Windows x64, et les CPU existants génèrent du code suivant cette convention d'appel.

## **2. Corrections à apporter**

### **2.1&#x20;**`Arm64.Emitter.Control.cs`**&#x20;— allocation de pile incomplète**

Les méthodes `AllocateStack()` et `ReleaseStack()` acceptent un `ushort`, mais appellent `AddImmediate()`, qui refuse toute valeur supérieure à 4095.

Une allocation de 4096 octets, pourtant valide et correctement alignée, provoque donc une exception.

Il faut gérer les deux encodages ARM64 :

- Immédiat sur 12 bits.
- Immédiat sur 12 bits décalé de 12 positions.

Pour les tailles non représentables directement, générer plusieurs instructions.

### **2.2&#x20;**`Arm64.Emitter.Control.cs`**&#x20;— registres des paires**

`PushPair()` et `PopPair()` doivent vérifier les combinaisons de registres. En particulier, un `LDP` avec deux destinations identiques peut avoir un comportement architectural imprévisible.

Il faut refuser les combinaisons invalides avant d'émettre l'instruction.

### **2.3&#x20;**`X64.CodeBuffer.cs`**&#x20;— durée de vie de la mémoire exécutable**

Si `Windows.Unwind.Unregister()` échoue, `ReleaseHandle()` retourne immédiatement `false`, sans libérer la référence acquise sur `_allocation`.

Il faut gérer explicitement ce cas d'échec, sans libérer une zone mémoire encore référencée par Windows, mais sans perdre silencieusement les informations nécessaires à sa désinscription.

## **3. Optimisations concrètes restantes**

### **3.1&#x20;**`X64.Emitter.cs`**&#x20;— deux buffers différents**

Le x86 et l'ARM64 utilisent déjà le nouveau `Native.CodeBuffer`.

Le x64 utilise toujours :

```
private readonly List<byte> _code = [];
```

Il possède également toujours cette boucle :

```
private void Integer(ulong value, int bytes)
{
    for (int i = 0; i < bytes; i++)
    {
        Byte((int)value);
        value >>= 8;
    }
}
```

Alors que `Native.CodeBuffer` dispose déjà des méthodes optimisées :

```
WriteUInt16(...)
WriteUInt32(...)
WriteUInt64(...)
```

Il faut comparer les deux buffers et, si les performances sont au moins équivalentes, mutualiser leur utilisation. Cela évitera de maintenir deux mécanismes de stockage et de modification des instructions natives.

### **3.2&#x20;**`ArrayPointer.cs`**&#x20;— arithmétique 64 bits**

L'indexeur utilise désormais correctement un calcul 32 bits contrôlé.

En revanche, les opérateurs `+`, `-`, `++` et `--` passent par des calculs 64 bits contrôlés.

```
pointer._position = checked(
    (int)((long)pointer._position
        + (long)offset * Unsafe.SizeOf<T>()));
```

Les incréments et décréments unitaires peuvent être spécialisés :

```
public static ArrayPointer<T> operator ++(
    ArrayPointer<T> pointer)
{
    pointer._position = checked(
        pointer._position + Unsafe.SizeOf<T>());

    return pointer;
}
```

Même principe pour `--`.

C'est particulièrement intéressant puisque ces opérateurs étaient parmi les fonctions coûteuses du profilage VDP en Debug.

## **4. Autres défauts identifiés dans l'encodeur x64**

### **4.1&#x20;**`X64.Emitter.Control.cs`**&#x20;— calcul des sauts relatifs**

Dans `CallRelativeAddress()` :

```
uint offset = unchecked(NearDisplacement(displacement) - 5);
```

La vérification de la portée intervient **avant** la soustraction de la taille de l'instruction. Cela peut accepter une adresse hors portée ou refuser une adresse valide.

Correction :

```
uint offset = NearDisplacement(displacement - 5);
```

Même problème dans `JumpRelativeAddress()` :

```
uint offset = NearDisplacement(
    displacement - (condition is null ? 5 : 6));
```

La vérification doit porter sur le déplacement final encodé.

### **4.2&#x20;**`X64.Emitter.Memory.cs`**&#x20;—&#x20;**`LoadExtendIndexed()`

Cette méthode ne vérifie pas les tailles source et destination, contrairement à `LoadExtend()`.

Elle génère systématiquement `MOVSX` ou `MOVZX` sur 8 ou 16 bits, même si la source demandée est de 32 bits.

Il faut gérer correctement :

| Source            | Destination   | Instruction   |
| ----------------- | ------------- | ------------- |
| 8 bits            | 16/32/64 bits | MOVSX / MOVZX |
| 16 bits           | 32/64 bits    | MOVSX / MOVZX |
| 32 bits signé     | 64 bits       | MOVSXD        |
| 32 bits non signé | 64 bits       | MOV 32 bits   |

Refuser les autres combinaisons.

### **4.3 Encodage mémoire inutilement long**

Dans `Memory()` et `Indexed()`, un déplacement nul utilise systématiquement un octet supplémentaire.

Il faut employer le mode ModRM `00` lorsque le déplacement est nul, sauf pour RBP/R13 qui nécessitent un traitement particulier.

Cela réduit la taille du code natif généré et potentiellement la pression sur le cache d'instructions.

## **5. Ordre des corrections**

| Priorité | Fichier               | Modification                                                |
| -------- | --------------------- | ----------------------------------------------------------- |
| 1        | X64.Emitter.Control   | Corriger les déplacements relatifs                          |
| 2        | X64.Emitter.Memory    | Corriger `LoadExtendIndexed()`                              |
| 3        | Arm64.Emitter.Control | Corriger les allocations de pile et les paires de registres |
| 4        | X64.CodeBuffer        | Fiabiliser la désinscription unwind                         |
| 5        | ArrayPointer          | Optimiser `++` et `--`                                      |
| 6        | X64.Emitter.Memory    | Réduire la taille des instructions                          |
| 7        | X64.Emitter           | Comparer et mutualiser les buffers                          |

**Je ne modifierais pas les CPU eux-mêmes dans ce lot.** Les corrections et optimisations doivent rester dans Common, avec mesure du coût de compilation, de la taille du code généré et des FPS.

Cette revue est statique : je n'ai effectué aucune modification du dépôt ni exécuté les benchmarks indépendamment.

## Exécution des corrections

- [x] 1. Déplacements relatifs x64.
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Control.cs` : vérifier la portée après soustraction de la longueur finale, préserver le saut court.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Shared/NativeInfrastructureTests.cs` : vérifier les deux bornes rel32, leurs dépassements, les appels et sauts conditionnels/inconditionnels sans allocation exécutable.
  - [x] Compléter ce relevé avec le résultat des tests ciblés.
- [x] 2. Modifier `X64.Emitter.Memory.cs` : compléter LoadExtendIndexed et ses validations ; ajouter les contrôles correspondants dans NativeInfrastructureTests.cs et consigner leurs résultats ici.
- [x] 3. Modifier `Arm64.Emitter.Control.cs` : encodages de pile et validation des paires ; compléter les contrôles d’octets existants et ce relevé.
- [x] 4. Modifier `X64.CodeBuffer.cs` : conserver explicitement les ressources nécessaires après un échec de désinscription unwind ; documenter et valider ce chemin.
- [x] 5. Modifier `ArrayPointer.cs` : mesurer séparément les incréments/décréments spécialisés, conserver uniquement un résultat favorable et sûr ; consigner les résultats et supprimer le banc temporaire.
- [x] 6. Modifier `X64.Emitter.Memory.cs` : déplacements nuls compacts hors RBP/R13 ; contrôler les encodages et mesurer génération/taille/FPS ; consigner les résultats.
- [x] 7. Compléter ce relevé avec la comparaison existante des buffers ; ne remplacer le stockage x64 que si une variante mesurée satisfait Debug et Release.

Les chemins abrégés ci-dessus désignent les fichiers Common existants. Avant chaque groupe, préciser les actions supplémentaires nécessaires dans ce relevé ; aucun CPU à modifier.

### Résultat 1

Test ciblé Debug : 1/1 réussi, 15 ms (durée de test, pas performance du générateur). Bornes rel32 signées, dépassements rejetés sans émission partielle, saut court conservé et position non nulle vérifiés. La première compilation du nouveau test avait deux erreurs de rédaction (nom Zero et conversion nuint), corrigées sans modification des attentes.

### Actions du point 2
- [x] Modifier X64.Emitter.Memory.cs : valider les largeurs avant émission ; MOVSXD pour Dword signé, MOV Dword pour extension non signée, MOVSX/MOVZX pour Byte/Word ; préserver l’échelle physique 1/2/4/8.
- [x] Modifier NativeInfrastructureTests.cs : contrôler les opcodes et refus des combinaisons invalides sans émission partielle.
- [x] Compléter ce relevé avec le résultat ciblé.

Résultat 2 : test ciblé Debug 1/1 réussi, 22 ms ; toutes les combinaisons source/destination et signes vérifiées en octets. Aucun benchmark global à cette étape de correction d’encodage.

### Actions du point 3
- [x] Modifier Arm64.Emitter.Control.cs : décomposer les tailles alignées ushort en immédiat haut décalé de 12 et immédiat bas ; rejeter SP et registres hors plage pour les paires, et destinations identiques pour PopPair ; conserver les sources identiques légales pour PushPair.
- [x] Modifier NativeInfrastructureTests.cs : décoder les allocations/libérations pour toutes les tailles ushort alignées, vérifier les rejets sans émission et les paires valides.
- [x] Consigner le résultat ciblé et les références dans ce fichier.

Références : description Arm ADD (immediate), https://documentation-service.arm.com/static/69402f1f6efc1635355c6f24 ; pseudocode Arm LDP reproduit à https://www.scs.stanford.edu/~zyedidia/arm64/ldp_gen.html (contrainte t == t2). STP peut sauvegarder deux sources identiques ; aucun rejet supplémentaire inventé.

Résultat 3 : 1/1 contrôle Debug réussi, 38 ms. Les 4096 tailles alignées de 0 à 65520 octets, en allocation et libération, sont décodées et vérifiées. ARM64 non exécuté sur matériel ARM64.

### Actions du point 4
- [x] Modifier X64.CodeBuffer.cs : conserver les allocations dont la désinscription échoue dans une liste intrusive statique protégée, sans allocation supplémentaire au finalizer ; fournir un compteur et une tentative explicite de récupération, appelée aussi lors de la prochaine création ; ne libérer le bail et la mémoire qu’après succès Windows.
- [x] Modifier NativeInfrastructureTests.cs : provoquer réellement le refus Windows en retirant temporairement sa table avant Dispose, vérifier la conservation et l’échec d’une nouvelle tentative ; réinscrire la même table puis récupérer et vérifier la libération. Réparer la table dans finally, même en cas d’assertion échouée.
- [x] Consigner les résultats et la limite d’un échec permanent dans ce relevé.

Référence : https://learn.microsoft.com/en-us/windows/win32/api/winnt/nf-winnt-rtldeletefunctiontable : FALSE signale un échec ; aucun résultat n’autorise à supposer la mémoire libérable. En cas d’échec permanent, conserver la mémoire est obligatoire ; la liste explicite permet diagnostic et reprise sans perdre la table.

Résultat 4 : 17/17 contrôles ciblés Debug réussis (55 ms), incluant les contrôles unwind existants. Échec réel de RtlDeleteFunctionTable, conservation de l’allocation, nouvelle tentative infructueuse, puis réinscription/récupération réussies vérifiés. Le chemin Execute/ExecuteLinked reste inchangé. Un échec permanent reste retenu et comptable jusqu’à une récupération ; il ne provoque aucune libération anticipée.

### Actions du point 5
- [x] Créer Shared/CommonReviewArrayPointerBaselineTemporary.cs depuis ArrayPointer actuel et Shared/CommonReviewPerformanceTemporaryTests.cs : comparer incréments/décréments et lectures avant/après, sept paires alternées après chauffe, Debug/Release, sommes identiques ; écrire les journaux dans artifacts/common-review.
- [x] Modifier Common/Memory/ArrayPointer.cs : spécialiser ++ et -- en arithmétique int contrôlée, sans toucher + et -.
- [x] Compléter NativeInfrastructureTests.cs avec les limites d’incrément/décrément et consigner les mesures ; conserver seulement si absence de régression significative et bénéfice reproductible.
- [x] Supprimer les deux sources temporaires après consolidation ; conserver les mesures.

### Résultat 5 — incréments/décréments

Mesure de 2 097 152 couples opérateur+lecture par passage, dix chauffes puis sept paires alternées, tiering désactivé ; même somme 4 293 918 720. La mesure inclut lecture/indexation et ne prétend pas isoler le seul opérateur.

| Build | Avant ns/opérateur+lecture (médiane) | Après | Écart |
| --- | ---: | ---: | ---: |
| debug | 31.902885 | 27.884245 | -12.60 % |
| release | 0.678015 | 0.431967 | -36.29 % |

Gain dans chacune des sept paires des deux builds : spécialisation conservée. Contrôle fonctionnel Release réussi : débordements int extrêmes rejetés et positions négatives temporaires préservées. Les opérateurs + et - restent en calcul long. Journaux : artifacts/common-review/array-debug.csv et array-release.csv.

### Actions du point 6
- [x] Créer Shared/CommonReviewGenerationTemporary/ en copie figée des émetteurs/énumérations x64 actuels sous X64BeforeMemory et Shared/CommonReviewGenerationTemporaryTests.cs : mesurer sept paires de génération de blocs mémoire, tailles avant/après ; conserver les CSV.
- [x] Copier les assemblies Chips Debug/Release de référence du point 6 dans artifacts/common-review/before-memory pour la mesure FPS, sans modifier les CPU.
- [x] Modifier X64.Emitter.Memory.cs : mode ModRM 00 si déplacement nul et base autre que RBP/R13, dans Memory et Indexed ; conserver SIB de RSP/R12 et les déplacements non nuls.
- [x] Modifier NativeInfrastructureTests.cs : encodages zéro/non-zéro des seize bases, SIB et exécution d’un accès mémoire ; consigner génération et tailles Debug/Release.
- [x] Créer un banc machine temporaire utilisant la reprise Sonic Mega Drive existante ; mesurer avant/après en Debug/Release interpréteur/natif x64, protocole alterné et signatures PCM/images/état/cycles ; consigner les limites.
- [x] Supprimer les sources et binaires temporaires après restauration des assemblies finales ; conserver les données dans ce relevé et les journaux.

Point 6, premier candidat non retenu en l’état : bloc 1728 → 1536 octets (−11,11 %), mais génération Debug environ 38,9 → 67,4 µs. Le calcul du mode ajoute notamment un appel Encoded dans Indexed en Debug. Ne pas conserver une réduction de taille en masquant le coût de compilation.
- [x] Modifier uniquement Memory/Indexed : chemin explicite de retour pour zéro, garder le chemin non nul antérieur et éviter l’appel Encoded supplémentaire pour une base déjà validée par Prefix ; remesurer le même banc et conserver ses deux séries.

Point 6, variante à retour immédiat :

| Build | Avant ns/bloc (médiane) | Après | Écart | Octets avant/après |
| --- | ---: | ---: | ---: | --- |
| debug | 47777.200 | 42823.425 | -10.37 % | 1728 / 1536 |
| release | 5891.375 | 5678.700 | -3.61 % | 1728 / 1536 |

Sept paires alternées × 4000 générations, 1000 chauffes, tiering désactivé. Six accès par groupe × 64 groupes ; gain dans les sept paires Debug et six des sept paires Release ; ne pas présenter la dispersion Release comme une certitude de gain dans chaque passage. Contrôles fonctionnels : Debug 24 contrôles Common + mesure, Release 40 contrôles Common/unwind + mesure ; puis deux contrôles mémoire et mesure de la variante finale Release réussis. Octets ARM64 contrôlés, pas d’exécution ARM64.

Précision FPS : cette comparaison isole le point 6 (référence contenant déjà les corrections 1–5). Sonic Green Hill PAL, sauvegarde ym3438-reference.state conservée, aucun affichage hôte ; YM3438 Cycle CMOS, 44100 Hz ; 1,5 s de chauffe JIT, 50 images de chauffe puis 200 mesurées en dix fenêtres de vingt. A/B/B/A dans chaque build, chaque lancement mesure interpréteur puis natif x64. Même assembly Sega existant ; seule Chips est échangée et restaurée dans finally. Pas de nouvelle préparation de scène.
- [x] Créer artifacts/common-review/run-memory-fps.ps1 : lancer les quatre passages de chaque build, vérifier les codes de sortie et restaurer l’assembly finale dans finally ; compiler uniquement le projet de tests existant, références non reconstruites.

### Résultat FPS du point 6

| Build | CPU | A1 FPS | B1 FPS | B2 FPS | A2 FPS | Médiane A | Médiane B | Écart |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Debug | Interpréteur | 32.490 | 32.166 | 32.061 | 32.456 | 32.473 | 32.113 | -1.11 % |
| Debug | Natif x64 | 36.862 | 35.326 | 38.710 | 37.121 | 36.992 | 37.018 | +0.07 % |
| Release | Interpréteur | 299.687 | 281.621 | 295.020 | 245.437 | 272.562 | 288.321 | +5.78 % |
| Release | Natif x64 | 294.640 | 282.985 | 299.816 | 298.032 | 296.336 | 291.400 | -1.67 % |

Les seize passages ont les mêmes PCM, image brute, état final, 214 092 000 cycles et 177 460 trames audio, à 49,701459 Hz émulés. Les min/max de chaque fenêtre sont conservés dans le journal. Le FPS interpréteur Debug baisse de 1,11 % ; l’encodage x64 n’est pas utilisé dans ce mode. Les signes des paires natives sont opposés dans chaque build. Aucun gain FPS ni régression FPS causale significative n’est établi par ces passages courts ; la réduction de taille et le coût de compilation local restent les bénéfices démontrés. Ne pas comparer ces médianes de deux passages aux anciennes médianes de cinq passages comme une nouvelle régression historique.

Assemblies finales de tests machine restaurées et hachages vérifiés après les huit lancements, sans recompilation intermédiaire.
- before-memory/Debug Chips SHA-256 : `3A51EC218B83D106F09E53B07FA4331C58188100205EC52FBB104CFD681F74DB`.
- after-memory/Debug Chips SHA-256 : `FE2EC752C3322ECB07E6D1A2C22D4733A03DA07503BBDE795B266BED2979351E`.
- before-memory/Release Chips SHA-256 : `AA67CA5EFA5C14DB0776BA5F297C03629D61526E2449D6DFE407A75ABD074E91`.
- after-memory/Release Chips SHA-256 : `68BDD17DCB86074C7B2FC934F366C060D19A0799149D416EDD738B77FB5F362A`.

- [x] Créer docs/chips/Common/Common-revue-082ee5c-mesures.jsonl : conserver tous les passages FPS et toutes les paires locales, avant suppression des seuls sources/scripts/binaires temporaires.

### Résultat 7 — comparaison et mutualisation conditionnelle

La comparaison demandée existait déjà dans Common-validation.md, section « Mesures indépendantes de génération ». Elle portait sur 64 groupes, 1889 octets identiques, 1000 chauffes et cinq paires alternées × 4000 générations, tiering désactivé :

| Candidat | Debug avant/après ns/bloc | Release avant/après ns/bloc | Décision |
| --- | ---: | ---: | --- |
| Native.CodeBuffer au lieu de List | 28073,850 / 74607,875 (+165,76 %) | 5696,500 / 8307,000 (+45,83 %) | Retiré |
| Écritures entières directes sur List | 28186,375 / 30147,525 (+6,96 %) | 6008,525 / 5420,325 (−9,79 %) | Retiré, régression Debug |

Ce sont les résultats antérieurs, pas de nouvelles mesures de cette revue. Aucun nouveau candidat de stockage n’a été proposé dans la revue : refaire exactement l’expérience négative n’est pas justifié. La condition « au moins équivalentes » n’est pas satisfaite ; List et Integer sont conservés dans x64. La mutualisation du stockage reste donc partielle, explicitement documentée ; aucun gain théorique inventé. Append par Span reste conservé.

### Clôture

Les sept points ont été traités dans l’ordre indiqué. Corrections uniquement dans Common, tests permanents dans NativeInfrastructureTests.cs et résultats dans ce relevé. Aucun CPU, backend de machine ou algorithme audio/vidéo modifié. X64.CodeBuffer reste volontairement limité à Windows x64 : ses consommateurs produisent cette ABI ; le support mémoire Linux ne suffit pas à porter leurs dynarecs. ARM64 est validé en encodage, sans prétendre une exécution ARM64.

Les deux variantes du point 6 sont distinguées : le premier candidat lent est remplacé, la variante finale conserve l’organisation et réduit le code généré. Les faibles écarts FPS ne sont pas déclarés comme un bénéfice démontré.

- [x] Supprimer artifacts/common-review-build.txt, fichier vide de la commande interrompue ; conserver les CSV/JSONL de mesures.
- [x] Compléter ce relevé avec le dernier contrôle Debug ciblé de la variante mémoire finale, sans rebuild, puis vérifier le diff et l’absence de sources temporaires.

Dernier contrôle Debug de la variante mémoire finale : 2/2 réussis, 29 ms, sans compilation. Diff sans erreur d’espacement ; aucun fichier temporaire CommonReview dans les sources de tests. Les résultats FPS comptent les cycles maîtres de trame exposés par FrameCycles, pas un profil individuel des cycles CPU. La revue fournie en tête de ce fichier est conservée intégralement.

Aucun commit créé pour cette revue.
