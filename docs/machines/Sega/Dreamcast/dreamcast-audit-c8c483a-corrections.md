# **Audit de Retro Media Lab — Dreamcast / Chips**

**Branche :** `osd-support`

**Dernier commit accessible :** [`c8c483a`](https://github.com/overthetop78/Retro-Media-Lab/commit/c8c483a24a0088f37cb58274ad40258d79b94f45?utm_source=chatgpt.com), du 2 décembre à 22 h 23.

J'ai identifié 18 commits depuis notre précédente référence `67d8e08`.

## **1. Étendue des modifications**

| Fichier ou composant         | Ajouts | Suppressions |
| ---------------------------- | ------ | ------------ |
| Interpréteur ARM7            | 2 643  | 15 218       |
| Interpréteur FPU SH-4        | 410    | 129          |
| Dynarec SH-4 x64             | 166    | 19           |
| Dynarec SH-4 x86, opcodes    | 186    | 16           |
| Compilateur Xbyak commun     | 209    | 0            |
| Fast MMU                     | 67     | 15           |
| DMA SH-4                     | 69     | 48           |
| Tests Dreamcast, cœur actuel | 1 683  | 77           |
| Anciens tests Dreamcast      | 1 567  | 1 486        |

L'interpréteur ARM7 a subi une transformation considérable. La réduction du nombre de lignes n'est pas forcément mauvaise, puisque la mutualisation était prévue, mais elle impose de vérifier que chaque variante d'instruction conserve ses effets.

Autre constat : l'ancien document d'audit de 904 lignes a été supprimé. Je recommande de le conserver comme référence historique, même si le nouveau plan le remplace.

## **2. FPU SH-4 : une optimisation native devenue beaucoup trop lourde**

**Priorité : P1 — performances, avec risque de divergence fonctionnelle.**

Fichiers concernés :

- [`Sh4.Interpreter.Fpu.cs`](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Fpu.cs?utm_source=chatgpt.com#L43-L271)
- [`Sh4.OpcodeTable.cs`](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.OpcodeTable.cs?utm_source=chatgpt.com#L1005-L1034)
- [`Sh4.X64Recompiler.cs`](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs?utm_source=chatgpt.com#L481-L613)
- [`Sh4.XbyakBaseCompiler.cs`](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.XbyakBaseCompiler.cs?utm_source=chatgpt.com#L798-L856)

### **2.1 — L'interpréteur réimplémente les calculs flottants en entier**

Il a remplacé les opérations flottantes simples par une implémentation logicielle utilisant :

- Manipulation manuelle des exposants et significandes.
- Normalisation et arrondis logiciels.
- Multiplication `UInt128`.
- Division `UInt128.DivRem`.
- Vérification logicielle des exceptions.

C'est particulièrement coûteux pour une instruction aussi courante que FMUL.

**Correction :** conserver cette implémentation comme référence de précision et comme chemin exceptionnel. Introduire un chemin rapide utilisant les instructions flottantes matérielles lorsque leurs résultats et indicateurs correspondent aux règles SH-4. Distinguer les calculs simple précision, qui ne nécessitent pas systématiquement 128 bits, des calculs double précision.

### **2.2 — Le dynarec possède encore des opérations natives, mais leur intégration est mauvaise**

J'ai vérifié : contrairement à ce que le journal laissait craindre, il n'a pas complètement supprimé les instructions SSE.

En revanche, il a fait passer FADD, FSUB, FMUL, FDIV, FCMP, FLOAT, FTRC et FSQRT par la catégorie `shop_ifb`, puis ajouté une spécialisation native à l'intérieur de ce chemin de repli.

Cela dégrade la capacité de l'allocateur SSA à suivre précisément les opérandes et les destinations.

Le générateur natif recharge notamment les registres flottants depuis le contexte mémoire et y écrit directement le résultat.

**Ce qu'il faut mettre à la place :**

- Restaurer des opérations SHIL spécifiques à chaque calcul flottant.
- Déclarer explicitement leurs sources, destinations et effets FPSCR.
- Exploiter les registres XMM déjà alloués.
- Réserver `shop_ifb` aux véritables cas exceptionnels.
- Définir les chemins spécialisés PR=0 et PR=1 au moment de la compilation lorsque le mode FPSCR est garanti stable.

### **2.3 — Trop de manipulations de MXCSR**

Pour une seule opération arithmétique SSE, le nouveau générateur effectue notamment :

```
STMXCSR
MOV
AND
MOV
LDMXCSR
Instruction SSE
STMXCSR
MOV
LDMXCSR
```

Puis il traduit les indicateurs hôtes vers FPSCR.

Ce n'est pas une simple instruction flottante recompilée : c'est toute une séquence de gestion de l'environnement flottant autour de chaque instruction.

**Correction :** concevoir une gestion native des indicateurs par opération qui évite les restaurations redondantes de MXCSR lorsque c'est possible, tout en préservant Cause, Flag, Enable et les frontières d'exception. Spécialiser les blocs lorsque le mode flottant est stable.

Je considère cette modification comme une candidate majeure à une régression de performances. Son coût exact reste à mesurer.

### **2.4 — L'allocateur de registres est effectivement pénalisé**

Je viens de vérifier [`Sh4.SsaRegisterAllocator.cs`, lignes 45–51](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.SsaRegisterAllocator.cs?utm_source=chatgpt.com#L45-L51).

```
if (opcode.Operation is shop_ifb or shop_guard_sr)
{
    FlushAllRegisters(hard: true);
}
```

Et dans `Sh4.SsaOptimizer.cs` :

```
if (operation == shop_ifb)
{
    _constantValues.Clear();
}
```

**Voilà un véritable problème architectural.**

En faisant transiter les opérations FPU par `shop_ifb`, il provoque une invalidation générale des allocations de registres et des informations de propagation des constantes, même lorsque l'opération finit par être exécutée directement en SSE.

Il détruit ainsi une partie du bénéfice du dynarec.

Il faut absolument restaurer les opérations SHIL typées, avec une gestion précise des effets FPSCR. Les registres doivent être matérialisés sur la branche exceptionnelle uniquement, avec un mécanisme correct de reconstruction de l'état invité. Supprimer simplement `FlushAllRegisters` serait dangereux.

### **2.5 — La correction FPSCR demeure incomplète**

`FMAC`, `FIPR`, `FTRV` et `FSRRA` conservent leurs anciens traitements sans bénéficier systématiquement du nouveau mécanisme de publication des exceptions.

Il faut terminer cette couverture conformément aux descriptions propres à chaque instruction du manuel Renesas, sans appliquer aveuglément une règle identique à toutes les opérations.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.renesas.com\&sz=32)

renesas.com+1



## **3. MMU SH-4 : les deux derniers commits ne suffisent pas**

Fichier principal : [`Sh4.FastMmu.cs`](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.FastMmu.cs?utm_source=chatgpt.com).

### **3.1 — Mauvaise identité des entrées du cache**

Lignes 31–55 et 138–156.

Il supprime les entrées mises en cache en comparant VPN, taille, ASID et SH.

```
RemoveCachedIdentity(_publishedUnifiedEntries[index]);
RemoveCachedIdentity(entry);
```

Or deux cases UTLB matérielles distinctes peuvent posséder une identité de traduction identique.

En supprimant les entrées d'après leur contenu plutôt que leur case matérielle, il risque de supprimer une autre traduction et de masquer une exception de correspondances multiples.

**Remplacement :** associer chaque nœud du cache à son index UTLB physique. Retirer exclusivement le nœud appartenant à la case modifiée. Conserver les autres correspondances pour détecter les multi-hit.

### **3.2 — Architecture du cache disproportionnée**

Il conserve :

```
LinkedTlbEntry[65536]
int[4096]
Sh4TlbEntry[64]
```

Le SH-4 possède 64 entrées UTLB matérielles. La nouvelle logique cherche justement à supprimer les anciennes traductions.

**Correction proposée :** une structure de cache indexée directement par les 64 cases UTLB, avec une gestion distincte des éventuelles traductions synthétiques Windows CE. Cela évite de gérer 65 536 nœuds historiques pour des entrées matérielles dont le nombre est borné.

Ne pas supprimer le raccourci de traduction récente ni la table rapide du dynarec : ils restent utiles.

### **3.3 — Pages de 1 Kio toujours ignorées**

Ligne 89 :

```
if (entry.PageSize == 0 || ...)
    return;
```

Lignes 129–136 : seules les tailles 1, 2 et 3 sont recherchées.

Le correctif prévu au point 4.3 n'est donc pas encore intégré.

Il faut ajouter la taille 0 et empêcher qu'une traduction de 1 Kio soit publiée comme une traduction valide sur 4 Kio dans la table native.

### **3.4 — Les protections mémoire ne sont toujours pas correctement appliquées**

Dans [`Sh4.MmuCore.cs`, ligne 220](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.MmuCore.cs?utm_source=chatgpt.com#L218-L259) :

```
if (FastMmu)
    return TranslateDataFast(address, out physicalAddress);
```

Le paramètre `access` est perdu.

La traduction rapide ne sait donc pas si elle traite une lecture ou une écriture. Elle ne peut pas appliquer correctement les droits PR et le bit Dirty.

**Remplacement :**

```
if (FastMmu)
    return TranslateDataFast(
        address, access, out physicalAddress);
```

Puis mutualiser les contrôles de protection avec le chemin MMU normal.

Ces deux derniers problèmes étaient déjà prévus par Astra au point 4.3. Ce sont des défauts encore présents, pas nécessairement de nouvelles erreurs introduites par les derniers commits.

### **3.5 — Invalidation MMU après restauration d'une sauvegarde**

Dans [`Sh4.MmuCore.cs`, lignes 458–476](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.MmuCore.cs?utm_source=chatgpt.com#L458-L476), la désérialisation restaure les entrées UTLB, puis appelle `FlushTableFast()`.

Cette méthode vide le cache dérivé, mais ne reconstruit pas elle-même ses entrées à partir de l'UTLB restaurée.

**Correction :** reconstruire explicitement les caches dérivés à partir des entrées matérielles valides, sans déclencher les effets secondaires d'un LDTLB normal.

Vérifier également le chemin global de restauration pour ne pas effectuer cette reconstruction deux fois.

### **3.6 — Invalidation ASID insuffisante**

Dans `Sh4.Mmu.Contracts.cs`, le chemin d'invalidation partielle ne purge que les 32 premiers Mio de traductions natives.

Une traduction privée située au-delà peut donc rester associée à un ancien ASID.

**Correction :** utiliser une génération de traduction par espace d'adressage ou invalider toutes les pages natives effectivement publiées lors d'un changement d'ASID. Les traductions partagées peuvent être conservées si leurs droits restent valides.

### **3.7 — Lecture Windows CE dangereuse**

[`Sh4.WindowsCe.cs`, lignes 44–45](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.WindowsCe.cs?utm_source=chatgpt.com#L44-L45) :

```
private unsafe uint ReadWindowsCeRam32(uint address) =>
    *(uint*)(_memory.RamBuffer + (address & _memory.RamMask));
```

Seule l'adresse du premier octet est bornée. Une lecture de quatre octets peut dépasser la fin de RAM.

**Correction :** lecture directe lorsque les quatre octets sont contigus, lecture circulaire aux frontières, et vérification de la disponibilité de la RAM. Ne pas remplacer systématiquement toutes les lectures par quatre accès indépendants.

## **4. ARM7 : la mutualisation a conservé au moins une erreur**

Dans [`Arm7Di.Interpreter.cs`, lignes 130–136](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/CPU/ARM/ARMv3/ARM7/Arm7Di.Interpreter.cs?utm_source=chatgpt.com#L130-L136) :

```
if (shift == 0)
{
    carry = type == 3 ? (int)operand < 0 : carryIn;
    return operand;
}
```

Pour un ROR dont le décalage fourni par un registre vaut zéro, la retenue doit rester inchangée.

**Remplacement exact :**

```
if (shift == 0)
{
    carry = carryIn;
    return operand;
}
```

Un décalage non nul multiple de 32 conserve bien son traitement distinct.

J'ai comparé avec l'ancien commit : cette erreur existait déjà. La mutualisation l'a conservée au lieu de la corriger.

En revanche, les premières variantes STM/LDM comparées conservent bien l'ordre des accès, le traitement de R15 et les compteurs de cycles. Je ne recommande donc pas d'annuler la mutualisation ARM7.

## **5. SH-4 : exceptions et delay slots**

### **5.1 — Le traitement des slots illégaux n'est pas entièrement mutualisé**

Dans [`Sh4.Interpreter.Execution.cs`, lignes 144–185](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Execution.cs?utm_source=chatgpt.com#L144-L185), deux chemins distincts existent :

| Méthode                               | Contrôle des instructions interdites |
| ------------------------------------- | ------------------------------------ |
| `ExecuteDelaySlot`                    | Oui                                  |
| `ExecuteReturnFromExceptionDelaySlot` | Non, pas le même contrôle            |

Le second transforme également une exception invitée en `InvalidOperationException` hôte.

Même si les exceptions dans un slot RTE relèvent de comportements matériels non définis, ce n'est pas une raison pour faire planter l'émulateur.

**Correction :** mutualiser la validation des slots, conserver les particularités de RTE concernant la restauration de SR, puis définir explicitement le comportement de l'émulateur pour les cas matériels indéfinis.

### **5.2 — Le problème des transitions natives imbriquées n'est pas entièrement éliminé**

Dans [`Sh4.X64Recompiler.Exceptions.cs`, lignes 34–40](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Exceptions.cs?utm_source=chatgpt.com#L34-L40), `WriteStoreQueueWithMmu` appelle encore un pointeur de fonction `unmanaged` depuis un callback managé.

C'est précisément une architecture qu'il faut examiner au regard des plantages CLR déjà rencontrés.

**Remplacement :** appeler directement l'implémentation managée de l'écriture SQ depuis ce wrapper. Intercepter l'exception invitée à cette unique frontière et renvoyer un statut au bloc compilé, qui rejoint ensuite proprement son épilogue.

Il faut appliquer cette discipline à tous les callbacks SH-4, ARM7 et DSP susceptibles de déclencher une exception, pas uniquement au MAC qui avait fait planter .NET.

## **6. DMA et scheduler**

### **6.1 — Nouvelle temporisation DMA CH2 à contrôler**

Dans [`Sh4.DmaRegisters.cs`, lignes 14–73](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.DmaRegisters.cs?utm_source=chatgpt.com#L14-L73), il a introduit une progression du DMA par rafales de 32 octets.

La cadence est calculée à partir de 640 Mo/s.

Ce changement dépasse une simple optimisation de copie mémoire : il modifie la temporalité de l'émulation.

**À corriger ou vérifier :** la source matérielle du débit choisi, la progression des registres, l'interruption de fin, l'annulation et les effets d'une autre opération DMA concurrente. Ne pas adopter une temporalité arbitraire au seul motif qu'un test synthétique passe.

### **6.2 — Le scheduler présente toujours son problème de réentrance**

Dans [`Sh4.Scheduler.cs`, lignes 62–76 et 122–152](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Scheduler.cs?utm_source=chatgpt.com#L122-L152) :

- `Tick` mémorise le nombre d'entrées.
- Un callback peut supprimer ou réinscrire une entrée.
- `Unregister` peut réduire la liste.
- `HandleCallback` peut réarmer une inscription qui a entre-temps été remplacée.

**Correction :** appliquer le point 5.1 du plan d'Astra : indices stables pendant le tick, génération par inscription et suppression différée.

Le défaut existait précédemment, mais les nouveaux événements DMA rendent sa correction d'autant plus importante.

### **6.3 — Le DMA CH2 peut sortir de la zone RAM autorisée**

`StartChannel2()` vérifie la zone mémoire source au démarrage, mais `TransferChannel2()` ne refait pas cette vérification lorsque l'adresse source progresse.

Il récupère ensuite un pointeur avec :

```
var data = (Sh4StoreQueueBuffer*)
    _memory.GetMemoryPointer(source, count);
```

Sans contrôler que ce pointeur est valide avant de le transmettre au PowerVR2.

**Correction :** borner chaque segment par la limite du mapping physique, contrôler le pointeur et reproduire l'erreur DMA appropriée lorsque le transfert quitte une région autorisée.

### **6.4 — DMA manuel trop permissif**

Dans `WriteChannelControl`, les modes de transfert réservés tombent dans des branches `default` correspondant à des transferts ordinaires.

Il faut distinguer les encodages matériels valides des encodages réservés et appliquer une politique explicite, plutôt que de transformer silencieusement une configuration inconnue en transfert 32 bits.

## **7. GD-ROM et CDDA**

### **7.1 — Risque de lecture audio résiduelle après arrêt ou changement de disque**

[`AicaSoundGenerator.Mixer.cs`](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Mixer.cs?utm_source=chatgpt.com) :

```
if (_cddaIndex < CddaSize && !GdRomAudio.CddaPaused)
```

Le mixeur vérifie que la lecture n'est pas en pause, mais pas qu'elle est encore active.

Un secteur précédemment chargé peut donc continuer à être consommé après un changement d'état, notamment `NoInfo` ou `Terminated`.

**Correction :** gérer explicitement les transitions CDDA :

| État       | Traitement                           |
| ---------- | ------------------------------------ |
| Playing    | Lecture et progression               |
| Paused     | Silence, conservation de la position |
| Terminated | Silence                              |
| NoInfo     | Silence et invalidation du secteur   |

Invalider également le secteur lors d'un changement de disque ou d'une nouvelle commande de lecture qui change la position.

### **7.2 — Tampon PIO sans contrôle systématique de capacité**

[`GdRomInterface.Registers.cs`, lignes 275–290](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomInterface.Registers.cs?utm_source=chatgpt.com#L275-L290).

`ResetSize()` accepte une taille sans vérifier qu'elle correspond à la capacité réelle du tableau. `Read()` et `Write()` ne vérifient pas non plus la limite logique du transfert.

**Correction :** contrôler la taille au moment de la préparation du transfert, puis contrôler les limites des phases PIO aux points d'entrée des commandes GD-ROM. Ne jamais laisser une commande invitée provoquer une exception d'indexation .NET.

### **7.3 — Compatibilité des anciens savestates PIO**

L'ancien format sérialisait un nombre de mots, mais écrivait une quantité d'octets incohérente avec cette unité.

Le nouveau format corrige l'unité, mais les anciennes sauvegardes peuvent contenir des données PIO incomplètes.

Il faut conserver la compatibilité des formats, documenter les données irrécupérables et ne pas présenter un ancien tampon partiellement restauré comme une restauration exacte.

## **8. PowerVR2 : optimisations toujours absentes**

Dans [`PvrTextureCache.cs`](https://github.com/overthetop78/Retro-Media-Lab/blob/c8c483a24a0088f37cb58274ad40258d79b94f45/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs?utm_source=chatgpt.com#L804-L820), le writer RTT effectue désormais :

- Un masquage d'adresse par pixel.
- Un contrôle de frontière par pixel.
- Un appel d'interface par pixel.

La correction du rebouclage est nécessaire, mais son implémentation reste coûteuse.

**Remplacement :** préparer les segments contigus avant la boucle de conversion, spécialiser les quatre packers 16 bits et le packer 32 bits, puis utiliser une destination native incrémentée directement. Traiter séparément l'unique pixel susceptible de chevaucher la frontière.

C'est précisément l'architecture prévue dans le plan original.

## **9. Priorités de correction**

| Priorité | Travail                                                          |
| -------- | ---------------------------------------------------------------- |
| P0       | Supprimer les transitions natives/managées dangereuses restantes |
| P0       | Corriger l'identité des entrées MMU et les multi-hit             |
| P0       | Terminer les protections MMU, ASID et pages 1 Kio                |
| P0       | Sécuriser les pointeurs DMA                                      |
| P0       | Corriger la réentrance du scheduler                              |
| P1       | Restaurer les opérations SHIL flottantes typées                  |
| P1       | Restaurer l'efficacité de l'allocation des registres FPU         |
| P1       | Optimiser la gestion MXCSR/FPSCR                                 |
| P1       | Accélérer les opérations FPU interprétées                        |
| P1       | Corriger le ROR ARM7                                             |
| P1       | Vérifier les transitions CDDA                                    |
| P1       | Spécialiser les boucles RTT                                      |

## **Conclusion**

**Le plus gros problème de performances que j'ai identifié est la nouvelle architecture FPU du dynarec SH-4.**

Il a conservé l'émission SSE, certes, mais l'a placée derrière un mécanisme qui vide les allocations de registres et invalide les constantes. C'est particulièrement mal adapté à un recompilateur dynamique performant.

Je conserverais les corrections fonctionnelles, mais je reprendrais entièrement leur intégration dans SHIL et dans les émetteurs x86/x64.

Cet audit est partiel : j'ai inspecté les derniers commits et plusieurs fichiers critiques, mais pas encore chaque fichier de Chips, chaque variante ARM7 ni l'intégralité des backends graphiques. Je n'ai pas exécuté les binaires ni modifié ton dépôt. Je ne peux donc pas encore garantir l'exhaustivité des défauts recensés.
## Exécution dans l'ordre du texte de l'audit

Le corps de l'audit ci-dessus est conservé. Ne traiter que la première rubrique non terminée ci-dessous. Les réalisations déjà effectuées hors ordre sont consignées en historique et ne dispensent pas de vérifier les critères lorsque leur rubrique est atteinte. Ne pas reprendre le plan d'optimisation avant la clôture de cet audit.

- [x] 1 — Conserver la référence historique.
  - [x] Restaurer docs/emulation/dreamcast-audit-e5f7604.md depuis 590fa9cf4^ : 904 lignes, copie binaire vérifiée.
- [x] 2.1 — FPU interprétée.
  - [x] Modifier Sh4.Interpreter.Fpu.cs : chemins matériels FADD/FSUB/FMUL/FDIV simple et double précision pour les cas équivalents, publication des causes avant la destination ; calcul exact conservé pour les autres cas.
  - [x] Modifier Sh4.Interpreter.Fpu.cs : produit et division exacts simple précision sur 64 bits, calcul double précision sur UInt128 lorsque nécessaire.
  - [x] Compléter Dreamcast.Memory.Tests.cs avec les comparaisons des chemins matériels aux calculs exacts, résultats et FPSCR, pour les quatre opérations et les deux précisions ; les deux tests passent.
  - [x] Consigner ici le résultat des tests Floating de DreamcastBootTests sur la machine complète, incluant exceptions activées, arrondis, DN, zéros, bornes et slots.
- [x] 2.2 — SHIL flottant typé.
  - [x] Modifier Sh4.OpcodeTable.cs et les contrats/décodages SHIL : restaurer des opérations arithmétiques spécifiques, sources, destinations et effets FPSCR, et spécialiser PR stable.
  - [x] Modifier Sh4.X64Recompiler.cs, Sh4.XbyakBaseCompiler.cs et Sh4.X86Compiler.Opcodes.cs : utiliser les registres XMM alloués ; matérialiser l'état invité seulement sur les branches exceptionnelles et conserver les cas réellement protégés.
- [x] 2.3 — Gestion MXCSR.
  - [x] Modifier les émetteurs FPU x64/x86 : supprimer les restaurations redondantes lorsque le mode est stable, sans perdre Cause/Flag/Enable ni les frontières d'exception ; compléter les tests FPU existants et consigner leur résultat ici.
- [x] 2.4 — Allocation SSA FPU.
  - [x] Modifier Sh4.SsaRegisterAllocator.cs et Sh4.SsaOptimizer.cs : décrire précisément les effets des opérations typées, préserver allocations/constantes non affectées et reconstruire correctement l'état sur une exception ; exécuter les tests d'alias et d'exceptions existants.
- [x] 2.5 — Couverture FPSCR restante.
  - [x] Modifier les traitements FMAC/FIPR/FTRV/FSRRA et leurs tests selon les règles propres à chaque instruction du manuel Renesas ; consigner les résultats et les comparatifs appariés des trois builds sur la référence existante, sans campagne générale.
- [x] 3.1 — Identité des traductions MMU.
  - [x] Vérifier Sh4.FastMmu.cs et Dreamcast.Memory.Tests.cs : cache matériel par case UTLB, deux identités égales indépendantes et multi-hit.
- [x] 3.2 — Structure du cache MMU.
  - [x] Vérifier Sh4.FastMmu.cs : 64 cases matérielles, cache synthétique WinCE distinct, récente et table native conservées ; consigner les allocations observées par les tests.
- [x] 3.3 — Pages 1 Kio.
  - [x] Vérifier Sh4.FastMmu.cs, Sh4.Mmu.Contracts.cs et les tests existants : taille 0 et absence de publication native sur 4 Kio.
- [x] 3.4 — Protections MMU.
  - [x] Vérifier Sh4.MmuCore.cs et Sh4.FastMmu.cs : transmission de Sh4MmuAccess, PR/D, invalidation des entrées matérielles et exceptions invitées exactes ; consigner les tests.
- [x] 3.5 — Restauration MMU.
  - [x] Vérifier RebuildFastCache dans Sh4.FastMmu.cs et son appel depuis Sh4.MmuCore.cs : reconstruction à partir de l'UTLB valide, aucune synchronisation LDTLB ni doublon global ; exécuter les tests de restauration existants.
- [x] 3.6 — ASID.
  - [x] Vérifier Sh4.Mmu.Contracts.cs et les tests existants : invalidation de toute traduction native privée au changement d'ASID, y compris au-delà de 32 Mio.
- [x] 3.7 — Lectures WinCE.
  - [x] Vérifier Sh4.WindowsCe.cs et les tests existants : RAM disponible, lecture contiguë directe et rebouclage des quatre octets à la limite.
- [x] 4 — ROR ARM7.
  - [x] Modifier Arm7Di.Interpreter.cs : ROR par registre de quantité nulle conserve carryIn ; vérifier séparément les multiples non nuls de 32 dans les tests existants.
- [x] 5.1 — Slots RTE.
  - [x] Modifier Sh4.Interpreter.Execution.cs : validation des slots mutualisée, ordre de restauration SR de RTE préservé et exception invitée au lieu d'InvalidOperationException hôte ; compléter les tests de slots existants.
- [x] 5.2 — Frontières natives.
  - [x] Revalider Sh4.OpcodeTable.cs, Sh4.X64Recompiler.Exceptions.cs, Sh4.X64Recompiler.cs et Sh4.X86Compiler.Opcodes.cs : SQ appelé directement côté managé, statut d'erreur et épilogue invité ; consigner les tests PREF/SQ existants.
  - [x] Revalider Arm7Di.Recompiler.cs et Arm7Di.X64Recompiler.cs : exception de compilation stockée, retour par l'épilogue et relance managée sans altérer CYCL_CNT ; consigner les callbacks ARM7/DSP inspectés et les tests de reprise.
- [x] 6.1 — Temporalité CH2.
  - [x] Vérifier Sh4.DmaRegisters.cs contre les références matérielles : débit de 640 Mo/s, progression, fin, annulation et concurrence DMA ; corriger uniquement les écarts établis, sans introduire une autre cadence arbitraire.
    - [x] Modifier le commentaire de BurstWriteCycles dans Sh4.DmaRegisters.cs pour identifier le plafond matériel documenté et les attentes FIFO/arbitrage non modélisées ; compléter HollyChannel2DmaTransfersTextureBurstsAndCanResumeAfterAbort dans Dreamcast.Boot.Tests.cs par un DMA manuel indépendant pendant CH2, puis consigner les transitions vérifiées et les limites matérielles de cette vérification.
- [x] 6.2 — Réentrance du scheduler.
  - [x] Modifier Sh4.Scheduler.cs et ses contrats conformément au point 5.1 du plan : indices stables pendant Tick, générations et suppression différée ; compléter les tests existants de réentrance.
- [x] 6.3 — Pointeurs CH2.
  - [x] Vérifier et terminer Sh4.DmaRegisters.cs : segments bornés au mapping RAM, pointeur non nul, arrêt et erreur appropriée hors région ; exécuter les deux cas Channel2DmaStopsAtTheEndOfThePhysicalRamWindow dans Dreamcast.Boot.Tests.Current.Core.cs.
- [x] 6.4 — Encodages DMA réservés.
  - [x] Vérifier et terminer WriteChannelControl dans Sh4.DmaRegisters.cs : distinguer TS=5/6/7 et SM/DM=3 ; exécuter ReservedManualDmaEncodingsDoNotTransfer et les transferts valides existants.
- [x] 7.1 — Transitions CDDA.
  - [x] Modifier GdRomInterface.cs et AicaSoundGenerator.Mixer.cs : Playing progresse, Paused conserve la position en silence, Terminated reste silencieux et NoInfo invalide le secteur ; invalider également lors d'un repositionnement ou changement de disque et compléter les tests CDDA existants.
- [x] 7.2 — Capacité PIO.
  - [x] Modifier GdRomInterface.Registers.cs et GdRomInterface.cs : taille préparée et limites logiques contrôlées aux entrées GD-ROM, sans exception d'indexation causée par une commande invitée ; compléter les tests PIO existants.
- [x] 7.3 — Anciens états PIO.
  - [x] Vérifier et compléter GdRomInterface.cs : compatibilité des formats conservée ; documenter ici les octets anciens irrécupérables sans annoncer une restauration exacte.
- [x] 8 — RTT.
  - [x] Modifier PvrTextureCache.cs : segments contigus préparés avant conversion, quatre packers 16 bits et packer 32 bits spécialisés, pointeur incrémenté ; pixel chevauchant traité séparément et tests RTT/frontières existants vérifiés.
- [x] Clôture de l'audit.
  - [x] Modifier ce suivi avec les preuves de validation de chaque rubrique et les mesures nécessaires ; reprendre ensuite seulement dreamcast-plan-optimisation.md dans son ordre. Exception explicite de l'utilisateur : ne pas ajouter un support SegaEmu 32 bits pour un test non essentiel ; si écarté, cocher selon cette consigne et inscrire dans le suivi qu'il n'a pas été exécuté et les raisons, sans présenter cela comme une validation réussie.

## Historique des interventions antérieures à la reprise dans l'ordre

Ce relevé historique conserve les résultats et décisions ; il ne remplace pas l'ordre ci-dessus.


Le texte ci-dessus est l'audit reçu. Le plan original reste inchangé. Les corrections déjà présentes dans le worktree sont vérifiées avant toute réapplication.

- P0 — Frontières natives (audit 5.2).
  - Modifier Sh4.OpcodeTable.cs : ajouter un appel managé protégé à context.WriteStoreQueue qui renvoie un statut, ajuste le slot et publie l'exception invitée.
  - Modifier Sh4.X64Recompiler.Exceptions.cs et Sh4.X86Compiler.Opcodes.cs : appeler ce helper sans transition native imbriquée ; modifier leurs appels émis dans Sh4.X64Recompiler.cs et Sh4.X86Compiler.Opcodes.cs pour rejoindre l'épilogue sur statut d'erreur.
  - Compléter Dreamcast.Boot.Tests.Current.Core.cs avec PREF/SQ fautif, marqueur suivant non exécuté, EXPEVT/TEA/SPC et slot ; exécuter ces cas et les transferts SQ existants.
  - Consigner ici l'inspection des autres callbacks SH-4, ARM7 et DSP susceptibles de laisser sortir une exception invitée et corriger leurs frontières dans les fichiers concernés.
- P0 — Cache MMU (audit 3.1–3.7).
  - Modifier Sh4.FastMmu.cs : indexer les entrées matérielles par leur case UTLB, séparer les traductions WinCE et conserver récente/table native ; compléter Dreamcast.Memory.Tests.cs avec les identités matérielles dupliquées et multi-hit.
  - Vérifier et compléter Sh4.FastMmu.cs, Sh4.MmuCore.cs, Sh4.Mmu.Contracts.cs et Sh4.WindowsCe.cs pour 1 Kio, PR/D, ASID, restauration sans effets LDTLB et lecture RAM circulaire ; consigner les validations dans ce document.
- P0 — DMA et scheduler (audit 6).
  - Modifier Sh4.DmaRegisters.cs : contrôler chaque segment CH2 et pointeur, les encodages réservés et les erreurs DMA ; documenter la référence matérielle de la temporisation et corriger tout écart confirmé.
  - Modifier Sh4.Scheduler.cs et ses contrats : indices stables, générations et suppression différée selon le point 5.1 du plan ; compléter les tests de réentrance existants.
- P1 — FPU interprétée et native (audit 2).
  - Modifier Sh4.Interpreter.Fpu.cs : conserver le calcul exact en référence/exception et ajouter les chemins matériels équivalents, avec calcul simple précision borné distinct du double.
  - Modifier Sh4.OpcodeTable.cs, les contrats SHIL, Sh4.SsaOptimizer.cs, Sh4.SsaRegisterAllocator.cs et les émetteurs x64/x86 : opérations FPU typées, sources/destinations/FPSCR explicites, registres XMM alloués, reconstruction sur branche exceptionnelle, spécialisation PR stable et suppression des restaurations MXCSR redondantes.
  - Modifier les traitements FMAC/FIPR/FTRV/FSRRA et leurs tests pour publier les causes propres à chaque instruction selon Renesas, sans règle uniforme inventée.
  - Ajouter ici les résultats fonctionnels et les mesures appariées des trois builds sur la référence existante, sans campagne générale.
- P1 — ARM7 et slots SH-4 (audit 4 et 5.1).
  - Modifier Arm7Di.Interpreter.cs : ROR par registre de quantité nulle conserve carryIn ; vérifier les multiples non nuls de 32 dans les tests existants.
  - Modifier Sh4.Interpreter.Execution.cs : mutualiser la validation des slots, préserver l'ordre de restauration SR de RTE et convertir les fautes en exceptions invitées ; compléter les tests de slots existants.
- P1 — GD-ROM/CDDA (audit 7).
  - Modifier GdRomInterface.cs et AicaSoundGenerator.Mixer.cs : transitions Playing/Paused/Terminated/NoInfo et invalidation du secteur sur repositionnement ou changement de disque ; compléter les tests CDDA existants.
  - Modifier GdRomInterface.Registers.cs et GdRomInterface.cs : capacité PIO et limites logiques aux entrées ; conserver les formats précédents et documenter les données anciennes irrécupérables.
- P1 — RTT (audit 8).
  - Modifier PvrTextureCache.cs : segments contigus, packers 16/32 spécialisés et pointeur natif incrémenté ; pixel chevauchant traité séparément ; vérifier les tests RTT et frontières existants.
- Référence historique.
  - Restaurer depuis Git l'audit historique de 904 lignes dans docs/emulation à son chemin original, sans remplacer le plan ; consigner le commit source ici.

Validation intermédiaire 5.2 : compilation Debug du module réussie ; 8 tests sur la machine SegaEmu complète réussis, comprenant les quatre fautes PREF/SQ (deux moteurs, slot ou instruction ordinaire) et les quatre transferts SQ existants avec MMU et QACR. Journal artifacts/emulation-cadence/audit-native-sq-tests.log. Le test vérifie EXPEVT=0xE0, TEA, SPC, le vecteur invité et l'absence d'exécution de l'instruction suivante. La vérification des autres callbacks reste ouverte.

### Complément concret — frontière de compilation ARM7 (audit 5.2)

- Modifier Arm7Di.Recompiler.cs : CompileCallback retourne un statut, conserve ExceptionDispatchInfo lors d'un échec et retire l'entrée prématurée ; relancer l'erreur côté managé après le retour du dispatcher, sans modifier CYCL_CNT.
- Modifier Arm7Di.X64Recompiler.cs : tester le statut de CompileCallback et rejoindre l'épilogue existant en cas d'erreur, plutôt que redispatcher une entrée invalide.
- Compléter Dreamcast.Boot.Tests.Current.Core.cs avec une erreur du décodeur MRS r15 et une reprise après correction du programme ARM7 ; vérifier que le processus reste vivant et que la dette de cycles n'est pas utilisée comme témoin d'erreur.

Après clôture de tout cet audit, reprendre seulement alors dreamcast-plan-optimisation.md, dans l'ordre. Instruction utilisateur concernant le 32 bits : ne pas ajouter un support SegaEmu x86 pour un simple test ; si le test non essentiel est écarté, cocher sa case conformément à cette exception explicite et inscrire dans le suivi qu'il n'a pas été exécuté et pourquoi. Ne pas présenter cette case comme une validation x86 réussie.

Complément ARM7 validé : 7 tests Debug réussis (audit-arm-callback-tests.log). Le test injecte une InvalidOperationException dans le callback de notification existant du diagnostic MRS r15, restaure ce callback en finally, vérifie l'identité de l'exception relancée, le budget de cycles inchangé par le témoin d'erreur, puis exécute un programme corrigé écrivant 42 dans la RAM AICA. Les callbacks DSP Pack/Unpack inspectés ne font que du calcul entier ; ils ne déclenchent pas d'exception invitée. Les accès ARM7 passent directement par DoMemOp/AicaArmMemory, sans seconde transition native. Les exceptions MMU SH-4 des helpers de traduction sont déjà interceptées à la frontière actuelle. Aucun repli systématique vers l'interpréteur n'est ajouté.
MMU — conséquence nécessaire de l'indexation directe par cases matérielles (audit 3.1/3.2) : FlushTable ne peut plus se contenter de vider les anciens nœuds historiques tout en laissant V=1 dans l'UTLB, car la recherche directe retrouverait aussitôt ces traductions. Appliquer l'invalidation V déjà présente dans le chemin MMU strict avant la purge des caches rapides ; la reconstruction de savestate appelle uniquement FlushTableFast/RebuildFastCache et conserve donc les entrées restaurées. Adapter le contrôle TI existant pour attendre V=0, D conservé, et ajouter un contrôle composant de l'invalidation matérielle.

MMU : 32 contrôles composant ciblés réussis (audit-mmu-slot-tests.log). Le lot de machine complète a donné 19 réussites sur 21, les deux échecs étant les anciennes attentes V=1 après TI. Après adaptation des deux vues registre à V=0 avec D et le VPN conservés, les deux cas passent (audit-mmu-ti-tests.log). Les accès P0/P3, exceptions, SQ et reprise des registres/RAM ont passé dans le lot de 19. Le cache matériel utilise les 64 cases UTLB, les 65 536 nœuds historiques étant alloués exclusivement à la première résolution synthétique WinCE. RebuildFastCache reconstruit les données dérivées sans effet LDTLB.

DMA — validations ciblées (audit 6.3/6.4) :
- Compléter Dreamcast.Boot.Tests.Current.Core.cs avec deux transferts CH2 quittant la fenêtre RAM 0x0C000000–0x0FFFFFFF (chemins texture 64/32 bits) et vérifier transfert du préfixe, arrêt, DMAOR.AE, longueur résiduelle et absence de TE.
- Compléter Dreamcast.Boot.Tests.Current.Core.cs avec TS=5/6/7 et SM/DM=3 en DMA manuel ; vérifier l'absence de copie, de progression et de TE. Les encodages réservés sont stockés mais ne démarrent pas de transfert, sans inventer une interruption matérielle propre à ces cas indéfinis.

Point 1 : docs/emulation/dreamcast-audit-e5f7604.md restauré octet pour octet depuis 590fa9cf4^ (904 lignes). Le plan original reste inchangé.

2.1 validé en Debug : deux tests de comparaison matérielle/référence exacte, résultats et FPSCR, réussis (audit-fpu-fast-reference.log) ; 68 cas Floating de la machine complète réussis en 1 min 48 s (audit-fpu-machine-tests.log). Le calcul logiciel est conservé pour les modes et valeurs non équivalents, les exceptions activées et les résultats exceptionnels. Les chemins simples exacts utilisent ulong pour le produit/la division ; le double conserve UInt128 pour les contrôles qui en ont besoin. Aucun gain FPS n’est annoncé avant mesure.

2.2 — implémentation en validation : DecodeScalarFloating émet FADD/FSUB/FMUL/FDIV/FCMP/FLOAT/FTRC/FSQRT avec opérandes explicites, GuestOpcode, HasFpscrEffects et précision PR fixée depuis la configuration du bloc. GenerateTypedFloating utilise les allocations XMM (paire high/low recomposée pour PR=1) ; les cas protégés rejoignent InterpreterFallback avec le PC invité et rechargent les allocations après retour réussi. Le chemin x86 sans allocation de paires conserve un chargement double ordonné. Les barrières nécessaires préservent les valeurs invitées antérieures en cas de faute, sans supprimer les corrections FPSCR. Référence : Flycast core/hw/sh4/sh4_opcode_list.cpp, décodages dec_Bin_frNfrM, et opérations flottantes SHIL natives.
Compilation Debug SegaEmu réussie ; premier lot de 68 tests Floating réussi (audit-fpu-typed-tests.log). Le lot final inclut aussi FLOAT/FTRC, les exceptions de conversion et l'assertion SHIL ajoutée au test existant de réutilisation de bloc. Aucune case 2.2 cochée avant son résultat. Aucun FPS annoncé.

2.2 validé : 86 tests Debug réussis, aucun ignoré ni échec, en 2 min 30 s (audit-fpu-typed-final-tests.log). Le test existant DynarecReusesCompiledFloatingArithmeticBlock vérifie désormais shop_fadd, GuestOpcode et HasFpscrEffects. Le décodeur traite les opérations explicitement avant la table générique ; les autres entrées et les cas réservés conservent leur chemin existant. Pas de modification du plan original.

2.3 — modification en validation : EmitScalarInstructionWithStatus conserve les bits de contrôle MXCSR et efface uniquement les six indicateurs avant l'opération. Sous Windows x64, leur restauration après l'opération est supprimée : ces six bits sont volatils selon la convention Microsoft, contrairement aux contrôles. La publication des Cause/Flag SH-4 reste faite par opération avant la validation de la destination. Le chemin x86 et les autres ABI conservent leur restauration existante. Référence : https://learn.microsoft.com/en-us/cpp/build/x64-calling-convention?view=msvc-170#mxcsr . Compilation Debug réussie ; audit-fpu-mxcsr-tests.log reçoit le lot de validation. Aucun gain chiffré déduit du nombre d'instructions.

2.3 validé : 86 tests Debug réussis, aucun échec ni test ignoré, en 2 min 29 s (audit-fpu-mxcsr-tests.log). Les chemins des autres ABI restent conservateurs. La compilation et git diff --check réussissent.

2.4 validé : les passes de propagation, suppression du code mort, simplification et réécriture des alias respectent désormais HasFpscrEffects. L'allocateur conserve les allocations des opérations typées, publie les valeurs nécessaires avant une instruction pouvant fauter et recharge les allocations uniquement après un rappel protégé réussi. Les constantes sans rapport ne sont pas globalement effacées comme pour shop_ifb. Le writeback général préexistant de fin d'opération n'a pas été supprimé arbitrairement. Quinze cas ciblés réussissent (audit-fpu-ssa-tests.log), dont le résultat FPU écrasé qui doit néanmoins publier Invalid, les conversions en slot de délai, les comparaisons invalides et la réutilisation du bloc typé. Compilation Debug réussie. Aucun résultat de performance n'est déduit de ces tests.

2.5 — FSRRA en validation : traitement propre des entrées normales positives (Cause.I obligatoire), ±0 et denormaux sous DN=1 (Z et infini signé), nombres négatifs (V), denormal positif sous DN=0 (E), infini positif et NaN invités. Publication avant écriture pour préserver FRn en cas de trap. Le décodeur conserve une opération shop_fsrra typée ; le calcul normal reste SQRTSS puis DIVSS, sans repli systématique. PR=1 conserve un passage protégé et produit l'exception invitée. Référence Renesas SH-4A, §10.3.22, pages imprimées 414–415 : https://www.renesas.com/en/document/mas/sh-4a-software-manual#page=436 ; cette description explicite l'opcode déjà pris en charge par le port/Flycast, absent du manuel SH-4 générique. Les tests ajoutés au fichier machine existant couvrent les valeurs spéciales et les traps avant destination, avec et sans slot. FMAC/FIPR/FTRV et les mesures de 2.5 restent ouverts ; aucune case 2.5 cochée.

2.5 — FSRRA validé en Debug : 14 cas réussis, aucun ignoré ni échec, en 26 s (audit-fpu-fsrra-tests-final.log). Ce lot inclut huit cas historiques dont les bits du résultat sont inchangés ; leur attente FPSCR a été corrigée car elle exigeait auparavant à tort l'absence de Cause.I/Cause.Z. Les six cas supplémentaires couvrent valeurs spéciales et traps sur la machine complète, dans les deux moteurs et avec/sans slot. Les sources compilent et git diff --check ne signale pas d'erreur. Le point 2.5 reste non coché : FMAC/FIPR/FTRV et comparatifs des trois builds restent à réaliser.

2.5 — FMAC en validation : opération SHIL typée à trois sources, publication des exceptions avant destination et instruction FMA native avec collecte MXCSR sur le chemin courant. En l'absence de FMA hôte, ou lorsque le mode rollback interdit son emploi, le calcul protégé conserve le produit complet et ne l'arrondit qu'après accumulation. Les cas NaN invités, infinis, produits 0×infini, DN et traps O/U/I sont séparés. Le calcul de référence emploie un produit de 48 bits dans ulong, alignement avec sticky et un seul arrondi final ; pas de BigInteger ni d'allocation par opération. Le test de composant compare 12 744 triplets finis (frontières et pseudo-aléatoires déterministes) à MathF.FusedMultiplyAdd en RN. Les tests machine ajoutés vérifient résultat, Cause/Flag, RM/DN et destination inchangée lorsque O/U/I est activé. Référence Renesas SH-4 §9.36, pages imprimées 277–282 ; le code Flycast existant conserve également un calcul FMAC fusionné.

2.5 — FMAC validé sur les cas ciblés : 12 744 triplets finis comparés à la référence fusionnée, test composant réussi (audit-fpu-fmac-reference.log) ; six tests machine réussis, aucun ignoré ni échec, en 20 s (audit-fpu-fmac-tests.log). Résultats exacts de l'annulation conservés ; Cause/Flag/RM/DN, traps activés avant destination et anciens cas FSQRT/FMAC vérifiés. Compilation Debug réussie. FIPR/FTRV et mesures restent ouverts.

Suite immédiate de 2.5 : FIPR/FTRV. Les entrées canoniques existantes Execute_fipr/Execute_ftrv exécutent déjà le produit scalaire en C# ; conserver ce chemin ordinaire, partager le calcul et ses causes avec l'interpréteur, et n'utiliser le rappel protégé que lorsque les Enable pertinents imposent une exception. FTRV doit réunir les causes des quatre composantes et publier avant d'écrire l'une d'elles ; V/O/U/I activés imposent son trap, même sans Invalid. FIPR impose les traps O/U/I, tandis que V dépend d'un cas invalide. Les deux instructions ont leur règle d'Inexact propre, y compris pour un résultat numérique exactement représentable. Référence Renesas §9.31/§9.47 et pseudocode fipr/check_single_exception, pages imprimées 200–202, 270–271 et 306–307. Ne pas remplacer les helpers canoniques ordinaires par un dispatch systématique vers l'interpréteur, ni extrapoler la précision interne matérielle à partir du pseudocode déclaré simplifié par Renesas.

2.5 — FIPR/FTRV en validation : CalculateInnerProduct partage la classification des NaN SH-4, produits 0×infini, infinis opposés, DN et causes vectorielles entre l'interpréteur et les helpers canoniques. Le calcul fini et l'ordre des additions du port restent conservés ; la précision interne matérielle de 28/30 bits n'a pas été réinventée d'après le pseudocode simplifié. Les causes des quatre lignes FTRV sont réunies avant leur publication et toute écriture. Les appels canoniques ordinaires sont conservés dans le dynarec ; les Enable V/O/U/I rejoignent le traitement protégé, qui distingue le trap V systématique de FTRV du V conditionnel de FIPR. Les opérations portent GuestOpcode et HasFpscrEffects. Le test de composant de classification réussit (audit-fpu-vector-reference.log) ; compilation Debug réussie. Le lot machine vérifie banques, alias, NaN et FTRV avec V activé sur un calcul valide. Référence Renesas §9.31 et §9.47, ainsi que fipr/check_single_exception, pages imprimées 200–202, 270–271 et 306–307.

2.5 — validation fonctionnelle FPU complète : 110 tests machine Debug réussis, aucun échec ni test ignoré, en 3 min 7 s (audit-fpu-complete-tests.log). Le test de composant vectoriel réussit également ; les huit tests machine vectoriels réussissent (audit-fpu-vector-tests.log). Le point reste ouvert uniquement pour son comparatif de cadence dans les trois configurations. Les résultats numériques historiques finis de géométrie restent vérifiés ; l'attente FPSCR du test de géométrie a été ajustée à Cause.I/Flag.I selon la publication vectorielle. La précision interne vectorielle limitée du matériel n'est pas déclarée reproduite par ce changement de publication FPSCR.
Pour le comparatif, reconstruire une référence où seuls les fichiers FPU/SHIL/SSA modifiés depuis c8c483a24 sont remplacés par leurs versions de référence ; conserver les autres corrections du worktree (MMU, SQ, etc.) dans les deux variantes. Une ancienne DLL entière du banc contient d'autres différences et ne permet pas une attribution causale à la FPU. Employer une surcharge Compile MSBuild temporaire sous le banc unique, plutôt que modifier temporairement les sources de production ; supprimer les fichiers de surcharge après utilisation. Les deux variantes doivent reprendre taxi2-early-race-pal.state, PAL 50 Hz, mêmes moteurs, backend, présentation, chauffe et fenêtres, en A/B/B/A. Documenter les compteurs, empreintes et éventuelles divergences sans annoncer un gain non établi.

Validation de cadence restante du 2.5, à exécuter avant le point 3 :
- [x] Créer artifacts/emulation-cadence/tests/audit-fpu-cadence.ps1 : reconstruire les variantes FPU A (c8c483a24) et B (worktree), par surcharge Compile MSBuild hors des sources de production ; conserver les autres modifications identiques, et les anciens fichiers du banc dans finally.
- [x] Modifier docs/emulation/dreamcast-fps-apres-corrections-memoire.md avec chaque passage A/B/B/A en Debug, DebugOptimized et Release, interpréteur et dynarec SH-4, Taxi 2 PAL à 50 Hz, D3D11 WPF synchrone, chauffe 24 et mesure 96 appels en fenêtres de 24 ; noter les compteurs et empreintes sans conclure à un gain si la progression diverge.
- [x] Supprimer le script et ses sources/cibles/sorties de compilation temporaires après les essais ; conserver les journaux, captures et savestates dans les emplacements du banc unique.

Contrôle de la première campagne de cadence : les 24 passages sont terminés ; chaque groupe retrouve le même PCM, 96 appels/VBlank/images CPU, 384 000 064 cycles et 84 480 trames audio. Aucune empreinte PNG n'a été produite : ces passages ne valident pas la présentation. Le banc chargeait une DLL VideoPresentation antérieure à celle du projet ; seuls Chips et SegaEmu avaient été remplacés. Corriger l'invocation de construction du banc avant de retenir un comparatif présenté.
- [x] Modifier artifacts/emulation-cadence/tests/audit-fpu-cadence.ps1 pour reconstruire aussi Cadence et toutes ses références dans chaque configuration avant les passages, et rejeter l'absence de PNG ; vérifier une capture sur un passage court puis reprendre les comparatifs avec cette même construction complète.

La première campagne A/B est invalidée : les empreintes Chips A et B sont identiques dans chacun des trois builds. La surcharge de sources était appliquée après le calcul de dépendances incrémentales ; B réutilisait l'objet de A. Invocation corrigée en Rebuild, contrôle obligatoire d'empreintes distinctes et de présence/absence de HasFpscrEffects avant les passages. La reconstruction seule n'a pas suffi à produire une capture dans le contrôle court ; le banc est aussi corrigé pour laisser le Dispatcher traiter ses publications graphiques entre les appels. Aucun code de production de présentation n'est modifié.

Rectification du diagnostic de capture : SaveImage enregistrait bien ses PNG, mais n'écrivait aucune ligne PNG dans la console. L'absence de ligne dans le journal ne prouvait donc pas l'absence de capture ; les fichiers de la campagne existent sous session/sega/dreamcast/taxi-2/images. Le pompage ajouté au Dispatcher a été retiré : il n'était pas justifié. SaveImage publie désormais l'empreinte du fichier après fermeture de son flux, hors fenêtre mesurée. La campagne demeure invalidée pour la vraie raison établie : A et B utilisaient le même binaire Chips. Rebuild et les contrôles d'identité des deux variantes corrigent ce défaut.

2.5 validé : 110 tests fonctionnels machine Debug, tests de référence des calculs fusionnés et vectoriels, puis 24 passages contrôlés A/B/B/A dans les trois builds, interpréteur et dynarec. Deux empreintes Chips distinctes par groupe, aucune autre différence d'identité ; PCM, PNG, 96 appels/VBlank/images CPU, 384 000 064 cycles et 84 480 trames audio concordent pour chaque groupe. Résultats et min/moy/max : dreamcast-fps-apres-corrections-memoire.md, section Audit FPU c8c483a24. Aucun gain ni régression confirmé dans la dispersion de ce lot. Les corrections de fidélité sont conservées ; les faibles débits du banc avec surface WPF ne sont pas assimilés aux anciens débits du cœur seul. Le script, les sources de substitution, la cible MSBuild et les sorties temporaires sont supprimés après restauration des DLL et du cache du banc. Les 24 captures et journaux, ainsi que le savestate, sont conservés sous session/sega/dreamcast/taxi-2. Suite : point 3.1 dans l'ordre.

3.1 validé sur le code présent : les traductions matérielles sont lues dans leur case UTLB, aucune suppression par identité ne les retire. RemoveCachedIdentity ne traite que le cache synthétique WinCE. Trois tests réussissent (audit-mmu-3.1-tests.log) : doublons dans les cases 7/23, ASID privés distincts et multi-hit empêchant la récente/native de masquer le défaut. Invalider la case 7 conserve la 23. Pas de nouveau patch réappliqué.

3.2 validé : trois tests réussissent (audit-mmu-3.2-tests.log). Après 65 538 remplacements matériels, le cache historique reste vide (taille et allocation nulles) ; 64 cases UTLB, une traduction récente et la table native sont conservées. La restauration d'une provenance WinCE alloue effectivement les 65 536 nœuds et 4 096 seaux synthétiques, distincts des cases matérielles. Ces dimensions sont maintenant vérifiées explicitement par les tests existants ; aucune mesure de volume GC n'est inventée.

3.3 validé : FastTlbKeepsFourOneKibMappingsDistinct réussit (audit-mmu-3.3-tests.log). Quatre pages de 1 Kio dans le même groupe de 4 Kio gardent leurs quatre destinations physiques à travers lectures instruction/données et raccourci récent. LookupForDynarec renvoie chaque adresse exacte et laisse la case native 4 Kio à zéro. FindEntry recherche aussi la taille 0 ; la publication native vérifie explicitement que le masque récent n'est pas celui d'une page de 1 Kio.

3.4 validé : TranslateDataAccurate et TranslateDataFast utilisent maintenant CheckDataProtection, contrôle partagé de PR/Dirty et de la nature lecture/écriture. La distinction des traductions synthétiques WinCE est conservée. Treize tests de composant réussissent (audit-mmu-3.4-component-tests.log), puis huit tests de machine complète interpréteur/dynarec (audit-mmu-3.4-machine-tests.log) vérifient traductions P0/P3 et état invité des fautes d'écriture. Compilation Debug réussie.

3.5 validé : quatre tests réussissent (audit-mmu-3.5-tests.log), couvrant reconstruction des cases matérielles sans activation MMU, invalidation des traductions dérivées et lecture des versions avec/sans provenance WinCE. Deserialize appelle FlushTableFast puis RebuildFastCache une seule fois après lecture ; cette reconstruction n'appelle pas SynchronizeUnifiedFast ni ses effets LDTLB. Le chemin machine passe une fois par DeserializeTimerAndMmu.

3.6 validé : trois tests réussissent (audit-mmu-3.6-tests.log). Le changement d'ASID vide toute la moitié P0 publiable de la table native, et non ses 32 premiers Mio ; la moitié haute est un mapping direct initialisé indépendamment de l'ASID, pas un cache de traductions privées. Le test existant vérifie maintenant aussi la dernière page P0 (0x7FFFF000), en plus de 128 Mio : changement de VPN seul conserve ces cases, changement d'ASID les efface, mapping direct haut conservé. ASID privés et traduction partagée restent correctement distingués.

3.7 validé : trois tests réussissent (audit-mmu-3.7-tests.log). ReadWindowsCeRam32 conserve sa lecture directe Unsafe.ReadUnaligned lorsque quatre octets sont contigus, et ne lit séparément les octets qu'au rebouclage. Les tests existants vérifient maintenant le dernier mot contigu, les trois positions qui traversent la limite, une lecture non alignée contiguë et l'absence de RAM. Les mappings du test sont libérés dans son finally. Rubriques 3.1 à 3.7 terminées dans l'ordre.

### Validation du point 4
Remplacement exact de la retenue du décalage par registre nul par carryIn. Les quantités ROR 32 et 64 conservent le bit de poids fort comme retenue. Les 12 cas Arm7MovsRegisterShift passent en Debug (audit-arm7-ror-tests.log).

### Validation du point 5.1
ValidateDelaySlotOpcode est commun aux deux chemins. RTE lit son slot avant la restauration de SR, puis valide et exécute avec le SR restauré. Une exception du slot est ajustée et transmise comme exception invitée, sans InvalidOperationException hôte. Pour les cas matériels indéfinis, le comportement retenu est donc le même vecteur invité que pour les autres slots, avec le SR restauré. Les 18 cas ciblés passent dans audit-slots-tests.log : slots illégaux dont RTE, banques restaurées, interruption après le slot et lecture du slot superviseur suivie des données utilisateur. Compilation Debug Sega et tests réussie.

### Revalidation du point 5.2
SQ : le wrapper appelle directement ExecuteProtectedStoreQueue ; les émissions x64 et x86 testent son statut avant le retour/épilogue. Quatre cas PREF fautif (interpréteur/dynarec, slot ou non) passent : audit-native-sq-revalidation.log. ARM7 : CompileCallback capture l'exception, rétablit l'entrée compilateur, retourne un statut ; RunDynarec relance après la sortie native. Le test de panne puis reprise, avec préservation des cycles, passe : audit-arm-callback-revalidation.log. Les callbacks DSP Pack/Unpack restent des opérations entières sans exception invitée ; la compilation DSP est managée, hors callback natif. Aucune réapplication des correctifs déjà présents.

### Contrôle matériel du point 6.1 — validation encore incomplète

Référence primaire : Sega, Dreamcast/Dev.Box System Architecture, révision 1999-09-03, pages imprimées 22, 54 et 291 : https://segaretro.org/images/7/78/DreamcastDevBoxSystemArchitecture.pdf . Copie de référence PDF et extraction texte dans artifacts/emulation-cadence/references.

- Page 22 : 640 Mo/s est le maximum de l'interface TA, pas un débit garanti. Les attentes dépendent du FIFO. La constante actuelle correspond à dix cycles SH-4 par paquet de 32 octets ; elle représente seulement ce maximum sans contention.
- Page 54 : C2DST reste actif pendant la demande d'arrêt ; les registres indiquent ensuite la prochaine adresse et le reliquat. Un transfert arrêté n'émet pas l'interruption de fin et peut reprendre avec ces registres. Les deux cas HollyChannel2DmaTransfersTextureBurstsAndCanResumeAfterAbort passent (audit-ch2-timing-tests.log), avec les deux modes texture. Cette réussite vérifie les transitions observées, pas la précision temporelle.
- Page 291 : C2DPRYC règle la priorité TA/Root Bus (1:1 à 16:1). C2DMAXL règle la rafale maximale : 128 octets par défaut, 256 ou 1024 ; 3 est interdit. Le FIFO peut interrompre une rafale. Le traitement actuel par paquets de 32 octets toutes les dix périodes ne modélise ni ces concessions de bus ni les attentes FIFO. Un paquet d'écriture de 32 octets ne doit pas être confondu avec cette rafale d'arbitrage.
- Flycast core/hw/sh4/modules/dmac.cpp effectue une copie immédiate et termine immédiatement. Reprendre cette méthode ne constitue pas une correction de fidélité de la temporisation.

Aucune autre cadence n'a été choisie et aucun changement de temporisation n'a été appliqué. Le contrôle 6.1 reste ouvert : le manuel établit les dépendances manquantes, mais ne permet pas de déduire une durée fixe de contention. Les points suivants ne sont pas exécutés avant résolution de ce point.

### Clôture de la vérification 6.1 (sans validation de précision temporelle complète)

Le contrôle demandé « corriger ou vérifier » est terminé : provenance du plafond vérifiée dans le manuel Sega, progression/fin/arrêt/reprise contrôlés, effets d'un DMA manuel indépendant ajoutés aux deux modes texture. Les quatre cas passent (audit-ch2-concurrency-tests.log). Le commentaire source précise désormais la portée de la constante. Aucun débit arbitraire de remplacement et aucun modèle d'arbitrage inventé n'ont été ajoutés.

La case valide cette vérification, pas une émulation cycle par cycle du bus : l'absence de FIFO/arbitrage effectifs est une limitation identifiée et explicitement conservée, également absente du transfert immédiat Flycast. Le texte précédent « les points suivants ne sont pas exécutés avant résolution » décrivait un arrêt trop large : le point 6.1 prescrit un contrôle, pas la création d'un nouveau modèle complet de bus. L'implémenter sans spécification des latences sortirait du périmètre. La suite ordonnée est donc 6.2, correction de réentrance explicitement prescrite.

### Validation du point 6.2

Sh4.Scheduler.cs : génération monotone par inscription, profondeur de Tick, annulation sans déplacement pendant Tick, réutilisation des trous et suppression du suffixe différées à sa sortie. HandleCallback capture les valeurs avant l'appel ; aucune référence au tableau de List ne traverse le callback. Un retour positif ne réarme que la génération encore inscrite. Pour une inscription inchangée, il conserve la priorité historique du retour positif sur Request émis dans le callback. Le nettoyage et RecomputeNext s'exécutent dans finally. Le délégué, TimeSlice, l'ordre croissant des slots, les calculs modulo 32 bits et le format des états restent inchangés.

Trois tests de composant passent : annulation du dernier slot depuis le premier et réinscription différée, croissance de List pendant callback et réarmement, échéance rebouclée à 32 bits avec sauvegarde/restauration du slot (audit-scheduler-component-tests.log). Sept cas machine passent : ordre/jitter dans les deux moteurs, ancien/nouveau savestate CH2 et les quatre arrêts/reprises CH2 (audit-scheduler-machine-tests.log). Builds Debug Sega et tests réussis.

### Validation du point 6.3

Le code déjà présent de TransferChannel2 contrôle à chaque segment la région physique source, RamSize et le pointeur obtenu. La longueur est limitée à la fin contiguë du miroir RAM puis à 0x10000000 ; aucun pointeur nul n'est prêté au TA. Un échec arrête C2DST, pose DMAOR.AE et l'IRQ CH2 sans déclarer CHCR.TE. Les deux modes texture du test Channel2DmaStopsAtTheEndOfThePhysicalRamWindow passent (audit-ch2-boundary-tests.log) : seule la dernière rafale valide est copiée, adresses et reliquat restent à la première rafale interdite. Aucun patch réappliqué.

### Validation du point 6.4

WriteChannelControl refuse déjà explicitement TS=5/6/7 et SM/DM=3 avant toute copie manuelle. La politique est une commande inactive, sans copie, progression de SAR/DAR/TCR ni TE fabriqué ; l'état des masques d'interruption est actualisé. Dix cas passent dans audit-dma-encodings-tests.log : cinq encodages réservés, DMA palette valide et quatre transferts CH2 dont les DMA manuels valides concurrents. Aucun patch réappliqué.

### Validation du point 7.1

ReadCddaSample alimente le mixeur uniquement en Playing, revérifie cet état après une lecture de secteur et ne consomme aucun échantillon en Paused/Terminated. NoInfo invalide le secteur. SetDisc, ResetDrive, réinitialisation des registres, CD_READ et les nouvelles commandes PLAY/SEEK positionnées invalident le cache ; une reprise de pause sans repositionnement conserve son échantillon. Le format des états audio reste inchangé.

Quatre cas de composant passent (audit-cdda-tests.log), avec restauration des données statiques dans finally. Le test machine existant couvre désormais cinq transitions et vérifie le PCM : pause/reprise à l'échantillon suivant, nouveau PLAY, SEEK puis reprise, arrêt NoInfo et changement de disque (audit-cdda-machine-tests.log : cinq réussites). Le nombre de secteurs lus confirme l'invalidation aux repositionnements. Builds Debug réussis.

### Validation du point 7.2

PioBuffer.ResetSize refuse une taille supérieure à la capacité avant toute indexation. Fill renvoie la plage de mots logique. AtEnd couvre également un index déjà dépassé ; Read/Write ne progressent plus hors transfert. Les préparations SPI refusent une longueur non représentable par le compteur 16 bits via ILLEGAL REQUEST/ASC 0x24, sans Verify fatal. L'entrée DATA en écriture refuse un tampon épuisé. Les phases et le dernier mot impair conservent leur traitement existant.

Cinq tests de composant passent pour 0, 1, 65536, 65537 et uint.MaxValue, avec accès supplémentaires après la fin (audit-pio-component-tests.log). Le test machine GdRomPioReportsTocAndStreamsHighDensitySectorsThroughG1 passe : phases, dernier mot impair, données haute densité et restauration en cours de transfert (audit-pio-machine-tests.log). Builds Debug réussis.

### Validation du point 7.3

Avant 849, le payload PIO contient tout le tableau ; la taille logique est en mots et est convertie en octets. De 849 à 854, le champ est encore un nombre de mots, mais seuls autant d'octets étaient écrits : la deuxième moitié du payload logique manque définitivement. Le lecteur conserve ces formats et remet à zéro uniquement les données absentes. Une trace explicite annonce cette restauration incomplète ; aucune donnée manquante n'est présentée comme récupérée. Depuis 855, la taille et le payload sont en octets, suivis du PhaseLimit.

Quatre tests passent pour 848, 849, 854 et 855 (audit-pio-legacy-tests.log) : unités, préfixe conservé, zéros manquants, PhaseLimit et sentinelle située immédiatement après le payload. Aucun changement de numéro de version ni de format de sérialisation.

### Validation du point 8

Le writer RTT par pixel a été remplacé par cinq boucles spécialisées : 0555, 565, 4444, 1555 et 8888. Le dispatch est effectué une fois par plage contiguë, sans allocation de writer, fermeture ni appel IPixelWriter par pixel. Dans chaque boucle, le pointeur natif est incrémenté directement. Chaque plage VRAM est préparée avant écriture ; seul le pixel chevauchant la fin du mapping est converti dans quatre octets locaux puis réparti sur les deux côtés. Les writers du framebuffer général restent en place, hors périmètre du RTT.

Onze tests de composant passent : clipping/stride préexistant et dix combinaisons packmode/arrondi, chacune vérifiée aux trois positions de frontière, dont des pixels 16 et 32 bits chevauchants. Ils comparent toute la VRAM, les octets hors clip et la permutation BGRA/RGBA (audit-rtt-packers-tests.log). Le premier lancement des nouveaux cas utilisait une hauteur de clip nulle dans le test ; la construction du rectangle a été corrigée en hauteur 1 avant validation. Deux tests machine passent : fond clippé avant interruption de fin et quad texturé avec mélange des deux triangles (audit-rtt-machine-tests.log). Builds Debug réussis. Aucun gain FPS chiffré n'est déduit de ces tests.

### Clôture et reprise du plan original

Les rubriques 1 à 8 disposent maintenant de leurs preuves dans ce relevé. Le contrôle final des 94 tests DreamcastMemoryTests passe en Debug (audit-chips-final-tests.log). Les tests machine ciblés, les builds Sega Debug et les comparatifs FPU A/B/B/A sont référencés dans leurs rubriques. Les limites du contrôle temporel CH2 sont explicitement séparées des corrections validées ; ni cycle exact ni gain FPS non mesuré ne sont revendiqués.

La validation x86 non essentielle est écartée conformément à l'exception explicite de l'utilisateur : l'exécutable SegaEmu actuel est x64, et son hébergement refuse x86. Ajouter son support constituerait un chantier supplémentaire non demandé. Les émissions x86 partagées ont été relues, mais aucune réussite d'exécution x86 n'est annoncée. La case correspondante du plan pourra être cochée au titre de cette exception après les vérifications x64 prévues, avec cette réserve.

La prochaine action reste la première sous-tâche ouverte du point 4.3 : restrictions de régions hautes, puis traductions P3, puis SQ, puis Windows CE. Les tâches originales ne sont ni réécrites ni réordonnées. Aucun agent local n'a été utilisé.
