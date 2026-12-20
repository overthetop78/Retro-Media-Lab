# Saturn — corrections et pistes

## Reference NiGHTS

Reutilisation du projet Saturn.Input.Games existant, avec une branche CLI fps-reference propre a Saturn. Sequence calibree Saturn.Nights.Fps.Reference.Commands.json : 2731 trames de demarrage, issue de la reference originale et du recalage SMPC documente, backup initial de 65536 octets, BIOS EUR original AppData. Le point de depart courant est controle par EAEC753A1A42C75C7D0EFB27682AB97DC815C850280D1F374267F68CE51E1AB3 ; les empreintes des scenarios historiques sont conservees ci-dessous. SupportsSaveStates reste false ; aucun mecanisme partiel de sauvegarde machine n est ajoute.

La preparation est interpretee dans les six cas, puis le banc selectionne les deux SH2, le M68000 sonore, le DSP SCU et le DSP SCSP selon le mode. CD HLE selon la reference : le SH1 physique n est pas utilise. Les diagnostics sont lus uniquement hors boucle ; un DSP inactif est signale sans pretendre avoir execute du code natif. Chauffe neutre 10 s puis 30 s, mouvements analogiques droite/gauche a 40 % selon le motif calibre documente du SMPC. Finally libere le coeur et ses composants.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 16,513 | 1,512 |
| DebugOptimized | 134,087 | 7,131 |
| Release | 132,018 | 7,459 |

## Contrats IR incoherents identifies avant mesure native

La lecture des consommateurs Saturn retrouve les deux causes deja confirmees sur MegaDrive/32X : frontend entier sans etat flottant mais Builder observable par defaut ; compte de decalage I64 au lieu de I32. Ce sont des constats statiques ici, pas des echecs Saturn presentes comme executes. Aucun controle du moteur commun ni algorithme invite ne doit etre retire.

Fichier `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.IR.Builder.cs`, puis fichier `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Builder.cs` :
Avant, dans chaque constructeur :
```csharp
_b = new J.Builder(key, layout.StateBytes);
```
Apres, dans chaque constructeur :
```csharp
_b = new J.Builder(key, layout.StateBytes, floatingStatusObservable: false);
```
Les deux frontends declarent deja UsesGuestFloatingEnvironment=false. Le SH2 et le 68000 sonore n ont pas de FPU.

Dans `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Constants/Sh2.Jit.Constants.cs`, ajouter apres RegisterBytes :
```csharp
internal const uint RegisterBits = sizeof(uint) * 8;
```
Dans `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.IR.System.cs` :
Avant :
```csharp
private J.Value High32(J.Value value)
    => Low32(_b.Binary(J.IrOp.ShiftRight, value, _b.Constant(32UL), J.IrType.I64));
```
Apres :
```csharp
private J.Value High32(J.Value value)
    => Low32(_b.Binary(J.IrOp.ShiftRight, value, U(N.RegisterBits), J.IrType.I64));
```
La donnee reste I64 et le compte vaut toujours 32. Le validateur impose I32 pour ce compte. Les frontends DSP SCU et SCSP construisent deja leurs blocs avec floatingStatusObservable=false et ne necessitent pas cette correction.

## Rejeu historique a confronter au code courant

Prepare arrive au bout des 2790 trames mais l empreinte video historique n est pas reproduite. Aucun FPS valide pour Saturn a ce stade. Le banc recoit la configuration et le BIOS du manifeste ; les options CPU/DSP sont explicitement interpretees pour la preparation et le backup initial est repris. Ajouter une capture de divergence et les deux empreintes dans l exception du banc avant tout diagnostic materiel. Aucun firmware ni coeur modifie pour forcer le hash.

L image historique Gameplay.png reproduit exactement le hash brut A0488E... lorsqu elle est reconstruite en BGRX avec X=0 : la difference actuelle n est donc pas un octet alpha ignore. Les pixels RGB ne different que dans le rectangle x=153..185, y=104..128 ; decor, joueur et interface sont identiques, seule une petite animation differe. Le manifeste historique date du 12/12/2026, avant le commit SMPC/CheckIdle 5d5389d36 du 15/12 ; le code courant est base sur 36107b1f9 du 18/12. Cette chronologie ne prouve pas a elle seule la cause precise, mais interdit de traiter l ancien hash comme l oracle d un code inchange.

La suite reste un diagnostic de banc : Prepare enregistre un candidat separe avec hash brut, etats initiaux et horloge RTC initiale, sans publier de FPS si la reference historique differe. L ancien manifeste et son hash ne sont pas modifies. Un nouveau manifeste de reference ne sera retenu qu apres inspection de la meme scene et confirmation de sa reproductibilite sur le code courant. Aucune temporisation ni horloge du coeur n est modifiee pour obtenir un hash voulu.

## Reprise du scenario calibre deja valide apres correction SMPC

