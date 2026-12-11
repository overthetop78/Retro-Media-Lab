# **SH7095 — Audit du commit&#x20;**`793e1be`

[Consulter le commit GitHub](https://github.com/overthetop78/Retro-Media-Lab/commit/793e1be2ec202538358737d59a3d65fb74489e87?utm_source=chatgpt.com) — branche `osd-support`.

Ce commit est nettement plus conséquent que les précédents. Il touche 55 fichiers et introduit notamment les signaux physiques des périphériques, le SCI bit par bit et le raccordement du pseudo-LRU au moteur natif SH-2.

Je conserve le périmètre suivant : **terminer le SH7095, optimiser ses propres chemins d'exécution et ne modifier le SH-2 générique que lorsqu'une fonctionnalité matérielle du SH7095 l'exige.**

## **1. État des corrections précédentes**

| Fonctionnalité                        | Verdict      |
| ------------------------------------- | ------------ |
| Pseudo-LRU sur six bits               | Implémenté   |
| Pseudo-LRU natif x64                  | Implémenté   |
| Purge CCR et remise à zéro LRU        | Corrigé      |
| Autonomie du bus externe              | Améliorée    |
| Décodage des régions mémoire          | Implémenté   |
| Protection des registres BSC          | Implémentée  |
| Horloge externe FRT                   | Implémentée  |
| Broches de capture et comparaison FRT | Implémentées |
| Diviseurs WDT                         | Corrigés     |
| Signal WDTOVF                         | Implémenté   |
| SCI bit par bit                       | Implémenté   |
| Requêtes DMA du SCI                   | Implémentées |
| Optimisation synchronisation DMA      | Implémentée  |

Les **241 contrôles réussis dans chaque build** constituent une bonne base, mais plusieurs défauts subsistent dans les nouvelles implémentations.

## **2. DMAC — Protection incomplète contre la réentrance**

**Fichier :** `Services/DMAC/Sh7095.DMAC.Transfer.cs`

Le nouveau code protège le transfert 8 bits contre un reset ou une restauration survenant pendant une lecture externe :

```
if (generation != _signalGeneration)
    return false;
```

En revanche, les transferts 16, 32 et 128 bits ne disposent pas de cette protection entre chaque lecture et écriture.

Un reset déclenché par un callback du bus peut donc être suivi d'une écriture provenant de l'ancien état.

### **Remplacer les cas 16 et 32 bits**

```
case 1:
{
    ushort word = _external.ReadDma16(physicalSource);

    if (generation != _signalGeneration)
        return false;

    _external.Write16(physicalDestination, word);
    break;
}

case 2:
{
    uint word = _external.ReadDma32(physicalSource);

    if (generation != _signalGeneration)
        return false;

    _external.Write32(physicalDestination, word);
    break;
}
```

### **Remplacer le cas 128 bits**

```
case 3:
{
    Span<uint> block = stackalloc uint[4];

    for (int i = 0; i < 4; i++)
    {
        block[i] = _external.ReadDma32(
            unchecked(source + (uint)(i * 4))
            & C.PhysicalAddressMask);

        if (generation != _signalGeneration)
            return false;
    }

    int words = (int)Math.Min(4u, count);

    for (int i = 0; i < words; i++)
    {
        _external.Write32(
            destination & C.PhysicalAddressMask,
            block[i]);

        if (generation != _signalGeneration)
            return false;

        destination = unchecked(
            destination + destinationStep);
    }

    source = unchecked(source + 16);
    count -= (uint)words;
    break;
}
```

**Tests à ajouter :** reset et restauration déclenchés pendant chacune des quatre lectures et écritures d'un transfert 128 bits, ainsi que pendant les transferts 16/32 bits.

## **3. WDT — Le watchdog ne réinitialise pas correctement ses registres**

Le manuel, section 12.4.5, précise que même lorsque le reset interne est désactivé par RSTE, le débordement en mode watchdog réinitialise WTCNT et WTCSR.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.manualslib.com\&sz=32)

ManualsLib



Le code actuel se contente d'appeler :

