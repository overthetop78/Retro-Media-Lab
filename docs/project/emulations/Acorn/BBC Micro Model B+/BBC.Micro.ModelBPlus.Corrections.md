# BBC Micro Model B+ — constats et pistes

## Campagne de référence du 19 décembre 2026

Configuration du catalogue AcornEmu : B+ 64 Kio, RAM principale 32 Kio, shadow 20 Kio et privée 12 Kio ; 6502 NMOS 2 MHz, contrôleur WD1770 et E/S étendues. Firmware combiné MOS 2.00 + BASIC II lu directement dans AppData, banques préparées en mémoire par le service firmware existant. DFS 2.26 [1770], banques 6 et 7 selon l'assemblage du catalogue.

Préparation du scénario Elite. Les défauts seront décrits avec des pistes, sans code et sans modification de production.


## Refus initial du chargeur — résolu par le scénario compatible

### Faits observés

- Le banc Release démarre avec la configuration B+ 64 Kio du catalogue : MOS 2.00 + BASIC II, WD1770, DFS 2.26 et banques DFS 6/7.
- Après `*DISC` puis `*EXEC !BOOT`, la disquette Elite affiche : « This program is only suitable for a BBC Microcomputer », puis rend le prompt.
- La même image SSD a démarré dans les scénarios Model A et Model B.
- Aucune exception du cœur ou du banc pendant ce chargement. Le message est un refus du programme invité ; il ne démontre pas à lui seul un défaut de l'émulation.
- Aucune scène graphique de jeu n'est atteinte : **aucun FPS B+ n'est publié**, les six cellules restent non mesurées.

[Capture du refus](../../../../../artifacts/Tests_Machines/Acorn/BBC%20Micro%20Model%20B%2B/ScreenShots/Bbc.Micro.ModelBPlus.Command.bmp).

### Pistes à examiner

1. Identifier le test de compatibilité effectué par cette version du chargeur Elite : version MOS, identification du modèle, résultat des appels système ou banque ROM attendue.
2. Vérifier si cette édition d'Elite accepte le B+ sur matériel réel ou exige une édition distincte ; comparer avec une référence avant de conclure à une régression.
3. Si cette édition est compatible, confronter les réponses d'identification du firmware et la sélection des banques B+ aux attentes du chargeur ; vérifier l'assemblage par rapport au catalogue AcornEmu.
4. Selon le résultat, choisir une édition ou un autre jeu commercial compatible pour le scénario, ou traiter le défaut identifié dans un chantier de correction séparé.

Aucun contournement du chargeur, changement de modèle, patch de ROM ou modification de production appliqué. La campagne attend la résolution ou une décision de report avant les autres machines.


## Diagnostic du refus — test du chargeur original

Le contenu du SSD montre que le chargeur BASIC exécute, avant le jeu, le test suivant :

```basic
IF INKEY(-256)<>0 AND INKEY(-256)<>-1 THEN VDU26,12:PRINT "This program is only suitable for a BBC Microcomputer":END
```

Il faut vérifier la valeur réellement fournie par le B+ avant de décider si une correction de production est justifiée. Le message seul ne prouve pas une erreur du cœur.

### Diagnostic ajouté au banc de cette machine

Fichier : `artifacts/Tests_Machines/Acorn/BBC Micro Model B+/Benchmarks/Bbc.Micro.ModelBPlus.Fps.Reference.cs`.

Code à remplacer :

```csharp
            if (config == "PrepareKey")
            {
```

Nouveau code :

```csharp
            if (config == "PrepareCommand")
            {
                machine.RestoreState(JsonSerializer.Deserialize(File.ReadAllBytes(StatePath.Replace(".json", ".Candidate.json")), machine.StateType!)!);
                Type(machine, args[3] + "\r");
                Frames(machine, 30);
                Capture(machine, "Bbc.Micro.ModelBPlus.Command");
                Console.WriteLine("Command result captured.");
                return 0;
            }
            if (config == "PrepareKey")
            {
```

Ce mode charge l'état de préparation et exécute une commande BASIC par le clavier émulé, puis capture l'affichage. Il ne modifie ni le firmware, ni le logiciel invité, ni le code de production.


### Résultat de l'identification

La commande BASIC `PRINT INKEY(-256)` affiche **251** sur ce B+. Le test de cette édition 1984 refuse donc explicitement cette réponse avant tout lancement du jeu. Cela établit la raison du message ; falsifier la réponse du firmware pour satisfaire le chargeur n'est pas une correction matérielle justifiée.

### Sélection explicite du média dans le banc

Fichier : `artifacts/Tests_Machines/Acorn/BBC Micro Model B+/Benchmarks/Bbc.Micro.ModelBPlus.Fps.Reference.cs`.

La déclaration `private const string MediaPath` devient `private static string MediaPath` pour permettre une sélection explicite du média dans ce seul banc. Les résultats continuent d'enregistrer le chemin et son empreinte réellement utilisés.

Code à remplacer :

```csharp
        if (args[0] == "Snapshot") return Snapshot(args[1]);
```

Nouveau code :

