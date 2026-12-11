# **SH7095 — Audit du commit&#x20;**`ca5d543`

[Consulter le commit GitHub](https://github.com/overthetop78/Retro-Media-Lab/commit/ca5d543c5677b3eaed1cdeb6efcf69a03dccdc4d?utm_source=chatgpt.com)

## **1. Vérification du commit**

| Modification                               | Verdict            |
| ------------------------------------------ | ------------------ |
| Vecteurs PowerOn/Manual                    | Corrigés           |
| Ancienne signature `Reset(bool)`           | Corrigée           |
| Sept diviseurs BSC                         | Implémentés        |
| Arrêt du compteur                          | Implémenté         |
| Comparaison RTCNT/RTCOR                    | Implémentée        |
| Interruption de rafraîchissement           | Implémentée        |
| Conservation de phase au reset manuel      | Implémentée        |
| Sauvegarde du résidu                       | Implémentée        |
| Changement de CKS                          | **Défaut restant** |
| Transactions physiques de rafraîchissement | Absentes           |

Les 20 contrôles réussis sont documentés dans le dépôt.

Codex a également correctement identifié une erreur dans ma précédente proposition : **les huit bits de&#x20;**`SignalPinsOffset`**&#x20;sont utilisés**, notamment par le SCI. Il ne faut donc surtout pas appliquer le masque `0xf0` que j'avais proposé.

## **2. BSC — Changement de CKS avec résidu non nul**

J'ai vérifié les sections 7.2.5, 7.2.6, 7.6.6 et 7.7.5 du manuel Hitachi.

Le manuel confirme que RTCNT reprend son comptage à partir de sa valeur courante lorsque l'horloge est sélectionnée. Cependant, il ne précise pas le comportement de la phase interne du diviseur lors d'un changement de CKS.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://retrocdn.net\&sz=32)

retrocdn.net+2



Le défaut informatique, lui, est certain : si le résidu vaut 100 cycles et que le nouveau diviseur vaut 4, le résidu devient incompatible avec le nouveau diviseur. Cela peut fausser le compteur et provoquer une échéance invalide.

### **Décision**

Remettre le résidu à zéro uniquement lors d'un changement effectif de CKS, sans modifier RTCNT.

C'est une **hypothèse d'émulation explicite**, à confirmer sur matériel réel, mais elle évite de comptabiliser rétroactivement des cycles sous une nouvelle fréquence.

### **Code de remplacement**

**Fichier :** `Services/BSC/Sh7095.BSC.Register.cs`

Remplacer le traitement de RTCSR dans `WriteBscRegister()` :

```
case 0xfffffff0:
{
    uint previous = Io32(offset);
    uint match = previous & 0x80;

    if (_refreshCompareRead && (data & 0x80) == 0)
    {
        match = 0;
        _refreshCompareRead = false;
    }

    uint next = match | (data & 0x78);

    if (((previous ^ next) & 0x38) != 0)
        _refreshRemainder = 0;

    data = next;
    break;
}
```

La synchronisation préalable à l'écriture doit être conservée.

### **Tests supplémentaires**

| Changement                 | Résultat            |
| -------------------------- | ------------------- |
| CLK/4096 → CLK/4           | Résidu remis à zéro |
| CLK/4 → CLK/4096           | Résidu remis à zéro |
| Arrêt → activation         | Nouvelle phase      |
| Activation → arrêt         | Résidu nul          |
| Modification CMIE seule    | Phase conservée     |
| Effacement CMF seul        | Phase conservée     |
| Réécriture du même CKS     | Phase conservée     |
| Save/Load après changement | Contexte valide     |

Dans `CanLoadRefreshState()`, imposer également un résidu nul lorsque CKS vaut zéro.

## **3. BSC — Optimisation du compteur inactif**

**Fichier :** `Services/BSC/Sh7095.BSC.Refresh.cs`

Remplacer la propriété `RefreshDivisor` par :

```
private int RefreshDivisor =>
    GetRefreshDivisor(_io[C.RefreshControlRegister]);

[MethodImpl(MethodImplOptions.AggressiveInlining)]
private static int GetRefreshDivisor(byte control)
{
    return ((control >> 3) & 7) switch
    {
        0 => 0,
        1 => 4,
        2 => 16,
        3 => 64,
        4 => 256,
        5 => 1024,
        6 => 2048,
        _ => 4096
    };
}
```

Cela permet de mutualiser le décodage entre le fonctionnement normal et la validation du contexte.

Remplacer `CanLoadRefreshState()` par :

```
private static bool CanLoadRefreshState(
    ReadOnlySpan<byte> data)
{
    int remainder =
        System.Buffers.Binary.BinaryPrimitives
            .ReadUInt16LittleEndian(
                data[C.RefreshRemainderOffset..]);

    int divisor = GetRefreshDivisor(
        data[140 + C.RefreshControlRegister]);

    return divisor == 0
        ? remainder == 0
        : remainder < divisor;
}
```

Le compilateur pourra également spécialiser plus facilement les chemins actifs et inactifs.

## **4. BSC — Demande de rafraîchissement matériel manquante**

Le manuel, section 7.2.7, précise que la comparaison RTCNT/RTCOR déclenche deux mécanismes indépendants :

- Le flag CMF, responsable de l'interruption.
- Une demande de rafraîchissement mémoire lorsque RFSH est activé.

Cette demande reste active jusqu'à son traitement. Effacer CMF ne doit pas annuler la demande de rafraîchissement.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://retrocdn.net\&sz=32)

retrocdn.net+1



**Créer :** `Services/BSC/Sh7095.BSC.Request.cs`

```
namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool _refreshPending;

    public bool RefreshPending => _refreshPending;

    private bool AutomaticRefreshEnabled =>
        _busSlave != true &&
        (_io[0x1ef] & 0x0c) == 0x08;

    private void RequestMemoryRefresh()
    {
        if (AutomaticRefreshEnabled)
            _refreshPending = true;
    }
}
```

Dans `AdvanceRefreshTimer()`, après le positionnement de CMF :

```
RequestMemoryRefresh();
```

Ce nouvel état doit être sauvegardé dans le contexte et réinitialisé lors d'une mise sous tension.

**Attention :** cela implémente la demande, pas encore son exécution physique sur le bus. Le raccordement complet devra respecter les transactions en cours, les cycles DRAM/SDRAM et le mode self-refresh. Il ne faut pas simuler un rafraîchissement instantané.

## **5. Reset — Attention à l'ordre de synchronisation BSC**

**Fichier :** `Services/Timing/Sh7095.Timing.Synchronize.cs`

Actuellement :

```
AdvanceFreeRunningTimer(cycles);

if (generation != _signalGeneration)
    return;

AdvanceWatchdog(cycles);

if (generation != _signalGeneration)
    return;

AdvanceRefreshTimer(cycles);
```

Si un callback FRT ou WDT déclenche un reset manuel, le compteur BSC perd les cycles de cet intervalle : `_peripheralTicks` a déjà été mis à jour.

Déplacer :

```
AdvanceRefreshTimer(cycles);
```

Avant :

```
AdvanceFreeRunningTimer(cycles);
```

Tant que le BSC ne génère pas lui-même de callbacks réentrants, cela garantit que son compteur est matérialisé avant un éventuel reset manuel.

Ajouter un test de reset manuel depuis un callback FRT et WDT, avec un compteur BSC actif et une phase non nulle.

## **6. WDT — Correction précédente toujours non réalisée**

Le code de `HandleWatchdogOverflow()` fourni dans la précédente revue reste à appliquer.

Il faut ensuite implémenter RSTCSR, WOVF, RSTE et RSTS conformément aux sections 12.2.3 et 12.2.4 du manuel.

## **7. Corrections précédentes à conserver**

| Correction                                | Décision                    |
| ----------------------------------------- | --------------------------- |
| Rejet des cycles négatifs                 | À appliquer                 |
| Validation des échéances restaurées       | À appliquer si non couverte |
| Masque `0xf0` sur SignalPinsOffset        | **À abandonner**            |
| Optimisation du BSC inactif               | À mesurer                   |
| Reset du compteur WDT lors du débordement | À appliquer                 |
| Optimisations générales SH-2              | Hors périmètre              |

## **Verdict**

Le commit corrige correctement les vecteurs de reset et ajoute une première implémentation fonctionnelle du compteur BSC.

Les nouveaux défauts prioritaires sont **le changement de CKS et la perte potentielle de cycles BSC lors d'un reset réentrant**.

Les recherches ont permis de confirmer les règles du rafraîchissement et les bits RFSH/RMODE. En revanche, je n'ai toujours pas pu ouvrir le PDF intégral ni vérifier suffisamment les séquences physiques du bus et RSTCSR pour fournir leur implémentation complète sans approximation.

Les codes ci-dessus n'ont pas été compilés ni testés. Aucun fichier du dépôt n'a été modifié.
## Exécution dans l’ordre

- [x] 2 — Changement CKS
  - [x] Modifier `Services/BSC/Sh7095.BSC.Register.cs` : appliquer le remplacement RTCSR fourni, sans modifier RTCNT.
  - [x] Modifier le test Shared existant : sept transitions/écritures, contexte valide et rejet du résidu arrêté ; consigner les résultats ici.
- [x] 3 — BSC inactif et décodage partagé
  - [x] Créer temporairement `artifacts/sh7095-cache/RefreshBench.cs`, sauvegarder puis modifier `Program.cs` : référence active/inactive Debug/Release, témoins et protocole A/B/B/A.
  - [x] Modifier `Services/BSC/Sh7095.BSC.Refresh.cs` : helper GetRefreshDivisor partagé, validation arrêt=résidu nul et gardes CKS préalables ; mesurer les mêmes chemins après et consigner les résultats.
- [x] 4 — Demande de rafraîchissement
  - [x] Créer `Services/BSC/Sh7095.BSC.Request.cs` selon le code fourni ; modifier `.Refresh.cs`, `.Reset.cs`, les fichiers Context et la validation : demande persistante indépendante de CMF, contexte conservé à 6208 octets par utilisation d’un bit libre de l’octet des flags BSC.
  - [x] Modifier Shared : modes maître/esclave, RFSH/RMODE, effacement CMF indépendant, reset manuel/power-on et restauration de la demande.
- [x] 5 — Reset réentrant
  - [x] Modifier `Services/Timing/Sh7095.Timing.Synchronize.cs` pour avancer le BSC avant FRT/WDT ; modifier les contrôles Shared/FRT existants : phase non nulle conservée après reset manuel en callback.
- [ ] 6 — WDT
  - [x] Créer `Services/WDT/Sh7095.WDT.Overflow.cs`, modifier `.Timing.cs` : remise à zéro compteur/contrôle/résidu et impulsion existante.
  - [x] Modifier les fichiers WDT/Register/Memory/Reset/Context : RSTCSR protégé, WOVF, RSTE/RSTS selon 12.2.3–12.2.4, acquittement sauvegardé dans un bit libre ; compléter les tests FRT existants. Ne pas inventer le séquencement du reset interne de 512 cycles.
  - [ ] Modifier `Constants/Sh7095.Context.Constants.cs` et les fichiers Context pour sauvegarder l’échéance du reset interne dans le format à confirmer par l’utilisateur (question 6216 octets posée, aucune extension appliquée).
  - [ ] Créer `Services/WDT/Sh7095.WDT.Reset.cs` et modifier les raccordements Reset/Timing/Execute strictement nécessaires : reset interne de 512 cycles, sélection RSTS et conservation RSTCSR selon le manuel ; compléter les tests FRT existants. Cette action est explicitement demandée par le dernier message utilisateur et n’est pas encore réalisée.
- [ ] 7 — Corrections conservées
  - [ ] Modifier `Services/Timing/Sh7095.Timing.cs` : rejet préalable des cycles négatifs, consommation/reprogrammation des échéances à l’instant courant sans boucle infinie ; compléter Shared.
  - [ ] Modifier Context/SCI.State pour partager IsValidDeadline et compléter Shared : rejets avant mutation, échéances WDT/SCI et huit bits de broches préservés.
- [ ] Validation et nettoyage
  - [ ] Modifier ce document avec les contrôles ciblés Debug/Release, résultats avant/après et réserves matérielles.
  - [ ] Restaurer `artifacts/sh7095-cache/Program.cs`, supprimer `RefreshBench.cs` et la sauvegarde, conserver les journaux de mesures ; vérifier le diff final sans campagne générale.


## Résultats acquis et état d’avancement

### CKS et demandes BSC

Les sept contrôles CKS passent en Debug (110 ms). La remise à zéro du résidu lors du changement de CKS est l’hypothèse explicitement autorisée par cet audit ; RTCNT n’est pas remis à zéro. GetRefreshDivisor est partagé avec CanLoadRefreshState, qui exige un résidu nul à l’arrêt. Les 13 contrôles ciblés Debug (138 ms) couvrent également le rejet de cette incohérence et les demandes de rafraîchissement.

La demande est mémorisée dans le bit 1 de l’octet BSC du contexte (6145), le bit 0 restant le latch de lecture CMF. Taille conservée à 6208 octets. Power-on l’efface, Manual et Save/Load la conservent. CMF, CMIE et demande matérielle restent indépendants. Maître + RFSH=1/RMODE=0 génère la demande ; esclave, arrêt RFSH et self-refresh ne génèrent pas cette demande automatique. Aucun acquittement ni cycle DRAM/SDRAM artificiel ajouté.

### Mesures du point 3

Banc temporaire de méthodes BSC seules, aucune machine ni FPS : chauffe 100000 appels, 7 tours témoin/mesure/mesure/témoin, un million d’appels par branche, TieredCompilation désactivée. Les valeurs ci-dessous sont min/médiane/max en ns/appel ; les témoins et différentiels appariés restent dans les journaux. La première version avait ajouté un appel propriété→helper en Debug ; supprimé en appelant directement le helper partagé. Le deuxième contrôle redondant divisor==0 et la seconde lecture RTCSR ont également été retirés derrière la garde CKS.

| Build / chemin | Avant | Après garde (inactif) ou retrait des appels redondants (actif) | Écart des médianes |
|---|---:|---:|---:|
| Debug / inactive advance | 6.138/6.720/10.025 | 3.341/3.362/4.689 | -49.97 % |
| Debug / inactive deadline | 6.604/7.993/12.247 | 4.271/4.472/8.831 | -44.05 % |
| Debug / active advance | 7.532/9.731/37.935 | 8.688/10.587/12.749 | +8.80 % |
| Debug / active deadline | 20.887/21.851/24.786 | 22.987/25.395/51.255 | +16.22 % |
| Release / inactive advance | 3.451/3.779/5.239 | 1.952/1.985/4.210 | -47.47 % |
| Release / inactive deadline | 3.666/3.974/6.764 | 1.947/1.967/4.342 | -50.50 % |
| Release / active advance | 5.613/5.825/8.026 | 5.401/5.443/6.041 | -6.56 % |
| Release / active deadline | 4.101/4.268/5.224 | 2.820/3.092/3.509 | -27.55 % |

Les empreintes complètes sont identiques avant/après chaque chemin au stade de cette optimisation : inactif 490F5777549AA8C6A206CA94E1F8D9AB743DE4ACC2B8337C42C66F15B448028D ; progression active 4699B03B2309F787B93FEA34F34D226121FECAE2AF2E3A59AA56DBC18CE6C0A9 ; échéance active 375E573C399915C0917C3EDD51D212FA94C0F38D7523033A0EE1BF86923322FA. Mesures effectuées avant les corrections fonctionnelles WDT suivantes.

Le bénéfice est établi sur l’inactif et les médianes actives Release baissent. Les médianes actives Debug restent plus élevées avec plages recouvrantes : ne pas présenter cette version comme un gain actif Debug ou une absence de surcoût démontrée. Pas de nouvelle optimisation hors périmètre ni de benchmark machine. Journaux conservés : refresh-before-*, refresh-after-*, refresh-active-final-* (étape intermédiaire) et refresh-active-trimmed-*.

### Reset depuis callbacks

Le BSC avance maintenant avant le FRT et le WDT. Deux contrôles ciblés passent en Debug (105 ms) ; ils ont ensuite été renforcés sur demande utilisateur et repassés parmi les cinq contrôles WDT/reset (126 ms). Chacun démarre avec CMF positionné, demande pendante et RTCNT connu, puis déclenche un reset manuel dans le callback. RTCNT, résidu non nul, échéance absolue, demande et CMF restent identiques ; l’incrément suivant arrive à sa date initiale, sans perte ni double comptage.

### WDT et registres de reset

HandleWatchdogOverflow remet WTCSR à 18, WTCNT et le résidu à zéro, puis génère l’impulsion existante de 128 cycles. WOVF est positionné en mode watchdog uniquement. RSTCSR est initialisé à 1F, bits réservés à 1, WOVF acquitté par lecture puis écriture A500, RSTE/RSTS écrits par la clé 5A sans toucher WOVF. Byte/longword ne contournent pas la protection word. Le latch de lecture WOVF utilise le bit 1 de l’octet des flags WDT (6146), le bit 0 restant celui de WTCSR.

16/16 contrôles ciblés Release passent (145 ms), comprenant les huit diviseurs/pulses WDT préexistants, les resets en callback, les nouveaux registres protégés, l’acquittement après restauration et l’absence de WOVF en mode intervalle. Les cinq nouveaux contrôles renforcés passent en Debug (126 ms).

**Le reset interne de 512 cycles n’est pas encore implémenté.** La question sur le stockage de son échéance et une nouvelle version 6216 octets est en attente ; aucun changement de format non autorisé. RSTE/RSTS sont actuellement mémorisés, mais ne constituent donc pas encore un moteur de reset interne complet. Les corrections Timing/validation restantes du point 7 restent à appliquer dans l’ordre. Le lot complet n’est pas terminé et n’est pas commité.

- [x] Nettoyer immédiatement les instruments de mesure terminés pendant l’attente de cette décision
  - [x] Restaurer `artifacts/sh7095-cache/Program.cs` depuis `Program.before-refresh.txt`, puis supprimer cette sauvegarde et `RefreshBench.cs` ; conserver les résultats et journaux.
