using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH4;

public sealed class Sh4FloatingConversionTests
{
    [Theory]
    [InlineData(-12, 0xC1400000u, 0xC1400000u)]
    [InlineData(0, 0u, 0u)]
    [InlineData(1, 0x3F800000u, 0x3F800000u)]
    [InlineData(3, 0x40400000u, 0x40400000u)]
    [InlineData(0x7FFFFF, 0x4AFFFFFEu, 0x4AFFFFFEu)]
    [InlineData(0x800000, 0x4B000000u, 0x4B000000u)]
    [InlineData(0x1000001, 0x4B800000u, 0x4B800000u)]
    [InlineData(0x1000003, 0x4B800002u, 0x4B800001u)]
    [InlineData(-0x1000003, 0xCB800002u, 0xCB800001u)]
    [InlineData(int.MaxValue, 0x4F000000u, 0x4EFFFFFFu)]
    [InlineData(int.MinValue, 0xCF000000u, 0xCF000000u)]
    public void FloatAtSliceEnd(int input, uint nearest, uint towardZero)
    {
        foreach (bool native in new[] { false, true })
        {
            Run(input, native, 0, nearest);
            Run(input, native, 1, towardZero);
        }
    }

    [Theory]
    [InlineData(false, 0xFBFD)]
    [InlineData(true, 0xFBFD)]
    [InlineData(false, 0x416A)]
    [InlineData(true, 0x416A)]
    public void FpscrControlPreservesCausesAndSwapsBanks(bool native, ushort opcode)
    {
        Run(0, native, 0x00041005, 0, opcode);
    }

    [Theory]
    [InlineData(false, 0u, 0x3F800001u)]
    [InlineData(true, 0u, 0x3F800001u)]
    [InlineData(false, 1u, 0x3F800000u)]
    [InlineData(true, 1u, 0x3F800000u)]
    public void TransformUsesGuestRoundingAtStartup(bool native, uint rounding, uint expected)
    {
        Run(0, native, rounding, expected, 0xF5FD);
    }

    [Theory]
    [InlineData(false, 0u, 0x3F800000u)]
    [InlineData(true, 0u, 0x3F800000u)]
    [InlineData(false, 1u, 0x3F800001u)]
    [InlineData(true, 1u, 0x3F800001u)]
    public void TransformUsesRoundingWrittenByLds(bool native, uint initial, uint expected)
    {
        Run(0, native, initial, expected, 0xF5FD, changeMode: true);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static uint RoundOnHost(double value) => BitConverter.SingleToUInt32Bits((float)value);

    private static unsafe void Run(int input, bool native, uint rounding, uint expected,
        ushort opcode = 0xF42D, bool changeMode = false)
    {
        const uint address = 0x8C000000;
        const int page = 4096;
        var machine = new Sh4Machine();
        machine.SetCpuCycleRatio(1);
        machine.SetDynarecEnabled(native);
        var code = (ushort*)NativeMemory.AlignedAlloc(page, page);
        if (code == null) throw new OutOfMemoryException();
        try
        {
            new Span<ushort>(code, page / sizeof(ushort)).Fill(0x0009);
            int position = 0;
            if (changeMode) code[position++] = 0x416A; // LDS R1,FPSCR
            code[position++] = opcode;
            code[position] = 0xE001; // MOV #1,R0 must wait until after the event.
            machine.AllocateNativeControlBlock();
            machine.BindNativeContext();
            machine.MapMemoryBlock((nuint)code, address >> 24, address >> 24, page - 1);
            machine.SetMemoryHandlers();
            var engine = native ? machine.CreateRecompiler() : machine.CreateInterpreter();
            try
            {
                engine.Initialize();
                var cpu = machine.Runtime.Context;
                cpu.ProgramCounter = address;
                cpu.Fpul = unchecked((uint)input);
                cpu.Fpscr.Full = rounding;
                cpu.OldFpscr = cpu.Fpscr;
                cpu.Registers[1] = changeMode ? rounding ^ 1u : 0xFFE41005;
                cpu.FloatingBits(4) = 0x41200000;
                cpu.ExtendedFloatingRegisters[4] = -1;
                if (opcode == 0xF5FD)
                {
                    // The first row sums to 1 + 3/4 ULP.
                    cpu.FloatingRegisters.Clear();
                    cpu.ExtendedFloatingRegisters.Clear();
                    cpu.FloatingRegisters[4] = cpu.FloatingRegisters[5] = 1;
                    cpu.ExtendedFloatingRegisters[0] = 1;
                    cpu.ExtendedFloatingRegisters[4] = 3f / 33554432f;
                    Sh4Machine.EnterHostFloatingPointMode();
                }
                cpu.CycleCounter = position;
                int id = cpu.Scheduler.Register(0, (_, _, _, _) => { engine.Stop(); return 0; });
                cpu.Scheduler.Request(id, 1);
                engine.Start();
                engine.Run();
                Assert.Equal(address + (uint)position * sizeof(ushort), cpu.ProgramCounter);
                Assert.Equal(0u, cpu.Registers[0]);
                if (opcode == 0xF5FD)
                {
                    Assert.Equal(expected, cpu.FloatingBits(4));
                    Assert.Equal(0x3F800001u, RoundOnHost(1d + 3d / 33554432d));
                    return;
                }
                if (opcode != 0xF42D)
                {
                    Assert.Equal(0x00241005u, cpu.Fpscr.Full);
                    Assert.Equal(0xBF800000u, cpu.FloatingBits(4));
                    Assert.Equal(10f, cpu.ExtendedFloatingRegisters[4]);
                    return;
                }
                Assert.Equal(expected, cpu.FloatingBits(4));
                bool exact = (double)BitConverter.UInt32BitsToSingle(expected) == input;
                Assert.Equal(exact ? 0u : 0x1004u, cpu.Fpscr.Full & 0x1004u);
            }
            finally { engine.Terminate(); }
        }
        finally
        {
            Sh4Machine.EnterHostFloatingPointMode();
            machine.ClearMemoryMappings();
            machine.UnbindNativeContext();
            NativeMemory.AlignedFree((void*)machine.NativeControlBlock);
            NativeMemory.AlignedFree(code);
        }
    }
}
