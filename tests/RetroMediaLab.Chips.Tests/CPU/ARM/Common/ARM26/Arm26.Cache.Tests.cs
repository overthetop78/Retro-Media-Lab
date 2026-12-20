using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using System.Buffers.Binary;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;
namespace RetroMediaLab.Chips.Tests.CPU.ARM.Common.ARM26;

public sealed partial class Arm26Tests
{
    [Theory]
    [InlineData(0u, 2)]
    [InlineData(4u, 3)]
    [InlineData(8u, 4)]
    [InlineData(12u, 4)]
    public void Arm3ResumesAtTheCriticalWordAndOverlapsTheLoadInternalCycle(uint offset, int reads)
    {
        var (cpu, bus) = CachedLoad(offset);
        cpu.Step();
        Assert.Equal(offset / 4 + 1, cpu.GetRegister(3));
        Assert.Equal(Enumerable.Range(0, reads).Select(word => 256u + (uint)word * 4),
            DataReads(bus));
        cpu.Step();
        Assert.Equal(new uint[] { 256, 260, 264, 268 }, DataReads(bus));
    }

    [Fact]
    public void Arm3FirstWordAbortStopsTheBurstAndAbortsTheRequestedLoad()
    {
        var (cpu, bus) = CachedLoad(8);
        bus.AbortRead = 256;
        cpu.Step();
        Assert.Equal(new uint[] { 256 }, DataReads(bus));
        Assert.Equal(0u, cpu.GetRegister(3));
        Assert.Equal(16u, cpu.PC);
    }

    [Fact]
    public void Arm3IgnoresAbortAfterTheFirstWordOfAnAcceptedLine()
    {
        var (cpu, bus) = CachedLoad(0, 0xe5924004);
        bus.AbortRead = 260;
        cpu.Step();
        Assert.Equal(1u, cpu.GetRegister(3));
        cpu.Step();
        Assert.Equal(2u, cpu.GetRegister(4));
        Assert.Equal(new uint[] { 256, 260, 264, 268 }, DataReads(bus));
    }

    [Fact]
    public void Arm3ResetCancelsTheOutstandingBurstWithoutReadingItsTail()
    {
        var (cpu, bus) = CachedLoad(0);
        cpu.Step();
        Assert.Equal(new uint[] { 256, 260 }, DataReads(bus));
        bus.Accesses.Clear();
        cpu.Reset();
        Assert.Empty(DataReads(bus));
        bus.Words[256] = 77;
        Run(cpu, 6);
        Assert.Equal(77u, cpu.GetRegister(3));
    }

    [Fact]
    public void Arm3FinishesTheInstructionLineBeforeIssuingAStore()
    {
        var (cpu, bus) = CachedLoad(0, 0xe3a0304d, 0xe5823000);
        Run(cpu, 2);
        bus.BeforeWrite = address =>
        {
            Assert.Equal(256u, address);
            Assert.Equal(new uint[] { 32, 36, 40, 44 }, bus.Accesses
                .Where(access => access.Instruction && access.Address >= 32 && access.Address < 48)
                .Select(access => access.Address));
        };
        cpu.Step();
        Assert.Equal(77u, bus.Words[256]);
    }

    [Fact]
    public void Arm3FlushCannotPublishTheOldPendingLineAfterInvalidation()
    {
        var (cpu, bus) = CachedLoad(0, 0xe1a00000, 0xee011f10, 0xe5924000);
        cpu.Step();
        bus.Words[256] = 91;
        Run(cpu, 3);
        Assert.Equal(91u, cpu.GetRegister(4));
        Assert.Equal(2, DataReads(bus).Count(address => address == 256));
    }

    [Fact]
    public void ContextPreservesPendingCacheFillAndRemainingBusReads()
    {
        var (cpu, bus) = CachedLoad(0, 0xe5924004);
        cpu.Step();
        Assert.Equal(new uint[] { 256, 260 }, DataReads(bus));
        byte[] snapshot = cpu.SaveContext();
        bus.Accesses.Clear();
        Run(cpu, 3);
        byte[] expected = cpu.SaveContext();
        var expectedReads = bus.Accesses.ToArray();
        for (int repeat = 0; repeat < 3; repeat++)
        {
            bus.Accesses.Clear();
            cpu.LoadContext(snapshot);
            Assert.Empty(bus.Accesses);
            Run(cpu, 3);
            Assert.Equal(expectedReads, bus.Accesses);
            Assert.Equal(expected, cpu.SaveContext());
        }
    }

