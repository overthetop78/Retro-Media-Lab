# BBC Master 512 — diagnostic et références FPS

## Configuration et scénario

Master 128, MOS 3.20/BASIC IV, WD1770, carte 80186 à 10 MHz avec 512 Kio et souris Acorn. Client original `80186 Tube Client 1.01.rom` lu directement dans AppData ; SHA-256 2A3189B2CA721BFCFEC2CFA4F4A140C9990FFF28FE20F8D6D42E87B8B5315292. MOS : 8336C2E3CB5C8495CD30C1889DD5161DA02D28B92DBAB9DD518A6D07DB159FCB.

DOS Plus 2.1 / XIOS 1.03, puis GEM Paint depuis le lecteur B. Le tracé souris maintient le bouton gauche, décrit un carré fermé de 80 unités par côté pendant 320 frames puis relâche 32 frames. Ce cycle reste actif pendant la chauffe et la mesure. Les instantanés d’entrée sont préconstruits.

La capture Paint.Stroke montre le dessin ; Paint.Persist montre la même marque après déplacement du curseur et 100 frames d’attente. Il s’agit d’un tracé persistant, pas de l’empreinte du curseur. Captures sous `artifacts/Tests_Machines/Acorn/BBC Master 512/ScreenShots/` : Bbc.Master.512.Dos21.bmp, Bbc.Master.512.Gem.bmp, Bbc.Master.512.Paint.Stroke.bmp et Bbc.Master.512.Paint.Persist.bmp.

ADFS sélectionné dans les quatre bits bas de CMOS[19], uniquement dans cette instance du banc. Calendrier initial fixé au 19 décembre 2026 à 00:00:00 via les registres RTC existants, puis horloge laissée active, pour un démarrage reproductible indépendant de l’heure hôte. Après 80 frames : reset froid avec Shift, relâchement après 121 frames et attente 2079 frames ; B: puis GEM PAINT, attente de chargement, tracé initial et déplacement du curseur. Dix secondes réelles de chauffe, puis trente secondes réelles mesurées ; comptage des frames CRTC réellement émulées.

La machine avec 80186 ne possède pas encore de contexte complet publié : démarrage rejoué identique selon le protocole de référence, pas de sauvegarde Master 128 utilisée comme substitut. Piste de raccordement futur : état CPU 80186 complet (prélecture, répétitions, DMA, interruptions, timers), carte/rafraîchissement, RAM, Tube ULA et échéances. Aucun mécanisme partiel n’est annoncé comme sauvegarde machine.

## Médias et provenance

