using System.IO;

using RetroMediaLab.Emulation;

using RetroMediaLab.Emulation.Interfaces;

using RetroMediaLab.Emulation.Contracts;

using RetroMediaLab.Emulation.Enums;

using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums;

using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Functions;

using System.Diagnostics;

using System.Globalization;

using System.Reflection;

using System.Security.Cryptography;

using System.Text.Json;

using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;



// Adaptation du parcours RunFrame du banc machine existant : aucun dispatcher ou rendu UI.

internal static class BbcMicroFpsReference

{

    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    private const string Root = "artifacts/Tests_Machines/Acorn/BBC Micro Model A";

    private const string Document = "docs/project/emulations/Tests.Machines.FPS.Reference.md";

    private const string Firmware = @"C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\acorn\Firmware";

    private const int BootFrames = 300;

    private const string MediaPath = @"G:\Retro\Ordinateurs\Acorn\Acorn BBC\Disquettes\Simple Face [SSD]\Games\Elite (1984)(Acornsoft)\Elite (1984)(Acornsoft).ssd";

    private const string StatePath = Root + "/States/Bbc.Micro.ModelA.Elite.json";

    private static void Frames(BbcMicroMachine machine, int count)

    {

        for (int i = 0; i < count; i++) { machine.RunFrame(); machine.DrainAudio(); }

    }

    private static void Type(BbcMicroMachine machine, string text)

    {

        foreach (char character in text)

        {

            var key = character == '\r' ? EmulationKey.Return : EmulationKey.F24;

            machine.SetInput(EmulationInputSnapshot.Empty with

            {

                Keys = new HashSet<EmulationKey> { key },

                HostCharacters = character == '\r' ? null : new Dictionary<EmulationKey, char> { [key] = character }

            });

            Frames(machine, 3);

            machine.SetInput(EmulationInputSnapshot.Empty);

            Frames(machine, 3);

        }

    }

    private static void Capture(BbcMicroMachine machine, string name)

    {

        byte[] pixels = machine.Video.Render();

        int width = 640, height = pixels.Length / (width * sizeof(uint));

        Directory.CreateDirectory(Root + "/ScreenShots");

        using var stream = File.Create(Root + "/ScreenShots/" + name + ".bmp");

        using var writer = new BinaryWriter(stream);

        writer.Write((ushort)0x4D42); writer.Write(54 + pixels.Length); writer.Write(0); writer.Write(54);

        writer.Write(40); writer.Write(width); writer.Write(-height); writer.Write((ushort)1); writer.Write((ushort)32);

        writer.Write(0); writer.Write(pixels.Length); writer.Write(0); writer.Write(0); writer.Write(0); writer.Write(0);

        writer.Write(pixels);

    }

    private const int WarmupSeconds = 10;

    private const int MeasurementSeconds = 30;

    private static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    public static int Main(string[] args)

    {

        string config = args[0], mode = args[1], commit = args[2];

        if (mode is not ("Interpreter" or "Dynarec")) throw new ArgumentException(nameof(mode));

        Directory.CreateDirectory(Root + "/States");

        Directory.CreateDirectory(Root + "/Results");

        BbcMicroMachine? machine = null;

        IEmulationDiskImage? disk = null;

        string resultPath = $"{Root}/Results/Bbc.Micro.ModelA.Reference.{config}.{mode}.json";

        try

        {

            string mosPath = Path.Combine(Firmware, "os12.rom"), basicPath = Path.Combine(Firmware, "basic2.rom");

            byte[] mos = File.ReadAllBytes(mosPath), basic = File.ReadAllBytes(basicPath);

            byte[] dfs = BbcMicroFirmwareFunctions.GetRomBytes(File.ReadAllBytes(Path.Combine(Firmware, "Acorn DFS v0.9H [variant 2].rom")), FirmwareCategory.DiscFilingSystem);

            byte[] characters = File.ReadAllBytes(Path.Combine(Firmware, "saa5050"));

            machine = new BbcMicroMachine(mos, basic, memoryBytes: 32 * 1024, characters: characters,

                diskInterface: true, optionRoms: new Dictionary<int, byte[]> { [14] = dfs }, expandedIo: false);

            disk = EmulationSdk.MediaProcessing.OpenDiskAsync(MediaPath, writable: false).GetAwaiter().GetResult();

            machine.AttachFloppy(0, disk);

            if (config == "Prepare")

            {

                Frames(machine, BootFrames);

                Type(machine, "*DISC\r*EXEC !BOOT\r");

                Frames(machine, 1000);

                Capture(machine, "Bbc.Micro.ModelA.Elite.Loaded");

                File.WriteAllBytes(StatePath, JsonSerializer.SerializeToUtf8Bytes(machine.CaptureState(), machine.StateType!));

                Console.WriteLine("Elite initial scene captured; inspect before FPS measurements.");

                return 0;

            }

            string statePath = StatePath;

            byte[] state = File.ReadAllBytes(statePath);

            machine.RestoreState(JsonSerializer.Deserialize(state, machine.StateType!)!);

            string initialVideo = Hash(machine.Video.Render());

            machine.Cpu.UseDynarec = mode == "Dynarec";

            if (machine.Cpu.UseDynarec != (mode == "Dynarec")) throw new InvalidOperationException("CPU engine selection failed.");

            var warmup = Stopwatch.StartNew();

            while (warmup.Elapsed.TotalSeconds < WarmupSeconds) { machine.RunFrame(); machine.DrainAudio(); }

            object? Engine()

            {

                object? frontend = machine.Cpu.GetType().GetField("_portableFrontend", Hidden)!.GetValue(machine.Cpu);

                return frontend?.GetType().GetField("_engine", Hidden)!.GetValue(frontend);

            }

            long Entries()

            {

                object? engine = Engine();

                return engine is null ? 0 : (long)engine.GetType().GetField("_diagnosticEntries", Hidden)!.GetValue(engine)!;

            }

            long beforeEntries = Entries(), beforeFrames = machine.Video.Frame;

            var timer = Stopwatch.StartNew();

            while (timer.Elapsed.TotalSeconds < MeasurementSeconds) { machine.RunFrame(); machine.DrainAudio(); }

            timer.Stop();

            long frames = machine.Video.Frame - beforeFrames, nativeEntries = Entries() - beforeEntries;

            if (frames <= 0) throw new InvalidOperationException("No actual CRTC frame was emulated.");

            double fps = frames / timer.Elapsed.TotalSeconds;

            var result = new { Machine = "BbcMicroModelA", Commit = commit, Configuration = config, Mode = mode,

                Frames = frames, Seconds = timer.Elapsed.TotalSeconds, Fps = fps, WarmupSeconds,

                StatePath = statePath, StateSha256 = Hash(state), InitialVideoSha256 = initialVideo,

                MosPath = mosPath, MosSha256 = Hash(mos), BasicPath = basicPath, BasicSha256 = Hash(basic),

                MediaPath = MediaPath, MediaSha256 = Hash(File.ReadAllBytes(MediaPath)), MemoryBytes = 32 * 1024,

                NativeEntries = nativeEntries, EngineRequested = machine.Cpu.UseDynarec,

                NativeActive = nativeEntries > 0, CpuProgramCounter = machine.Cpu.PC };

            File.WriteAllText(resultPath, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));

            if (mode == "Dynarec" && nativeEntries == 0) throw new InvalidOperationException("Dynarec selected but no native entry executed during measurement.");

            string document = File.ReadAllText(Document);

            int start = document.IndexOf("### BbcMicroModelA\n", StringComparison.Ordinal);

            int row = document.IndexOf("| Référence |", start, StringComparison.Ordinal);

            int end = document.IndexOf('\n', row);

            string[] cells = document[row..end].Split('|');

            int column = 3 + (config == "Debug" ? 0 : config == "DebugOptimized" ? 2 : 4) + (mode == "Dynarec" ? 1 : 0);

            cells[column] = " " + fps.ToString("F3", CultureInfo.InvariantCulture) + " ";

            document = document[..row] + string.Join('|', cells) + document[end..];

            File.WriteAllText(Document, document);

            Console.WriteLine(JsonSerializer.Serialize(result));

            return 0;

        }

        catch (Exception error)

        {

            File.WriteAllText(resultPath + ".Failure.json", JsonSerializer.Serialize(new { Config = config, Mode = mode, Error = error.ToString() }, new JsonSerializerOptions { WriteIndented = true }));

            Console.Error.WriteLine(error);

            return 1;

        }

        finally { try { machine?.Dispose(); } finally { disk?.Dispose(); } }

    }

}



Les états et captures SegaEmu préexistants seront réutilisés si leur scénario et leur compatibilité sont vérifiés. Ne pas les recréer ; renseigner leurs chemins dans le référentiel.



## Préparation Elite — contrôle du banc



