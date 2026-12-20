# Mega-CD + 32X — corrections et pistes

## Preparation normale de Corpse Killer Europe CD 32X

Montage catalogue MegaCdThirtyTwoX PAL avec carte CD 837-8015 MCE1/LC8951 choisie explicitement. Disque original G:/Retro, BIOS CD eu_mcd1_9210.bin et trois BIOS 32X AppData, empreintes controlees selon le manifeste. Aucun contexte propre a ce modele dans les references existantes : preparation depuis le demarrage reel, par entrees manette normales. Les etapes PrepareBoot/PrepareAdvance enregistrent un contexte de preparation non declare comme partie valide tant que sa capture n est pas controlee. Le contexte des autres machines n est pas injecte.

Le banc selectionne M68000 principal, secondaire, Z80 et deux SH7095, avec compteurs distincts hors boucle. Chauffe 10 s puis 30 s apres validation de scene ; finally libere le coeur et tous les composants possedes. Corrections IR M68000/SH2 documentees dans MegaDrive et ThirtyTwoX incluses.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 9,736 | 1,159 |
| DebugOptimized | 97,810 | 6,953 |
| Release | 89,554 | 6,989 |

Preparation en cours : 600 trames depuis le BIOS, capture Boot (ecran Press START). Reprise exacte du contexte, Start maintenu 6 trames puis relache pendant 1 194 trames : logo A Digital Pictures Production. Les deux etats ont ete produits par SaveState du coeur ; aucune injection ni modification de RAM/firmware. Une nouvelle attente normale est en cours avant choix d une partie.


Scene de partie obtenue : Airstrip, ennemi devant le reticule, sante 99. Sequence complete depuis le boot : 600 trames ; Start 6 puis relache 1194 ; attente 1200 ; Start 6 puis relache 594 vers le menu ; Start 6 puis relache 594 pour Start Game ; attente 900 puis 1800 trames pour terminer Drop Zone. Contexte final produit normalement par SaveState : 37DB6122943317ACE893E80C202901B7A727FBC2AB6F3A36ED0C24685F7144DF. Le manifeste marque maintenant cette scene comme verifiee apres inspection visuelle. Le prochain Prepare doit confirmer la recapture exacte et creer la capture canonique Scene avant les mesures.

Six passages termines sans erreur : recapture, medias et empreintes initiales CPU/video communs ; empreintes des trois DLL conservees verifiees. Zero entree native en interpreteur et activite des cinq CPU en dynarec. Video F32C8620A6036B30C387278F31BF457C05DC9AA692A5568D11B16E2B4C937D1D ; CPU combines 3EB12A88E41A4D87F74C7280644877BD4E10A63E97D8EEEEEC747161BF96BE54. Le hash media couvre le CUE, pas le contenu complet des BIN.

Pistes : granularite SH2 et M68000 par corps, helpers et synchronisations ; profilage cible avant optimisation. En Release, 66 836 321 entrees SH2 maitre et 64 227 633 esclave pour 210 trames. Ce ne sont pas des nombres de callbacks. Le debut du jeu et ses sequences video fonctionnent avec le montage existant ; aucune correction specifique de production necessaire pour ce modele. Le debit natif bas est conserve comme reference, sans le masquer par un repli interprete.

Limites : charge hote non maitrisee ; progression invitee differente avec la chauffe/mesure en secondes reelles. Les empreintes initiales ne prouvent pas toute la trajectoire native ni une charge identique pendant 30 s. La faible quantite d images en Debug natif augmente la quantification temporelle. Aucun gain causal revendique ; builds et contexte conserves.


## Correction faite : pourquoi SubCycles se référence-t-il lui-même ?

Les deux déclarations ci-dessous sont présentes dans les sources de HEAD avant cette correction. Elles appartiennent à la même classe partielle Scd : l'une se référence elle-même et l'autre est le port réel du CPU secondaire. La correction conserve une seule propriété publique, reliée à ce CPU. Aucune compilation ou exécution effectuée pour cette correction source.

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.cs`.

Code supprimé :

```csharp
public int SubCycles { get => SubCycles; set => SubCycles = value; }
```

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.Cpu.Ports.cs`.

Avant :

```csharp
private int SubCycles { get => _cpu.Cycles; set => _cpu.Cycles = value; }
```

Après :

```csharp
public int SubCycles { get => _cpu.Cycles; set => _cpu.Cycles = value; }
```