```
else AssertWatchdogOverflow();
```

### **Correction**

Créer `Services/WDT/Sh7095.WDT.Overflow.cs` et centraliser le traitement du débordement.

Le traitement devra :

- Réinitialiser WTCNT, WTCSR et le résidu du compteur.
- Générer l'impulsion WDTOVF existante.
- Positionner WOVF conformément à RSTCSR.
- Déclencher le reset interne lorsque RSTE l'autorise.
- Respecter le type de reset sélectionné par RSTS.

Il ne faut pas réutiliser directement `Reset()` sans distinguer le reset manuel du reset à la mise sous tension.

## **4. Reset — Préserver les registres lors d'un reset manuel**

**Fichier :** `Services/Reset/Sh7095.Reset.cs`

Le manuel précise que le reset manuel conserve les registres BSC, UBC et le registre de changement de fréquence.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://retrocdn.net\&sz=32)

retrocdn.net+1



La réinitialisation générale :

```
Array.Clear(_io);
```

ne respecte pas cette distinction.

Il faut séparer les deux types de reset, conserver les registres concernés lors du reset manuel et ne pas réinitialiser systématiquement le rafraîchissement mémoire.

Le paramètre `warm` doit être vérifié avant de l'assimiler à un reset manuel matériel.

## **5. BSC — Interruption de rafraîchissement oubliée**

**Fichier :** `Services/INTC/Sh7095.INTC.cs`

Le code contient toujours :

```
// BSC refresh interrupt is not implemented yet
```

Le BSC partage le niveau de priorité du WDT, mais possède son propre vecteur dans l'octet inférieur de VCRWDT.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.manualslib.com\&sz=32)

ManualsLib+1



Après le traitement du WDT, ajouter :

```
if ((_io[0x1f3] & 0xc0) == 0xc0)
    Consider(_io[0xe3] >> 4, _io[0xe5]);
```

Conditions :

- CMF : bit 7 de RTCSR.
- CMIE : bit 6 de RTCSR.
- Priorité : IPRA, bits 7–4.
- Vecteur : VCRWDT, bits 6–0.

Cela doit être raccordé au véritable compteur de rafraîchissement du BSC.

## **6. BSC — Compteur de rafraîchissement absent**

Créer :

```
Services/BSC/
├── Sh7095.BSC.Register.cs
├── Sh7095.BSC.Refresh.cs
├── Sh7095.BSC.Timing.cs
└── Sh7095.BSC.Bus.cs
```

Le manuel impose notamment :

