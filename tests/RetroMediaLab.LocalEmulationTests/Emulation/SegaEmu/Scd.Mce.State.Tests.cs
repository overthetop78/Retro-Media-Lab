using System.Buffers.Binary;
using RetroMediaLab.Chips.Controllers.Sega.MCE;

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
}