La solution est deja documentee dans `docs/chips/Controllers/Hitachi/SMPC/Smpc.Organization.Validation.md`, sections Recalage du scenario NiGHTS et NiGHTS calibre : le retard CKCHG352 de 100 ms impose cinq images PAL supplementaires avant le deuxieme Start. La reference du 12/12 precede ce correctif. Aucune nouvelle hypothese RTC ni modification d horloge n est retenue.

Reutiliser exactement les 18 premieres commandes, remplacer la pause de 300 par 305 images, ajouter 240 images neutres puis les 50 images neutres qui aboutissent au point de cadrage historiquement valide : 2731 trames au total. Empreinte de ce point deja documentee identique en Debug/Release corriges : 753BF77453764B81BF0A3C48E1E21F6CB6F62FD7612F40CD6AA8DD6C1EDC9917. Un manifeste separe `References/Saturn.Nights.Fps.Reference.Commands.json` reprend ce scenario, le hash historique du scenario original restant conserve dans ses metadonnees. Ce n est pas le remplacement d un attendu pour masquer un echec : l oracle du scenario calibre provient de la validation preexistante, pas du candidat observe aujourd hui.

Pendant la mesure, reprendre le motif calibre documente : axe X +40 % sur les phases 40..51, -40 % sur 70..81, neutre sinon sur un cycle de 120 trames ; aucun saut ajoute. Les 10 s de chauffe native/interpretee et 30 s de mesure restent distinctes de la preparation commune interpretee. Le jeu, le BIOS et les delais de production sont inchanges.

## Critere de reference FPS courante

Le recalage documente reproduit le cadrage Spring Valley mais donne aujourd hui EAEC753A1A42C75C7D0EFB27682AB97DC815C850280D1F374267F68CE51E1AB3, au lieu du hash historique 753BF... Le document SMPC precise explicitement que les scenes avant/apres sont equivalentes, sans identite pixel imposee entre versions. Imposer ce dernier hash au code du 18/12 etait donc un critere de banc supplementaire, pas une exigence de fidelite deja etablie. La capture actuelle montre la partie, le decor, le joueur et le cadrage attendus ; aucun blocage de demarrage ni corruption visible n est constate.

La cause precise du changement de phase des elements animes n est pas isolee ; elle reste une piste et n est pas attribuee arbitrairement a la RTC ou au dynarec. Les hashes A0488E... et 753BF... restent conserves dans les references historiques et le nouveau manifeste. Ajouter CurrentVideoSha256=EAEC753A... a ce manifeste de campagne, avec la base Git courante, pour verifier strictement le meme depart des six passages actuels. Aucun attendu de test permanent ni reference historique n est remplace. Les empreintes CPU seront comparees entre les six passages et la difference historique restera explicite. Cette campagne ne constitue pas un audit de regression pixel a pixel entre ces versions.

Le candidat diagnostique de 2790 trames est abandonne ; sa scene et son hash 472D4106... sont conserves dans ce compte rendu uniquement. La campagne utilise les 2731 trames calibrees, et son image initiale observee EAEC753A... Le fichier Candidate temporaire et son ecriture sont retires ; aucune horloge n a ete modifiee.

Premier passage courant valide : Release interpreteur 132,018 FPS, 3961 trames en 30,003 s, cinq compteurs natifs nuls. Video initiale EAEC753A... reproduite ; CPU combines 665AAB863B5694FB73E6D9604BA9DB9D4264BEA78C465222F950BF978375F1F5. Le hash de commandes de campagne est 4A6115B56777B3D546AED2C43B425377B167A7E76EB8A2998BC54FDA320DB30D. Ces FPS a duree reelle ne sont pas compares comme un gain causal aux anciennes fenetres de 200 images.

Release dynarec : 7,459 FPS, 224 trames en 30,032 s. Etats initiaux CPU/video identiques au passage interprete ; compteurs natifs SH2 maitre 31 242 846, esclave 95 156 494, 68000 sonore 5 072 119. DSP SCU et SCSP : zero entree sur cette fenetre, donc aucune execution native DSP revendiquee. Les selecteurs sont positionnes mais leur seule valeur n est pas une preuve d activite.

La capture finale Release interpreteur atteint une sequence cinematographique alors que le debit natif fait progresser beaucoup moins de temps invite. Les 10 s et 30 s reels demandes ne conservent donc pas une charge invitee identique sur toute la fenetre. Ces references numeriques sont conservables pour ce protocole, mais ne permettent pas de quantifier un cout causal du dynarec sur une scene stationnaire ni un gain de version. Les captures finales sont conservees pour rendre cette limite visible.


## Bilan de la matrice courante