- Incrémentation de RTCNT selon l'horloge sélectionnée dans RTCSR.
- Comparaison avec RTCOR.
- Remise à zéro du compteur lors de la comparaison.
- Positionnement de CMF.
- Déclenchement de l'interruption si CMIE est actif.
- Requête de rafraîchissement lorsque RFSH est activé.&#x20;

  [image](https://www.google.com/s2/favicons?domain=https://retrocdn.net\&sz=32)

  retrocdn.net+1



Le compteur doit être intégré au système d'échéances existant, comme le FRT et le SCI, et non exécuté à chaque cycle.

**Je n'ai pas encore suffisamment vérifié les diviseurs RTCSR et les cycles du rafraîchissement pour fournir une implémentation complète fiable.**

## **7. Context — Validation de l'état des broches**

**Fichier :** `Services/Context/Sh7095.Context.cs`

Le champ `SignalPinsOffset` utilise quatre bits, mais les bits réservés ne sont pas vérifiés.

Ajouter dans `CanLoadContext()` :

```
&& (data[C.SignalPinsOffset] & 0xf0) == 0
```

Vérifier également la cohérence des échéances restaurées avec `Ticks`, notamment celles du watchdog et du SCI.

Une échéance antérieure au temps courant peut provoquer une erreur dans :

```
int step = checked((int)(_nextPeripheralEvent - Ticks));
```

Les états invalides doivent être rejetés avant toute mutation.

## **8. Timing — Protection contre les cycles négatifs**

**Fichier :** `Services/Timing/Sh7095.Timing.cs`

Le code convertit directement un entier signé en entier non signé :

```
uint remaining = (uint)cycles;
```

Un appel avec `-1` devient donc une avance de 4 294 967 295 cycles.

Ajouter :

```
if (cycles < 0)
    throw new ArgumentOutOfRangeException(nameof(cycles));
```

Tester le rejet sans modification de l'état.

## **9. Fonctionnalités matérielles restant à terminer**

| Unité | Travail restant                                                 |
| ----- | --------------------------------------------------------------- |
| DMAC  | Cycle-steal, burst, requêtes FRT, timings bus, adressage simple |
| DIVU  | Latence et résultats intermédiaires                             |
| BSC   | Rafraîchissement, largeur du bus et cycles d'attente            |
| UBC   | Contrôleur complet à deux canaux                                |
| WDT   | RSTCSR et reset interne                                         |
| INTC  | NMI et protections des registres                                |
| SCI   | Vérification du mode multiprocesseur                            |
| Reset | Distinction mise sous tension/reset manuel                      |
| Cache | Timing de remplissage et dernières vérifications matérielles    |

## **Verdict**

Le commit `793e1be` apporte de nombreuses corrections utiles, mais **le SH7095 n'est pas encore terminé**.

Les corrections DMAC, INTC, Context et Timing détaillées ci-dessus peuvent être prises en charge immédiatement.

En revanche, je n'ai pas pu consulter intégralement le PDF Hitachi : certaines pages indexées sont accessibles, mais l'ouverture du document complet échoue. Je ne vais donc pas inventer le code des unités restantes.

Je n'ai modifié aucun fichier du dépôt ni exécuté de tests indépendamment.
## Exécution dans l’ordre de l’audit

- [x] 2 — Réentrance DMAC
  - [x] Modifier `Services/DMAC/Sh7095.DMAC.Transfer.cs` : vérifier la génération entre chaque lecture/écriture 16/32/128 bits.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/SH7095/Sh7095.Tests.DMAC.cs` : reset/restauration pendant chaque accès, sans transaction après changement d’état ; consigner la validation ciblée ici.
- [ ] 3 — Débordement WDT
  - [ ] Créer `Services/WDT/Sh7095.WDT.Overflow.cs`, modifier les registres et le contexte WDT selon le manuel 12.2–12.4 : WOVF, RSTE/RSTS, réinitialisation du compteur et impulsion existante.
- [ ] 4 — Reset matériel
  - [ ] Modifier `Services/Reset/Sh7095.Reset.cs` après vérification de `warm` : distinguer reset manuel et mise sous tension, préserver BSC/UBC/fréquence selon le manuel ; compléter les tests existants.
- [ ] 5 — Interruption BSC
  - [ ] Modifier `Services/INTC/Sh7095.INTC.cs` : CMF/CMIE, priorité WDT et vecteur BSC distinct ; compléter les tests existants.
- [ ] 6 — Rafraîchissement BSC
  - [ ] Créer `Services/BSC/Sh7095.BSC.Refresh.cs`, `.Timing.cs`, `.Bus.cs` et modifier les raccordements timing/contexte après vérification des diviseurs et cycles dans le manuel ; compléter les tests existants.
- [ ] 7 — Contexte
  - [ ] Modifier `Services/Context/Sh7095.Context.cs` seulement pour les incohérences confirmées ; vérifier les huit bits de broches réellement utilisés et les échéances, puis compléter les tests existants.
- [ ] 8 — Cycles négatifs
  - [ ] Modifier `Services/Timing/Sh7095.Timing.cs` : rejeter un nombre négatif avant mutation ; compléter les tests existants.
- [ ] Validation finale
  - [ ] Modifier ce document avec les résultats ciblés Debug/Release, les mesures pertinentes avant/après et les réserves du point 9 ; supprimer uniquement les instruments ajoutés devenus inutiles.


### Point 2 — résultat

Protection ajoutée après chaque lecture DMA 16/32 bits et chaque lecture/écriture des blocs de 128 bits. Les 24 cas ciblés déclenchent un reset ou une restauration lors de chacun des accès concernés ; ils vérifient l’arrêt immédiat des transactions et l’identité complète du contexte de remplacement. Debug : 24/24 (211 ms) ; Release : 24/24 (138 ms). Ces durées sont celles des tests, pas des mesures de performance du DMAC. Aucun gain de performance revendiqué.

### Vérifications préalables aux points 3–4

Le PDF complet Hitachi est disponible localement (`artifacts/sh7095-cache/manual.pdf`). La section 12.4.5 confirme la remise à zéro WTCNT/WTCSR même avec RSTE=0 ; 12.3.1 précise WDTOVF 128 cycles et reset interne 512 cycles. RSTCSR conserve son état lors du reset interne, contrairement au reset par RES (12.2.3). Le paramètre `warm` sélectionne bien les vecteurs manuels 8/12 dans le CPU existant.

La mention FR figure dans 4.2.1, mais aucun registre de fréquence n’a été identifié dans l’implémentation actuelle ni dans la liste d’adresses consultée. Référence précise demandée à l’utilisateur ; aucune adresse ou valeur de reset inventée. Les points 3–8 ne sont pas déclarés réalisés.


## Complément utilisateur — reset manuel (traité maintenant)

- [x] Séparation structurelle demandée
  - [x] Créer `Enums/Sh7095.Reset.Type.cs` avec PowerOn/Manual.
  - [x] Créer `Services/BSC/Sh7095.BSC.Reset.cs` avec les initialisations existantes du BSC.
  - [x] Créer `Services/Reset/Sh7095.Reset.Registers.cs` avec effacement conditionnel et valeurs initiales SCI/FRT/WDT.
  - [x] Modifier `Services/Reset/Sh7095.Reset.cs` : surcharge typée, validation préalable, compatibilité de la signature bool, Ticks conservé en manuel, notifications et générations conservées.
- [x] Validation ciblée
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/SH7095/Sh7095.Tests.Shared.cs` : BSC et acquittement conservés, périphériques réinitialisés, configuration maître/esclave, rejet sans mutation et callback de reset ; exécuter les contrôles concernés Debug/Release et consigner les résultats ici.

FR : aucun code à ajouter, conformément à la réponse utilisateur. Le moteur de rafraîchissement et le reset matériel intégral restent des travaux distincts.


### Résultat du complément reset manuel

Découpage appliqué conformément au code fourni : enum PowerOn/Manual, initialisation BSC séparée, réinitialisation conditionnelle des registres, surcharge typée et signature bool conservée. Le manuel conserve les registres BSC, leur latch de lecture CMF et Ticks ; les états SCI/FRT/DMA sont réinitialisés. PowerOn rétablit les valeurs BSC et le bit maître/esclave. La validation du type précède toute mutation ; générations et notifications existantes sont conservées.

Appelants vérifiés : les deux chemins de reset 32X appellent Master.Reset()/Slave.Reset() sans argument. Aucun appel SH7095 warm=true trouvé dans ces raccordements ; `Cpu.Reset(warm)` continue de choisir les vecteurs 0/4 ou 8/12, sans assimiler automatiquement ce booléen au nouveau type matériel.

32/32 contrôles ciblés Debug (173 ms) et Release (199 ms) : 7 nouveaux cas du reset typé, 1 cas préexistant de reset depuis WDTOVF et 24 cas de réentrance DMAC, cette dernière validation étant pertinente car le corps de Reset a changé. Première compilation arrêtée sur un import Services manquant dans les nouveaux tests, corrigé avant exécution. Aucun benchmark ni compilation globale lancé ; ces durées ne sont pas des mesures de performance.

Aucun moteur de rafraîchissement n’existe encore : sa continuité de phase ne peut donc pas être testée actuellement. Les registres RTCNT/RTCOR/RTCSR et leur latch sont conservés ; résidu et échéances devront l’être lors de l’implémentation du moteur. L’UBC complet, les broches RES/NMI, la fin des transactions et le raccordement intégral du reset matériel restent les réserves explicites du complément. Aucun code FR ajouté.
