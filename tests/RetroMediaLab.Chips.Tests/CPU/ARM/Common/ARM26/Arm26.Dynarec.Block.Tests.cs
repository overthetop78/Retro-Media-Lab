using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

namespace RetroMediaLab.Chips.Tests.CPU.ARM.Common.ARM26;

public sealed partial class Arm26Tests
{
    private static bool CanCompileBlocks =>
        RuntimeFeature.IsDynamicCodeSupported && RuntimeFeature.IsDynamicCodeCompiled &&
        (OperatingSystem.IsWindows() || OperatingSystem.IsLinux()) &&
        RuntimeInformation.ProcessArchitecture is Architecture.X86 or Architecture.X64 or Architecture.Arm64;

    [Theory]
    [InlineData(Arm26Model.Arm2)]
    [InlineData(Arm26Model.Arm3)]
    [InlineData(Arm26Model.Arm250)]
    public void CompiledBlocksPreserveAluFlagsShiftsMemoryAndBranchBoundaries(Arm26Model model)
    {
        if (!CanCompileBlocks) return;
        // Test every ALU operation, both S variants and immediate/register operands,
        // with memory, an unaligned fetch and conditional arithmetic in a real loop.
        foreach (var operation in Enumerable.Range(0, 16))
        foreach (var flags in new[] { false, true })
        foreach (var immediate in new[] { false, true })
        {
            uint opcode = 0xe0004000u | ((uint)operation << 21) |
                (flags ? 0x00100000u : 0u) | (immediate ? 0x02000481u : 0x00000271u);
            uint[] program =
            [
                0xe3a00c01u, // MOV r0,#256
                0xe3a01037u, // MOV r1,#55
                0xe3a02021u, // MOV r2,#33
                0xe3500000u, // CMP r0,#0
                opcode,
                0x02844001u, // ADDEQ r4,r4,#1
                0xe5804000u, // STR r4,[r0]
                0xe5905001u, // LDR r5,[r0,#1]
                0xe8800030u, // STMIA r0,{r4,r5}
                0xe89000c0u, // LDMIA r0,{r6,r7}
                0xeafffff4u  // B 0
            ];
            var (reference, busI) = Machine(model, program);
            var (compiled, busC) = Machine(model, program);
            using var referenceLifetime = reference;
            using var compiledLifetime = compiled;
            compiled.UseDynarec = true;
            foreach (var target in new long[] { 117, 223, 409 })
            {
                while (reference.Instructions < target) reference.Step();
                compiled.RunWhile(() => compiled.Instructions < target);
                Assert.Equal(reference.SaveContext(), compiled.SaveContext());
                Assert.Equal(target, compiled.Instructions);
            }
            Assert.True(compiled.CompiledInstructions > 0);
            Assert.True(compiled.NativeInstructions > 0);
            Assert.Equal(busI.Accesses, busC.Accesses);
            Assert.Equal(busI.Writes, busC.Writes);
            Assert.Equal(busI.SequentialAccesses, busC.SequentialAccesses);
            Assert.Equal(busI.MergedCycles, busC.MergedCycles);
            Assert.Equal(busI.InternalCycles, busC.InternalCycles);
            Assert.Equal(busI.Words.OrderBy(pair => pair.Key), busC.Words.OrderBy(pair => pair.Key));
        }
    }

    [Theory]
    [InlineData(Arm26Model.Arm2)]
    [InlineData(Arm26Model.Arm3)]
    [InlineData(Arm26Model.Arm250)]
    public void CompiledBlocksRevalidateEveryFetchedOpcodeAfterCodeModification(Arm26Model model)
    {
        if (!CanCompileBlocks) return;
        var (reference, busI) = Machine(model, 0xe2800001u, 0xe2811001u, 0xeafffffcu);
        var (compiled, busC) = Machine(model, 0xe2800001u, 0xe2811001u, 0xeafffffcu);
        using var referenceLifetime = reference;
        using var compiledLifetime = compiled;
        compiled.UseDynarec = true;
        Run(reference, 150);
        compiled.RunWhile(() => compiled.Instructions < 150);
        Assert.True(compiled.CompiledInstructions > 0);
        // The modified word may still exist in the architectural pipeline.
        // Match the interpreter, not a reread from host memory.
        busI.Words[4] = busC.Words[4] = 0xe2811007u;
        Run(reference, 120);
        compiled.RunWhile(() => compiled.Instructions < 270);
        Assert.Equal(reference.SaveContext(), compiled.SaveContext());
        Assert.Equal(busI.Accesses, busC.Accesses);
        Assert.Equal(busI.SequentialAccesses, busC.SequentialAccesses);
    }

    [Fact]
    public void CompiledBlocksRespectActiveArm3CacheAndStateRestore()
    {
        if (!CanCompileBlocks) return;
        var (reference, busI) = CachedLoad(0, 0xe2800001u, 0xeafffffdu);
        var (compiled, busC) = CachedLoad(0, 0xe2800001u, 0xeafffffdu);
        using var referenceLifetime = reference;
        using var compiledLifetime = compiled;
        compiled.UseDynarec = true;
        var target = reference.Instructions + 140;
        while (reference.Instructions < target) reference.Step();
        compiled.RunWhile(() => compiled.Instructions < target);
        Assert.True(compiled.CompiledInstructions > 0);
        Assert.Equal(reference.SaveContext(), compiled.SaveContext());
        var state = reference.SaveContext();
        Run(reference, 10);
        reference.LoadContext(state);
        compiled.LoadContext(state);
        busI.Accesses.Clear();
        busC.Accesses.Clear();
        Run(reference, 60);
        compiled.RunWhile(() => compiled.Instructions < target + 60);
        Assert.Equal(reference.SaveContext(), compiled.SaveContext());
        Assert.Equal(busI.Accesses, busC.Accesses);
    }

    [Theory]
    [InlineData(Arm26Model.Arm2)]
    [InlineData(Arm26Model.Arm3)]
    [InlineData(Arm26Model.Arm250)]
    public void CompiledBlocksExitAtTheSameInterruptAbortAndCycleBoundaries(Arm26Model model)
    {
        if (!CanCompileBlocks) return;
        var (reference, busI) = Machine(model, 0xe33ff003u, 0xe2800001u, 0xeafffffdu);
        var (compiled, busC) = Machine(model, 0xe33ff003u, 0xe2800001u, 0xeafffffdu);
        using var referenceLifetime = reference;
        using var compiledLifetime = compiled;
        busI.Words[12] = busC.Words[12] = 0xeafffffcu;
        busI.Words[24] = busC.Words[24] = 0xeafffff9u;
        busI.Words[28] = busC.Words[28] = 0xeafffff8u;
        compiled.UseDynarec = true;
        Run(reference, 120);
        compiled.RunWhile(() => compiled.Instructions < 120);
        Assert.True(compiled.CompiledInstructions > 0);
        foreach (var phase in Enumerable.Range(0, 4))
        {
            busI.Irq = busC.Irq = phase == 0;
            busI.Fiq = busC.Fiq = phase == 1;
            busI.AbortRead = busC.AbortRead = phase == 2 ? 8u : null;
            var target = reference.Cycles + 31;
            while (reference.Cycles < target) reference.Step();
            compiled.RunWhile(() => compiled.Cycles < target);
            Assert.Equal(reference.SaveContext(), compiled.SaveContext());
            Assert.Equal(reference.Cycles, compiled.Cycles);
        }
        Assert.Equal(busI.Accesses, busC.Accesses);
        Assert.Equal(busI.SequentialAccesses, busC.SequentialAccesses);
    }
}