- Archive originale 8BS, récupérée sur son [miroir Acorn Huininga](https://acorn.huininga.nl/pub/mirrors/8bs.com/othrdnld/utilities/512gemdiscs.zip), conservée sous `artifacts/References/Machines/Acorn/BBC Master 512/512gemdiscs.zip`. SHA-256 70E9E86018B20F15F90BA356B908691420B9AE1F80ACE07121A6BE4AB79D4E85. Le site 8BS original ne répondait pas en HTTP/HTTPS.
- `Gem Disc 1 v21.640`, extrait sans transformation dans ce même dossier : 655 360 octets, SHA-1 17A6195BDCDC1B6FB7B2D7B106B2225A857CAEFC, SHA-256 8043F81826ECA31E7A1B624A8DF97C29E27A4A7C297522E68C504873BAC30C03. Profil existant acorn.adfs.640.
- GEM fourni : `G:\Retro\Ordinateurs\Acorn\Acorn BBC Master\Disquettes\Operating System [ADL]\BBC Master 512\BBCMaster512-Disc2-GemApplications.img`, SHA-1 0FD737AB5C8499727E6EC3711E59566E702244E7, identique à GEM2.800 de l’archive. Profil existant acorn.dosplus.800 : 80 cylindres, 2 faces, secteurs 1024 octets R=1–5.
- Les disquettes GEM Data et Miscellaneous fournies restent disponibles ; aucun original n’est modifié ou copié pour les mesures. Tous les médias sont ouverts en lecture seule et fermés dans finally.

## Problème rencontré : image DOS Plus 1.2 incompatible avec cette configuration

La première image fournie BBCMaster512-Disc1-DosPlusBoot.adl (655 360 octets) a le SHA-256 F8F4A2DE37424DDA4C327FC5824D1232A24D9A1BD39B604B0AA71DA84891B103. Elle est identique à l’image B-em/G7JJF/MAME DOS Plus 1.2 déjà étudiée dans la [validation existante](</F:/GW GUI/docs/machines/Acorn/BBC Master/Master 512/board-validation.md>). Cette documentation identifiait déjà les octets et le même blocage ; la nouvelle trace reproduit ce mécanisme et ne découvre pas un nouveau défaut matériel.

Première interruption 6 : CS:IP=0000:008C, opcode 67, cycle parasite 260 747 550. Le saut à 5A00:5FFE utilise FF AF 06 C3 et mène à 0000:0000. Quatre octets du noyau en RAM 5FFFC–5FFFF sont modifiés : 06 88 16 9D deviennent 00 50 FF AF. Le 80186 a raison de refuser 67 à cet endroit.

La première écriture divergente vient du sondage mémoire DOS : CS:IP=6012:4644, ES:DI=9000:FFFC, adresse bus 9FFFC, alias RAM 5FFFC, ancien octet 06, nouvel octet 00. Les sondages suivants écrivent les mots 5000 et AFFF à cet emplacement. Ce miroir est également décrit dans la référence MAME citée par la validation historique ; aucune modification de cartographie n’est justifiée par cet essai.

La validation existante compare les CPM3.SYS : l’image initiale utilise CMP WORD PTR [2C97],0380 (896 Kio), contre 0200 (512 Kio) dans une autre édition 1.2 qui démarre. L’inégalité lance ici un test mémoire destructif. Le DAT/DSC fourni contient aussi DOS Plus 1.2 / XIOS 1.00 avec la comparaison 0380 (signature à l’offset DAT 3D5AC) ; il ne constitue donc pas une édition système indépendante et compatible. Son auteur ou sa destination matérielle historique ne sont pas déduits de ces seuls octets.

**Résolution : sélectionner l’édition DOS Plus 2.1 compatible déjà validée, sans modifier la ROM, le logiciel, la RAM ou le CPU.** L’invite A>, puis GEM Desktop et GEM Paint sont atteints et capturés. Le correctif RETF historique est déjà présent dans le CPU courant ; il n’a pas été modifié.

Les callbacks temporaires CPU et cartographie, le tampon circulaire et les modes de trace ont été retirés. Aucune instrumentation ne reste dans les sources de production pour ces essais. Les faits utiles sont consolidés ici ; les petits relevés FirstFault/WriteWatch restent identifiables, les images RAM et historiques détaillés peuvent être supprimés.

## Code du banc : avant et après

Les changements persistants concernent la configuration logicielle et le scénario du banc, pas un correctif de puce. Le banc possède le cœur et les deux images et les libère dans finally.

Fichier : `artifacts/Tests_Machines/Acorn/BBC Master 512/Benchmarks/Bbc.Master.512.Fps.Reference.cs`.

### Code à remplacer

```csharp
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
internal static class BbcMaster512FpsReference
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Root = "artifacts/Tests_Machines/Acorn/BBC Master 512";
    private const string Document = "docs/project/emulations/Tests.Machines.FPS.Reference.md";
    private const string Firmware = @"C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\acorn\Firmware";
    private const int BootFrames = 300;
    private static string MediaPath = @"G:\Retro\Ordinateurs\Acorn\Acorn BBC Master\Disquettes\Operating System [ADL]\BBC Master 512\BBCMaster512-Disc1-DosPlusBoot.adl";
    private static BbcMicroMachine CreateBoard(byte[] system)
    {
        const int bankBytes = 16 * 1024;
        if (system.Length != 128 * 1024) throw new InvalidDataException("Master system ROM must contain 128 KiB.");
        var banks = new Dictionary<int, byte[]>();
        for (int bank = 9; bank <= 15; bank++)
            banks[bank] = system.AsSpan((bank - 9 + 1) * bankBytes, bankBytes).ToArray();
        byte[] basic = banks[12];
        banks.Remove(12);
        return new BbcMicroMachine(system.AsSpan(0, bankBytes), basic, memoryBytes: 32 * 1024,
            characters: File.ReadAllBytes(Path.Combine(Firmware, "saa5050")),
            diskInterface: true, optionRoms: banks, wd1770: true, expandedIo: true, master: true, coprocessor: RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Enums.MasterCoprocessor.Master512,
            coprocessorRom: File.ReadAllBytes(Path.Combine(Firmware, "Acorn Master 512 BIOS.rom")));
    }

    private static void Press(BbcMicroMachine machine, EmulationKey key)
    {
        machine.SetInput(EmulationInputSnapshot.Empty with { Keys = new HashSet<EmulationKey> { key } });
        Frames(machine, 60);
        machine.SetInput(EmulationInputSnapshot.Empty);
        Frames(machine, 100);
    }

    private static void Frames(BbcMicroMachine machine, int count)
    {
        for (int i = 0; i < count; i++) { machine.RunFrame(); machine.DrainAudio(); }
    }
    private static void Type(BbcMicroMachine machine, string text)
    {
        foreach (char character in text)
        {
            var key = character == '\r' ? EmulationKey.Return : char.IsAsciiLetter(character)
                ? Enum.Parse<EmulationKey>(char.ToUpperInvariant(character).ToString()) : EmulationKey.F24;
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
    private static long Entries(object cpu, string field)
    {
        object? frontend = cpu.GetType().GetField(field, Hidden)?.GetValue(cpu);
        object? engine = frontend?.GetType().GetField("_engine", Hidden)!.GetValue(frontend);
        return engine is null ? 0 : (long)engine.GetType().GetField("_diagnosticEntries", Hidden)!.GetValue(engine)!;
    }
    public static int Main(string[] args)
    {
        string config = args[0], mode = args[1], commit = args[2];
        Directory.CreateDirectory(Root + "/Results");
        BbcMicroMachine? machine = null;
        IEmulationDiskImage? disk = null;
        string resultPath = $"{Root}/Results/Bbc.Master.512.Reference.{config}.{mode}.json";
        try
        {
            machine = CreateBoard(File.ReadAllBytes(Path.Combine(Firmware, "Acorn Master MOS 3.20 (128K).rom")));
            disk = EmulationSdk.MediaProcessing.OpenDiskAsync(MediaPath, writable: false).GetAwaiter().GetResult();
            machine.AttachFloppy(0, disk);
            Frames(machine, BootFrames);
            object board = typeof(BbcMicroMachine).GetField("_master512", Hidden)!.GetValue(machine)!;
            var parasite = (RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186)
                board.GetType().GetField("_cpu", Hidden)!.GetValue(board)!;
            if (config != "PrepareBoot")
            {
                Type(machine, "dos\r");
                Frames(machine, 1500);
            }
            if (config.StartsWith("Prepare", StringComparison.Ordinal))
            {
                Capture(machine, config == "PrepareBoot" ? "Bbc.Master.512.Boot" : "Bbc.Master.512.Dos");
                Console.WriteLine(JsonSerializer.Serialize(new { HostPc = machine.Cpu.PC, ParasiteCs = parasite.Segment(1),
                    ParasiteIp = parasite.IP, ParasiteCycles = parasite.Cycles, Video = Hash(machine.Video.Render()) }));
                return 0;
            }
            machine.SetOption("acornemu.6502-execution", mode == "Dynarec" ? "dynarec" : "interpreter");
            machine.SetOption("acornemu.80186-execution", mode == "Dynarec" ? "dynarec" : "interpreter");
            if (machine.Cpu.UseDynarec != (mode == "Dynarec") || parasite.UseDynarec != (mode == "Dynarec"))
                throw new InvalidOperationException("CPU engine selection failed.");
            string initialVideo = Hash(machine.Video.Render());
            var warmup = Stopwatch.StartNew();
            while (warmup.Elapsed.TotalSeconds < WarmupSeconds) { machine.RunFrame(); machine.DrainAudio(); }
            object? HostEngine()
            {
                object? frontend = typeof(RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502)
                    .GetField("_portableFrontend", Hidden)!.GetValue(machine.Cpu);
                return frontend?.GetType().GetField("_engine", Hidden)!.GetValue(frontend);
            }
            long HostEntries() => HostEngine() is { } e ? (long)e.GetType().GetField("_diagnosticEntries", Hidden)!.GetValue(e)! : 0;
            long hostBefore = HostEntries(), parasiteBefore = Entries(parasite, "_portable80186Frontend");
            long frameBefore = machine.Video.Frame;
            var timer = Stopwatch.StartNew();
            while (timer.Elapsed.TotalSeconds < MeasurementSeconds) { machine.RunFrame(); machine.DrainAudio(); }
            timer.Stop();
            long frames = machine.Video.Frame - frameBefore;
            long hostEntries = HostEntries() - hostBefore, parasiteEntries = Entries(parasite, "_portable80186Frontend") - parasiteBefore;
            if (frames <= 0 || mode == "Dynarec" && (hostEntries == 0 || parasiteEntries == 0))
                throw new InvalidOperationException("Video or native CPU activity missing.");
            double fps = frames / timer.Elapsed.TotalSeconds;
            var result = new { Machine = "BbcMaster512", Commit = commit, Configuration = config, Mode = mode,
                Frames = frames, Seconds = timer.Elapsed.TotalSeconds, Fps = fps, WarmupSeconds,
                StartMode = "ColdBootReplay", InitialVideoSha256 = initialVideo,
                HostNativeEntries = hostEntries, ParasiteNativeEntries = parasiteEntries,
                MediaPath = MediaPath, MediaSha256 = Hash(File.ReadAllBytes(MediaPath)),
                ChipsSha256 = Hash(File.ReadAllBytes(parasite.GetType().Assembly.Location)) };
            File.WriteAllText(resultPath, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            string document = File.ReadAllText(Document).Replace("\r\n", "\n");
            int start = document.IndexOf("### BbcMaster512\n", StringComparison.Ordinal);
            int row = document.IndexOf("| Référence |", start, StringComparison.Ordinal), end = document.IndexOf('\n', row);
            string[] cells = document[row..end].Split('|');
            int column = 3 + (config == "Debug" ? 0 : config == "DebugOptimized" ? 2 : 4) + (mode == "Dynarec" ? 1 : 0);
            cells[2] = " " + commit + " "; cells[column] = " " + fps.ToString("F3", CultureInfo.InvariantCulture) + " ";
            File.WriteAllText(Document, document[..row] + string.Join('|', cells) + document[end..]);
            Console.WriteLine(JsonSerializer.Serialize(result));
            return 0;
        }
        catch (Exception error)
        {
            File.WriteAllText(resultPath + ".Failure.json", JsonSerializer.Serialize(new { Error = error.ToString() }));
            Console.Error.WriteLine(error); return 1;
        }
        finally { try { machine?.Dispose(); } finally { disk?.Dispose(); } }
    }
}
```

### Nouveau code complet

```csharp
using System.IO;
using R = RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Constants.Hd146818Constants;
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
internal static class BbcMaster512FpsReference
{
    private static readonly DateTime ReferenceDate = new(2026, 12, 19, 0, 0, 0, DateTimeKind.Unspecified);
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Root = "artifacts/Tests_Machines/Acorn/BBC Master 512";
    private const string Document = "docs/project/emulations/Tests.Machines.FPS.Reference.md";
    private const string Firmware = @"C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\acorn\Firmware";
    private const int BootFrames = 300;
    private static string MediaPath = Path.GetFullPath("artifacts/References/Machines/Acorn/BBC Master 512/Gem Disc 1 v21.640");
    private const string GemMediaPath = @"G:\Retro\Ordinateurs\Acorn\Acorn BBC Master\Disquettes\Operating System [ADL]\BBC Master 512\BBCMaster512-Disc2-GemApplications.img";
    private static BbcMicroMachine CreateBoard(byte[] system)
    {
        const int bankBytes = 16 * 1024;
        if (system.Length != 128 * 1024) throw new InvalidDataException("Master system ROM must contain 128 KiB.");
        var banks = new Dictionary<int, byte[]>();
        for (int bank = 9; bank <= 15; bank++)
            banks[bank] = system.AsSpan((bank - 9 + 1) * bankBytes, bankBytes).ToArray();
        byte[] basic = banks[12];
        banks.Remove(12);
        var machine = new BbcMicroMachine(system.AsSpan(0, bankBytes), basic, memoryBytes: 32 * 1024,
            characters: File.ReadAllBytes(Path.Combine(Firmware, "saa5050")),
            diskInterface: true, optionRoms: banks, wd1770: true, expandedIo: true, master: true, coprocessor: RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Enums.MasterCoprocessor.Master512,
            coprocessorRom: File.ReadAllBytes(Path.Combine(Firmware, "80186 Tube Client 1.01.rom")), userPortPointer: true);
        var clock = (RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Services.MasterClock)
            typeof(BbcMicroMachine).GetField("_masterClock", Hidden)!.GetValue(machine)!;
        clock.WriteRegister(19, (byte)((clock.ReadRegister(19) & 0xf0) | 8));
        byte control = clock.ReadRegister(R.StatusB);
        byte Encode(int value) => (control & R.BinaryData) != 0 ? (byte)value : (byte)((value / 10 << 4) | value % 10);
        clock.WriteRegister(R.StatusB, (byte)(control | R.StopUpdates));
        clock.WriteRegister(R.Seconds, Encode(ReferenceDate.Second));
        clock.WriteRegister(R.Minutes, Encode(ReferenceDate.Minute));
        clock.WriteRegister(R.Hours, Encode(ReferenceDate.Hour));
        clock.WriteRegister(R.DayOfWeek, Encode((int)ReferenceDate.DayOfWeek + 1));
        clock.WriteRegister(R.Day, Encode(ReferenceDate.Day));
        clock.WriteRegister(R.Month, Encode(ReferenceDate.Month));
        clock.WriteRegister(R.Year, Encode(ReferenceDate.Year % 100));
        clock.WriteRegister(R.StatusB, control);
        return machine;
    }

    private static void Press(BbcMicroMachine machine, EmulationKey key)
    {
        machine.SetInput(EmulationInputSnapshot.Empty with { Keys = new HashSet<EmulationKey> { key } });
        Frames(machine, 60);
        machine.SetInput(EmulationInputSnapshot.Empty);
        Frames(machine, 100);
    }

    private static void Frames(BbcMicroMachine machine, int count)
    {
        for (int i = 0; i < count; i++) { machine.RunFrame(); machine.DrainAudio(); }
    }
    private static void Type(BbcMicroMachine machine, string text)
    {
        foreach (char character in text)
        {
            var key = character == '\r' ? EmulationKey.Return : char.IsAsciiLetter(character)
                ? Enum.Parse<EmulationKey>(char.ToUpperInvariant(character).ToString()) : EmulationKey.F24;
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
    private static readonly EmulationInputSnapshot[] DrawingInputs =
    [
        EmulationInputSnapshot.Empty with { Pointer = new(1, 0, 0, true, false, false) },
        EmulationInputSnapshot.Empty with { Pointer = new(0, 1, 0, true, false, false) },
        EmulationInputSnapshot.Empty with { Pointer = new(-1, 0, 0, true, false, false) },
        EmulationInputSnapshot.Empty with { Pointer = new(0, -1, 0, true, false, false) },
        EmulationInputSnapshot.Empty,
        EmulationInputSnapshot.Empty with { Pointer = new(-1, -1, 0, false, false, false) }
    ];
    private static void DrawFrame(BbcMicroMachine machine, long step)
    {
        int phase = (int)(step % 352);
        machine.SetInput(DrawingInputs[phase < 320 ? phase / 80 : 4]);
        machine.RunFrame();
        machine.DrainAudio();
    }
    private const int WarmupSeconds = 10;
    private const int MeasurementSeconds = 30;
    private static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static long Entries(object cpu, string field)
    {
        object? frontend = cpu.GetType().GetField(field, Hidden)?.GetValue(cpu);
        object? engine = frontend?.GetType().GetField("_engine", Hidden)!.GetValue(frontend);
        return engine is null ? 0 : (long)engine.GetType().GetField("_diagnosticEntries", Hidden)!.GetValue(engine)!;
    }
    public static int Main(string[] args)
    {
        string config = args[0], mode = args[1], commit = args[2];
        Directory.CreateDirectory(Root + "/Results");
        BbcMicroMachine? machine = null;
        IEmulationDiskImage? disk = null;
        IEmulationDiskImage? gemDisk = null;
        string resultPath = $"{Root}/Results/Bbc.Master.512.Reference.{config}.{mode}.json";
        try
        {
            machine = CreateBoard(File.ReadAllBytes(Path.Combine(Firmware, "Acorn Master MOS 3.20 (128K).rom")));
            disk = EmulationSdk.MediaProcessing.OpenDiskAsync(MediaPath, writable: false, formatId: "acorn.adfs.640").GetAwaiter().GetResult();
            machine.AttachFloppy(0, disk);
            gemDisk = EmulationSdk.MediaProcessing.OpenDiskAsync(GemMediaPath, writable: false, formatId: "acorn.dosplus.800").GetAwaiter().GetResult();
            machine.AttachFloppy(1, gemDisk);
            Frames(machine, 80);
            Console.WriteLine($"{config}: initialisation Tube effectuée, démarrage DOS Plus.");
            object board = typeof(BbcMicroMachine).GetField("_master512", Hidden)!.GetValue(machine)!;
            var parasite = (RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186)
                board.GetType().GetField("_cpu", Hidden)!.GetValue(board)!;
            if (config != "PrepareBoot")
            {
                machine.SetInput(EmulationInputSnapshot.Empty with { Keys = new HashSet<EmulationKey> { EmulationKey.LeftShift } });
                machine.Reset(true);
                Frames(machine, 121);
                machine.SetInput(EmulationInputSnapshot.Empty);
                Frames(machine, 2079);
                Console.WriteLine($"{config}: démarrage DOS rejoué, chargement de la scène graphique.");
                if (config != "PrepareDos")
                {
                    Type(machine, config == "PrepareGem" ? "B:\rGEM\r" : "B:\rGEM PAINT\r");
                    Frames(machine, 1600);
                    int stableWindows = 0;
                    for (int loadFrames = 1600; loadFrames < 6000 && stableWindows < 2; loadFrames += 400)
                    {
                        long before = machine.FloppyReadBytes(1);
                        Frames(machine, 400);
                        stableWindows = machine.FloppyReadBytes(1) == before ? stableWindows + 1 : 0;
                    }
                }
            }
            if (config != "PrepareBoot" && config != "PrepareDos" && config != "PrepareGem")
            {
                machine.SetInput(EmulationInputSnapshot.Empty); Frames(machine, 1);
                machine.SetInput(EmulationInputSnapshot.Empty); Frames(machine, 1);
                for (int step = 0; step < 352; step++) DrawFrame(machine, step);
                if (config == "PreparePaint") Capture(machine, "Bbc.Master.512.Paint.Stroke");
                for (int step = 0; step < 40; step++)
                {
                    machine.SetInput(DrawingInputs[5]); Frames(machine, 1);
                }
                machine.SetInput(EmulationInputSnapshot.Empty); Frames(machine, 100);
                if (config == "PreparePaint") Capture(machine, "Bbc.Master.512.Paint.Persist");
            }
            if (config.StartsWith("Prepare", StringComparison.Ordinal))
            {
                Capture(machine, config == "PrepareBoot" ? "Bbc.Master.512.Boot" : config == "PrepareDos" ? "Bbc.Master.512.Dos21" : config == "PrepareGem" ? "Bbc.Master.512.Gem" : "Bbc.Master.512.Paint");
                Console.WriteLine(JsonSerializer.Serialize(new { HostPc = machine.Cpu.PC, ParasiteCs = parasite.Segment(1),
                    ParasiteIp = parasite.IP, ParasiteCycles = parasite.Cycles, Video = Hash(machine.Video.Render()) }));
                return 0;
            }
            machine.SetOption("acornemu.6502-execution", mode == "Dynarec" ? "dynarec" : "interpreter");
            machine.SetOption("acornemu.80186-execution", mode == "Dynarec" ? "dynarec" : "interpreter");
            if (machine.Cpu.UseDynarec != (mode == "Dynarec") || parasite.UseDynarec != (mode == "Dynarec"))
                throw new InvalidOperationException("CPU engine selection failed.");
            string initialVideo = Hash(machine.Video.Render());
            string initialHost = Hash(JsonSerializer.SerializeToUtf8Bytes(machine.Cpu.CaptureState()));
            string initialParasite = Hash(JsonSerializer.SerializeToUtf8Bytes(new {
                Registers = Enumerable.Range(0, 8).Select(parasite.Register).ToArray(),
                Segments = Enumerable.Range(0, 4).Select(parasite.Segment).ToArray(), parasite.IP, parasite.Flags, parasite.Cycles }));
            string initialRam = Hash((byte[])board.GetType().GetField("_ram", Hidden)!.GetValue(board)!);
            Console.WriteLine($"{config} {mode}: GEM Paint prêt, chauffe puis mesure.");
            long drawStep = 0;
            var warmup = Stopwatch.StartNew();
            while (warmup.Elapsed.TotalSeconds < WarmupSeconds) DrawFrame(machine, drawStep++);
            object? HostEngine()
            {
                object? frontend = typeof(RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502)
                    .GetField("_portableFrontend", Hidden)!.GetValue(machine.Cpu);
                return frontend?.GetType().GetField("_engine", Hidden)!.GetValue(frontend);
            }
            long HostEntries() => HostEngine() is { } e ? (long)e.GetType().GetField("_diagnosticEntries", Hidden)!.GetValue(e)! : 0;
            long hostBefore = HostEntries(), parasiteBefore = Entries(parasite, "_portable80186Frontend");
            long frameBefore = machine.Video.Frame;
            var timer = Stopwatch.StartNew();
            while (timer.Elapsed.TotalSeconds < MeasurementSeconds) DrawFrame(machine, drawStep++);
            timer.Stop();
            long frames = machine.Video.Frame - frameBefore;
            long hostEntries = HostEntries() - hostBefore, parasiteEntries = Entries(parasite, "_portable80186Frontend") - parasiteBefore;
            if (frames <= 0 || mode == "Dynarec" && parasiteEntries == 0)
            {
                object? Statistics(object? engine)
                {
                    if (engine is null) return null;
                    object value = engine.GetType().GetMethod("GetSnapshotDiagnostics", Hidden)!.Invoke(engine, null)!;
                    return JsonSerializer.SerializeToElement(value, value.GetType());
                }
                object? parasiteFrontend = parasite.GetType().GetField("_portable80186Frontend", Hidden)!.GetValue(parasite);
                object? parasiteEngine = parasiteFrontend?.GetType().GetField("_engine", Hidden)!.GetValue(parasiteFrontend);
                Capture(machine, "Bbc.Master.512.NativeActivity.Failure");
                File.WriteAllText(Root + "/Results/Bbc.Master.512.NativeActivity.json", JsonSerializer.Serialize(new {
                    Frames = frames, Seconds = timer.Elapsed.TotalSeconds, HostEntries = hostEntries, ParasiteEntries = parasiteEntries,
                    HostRequested = machine.Cpu.UseDynarec, ParasiteRequested = parasite.UseDynarec,
                    HostStatistics = Statistics(HostEngine()), ParasiteStatistics = Statistics(parasiteEngine),
                    ParasiteCs = parasite.Segment(1), ParasiteIp = parasite.IP, ParasiteCycles = parasite.Cycles,
                    ParasiteFlags = parasite.Flags, ParasiteHalted = parasite.GetType().GetField("_halted", Hidden)!.GetValue(parasite)
                }, new JsonSerializerOptions { WriteIndented = true }));
                throw new InvalidOperationException("Video or native CPU activity missing.");
            }
            double fps = frames / timer.Elapsed.TotalSeconds;
            var result = new { Machine = "BbcMaster512", Commit = commit, Configuration = config, Mode = mode,
                Frames = frames, Seconds = timer.Elapsed.TotalSeconds, Fps = fps, WarmupSeconds,
                StartMode = "ColdBootReplay", Workload = "GEM Paint: square 80 units per side, left held 320 of 352 frames", InitialVideoSha256 = initialVideo,
                InitialHostSha256 = initialHost, InitialParasiteRegistersSha256 = initialParasite,
                InitialParasiteRamSha256 = initialRam, ReferenceDate = ReferenceDate.ToString("O", CultureInfo.InvariantCulture),
                HostNativeEntries = hostEntries, ParasiteNativeEntries = parasiteEntries,
                HostNativeEntriesBefore = hostBefore, HostNativeEntriesAfter = hostBefore + hostEntries,
                ParasiteNativeEntriesBefore = parasiteBefore, ParasiteNativeEntriesAfter = parasiteBefore + parasiteEntries,
                HostEngineRequested = machine.Cpu.UseDynarec, ParasiteEngineRequested = parasite.UseDynarec,
                HostNativeDuringMeasurement = hostEntries > 0, ParasiteNativeDuringMeasurement = parasiteEntries > 0,
                HostInterpretedDuringMeasuredWindow = mode == "Dynarec" && hostEntries == 0,
                MediaPath = MediaPath, MediaSha256 = Hash(File.ReadAllBytes(MediaPath)),
                GemMediaPath = GemMediaPath, GemMediaSha256 = Hash(File.ReadAllBytes(GemMediaPath)),
                MosSha256 = Hash(File.ReadAllBytes(Path.Combine(Firmware, "Acorn Master MOS 3.20 (128K).rom"))),
                ParasiteRomSha256 = Hash(File.ReadAllBytes(Path.Combine(Firmware, "80186 Tube Client 1.01.rom"))),
                ChipsSha256 = Hash(File.ReadAllBytes(parasite.GetType().Assembly.Location)) };
            File.WriteAllText(resultPath, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            string document = File.ReadAllText(Document).Replace("\r\n", "\n");
            int start = document.IndexOf("### BbcMaster512\n", StringComparison.Ordinal);
            int row = document.IndexOf("| Référence |", start, StringComparison.Ordinal), end = document.IndexOf('\n', row);
            string[] cells = document[row..end].Split('|');
            int column = 3 + (config == "Debug" ? 0 : config == "DebugOptimized" ? 2 : 4) + (mode == "Dynarec" ? 1 : 0);
            cells[2] = " " + commit + " "; cells[column] = " " + fps.ToString("F3", CultureInfo.InvariantCulture) + " ";
            File.WriteAllText(Document, document[..row] + string.Join('|', cells) + document[end..]);
            Console.WriteLine(JsonSerializer.Serialize(result));
            return 0;
        }
        catch (Exception error)
        {
            File.WriteAllText(resultPath + ".Failure.json", JsonSerializer.Serialize(new { Error = error.ToString() }));
            Console.Error.WriteLine(error); return 1;
        }
        finally { try { machine?.Dispose(); } finally { try { disk?.Dispose(); } finally { gemDisk?.Dispose(); } } }
    }
}
```

## Résultats de référence

Base Git 36107b1f9 + worktree, Windows x64, charge hôte non isolée. Les empreintes des DLL et des médias sont dans chaque résultat JSON.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 22,667 | 2,312 |
| DebugOptimized | 124,552 | 7,661 |
| Release | 149,145 | 6,650 |

## Références techniques réutilisées

- `docs/machines/Acorn/BBC Master/Master 512/board-validation.md` : diagnostic de l’image 1.2, correction RETF déjà intégrée et configuration 2.1 validée.
- `docs/machines/Acorn/BBC Master/Master 512/dos-plus-800.md` : géométrie des images GEM, lancement de Paint et parcours souris.
- `docs/machines/Acorn/BBC Master/Master 512/hdd-dos-plus.md` : raccordement Winchester, distinct du scénario disquette retenu.

## Contrôle d’activité native

Le premier passage Release dynarec a échoué au contrôle d’activité. Les compteurs détaillés n’étaient pas écrits avant cette vérification ; le banc est complété pour conserver ces observations et une capture avant de conclure à un défaut du moteur. Aucune valeur FPS n’est publiée pour ce passage.

### Résultat du contrôle d’activité

Le relevé détaillé contient 228 frames en 30,0821998 s, 16 521 448 entrées natives 80186 et zéro entrée native hôte pendant la mesure. L’hôte totalise déjà 26 264 entrées natives lors du démarrage/chauffe ; ses 3899 blocs installés ont tous été retirés, cache final vide. Paint continue le tracé et le 80186 n’est pas arrêté. L’échec provenait du contrôle du banc qui regroupait ces observations sous « activité vidéo ou native manquante ».

Le protocole de référence demande de signaler les replis. Le JSON distingue donc maintenant les compteurs de chaque CPU, leurs totaux avant/après, le moteur demandé et la présence de natif dans la fenêtre. Un passage avec zéro natif 80186 reste refusé ; l’absence de natif hôte est enregistrée explicitement comme repli observé, sans prétendre que les deux CPU ont exécuté du natif pendant la mesure. Aucun mécanisme de repli nouveau n’est ajouté au produit et aucune correction de puce n’est utilisée pour forcer un compteur.

Pistes pour le 6502 : invalidations des blocs de code pendant les écritures graphiques et changements de cartographie, rythme compilation/retrait et seuil de chauffe. La cause exacte des retraits n’est pas établie par ce seul relevé. Ces essais FPS ne valident pas le chemin natif hôte sous cette charge.

Passage Release complet : 6,649661 FPS, 1396 entrées natives hôte et 14 484 698 entrées natives 80186 dans la fenêtre ; les deux moteurs sont actifs cette fois. Même vidéo initiale, même contexte hôte, mêmes registres et RAM 80186 initiaux que le passage interpréteur. Les précédents passages sans natif hôte montrent que la disponibilité des blocs varie ; ils ne sont pas effacés du diagnostic. Le débit reste très inférieur à l’interpréteur ; aucune amélioration de performance n’est revendiquée.

## Contrôle final de la matrice

Six passages terminés dans les trois configurations. Les empreintes initiales vidéo, contexte hôte, registres et RAM 80186 concordent, ainsi que les médias et ROM. Les DLL de chaque configuration correspondent aux empreintes enregistrées. Les modes interprétés totalisent zéro entrée native ; les trois passages dynarec finaux en exécutent sur les deux CPU. Debug dynarec : 20 784 entrées hôte et 4 976 220 entrées 80186. Le débit très inférieur du dynarec reste un problème documenté, sans nouvelle optimisation dans cette campagne. Ces mesures ne constituent pas une validation complète des contextes 80186 ni du PCM.

Les trois builds, les médias de référence et les captures de Paint sont conservés pour réutilisation.
