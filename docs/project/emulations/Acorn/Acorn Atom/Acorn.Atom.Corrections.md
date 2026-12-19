# Acorn Atom — constats et pistes

## Préparation du scénario

Jeu local : Galaxians (Aardvark, 1982), image DSK marquée 12K. Le catalogue contient GALAXI, 5120 octets, chargement 2800 et exécution 3606. Le programme entre dans les 5 Kio de RAM texte du montage existant ; aucune extension non prise en charge n'est ajoutée.

Montage du catalogue : 6502 1 MHz, Intel 8255, VIA 6522, MC6847 de base, RAM CPU 1 Kio, texte 5 Kio et vidéo 6 Kio. Disc Pack existant pour ce média : ROM DOS, 8271 et ses 3 Kio de RAM raccordée. ROM originales `Acorn Atom BASIC OS.bin`, `MC6847.bin`, `Acorn Atom DOS.bin` lues dans AppData. La carte couleur 50 Hz n'est pas ajoutée ; les frames sont celles du MC6847 de base.

Le lancement par les commandes invitées *DOS et *RUN GALAXI reste à vérifier visuellement avant la mesure. L'image originale est ouverte en lecture seule par MediaEngine. Aucun patch de firmware, jeu ou RAM depuis l'hôte.

## Commandes non executees dans le premier banc

La capture montre les caracteres sur une meme ligne. Avant attribution au clavier, la preparation essaie des pressions de 6 champs (12 pour Retour), puis un relachement de 6 champs. Ce sont les durees des entrees du banc, pas des timings materiels.

Fichier : `artifacts/Tests_Machines/Acorn/Acorn Atom/Benchmarks/Acorn.Atom.Fps.Reference.cs`.

### Ancien code
```csharp
Frames(machine, 3); machine.SetInput(EmulationInputSnapshot.Empty); Frames(machine, 3);
```

### Nouveau code a verifier
```csharp
Frames(machine, character == '\r' ? 12 : 6);
machine.SetInput(EmulationInputSnapshot.Empty);
Frames(machine, 6);
```

## Presentation du jeu atteinte

La frappe plus lente permet l'execution des commandes : l'ecran affiche WE ARE THE GALAXIANS et le score. Cette correction concerne uniquement la recette du banc. Le banc essaie ensuite la touche 1 pour atteindre une partie ; aucun FPS de l'ecran initial n'est encore publie.

### Code remplace
```csharp
Type(machine, "*DOS\r*RUN GALAXI\r"); Frames(machine, 600);
```

### Nouveau code a verifier
```csharp
Type(machine, "*DOS\r*RUN GALAXI\r"); Frames(machine, 600);
Press(machine, EmulationKey.D1, 6); Frames(machine, 120);
```

## Selection du joueur dans le code original

La touche 1 laisse la presentation continuer. Lecture du jeu original : la routine 2CB7 appelle le scanner clavier ROM FE71 et compare le code retourne a 21 (demarrage un joueur) ou 22 (deux joueurs). Le scanner et la matrice Atom existante associent ces codes aux touches A et B. Le banc remplace donc l'essai 1 par A. Aucun octet du jeu ou de la ROM n'est modifie.

### Code remplace
```csharp
Press(machine, EmulationKey.D1, 6); Frames(machine, 120);
```

### Nouveau code
```csharp
Press(machine, EmulationKey.A, 6); Frames(machine, 120);
```

## Attente apres selection

A quitte bien la presentation et efface le terrain, mais les sprites ne sont pas encore visibles apres 120 champs. L'attente de preparation passe a 600 champs avant validation de la scene.

### Code remplace
```csharp
Press(machine, EmulationKey.A, 6); Frames(machine, 120);
```

### Nouveau code a verifier
```csharp
Press(machine, EmulationKey.A, 6); Frames(machine, 600);
```

## Scene validee et mesures

La capture apres A et 600 champs montre les rangees d'aliens et le vaisseau du joueur. Les commandes de chargement, la frappe plus lente et la selection A constituent la recette finale ; aucune correction de production n'a ete necessaire. Le contexte machine Atom n'est pas expose ; le meme demarrage est rejoue avant chaque passage.

Chauffe 10 s puis mesure 30 s, difference du compteur de champs MC6847. Base Git 36107b1f9 + worktree, charge hote non isolee ; empreintes ROM, disque, CPU et video initiale dans chaque JSON. Les trois builds et la capture sont conserves.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 81,351 | 10,691 |
| DebugOptimized | 890,793 | 74,253 |
| Release | 874,716 | 73,645 |

## Controle final et pistes

Six passages termines. Les empreintes initiales CPU et video concordent, ainsi que l'image disque et les ROM. Zero entree native en interpreteur ; dynarec : 10627263 entrees Debug, 74319285 DebugOptimized, 73721161 Release. Les DLL correspondent aux empreintes publiees ; builds et capture conserves.

La lenteur du dynarec est nette. Pistes : granularite des retours natifs dans le parcours Step de la machine, synchronisations et callbacks du 6502, puis invalidation/recompilation. Aucun de ces couts n'est isole par les seuls compteurs. Aucune optimisation de production appliquee. Le scenario lance une partie puis laisse Galaxians evoluer ; il ne valide pas exhaustivement tous les niveaux, commandes, transferts disque ou le PCM.