- [ ] Corriger la saisie des commandes du banc, avant mesure.

  - [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.Fps.Reference.cs` pour envoyer les lettres par les touches alphabétiques du contrat, conserver les caractères spéciaux via HostCharacters, et écrire un état candidat avant validation graphique.

  - [x] Déplacer l’état de préparation non validé `artifacts/Tests_Machines/Acorn/BBC Micro Model A/States/Bbc.Micro.ModelA.Elite.json` vers `Bbc.Micro.ModelA.Elite.Candidate.json` dans le même dossier ; ne pas le mesurer.



## Scène de vol Elite



- [ ] Préparer la scène de vol depuis l’écran de titre Elite vérifié.

  - [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.Fps.Reference.cs` pour ajouter le passage de préparation `PrepareFlight`, charger l’état candidat, choisir N au clavier, lancer le vaisseau par F0 et capturer le résultat.

  - [x] Créer `artifacts/Tests_Machines/Acorn/BBC Micro Model A/ScreenShots/Bbc.Micro.ModelA.Elite.Flight.bmp` et le contexte candidat correspondant avec le banc Debug ; vérifier l’image avant promotion de l’état.



- [ ] Finaliser le lancement du vaisseau depuis l’état Elite chargé.

  - [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.Fps.Reference.cs` pour permettre une commande clavier nommée sur l’état candidat, avec durées exprimées en frames émulées et capture après relâchement.



## Mesures BBC Micro Model A — Elite



- [ ] Mesurer les six configurations sur l’état de vol Elite vérifié.

  - [x] Renommer `artifacts/Tests_Machines/Acorn/BBC Micro Model A/States/Bbc.Micro.ModelA.Elite.Candidate.json` en `Bbc.Micro.ModelA.Elite.json` après vérification de la vue de vol ; conserver la capture `ScreenShots/Bbc.Micro.ModelA.Elite.Scene.F2.bmp`.

  - [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` avec les commandes de démarrage, la scène de vol et le chemin de sa capture.

  - [x] Créer `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Results/Bbc.Micro.ModelA.Reference.Debug.Interpreter.json` par le passage 10 s + 30 s et écrire immédiatement les FPS dans le référentiel.

  - [x] Créer `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Results/Bbc.Micro.ModelA.Reference.Debug.Dynarec.json` par le même protocole, vérifier l’activité native et écrire immédiatement les FPS dans le référentiel.



## Report des résultats



- [ ] Reporter la mesure déjà obtenue sans la répéter.

  - [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.Fps.Reference.cs` pour normaliser CRLF avant la recherche de la section Markdown.

  - [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` avec les 48,994 FPS Debug interpréteur déjà conservés dans le JSON, après correction de l’écriture du rapport.



Mesure Debug interpréteur exécutée une seule fois : 1 470 frames CRTC, 30,0038208 s, 48,993760 FPS. L’échec ultérieur concernait uniquement le report Markdown CRLF ; le JSON complet est réutilisé sans refaire la mesure.



## BBC Micro Model A — DebugOptimized et Release



- [x] Compléter la matrice Elite sur le même état.

  - [x] Créer le build dédié DebugOptimized dans `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Reference/DebugOptimized/` et son journal dans `Results/Bbc.Micro.ModelA.Bench.Build.DebugOptimized.log`.

  - [x] Créer `Results/Bbc.Micro.ModelA.Reference.DebugOptimized.Interpreter.json` du dossier BBC Micro Model A et écrire immédiatement les FPS dans son tableau.

  - [x] Créer `Results/Bbc.Micro.ModelA.Reference.DebugOptimized.Dynarec.json` du dossier BBC Micro Model A et écrire immédiatement les FPS et l’activité native dans son tableau.

  - [x] Créer le build dédié Release dans `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Reference/Release/` et son journal dans `Results/Bbc.Micro.ModelA.Bench.Build.Release.log`.

  - [x] Créer `Results/Bbc.Micro.ModelA.Reference.Release.Interpreter.json` du dossier BBC Micro Model A et écrire immédiatement les FPS dans son tableau.

  - [x] Créer `Results/Bbc.Micro.ModelA.Reference.Release.Dynarec.json` du dossier BBC Micro Model A et écrire immédiatement les FPS et l’activité native dans son tableau.



## Problème de performances BBC Micro Model A



- [ ] Regrouper le défaut dynarec dans le document de la machine ; poursuivre la matrice selon l’instruction utilisateur suivante.

  - [x] Créer `docs/project/emulations/Acorn/BBC Micro Model A/BBC.Micro.ModelA.Corrections.md` avec les FPS constatés et les informations d’activité native retirées du référentiel ; ne pas inventer de correction avant diagnostic du code.

  - [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` pour retirer le paragraphe d’activité native et conserver les résultats dans le tableau.



Instruction utilisateur : poursuivre les mesures malgré l’écart de performances constaté ; conserver son diagnostic dans le fichier BBC sans modifier l’émulation pendant le référentiel.



## Diagnostic après matrice complète de la machine



- [ ] Après les six configurations BBC Micro Model A, établir les corrections à faire.

  - [x] Modifier `docs/project/emulations/Acorn/BBC Micro Model A/BBC.Micro.ModelA.Corrections.md` avec les six résultats, les chemins d’exécution responsables vérifiés dans les sources, et les blocs avant/après des corrections justifiées. Ne pas interrompre la matrice pour un simple écart de performances ; ne pas conclure sur une seule configuration.



Après les six tests BBC Micro Model A et l’identification documentée des corrections à faire, mettre l’objectif en pause pour examen utilisateur ; ne pas démarrer la machine suivante.



## Consolidation BBC Micro Model A



- [x] Conserver l’identité des trois builds et documenter la correction de raccordement.

  - [x] Créer `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Reference/Debug/Reference.Build.json` avec le commit et les SHA-256 des DLL de référence et du banc.

  - [x] Créer `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Reference/DebugOptimized/Reference.Build.json` avec les mêmes identifiants pour DebugOptimized.

  - [x] Créer `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Reference/Release/Reference.Build.json` avec les mêmes identifiants pour Release.

  - [x] Modifier `docs/project/emulations/Acorn/BBC Micro Model A/BBC.Micro.ModelA.Corrections.md` avec les six FPS, la chaîne d’appel vérifiée et le code avant/après du raccordement RunWhile à appliquer ; distinguer la proposition du gain non encore mesuré.



Audit de clôture de l’étape BBC : six cellules comparées aux six JSON ; durées et compteurs vérifiés ; builds Debug, DebugOptimized et Release sans erreur ni avertissement, identifiés par commit et SHA-256 ; état et capture présents. Une correction de raccordement est proposée dans le fichier BBC, sans modification de production. Les autres machines restent à mesurer après examen utilisateur.



## Application du raccordement BBC RunWhile



- [ ] Appliquer et valider la correction BBC sans modifier le dynarec 6502.

  - [x] Modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.cs` avec le champ délégué, son initialisation et la branche RunWhile documentés dans le fichier de corrections BBC.

  - [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.Fps.Reference.cs` pour comparer les états de plusieurs frames et les deux modes cassette, et écrire les nouvelles mesures dans une série RunWhile distincte de Référence.

  - [ ] Créer les binaires corrigés dans `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Reference/Debug/RunWhile/`, puis le journal de validation dans `Results/Bbc.Micro.ModelA.RunWhile.Validation.Debug.json` ; diagnostiquer toute divergence avant les mesures.

  - [ ] Modifier le document unique `docs/project/emulations/Acorn/BBC Micro Model A/BBC.Micro.ModelA.Corrections.md` avec les éventuels ajustements justifiés par la comparaison et leur code avant/après, puis appliquer ces ajustements au fichier BBC concerné.

  - [ ] Créer les builds corrigés DebugOptimized et Release sous `Reference/<Configuration>/RunWhile/` et les six mesures RunWhile sous `Results/`, à reporter immédiatement sur une nouvelle ligne du référentiel ; préserver tous les fichiers Reference et States existants.



## Classement imposé des builds corrigés



- [ ] Utiliser Reference pour les binaires de comparaison.

  - [x] Déplacer `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Current/Debug/` vers `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Reference/Debug/RunWhile/`, en préservant les DLL initiales du dossier parent.

  - [x] Modifier les chemins du suivi pour compiler les configurations suivantes sous `Reference/<Configuration>/RunWhile/`, et comparer avec les DLL initiales de Reference.



## Comparaison avec les DLL Reference



- [ ] Vérifier les états contre les vrais binaires antérieurs, sans modifier ceux-ci.

  - [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.ModelA.Fps.Reference.csproj` pour permettre la liaison du même banc aux DLL existantes via FpsReferenceLibraries, sans recompiler l’émulateur de référence.

  - [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.Fps.Reference.cs` pour capturer 16 états successifs par mode cassette depuis les mêmes ROM, média et contexte, ainsi que les empreintes vidéo/audio.

  - [x] Créer les relevés `Results/Bbc.Micro.ModelA.Snapshot.Before.json` et `Results/Bbc.Micro.ModelA.Snapshot.After.json` à partir des DLL Reference initiales et corrigées ; comparer tous les états et consigner le premier écart.

  - [x] Supprimer ces deux relevés temporaires volumineux après consolidation du résultat de comparaison dans `Results/Bbc.Micro.ModelA.RunWhile.Reference.Comparison.json` et le document de corrections BBC.



## Conservation de la fin d’instruction BBC



- [ ] Corriger l’arrêt de frame établi par comparaison Reference.

  - [x] Modifier `docs/project/emulations/Acorn/BBC Micro Model A/BBC.Micro.ModelA.Corrections.md` avec les 12 divergences sur 16 frames en mode normal, l’absence d’écart en Direct, et le code du dernier cycle traité par Step.

  - [x] Modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.cs` pour arrêter le pilote continu avant le dernier cycle du quota, puis terminer par la boucle Step d’origine.



## Série RunWhile et contrôle du scénario



- [ ] Mesurer la correction dans les trois configurations.

  - [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.Fps.Reference.cs` pour relever le mode cassette réel avant la mesure et retirer l’ancien diagnostic Validate, remplacé par la comparaison native Reference/RunWhile.

  - [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` pour créer la ligne Raccordement RunWhile sous la référence initiale du BBC Micro Model A.

  - [ ] Créer les six résultats `Results/Bbc.Micro.ModelA.RunWhile.<Configuration>.<Mode>.json` avec les builds corrigés `Reference/<Configuration>/RunWhile/` ; comparer à la référence conservée et compléter le document de corrections BBC.



## Contrôle ciblé des variations interpréteur



- [ ] Vérifier les seules mesures interpréteur anormales, conformément au protocole.

  - [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.Fps.Reference.cs` pour écrire les contrôles Reference.Check et RunWhile.Check sur deux lignes distinctes, sans écraser les premières mesures.

  - [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` pour ajouter les deux lignes de contrôle BBC.

  - [ ] Créer les contrôles interpréteur DebugOptimized et Release avec le même banc lié successivement aux DLL Reference initiales puis corrigées, et leurs JSON sous `Results/Bbc.Micro.ModelA.<Reference.Check|RunWhile.Check>.<Configuration>.Interpreter.json` ; consigner le constat dans le document BBC.



Instruction utilisateur : continuer avec la charge concurrente active et indiquer la limite des résultats. Relevé hors banc : 34 % de CPU total, cs2 actif ; aucun processus ni réglage système modifié. Les écarts ne seront pas présentés comme une preuve isolée du coût de la correction.



## Consolidation de la correction appliquée



- [ ] Consolider le diff, les preuves et les limites de mesure.

  - [ ] Modifier `docs/project/emulations/Acorn/BBC Micro Model A/BBC.Micro.ModelA.Corrections.md` avec les six FPS après correction, les gains observés, les contrôles interpréteur et la charge concurrente autorisée ; conserver la limite de validation aux parcours effectivement contrôlés.

  - [ ] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` pour ajouter les écarts chiffrés sur une ligne de résultats distincte, sans diagnostic ni activité native dans ce référentiel.

  - [ ] Créer `Reference/Debug/RunWhile/Reference.Build.json`, `Reference/DebugOptimized/RunWhile/Reference.Build.json` et `Reference/Release/RunWhile/Reference.Build.json` du dossier BBC avec les empreintes des DLL corrigées et de leur source, puis vérifier que les références initiales sont intactes.



Instruction utilisateur : retirer les lignes de contrôle supplémentaires et arrêter les tests. Retrait effectué ; correction de production appliquée et déjà compilée dans les trois configurations. Aucune nouvelle mesure à lancer.



## Audit du dynarec 6502 et des modifications antérieures



- [ ] Établir les problèmes réels sans nouvelle campagne de tests ni modification du CPU.

  - [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` pour retirer la série RunWhile et ne conserver que Référence.

  - [ ] Modifier `docs/project/emulations/Acorn/BBC Micro Model A/BBC.Micro.ModelA.Corrections.md` avec la portée exacte des vérifications antérieures, puis les défauts et coûts établis dans le frontend 6502 et les services communs réellement utilisés, leurs chemins et extraits précis.

  - [ ] Compléter ce même fichier avec les comparaisons aux émulateurs locaux pertinents et les corrections proposées ; distinguer défaut confirmé, surcoût certain et point restant à mesurer. Ne pas modifier le code de production pendant cet audit.



## Classement des constats par propriétaire



- [x] Ranger l’audit dans les documents des composants concernés.

  - [x] Créer `docs/chips/Common/Dynarec.Common.Problemes.Corrections.md` avec les défauts du socle partagé : saturation, admission de compilation, chaleur non bornée, identité et copies, coûts du pont et durée de location du frame.

  - [x] Créer `docs/chips/CPU/MOS/Mos6502/Mos6502.Dynarec.Problemes.Corrections.md` avec les constats spécifiques au frontend 6502 et leur confrontation à beebjit ; ne pas les qualifier de défauts de toutes les puces.

  - [x] Modifier `docs/project/emulations/Acorn/BBC Micro Model A/BBC.Micro.ModelA.Corrections.md` pour ne conserver que le raccordement BBC et pointer vers ces deux audits, sans dupliquer les rapports.



## Application des corrections dynarec autorisée



- [ ] Corriger le socle commun.

  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Block.Binding.cs` et `Services/Jit.Binding.Registry.cs` : remplacement borné des bindings, détachement des liens et libération par le mécanisme de retrait existant.

  - [x] Modifier `Services/Jit.Execution.Engine.cs` et `Services/Jit.Execution.Compilation.cs` du même dossier : admission avant capture et suivi de chaleur borné par MaximumBindings.

  - [x] Modifier `Contracts/Jit.Code.Identity.cs` : supprimer les copies redondantes sans exposer l’IR privé aux mutations des frontends.

  - [x] Modifier les contrats et services des callbacks communs pour expliciter les effets nécessaires, puis les émetteurs concernés sans retirer les garanties ABI.

  - [x] Modifier `Services/Jit.Execution.Run.cs` et `Services/Jit.Frame.Memory.cs` si les invariants permettent une location par Run avec agrandissement sûr.

  - [x] Modifier `Services/Jit.IR.State.Forwarding.cs` pour exploiter uniquement les effets explicitement garantis.

- [ ] Corriger le frontend 6502.

  - [ ] Modifier les fichiers de `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/` pour préserver les deux sorties conditionnelles, limiter les copies d’état et regrouper les phases compatibles ; ajouter uniquement les contrats de capture/mémoire nécessaires dans Chips et leur raccordement BBC.

- [ ] Consolider les corrections.

  - [ ] Modifier `docs/chips/Common/Dynarec.Common.Problemes.Corrections.md` et `docs/chips/CPU/MOS/Mos6502/Mos6502.Dynarec.Problemes.Corrections.md` avec les changements réellement appliqués et leurs limites ; ne pas inscrire de gains non mesurés.



### Détail du regroupement 6502



- [x] Modifier `Mos.6502.IR.Phases.cs`, `Mos.6502.Jit.Callbacks.cs` et `Mos.6502.Jit.Frontend.cs` : réunir les phases successives déterministes d’une instruction dans un bloc natif borné ; conserver les transferts réels et une sortie vérifiée après chaque cycle. Les opcodes restent lus au bus pendant l’exécution, sans lecture spéculative d’E/S à la compilation.

- [x] Modifier `Mos.6502.Jit.Constants.cs` pour nommer la limite du bloc et versionner le contrat.

- [ ] Compléter les tests permanents de cache et du 6502 dans les projets existants, puis conserver leurs résultats de validation ciblée dans les documents des composants.



### Validation ciblée des corrections appliquées



- [x] Créer `tests/RetroMediaLab.Chips.Tests/Common/Dynarec/Jit.Cache.Corrections.Tests.cs` : remplacement à saturation, retrait des liens, suivi de chaleur borné et garanties des effets d’état.

- [x] Créer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/Mos.6502.Dynarec.Corrections.Tests.cs` : exécution native effective, traces et contextes comparés à l’interpréteur, sorties à chaque limite de cycle.

- [ ] Mettre à jour les assemblies de validation Chips en Debug, DebugOptimized et Release et consigner les résultats ciblés dans les deux documents des composants.



### Blocage du projet de tests existant



Les tests SH-2 inchangés référencent `SH2.Compilation` et `Sh2NativeDispatch`, absents du code courant. Ces erreurs empêchent la compilation du projet complet avant tout test Common/6502. Aucune correction SH-2 engagée.



- [ ] Créer `artifacts/Tests_Chips/Common/Dynarec/Temporary/Jit.Corrections.Tests.csproj`, référençant les deux nouveaux fichiers permanents Common/6502 et les packages du projet existant, pour exécuter ces tests sans modifier ou désactiver les anciens tests.

- [ ] Supprimer ce fichier projet temporaire après la validation ; conserver les builds réutilisables demandés par l’utilisateur.



### Contrôle machine des chemins critiques modifiés



- [ ] Modifier `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.Fps.Reference.cs` pour ajouter `--results-only` : écrire le JSON sans changer le tableau Référence.

- [ ] Mettre à jour `Reference/<Configuration>/Corrections/` de cette machine avec le banc existant, les dépendances RunWhile identifiées et le nouveau Chips ; conserver les références initiales intactes.

- [ ] Créer les résultats FPS `Results/Bbc.Micro.ModelA.Corrections.<Configuration>.Dynarec.json` et consigner les comparaisons aux références existantes dans le document des corrections, sans refaire toute la matrice historique.

- [ ] Créer puis consolider la comparaison de 32 frames avant/après (contextes, vidéo, PCM) ; supprimer les deux JSON de snapshots détaillés une fois leur comparaison consignée.



- [ ] Compléter `Jit.Cache.Corrections.Tests.cs` avec la visibilité des écritures autour d’un helper en lecture seule et la croissance des buffers sous une même lease.

- [ ] Compléter `Mos.6502.Dynarec.Corrections.Tests.cs` avec IRQ, NMI, RDY et RESET apparaissant pendant les phases fusionnées.



### Correction de capacité native — priorité après erreur



Instruction utilisateur : aucun nouveau FPS. La campagne de mesures est arrêtée.



- [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Region.Allocator.cs` et `Services/Native.Code.Pool.cs` : exposer la disponibilité d’une plage contiguë et la taille de l’allocation refusée.

- [x] Modifier `Services/Jit.Binding.Registry.cs` et `Services/Jit.Execution.Compilation.cs` : libérer des bindings sur le thread propriétaire avant une nouvelle capture lorsque l’arène manque de place.

- [x] Modifier `Services/Jit.Compilation.Queue.Lifecycle.cs` : préserver le traitement prévu des indisponibilités natives temporaires lors de la fermeture.

- [ ] Compléter `tests/RetroMediaLab.Chips.Tests/Common/Dynarec/Jit.Cache.Corrections.Tests.cs` avec la récupération après pression de capacité ; exécuter uniquement les validations fonctionnelles ciblées.



- [ ] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Run.cs` pour appliquer la même récupération lorsque l’allocation du point d’entrée natif manque de place.



- [ ] Compléter `Jit.Cache.Corrections.Tests.cs` avec un essai isolé utilisant une petite arène native : saturer réellement le cache par plusieurs centaines de blocs, vérifier la poursuite et la libération, puis rétablir sa capacité. Cet essai fonctionnel ne mesure aucun FPS.



Clarification utilisateur : « aucun FPS » signalait l’absence de résultats affichés, et n’interdisait pas les mesures. Reprendre les FPS dès la correction de capacité vérifiée. Le test de saturation réelle sur une arène de 64 Kio passe ; 101 cas fonctionnels réussis en Release.



### Cause de la régression sous pression native



Le passage corrigé termine à 38,757 FPS, contre 49,440 FPS du raccordement RunWhile conservé. Ne pas conserver ce résultat comme optimisation réussie. Les kernels 6502 sont encore compilés par PC alors qu’ils lisent leurs opérandes et adresses dans l’état à l’exécution ; cette spécialisation multiplie leur code et entretient la pression sur l’arène.



- [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Code.Identity.cs` : distinguer, par option explicite, le PC du binding et un kernel de code paramétré par le PC d’entrée ; préserver l’identité inchangée des autres frontends.

- [x] Modifier les fichiers `Jit.X64.Control.cs`, `Jit.X86.Control.cs`, `Jit.Arm64.Control.cs` et leurs fichiers Calls dans `Services/Compilation/` : conserver le PC du frame pour les sorties et callbacks d’un kernel paramétré, sans valeur fictive dans l’état invité.

- [x] Modifier `Mos.6502.Jit.Frontend.cs` pour activer ce contrat uniquement pour ses kernels dont le PC n’est pas incorporé dans les opérations.

- [ ] Compléter `Jit.Cache.Corrections.Tests.cs` et `Mos.6502.Dynarec.Corrections.Tests.cs` : prouver le partage entre deux PC et l’exécution correcte avec le PC de chaque binding, puis reprendre les FPS.



### Rectification du périmètre : propositions documentaires seulement



L’utilisateur précise que les corrections doivent être écrites dans les documents, et non appliquées directement.



- [x] Modifier les deux documents de composants pour y conserver les diffs avant/après et les fichiers proposés complets, avec le statut des essais et les régressions.

- [x] Restaurer uniquement les fichiers Chips modifiés pendant cette intervention à leur contenu d’entrée ; supprimer les deux nouveaux fichiers de tests après conservation de leur code dans les documents. Préserver le raccordement BBC préexistant.

- [ ] Mesurer les binaires de prototype déjà compilés, sans réappliquer les propositions aux sources, et écrire immédiatement les résultats dans les documents appropriés.



### Prototypes extraits des documents, sans modification de production



- [x] Modifier le bloc complet proposé de `Jit.Callback.Bridge.cs` dans `docs/chips/Common/Dynarec.Common.Problemes.Corrections.md` pour résoudre l’identité une seule fois par bloc actif et employer un GCHandle faible direct.

- [x] Créer `artifacts/Tests_Chips/Common/Dynarec/Temporary/ProposalSources/` et `Proposal.Compile.targets` à partir des blocs Markdown, afin de compiler les prototypes dans les trois configurations sans changer les fichiers src.

- [ ] Mesurer les prototypes BBC avec le banc existant et conserver les résultats dans les documents Common/CPU/machine selon leur responsabilité.



- [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.Fps.Reference.cs` pour enregistrer hors de la boucle chronométrée le nombre de bindings, de kernels partagés et les retraits, ainsi que l’empreinte Chips du prototype testé.



### Priorité au moteur dynarec commun



L’utilisateur arrête l’extension Debug/DebugOptimized : se concentrer sur le dynarec commun, conserver les propositions dans le Markdown.



- [x] Compléter `docs/chips/Common/Dynarec.Common.Problemes.Corrections.md` avec les remplacements complets de `Jit.Register.Allocator.cs` et `Jit.Register.Reservation.cs` : préférer les registres préservés par l’ABI pour les valeurs vivant à travers des appels, au lieu de choisir systématiquement le premier registre libre.

- [x] Compléter les tests proposés dans ce document pour vérifier les sauvegardes nécessaires sur Windows x64, System V x64 et ARM64, sans prétendre avoir exécuté du code ARM64 sur cette machine.

- [x] Mesurer uniquement le prototype Release du moteur commun et compléter son analyse, sans toucher aux sources de production.



### Profilage ciblé du moteur commun



- [x] Créer `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Profiling/EventPipe/Bbc.Micro.ModelA.Dynarec.Common.Release.nettrace` et sa vue Speedscope pendant la phase chaude du prototype ; ne pas utiliser les FPS instrumentés comme mesure de performance.

- [x] Modifier `docs/chips/Common/Dynarec.Common.Problemes.Corrections.md` avec les fonctions réellement échantillonnées, leurs limites d’attribution et les corrections proposées correspondantes.



- [x] Créer le profil AMD avec l’agent CLR installé et enregistré (`{5CCA1F53-B548-4D4D-845C-E8C0D86ED5F3}`), activé seulement dans l’environnement du processus de test. Le premier relevé sans agent n’attribue pas le code JIT/anonyme ; ne pas en déduire une répartition CPU valide.



### Synchronisation redondante imposée par le contrat Common



- [ ] Compléter le document Common avec `Jit.Helper.State.Synchronization.cs` et les modifications de CodeOptions, IFrontend, CallbackBridge et des trois compilateurs : distinguer une première synchronisation obligatoire d’un appel sans écriture IR depuis le helper précédent. Conserver un opt-in et le comportement initial par défaut.

- [ ] Compléter seulement le raccordement de ce contrat dans le document 6502, puis tester le prototype documentaire en Release et mesurer son effet, sans modifier src.



### Transitions flottantes répétées dans un moteur entier



- [ ] Compléter le document Common avec une identité de trampoline distinguant les moteurs entiers et flottants ; modifier les trois trampolines et leurs callbacks proposés pour ne pas charger/restaurer l’environnement invité quand le code ne peut pas l’utiliser. Préserver la sauvegarde/restauration de l’environnement hôte à l’entrée/sortie.

- [ ] Compléter les tests proposés, puis vérifier le prototype Release et mesurer son effet. Ne pas modifier src.



### Retrait de l’essai sans bénéfice démontré



- [ ] Modifier le document Common pour retirer la proposition de trampoline entier distinct (70,899 FPS observés contre 77,912) et rétablir les blocs complets de la variante StateSync ; conserver le constat de l’essai sans affirmer une cause de régression non isolée.

- [ ] Conserver le seul DLL de cet essai dans `Reference/Release/Corrections/Variants/IntegerEntry/` et son patch, pour comparaison ultérieure, puis recompiler le prototype documentaire retenu.

- [ ] Comparer les 32 contextes/vidéo/PCM du prototype retenu à la référence conservée.



### IR encore dupliquée malgré le partage du code natif



- [ ] Compléter le document Common avec `Native.Shared.Code.Cache.cs` et `Jit.Block.Binding.cs` : exposer la clé immuable de la lease et retenir cette identité canonique dans les bindings, tout en stockant leur clé physique séparément.

- [ ] Renforcer dans le document le test existant à deux PC pour vérifier aussi le partage effectif de l’objet CodeIdentity et la conservation des deux clés physiques, puis mesurer le prototype Release.



- [ ] Modifier le banc BBC existant pour compter, après la fenêtre chronométrée, les objets CodeIdentity distincts par référence réellement retenus par ses bindings ; conserver le prototype avant tout écrasement ultérieur d’un DLL de comparaison.



## Audit restant demandé — sans tests ni mesures



Instruction utilisateur : arrêter les essais ; recenser les corrections à faire dans les documents. Aucune nouvelle compilation, exécution de test ou mesure.



- [x] Compléter `docs/chips/Common/Dynarec.Common.Problemes.Corrections.md` : exécution, horloge, signaux, publication/cancellation et libération ; vérifier les constats contre les propositions déjà présentes.

- [x] Compléter ce même fichier : mémoire native, alias, invalidation et dépendances, avec les chemins et conditions des défauts établis.

- [x] Compléter ce même fichier : IR, liveness, allocation, émissions X64/X86/ARM64 et ABI ; distinguer corrections requises, surcoûts établis et hypothèses non démontrées.

- [x] Compléter `docs/chips/CPU/MOS/Mos6502/Mos6502.Dynarec.Problemes.Corrections.md` uniquement pour les défauts de traduction du frontend, sans les attribuer à la machine.

- [x] Modifier le document Common avec une synthèse ordonnée des corrections, le code avant/après nécessaire et les limites de l’audit ; préserver les résultats historiques utiles et les sources de production.



### Capture privée et validation cohérente



- [x] Modifier `docs/chips/Common/Dynarec.Common.Problemes.Corrections.md` : actualiser les propositions complètes de `Jit.Code.Identity.cs` et `Jit.Execution.Compilation.cs` pour valider la copie privée déjà vérifiée, capturer ses dépendances et supprimer la vérification initiale redondante ; préciser que le bénéfice temporel reste non mesuré.



## Application du document utilisateur — chemin natif Common



- [x] Appliquer exclusivement `Chips.Common.Dynarec.Execution.Corrections.md`, puis vérifier Debug dynarec.

  - [x] Comparaison et remplacement des fichiers Common.

    - [x] Modifier `docs/chips/Common/Dynarec.Common.Problemes.Corrections.md` : consigner les corrections communes et les différences du document reçu, sans intégrer les propositions supplémentaires.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Frame.Memory.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Run.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Engine.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Callback.Bridge.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Queue.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Queue.Lifecycle.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Compilation.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.Compilation.Policy.Constants.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Binding.Registry.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Block.Binding.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Shared.Code.Cache.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Service.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Block.Links.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Link.Memory.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Links.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Links.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Links.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Frontend.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Code.Identity.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Execution.Frame.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Entry.X64.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Entry.X86.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Entry.Arm64.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Calls.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Calls.cs` : appliquer le remplacement complet fourni dans le document.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Calls.cs` : appliquer le remplacement complet fourni dans le document.

  - [x] Raccorder les frontends entiers.

    - [x] Modifier `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Jit.Frontend.cs` : ajouter `UsesGuestFloatingEnvironment => false` avant GetFloatingEnvironment.

    - [x] Modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Frontend.cs` : ajouter `UsesGuestFloatingEnvironment => false` avant GetFloatingEnvironment.

    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.Jit.Frontend.cs` : ajouter `UsesGuestFloatingEnvironment => false` avant GetFloatingEnvironment.

    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.Jit.Frontend.cs` : ajouter `UsesGuestFloatingEnvironment => false` avant GetFloatingEnvironment.

    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Jit.Frontend.cs` : ajouter `UsesGuestFloatingEnvironment => false` avant GetFloatingEnvironment.

    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.Jit.Frontend.cs` : ajouter `UsesGuestFloatingEnvironment => false` avant GetFloatingEnvironment.

    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Jit.Frontend.cs` : ajouter `UsesGuestFloatingEnvironment => false` avant GetFloatingEnvironment.

    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.Jit.Frontend.cs` : ajouter `UsesGuestFloatingEnvironment => false` avant GetFloatingEnvironment.

    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Jit.Frontend.cs` : ajouter `UsesGuestFloatingEnvironment => false` avant GetFloatingEnvironment.

    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.Jit.Frontend.cs` : ajouter `UsesGuestFloatingEnvironment => false` avant GetFloatingEnvironment.

    - [x] Modifier `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.Jit.Frontend.cs` : ajouter `UsesGuestFloatingEnvironment => false` avant GetFloatingEnvironment.

    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/Services/Dynarec/Ssp1601.Jit.Frontend.cs` : ajouter `UsesGuestFloatingEnvironment => false` avant GetFloatingEnvironment.

    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Compilation/Scu.Dsp.Jit.Frontend.cs` : ajouter `UsesGuestFloatingEnvironment => false` avant GetFloatingEnvironment.

    - [x] Modifier `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Dsp/Scsp.Dsp.Jit.Frontend.cs` : ajouter `UsesGuestFloatingEnvironment => false` avant GetFloatingEnvironment.

    - [x] Modifier `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Jit.Frontend.cs` : ajouter `UsesGuestFloatingEnvironment => false` avant GetFloatingEnvironment.

  - [x] Vérification Debug dynarec demandée.

    - [x] Créer ou actualiser les binaires Debug dans `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Reference/Debug/ExecutionCorrections/` à partir du banc BBC existant ; préserver les références antérieures.

    - [x] Créer le résultat Debug dynarec Elite dans `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Results/` avec le protocole existant, puis reporter FPS et limitations dans `docs/project/emulations/Acorn/BBC Micro Model A/BBC.Micro.ModelA.Corrections.md`.



## Intégration des propositions Common sur le document utilisateur



- [x] Ajouter les corrections Common en préservant les corrections Execution.Corrections et vérifier Debug.

  - [x] Fusion des fichiers Common ; aucun remplacement des frontends CPU.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Code.Identity.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Frontend.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.IR.Contracts.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Calls.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Control.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Values.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Calls.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Control.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Values.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Calls.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Control.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Values.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Binding.Registry.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Block.Binding.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Callback.Bridge.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Queue.Lifecycle.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Compilation.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Engine.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Lifecycle.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Run.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Frame.Memory.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Builder.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Identity.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.State.Forwarding.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Code.Pool.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Region.Allocator.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Register.Allocator.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Register.Reservation.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Helper.State.Synchronization.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Shared.Code.Cache.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Memory.Mapping.cs` : fusionner la proposition Common avec le code du document utilisateur déjà appliqué.

  - [x] Validation et résultats.

    - [x] Créer `tests/RetroMediaLab.Chips.Tests/Common/Dynarec/Jit.Cache.Corrections.Tests.cs` avec les tests Common proposés, adaptés aux contrats fusionnés et complétés pour les alias.

    - [x] Modifier `artifacts/Tests_Chips/Common/Dynarec/Temporary/Jit.Corrections.Tests.csproj` pour sélectionner les tests Common réels et les tests existants pertinents contre le nouveau DLL Debug.

    - [x] Créer les binaires Debug dans `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Reference/Debug/CommonCorrections/`, puis les résultats des tests ciblés dans le dossier Common `Results/`.

    - [x] Créer le résultat FPS Debug dynarec Elite dans le dossier machine `Results/`, puis modifier `docs/project/emulations/Acorn/BBC Micro Model A/BBC.Micro.ModelA.Corrections.md` et `docs/chips/Common/Dynarec.Common.Problemes.Corrections.md` pour consigner les corrections livrées et résultats.

    - [x] Supprimer les trois fichiers de fusion `artifacts/Tests_Chips/Common/Dynarec/Temporary/Common.Merge.{Current,Base,Proposal}.cs` utilisés pendant la fusion ; conserver les bancs et builds réutilisables.



### Adaptations nécessaires à la combinaison



- [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Shared.Code.Cache.cs`, `Jit.Binding.Registry.cs` et `Jit.Execution.Engine.cs` : permettre la libération du code inactif sous pression native avant et après retrait de bindings, sans toucher aux leases actives.

- [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Callback.Bridge.cs` et `Jit.Execution.Run.cs` : vider l’identité de callback mémorisée à chaque fin de chaîne, avant la libération des liens ; conserver la session Run du document utilisateur.

- [x] Modifier les propositions fusionnées pour garder le nom `GuestFloatingEnvironment` du contrat appliqué ; préserver les quinze frontends actuels et laisser les nouvelles options de spécialisation désactivées par défaut.



### Contrôle machine à nombre fixe de frames



- [x] Créer `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Results/Bbc.Micro.ModelA.Snapshot.Common.Debug.json` avec le mode Snapshot du banc existant, puis `Bbc.Micro.ModelA.Common.Debug.Comparison.json` en comparant les 32 contextes complets, empreintes vidéo et PCM à `Bbc.Micro.ModelA.Snapshot.Corrections.Before.json` déjà conservé ; reporter le résultat dans le document BBC.



### Confirmation de l’écart Debug



- [x] Créer les résultats `Bbc.Micro.ModelA.CommonCorrections.Check.Debug.Dynarec.json` puis `Bbc.Micro.ModelA.ExecutionCorrections.Check.Debug.Dynarec.json` en réutilisant les deux builds, pour compléter l’ordre A/B/B/A ; documenter les médianes de paires et la dispersion, sans modifier la production pendant la confirmation.



Résultat de ce point : 18/18 tests Common et 32/32 comparaisons machine réussis ; comparaison FPS défavorable (−9,88 % observés). Les corrections sont présentes pour examen, mais la combinaison n’est pas déclarée optimisation réussie. La cause de la régression reste à isoler.



## Traduction 6502 par blocs d’instructions — document puis application



- [ ] Réaliser les remplacements documentés et ne retenir les optimisations que sur mesures.

  - [x] Écrire les remplacements complets dans le document MOS 6502 et le raccordement BBC dans son document, en confrontant la capture à beebjit.

    - [x] Modifier le document approprié avec le code complet de `src/RetroMediaLab.Chips/CPU/Common/Interfaces/ICpuBus.cs` : capture sans effets de bord, traduction multi-instructions, gardes SMC et échéances.

    - [x] Modifier le document approprié avec le code complet de `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Constants/Mos.6502.Jit.Constants.cs` : capture sans effets de bord, traduction multi-instructions, gardes SMC et échéances.

    - [x] Modifier le document approprié avec le code complet de `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Capture.cs` : capture sans effets de bord, traduction multi-instructions, gardes SMC et échéances.

    - [x] Modifier le document approprié avec le code complet de `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Phases.cs` : capture sans effets de bord, traduction multi-instructions, gardes SMC et échéances.

    - [x] Modifier le document approprié avec le code complet de `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Callbacks.cs` : capture sans effets de bord, traduction multi-instructions, gardes SMC et échéances.

    - [x] Modifier le document approprié avec le code complet de `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Frontend.cs` : capture sans effets de bord, traduction multi-instructions, gardes SMC et échéances.

    - [x] Modifier le document approprié avec le code complet de `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.State.cs` : capture sans effets de bord, traduction multi-instructions, gardes SMC et échéances.

    - [x] Modifier le document approprié avec le code complet de `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.Code.cs` : capture sans effets de bord, traduction multi-instructions, gardes SMC et échéances.

  - [x] Appliquer les fichiers dans l’ordre documenté.

    - [x] Créer ou modifier `src/RetroMediaLab.Chips/CPU/Common/Interfaces/ICpuBus.cs` avec le remplacement documenté.

    - [x] Créer ou modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Constants/Mos.6502.Jit.Constants.cs` avec le remplacement documenté.

    - [x] Créer ou modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Capture.cs` avec le remplacement documenté.

    - [x] Créer ou modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Phases.cs` avec le remplacement documenté.

    - [x] Créer ou modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Callbacks.cs` avec le remplacement documenté.

    - [x] Créer ou modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Frontend.cs` avec le remplacement documenté.

    - [x] Créer ou modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.State.cs` avec le remplacement documenté.

    - [x] Créer ou modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.Code.cs` avec le remplacement documenté.

  - [ ] Tests et mesures.

    - [x] Créer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/Mos.6502.Dynarec.Corrections.Tests.cs` : forcer le natif, vérifier plusieurs instructions, changements d’opcodes, échéances et signaux NMOS/CMOS, puis l’inclure dans le projet de sélection existant.

    - [x] Créer les binaires Debug dans le dossier machine `Reference/Debug/InstructionBlocks/`, puis les résultats des tests ciblés dans le dossier Common `Results/`.

    - [ ] Créer les comparaisons machine 32 frames et le résultat FPS Debug Elite dans le dossier machine `Results/`, et consigner les chiffres au fil des résultats dans les documents.

    - [ ] Modifier `docs/chips/Common/Dynarec.Common.Problemes.Corrections.md` et le document 6502 : retirer du code proposé les solutions abandonnées ou remplacées ; conserver les constats et résultats historiques utiles.



### Constantes du contrat de capture



- [x] Modifier le document BBC puis `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Constants/BbcMicroIoConstants.cs` : nommer les bornes de la fenêtre E/S exclue de la capture.



### Correction de l’émission révélée par les tests



- [x] Modifier le document MOS puis `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Phases.cs` : émettre la garde de PC seulement aux frontières internes (cycles > 0) ; l’entrée est déjà indexée par son PC, préserver l’interdiction Common de Dispatch sans progrès.



- [x] Modifier le document MOS puis `Mos.6502.IR.Phases.cs` : calculer les offsets des callbacks relativement au checkpoint de chaque instruction, tout en conservant les cycles absolus des guards et du terminal.



### Couverture du décodage capturé



- [x] Modifier le document MOS puis `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/Mos.6502.Dynarec.Corrections.Tests.cs` : comparer les 256 opcodes NMOS et CMOS à l’interpréteur sur une fenêtre fixe de 12 cycles après installation native forcée ; exécuter après la mesure FPS pour ne pas charger son hôte.



### Frontières de blocs selon la référence



- [x] Modifier le document MOS puis `Mos.6502.Jit.Capture.cs`, `Mos.6502.Jit.Callbacks.cs` et `Mos.6502.Jit.Frontend.cs` : terminer la capture sur un autre début de bloc déjà connu, comme beebjit addr_flag_block_start ; vider ces frontières lors des invalidations ; préserver le premier build de huit instructions pour comparaison.



### Préparation de phase sans signal RESET raccordé



- [x] Modifier le document MOS puis `Mos.6502.IR.Phases.cs`, `Mos.6502.Jit.Capture.cs`, `Mos.6502.Jit.Callbacks.cs`, `Mos.6502.Jit.Frontend.cs`, `Mos.6502.Jit.State.cs` et `Mos.6502.Jit.Constants.cs` : omettre la préparation redondante entre les phases d’une instruction quand RESET n’est pas raccordé ; garder la préparation à chaque opcode ; sortir au prochain EndCycle si SetReset raccorde la broche, avec une clé distinguant ce contexte.

- [x] Modifier les tests permanents MOS : vérifier les blocs sans RESET raccordé et le raccordement dynamique de RESET pendant un bloc, contre l’interpréteur.



## Diagnostic demandé des blocs et du pont géré



- [ ] Mesurer les mécanismes avant de poursuivre les optimisations.

  - [x] Modifier le document MOS puis `Mos.6502.Jit.Capture.cs` et `Mos.6502.Jit.Callbacks.cs` : compteurs conditionnels de blocs capturés, instructions natives terminées et divergences d’opcode, uniquement sous RML_DYNAREC_DIAGNOSTICS.

  - [x] Modifier le document Common puis `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Callback.Bridge.cs` et `Native.Shared.Code.Cache.cs` : compter callbacks, temps de leur corps, publications réelles et recompilations d’une même identité ; compilation conditionnelle, aucun coût dans les builds ordinaires.

  - [x] Créer `artifacts/Tests_Chips/Common/Dynarec/Temporary/Diagnostics.Compile.targets` et modifier le banc BBC existant : activer les compteurs uniquement pour le build diagnostic et utiliser EnableTiming existant ; écrire les ratios hors fenêtre chronométrée.

  - [x] Créer les binaires Debug de diagnostic dans le dossier machine `Reference/Debug/InstructionBlocksDiagnostics/`, puis un relevé distinct dans `Results/`, et consigner métriques et limites dans les documents ; ne pas assimiler ce passage instrumenté à un FPS de référence.



### Suppression d’échanges démontrés redondants



- [x] Modifier le document MOS puis `Mos.6502.IR.Phases.cs` et `Mos.6502.Jit.Callbacks.cs` : ne pas appeler FinishOpcodeHelper sur NMOS (traitement CMOS uniquement) ; dans PreparePhase normal publier seulement FlagsBefore/InstructionAddress modifiés, et conserver Export complet en cas de reset/changement de phase ; adapter les compteurs conditionnels.

- [ ] Créer le build Debug final dans `Reference/Debug/InstructionBlocksFinal/`, puis refaire les tests concernés, les 32 comparaisons machine et la mesure FPS sans instrumentation ; retirer l’essai si aucun bénéfice n’est établi.



## Réutilisation de l’image machine après retrait natif



- [ ] Réduire les recompilations établies par les compteurs sans agrandir l’arène native.

  - [ ] Modifier le document Common puis `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Shared.Code.Cache.cs` : cache FIFO borné des MachineImage immuables sous les limites déjà prévues, réutilisation après TrimIdle ou publication refusée, purge à Dispose ; compter émission et republication séparément.

  - [ ] Modifier les tests permanents Common : retirer puis réacquérir une identité sans seconde compilation ; vérifier aussi les limites et la fermeture du cache d’images.

  - [ ] Modifier le banc BBC pour relever les republications et conserver la distinction génération/publication ; créer le build Debug `Reference/Debug/InstructionBlocksImageCache/` et les résultats de validation et FPS associés.



## Retrait de l’essai de cache d’images sans gain démontré



- [x] Modifier le document Common puis `Native.Shared.Code.Cache.cs`, les tests Common et le banc : retirer uniquement le cache MachineImage ajouté dans cet essai ; conserver sa mesure 9,956 FPS comme historique, sans son code proposé ni son test devenu sans objet.

- [ ] Créer un second relevé `InstructionBlocksFinal.Check` puis `CommonCorrections.Recheck` avec les builds déjà conservés ; comparer sans recompilation et documenter les limites.



### Vérification finale après retrait de l’essai



- [ ] Créer le build Chips Debug courant dans `artifacts/Tests_Chips/Common/Dynarec/Current/Debug/Final/` et exécuter les 676 tests retenus contre ce DLL ; préserver tous les builds machine mesurés.



## Corriger le chaînage des sorties et le décodage résiduel



- [x] Modifier le document MOS puis `Mos.6502.IR.Phases.cs` : terminer les choix de flot par Terminal.Condition et les deux voies chaînables existantes, au lieu d’un Guard Dispatch ; émettre les descripteurs constants des opcodes capturés, décoder seulement les opcodes divergents.

- [x] Modifier le document MOS puis `Mos.6502.Jit.Capture.cs`, `Mos.6502.Jit.Constants.cs`, `Mos.6502.Jit.Frontend.cs` et `Mos.6502.Jit.Callbacks.cs` : snapshots limités aux opcodes réellement traduits, helper de décodage de divergence et compteur de longueur émise.

- [x] Modifier les tests permanents MOS : vérifier l’absence de relecture de table de métadonnées sur le chemin capturé et la présence du terminal conditionnel, puis refaire les tests pertinents.

- [x] Créer le build Debug `Reference/Debug/InstructionBlocksLinked/`, puis les comparaisons 32 frames et le relevé FPS sans instrumentation ; documenter les mesures au fil de leur obtention.



## Lectures natives et cycles regroupés à la frontière d’instruction



- [ ] Réduire les callbacks pour les lectures sans effet matériel, avec un contrat explicite du bus.

  - [x] Documenter puis appliquer les remplacements suivants, en conservant le chemin précis pour les autres cas.

    - [x] Modifier le document approprié puis créer ou modifier `src/RetroMediaLab.Chips/CPU/Common/Interfaces/ICpuBus.cs` : pages de lecture empruntées, durée de vie des pins, instructions atomiques opt-in, registres SSA conservés, cycles/VIA ordonnés et sorties d’interruption.

    - [x] Modifier le document approprié puis créer ou modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Constants/Mos.6502.Jit.Constants.cs` : pages de lecture empruntées, durée de vie des pins, instructions atomiques opt-in, registres SSA conservés, cycles/VIA ordonnés et sorties d’interruption.

    - [x] Modifier le document approprié puis créer ou modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Direct.Memory.cs` : pages de lecture empruntées, durée de vie des pins, instructions atomiques opt-in, registres SSA conservés, cycles/VIA ordonnés et sorties d’interruption.

    - [x] Modifier le document approprié puis créer ou modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Direct.Reads.cs` : pages de lecture empruntées, durée de vie des pins, instructions atomiques opt-in, registres SSA conservés, cycles/VIA ordonnés et sorties d’interruption.

    - [x] Modifier le document approprié puis créer ou modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Phases.cs` : pages de lecture empruntées, durée de vie des pins, instructions atomiques opt-in, registres SSA conservés, cycles/VIA ordonnés et sorties d’interruption.

    - [x] Modifier le document approprié puis créer ou modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Capture.cs` : pages de lecture empruntées, durée de vie des pins, instructions atomiques opt-in, registres SSA conservés, cycles/VIA ordonnés et sorties d’interruption.

    - [x] Modifier le document approprié puis créer ou modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Callbacks.cs` : pages de lecture empruntées, durée de vie des pins, instructions atomiques opt-in, registres SSA conservés, cycles/VIA ordonnés et sorties d’interruption.

    - [x] Modifier le document approprié puis créer ou modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Frontend.cs` : pages de lecture empruntées, durée de vie des pins, instructions atomiques opt-in, registres SSA conservés, cycles/VIA ordonnés et sorties d’interruption.

    - [x] Modifier le document approprié puis créer ou modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.State.cs` : pages de lecture empruntées, durée de vie des pins, instructions atomiques opt-in, registres SSA conservés, cycles/VIA ordonnés et sorties d’interruption.

    - [x] Modifier le document approprié puis créer ou modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Control.cs` : pages de lecture empruntées, durée de vie des pins, instructions atomiques opt-in, registres SSA conservés, cycles/VIA ordonnés et sorties d’interruption.

    - [x] Modifier le document approprié puis créer ou modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.Code.cs` : pages de lecture empruntées, durée de vie des pins, instructions atomiques opt-in, registres SSA conservés, cycles/VIA ordonnés et sorties d’interruption.

    - [x] Modifier le document approprié puis créer ou modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.cs` : pages de lecture empruntées, durée de vie des pins, instructions atomiques opt-in, registres SSA conservés, cycles/VIA ordonnés et sorties d’interruption.

  - [ ] Modifier les tests MOS : comparer le chemin direct à Step pour les registres, RAM, IRQ/NMI, frontières et E/S non mappées ; vérifier qu’un bloc entre réellement dans le chemin direct.

  - [ ] Créer le build Debug direct dans le dossier machine Reference, puis les résultats de tests, 32 comparaisons machine, FPS non instrumentés et diagnostics séparés dans leurs dossiers existants.





### Compléments de réalisation des lectures natives



- [x] Modifier le document MOS puis `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Control.cs` : ajouter le raccordement interne atomique, préserver RunWhile et terminer une instruction précise en cours à la sortie.

- [x] Modifier le document machine puis `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Constants/BbcMicroIoConstants.cs` et `Services/BbcMicroMachine.Code.cs` : pages RAM/MOS, capacité explicite du bus et front VIA après chaque tick.

- [x] Modifier le document MOS puis `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/Mos.6502.Dynarec.Corrections.Tests.cs` : 115 cas natifs supplémentaires, reprise sur accès matériel et opcode modifié ; 795/795 tests ciblés réussis.

- [x] Créer les binaires Debug dans `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Reference/Debug/InstructionBlocksDirectReads/` et les 32 comparaisons machine dans Results : états complets, vidéo et PCM identiques.

- [ ] Créer les résultats FPS et le build diagnostic de ce même chemin, puis reporter callbacks/instruction, FPS et limites dans les documents MOS/Common/machine.





### Étendre les lectures natives aux adressages usuels



- [x] Modifier le document MOS puis `Mos.6502.IR.Direct.Reads.cs` : zéro-page indexée, absolu indexé, indirect indexé et indexé indirect ; conserver les lectures transitoires et calculer la pénalité de page en natif.

- [x] Modifier le document MOS puis `Mos.6502.Jit.Direct.Memory.cs` et `Constants/Mos.6502.Jit.Constants.cs` : distinguer cycles de base et pénalité dynamique déjà avancée, avec un callback par instruction de lecture.

- [ ] Modifier le document MOS puis `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/Mos.6502.Dynarec.Corrections.Tests.cs` : vérifier les modes indexés, traversées de page et retours sur E/S ; créer le build Debug étendu, ses comparaisons machine et ses mesures.





### Validation finale du chemin de lecture



- [ ] Créer les binaires retenus dans les dossiers `Reference/Debug/InstructionBlocksDirectIndexed/`, `Reference/DebugOptimized/InstructionBlocksDirectIndexed/` et `Reference/Release/InstructionBlocksDirectIndexed/` du BBC Micro Model A ; conserver les builds déjà mesurés.

- [ ] Créer les résultats ciblés Debug et Release avec le projet existant `artifacts/Tests_Chips/Common/Dynarec/Temporary/Jit.Corrections.Tests.csproj`, contre les DLL correspondantes, et les consigner dans le document MOS.

- [ ] Créer les comparaisons complètes BBC et les résultats FPS sans instrumentation ; renseigner les documents MOS/Common/machine avec les références, chiffres et limites.





## Priorité demandée : identifier les coûts encore dominants



- [ ] Documenter puis modifier `Mos.6502.Jit.Callbacks.cs`, `Mos.6502.Jit.State.cs` et `Services/Mos.6502.cs`, et créer `Mos.6502.Jit.Diagnostics.cs` : compteurs conditionnels par helper, temps d'import/export et temps de bus.Tick ; aucune instrumentation dans les builds ordinaires.

- [ ] Modifier le document machine puis `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.Fps.Reference.cs` : ajouter la ventilation au résultat diagnostic existant, avec mesures imbriquées explicitement distinguées.

- [ ] Créer le build `Reference/Debug/InstructionBlocksCosts/` et son résultat diagnostic ; reporter dans les documents MOS/Common/machine les responsables effectivement mesurés avant les prochaines optimisations.

- [ ] Documenter puis modifier les fichiers précis identifiés pour les écritures RAM et la pile ; conserver les E/S et le code automodifiant.

- [ ] Documenter puis modifier le compilateur de blocs et ses callbacks pour regrouper les instructions quand les effets observables le permettent ; mesurer la moyenne et vérifier l'objectif inférieur à un callback par instruction.





# Relance des références machines — 19 décembre 2026



- [ ] Renouveler les mesures avec le code courant.

  - [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` : remplacer les valeurs Référence après chaque passage réussi, identifier le worktree et conserver scénarios et protocole.

  - [x] Modifier `docs/project/emulations/Acorn/BBC Micro Model A/BBC.Micro.ModelA.Corrections.md` : conserver l'ancienne référence et noter uniquement les problèmes et pistes nouveaux, sans code de correction.

  - [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.Fps.Reference.cs` : actualiser aussi l'identité de version dans la ligne Référence publiée.

  - [x] Créer les binaires courants du BBC dans `Reference/Debug/Current/`, puis les deux résultats Debug et actualiser la ligne Référence immédiatement.

  - [x] Créer les binaires courants du BBC dans `Reference/DebugOptimized/Current/`, puis les deux résultats DebugOptimized et actualiser la ligne Référence immédiatement.

  - [x] Créer les binaires courants du BBC dans `Reference/Release/Current/`, puis les deux résultats Release et actualiser la ligne Référence immédiatement.

  - [x] Modifier `docs/project/emulations/Acorn/BBC Micro Model A/BBC.Micro.ModelA.Corrections.md` et ce suivi : bilan des six références remesurées et pistes sans code. Poursuivre ensuite toutes les machines dans l’ordre du référentiel, selon la dernière consigne utilisateur.



Consigne de cette relance : les défauts sont consignés dans le fichier de la machine avec des pistes, sans code ni correction de production. Une erreur de machine suspend la campagne.





## Extension confirmée : toutes les machines du référentiel



- [x] Mesurer BBC Micro Model B après les six passages Model A.

  - [x] Créer `artifacts/Tests_Machines/Acorn/BBC Micro Model B/Benchmarks/Bbc.Micro.ModelB.Fps.Reference.csproj` et `Bbc.Micro.ModelB.Fps.Reference.cs` : banc propre au Model B 32 Kio, Elite, VIA utilisateur et E/S de ce modèle, même protocole de durée.

  - [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` : scénario Model B avant mesure ; créer son état et sa capture dans `States/` et `ScreenShots/` après vérification graphique du chargement.

  - [x] Créer les binaires Model B dans ses dossiers `Reference/Debug/Current`, `Reference/DebugOptimized/Current`, `Reference/Release/Current` et les six résultats sous `Results/`, avec publication immédiate.

  - [x] Créer ou compléter `docs/project/emulations/Acorn/BBC Micro Model B/BBC.Micro.ModelB.Corrections.md` : problèmes et pistes sans code ; suspendre la campagne si une erreur apparaît.

- [ ] Modifier ce suivi avec les actions concrètes de la machine suivante avant de la préparer, en suivant l’ordre du référentiel.





## BBC Micro Model B+



- [x] Créer `artifacts/Tests_Machines/Acorn/BBC Micro Model B+/Benchmarks/Bbc.Micro.ModelBPlus.Fps.Reference.csproj` et `Bbc.Micro.ModelBPlus.Fps.Reference.cs` : raccordement conforme au catalogue AcornEmu, firmware et RAM B+, Elite, protocole de référence.

- [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` : scénario de préparation exact et capture du blocage ; aucune mesure sur l’écran de refus.

- [ ] Créer les états, captures, builds et résultats sous le dossier machine existant ; publier chaque résultat dans la ligne Référence.

- [x] Créer `docs/project/emulations/Acorn/BBC Micro Model B+/BBC.Micro.ModelBPlus.Corrections.md` : faits et pistes sans code ; campagne suspendue sur le refus du chargeur Elite.





## État de la relance



- BBC Micro Model A : six références remplacées.

- BBC Micro Model B : six références publiées.

- BBC Micro Model B+ : édition compatible sélectionnée, six références publiées ; correction du banc documentée, firmware inchangé.

- Suite de la campagne Acorn/Sega : reprise après résolution du scénario B+ ; aucune correction de production ni commit.





## Démarrage B+ demandé après suspension



- [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` : retirer le diagnostic de blocage ; garder le référentiel réservé aux scénarios et résultats.

- [x] Modifier `docs/project/emulations/Acorn/BBC Micro Model B+/BBC.Micro.ModelBPlus.Corrections.md` : consigner le test de compatibilité trouvé dans le chargeur original et établir s'il s'agit d'un défaut d'émulation ou d'une édition incompatible.

- [x] Modifier le banc Model B+ uniquement pour un diagnostic ciblé de l'identification MOS ; conserver le code à remplacer et le code nouveau dans le document machine avant application.

- [x] Appliquer la correction fondée sur le diagnostic, la documenter avant/après et vérifier le démarrage effectif du jeu ; ne pas falsifier la réponse matérielle.





- [x] Modifier le document B+ puis le banc `Bbc.Micro.ModelBPlus.Fps.Reference.cs` : mode PrepareCommand et option --media explicite ; constater INKEY(-256)=251 face au filtre 0/-1 du chargeur original.

- [x] Créer la capture de préparation d'une autre édition Elite déjà présente dans les médias ; vérifier graphiquement son démarrage avant de fixer le scénario B+.





## Reprise après validation du scénario B+



- [x] Modifier le banc B+ et son document machine : média local [!BOOT], commande RUN et état de vol validé ; aucune modification du firmware.

- [x] Créer les builds B+ courants en Debug, DebugOptimized et Release ; créer les six résultats sous Results et mettre à jour immédiatement la ligne Référence.

- [x] Compléter le document B+ avec les mesures et pistes sans code de production, puis préparer la machine suivante dans l'ordre du référentiel.





## BBC Master 128



- [x] Créer `artifacts/Tests_Machines/Acorn/BBC Master 128/Benchmarks/Bbc.Master.128.Fps.Reference.csproj` et `Bbc.Master.128.Fps.Reference.cs` : assemblage Master 128 conforme au catalogue, firmware original, jeu compatible et six configurations.

- [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` : scénario exact et capture vérifiée avant mesures.

- [x] Créer les états, captures, builds conservés et six résultats dans le dossier machine ; publier les FPS après chaque passage.

- [x] Créer `docs/project/emulations/Acorn/BBC Master 128/BBC.Master.128.Corrections.md` : problèmes et pistes sans code de production ; suspendre en cas de défaut, sauf préparation du scénario à corriger.





### Préparation Master sans sauvegarde complète



- [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Master 128/Benchmarks/Bbc.Master.128.Fps.Reference.cs` : démarrage interprété et entrées fixes avant chaque mesure, sans CaptureState/RestoreState machine ; sélectionner une édition Master et contrôler la capture de jeu.

- [x] Modifier `docs/project/emulations/Acorn/BBC Master 128/BBC.Master.128.Corrections.md` : distinguer l'absence de capacité de sauvegarde, le refus du logiciel et les défauts réellement démontrés ; renseigner le protocole froid.





# Travaux ajoutés après la campagne machines en cours



## Sauvegarde/restauration complète du BBC Master 128



- [ ] Modifier `docs/project/emulations/Acorn/BBC Master 128/BBC.Master.128.Corrections.md` : inventorier les états nécessaires et écrire les remplacements complets avant toute correction ; ne pas annoncer une sauvegarde machine partielle.

- [ ] Modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.State.cs` et les contrats/états Master effectivement concernés, après les avoir identifiés dans le document : raccorder capture et restauration complètes, incluant la cartographie et les composants Master.

- [ ] Modifier le test permanent Master approprié, identifié avant application dans le document machine : vérifier reprise CPU/RAM/vidéo/PCM et périphériques, puis consigner les résultats et remettre à jour les mesures affectées si nécessaire.



## Diagnostic précis du message Disc full



- [ ] Modifier `docs/project/emulations/Acorn/BBC Master 128/BBC.Master.128.Corrections.md` : relever avec la même image Elite 1984 [!BOOT] la commande ou opération DFS qui échoue, les paramètres, l'état du contrôleur et l'origine du message ; ne pas présenter le changement d'édition comme une explication.

- [ ] Modifier le banc Master `artifacts/Tests_Machines/Acorn/BBC Master 128/Benchmarks/Bbc.Master.128.Fps.Reference.cs` uniquement pour les traces ciblées nécessaires, puis retirer l'instrumentation non réutilisable après diagnostic.

- [ ] Modifier le document machine avec la cause vérifiée et, si une correction de production est justifiée, le code à remplacer et le code nouveau avant application et validation ciblée.





# Priorité immédiate confirmée — Master 128



La campagne FPS est interrompue après les deux passages Debug ; traiter ces corrections avant la suite. Debug dynarec déjà terminé : 9,399 FPS, publié par le banc.



- [x] Raccorder le contexte complet de l'assemblage Master de base.

  - [x] Modifier le document machine puis créer `src/RetroMediaLab.Chips/Timers/Hitachi/HD1468xx/HD146818/Contracts/Hd146818.State.cs` et `Services/Hd146818.State.cs`, et modifier `Constants/Hd146818Constants.cs` : capture/restauration versionnée des registres, phases, échéances et bus du RTC, sans réinitialiser son calendrier.

  - [x] Modifier le document machine puis créer `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/Common/Contracts/Master.Memory.State.cs` et `Master.Clock.State.cs` : mémoires Master, sélections et raccordement CMOS.

  - [x] Modifier le document machine puis `Services/MasterMemory.cs`, `Services/MasterClock.cs` et créer leurs partials `Master.Memory.State.cs`, `Master.Clock.State.cs` : restaurer les valeurs sans provoquer de nouveaux accès de bus.

  - [x] Modifier le document machine puis les fichiers de contexte du pointeur utilisateur BBC si ce périphérique est installé : garder ses mouvements et échéances dans le contexte machine.

  - [x] Modifier le document machine puis `BbcMicro/Common/Contracts/Bbc.Micro.State.cs` et `Services/BbcMicroMachine.State.cs` : inclure les contextes Master et leurs échéances, valider la configuration, activer la capacité du Master de base complet.

  - [x] Modifier ce suivi : remplacer les nouveaux tests permanents proposés par l’enregistrement puis le rechargement réel de la partie Elite, conformément à la demande explicite ; aucun test supplémentaire créé.

  - [x] Modifier le banc Master existant : état initial complet réutilisé après validation d'une reprise réelle avec Elite, puis reprise des six configurations avec le même état.

- [ ] Diagnostiquer Disc full en comparaison du B+ fonctionnel.

  - [ ] Modifier le document machine avec le relevé exact de l'opération DFS, ses paramètres et la réponse du même WD1770 ; examiner d'abord la sélection Master et l'appel logiciel avant d'incriminer le contrôleur partagé.

  - [ ] Modifier le banc Master pour les seules traces nécessaires, puis appliquer uniquement la correction démontrée et décrite avant/après dans le document.





## Diagnostic direct Disc full terminé



- [x] Modifier `docs/project/emulations/Acorn/BBC Master 128/BBC.Master.128.Corrections.md` : relever les appels privés du chargeur à &BE71/&BD14 et leur sens différent dans BASIC IV ; documenter OSFILE A=0 à &FFDD et la cause de l'incompatibilité.

- [x] Consigner dans ce suivi que la trace instrumentée et l'audit WD1770/MediaEngine sont devenus inutiles : lecture statique suffisante, conformément à la dernière demande utilisateur. Aucun correctif de contrôleur ni de firmware.

- [x] Terminer maintenant le raccordement des états Master/RTC et la reprise depuis un état complet, avant la suite des FPS.





## Vérification directe demandée par l'utilisateur



- [x] Modifier le document machine puis le banc Master : enregistrer la partie Elite dans `States/Bbc.Master.128.Elite.json` et recharger ce fichier pour les mesures.

- [x] Créer la sauvegarde complète avec Elite, puis la recharger en jeu ; pas de banc de validation supplémentaire.





Contexte Master appliqué, compilé Debug/Release, partie enregistrée puis rechargée dans les deux passages Debug ; CPU et vidéo initiaux identiques. Reprise des autres configurations depuis le même state.





## BBC Master ET



- [ ] Modifier `docs/project/emulations/Acorn/BBC Master ET/BBC.Master.ET.Corrections.md` : établir la configuration réelle du catalogue et les logiciels/supports utilisables avant de préparer le banc.

- [ ] Créer `artifacts/Tests_Machines/Acorn/BBC Master ET/Benchmarks/Bbc.Master.ET.Fps.Reference.csproj` et `Bbc.Master.ET.Fps.Reference.cs` : banc propre au ET et scénario graphique compatible.

- [ ] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` : scénario et capture avant mesure ; créer les builds et six résultats de référence dans le dossier machine, avec mise à jour immédiate.





## Périmètre BBC rectifié par l'utilisateur



Master ET et Master Compact sont retirés de la campagne et du référentiel ; leurs tâches de préparation ci-dessus sont annulées, sans supprimer les implémentations de production. La suite BBC est Master 512, Master Turbo puis B+ 128. Le B+ 64 correspond au banc B+ déjà mesuré ; pas de doublon de mesure pour cette même configuration.



- [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` : retirer ET/Compact et ajouter les trois configurations réellement demandées.

- [ ] Réutiliser ou créer le banc sous `artifacts/Tests_Machines/Acorn/BBC Master 512/Benchmarks/` après inventaire ciblé ; configurer le Master 128 avec son coprocesseur 80186 et un logiciel graphique réel.

- [ ] Créer ou compléter `docs/project/emulations/Acorn/BBC Master 512/BBC.Master.512.Corrections.md` : scénario, constats et pistes ; écrire la ligne de scénario avant mesures.

- [ ] Créer les six résultats Master 512 dans ses dossiers Reference/Results et publier chaque valeur immédiatement.

- [ ] Ajouter ensuite les actions concrètes du Master Turbo et du B+ 128 avant leurs mesures, en réutilisant les bancs existants.



## B+ 128 — préparation disponible pendant la recherche du logiciel Master 512

- [x] Créer `artifacts/Tests_Machines/Acorn/BBC Micro Model B+ 128/Benchmarks/Bbc.Micro.ModelBPlus128.Fps.Reference.csproj` et son source depuis le banc B+ : mémoire 128 Kio, chemins et identifiant propres.

- [x] Créer `docs/project/emulations/Acorn/BBC Micro Model B+ 128/BBC.Micro.ModelBPlus128.Corrections.md` : scénario Elite, état et constats avant publication des six mesures.

- [x] Créer la partie sauvegardée et la capture B+ 128, puis les six résultats Debug/DebugOptimized/Release interpréteur/dynarec.



## Périmètre rétabli à la demande utilisateur

Le Master 512 attend le média que l’utilisateur recherche. Master ET et Master Compact sont de nouveau inclus.

- [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` : rétablir les sections Master ET et Compact avec six cellules de référence.

- [ ] Créer leurs bancs propres sous `artifacts/Tests_Machines/Acorn/BBC Master ET/Benchmarks/` et `artifacts/Tests_Machines/Acorn/BBC Master Compact/Benchmarks/`, après sélection des logiciels compatibles ; ajouter les fichiers concrets avant réalisation.



## Master Turbo — réalisation

- [x] Préparer le banc et le scénario.

  - [x] Créer `docs/project/emulations/Acorn/BBC Master Turbo/BBC.Master.Turbo.Corrections.md` : configuration Master 128 + ADC06, logiciel Tube Elite 1986, limite actuelle de sauvegarde et pistes.

  - [x] Créer `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Benchmarks/Bbc.Master.Turbo.Fps.Reference.csproj` et `Bbc.Master.Turbo.Fps.Reference.cs` en réutilisant le banc Master ; sélectionner les deux CPU et relever l’activité native du parasite.

  - [x] Créer les trois builds Reference/Debug, Reference/DebugOptimized et Reference/Release ; conserver les binaires.

  - [x] Créer `ScreenShots/Bbc.Master.Turbo.Elite.Scene.F2.bmp` ; vérifier le vol et renseigner le scénario dans `docs/project/emulations/Tests.Machines.FPS.Reference.md`.

- [x] Créer les six résultats sous `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Results/Bbc.Master.Turbo.Reference.<Configuration>.<Mode>.json` et modifier immédiatement les tableaux du référentiel et du document machine.



## Médias Master 512 fournis

- [x] Modifier `docs/project/emulations/Acorn/BBC Master 512/BBC.Master.512.Corrections.md` : inventorier les quatre images DOS Plus/GEM désormais disponibles sous le dossier Master, et vérifier leur ouverture par le service de médias existant lors de la préparation du banc.



## Priorité immédiate — sauvegarde Turbo demandée

- [x] Raccorder le contexte complet Turbo avant les mesures restantes.

  - [x] Modifier `docs/project/emulations/Acorn/BBC Master Turbo/BBC.Master.Turbo.Corrections.md` : identifier les champs mutables Tube et Turbo, puis écrire les anciens et nouveaux codes avant application.

  - [x] Créer les contrats et services d’état de l’ULA Tube sous `src/RetroMediaLab.Chips/IO/Acorn/Tube/ULA/` après identification des fichiers exacts ; conserver les liaisons et restaurer sans faux échanges.

  - [x] Créer le contexte de la carte Turbo dans `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/Tube/` et modifier `TurboBoard.cs` : RAM, CPU, mapping ROM, reset et échéance.

  - [x] Modifier `BbcMicro/Common/Contracts/Bbc.Micro.State.cs` et `Services/BbcMicroMachine.State.cs` : inclure l’ULA et la carte Turbo ; activer uniquement une sauvegarde complète.

  - [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Benchmarks/Bbc.Master.Turbo.Fps.Reference.cs` : enregistrer la partie, la recharger pour les mesures, conserver les résultats précédents dans le document machine.

  - [x] Créer les builds dans les trois configurations et `States/Bbc.Master.Turbo.Elite.json`, puis remplacer les six références depuis cette même partie restaurée.



Fichiers exacts du contexte Tube/Turbo à créer, dans l’ordre du raccordement demandé :

- [x] Créer `src/RetroMediaLab.Chips/IO/Acorn/Tube/ULA/Contracts/Tube.Ula.State.cs` et `Services/Tube.Ula.State.cs` ; modifier `Constants/TubeConstants.cs` pour les versions.

- [x] Créer `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/Tube/Contracts/Turbo.Board.State.cs` et `Services/Turbo.Board.State.cs` ; rendre `TurboBoard` partielle.

- [x] Modifier les constantes, le contrat et le service d’état BBC pour intégrer les deux contextes.



## Priorité suivante demandée — interpréteur Debug Turbo

- [ ] Identifier le coût puis appliquer uniquement une correction démontrée.

  - [ ] Modifier `docs/project/emulations/Acorn/BBC Master Turbo/BBC.Master.Turbo.Corrections.md` : analyser le chemin 65C102/Clock/RunHostCycle et relever le coût réel ; ne pas présenter le seul écart Debug/Release comme un défaut matériel.

  - [ ] Ajouter dans ce document les fichiers précis, le code à remplacer et le code complet nouveau avant application du correctif retenu.

  - [ ] Modifier les seuls fichiers documentés du chemin interpréteur concerné, puis créer le build Debug et le résultat FPS depuis la même partie sauvegardée ; publier avant/après.



### Profilage ciblé interpréteur Turbo

- [ ] Créer `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Profiling/PerfView/` et les relevés `Bbc.Master.Turbo.Debug.Interpreter.etl` et `.log` avec PerfView sur la partie restaurée ; consigner les fonctions coûteuses dans le document machine.

- [x] Supprimer `Profiling/PerfView/PerfView.Help.log` après vérification de la syntaxe ; ce fichier d’aide n’est pas un résultat de profilage.



- [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Benchmarks/Bbc.Master.Turbo.Fps.Reference.cs` : option --profile, résultat distinct et aucune publication dans le référentiel pendant le profilage.



### Essai mesuré : entrée interpréteur directe

- [x] Modifier `docs/project/emulations/Acorn/BBC Master Turbo/BBC.Master.Turbo.Corrections.md` : documenter le garde-fou et le code avant/après de `Mos.6502.Clock.cs`.

- [x] Modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Clock/Mos.6502.Clock.cs` : éviter l’appel RunPortableClockPhase quand le dynarec n’est pas demandé.

- [ ] Créer le build candidat `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Current/Debug` en préservant le build précédent `Reference/Debug/Current`, puis compléter les mesures comparées dans le document machine ; conserver seulement un gain confirmé.



## Finalisation Turbo demandée — aucune optimisation supplémentaire

- [x] Terminer les six mesures et vérifier la reprise.

  - [x] Modifier `Results/Bbc.Master.Turbo.Reference.Debug.Interpreter.json` et le référentiel : retenir le passage B2 réel du correctif conservé, dont les données sont préservées, puis consigner A/B/B/A dans le document machine.

  - [x] Créer les trois builds Turbo avec le contexte complet et le garde-fou conservé, en préservant les références antérieures.

  - [x] Créer les cinq résultats restants depuis `States/Bbc.Master.Turbo.Elite.json` et modifier les tableaux immédiatement après chaque mesure.

  - [x] Modifier le document machine avec les vérifications des six modes, empreintes et activité native ; contrôler les différences de fichiers et laisser les builds réutilisables.

  - [x] Supprimer `Profiling/PerfView/PerfView.Help.log` et les exports vides produits pendant la vérification de l’outil ; conserver le relevé ETL identifiable pour analyse ultérieure.



Turbo : six passages depuis sauvegarde terminés ; trois builds et capture conservés. Export PerfView sans piles exploitables, limitation notée ; recherche supplémentaire abandonnée à la demande utilisateur. La campagne générale reste active ; prochain banc : Master 512 avec les médias DOS Plus/GEM fournis.



## Master 512 — démarrage des médias fournis

- [ ] Préparer le scénario graphique du 80186.

  - [x] Modifier `docs/project/emulations/Acorn/BBC Master 512/BBC.Master.512.Corrections.md` : configuration Master + 80186, ROM et procédure DOS du BIOS existant.

  - [x] Créer `artifacts/Tests_Machines/Acorn/BBC Master 512/Benchmarks/Bbc.Master.512.Fps.Reference.csproj` et `Bbc.Master.512.Fps.Reference.cs` depuis les helpers Master ; lecteur DOS Plus réel et sélection des deux CPU.

  - [ ] Créer le build `artifacts/Tests_Machines/Acorn/BBC Master 512/Current/Release` et la capture `ScreenShots/Bbc.Master.512.Boot.bmp`, puis `ScreenShots/Bbc.Master.512.Dos.bmp` ; vérifier le démarrage avant de mesurer.

  - [ ] Modifier le même banc et le document machine avec le lancement GEM à partir des images fournies, après observation du démarrage DOS ; préciser les modifications avant application.

- [ ] Créer les trois builds, la scène et les six résultats, puis compléter les références ; ajouter les fichiers concrets avant la réalisation du scénario final.



## Campagne suspendue — défaut Master 512

- [ ] Diagnostiquer et corriger la première faute DOS Plus avant reprise des FPS.

  - [x] Modifier `docs/project/emulations/Acorn/BBC Master 512/BBC.Master.512.Corrections.md` : consigner le démarrage Tube et l’erreur d’opcode invalide, avec capture.

  - [ ] Modifier le banc Master 512 et, seulement si nécessaire, ajouter un point de diagnostic temporaire documenté sur la faute CPU ; enregistrer la première adresse et les octets, puis enlever l’instrumentation après diagnostic.

  - [ ] Modifier le document machine avec la cause et les anciens/nouveaux codes avant application de la correction démontrée ; vérifier la reprise DOS/GEM ensuite.



### Diagnostic temporaire de la première interruption 6

- [x] Modifier `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Cpu.80186.cs` : callback interne temporaire au début de Interrupt, avant modification des registres, avec documentation avant/après.

- [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Master 512/Benchmarks/Bbc.Master.512.Fps.Reference.cs` : option --trace-first-fault, relevé CS:IP/octets/registres et RAM au premier vecteur 6, arrêt immédiat du passage et libération dans finally.

- [ ] Créer le build Release de diagnostic et `Results/Bbc.Master.512.FirstFault.json` avec l’image RAM associée ; consigner la cause dans le document machine.

- [ ] Supprimer ensuite le callback temporaire CPU et le mode de trace du banc, ainsi que l’image RAM si ses données utiles ont été consolidées.



- [ ] Modifier temporairement `Cpu.80186.cs` et le banc Master 512 : tampon circulaire des 4096 derniers pas CPU avec registres, code et pile ; écrire `Results/Bbc.Master.512.FirstFault.History.json` avant le premier vecteur 6, puis supprimer les deux callbacks après diagnostic.



- [ ] Modifier temporairement `Master512Board.cs` et le banc : observer la première écriture changeant le code 5FFFB, avec adresse bus originale, index RAM et registre CS:IP ; créer les relevés WriteWatch, puis retirer le callback et les sources de trace après consolidation.



## Reprise Master 512 — logiciel compatible documenté

- [x] Retirer les sondes temporaires après consolidation du diagnostic.

  - [x] Modifier `Cpu.80186.cs` : retirer InstructionDiagnostic et InterruptDiagnostic et leurs appels, sans modifier l’exécution CPU.

  - [x] Modifier `Master512Board.cs` : retirer WriteDiagnostic sans changer la cartographie matérielle.

  - [x] Modifier le banc Master 512 : retirer les traces opt-in et leurs captures RAM après consolidation ; conserver son ouverture des médias et son finally.

- [x] Créer `artifacts/References/Machines/Acorn/BBC Master 512/512gemdiscs.zip` depuis l’URL 8BS exacte déjà consignée ; extraire l’édition DOS Plus 2.1 compatible sans modifier ses octets et compléter le document machine avec ses empreintes.

- [x] Modifier le banc avec cette édition et la recette GEM déjà validée dans la documentation ; renseigner le scénario avant les mesures.



## Scène graphique Master 512

- [x] Modifier le banc Master 512 et le document machine : lancement direct GEM PAINT depuis le disque B, capture de l’application avant de définir le scénario de tracé.

- [x] Modifier le même banc avec un parcours souris reproductible par frame et créer les captures de tracé/persistance ; ne mesurer qu’après observation de la scène graphique.



- [x] Modifier `Bbc.Master.512.Fps.Reference.cs` : entrées souris préconstruites, carré fermé de 80 unités par côté, bouton gauche maintenu pendant le tracé ; créer `ScreenShots/Bbc.Master.512.Paint.Stroke.bmp` puis `Paint.Persist.bmp` après déplacement du curseur et vérifier la marque persistante.



## Mesures Master 512 — scène validée

- [x] Préparer les références et les builds finaux.

  - [x] Modifier `docs/project/emulations/Acorn/BBC Master 512/BBC.Master.512.Corrections.md` : consolider le diagnostic, le code final du banc et la scène Paint persistante, sans conserver les versions successives d’instrumentation retirées.

  - [x] Modifier `Bbc.Master.512.Fps.Reference.cs` : calendrier émulé initial déterministe, empreintes des registres/RAM initiaux et progression du chargement ; aucun changement de production.

  - [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` : scénario Master 512 avec DOS Plus 2.1, GEM Paint et tracé actif avant mesures.

  - [x] Créer les trois builds Master 512 dans Current/Debug, Current/DebugOptimized et Current/Release ; les conserver pour réutilisation.

- [x] Créer les six résultats Master 512 sous Results et modifier immédiatement les valeurs du référentiel et du document machine.

- [x] Modifier le document machine avec les contrôles des six modes et supprimer les images RAM/historiques temporaires consolidés, sans toucher aux médias ni aux builds.



## Contrôle d’activité native Master 512

- [x] Modifier le banc Master 512 et le document machine : conserver les valeurs observées (frames, compteurs des deux moteurs, registres et état des caches) lorsque la validation native échoue ; créer le relevé NativeActivity et sa capture sans publier un FPS invalide.

- [x] Créer le build Release du banc et refaire ce seul passage pour établir la cause, puis documenter la correction démontrée avant de modifier une puce.



- [x] Modifier le banc Master 512 et le document : distinguer absence de natif 80186 et repli mesuré du CPU hôte, conformément au protocole qui demande de signaler les replis ; conserver les compteurs avant/après et les indicateurs explicites dans chaque JSON. Aucun mécanisme de repli ajouté au produit.



## Master ET — scénario et six références

- [x] Préparer le jeu sur le modèle réellement fourni par AcornEmu.

  - [x] Créer `artifacts/Tests_Machines/Acorn/BBC Master ET/Benchmarks/Bbc.Master.ET.Fps.Reference.csproj` et `Bbc.Master.ET.Fps.Reference.cs` : réutiliser le parcours BBC, ROM ET originales, Rocket Raid GameROM locale, état complet existant et libération en finally.

  - [x] Créer le build Release sous `artifacts/Tests_Machines/Acorn/BBC Master ET/Current/Release`, puis les captures sous `ScreenShots` et l'état de jeu sous `States` ; vérifier la scène avant les mesures.

  - [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` : scénario ET, ROM et logiciel réellement utilisés ; créer `docs/project/emulations/Acorn/BBC Master ET/BBC.Master.ET.Corrections.md` avec les constats et pistes utiles.

- [x] Mesurer les six configurations.

  - [x] Créer les builds Debug et DebugOptimized dans `artifacts/Tests_Machines/Acorn/BBC Master ET/Current/` ; conserver les trois builds.

  - [x] Créer les six JSON `Results/Bbc.Master.ET.Reference.<configuration>.<mode>.json`, modifier les références et le document machine après chaque passage.

  - [x] Modifier le document machine avec le contrôle des empreintes, moteurs et limites observées.


### Invocation du moteur ET
- [x] Modifier `artifacts/Tests_Machines/Acorn/BBC Master ET/Benchmarks/Bbc.Master.ET.Fps.Reference.cs` : passer les valeurs existantes minuscules interpreter/dynarec dans SetOption, puis reconstruire les trois configurations.

## Master Compact — scénario et six références
- [x] Préparer le scénario graphique du Compact.
  - [x] Créer `artifacts/Tests_Machines/Acorn/BBC Master Compact/Benchmarks/Bbc.Master.Compact.Fps.Reference.csproj` et `Bbc.Master.Compact.Fps.Reference.cs` : ROM Compact originales et média compatible local, parcours de jeu reproductible et finally.
  - [x] Créer le build Release sous Current/Release et les captures de jeu sous ScreenShots ; consigner le scénario dans `docs/project/emulations/Tests.Machines.FPS.Reference.md` avant mesure.
  - [x] Créer `docs/project/emulations/Acorn/BBC Master Compact/BBC.Master.Compact.Corrections.md` : constats et pistes ; documenter le code avant/après si une correction de production est nécessaire.
- [x] Mesurer les références Compact.
  - [x] Créer les builds Debug et DebugOptimized sous Current, conserver les trois builds.
  - [x] Créer les six JSON Results/Bbc.Master.Compact.Reference.<configuration>.<mode>.json ; modifier le référentiel et le document machine après chaque passage.
  - [x] Modifier le document machine avec les contrôles des empreintes et de l'activité native.

### Initialisation EEPROM Compact
- [x] Créer `docs/project/emulations/Acorn/BBC Master Compact/BBC.Master.Compact.Corrections.md` avec le message initial Options reset et le code du banc avant/après ; modifier le banc pour effectuer le reset demandé par le firmware, puis reconstruire Release et vérifier la capture de jeu.

- [x] Modifier le banc Compact et son document : envoyer Espace, comme indiqué par la page de commandes, puis vérifier la capture de jeu.

## Acorn System — scénarios et capacités effectives
- [ ] Préparer les mesures des cinq modèles System dans l'ordre du référentiel.
  - [x] Modifier `docs/project/emulations/Acorn/Acorn System 1/Acorn.System1.Corrections.md` : consigner le scénario logiciel et la capacité graphique effectivement exposée par AcornEmu ; ajouter les fichiers concrets du banc avant sa création selon cette capacité.

### Acorn System 2 — logiciel graphique
- [x] Créer `docs/project/emulations/Acorn/Acorn System 2/Acorn.System2.Corrections.md` : distinguer le démarrage COS/BASIC validé historiquement du logiciel graphique nécessaire à cette campagne ; ne pas publier le moniteur au repos comme FPS de jeu.
### Acorn System 3 — scénario disque disponible
- [x] Préparer Space Invaders du disque System 3 Utilities existant.
  - [x] Créer `artifacts/Tests_Machines/Acorn/Acorn System 3/Benchmarks/Acorn.System3.Fps.Reference.csproj` et `Acorn.System3.Fps.Reference.cs` : moniteur DOS40, VDU40 et disque original via MediaEngine, lancement du fichier SPACEIN par le clavier normal.
  - [x] Créer le build Release sous Current/Release et une capture de jeu sous ScreenShots ; inscrire le scénario dans le référentiel avant mesure et les constats dans `docs/project/emulations/Acorn/Acorn System 3/Acorn.System3.Corrections.md`.
  - [x] Créer les builds Debug et DebugOptimized et les six résultats Results/Acorn.System3.Reference.<configuration>.<mode>.json ; actualiser les valeurs immédiatement.
  - [x] Modifier le document machine avec les contrôles des empreintes et de l'activité native.

### Saisie ASCII du banc System 3
- [x] Modifier `artifacts/Tests_Machines/Acorn/Acorn System 3/Benchmarks/Acorn.System3.Fps.Reference.cs` et son document : remplacer F24 par une source imprimable reconnue, reconstruire Release et vérifier le lancement du jeu.

- [x] Modifier le banc System 3 et son document : employer le nom qualifié `x.SPACEIN` du catalogue original, reconstruire Release et vérifier la capture.

- [x] Modifier le banc System 3 et son document : remplacer le nom BBC erroné par `*USEx` puis `LOAD "SPACEIN"`, conformément au manuel System DOS ; reconstruire et vérifier le jeu.

### Acorn System 4 — Space Invaders
- [x] Préparer et mesurer le profil System 4.
  - [x] Créer `artifacts/Tests_Machines/Acorn/Acorn System 4/Benchmarks/Acorn.System4.Fps.Reference.csproj` et `Acorn.System4.Fps.Reference.cs` : reprise du scénario System 3 avec les paramètres effectifs System 4, dans son propre banc.
  - [x] Créer les trois builds Current/Debug, Current/DebugOptimized et Current/Release, puis la capture ScreenShots/Acorn.System4.SpaceInvaders.Scene.bmp ; renseigner le scénario du référentiel et `docs/project/emulations/Acorn/Acorn System 4/Acorn.System4.Corrections.md` avant mesure.
  - [x] Créer les six JSON Results/Acorn.System4.Reference.<configuration>.<mode>.json ; actualiser les valeurs immédiatement.
  - [x] Modifier le document machine avec les contrôles des empreintes, moteurs et limites observées.

### Acorn System 5 — logiciel graphique VDU80
- [x] Préparer le scénario du profil Fast6502A/VDU80.
  - [x] Créer `docs/project/emulations/Acorn/Acorn System 5/Acorn.System5.Corrections.md` : identifier le logiciel compatible dans les médias et documentations existants, ses commandes et les limites ; ajouter les fichiers concrets du banc avant réalisation.

- [x] Préparer et mesurer ZOMBY sur le System 5.
  - [x] Créer `artifacts/Tests_Machines/Acorn/Acorn System 5/Benchmarks/Acorn.System5.Fps.Reference.csproj` et `Acorn.System5.Fps.Reference.cs` : montage Fast6502A, NOS80, VDU80 et disque original ; chargement normal ATBASIC/ZOMBY et finally.
  - [x] Créer le build Current/Release et la capture ScreenShots/Acorn.System5.Zomby.Scene.bmp ; renseigner le scénario du référentiel et le document machine après vérification.
  - [x] Créer les builds Current/Debug et Current/DebugOptimized et les six JSON Results/Acorn.System5.Reference.<configuration>.<mode>.json ; actualiser les valeurs immédiatement.
  - [x] Modifier le document machine avec les contrôles des empreintes, moteurs et limites observées.

- [x] Modifier le banc System 5 et son document : attendre 1500 champs après RUN, reconstruire Release et vérifier si le plateau apparaît avant toute mesure.

### Blocage ZOMBY System 5
- [x] Diagnostiquer avant FPS.
  - [x] Modifier temporairement le banc System 5 avec le relevé CPU et RAM hors mesure ; créer Results/Acorn.System5.Zomby.Diagnostic.json et Zomby.Ram.bin après 1500 champs et consigner la cause établie dans le document machine.
  - [x] Supprimer le code de relevé et le fichier RAM temporaire après consolidation ; poursuivre seulement avec un scénario graphique valide.

- [x] Modifier le banc System 5 et son document : initialiser la graine RND par la commande BASIC documentée `!8=1;?12=0`, sans modifier le logiciel ; reconstruire et vérifier le plateau.

- [x] Supprimer `artifacts/Tests_Machines/Acorn/Acorn System 5/Results/Acorn.System5.Zomby.Diagnostic.json` après consolidation, en même temps que le relevé RAM temporaire ; conserver les captures et builds.

### Acorn Atom — jeu graphique
- [x] Préparer le scénario Atom.
  - [x] Créer `docs/project/emulations/Acorn/Acorn Atom/Acorn.Atom.Corrections.md` : identifier ROM et jeu local, reprendre le montage du catalogue et documenter les problèmes et pistes ; ajouter les fichiers concrets du banc avant réalisation.

- [x] Préparer et mesurer Galaxians sur Atom.
  - [x] Créer `artifacts/Tests_Machines/Acorn/Acorn Atom/Benchmarks/Acorn.Atom.Fps.Reference.csproj` et `Acorn.Atom.Fps.Reference.cs` : montage Atom/Disc Pack existant, image originale via MediaEngine et lancement par clavier, finally.
  - [x] Créer le build Current/Release et la capture ScreenShots/Acorn.Atom.Galaxians.Scene.bmp ; renseigner le scénario du référentiel après vérification.
  - [x] Créer les builds Current/Debug et Current/DebugOptimized et les six JSON Results/Acorn.Atom.Reference.<configuration>.<mode>.json ; actualiser les valeurs immédiatement.
  - [x] Modifier le document machine avec les contrôles des empreintes, moteurs et limites observées.

- [x] Modifier le banc Atom et son document : frappe 6 champs, Retour 12 et relachement 6 ; reconstruire Release et verifier les commandes avant FPS.

- [x] Modifier le banc Atom et son document : essayer la touche 1 apres presentation, reconstruire Release et verifier la capture de partie avant FPS.

- [x] Modifier le banc Atom et son document : remplacer 1 par A, commande un joueur etablie dans le code original ; reconstruire Release et verifier la capture.

- [x] Modifier le banc Atom et son document : verifier la scene 600 champs apres A avant de publier des FPS ; reconstruire Release et conserver la capture.

### Acorn Electron — jeu graphique
- [x] Preparer le scenario Electron.
  - [x] Creer `docs/project/emulations/Acorn/Acorn Electron/Acorn.Electron.Corrections.md` : identifier ROM et jeu local, reprendre le montage du catalogue et documenter les problemes et pistes ; ajouter les fichiers concrets du banc avant realisation.
### Coherence des chemins de conservation
- [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md`, methode point 3 : preciser Current/{configuration} pour les nouveaux builds et la conservation des anciens builds valides Reference/{configuration}, conformement aux dossiers effectivement utilises.

- [x] Preparer et mesurer Elite sur Electron.
  - [x] Creer `artifacts/Tests_Machines/Acorn/Acorn Electron/Benchmarks/Acorn.Electron.Fps.Reference.csproj` et `Acorn.Electron.Fps.Reference.cs` : montage Electron, UEF originale via MediaEngine et transport cassette, frappe des contacts physiques et finally.
  - [x] Creer le build Current/Release et les captures de chargement/jeu sous ScreenShots ; verifier le chargement puis inscrire le scenario dans le referentiel avant FPS.
  - [x] Creer les builds Current/Debug et Current/DebugOptimized et les six JSON Results/Acorn.Electron.Reference.<configuration>.<mode>.json ; actualiser les valeurs immediatement.
  - [x] Modifier le document machine avec les controles des empreintes, moteurs et limites observees.

- [x] Modifier `artifacts/Tests_Machines/Acorn/Acorn Electron/Benchmarks/Acorn.Electron.Fps.Reference.cs` : utiliser le contrat synchrone existant IEmulatorTapeTransport (ExecuteTape/TapeState), puis compiler le banc Release.

- [x] Modifier le banc Electron et son document : ajouter N, Espace et FUNC-1 (Tab+1), reconstruire Release et verifier la capture du vol avant les six FPS.

### Acorn Archimedes — reprise du banc existant
- [x] Preparer les references ARM de la machine.
  - [x] Modifier `docs/project/emulations/Acorn/Acorn Archimedes/Acorn.Archimedes.Corrections.md` : reprendre le scenario logiciel, les ROM, etats et captures existants valides et les problemes/pistes ; preciser les fichiers du banc avant son adaptation au protocole 10 s + 30 s.

- [x] Preparer et mesurer Elite sur Archimedes ARM2.
  - [x] Creer `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Benchmarks/Archimedes.Fps.Reference.csproj` et `Archimedes.Fps.Reference.cs` : montage et ROM existants, ADF originale via MediaEngine, lancement par clavier, compteurs VIDC et finally ; conserver le banc historique de bureau.
  - [x] Creer le build Current/Release et les captures de bureau/jeu sous ScreenShots ; verifier le lancement et renseigner le scenario du referentiel avant FPS.
  - [x] Creer les builds Current/Debug et Current/DebugOptimized et les six JSON Results/Archimedes.Reference.<configuration>.<mode>.json ; actualiser les valeurs immediatement.
  - [x] Modifier le document machine avec les controles des empreintes, moteurs et limites observees.

- [x] Modifier le banc Archimedes et son document : ajouter Retour apres la commande Filer_Run, reconstruire Release et verifier la capture du jeu.

- [x] Modifier le banc Archimedes et son document : initialiser les ressources !System de la disquette avec Filer_Boot avant Filer_Run ; reconstruire Release et verifier la capture.

- [x] Modifier le banc Archimedes et son document : selectionner l'icone Jameson avec la souris emulee, conserver la capture et verifier l'entree en partie.

- [x] Modifier le deplacement du pointeur dans Archimedes.Fps.Reference.cs et le document machine : trois paquets dans la plage -64..63, avant le clic Select ; reconstruire et verifier la capture.

- [x] Modifier le dernier deplacement du banc Archimedes : viser le pictogramme du vaisseau, a droite du libelle Jameson ; reconstruire et verifier la capture.

- [x] Creer artifacts/References/Machines/Acorn/Acorn Archimedes/Elite.Flight.Training.Manual.pdf depuis le manuel archive, puis renseigner dans le document machine et le banc la saisie manuelle demandee par cette edition.

- [x] Modifier le document et le banc Archimedes : saisir le mot releve dans le manuel (page 28, paragraphe 2, ligne 3, mot 2), puis F1 pour lancer le vaisseau ; reconstruire Release et verifier la capture du vol.

- [x] Supprimer, apres validation du scenario ARM, les rendus temporaires Temporary/Elite.Manual.Page*.png du dossier Archimedes ; conserver le manuel PDF de reference.

- [x] Modifier le banc Archimedes et son document : quitter la presentation 3D par Espace avant F1, puis verifier la capture du vol.

### Acorn A3000
- [x] Preparer et mesurer le jeu de la machine.
  - [x] Creer `docs/project/emulations/Acorn/Acorn A3000/Acorn.A3000.Corrections.md` avec le montage, les constats et pistes ; creer `artifacts/Tests_Machines/Acorn/Acorn A3000/Benchmarks/A3000.Fps.Reference.csproj` et `A3000.Fps.Reference.cs` a partir du banc ARM2 en adaptant MEMC1A, un lecteur et absence de port serie.
  - [x] Creer le build Current/Release et les captures de lancement/vol sous ScreenShots ; verifier la recette et inscrire le scenario dans le referentiel avant FPS.
  - [x] Creer les builds Current/DebugOptimized et Current/Debug, puis les six JSON Results/A3000.Reference.<configuration>.<mode>.json et actualiser les deux documents a chaque passage.
  - [x] Modifier le document machine avec les controles des six empreintes, des compteurs et les pistes constatees.

### Acorn A3010
- [x] Preparer et mesurer le jeu de la machine ARM250.
  - [x] Creer `docs/project/emulations/Acorn/Acorn A3010/Acorn.A3010.Corrections.md`, `artifacts/Tests_Machines/Acorn/Acorn A3010/Benchmarks/A3010.Fps.Reference.csproj` et `A3010.Fps.Reference.cs` : montage A3010Machine existant, media original, reprise du contexte de bureau existant compatible et creation d'un contexte de jeu complet par les API existantes ; finally.
  - [x] Creer le build Current/Release, les captures ScreenShots et le contexte States/A3010.Elite.bin ; verifier le lancement du jeu et publier le scenario dans le referentiel.
  - [x] Creer les builds Current/DebugOptimized et Current/Debug, puis les six JSON Results/A3010.Reference.<configuration>.<mode>.json avec reprise identique ; publier chaque resultat immediatement.
  - [x] Modifier le document machine avec les controles de restauration, empreintes, compteurs et les pistes constatees.

- [x] Modifier le document et le banc A3010 : ajouter le mode explicite PrepareCold apres refus de l'ancien contexte de bureau ; creer le contexte de jeu avec le moteur actuel, sans contourner la validation ni migrer l'ancien fichier.

- [x] Modifier le document et le banc A3010 avec le mot correspondant a sa demande propre (page 25 / paragraphe 1 / ligne 4 / mot 4) ; rendre temporairement la page du manuel, corriger la saisie et recreer le contexte de jeu apres verification visuelle, puis supprimer le rendu temporaire.

### Acorn A3020
- [x] Preparer et mesurer le jeu de la machine ARM250.
  - [x] Creer `docs/project/emulations/Acorn/Acorn A3020/Acorn.A3020.Corrections.md`, `artifacts/Tests_Machines/Acorn/Acorn A3020/Benchmarks/A3020.Fps.Reference.csproj` et `A3020.Fps.Reference.cs` : montage A3020Machine existant, media original, controle de l'ancien contexte de bureau et creation d'un contexte de jeu avec les API existantes ; finally.
  - [x] Creer le build Current/Release, les captures ScreenShots et le contexte States/A3020.Elite.bin ; verifier le lancement du jeu et publier le scenario dans le referentiel.
  - [x] Creer les builds Current/DebugOptimized et Current/Debug, puis les six JSON Results/A3020.Reference.<configuration>.<mode>.json avec reprise identique ; publier chaque resultat immediatement.
  - [x] Modifier le document machine avec les controles de restauration, empreintes, compteurs et les pistes constatees.

### Acorn A4000
- [x] Preparer et mesurer le jeu de la machine ARM250.
  - [x] Creer `docs/project/emulations/Acorn/Acorn A4000/Acorn.A4000.Corrections.md`, `artifacts/Tests_Machines/Acorn/Acorn A4000/Benchmarks/A4000.Fps.Reference.csproj` et `A4000.Fps.Reference.cs` : montage A4000Machine existant, media original, controle de l'ancien contexte de bureau et creation d'un contexte de jeu avec les API existantes ; finally.
  - [x] Creer le build Current/Release, les captures ScreenShots et le contexte States/A4000.Elite.bin ; verifier le lancement du jeu et publier le scenario dans le referentiel.
  - [x] Creer les builds Current/DebugOptimized et Current/Debug, puis les six JSON Results/A4000.Reference.<configuration>.<mode>.json avec reprise identique ; publier chaque resultat immediatement.
  - [x] Modifier le document machine avec les controles de restauration, empreintes, compteurs et les pistes constatees.

### Acorn System 2 - logiciel graphique restant
- [ ] Etablir un scenario logiciel compatible avec le materiel catalogue.
  - [x] Modifier `docs/project/emulations/Acorn/Acorn System 2/Acorn.System2.Corrections.md` apres examen du montage existant, des interfaces cassette et des logiciels locaux : relever un chemin de chargement normal pour le jeu graphique existant, ou preciser les elements reellement manquants sans inventer de lecteur ou de BIOS.

### Sega - scenarios de reference
- [ ] Preparer les mesures des machines SegaEmu.
  - [ ] Modifier les documents machine Sega existants appropries apres inventaire cible des bancs, etats et medias ; retenir les scenarios graphiques et leurs fichiers a reutiliser avant de lancer les mesures, puis ajouter les actions concretes de chaque banc a la suite du suivi.

### Sega SG-1000
- [x] Mesurer Safari Hunting depuis la reference existante.
  - [x] Creer `docs/project/emulations/Sega/SG1000/SG1000.Corrections.md`, `artifacts/Tests_Machines/Sega/SG1000/Benchmarks/SG1000.Fps.Reference.csproj` et `SG1000.Fps.Reference.cs` : configuration et etat existants, cartouche originale, selection effective Z80, compteur video des images terminees, chauffe 10 s puis 30 s ; finally.
  - [x] Creer le build Current/Release ; verifier le chargement, la recapture exacte et la scene conservee avant de renseigner le scenario du referentiel.
  - [x] Creer les builds Current/DebugOptimized et Current/Debug, les six JSON Results/SG1000.Reference.<configuration>.<mode>.json et mettre a jour les documents a chaque passage.
  - [x] Modifier le document machine avec les controles des empreintes, moteurs et les pistes constatees.

- [x] Debloquer la compilation SegaEmu sans changer les algorithmes.
  - [x] Creer `docs/project/emulations/Sega/MegaDrive/MegaDrive.Corrections.md` avec les deux Dispose de MdCartridge, la cause CS0111 et le code conserve ; supprimer uniquement la seconde occurrence obsolete dans `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Cartridge/Md.Cartridge.cs`, qui oubliait de liberer le SVP.
  - [x] Recreer le build SG1000 Current/Release et reprendre la verification de l'etat graphique avant les mesures.

- [x] Modifier `docs/project/emulations/Sega/MegaDrive/MegaDrive.Corrections.md` avec CS0103 et le code avant/apres ; remplacer seulement l'appel orphelin ggenie_shutdown() par _gameGenie.Dispose() dans `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Cartridge/MdCartridge.Hardware.cs`, puis reprendre la compilation ciblee.

### Sega SC-3000
- [x] Mesurer Safari Hunting depuis la reference existante de cette machine.
  - [x] Creer `docs/project/emulations/Sega/SC3000/SC3000.Corrections.md`, `artifacts/Tests_Machines/Sega/SC3000/Benchmarks/SC3000.Fps.Reference.csproj` et `SC3000.Fps.Reference.cs` : configuration Sc3000 et etat graphique propre existants, cartouche originale, selection effective Z80, chauffe 10 s puis 30 s ; finally.
  - [x] Creer le build Current/Release ; verifier le chargement, la recapture exacte et la scene conservee avant de renseigner le scenario du referentiel.
  - [x] Creer les builds Current/DebugOptimized et Current/Debug, les six JSON Results/SC3000.Reference.<configuration>.<mode>.json et mettre a jour les documents a chaque passage.
  - [x] Modifier le document machine avec les controles des empreintes, moteurs et les pistes constatees.

### Sega Mark III
- [x] Mesurer Space Harrier depuis la reference existante de cette machine.
  - [x] Creer `docs/project/emulations/Sega/MarkIII/MarkIII.Corrections.md`, `artifacts/Tests_Machines/Sega/MarkIII/Benchmarks/MarkIII.Fps.Reference.csproj` et `MarkIII.Fps.Reference.cs` : configuration MarkIII et etat graphique propre existants, cartouche originale, selection effective Z80, chauffe 10 s puis 30 s ; finally.
  - [x] Creer le build Current/Release ; verifier le chargement, la recapture exacte et la scene conservee avant de renseigner le scenario du referentiel.
  - [x] Creer les builds Current/DebugOptimized et Current/Debug, les six JSON Results/MarkIII.Reference.<configuration>.<mode>.json et mettre a jour les documents a chaque passage.
  - [x] Modifier le document machine avec les controles des empreintes, moteurs et les pistes constatees.

### Sega Master System
- [x] Mesurer Space Harrier depuis la reference existante de cette machine.
  - [x] Creer `docs/project/emulations/Sega/MasterSystem/MasterSystem.Corrections.md`, `artifacts/Tests_Machines/Sega/MasterSystem/Benchmarks/MasterSystem.Fps.Reference.csproj` et `MasterSystem.Fps.Reference.cs` : configuration MasterSystem et etat graphique propres existants, BIOS original via FirmwarePaths sans copie, cartouche originale, selection effective Z80, chauffe 10 s puis 30 s ; finally.
  - [x] Creer le build Current/Release ; verifier le chargement, la recapture exacte et la scene conservee avant de renseigner le scenario du referentiel.
  - [x] Creer les builds Current/DebugOptimized et Current/Debug, les six JSON Results/MasterSystem.Reference.<configuration>.<mode>.json et mettre a jour les documents a chaque passage.
  - [x] Modifier le document machine avec les controles des empreintes, moteurs et les pistes constatees.

### Sega Master System II
- [x] Mesurer Space Harrier depuis la reference existante de cette machine.
  - [x] Creer `docs/project/emulations/Sega/MasterSystemII/MasterSystemII.Corrections.md`, `artifacts/Tests_Machines/Sega/MasterSystemII/Benchmarks/MasterSystemII.Fps.Reference.csproj` et `MasterSystemII.Fps.Reference.cs` : configuration MasterSystemII, contexte propre, BIOS original Alex Kidd via FirmwarePaths sans copie, cartouche originale, selection effective Z80, chauffe 10 s puis 30 s ; finally.
  - [x] Creer le build Current/Release ; verifier le chargement, la recapture exacte et la scene conservee avant de renseigner le scenario du referentiel.
  - [x] Creer les builds Current/DebugOptimized et Current/Debug, les six JSON Results/MasterSystemII.Reference.<configuration>.<mode>.json et mettre a jour les documents a chaque passage.
  - [x] Modifier le document machine avec les controles des empreintes, moteurs et les pistes constatees.

### Sega Game Gear
- [x] Mesurer Lemmings depuis la reference existante de cette machine.
  - [x] Creer `docs/project/emulations/Sega/GameGear/GameGear.Corrections.md`, `artifacts/Tests_Machines/Sega/GameGear/Benchmarks/GameGear.Fps.Reference.csproj` et `GameGear.Fps.Reference.cs` : configuration GameGear, contexte propre, BIOS original via FirmwarePaths sans copie, cartouche originale, selection effective Z80, chauffe 10 s puis 30 s ; finally.
  - [x] Creer le build Current/Release ; verifier le chargement, la recapture exacte et la scene conservee avant de renseigner le scenario du referentiel.
  - [x] Creer les builds Current/DebugOptimized et Current/Debug, les six JSON Results/GameGear.Reference.<configuration>.<mode>.json et mettre a jour les documents a chaque passage.
  - [x] Modifier le document machine avec les controles des empreintes, moteurs et les pistes constatees.

### Espace de compilation - conservation des builds
- [x] Recuperer un espace disponible sans supprimer de build ni changer les octets des symboles.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master 512/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master 512/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master 512/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master 512/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master 512/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master 512/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master 512/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master 512/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master 512/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master 512/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master 512/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master ET/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master ET/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master ET/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master ET/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master ET/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master ET/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master ET/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master ET/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master ET/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master ET/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master ET/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Compact/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Compact/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Compact/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Compact/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Compact/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Compact/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Compact/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Compact/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Compact/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Compact/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/BBC Master Compact/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 3/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 3/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 3/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 3/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 3/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 3/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 3/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 3/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 3/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 3/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 3/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 4/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 4/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 4/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 4/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 4/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 4/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 4/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 4/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 4/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 4/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 4/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 5/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 5/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 5/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 5/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 5/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 5/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 5/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 5/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 5/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 5/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn System 5/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Atom/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Atom/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Atom/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Atom/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Atom/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Atom/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Atom/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Atom/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Atom/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Atom/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Atom/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Electron/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Electron/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Electron/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Electron/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Electron/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Electron/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Electron/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Electron/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Electron/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Electron/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Electron/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Blocks/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Blocks/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Blocks.Bounded/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Blocks.Diagnostic/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Blocks.Ordinary/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Cache.Before/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Cache.Before/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Cache.Full/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Cache.Full/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Cache.Ordinary/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Cache.Ordinary/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Compact.After/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Compact.After/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Compact.Ordinary/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Compact.Ordinary/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Dispatch.After/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Dispatch.After/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Dispatch.Before/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Dispatch.Before/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Dispatch.Ordinary/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Dispatch.Ordinary/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Execution.After/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Execution.After/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Execution.Ordinary/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Execution.Ordinary/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/LeafTransition/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/LeafTransition/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Machine.After/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Machine.After/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Machine.Before/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Machine.Before/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Machine.Ordinary/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Machine.Ordinary/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Mandatory/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Mandatory/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Memory.After/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Memory.After/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Memory.Before/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Memory.Before/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Memory.Ordinary/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Memory.Ordinary/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Resumed.Diagnostic/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Trace.After/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Trace.After/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Trace.Before/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Trace.Before/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Trace.Ordinary/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Debug/Trace.Ordinary/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Compact.After/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Compact.Ordinary/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Dispatch.After/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Dispatch.After/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Dispatch.Before/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Dispatch.Before/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Dispatch.Ordinary/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Dispatch.Ordinary/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Execution.After/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Execution.Ordinary/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Memory.After/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Memory.After/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Memory.Before/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Memory.Before/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Memory.Ordinary/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Memory.Ordinary/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Trace.After/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Trace.After/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Trace.Before/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Trace.Before/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Trace.Ordinary/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/DebugOptimized/Trace.Ordinary/RetroMediaLab.LocalEmulationTests.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/BlockExit.After/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/BlockExit.Before/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/Blocks/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/Cache.Before/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/Cache.Full/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/Cache.Instrumented/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/Cache.Ordinary/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/LeafTransition/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/Machine.After/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/Machine.Before/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/Machine.Ordinary/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/Mandatory/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/Memory.Before/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/Ordinary.Tests/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3000/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3000/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3000/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3000/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3000/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3000/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3000/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3000/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3000/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3000/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3000/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3010/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3010/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3010/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3010/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3010/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3010/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3010/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3010/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3010/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3010/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3010/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3020/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3020/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3020/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3020/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3020/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3020/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3020/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3020/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3020/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3020/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A3020/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A4000/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A4000/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A4000/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A4000/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A4000/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A4000/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A4000/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A4000/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A4000/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A4000/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Acorn/Acorn A4000/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SG1000/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SG1000/Current/Debug/retromedialab.emulation.sega.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SG1000/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SG1000/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SG1000/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SG1000/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SG1000/Current/DebugOptimized/retromedialab.emulation.sega.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SG1000/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SG1000/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SG1000/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SG1000/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SG1000/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SG1000/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SC3000/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SC3000/Current/Debug/retromedialab.emulation.sega.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SC3000/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SC3000/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SC3000/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SC3000/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SC3000/Current/DebugOptimized/retromedialab.emulation.sega.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SC3000/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SC3000/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SC3000/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SC3000/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SC3000/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/SC3000/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MarkIII/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MarkIII/Current/Debug/retromedialab.emulation.sega.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MarkIII/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MarkIII/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MarkIII/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MarkIII/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MarkIII/Current/DebugOptimized/retromedialab.emulation.sega.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MarkIII/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MarkIII/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MarkIII/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MarkIII/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MarkIII/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MarkIII/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystem/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystem/Current/Debug/retromedialab.emulation.sega.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystem/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystem/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystem/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystem/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystem/Current/DebugOptimized/retromedialab.emulation.sega.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystem/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystem/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystem/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystem/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystem/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystem/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystemII/Current/Debug/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystemII/Current/Debug/retromedialab.emulation.sega.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystemII/Current/Debug/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystemII/Current/Debug/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystemII/Current/Debug/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystemII/Current/DebugOptimized/retromedialab.chips.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystemII/Current/DebugOptimized/retromedialab.emulation.sega.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystemII/Current/DebugOptimized/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystemII/Current/DebugOptimized/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystemII/Current/DebugOptimized/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystemII/Current/Release/runtimes/win-arm64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystemII/Current/Release/runtimes/win-x64/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/MasterSystemII/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.
  - [x] Modifier attribut compression NTFS de `artifacts/Tests_Machines/Sega/GameGear/Current/Release/runtimes/win-x86/native/libSkiaSharp.pdb` ; conserver ses octets et verifier SHA-256 avant/apres.

Compression NTFS terminee : 304 PDB, empreintes SHA-256 avant/apres identiques ; espace libre releve 7 549 763 584 octets. Aucun build, resultat ou etat supprime.

- [x] Modifier `artifacts/Tests_Machines/Sega/GameGear/Benchmarks/GameGear.Fps.Reference.csproj` : ajouter `<RuntimeIdentifier>win-x64</RuntimeIdentifier>` au PropertyGroup du banc x64 de cette campagne, puis reconstruire Current/Release ; limiter ainsi les copies natives aux dependances de la plateforme testee.

- [x] Corriger le profil de mesure Game Gear apres constat de sa cadence nominale.
  - [x] Modifier `docs/project/emulations/Sega/GameGear/GameGear.Corrections.md` avec les mesures diagnostiques du profil historique PAL, la cause dans GetRegion et le code avant/apres du banc ; ajouter `["segaemu_region_detect"] = "ntsc-u"` dans les options de `artifacts/Tests_Machines/Sega/GameGear/Benchmarks/GameGear.Fps.Reference.cs`, sans modifier le coeur.
  - [x] Recreer GameGear Current/Release et verifier la recapture exacte du contexte, la scene et la cadence nominale proche de 59,923 Hz ; reconstruire DebugOptimized/Debug et remplacer les six references avec ce profil.

- [x] Reprendre le contexte Game Gear pour le profil nominal.
  - [x] Modifier le document GameGear.Corrections.md et `artifacts/Tests_Machines/Sega/GameGear/Benchmarks/GameGear.Fps.Reference.cs` : conserver le controle strict de recapture avec diagnostic des premiers offsets differents ; ajouter PrepareBoot pour lancer normalement le BIOS et Lemmings en region ntsc-u et creer la capture ScreenShots/GameGear.Lemmings.Boot.bmp.
Action de rejeu clavier retiree apres diagnostic des seuls identifiants regionaux : remplacement par la reprise controlee et recapture integrale du contexte via les API existantes, documentee ci-dessous.

- [x] Finaliser la reprise regionale Game Gear avec les API existantes.
  - [x] Modifier GameGear.Corrections.md avec les deux octets identifies et le code du banc ; ajouter PrepareRegion dans `artifacts/Tests_Machines/Sega/GameGear/Benchmarks/GameGear.Fps.Reference.cs` pour enregistrer `States/GameGear.Lemmings.Nominal.state` par SaveState seulement si les deux differences sont exactement les identifiants regionaux observes ; verifier ensuite une recapture integrale exacte et conserver la capture de jeu. Le rejeu clavier prevu precedemment devient inutile apres ce diagnostic precis.
  - [x] Recreer les trois builds du banc avec la lecture du contexte nominal et son manifeste, puis remplacer les six references ; conserver les valeurs PAL diagnostiques dans le document machine.

### Sega Mega Drive
- [x] Mesurer Sonic depuis la reference existante de cette machine.
  - [x] Completer `docs/project/emulations/Sega/MegaDrive/MegaDrive.Corrections.md` et creer `artifacts/Tests_Machines/Sega/MegaDrive/Benchmarks/MegaDrive.Fps.Reference.csproj` et `MegaDrive.Fps.Reference.cs` : montage MegaDrive VA4 PAL du catalogue, contexte Sonic propre existant, cartouche originale, selection effective M68000 et Z80 par leurs API, chauffe 10 s puis 30 s ; finally.
  - [x] Creer le build Current/Release ; verifier le chargement, la recapture exacte et la scene conservee avant de renseigner le scenario du referentiel.
  - [x] Creer les builds Current/DebugOptimized et Current/Debug, les six JSON Results/MegaDrive.Reference.<configuration>.<mode>.json et mettre a jour les documents a chaque passage.
  - [x] Modifier le document machine avec les controles des empreintes, moteurs et les pistes constatees.

### Blocage M68000 Mega Drive
- [x] Identifier et corriger le bloc IR rejete avant reprise de la campagne.
  - [x] Creer Current/Debug du banc MegaDrive et Results/MegaDrive.Reference.Debug.Dynarec.json.Failure.json pour localiser la validation rejetee avec les symboles deja prevus.
  - [x] Completer MegaDrive.Corrections.md avec la cause et le code avant/apres avant modification des fichiers responsables.
  - [x] Modifier les seuls fichiers responsables puis recrer les builds necessaires et remplacer les six references MegaDrive.

### Sega Mega Drive II
- [x] Mesurer Comix Zone avec le contexte et le BIOS originaux existants.
  - [x] Creer `docs/project/emulations/Sega/MegaDriveII/MegaDriveII.Corrections.md` et `artifacts/Tests_Machines/Sega/MegaDriveII/Benchmarks/MegaDriveII.Fps.Reference.csproj` / `MegaDriveII.Fps.Reference.cs` : banc autonome, Configuration du JSON Input.MdII.Comix.Pad6.Reference, BIOS TMSS lu directement via FirmwarePaths, controle des empreintes et de la recapture, selection M68000/Z80, finally.
  - [x] Creer Current/Release puis ScreenShots/MegaDriveII.ComixZone.Scene.bmp depuis Prepare ; renseigner le scenario du referentiel apres controle.
  - [x] Creer Current/DebugOptimized et Current/Debug, ecrire les six Results/MegaDriveII.Reference.<configuration>.<mode>.json puis les deux documents a chaque passage ; verifier empreintes et moteurs a la fin.

### Sega Mega-CD I
- [x] Mesurer Final Fight CD sur Mega-CD I.
  - [x] Creer `docs/project/emulations/Sega/MegaCd/MegaCd.Corrections.md` et `artifacts/Tests_Machines/Sega/MegaCd/Benchmarks/MegaCd.Fps.Reference.csproj` / `MegaCd.Fps.Reference.cs` : Configuration du manifeste Input.McdI.FinalFight.Reference, lecteur CD original, BIOS via FirmwarePaths, contexte recapture, M68000 principal et secondaire plus Z80 selectionnes et comptes separement, finally.
  - [x] Creer Current/Release, verifier la reprise et ScreenShots/MegaCd.FinalFight.Scene.bmp puis renseigner le scenario du referentiel.
  - [x] Creer Current/DebugOptimized et Current/Debug, ecrire les six resultats et mettre a jour les documents a chaque passage ; consigner les controles et pistes.
- [x] Adapter le montage explicite du banc MegaCd a la revision obligatoire.
  - [x] Modifier MegaCd.Fps.Reference.cs avec configuration.megaCdRevision=mega-cd-837-8015-mce1, conforme au code avant/apres du document machine ; recreer le build Release du banc et verifier la reprise.

### Sega Mega-CD II
- [x] Mesurer Final Fight CD sur Mega-CD II.
  - [x] Creer `docs/project/emulations/Sega/MegaCdII/MegaCdII.Corrections.md` et `artifacts/Tests_Machines/Sega/MegaCdII/Benchmarks/MegaCdII.Fps.Reference.csproj` / `MegaCdII.Fps.Reference.cs` : montage explicite BE2200G02A01 MCE2/LC89515, configuration et contexte existants Input.McdII.FinalFight.Reference conserves a leur emplacement, BIOS original du manifeste ; trois CPU selectionnes et compteurs separes, finally.
  - [x] Creer Current/Release, verifier la recapture et ScreenShots/MegaCdII.FinalFight.Scene.bmp puis renseigner le scenario du referentiel.
  - [x] Creer Current/DebugOptimized et Current/Debug, ecrire les six resultats et mettre a jour les documents a chaque passage ; consigner les controles et pistes.

### Sega Pico
- [x] Mesurer Sonic Gameworld sur Pico.
  - [x] Creer `docs/project/emulations/Sega/Pico/Pico.Corrections.md` et `artifacts/Tests_Machines/Sega/Pico/Benchmarks/Pico.Fps.Reference.csproj` / `Pico.Fps.Reference.cs` : montage et contexte Input.Pico.Sonic.Stylus.Reference existants, jeu original, region du manifeste, M68000 selectionne et compte ; aucun Z80 annonce comme CPU du Pico ; finally.
  - [x] Creer Current/Release, verifier la recapture et ScreenShots/Pico.SonicGameworld.Scene.bmp puis renseigner le scenario du referentiel.
  - [x] Creer Current/DebugOptimized et Current/Debug, ecrire les six resultats et mettre a jour les documents a chaque passage ; consigner les controles et pistes.

### Sega 32X
- [x] Mesurer Space Harrier sur ThirtyTwoX.
  - [x] Creer `docs/project/emulations/Sega/32X/ThirtyTwoX.Corrections.md` et `artifacts/Tests_Machines/Sega/32X/Benchmarks/ThirtyTwoX.Fps.Reference.csproj` / `ThirtyTwoX.Fps.Reference.cs` : contexte et BIOS originaux Input.32X.SpaceHarrier.Reference, configuration du manifeste, M68000/Z80 et deux SH7095 selectionnes ; diagnostics natifs lus hors boucle et finally.
  - [x] Creer Current/Release, verifier la recapture et ScreenShots/ThirtyTwoX.SpaceHarrier.Scene.bmp puis renseigner le scenario du referentiel.
  - [x] Creer Current/DebugOptimized et Current/Debug, ecrire les six resultats et mettre a jour les documents a chaque passage ; consigner les controles et pistes, corriger tout blocage documente avant reprise.
- [x] Aligner le contrat flottant du SH2 generique avant la matrice 32X.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.IR.Builder.cs` : Builder(..., floatingStatusObservable: false), conformement au code avant/apres du document ThirtyTwoX.Corrections.md ; recrer les trois builds du banc.
- [x] Corriger le rejet structurel SH2 constate sur Space Harrier.
  - [x] Creer Results/ThirtyTwoX.Reference.Debug.Dynarec.json.Failure.json avec le build Debug deja disponible et completer ThirtyTwoX.Corrections.md avec la cause et le code avant/apres avant modification.
  - [x] Modifier les seuls fichiers responsables puis recrer les builds necessaires et terminer les six references 32X.

### Sega Mega-CD + 32X
- [x] Mesurer un jeu CD 32X sur MegaCdThirtyTwoX.
  - [x] Creer `docs/project/emulations/Sega/MegaCdThirtyTwoX/MegaCdThirtyTwoX.Corrections.md` et `artifacts/Tests_Machines/Sega/MegaCdThirtyTwoX/Benchmarks/MegaCdThirtyTwoX.Fps.Reference.csproj` / `MegaCdThirtyTwoX.Fps.Reference.cs` : montage catalogue MegaCdThirtyTwoX PAL, carte CD explicite, BIOS CD et 32X originaux, Corpse Killer Europe CD 32X original ; cinq CPU selectionnes, compteurs distincts et finally.
  - [x] Creer Current/Release, puis un contexte de jeu normal dans States/ et ses captures ScreenShots/ via le clavier emule ; verifier la scene et la recapture avant de renseigner le scenario du referentiel.
  - [x] Creer Current/DebugOptimized et Current/Debug, ecrire les six resultats et mettre a jour les documents a chaque passage ; consigner les controles et pistes, corriger tout blocage documente avant reprise.

### Sega Saturn
- [x] Mesurer NiGHTS avec le banc Saturn existant et sa sequence verifiee.
  - [x] Completer `docs/project/emulations/Sega/Saturn/Saturn.Corrections.md` ; ajouter `Saturn.Fps.Reference.cs` a `artifacts/Tests_Machines/Sega/Saturn/Benchmarks/Saturn.Input.Games.csproj` et la branche CLI fps-reference dans `Saturn.Input.Runner.cs` : reprise de la sequence NiGHTS et du backup initial existants, BIOS original, 10 s puis 30 s, selection CPU/DSP et compteurs hors boucle, finally ; conserver les modes Saturn habituels.
  - [x] Creer Current/Release, verifier la scene par le rejeu froid existant et sa capture ScreenShots/ ; renseigner le scenario du referentiel.
  - [x] Creer Current/DebugOptimized et Current/Debug, ecrire les six resultats et mettre a jour les documents a chaque passage ; consigner les controles et pistes, corriger tout blocage documente avant reprise.
- [x] Aligner les contrats IR des frontends Saturn identifies avant la matrice.
  - [x] Modifier Sh2.IR.Builder.cs et C68k.IR.Builder.cs avec floatingStatusObservable=false ; ajouter RegisterBits a Sh2.Jit.Constants.cs et utiliser U(N.RegisterBits) dans Sh2.IR.System.cs, conformement aux blocs avant/apres de Saturn.Corrections.md.
- [x] Examiner la divergence du rejeu Saturn avant mesure.
  - [x] Modifier Saturn.Fps.Reference.cs : capturer ScreenShots/Saturn.Nights.Divergence.Initial.png et inclure les empreintes actuelle/attendue avant le rejet ; recompiler uniquement le banc Release et relancer Prepare pour produire ce diagnostic.
  - [x] Modifier Saturn.Fps.Reference.cs : en mode Prepare seulement, ecrire Temporary/Saturn.Nights.Fps.Candidate.json avec empreintes CPU/video, RTC initiale et reference historique conservee ; rejouer la sequence pour verifier la reproductibilite de la scene courante avant creation d un nouveau manifeste de mesure.
  - [x] Creer References/Saturn.Nights.Fps.Reference.Commands.json depuis les 18 premieres commandes et le recalage exact documente du SMPC, avec oracle historique 753BF... ; modifier Saturn.Fps.Reference.cs pour lire ce manifeste, remettre son controle strict et appliquer les mouvements analogiques calibres a 40 % ; recompiler le banc Release et verifier Prepare.
  - [x] Completer le manifeste calibre avec CurrentVideoSha256=EAEC753A... et la base Git courante en preservant les hashes historiques ; modifier Saturn.Fps.Reference.cs pour verifier ce point actuel, conserver les hashes CPU entre passages, retirer le diagnostic Candidate/RTC et supprimer seulement Temporary/Saturn.Nights.Fps.Candidate.json ; utiliser la capture calibree deja produite comme Scene.

### Sega SF-7000
- [x] Mesurer BOMBER depuis la disquette Arcade Pack SF-7000 existante.
  - [x] Creer `docs/project/emulations/Sega/Sf7000/Sf7000.Corrections.md` et `artifacts/Tests_Machines/Sega/SF7000/Benchmarks/Sf7000.Fps.Reference.csproj` / `Sf7000.Fps.Reference.cs` : configuration et contexte Input.Sf7000.Arcade.Reference, BIOS original via FirmwarePaths, disquette originale en lecture seule, Z80 selectionne et compte, finally.
  - [x] Creer Current/Release, verifier la recapture et ScreenShots/Sf7000.Bomber.Scene.bmp puis renseigner le scenario du referentiel.
  - [x] Creer Current/DebugOptimized et Current/Debug, ecrire les six resultats et mettre a jour les documents a chaque passage ; consigner les controles et pistes, corriger tout blocage documente avant reprise.

### Sega Dreamcast
- [ ] Mesurer Taxi 2 PAL depuis la sauvegarde permanente existante.
  - [x] Creer `docs/project/emulations/Sega/Dreamcast/Dreamcast.Corrections.md` et `artifacts/Tests_Machines/Sega/Dreamcast/Benchmarks/Dreamcast.Fps.Reference.csproj` / `Dreamcast.Fps.Reference.cs` : montage Dreamcast PAL, GDI et BIOS originaux, contexte Taxi2.Pal.Reference.state et entrees du manifeste existants, D3D11 synchrone, selection SH4/ARM7/DSP par les API existantes et compteurs natifs, enfin fermeture du coeur et de ses ressources.
  - [ ] Creer Current/Release, verifier la reprise du contexte et la scene par les captures existantes ; renseigner le scenario du referentiel.
  - [ ] Creer Current/DebugOptimized et Current/Debug, ecrire les six resultats et mettre a jour les documents a chaque passage ; consigner les controles et pistes, corriger tout blocage documente avant reprise.

- [x] Corriger le contrat flottant ARM7DI identifie avant les passages Dreamcast natifs.
  - [x] Documenter dans Dreamcast.Corrections.md le constructeur IR avant/apres et modifier src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.IR.Builder.cs : floatingStatusObservable=false, en accord avec UsesGuestFloatingEnvironment=false.

- [ ] Recreer le contexte Dreamcast devenu incompatible.
  - [ ] Modifier Dreamcast.Fps.Reference.cs avec un mode de preparation par demarrage normal et commandes manette ; creer States/Dreamcast.Taxi2.Reference.state et son manifeste, verifier visuellement la scene puis utiliser ce nouvel etat pour les six mesures.

- [x] Fiabiliser les commandes courtes du banc de preparation Dreamcast.
  - [x] Modifier Dreamcast.Fps.Reference.cs : capturer seulement si une image est deja publiee apres une commande courte, tout en conservant la sauvegarde et le nombre d images demande ; ne pas ajouter de cycle invite pour produire la capture.

- [x] Diagnostiquer la reprise Dreamcast sans nouvelle image.
  - [x] Modifier le mode BootContinue de Dreamcast.Fps.Reference.cs pour relever horloge SH4, PC et etat du coeur avant/apres reprise ; consigner le resultat dans Dreamcast.Corrections.md avant toute correction de production.

- [x] Distinguer une reprise incomplete d une absence de rafraichissement sur ecran statique Dreamcast.
  - [x] Modifier le mode Boot de Dreamcast.Fps.Reference.cs pour rejouer plusieurs commandes dans un meme coeur (1800:0,6:256,600:0), sauvegarder le contexte et capturer le resultat ; consigner le diagnostic dans Dreamcast.Corrections.md.

- [x] Adapter le scenario Dreamcast a une scene jouable durable.
  - [x] Modifier Dreamcast.Fps.Reference.cs pour rejouer la sequence normale MortalKombat.Pad existante depuis le BIOS, sauvegarder States/Dreamcast.MortalKombatGold.Reference.state et verifier Practice Cyrax/Baraka ; conserver les references et preparations Taxi 2, consigner le changement dans Dreamcast.Corrections.md.

- [x] Refuser les configurations inconnues dans le banc Dreamcast.
  - [x] Modifier Dreamcast.Fps.Reference.cs : valider explicitement les configurations et modes avant initialisation, pour qu une ancienne version ne puisse pas enregistrer un passage de preparation comme Release ; retirer le resultat Replay du referentiel s il a ete publie.

- [x] Attendre le premier readback video du banc Dreamcast.
  - [x] Modifier Dreamcast.Fps.Reference.cs : trois appels interpretes identiques apres restauration avant empreinte/capture, puis controle explicite de la presence d une image ; documenter cette preparation commune dans Dreamcast.Corrections.md.

- [x] Figer l identite de la scene Dreamcast courante.
  - [x] Creer States/Dreamcast.MortalKombatGold.Reference.json avec SHA du contexte, du rejeu, de l image et de l etat initial ; modifier Dreamcast.Fps.Reference.cs pour verifier ces empreintes avant chaque mesure et renseigner le scenario Mortal Kombat Gold dans le referentiel.

- [x] Distinguer etat invite et pointeur hote dans l empreinte Dreamcast.
  - [x] Modifier Dreamcast.Fps.Reference.cs : normaliser uniquement StoreQueueWriter dans une copie du snapshot pour son hash, verifier la presence unique du contexte SH4, conserver le snapshot original ; consigner le protocole et verifier la stabilite interprocessus avant mesure.

- [x] Lever les erreurs de verification IR revelees par Dreamcast natif.
  - [x] Completer docs/chips/Common/Dynarec.Common.Problemes.Corrections.md puis modifier src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Verification.cs : classer ClearFloatingStatus parmi les operations sans resultat.
  - [x] Completer Dreamcast.Corrections.md puis modifier CPU/Hitachi/SH4/Constants/Sh4.Portable.Constants.cs et Services/Dynarec/Sh4.IR.Builder.cs, Sh4.IR.Floating.cs, Sh4.IR.Integer.Division.cs : RegisterBits uint et compteurs de decalage U(RegisterBits) I32 ; reconstruire Release avant reprise du passage natif.

- [x] Corriger la condition des gardes SR du frontend SH4.
  - [x] Completer Dreamcast.Corrections.md avec les conditions FD/MD de l interpreteur et de Flycast, puis modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Control.cs : exception de privilege si MD nul, exception FPU si FD present ; reconstruire et reprendre Release dynarec.

- [x] Corriger le typage des decalages ARM7DI revele apres reprise SH4.
  - [x] Completer Dreamcast.Corrections.md puis modifier src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Constants/Arm7Di.Jit.Constants.cs et Services/Dynarec/Arm7Di.IR.Data.cs : RegisterBits uint et deux compteurs U(N.RegisterBits) au lieu de I64 ; reconstruire Release et reprendre le passage natif.

- [x] Localiser la divergence de cle du frontend SH4.
  - [x] Modifier Sh4.Portable.Constants.cs et Sh4.Jit.State.cs pour inclure PC, mode et variante attendus/reels dans l exception de CommitKey ; consigner la trace dans Dreamcast.Corrections.md avant correction de sa cause.

- [x] Obtenir la ligne exacte du rejet IR SH4 restant.
  - [x] Creer Current/Debug du banc Dreamcast avec les symboles puis produire Results/Dreamcast.Reference.Debug.Dynarec.json.Failure.json sur le meme contexte ; reporter la ligne du verificateur dans Dreamcast.Corrections.md avant toute nouvelle modification.

- [x] Completer la correction de compteur SH4 dans les ecritures 64 bits.
  - [x] Completer Dreamcast.Corrections.md avec le rejet Debug ligne 115, puis modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Memory.cs : remplacer le compteur _b.Constant(32UL) restant par U(N.RegisterBits) ; reconstruire Release et reprendre le passage natif.

- [ ] Supprimer le double decompte du budget SH4 dans le pont natif.
  - [x] Completer Dreamcast.Corrections.md avec le budget RunSlice, le debit IR et la trace de cle, puis modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.State.cs : CyclesUntilEvent=ulong.MaxValue car le budget du scheduler est deja transmis a Engine.Run ; conserver le debit architectural, le budget commun et le controle CommitKey, reconstruire Release et reprendre le passage natif.

- [ ] Construire la cle de sortie SH4 depuis les registres invites courants.
  - [x] Completer Dreamcast.Corrections.md puis modifier Sh4.Portable.Constants.cs (PhysicalKeyMask) et Sh4.IR.Control.cs (Destination) : FPSCR/SR reels plus informations MMU conservees, afin que FRCHG natif ne conserve pas une cle perimee ; reconstruire et reprendre Release dynarec.

- [ ] Identifier l exception invitee SH4 maintenant exposee.
  - [x] Modifier temporairement Dreamcast.Fps.Reference.cs : observer la derniere Sh4InstructionException et enrichir Failure.json avec PC/evenement/SR/FPSCR ; detacher le handler dans finally, reporter la trace dans Dreamcast.Corrections.md puis supprimer cette instrumentation avant les mesures finales.

- [ ] Preserver la frontiere d instruction du frontend SH4.
  - [x] Completer Dreamcast.Corrections.md avec le rejet du passage corrompu puis modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Compiler.cs : un checkpoint par instruction invitee contigue, pas par micro-operation SHIL ; reconstruire et examiner le passage natif avant toute publication FPS.

- [x] Stabiliser le lot Dreamcast avant suspension sur le defaut natif restant.
  - [x] Modifier Sh4.Jit.State.cs, Sh4.IR.Control.cs, Sh4.IR.Compiler.cs et Sh4.Portable.Constants.cs pour retirer uniquement les essais non valides de double horizon, cle derivee, checkpoints regroupes et diagnostic temporaire ; conserver les corrections certaines de type IR, ClearFloatingStatus et condition FD/MD.
  - [x] Modifier Dreamcast.Fps.Reference.cs pour retirer FirstChanceException et les modes Boot Taxi2 obsoletes ; marquer les JSON natifs produits invalides et retirer leurs valeurs du referentiel, conserver les captures de diagnostic.
  - [x] Creer les trois builds courants Debug, DebugOptimized, Release et leurs resultats interpreteur depuis le meme contexte ; actualiser les cellules et Dreamcast.Corrections.md apres chaque passage, sans lancer les autres machines pendant ce blocage.
  - [x] Completer Dreamcast.Corrections.md et Dynarec.Common.Problemes.Corrections.md avec les corrections appliquees, essais retires, defaut natif restant et pistes de premiere divergence ; conserver builds et contextes, laisser la matrice native non validee.

- [x] Identifier le reproducteur natif sur les binaires stabilises.
  - [x] Modifier Dreamcast.Fps.Reference.cs pour ecrire configuration/commit/SHA Chips dans Failure.json ; deplacer Results/Dreamcast.Reference.Release.Dynarec.json vers Results/Dreamcast.Native.Rejected.json, puis consigner dans Dreamcast.Corrections.md l echec Release natif des binaires finaux, sans publier de FPS.

### Verification ciblee du contrat IR corrige
- [ ] Proteger ClearFloatingStatus contre le rejet structurel.
  - [x] Creer tests/RetroMediaLab.Chips.Tests/Common/Dynarec/Jit.IR.Verification.Tests.cs : construire un bloc ClearFloatingStatus puis ReadFloatingStatus et StoreState, verifier son acceptation et l absence de resultat de ClearFloatingStatus, sans fichier ni DLL externe.
  - [x] Completer docs/chips/Common/Dynarec.Common.Problemes.Corrections.md avec le resultat du test filtre IrVerificationTests dans Debug, DebugOptimized et Release ; conserver les builds machines existants.

### Bilan de la campagne suspendue
- [x] Consolider les resultats valides et les blocages restants.
  - [x] Modifier Tests.Machines.FPS.Reference.md pour preciser SH4 200 MHz / RAM 16 Mio dans le scenario Dreamcast, sans ajouter de diagnostic dans le referentiel.
  - [x] Completer Dreamcast.Corrections.md et Dynarec.Common.Problemes.Corrections.md avec les empreintes des trois builds interpreteur, le blocage de compilation du projet Chips.Tests et le statut du test nouveau non execute ; ne pas corriger les anciens tests SH2 hors perimetre.
  - [x] Modifier Tests.Machines.FPS.Suivi.md avec 34 matrices completes, Dreamcast interpreteur seulement, System1/System2 encore non mesures et maintien de la pause sur le probleme natif Dreamcast ; conserver les builds et contextes.

Bilan verifie : 37 lignes machine, 34 matrices a six valeurs, Dreamcast a trois valeurs interpreteur, soit 207 mesures renseignees. Les trois cellules natives Dreamcast restent non validees ; System1 et System2 sont encore non mesures, pour les motifs consignes dans leurs documents. La campagne attend la resolution du defaut natif Dreamcast avant les autres travaux. Aucun processus du banc ne reste actif ; les derniers passages se sont fermes, tous les coeurs sont liberes dans finally. Builds, etats et captures utiles conserves. Aucun commit.

### Reprise du diagnostic Dreamcast — premiere divergence
- [x] Comparer les blocs SH4 natifs aux memes instructions interpretees avant toute nouvelle correction.
  - [x] Modifier Benchmarks/Dreamcast.Fps.Reference.csproj et Dreamcast.Fps.Reference.cs, creer Benchmarks/Dreamcast.Native.Comparison.cs : mode CompareBlocks dans le meme banc, contexte initial verifie, installation du vrai IR compile, arret au terminal de bloc, comparaison registres invites et RAM avec le chemin interprete, sauvegardes diagnostiques uniquement sous Temporary/ et arret a la premiere divergence.
  - [x] Completer docs/project/emulations/Sega/Dreamcast/Dreamcast.Corrections.md avec le premier bloc divergent et sa trace ; distinguer traduction, cle de sortie et budget, puis seulement ecrire/appliquer la correction de cause et reprendre la matrice.

### Correction de la premiere divergence temporelle SH4
- [x] Aligner les cycles architecturaux et le budget commun sur les sorties anticipees.
  - [x] Completer Dreamcast.Corrections.md puis modifier Sh4.BlockManager.Contracts.cs, Sh4.Decoder.cs, Constants/Sh4.Portable.Constants.cs et Services/Dynarec/Sh4.IR.{Compiler,Control,Floating.Special,Memory}.cs : conserver les prefixes de cycles calcules par le decodeur et publier les checkpoints par instruction avec le reliquat predebite.
  - [x] Completer Dreamcast.Corrections.md puis modifier Services/Dynarec/Sh4.Jit.{State,Callbacks}.cs et Sh4.RecompilerDriver.cs : rembourser seulement le reliquat lors d une sortie normale et conserver le traitement existant des exceptions.
  - [x] Modifier Results/Dreamcast.Native.First.Divergence.json par execution du mode CompareBlocks sur le build DebugOptimized reconstruit ; consigner le premier ecart suivant ou la concordance dans Dreamcast.Corrections.md.

- [x] Aligner les sorties exceptionnelles IR sur les nouveaux prefixes.
  - [x] Completer Dreamcast.Corrections.md puis modifier Sh4.IR.Compiler.cs, Sh4.IR.Control.cs et Sh4.IR.Floating.Status.cs : les Guard portent la position absolue de l instruction, pas zero apres un checkpoint avance ; reconstruire le banc DebugOptimized.

- [x] Corriger la permutation FR/XF effectivement absente du code natif.
  - [x] Completer Dreamcast.Corrections.md puis modifier Sh4.IR.Floating.Special.cs : copier Source1 vers Destination XF et Source2 vers Destination2 FR selon le decodeur, puis regenerer Results/Dreamcast.Native.First.Divergence.json avec le comparateur.

- [x] Preserver la destination RTE lors de l actualisation terminale des interruptions.
  - [x] Completer Dreamcast.Corrections.md puis modifier Sh4.Jit.State.cs : PrepareHelper conserve le PC deja applique pour UpdateInterrupts, les autres helpers gardent SetInstructionPoint ; reconstruire et comparer les blocs.

- [x] Positionner les branchements statiques sans micro-operation avant leur delay slot.
  - [x] Completer Dreamcast.Corrections.md puis modifier Sh4.IR.Compiler.cs : ajouter le checkpoint architectural du branchement absent du SHIL avant le premier opcode du slot ; reconstruire et comparer.

- [x] Reprendre la matrice Dreamcast apres comparaison ciblee.
  - [x] Modifier Results/Dreamcast.Reference.DebugOptimized.Dynarec.json, ScreenShots/ et les documents par le passage 10 s de chauffe / 30 s mesure ; examiner la scene finale avant validation des FPS.

- [ ] Relever la cle reelle de l echec en execution continue.
  - [ ] Modifier Dreamcast.Native.Comparison.cs et Dreamcast.Fps.Reference.cs : ajouter au Failure.json le frame natif, le PC et les champs FPSCR/SR reels avant liberation du coeur ; reconstruire le banc seul et relancer DebugOptimized dynarec.

- [x] Rendre explicite la divergence de cle restante, avant liberation automatique du coeur.
  - [x] Completer Dreamcast.Corrections.md puis modifier Sh4.Portable.Constants.cs et Sh4.Jit.State.cs : inclure PC, mode/variante attendus et reels dans l exception CommitKey ; reconstruire et relever l echec continu.

- [x] Terminer les blocs sur une modification du mode FPSCR utilise dans leur cle.
  - [x] Completer Dreamcast.Corrections.md puis modifier Sh4.Decoder.cs et Sh4.IR.Control.cs : terminer les instructions SetsFpscr hors delay slot et calculer la destination depuis FPSCR/SR reels en conservant les bits MMU ; reconstruire et valider DebugOptimized dynarec.

- [x] Terminer les six mesures Dreamcast sur les sources corrigees.
  - [x] Modifier Dreamcast.Native.Comparison.cs et Dreamcast.Fps.Reference.cs pour retirer l inspection tardive inutilisable du coeur deja libere ; conserver le comparateur de blocs et le diagnostic de cle dans l exception.
  - [x] Creer Current/Debug et modifier Results/, ScreenShots/, Tests.Machines.FPS.Reference.md et Dreamcast.Corrections.md par les passages Debug interpreteur puis dynarec.
  - [x] Creer Current/Release et modifier les memes fichiers par les passages Release interpreteur puis dynarec.
  - [x] Modifier Results/, ScreenShots/, Tests.Machines.FPS.Reference.md et Dreamcast.Corrections.md par le passage DebugOptimized interpreteur du build final ; conserver le passage natif deja verifie et son empreinte Chips.

- [ ] Identifier l exception bloquee apparue en Release.
  - [ ] Completer Dreamcast.Corrections.md puis modifier Constants/Sh4.Interrupt.Constants.cs et Sh4.Interrupts.cs : conserver le rejet BL et preciser PC, evenement, SR et SPC dans son diagnostic ; reconstruire et rejouer le passage Release natif.

- [ ] Localiser la premiere activation FD avant l interruption fautive.
  - [ ] Completer Dreamcast.Corrections.md puis modifier temporairement Sh4.Jit.State.cs et Sh4.Jit.Callbacks.cs : tracer seulement les transitions FD avec PC/SR/SSR ; modifier le banc pour accepter un passage diagnostic sans publication FPS.
  - [x] Modifier le resultat diagnostic Release natif puis retirer ces traces des deux fichiers apres identification de la cause ; consigner leur retrait dans Dreamcast.Corrections.md.

- [x] Borner les passages Dreamcast sans laisser un coeur actif en cas de blocage.
  - [x] Modifier Dreamcast.Fps.Reference.cs et Dreamcast.Native.Comparison.cs : watchdog de 60 s apres preparation, capture du frame natif puis Stop du processeur emprunte ; attendre DisposeAsync du timer avant Dispose du coeur dans finally, refuser la publication apres expiration. Consigner le diagnostic dans Dreamcast.Corrections.md.

### Consolidation des derniers resultats et applicabilite System 1
- [x] Consolider les passages termines sans masquer les limites.
  - [x] Completer Dreamcast.Corrections.md et Dynarec.Common.Problemes.Corrections.md : tableau six configurations, empreintes et correction SH4 propre au frontend ; conserver le diagnostic FD/BL non reproduit et le test unitaire global non execute.
  - [x] Modifier Tests.Machines.FPS.Reference.md et Acorn.System1.Corrections.md : FPS video N/A sur le montage LED verifie, sans substituer les presentations logicielles ; laisser System 2 non mesure en attente du media graphique demande.
  - [x] Modifier Tests.Machines.FPS.Suivi.md avec le bilan 35 matrices mesurees / System 1 non applicable / System 2 en attente ; conserver les builds et les contextes, sans commit.

Bilan actualise : 37 machines du catalogue ; 35 matrices de six FPS reussis (210 mesures), System 1 a six cellules N/A car afficheur LED sans cadence video, System 2 encore non mesure faute de logiciel graphique cassette compatible identifie. Un chemin de media a ete demande a l utilisateur. Les reserves Dreamcast FD/BL non reproduites restent dans son document, les anciens passages natifs corrompus ou instrumentes ne sont pas presentes comme references. Aucun commit.

- [x] Aligner le resultat interpreteur Release sur le binaire courant apres enrichissement du diagnostic BL.
  - [x] Modifier Results/Dreamcast.Reference.Release.Interpreter.json, sa capture, le referentiel et Dreamcast.Corrections.md par un passage sur le meme SHA Chips que le dernier dynarec Release ; aucune nouvelle modification de production ni compilation.

### Retrait du diagnostic externe ajoute pour cette correction
- [x] Retirer le test ponctuel et ses sorties apres consolidation, conserver le banc FPS reutilisable.
  - [ ] Modifier Benchmarks/Dreamcast.Fps.Reference.cs : conserver Private et NativeFrame pour le watchdog, retirer CompareBlocks du dispatch et expliciter ValidForReference pour le mode diagnostic.
  - [x] Modifier Benchmarks/Dreamcast.Fps.Reference.csproj puis supprimer Benchmarks/Dreamcast.Native.Comparison.cs, Results/Dreamcast.Native.First.Divergence.json et les trois Temporary/Dreamcast.{Native.Before,Native.After,Interpreter.After}.state ainsi que Temporary/Dreamcast.Fd.Trace.log ; conserver tous les builds, etats de jeu et captures utiles.
  - [x] Completer Dreamcast.Corrections.md et Tests.Machines.FPS.Suivi.md avec les empreintes des six resultats et le retrait effectif du diagnostic ponctuel ; ne pas relancer une compilation pour ce nettoyage.

Audit final des resultats Dreamcast : six JSON marques valides, empreintes initiales communes et trois SHA Chips correspondant aux DLL conservees. Les builds Debug/DebugOptimized precedent uniquement l ajout du message BL detaille. System 2 reste en attente du chemin de logiciel cassette compatible demande ; aucun media invente ou BIOS modifie. Aucun commit.

- [x] Retirer le cache propre au comparateur ponctuel termine.
  - [x] Supprimer uniquement artifacts/Tests_Machines/Sega/Dreamcast/Temporary/Fps.CompareBlocks.Interpreter apres verification de son chemin et de l absence de liens ; conserver les dossiers et contextes des mesures FPS.

Les six captures Dreamcast finales ont ete examinees. Les six SHA Chips ont ete controles contre les trois DLL courantes : concordance dans chaque configuration. Les durees mesurees sont entre 30 et 32 s. Le watchdog n a pas expire dans ces passages ; sa branche d expiration n est pas revendiquee testee. Source du comparateur externe, instantanes diagnostiques et cache propre retires ; banc FPS et builds conserves. La campagne attend le media System 2 demande, sans changement de firmware ni ajout de lecteur.

### Classement des builds valides dans Reference — demande utilisateur
- [x] Deplacer les builds machine sans ecraser les references existantes.
  - [x] Deplacer `artifacts/Tests_Machines/Acorn/Acorn A3000/Current/` vers `artifacts/Tests_Machines/Acorn/Acorn A3000/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Acorn/Acorn A3010/Current/` vers `artifacts/Tests_Machines/Acorn/Acorn A3010/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Acorn/Acorn A3020/Current/` vers `artifacts/Tests_Machines/Acorn/Acorn A3020/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Acorn/Acorn A4000/Current/` vers `artifacts/Tests_Machines/Acorn/Acorn A4000/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Current/` vers `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Acorn/Acorn Atom/Current/` vers `artifacts/Tests_Machines/Acorn/Acorn Atom/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Acorn/Acorn Electron/Current/` vers `artifacts/Tests_Machines/Acorn/Acorn Electron/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Acorn/Acorn System 3/Current/` vers `artifacts/Tests_Machines/Acorn/Acorn System 3/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Acorn/Acorn System 4/Current/` vers `artifacts/Tests_Machines/Acorn/Acorn System 4/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Acorn/Acorn System 5/Current/` vers `artifacts/Tests_Machines/Acorn/Acorn System 5/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Acorn/BBC Master 512/Current/` vers `artifacts/Tests_Machines/Acorn/BBC Master 512/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Acorn/BBC Master Compact/Current/` vers `artifacts/Tests_Machines/Acorn/BBC Master Compact/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Acorn/BBC Master ET/Current/` vers `artifacts/Tests_Machines/Acorn/BBC Master ET/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Current/` vers `artifacts/Tests_Machines/Acorn/BBC Master Turbo/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/32X/Current/` vers `artifacts/Tests_Machines/Sega/32X/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/Dreamcast/Current/` vers `artifacts/Tests_Machines/Sega/Dreamcast/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/GameGear/Current/` vers `artifacts/Tests_Machines/Sega/GameGear/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/MarkIII/Current/` vers `artifacts/Tests_Machines/Sega/MarkIII/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/MasterSystem/Current/` vers `artifacts/Tests_Machines/Sega/MasterSystem/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/MasterSystemII/Current/` vers `artifacts/Tests_Machines/Sega/MasterSystemII/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/MegaCd/Current/` vers `artifacts/Tests_Machines/Sega/MegaCd/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/MegaCdII/Current/` vers `artifacts/Tests_Machines/Sega/MegaCdII/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/MegaCdThirtyTwoX/Current/` vers `artifacts/Tests_Machines/Sega/MegaCdThirtyTwoX/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/MegaDrive/Current/` vers `artifacts/Tests_Machines/Sega/MegaDrive/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/MegaDriveII/Current/` vers `artifacts/Tests_Machines/Sega/MegaDriveII/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/Pico/Current/` vers `artifacts/Tests_Machines/Sega/Pico/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/Saturn/Current/` vers `artifacts/Tests_Machines/Sega/Saturn/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/SC3000/Current/` vers `artifacts/Tests_Machines/Sega/SC3000/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/SF7000/Current/` vers `artifacts/Tests_Machines/Sega/SF7000/Reference/`, en conservant tous les fichiers et sous-dossiers.
  - [x] Deplacer `artifacts/Tests_Machines/Sega/SG1000/Current/` vers `artifacts/Tests_Machines/Sega/SG1000/Reference/`, en conservant tous les fichiers et sous-dossiers.
- [x] Actualiser les chemins et verifier le classement.
  - [x] Modifier docs/project/emulations/Tests.Machines.FPS.Reference.md : ranger les builds valides dans Reference/{configuration}.
  - [x] Modifier les chemins de ces machines dans les documents concernes et artifacts/Tests_Machines/Acorn/Acorn Archimedes/Profiling/PerfView/Arm26.Profile.Collect.ps1 ; conserver les chemins historiques imbriques Reference/Debug/Current.
  - [x] Completer docs/project/emulations/Tests.Machines.FPS.Suivi.md avec le nombre de deplacements et le controle des fichiers, sans compilation ni test.

Classement termine : 30 dossiers Current de machines deplaces vers Reference ; fusion du Master Turbo sans ecraser les anciennes references imbriquees. Tous les fichiers deplaces sont verifies par chemin relatif et taille. Les chemins operationnels et la methode du referentiel sont actualises ; les anciennes taches restent l historique des chemins utilises a leur execution. Aucune compilation ni mesure relancee. Aucun commit.

### Exclusion System 1 / System 2 — decision utilisateur
- [x] Clore la campagne sur les 35 machines mesurees, conserver System 1 et System 2 dans le tableau.
  - [x] Modifier docs/project/emulations/Acorn/Acorn System 1/Acorn.System1.Corrections.md : preciser l exclusion du perimetre actuel en conservant le constat sur la metrique LED.
  - [x] Modifier docs/project/emulations/Acorn/Acorn System 2/Acorn.System2.Corrections.md : retirer l attente de media de la campagne active, conserver les constats historiques.
  - [x] Completer docs/project/emulations/Tests.Machines.FPS.Suivi.md : 210 mesures terminees, System 1 / System 2 exclus sur demande, leurs lignes conservees sans modification des valeurs ; aucune nouvelle mesure ni compilation.

Campagne terminee dans le perimetre retenu : 35 machines, 210 mesures. Les lignes System 1 et System 2 sont conservees telles quelles dans le referentiel ; aucune mesure ne sera lancee pour elles. La demande de media System 2 est annulee. Builds de reference, etats, captures et reserves documentees conserves ; notamment le diagnostic intermittent FD/BL Dreamcast, qui ne constitue pas une correction revendiquee. Aucun commit. Mise en pause de l objectif conformement a la consigne utilisateur apres achevement.
