# BBC Master Compact — constats et pistes

## Initialisation du scénario

ROM Compact 5.10 originales lues dans AppData ; ADFS banque 13, BASIC banque 14, Utilities banque 15. Le premier démarrage affiche « Options reset / Press break to continue » après initialisation de l'EEPROM. La recette du banc doit donc envoyer le reset demandé avant les commandes ADFS. Aucune modification du firmware ni du code d'émulation.

Fichier : `artifacts/Tests_Machines/Acorn/BBC Master Compact/Benchmarks/Bbc.Master.Compact.Fps.Reference.cs`.

### Code remplacé
```csharp
            Frames(machine, 300);
            Type(machine, "*ADFS\r*DIR $.WELCOME.GAMES.ARCADE\rCHAIN \"ATTACK\"\r");
```

### Nouveau code
```csharp
            Frames(machine, 300);
            machine.Reset(false);
            Frames(machine, 300);
            Type(machine, "*ADFS\r*DIR $.WELCOME.GAMES.ARCADE\rCHAIN \"ATTACK\"\r");
```

La sauvegarde complète du Compact n'est actuellement pas exposée (StateType nul) ; la campagne réutilise le même démarrage et les mêmes entrées, selon la méthode du référentiel. Piste distincte : contexte Compact comprenant EEPROM et joystick, sans activer de sauvegarde partielle.

## Entrée dans le jeu

La page de commandes Aqua Attack demande explicitement Espace. Le banc envoyait Retour (tir), ce qui laissait la page de commandes affichée.

### Code remplacé dans le même banc
```csharp
Press(machine, EmulationKey.Return, 4); Frames(machine, 60);
```

### Nouveau code
```csharp
Press(machine, EmulationKey.Space, 4); Frames(machine, 60);
```

## Validation du chargement et mesures

La capture confirme l'entrée dans le jeu : scène sous-marine, score et sprites. Disque Welcome local déjà présent dans les références b2, ouvert en lecture seule par MediaEngine, ADFS 640 Kio. Le scénario et ses commandes sont inscrits au référentiel avant mesure. Aucune correction de puce ou de machine pour ce lancement.

Chauffe 10 s puis mesure 30 s, frames CRTC. Base Git 36107b1f9 + worktree, charge hôte non isolée ; empreintes ROM, disque, CPU et vidéo initiale dans chaque JSON.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 46,704 | 10,094 |
| DebugOptimized | 291,528 | 79,756 |
| Release | 296,008 | 80,129 |

## Contrôle final et pistes

Les six passages retrouvent les mêmes empreintes initiales CPU et vidéo, avec les mêmes ROM et le même disque. Les trois modes interprétés totalisent zéro entrée native. Debug dynarec : 15698 entrées ; DebugOptimized : 44268 ; Release : 44188. Les DLL correspondent aux empreintes publiées. Builds et captures conservés.

La lenteur du dynarec est confirmée sur ce scénario. Pistes pour son audit : coût des callbacks et synchronisations, granularité des blocs, invalidation/recompilation et interactions avec les échéances machine. Le banc n'isole pas ces contributions ni la charge hôte. Aucun changement de production n'a été nécessaire ; les deux ajustements de recette ci-dessus concernent uniquement le banc. Cette campagne ne constitue pas une validation exhaustive du jeu ou du PCM.