Six passages termines sans erreur : meme scene courante, memes etats initiaux SH2, 68000 sonore, SCU et DSP SCSP ; memes commandes, BIOS et backup. Les empreintes des trois DLL conservees concordent avec les resultats. Trois CPU actifs en natif, deux DSP inactifs sur les trois fenetres natives. SupportsSaveStates demeure false ; aucun contexte Saturn partiel cree. La source et la capture historiques ne sont pas remplacees. Les anciens echecs Prepare concernent les hashes historiques, pas un echec de demarrage.

Pistes : granularite SH2 et C68k, synchronisations et helpers. En Release natif, 31 242 846 entrees maitre, 95 156 494 esclave et 5 072 119 sonores pour 224 trames ; ces compteurs ne mesurent pas les callbacks. Les corrections de types IR/contrats ont permis l execution des chemins natifs ; elles ne constituent pas une optimisation mesuree avant/apres. Le faible debit natif reste explicite, sans le masquer par un repli interprete.

Limites conservees : charge hote non maitrisee ; progression libre du jeu pendant les durees reelles, cinematographique atteinte sur le passage Release interprete. Les images initiales identiques ne prouvent pas une charge identique pendant toute la mesure ni une fidelite exhaustive des instructions natives. Les captures finales montrent la progression ; aucun gain causal de version revendique. Builds et references conserves.

## Vue CPU absente du chargement rapide

Fichier : `Saturn.Machine.cs`, méthode `QuickLoadGame`. Le symbole `registers` n’était pas déclaré dans cette méthode. Les deux écritures finales utilisent directement l’API publique du SH7095 maître ; les valeurs PC et SP sont conservées.

Ancien code :

```csharp
        registers.PC = 0x06002E00;
        registers[15] = CdBlock.GetMasterStackAddress();
```

Nouveau code :

```csharp
        _master.ProgramCounter = 0x06002E00;
        _master[15] = CdBlock.GetMasterStackAddress();
```

Correction appliquée aux sources, sans compilation ni exécution.


## Contrat public du mode mémoire SH7095

`Sh7095MemoryMode` était déjà un paramètre public de configuration du CPU, et non un enum d'état interne. Son fichier est déplacé de `CPU/Hitachi/SH7095/Enums/Sh7095.Memory.Mode.cs` vers `CPU/Hitachi/SH7095/Contracts/Sh7095.Memory.Mode.cs` pour rendre cette frontière explicite. Les deux valeurs, le type et les traitements mémoire sont conservés.

Ancien fichier :
```csharp
namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

/// <summary>Host memory policy; not a hardware variant or part of the chip context.</summary>
public enum Sh7095MemoryMode { Cached, DirectMapped }
```

Nouveau fichier :
```csharp
namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;

/// <summary>Host memory policy; not a hardware variant or part of the chip context.</summary>
public enum Sh7095MemoryMode { Cached, DirectMapped }
```

Dans `Saturn.Machine.cs`, l'import est remplacé :
```csharp
// Ancien
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
// Nouveau
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;
```

Les dix partials SH7095 utilisant ce type ajoutent l'import Contracts et gardent leurs enums internes lorsqu'ils en ont besoin. Les trois fixtures existantes suivent ce contrat public. Aucun comportement, algorithme, format d'état ni valeur de configuration ne change. Aucune compilation ni exécution effectuée.


## Pourquoi le source du banc FPS Saturn doit-il encore être raccordé ?

Le fichier existant `artifacts/Tests_Machines/Sega/Saturn/Benchmarks/Saturn.Fps.Reference.cs` décrit encore l'ancienne composition Saturn : casts vers `Sh2Core`, CPU sonore recherché dans SCSP, propriétés `UseSoundCpuDynarec` attribuées à SCSP, et diagnostics obtenus via `_engine.GetDiagnostics()`. Ces accès ne correspondent plus aux propriétaires et au runtime actuels. Ce constat est obtenu par lecture du source, sans exécuter le banc.

Corrections à effectuer lors de sa reprise :

- Utiliser les instances publiques SH7095 et leur API de contexte pour les empreintes des deux CPU. Identifier le schéma de l'empreinte pour ne pas comparer silencieusement les anciens états JSON du cœur retiré à un nouvel encodage.
- Atteindre le CPU sonore par le propriétaire `SaturnScspHost` de la machine ; SCSP conserve seulement son DSP intégré et son API matérielle.
- Router les changements de mode et les captures sur les propriétaires effectifs lorsque des workers sont actifs.
- Remplacer la collecte des entrées natives de l'ancien moteur par une collecte réellement prise en charge. Le nouveau moteur ne fournit pas `_engine.GetDiagnostics()` ; ni des cycles CPU généraux ni le nombre de blocs compilés ne prouvent le nombre d'entrées natives. Ne pas supprimer le contrôle d'activité native ni inventer un compteur pour faire passer le banc.

Les builds, sources et résultats de référence conservés ne sont pas exécutés, reconstruits ou supprimés par ce constat. Les sources sous `Temporary/Scu.Reference` restent une copie historique de l'ancien montage ; elles ne sont pas un consommateur de production du code courant.