```csharp
        const string mediaArgument = "--media=";
        string? selectedMedia = args.FirstOrDefault(value => value.StartsWith(mediaArgument, StringComparison.Ordinal));
        if (selectedMedia is not null) MediaPath = selectedMedia[mediaArgument.Length..];
        if (args[0] == "Snapshot") return Snapshot(args[1]);
```

Le paramètre `--media=...` permet de vérifier une édition compatible du jeu conservée dans la collection, sans modifier les images originales, le chargeur ou le firmware.


La variante `[a2]` charge une introduction, mais l'accès au jeu n'est pas encore validé. Elle n'est donc pas retenue comme édition compatible ni comme scénario FPS à ce stade. Le firmware reste strictement inchangé.


### Respect du mode de démarrage de l'autre image

La variante `[!BOOT]` porte un démarrage DFS de type RUN. Le banc initial utilisait toujours EXEC, ce qui envoie les octets de son chargeur binaire au prompt au lieu de l'exécuter. Cette différence concerne la préparation du scénario, pas le cœur de la machine.

Fichier : `artifacts/Tests_Machines/Acorn/BBC Micro Model B+/Benchmarks/Bbc.Micro.ModelBPlus.Fps.Reference.cs`.

Code à remplacer :

```csharp
            if (config == "Prepare")
            {
                Frames(machine, BootFrames);
                Type(machine, "*DISC\r*EXEC !BOOT\r");
```

Nouveau code :

```csharp
            if (config is "Prepare" or "PrepareRun")
            {
                Frames(machine, BootFrames);
                Type(machine, config == "PrepareRun" ? "*DISC\r*RUN !BOOT\r" : "*DISC\r*EXEC !BOOT\r");
```

Le mode PrepareRun utilise la commande MOS prévue par l'image ; aucune donnée du disque n'est modifiée.


## Correction du scénario appliquée et démarrage vérifié

La variante locale `Elite (1984)(Acornsoft)[!BOOT].ssd`, démarrée par `*RUN !BOOT`, atteint le jeu. Le vol, le cockpit et la vue gauche F2 ont été contrôlés par capture. Cette image est retenue pour le B+ ; les BIOS, les images de disques et le code d'émulation restent inchangés.

Fichier modifié : `artifacts/Tests_Machines/Acorn/BBC Micro Model B+/Benchmarks/Bbc.Micro.ModelBPlus.Fps.Reference.cs`.

Code à remplacer :

```csharp
    private static string MediaPath = @"G:\Retro\Ordinateurs\Acorn\Acorn BBC\Disquettes\Simple Face [SSD]\Games\Elite (1984)(Acornsoft)\Elite (1984)(Acornsoft).ssd";
```

Nouveau code :

```csharp
    private static string MediaPath = @"G:\Retro\Ordinateurs\Acorn\Acorn BBC\Disquettes\Simple Face [SSD]\Games\Elite (1984)(Acornsoft)[!BOOT]\Elite (1984)(Acornsoft)[!BOOT].ssd";
```

Code de préparation à remplacer :

```csharp
                Type(machine, config == "PrepareRun" ? "*DISC\r*RUN !BOOT\r" : "*DISC\r*EXEC !BOOT\r");
```

Nouveau code de préparation :

```csharp
                Type(machine, "*DISC\r*RUN !BOOT\r");
```

État validé conservé : `States/Bbc.Micro.ModelBPlus.Elite.json`. Capture : `ScreenShots/Bbc.Micro.ModelBPlus.Elite.Scene.F2.bmp` dans le dossier machine. Le blocage de préparation est levé ; les six mesures peuvent reprendre.

| Configuration | Interpréteur (FPS) | Dynarec (FPS) |
|---|---:|---:|
| Debug | 49,744 | 11,005 |
| DebugOptimized | 317,595 | 58,228 |
| Release | 343,505 | 56,749 |


### Débit Debug sur le scénario compatible

49,744 FPS interpréteur contre 11,005 FPS dynarec actif. Le passage natif compte 2 939 retraits de bindings. Aucun échec du cœur pendant ces deux mesures.

Pistes : le B+ conserve des accès précis en raison de ses banques et de sa RAM shadow/privée ; examiner le coût des callbacks et échanges d'état, puis un accès direct tenant compte de la cartographie et du PC. Ne pas appliquer au B+ une cartographie RAM/ROM statique destinée au Model A/B. Ces pistes ne sont pas des corrections validées et ne sont pas appliquées pendant la campagne.


## Bilan du scénario compatible

Six passages terminés, moteur natif actif dans les trois modes dynarec. Même état de départ et même vidéo initiale dans les six résultats ; aucune exception pendant les mesures. Les FPS ne constituent pas une validation exhaustive de fidélité.

La variante [!BOOT] reste différente de l'image des Model A/B : les débits entre ces modèles ne doivent pas être attribués à la seule différence matérielle. Charge hôte non maîtrisée.

Écart principal restant : Release dynarec 56,749 FPS contre 343,505 FPS interpréteur. Pistes : coût des accès précis et synchronisations, puis traduction des blocs tenant compte des banques B+. Aucune modification du firmware ni du cœur n'a été appliquée pour lancer Elite. La campagne peut continuer.
