using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Register;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH4;

public sealed class Sh4ResumeRegistersTests
{
    [Theory]
    [InlineData("store")]
    [InlineData("load")]
    [InlineData("prefetch")]
    [InlineData("status")]
    [InlineData("fpscr")]
    public void ResumeCanReadTheAddressLoadedBeforeAMemoryAccess(string access)
    {
        var block = new Sh4RuntimeBlockInfo { VirtualAddress = 0x8C000000 };
        const uint address = 0x8C001000;
        block.Opcodes.Add(new() { Operation = shop_mov32, Destination = reg_r1, Source1 = new(address) });
        block.Opcodes.Add(access switch
        {
            "store" => new() { Operation = shop_writem, Size = 4, Source1 = reg_r3, Source2 = reg_r2, GuestOffset = 2 },
            "load" => new() { Operation = shop_readm, Size = 4, Source1 = reg_r3, Destination = reg_r2, GuestOffset = 2 },
            "prefetch" => new() { Operation = shop_pref, Source1 = reg_r3, GuestOffset = 2 },
            "status" => new() { Operation = shop_sync_sr, GuestOffset = 2 },
            "fpscr" => new() { Operation = shop_sync_fpscr, GuestOffset = 2 },
            _ => throw new ArgumentOutOfRangeException(nameof(access))
        });
        block.Opcodes.Add(access == "store"
            ? new() { Operation = shop_writem, Size = 4, Source1 = reg_r1, Source2 = reg_r10, GuestOffset = 4 }
            : new() { Operation = shop_mov32, Destination = reg_r4, Source1 = reg_r1, GuestOffset = 4 });
        block.Opcodes.Add(new() { Operation = shop_mov32, Destination = reg_r1,
            Source1 = new(7u), GuestOffset = 6 });
        Optimize(block);
        var definition = Assert.Single(block.Opcodes, op => op.GuestOffset == 0);
        Assert.Equal(reg_r1, definition.Destination.Register);
        Assert.Equal(address, definition.Source1.Immediate);
    }

    [Fact]
    public void DeadMoveWithoutAnInterveningExitIsStillRemoved()
    {
        var block = new Sh4RuntimeBlockInfo();
        block.Opcodes.Add(new() { Operation = shop_mov32, Destination = reg_r1, Source1 = new(1u) });
        block.Opcodes.Add(new() { Operation = shop_mov32, Destination = reg_r1,
            Source1 = new(2u), GuestOffset = 2 });
        Optimize(block);
        Assert.Equal(2u, Assert.Single(block.Opcodes).Source1.Immediate);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public unsafe void ControlExitResumesBeforeFoldedOperand(bool native, bool changeMode)
    {
        const uint address = 0x8C000000;
        const uint port = 0x10000000;
        const int page = 4096;
        var machine = new Sh4Machine();
        machine.SetCpuCycleRatio(1);
        machine.SetDynarecEnabled(native);
        var code = (ushort*)NativeMemory.AlignedAlloc(page, page);
        if (code == null) throw new OutOfMemoryException();
        try
        {
            new Span<ushort>(code, page / sizeof(ushort)).Fill(0x0009);
            code[0] = 0x20A2; // MOV.L R10,@R0
            code[1] = 0xE103; // MOV #3,R1
            code[2] = 0x0217; // MUL.L R1,R2
            code[3] = 0xE107; // MOV #7,R1
            code[4] = 0x041A; // STS MACL,R4
            machine.AllocateNativeControlBlock();
            machine.BindNativeContext();
            machine.MapMemoryBlock((nuint)code, address >> 24, address >> 24, page - 1);
            int writes = 0;
            int handler = machine.RegisterMemoryHandler(null, null, null, null, null, (_, _) =>
            {
                writes++;
                if (changeMode) machine.Runtime.Context.StatusRegister.MD = true;
            });
            machine.MapMemoryHandler(handler, port >> 24, port >> 24);
            machine.SetMemoryHandlers();
            var engine = native ? machine.CreateRecompiler() : machine.CreateInterpreter();
            try
            {
                engine.Initialize();
                var cpu = machine.Runtime.Context;
                cpu.ProgramCounter = address;
                cpu.Registers[0] = port;
                cpu.Registers[1] = 11;
                cpu.Registers[2] = 6;
                cpu.CycleCounter = 32;
                int id = cpu.Scheduler.Register(0, (_, _, _, _) => { engine.Stop(); return 0; });
                cpu.Scheduler.Request(id, 1);
                engine.Start();
                engine.Run();
                Assert.Equal(1, writes);
                Assert.Equal(changeMode, cpu.StatusRegister.MD);
                Assert.Equal(7u, cpu.Registers[1]);
                Assert.Equal(18u, cpu.Registers[4]);
            }
            finally { engine.Terminate(); }
        }
        finally
        {
            machine.ClearMemoryMappings();
            machine.UnbindNativeContext();
            NativeMemory.AlignedFree((void*)machine.NativeControlBlock);
            NativeMemory.AlignedFree(code);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public unsafe void ChainedTransferSizeChangeKeepsFoldedFloatingAssignment(bool native)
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
            var memory = new Span<ushort>(code, page / sizeof(ushort));
            memory.Fill(0x0009);
            // Change the transfer size on every lap. A cached branch must publish it before FLDI1.
            memory[0] = 0xF3FD; // FSCHG
            memory[1] = 0xA001; // BRA to word 4, NOP in the delay slot
            memory[4] = 0xF49D; // FLDI1 FR4
            memory[5] = 0xE301; // MOV #1,R3
            memory[6] = 0xF44D; // FNEG FR4
            memory[7] = 0xF41D; // FLDS FR4,FPUL
            memory[8] = 0x025A; // STS FPUL,R2
            memory[9] = 0x3420; // CMP/EQ R2,R4
            memory[10] = 0x8900; // BT to word 12
            memory[11] = 0x7101; // Count incorrect results
            memory[12] = 0x7501; // Count completed laps
            memory[13] = 0xAFF1; // BRA to word 0, NOP in the delay slot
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
                cpu.Fpscr.Full = 0x00040001;
                cpu.UpdateFpscr();
                cpu.Registers[1] = 0;
                cpu.Registers[4] = 0xBF800000;
                cpu.Registers[5] = 0;
                cpu.CycleCounter = Sh4Scheduler.TimeSlice;
                int id = cpu.Scheduler.Register(0, (_, _, _, _) => { engine.Stop(); return 0; });
                cpu.Scheduler.Request(id, 8 * Sh4Scheduler.TimeSlice);
                engine.Start();
                engine.Run();
                Assert.True(cpu.Registers[5] > 4);
                Assert.Equal(0u, cpu.Registers[1]);
            }
            finally { engine.Terminate(); }
        }
        finally
        {
            machine.ClearMemoryMappings();
            machine.UnbindNativeContext();
            NativeMemory.AlignedFree((void*)machine.NativeControlBlock);
            NativeMemory.AlignedFree(code);
        }
    }

    private static void Optimize(Sh4RuntimeBlockInfo block)
    {
        var machine = new Sh4Machine();
        var engine = machine.CreateRecompiler();
        try
        {
            var driver = Assert.IsType<Sh4RecompilerDriver>(engine.Executor);
            new Sh4SsaOptimizer(block, driver).Optimize();
        }
        finally
        {
            engine.Terminate();
        }
    }
}
