
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Factories;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using System.Reflection;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

namespace RetroMediaLab.LocalEmulationTests.Emulation.SegaEmu;

public sealed partial class ScdCdcBindingTests
{
    [Fact]
    public void MceMappingDelegatesAreStableAndAllocationFree()
    {
        using var machine = Create();
        MceMemoryMapping[] mappings = Enum.GetValues<MceMemoryMapping>();
        foreach (var mapping in mappings) machine.ApplyMemoryMapping(mapping);
        machine.ApplyMemoryMapping(MceMemoryMapping.SubWordRamOpenBus);
        var first = machine.SubMemoryMap[12].read8;
        Assert.NotNull(first);
        Assert.Same(machine, first.Target);
        Assert.Equal("s68k_read_bus_8", first.Method.Name);
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        for (int repeat = 0; repeat < 100; repeat++)
            foreach (var mapping in mappings) machine.ApplyMemoryMapping(mapping);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - allocated);
        machine.ApplyMemoryMapping(MceMemoryMapping.SubWordRamOpenBus);
        Assert.Same(first, machine.SubMemoryMap[12].read8);
    }

    [Fact]
    public void MceHardwareStateKeepsTheLegacyMegaCdContextLayout()
    {
        using var machine = Create();
        machine.Initialize(); machine.Reset(true);
        var chip = machine.Controller;
        chip.ElapsedCycles = 123;
        chip.Stopwatch = 456;
        chip.Timer = 789;
        chip.PendingInterrupts = 0x44;
        chip.PendingDmna = 1;
        chip.Cycles = 54321;
        chip.ProgramRam[100] = 0x5a;
        chip.WordRam2M[200] = 0xa5;
        byte[] context = new byte[machine.ContextSize];
        Assert.Equal(context.Length, machine.SaveContext(context));
        Assert.Equal(123u, BinaryPrimitives.ReadUInt32LittleEndian(context.AsSpan(512)));
        Assert.Equal(456u, BinaryPrimitives.ReadUInt32LittleEndian(context.AsSpan(516)));
        Assert.Equal(789u, BinaryPrimitives.ReadUInt32LittleEndian(context.AsSpan(520)));
        Assert.Equal(0x44, context[524]); Assert.Equal(1, context[525]);
        Assert.Equal(54321u, BinaryPrimitives.ReadUInt32LittleEndian(context.AsSpan(526)));
        chip.ProgramRam[100] = 0; chip.WordRam2M[200] = 0;
        chip.ElapsedCycles = 0; chip.Stopwatch = 0; chip.Timer = 0;
        Assert.Equal(context.Length, machine.LoadContext(context, "GENPLUS-GX 1.7.4"));
        byte[] restored = new byte[context.Length]; machine.SaveContext(restored);
        Assert.Equal(context, restored);
    }
    [Fact]
    public void CellAndDotMappingsTargetTheMceAndDetachOnDispose()
    {
        var addressSpace = new CartridgeAddressSpace();
        var machine = Create(addressSpace: addressSpace);
        try
        {
            for (int bank = 0; bank < 2; bank++)
            {
                machine.ApplyMemoryMapping(bank == 0
                    ? MceMemoryMapping.MainCellRamBank0
                    : MceMemoryMapping.MainCellRamBank1);
                machine.ApplyMemoryMapping(bank == 0
                    ? MceMemoryMapping.SubDotRamBank0
                    : MceMemoryMapping.SubDotRamBank1);
                for (int page = 34; page < 36; page++)
                {
                    var main = addressSpace.Main[page];
                    Assert.Same(machine.Controller, main.read8!.Target);
                    Assert.Same(machine.Controller, main.read16!.Target);
                    Assert.Same(machine.Controller, main.write8!.Target);
                    Assert.Same(machine.Controller, main.write16!.Target);
                    Assert.Equal($"ReadCell{bank}Byte", main.read8.Method.Name);
                    Assert.Equal($"ReadCell{bank}Word", main.read16.Method.Name);
                    Assert.Equal($"WriteCell{bank}Byte", main.write8.Method.Name);
                    Assert.Equal($"WriteCell{bank}Word", main.write16.Method.Name);
                    Assert.Same(main.read8, addressSpace.Z80[page].read);
                    Assert.Same(main.write8, addressSpace.Z80[page].write);
                }
                for (int page = 8; page < 12; page++)
                {
                    var sub = machine.SubMemoryMap[page];
                    Assert.Same(machine.Controller, sub.read8!.Target);
                    Assert.Same(machine.Controller, sub.read16!.Target);
                    Assert.Same(machine.Controller, sub.write8!.Target);
                    Assert.Same(machine.Controller, sub.write16!.Target);
                    Assert.Equal($"ReadDot{bank}Byte", sub.read8.Method.Name);
                    Assert.Equal($"ReadDot{bank}Word", sub.read16.Method.Name);
                    Assert.Equal($"WriteDot{bank}Byte", sub.write8.Method.Name);
                    Assert.Equal($"WriteDot{bank}Word", sub.write16.Method.Name);
                }
            }
        }
        finally
        {
            machine.Dispose();
        }
        for (int page = 34; page < 36; page++)
        {
            Assert.Null(addressSpace.Main[page].read8);
            Assert.Null(addressSpace.Main[page].read16);
            Assert.Null(addressSpace.Main[page].write8);
            Assert.Null(addressSpace.Main[page].write16);
            Assert.Null(addressSpace.Z80[page].read);
            Assert.Null(addressSpace.Z80[page].write);
        }
    }
    [Fact]
    public void EveryCompatibleMachinePassesItsSelectedBoardToSegaEmu()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        foreach (string model in new[]
        {
            ModelConstants.MegaCd, ModelConstants.MegaCdSecond,
            ModelConstants.MegaCdThirtyTwoX, ModelConstants.MegaDrive,
            ModelConstants.MegaDriveII, ModelConstants.ThirtyTwoX
        })
        {
            foreach (var revision in MegaCdHardwareRevisions.Original.Concat(MegaCdHardwareRevisions.Second))
            {
                bool second = MegaCdHardwareRevisions.Second.Contains(revision);
                if (model == ModelConstants.MegaCdSecond && !second) continue;
                var configuration = new MachineConfiguration(model, CoreConstants.Id,
                    new Dictionary<string, string>
                    {
                        [SettingsConstants.MegaCdRevision] = revision.Id,
                        [SettingsConstants.MegaCdModel] = second ? ModelConstants.MegaCdII : ModelConstants.MegaCdI,
                        [SettingsConstants.MegaCdEnabled] = bool.TrueString
                    });
                var core = new ManagedCore();
                try
                {
                    typeof(ManagedCore).GetField("_configuration", flags)!.SetValue(core, configuration);
                    var settings = (SystemConfiguration)typeof(ManagedCore).GetMethod("CreateSettings", flags)!.Invoke(core, null)!;
                    Assert.Equal(revision.Mce, settings.CdMceRevision);
                    Assert.Equal(revision.Profile, settings.CdDataControllerProfile);
                    Assert.Equal(1, settings.add_on);
                    var resources = new MachineResources(settings, new byte[320 * 240 * 4],
                        320, 240, 320 * 4, 48000, _ => null,
                        (_, _) => throw new InvalidOperationException(), CancellationToken.None);
                    var board = BoardFactory.Create(model, resources);
                    try
                    {
                        var machine = Assert.IsType<Scd>(global::RetroMediaLab.Tests.Emulation.Sega.SegaEmu.SegaBoardTestAccess.ImplementationType(board).GetProperty("_cd", flags)!.GetValue(board));
                        Assert.Equal(revision.Mce, machine.Controller.Revision);
                        Assert.Equal(revision.Profile, machine.DataController.Profile);
                        Assert.Same(machine, global::RetroMediaLab.Tests.Emulation.Sega.SegaEmu.SegaBoardTestAccess.ImplementationType(board).GetField("_cdComponent", flags)!.GetValue(board));
                    }
                    finally
                    {
                        board.Dispose();
                    }
                }
                finally
                {
                    core.Dispose();
                }
            }
        }
    }
    [Fact]
    public void DisablingMegaCdClearsThePreviousMceSelection()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var core = new ManagedCore();
        try
        {
            var configuration = new MachineConfiguration(ModelConstants.MegaDrive, CoreConstants.Id,
                new Dictionary<string, string>
                {
                    [SettingsConstants.MegaCdEnabled] = bool.TrueString,
                    [SettingsConstants.MegaCdRevision] = MegaCdHardwareRevisions.Board8378952Mce3Id
                });
            typeof(ManagedCore).GetField("_configuration", flags)!.SetValue(core, configuration);
            var settings = (SystemConfiguration)typeof(ManagedCore).GetMethod("CreateSettings", flags)!.Invoke(core, null)!;
            Assert.Equal(MceRevision.Mce3, settings.CdMceRevision);
            configuration = configuration with
            {
                Options = new Dictionary<string, string>
                {
                    [SettingsConstants.MegaCdEnabled] = bool.FalseString
                }
            };
            typeof(ManagedCore).GetField("_configuration", flags)!.SetValue(core, configuration);
            typeof(ManagedCore).GetMethod("FillSettings", flags)!.Invoke(core, [settings]);
            Assert.Null(settings.CdMceRevision);
        }
        finally
        {
            core.Dispose();
        }
    }
}