    [Fact]
    public void ContextRejectsInvalidPendingCacheWordWithoutTouchingBusOrCpu()
    {
        var (cpu, bus) = CachedLoad(0);
        cpu.Step();
        byte[] before = cpu.SaveContext();
        byte[] invalid = (byte[])before.Clone();
        // Format ARM26 v1 : fillNextWord précède fillTag, fillAddress,
        // les trois flags, InstructionAddress et les deux compteurs.
        BinaryPrimitives.WriteInt32LittleEndian(invalid.AsSpan(invalid.Length - 35), 4);
        int reads = bus.Accesses.Count;
        Assert.False(cpu.CanLoadContext(invalid));
        Assert.Throws<ArgumentException>(() => cpu.LoadContext(invalid));
        Assert.Equal(before, cpu.SaveContext());
        Assert.Equal(reads, bus.Accesses.Count);
    }

    private static uint[] DataReads(ArmBus bus) => bus.Accesses
        .Where(access => !access.Instruction && access.Address >= 256 && access.Address < 272)
        .Select(access => access.Address).ToArray();

    [Theory]
    [InlineData("AbortedFill")]
    [InlineData("UnalignedFillAddress")]
    [InlineData("WrongFillTag")]
    [InlineData("ValidPendingLine")]
    [InlineData("UnalignedValidTag")]
    [InlineData("DuplicateValidTags")]
    public void ContextRejectsInconsistentCacheLinesWithoutSideEffects(string mutation)
    {
        var (cpu, bus) = CachedLoad(0);
        using var lifetime = cpu;
        cpu.Step();
        byte[] before = cpu.SaveContext(), invalid = (byte[])before.Clone();
        const int tagsOffset = 82 + 1024 * sizeof(uint);
        const int validOffset = tagsOffset + 256 * sizeof(uint);
        switch (mutation)
        {
            case "AbortedFill": invalid[^21] = 1; break;
            case "UnalignedFillAddress": invalid[^27] |= 1; break;
            case "WrongFillTag": invalid[^31] ^= 16; break;
            case "ValidPendingLine":
                int line = BinaryPrimitives.ReadInt32LittleEndian(invalid.AsSpan(invalid.Length - 39));
                invalid[validOffset + line] = 1;
                break;
            case "UnalignedValidTag":
                invalid[validOffset] = 1;
                BinaryPrimitives.WriteUInt32LittleEndian(invalid.AsSpan(tagsOffset), 1);
                break;
            case "DuplicateValidTags":
                invalid[validOffset] = invalid[validOffset + 1] = 1;
                BinaryPrimitives.WriteUInt32LittleEndian(invalid.AsSpan(tagsOffset), 0);
                BinaryPrimitives.WriteUInt32LittleEndian(invalid.AsSpan(tagsOffset + sizeof(uint)), 0);
                break;
        }
        int reads = bus.Accesses.Count;
        Assert.False(cpu.CanLoadContext(invalid));
        Assert.Throws<ArgumentException>(() => cpu.LoadContext(invalid));
        Assert.Equal(before, cpu.SaveContext());
        Assert.Equal(reads, bus.Accesses.Count);
    }

    private static (CpuArm26 Cpu, ArmBus Bus) CachedLoad(uint offset, params uint[] following)
    {
        var instructions = new uint[] { 0xe3a01001, 0xee031f10, 0xe3a01003,
            0xee021f10, 0xe3a02c01, 0xe5923000u | offset }
            .Concat(following).Concat(Enumerable.Repeat(0xe1a00000u, 8)).ToArray();
        var (cpu, bus) = Machine(Arm26Model.Arm3, instructions);
        for (var word = 0; word < 4; word++) bus.Words[256u + (uint)word * 4] = (uint)word + 1;
        Run(cpu, 5);
        bus.Accesses.Clear();
        return (cpu, bus);
    }
}
