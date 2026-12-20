using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using System.Reflection;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;
using SegaFirmware = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants.FirmwareConstants;
using SegaMachine = RetroMediaLab.Emulation.Sega.Common.Services.Machine;
using ReadbackStatus = RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrFrameReadbackStatus;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu;

public sealed partial class DreamcastBootTests
{
    private static void RunRunnerQueueActionOnForeignThread(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception caught) { error = caught; }
        });
        bool started = false;
        try
        {
            thread.Start();
            started = true;
            Assert.True(thread.Join(TimeSpan.FromSeconds(5)));
        }
        finally
        {
            if (started && thread.IsAlive) thread.Join();
        }
        if (error is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
    }

    [Fact]
    public void DreamcastThreadRunnerAllowsReentrantEnqueueOutsideItsGate()
    {
        var runner = new DreamcastThreadRunner();
        var calls = new List<int>();
        runner.Init();
        try
        {
            RunRunnerQueueActionOnForeignThread(() => runner.RunOnThread(() =>
            {
                calls.Add(1);
                RunRunnerQueueActionOnForeignThread(() => runner.RunOnThread(() => calls.Add(2)));
            }));
            runner.ExecuteTasks();
            Assert.Equal(new[] { 1 }, calls);
            runner.ExecuteTasks();
            Assert.Equal(new[] { 1, 2 }, calls);
        }
        finally { runner.Term(); }
    }

    [Fact]
    public void DreamcastThreadRunnerCancelsQueuedWorkBeforeReinitialization()
    {
        var runner = new DreamcastThreadRunner();
        int calls = 0;
        runner.Init();
        try
        {
            RunRunnerQueueActionOnForeignThread(() => runner.RunOnThread(() => calls++));
            runner.Term();
            runner.Init();
            runner.ExecuteTasks();
            Assert.Equal(0, calls);
            runner.RunOnThread(() => calls++);
            Assert.Equal(1, calls);
        }
        finally { runner.Term(); }
    }

    [Fact]
    public void DreamcastThreadRunnerCancelsRemainingExtractedActions()
    {
        var runner = new DreamcastThreadRunner();
        var calls = new List<int>();
        runner.Init();
        try
        {
            RunRunnerQueueActionOnForeignThread(() =>
            {
                runner.RunOnThread(() => { calls.Add(1); runner.Term(); });
                runner.RunOnThread(() => calls.Add(2));
            });
            runner.ExecuteTasks();
            Assert.Equal(new[] { 1 }, calls);
            runner.Init();
            runner.ExecuteTasks();
            Assert.Equal(new[] { 1 }, calls);
        }
        finally { runner.Term(); }
    }

    [Fact]
    public void DreamcastThreadRunnerDoesNotAllocateForAnEmptyQueue()
    {
        var runner = new DreamcastThreadRunner();
        runner.Init();
        try
        {
            runner.ExecuteTasks();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1024; i++) runner.ExecuteTasks();
            Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
        }
        finally { runner.Term(); }
    }

    [Theory]
    [InlineData(0u, 0xA4000000u, true)]
    [InlineData(1u, 0xA5000000u, true)]
    [InlineData(0u, 0xA4000000u, false)]
    [InlineData(1u, 0xA5000000u, false)]
    [InlineData(0u, 0u, true)]
    [InlineData(0u, 0u, false)]
    public void Channel2DmaStopsAtTheEndOfThePhysicalRamWindow(uint mode, uint vram, bool physicalEnd)
    {
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            uint source = physicalEnd ? 0x0FFFFFE0u : 0x0CFFFFE0u;
            for (uint offset = 0; offset < (physicalEnd ? 32u : 64u); offset += 4)
                bus.WriteMemory32(source + offset, vram == 0 && offset % 32 == 0 ? 0x80000000u : 0x12340000 + offset);
            if (vram == 0)
                bus.WriteMemory32(0xA05F8144, 0x80000000);
            bus.WriteMemory32(0xA05F6888, mode);
            bus.WriteMemory32(0xFFA00020, source);
            bus.WriteMemory32(0xFFA00028, 2);
            bus.WriteMemory32(0xFFA0002C, 0x12C1);
            bus.WriteMemory32(0xFFA00040, 0x8201);
            bus.WriteMemory32(0xA05F6800, vram == 0 ? 0x10000000u : 0x13000000u);
            bus.WriteMemory32(0xA05F6804, 64);
            bus.WriteMemory32(0xA05F6808, 1);
            core.RunFrame();
            Assert.Equal(source + (physicalEnd ? 32u : 64u), bus.ReadMemory32(0xFFA00020));
            Assert.Equal(physicalEnd ? 1u : 0u, bus.ReadMemory32(0xFFA00028));
            Assert.Equal(physicalEnd ? 32u : 0u, bus.ReadMemory32(0xA05F6804));
            Assert.Equal(0u, bus.ReadMemory32(0xA05F6808));
            Assert.Equal(physicalEnd ? 4u : 0u, bus.ReadMemory32(0xFFA00040) & 4u);
            Assert.Equal(physicalEnd ? 0u : 2u, bus.ReadMemory32(0xFFA0002C) & 2u);
            Assert.NotEqual(0u, bus.ReadMemory32(0xA05F6900) & (1u << 19));
            if (vram == 0)
            {
                byte[] parameters = ReadTileParameters();
                Assert.Equal(physicalEnd ? 32 : 64, parameters.Length);
                for (int offset = 0; offset < parameters.Length; offset += 4)
                    Assert.Equal(offset % 32 == 0 ? 0x80000000u : 0x12340000u + (uint)offset,
                        BinaryPrimitives.ReadUInt32LittleEndian(parameters.AsSpan(offset)));
            }
            else
            {
                for (uint offset = 0; offset < (physicalEnd ? 32u : 64u); offset += 4)
                    Assert.Equal(0x12340000 + offset, bus.ReadMemory32(vram + offset));
                Assert.Equal(0u, bus.ReadMemory32(vram + (physicalEnd ? 32u : 64u)));
            }
        });
    }

    [Theory]
    [InlineData(5u, 1u, 1u)]
    [InlineData(6u, 1u, 1u)]
    [InlineData(7u, 1u, 1u)]
    [InlineData(3u, 3u, 1u)]
    [InlineData(3u, 1u, 3u)]
    public void ReservedManualDmaEncodingsDoNotTransfer(uint size, uint sourceMode, uint destinationMode)
    {
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(0x0C002000, 0x11223344);
            bus.WriteMemory32(0x0C003000, 0xAABBCCDD);
            bus.WriteMemory32(0xFFA00000, 0x0C002000);
            bus.WriteMemory32(0xFFA00004, 0x0C003000);
            bus.WriteMemory32(0xFFA00008, 1);
            bus.WriteMemory32(0xFFA00040, 1);
            bus.WriteMemory32(0xFFA0000C, 0x401 | (size << 4) | (sourceMode << 12) | (destinationMode << 14));
            Assert.Equal(0xAABBCCDDu, bus.ReadMemory32(0x0C003000));
            Assert.Equal(0x0C002000u, bus.ReadMemory32(0xFFA00000));
            Assert.Equal(0x0C003000u, bus.ReadMemory32(0xFFA00004));
            Assert.Equal(1u, bus.ReadMemory32(0xFFA00008));
            Assert.Equal(0u, bus.ReadMemory32(0xFFA0000C) & 2u);
        });
    }

    [Fact]
    public void Arm7CompilationFailureReturnsToManagedCodeAndCanRetry()
    {
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
            Type arm = typeof(Sh4Machine).Assembly.GetType("RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Di", throwOnError: true)!;
            var run = arm.GetMethod("RunDynarec", flags)!.CreateDelegate<Action<uint>>();
            var storage = (ulong[])arm.GetField("RegisterStorage", flags)!.GetValue(null)!;
            var registers = System.Runtime.InteropServices.MemoryMarshal.Cast<ulong, uint>(storage.AsSpan());
            int cycles = Convert.ToInt32(Enum.Parse(typeof(Sh4Machine).Assembly.GetType(
                "RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register", throwOnError: true)!, "CYCL_CNT"));
            uint budget = (uint)arm.GetProperty("ArmCyclesPerSample", flags)!.GetValue(null)!;
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory8(0xA0702C00, 1);
            bus.WriteMemory32(0xA0800000, 0xE10FF000); // MRS r15,CPSR: rejected by the existing compiler.
            bus.WriteMemory8(0xA0702C00, 0);
            registers[cycles] = 0;
            var display = typeof(Sh4HostNotifications).GetProperty("Display", flags)!;
            object? previousDisplay = display.GetValue(null);
            var injectedFailure = new InvalidOperationException("ARM7 callback failure injection");
            Type compiler = typeof(Sh4Machine).Assembly.GetType("RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7DiRecompiler", true)!;
            var spaceLeft = compiler.GetMethod("SpaceLeft", flags)!.CreateDelegate<Func<uint>>();
            var entries = (nuint[])compiler.GetField("EntryPoints", flags)!.GetValue(null)!;
            nuint compileEntry = (nuint)compiler.GetField("ArmCompileCode", flags)!.GetValue(null)!;
            uint remainingBeforeFailure = spaceLeft();
            try
            {
                display.SetValue(null, (Action<string, int, string?>)((_, _, _) => throw injectedFailure));
                Assert.Same(injectedFailure, Assert.Throws<InvalidOperationException>(() => run(1)));
            }
            finally
            {
                display.SetValue(null, previousDisplay);
            }
            Assert.Equal(budget, registers[cycles]);
            Assert.Equal(compileEntry, entries[0]);
            Assert.Equal(remainingBeforeFailure, spaceLeft());
            bus.WriteMemory32(0xA0800000, 0xE3A0002A); // MOV r0,#42
            bus.WriteMemory32(0xA0800004, 0xE5810000); // STR r0,[r1]
            bus.WriteMemory32(0xA0800008, 0xEAFFFFFE); // B .
            registers[1] = 0x100;
            run(1);
            Assert.Equal(42u, bus.ReadMemory32(0xA0800100));
            Assert.NotEqual(compileEntry, entries[0]);
        }, armMode: OptionConstants.Dynarec);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void PrefetchStoreQueueFaultReturnsToGuestWithoutExecutingTheNextInstruction(bool useDynarec, bool delaySlot)
    {
        const uint entry = 0xA0000000;
        const uint address = 0xE0000001;
        ushort[] program = delaySlot
            ? [0xA001, 0x0183, 0x0009, 0xE922, 0xAFFE, 0x0009]
            : [0x0183, 0xE922, 0xAFFE, 0x0009];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0u, cpu.Registers[9]);
            Assert.Equal(address, cpu.ReadMemory32(0xFF00000C));
            Assert.Equal(0xE0u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(entry, cpu.Spc);
            Assert.Equal(entry + 0x100, cpu.ProgramCounter);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x102), 0x0009);
        }, beforeFrame: () =>
        {
            EnableSyntheticMmu();
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.Vbr = entry;
            cpu.Registers[1] = address;
            cpu.Registers[9] = 0;
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void FastMmuWriteFaultPreservesGuestExceptionState(bool useDynarec, bool firstWrite)
    {
        const uint entry = 0xA0000000;
        const uint address = 0x00400004;
        const uint physical = 0x0C002000;
        WithSyntheticBoot([0x2122, 0xE922, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x11223344u, cpu.ReadMemory32(0xAC002004));
            Assert.Equal(0u, cpu.Registers[9]);
            Assert.Equal(address, cpu.ReadMemory32(0xFF00000C));
            Assert.Equal(address & 0xFFFFFC00u, cpu.ReadMemory32(0xFF000000) & 0xFFFFFC00u);
            Assert.Equal(firstWrite ? 0x80u : 0xC0u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(entry, cpu.Spc);
            Assert.Equal(entry + 0x100, cpu.ProgramCounter);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x102), 0x0009);
        }, beforeFrame: () =>
        {
            EnableSyntheticMmu();
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.Vbr = entry;
            cpu.Registers[1] = address;
            cpu.Registers[2] = 0x55667788;
            cpu.Registers[9] = 0;
            cpu.WriteMemory32(0xAC002004, 0x11223344);
            cpu.WriteMemory32(0xF6000000, 0x00400100);
            cpu.WriteMemory32(0xF7000000, physical | (firstWrite ? 0x170u : 0x150u));
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4ExtendSwapAndExtractPreserveByteOrderAndT(bool useDynarec)
    {
        ushort[] program =
        [
            0x0018, 0x608C, 0x618D, 0x628E, 0x638F, 0x6488, 0x6589,
            0x298D, 0x288D, 0x0629, 0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
            Assert.Equal(new uint[] { 0xCD, 0xABCD, 0xFFFFFFCD, 0xFFFFABCD,
                0x1234CDAB, 0xABCD1234, 1 }, registers[..7].ToArray());
            Assert.Equal(0xABCD1234u, registers[8]);
            Assert.Equal(0xABCD5678u, registers[9]);
        }, beforeFrame: () =>
        {
            Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
            registers[8] = 0x1234ABCD;
            registers[9] = 0x56789ABC;
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FixedLogicalShiftsPreserveT(bool useDynarec)
    {
        const uint source = 0x81234567u;
        foreach (bool initialT in new[] { false, true })
        {
            ushort setT = initialT ? (ushort)0x0018 : (ushort)0x0008;
            WithSyntheticBoot([setT, 0x4808, 0x0029, 0x4918, 0x0129, 0x4A28, 0x0229,
                0x4B09, 0x0329, 0x4C19, 0x0429, 0x4D29, 0x0529, 0xAFFE, 0x0009], useDynarec, _ =>
            {
                Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
                Assert.Equal(new uint[] { 0x048D159C, 0x23456700, 0x45670000,
                    0x2048D159, 0x00812345, 0x00008123 }, registers[8..14].ToArray());
                foreach (uint observedT in registers[..6])
                    Assert.Equal(initialT ? 1u : 0u, observedT);
            }, beforeFrame: () => DreamcastBoard.Instance.Sh4.FirmwareContext.Registers[8..14].Fill(source));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SingleBitShiftsAndCarryRotatesPublishOutgoingBits(bool useDynarec)
    {
        foreach (bool carry in new[] { false, true })
        {
            ushort setT = carry ? (ushort)0x0018 : (ushort)0x0008;
            WithSyntheticBoot([setT, 0x4824, 0x0029, setT, 0x4925, 0x0129,
                0x4A00, 0x0229, 0x4B01, 0x0329, 0x4C21, 0x0429, 0xAFFE, 0x0009], useDynarec, _ =>
            {
                Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
                Assert.Equal(new uint[] { 1, 0, 0, 1, 0 }, registers[..5].ToArray());
                Assert.Equal(carry ? 5u : 4u, registers[8]);
                Assert.Equal(carry ? 0xC0000001u : 0x40000001u, registers[9]);
                Assert.Equal(0xFFFFFFFEu, registers[10]);
                Assert.Equal(0x40000000u, registers[11]);
                Assert.Equal(0xC0000001u, registers[12]);
            }, beforeFrame: () =>
            {
                Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
                registers[8] = registers[9] = registers[12] = 0x80000002;
                registers[10] = 0x7FFFFFFF;
                registers[11] = 0x80000001;
            });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4RotateInstructionsWrapTheOutgoingBitAndReportItInT(bool useDynarec)
    {
        ushort[] program =
        [
            0xE001, 0x4005, 0x6103, 0x0229,
            0x4004, 0x6303, 0x0429,
            0x4004, 0x4005, 0x0529,
            0xAFFE, 0x0009
        ];

        WithSyntheticBoot(program, useDynarec, _ =>
        {
            Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
            Assert.Equal(0x80000000u, registers[1]);
            Assert.Equal(1u, registers[2]);
            Assert.Equal(1u, registers[3]);
            Assert.Equal(1u, registers[4]);
            Assert.Equal(1u, registers[0]);
            Assert.Equal(0u, registers[5]);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SaveStateRestoresSh4RegistersProgramCounterAndMainRam(bool useDynarec)
    {
        WithSyntheticBoot([0xAFFE, 0x0009], useDynarec, _ =>
        {
            const uint address = 0x8C000100;
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.Registers[0] = 0x12345678;
            cpu.WriteMemory32(address, 0x89ABCDEF);
            uint programCounter = cpu.ProgramCounter;
            byte[] saved = DreamcastStateFiles.Capture();

            cpu.Registers[0] = 0;
            cpu.ProgramCounter += 2;
            cpu.WriteMemory32(address, 0);
            DreamcastStateFiles.Restore(DreamcastEmulator.Instance, saved);

            cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x12345678u, cpu.Registers[0]);
            Assert.Equal(programCounter, cpu.ProgramCounter);
            Assert.Equal(0x89ABCDEFu, cpu.ReadMemory32(address));
        });
    }

    [Fact]
    public void HollyBusControlMasksWritesAndReportsIdleStatus()
    {
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            (uint Address, uint Initial, uint AfterWrite)[] registers =
            [
                (0xA05F6840, 0, 1), (0xA05F6844, 0, 31), (0xA05F6848, 0, 15), (0xA05F684C, 0, 3),
                (0xA05F6880, 8, 8), (0xA05F688C, 0, 0), (0xA05F689C, 0xB, 0xB), (0xA05F68A0, 0, 0x80000000)
            ];
            foreach (var (address, initial, afterWrite) in registers)
            {
                Assert.Equal(initial, bus.ReadMemory32(address));
                bus.WriteMemory32(address, uint.MaxValue);
                Assert.Equal(afterWrite, bus.ReadMemory32(address));
            }
        });
    }

    [Fact]
    public void HollyDirectTextureWindowsSelectTheirVramBankOrderIndependently()
    {
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            const uint lowerMode = 0xA05F6884;
            const uint upperMode = 0xA05F6888;
            const uint lowerWindow = 0x11000000;
            const uint upperWindow = 0x13000000;
            const uint bankedVram = 0xA5000000;
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;

            bus.WriteMemory32(lowerWindow + 4, 0x5555AAAA);
            Assert.Equal(0x5555AAAAu, bus.ReadMemory32(bankedVram + 0x400000));
            bus.WriteMemory32(upperMode, 3);
            Assert.Equal(0u, bus.ReadMemory32(lowerMode));
            Assert.Equal(1u, bus.ReadMemory32(upperMode));

            bus.WriteMemory32(upperWindow + 4, 0x12345678);
            bus.WriteMemory8(upperWindow + 4, 0xFF);
            bus.WriteMemory8(lowerWindow + 4, 0xAB);
            Assert.Equal(0x12345678u, bus.ReadMemory32(bankedVram + 4));
            Assert.Equal(0x5555AAABu, bus.ReadMemory32(upperWindow + 0x400000));
            Assert.Equal(0x5555AAABu, bus.ReadMemory32(lowerWindow + 0x800004));
        });
    }

    [Fact]
    public void PowerVrConfigurationAndFogTableRetainIndependentValues()
    {
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            const uint pvr = 0xA05F8000;
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(7u, bus.ReadMemory32(pvr + 0x80));
            Assert.Equal(0x00090639u, bus.ReadMemory32(pvr + 0x110));

            bus.WriteMemory32(pvr + 0x30, 0x101);
            bus.WriteMemory32(pvr + 0xB8, 0xFF07);
            bus.WriteMemory32(pvr + 0x60, 0x80001237);
            bus.WriteMemory32(pvr + 0x200, 0xFFFE);
            bus.WriteMemory32(pvr + 0x3FC, 0x1234);
            Assert.Equal(0x101u, bus.ReadMemory32(pvr + 0x30));
            Assert.Equal(0xFF07u, bus.ReadMemory32(pvr + 0xB8));
            Assert.Equal(0x1234u, bus.ReadMemory32(pvr + 0x60));
            Assert.Equal(0xFFFEu, bus.ReadMemory32(pvr + 0x200));
            Assert.Equal(0x1234u, bus.ReadMemory32(pvr + 0x3FC));
            bus.WriteMemory32(pvr + 0x400, 0x5678);
            Assert.Equal(0x5678u, bus.ReadMemory32(pvr + 0x400));
            Assert.Equal(0x1234u, bus.ReadMemory32(pvr + 0x3FC));
        });
    }

    [Theory]
    [InlineData(16777219, 0u, 16777220, 0x1004u, 4u)]
    [InlineData(16777219, 1u, 16777218, 0x1005u, 5u)]
    [InlineData(-16777219, 1u, -16777218, 0x1005u, 5u)]
    [InlineData(int.MaxValue, 0u, int.MaxValue, 0x1004u, 0x10044u)]
    [InlineData(int.MaxValue, 0x80000u, int.MaxValue, 0x80000u, 0x80000u)]
    [InlineData(int.MinValue, 0x80000u, int.MinValue, 0x80000u, 0x80000u)]
    public void FloatAndFtrcRespectRoundingAndSignedLimits(
        int value, uint fpscr, int expected, uint afterFloat, uint afterFtrc)
    {
        ushort[] program =
        [
            0xD107, 0xD208, 0x416A, 0x425A, // LDS R1,FPSCR and LDS R2,FPUL
            0xF02D, 0x066A, 0xF03D, 0x075A, 0x086A, 0xAFFE, 0x0009 // FLOAT, FTRC and read flags and result
        ];
        WithSyntheticBoot(program, true, _ =>
        {
            Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
            Assert.Equal((unchecked((uint)expected), afterFloat, afterFtrc),
                (registers[7], registers[6], registers[8]));
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), fpscr);
            BinaryPrimitives.WriteInt32LittleEndian(rom.AsSpan(36), value);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IntegerToFloatPublishesCauseAndPreservesStickyFlags(bool useDynarec)
    {
        foreach (var (value, mode, high, low, cause) in new (int, uint, uint, uint, uint)[]
        {
            (0, 0, 0, 0, 0),
            (int.MinValue, 0, 0xCF000000, 0, 0),
            (int.MaxValue, 0, 0x4F000000, 0, 0x1004),
            (int.MaxValue, 1, 0x4EFFFFFF, 0, 0x1004),
            (16777219, 0, 0x4B800002, 0, 0x1004),
            (-16777219, 1, 0xCB800001, 0, 0x1004),
            (int.MaxValue, 0x80000, 0x41DFFFFF, 0xFFC00000, 0)
        })
        {
            WithSyntheticBoot([0x415A, 0xF10D, 0x405A, 0xF02D, 0xF01D, 0x085A, 0xF11D, 0x095A, 0x0A6A, 0xAFFE, 0x0009],
                useDynarec, _ =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    Assert.Equal(high, cpu.Registers[8]);
                    Assert.Equal(low, cpu.Registers[9]);
                    Assert.Equal(cause | 0x20u, cpu.Registers[10] & 0x3F07Cu);
                }, beforeFrame: () =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    cpu.SetBootStatus(0x600000F0, true, mode | 0x8020);
                    cpu.Registers[0] = unchecked((uint)value);
                    cpu.Registers[1] = 0;
                });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PrecisionConversionPublishesResultAndFlags(bool useDynarec)
    {
        foreach (var (narrow, source, expected, mode, flags) in new (bool, ulong, ulong, uint, uint)[]
        {
            (false, 0x3F800001, 0x3FF0000020000000, 0, 0),
            (false, 0x80000000, 0x8000000000000000, 0, 0),
            (false, 0x80000001, 0x8000000000000000, 0x40000, 0),
            (false, 0x7FBFFFFF, 0x7FF7FFFFFFFFFFFF, 0, 0),
            (false, 0x7FC00001, 0x7FF7FFFFFFFFFFFF, 0, 0x10040),
            (true, 0x3FF0000020000000, 0x3F800001, 0, 0),
            (true, 0x3FF0000030000000, 0x3F800002, 0, 0x1004),
            (true, 0x3FF0000030000000, 0x3F800001, 1, 0x1004),
            (true, 0x36A0000000000000, 1, 0, 0),
            (true, 0x36A0000000000000, 0, 0x40000, 0x300C),
            (true, 0x47F0000000000000, 0x7F800000, 0, 0x5014),
            (true, 0x47F0000000000000, 0x7F7FFFFF, 1, 0x5014),
            (true, 0xFFF8000000000001, 0x7FBFFFFF, 0, 0x10040)
        })
        {
            WithSyntheticBoot([0x405A, 0xF00D, 0x415A, 0xF10D, 0x425A, narrow ? (ushort)0xF0BD : (ushort)0xF0AD,
                0x085A, 0xF01D, 0x095A, 0xF11D, 0x0A5A, 0x0B6A, 0xAFFE, 0x0009], useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                ulong pair = ((ulong)cpu.Registers[9] << 32) | cpu.Registers[10];
                Assert.Equal(narrow ? source : expected, pair);
                Assert.Equal((uint)(narrow ? expected : source), cpu.Registers[8]);
                Assert.Equal(flags | 0x20u, cpu.Registers[11] & 0x3F07Cu);
            }, beforeFrame: () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.SetBootStatus(0x600000F0, true, 0x88020u | mode);
                cpu.Registers[0] = (uint)(source >> 32);
                cpu.Registers[1] = (uint)source;
                cpu.Registers[2] = (uint)source;
            });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FaultingAutoIndexedMovesPreserveRegisters(bool useDynarec)
    {
        const uint entry = 0xA0000000;
        const uint unmapped = 0x00400000;
        foreach (bool store in new[] { false, true })
        {
            uint initialAddress = store ? unmapped + 4 : unmapped;
            ushort opcode = store ? (ushort)0x2896 : (ushort)0x6986;
            WithSyntheticBoot([opcode], useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(store ? 0x60u : 0x40u, cpu.ReadMemory32(0xFF000024));
                Assert.Equal(unmapped, cpu.ReadMemory32(0xFF00000C));
                Assert.Equal(entry, cpu.Spc);
                Assert.Equal(initialAddress, cpu.Registers[8]);
                Assert.Equal(0x88776655u, cpu.Registers[9]);
            }, rom =>
            {
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x400), 0xAFFE);
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x402), 0x0009);
            }, () =>
            {
                EnableSyntheticMmu();
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.Vbr = entry;
                cpu.Registers[8] = initialAddress;
                cpu.Registers[9] = 0x88776655;
            });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PcRelativeMovesUseUnsignedDisplacementAndInstructionAlignment(bool useDynarec)
    {
        WithSyntheticBoot([0x0009, 0xD8FF, 0x0009, 0xC7FF, 0x0009, 0x99FF, 0xAFFE, 0x0009],
            useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(0x87654321u, cpu.Registers[8]);
                Assert.Equal(0xA0000404u, cpu.Registers[0]);
                Assert.Equal(0xFFFF8001u, cpu.Registers[9]);
                Assert.Equal(0x55555555u, cpu.Registers[10]);
            }, initializeRom: rom =>
            {
                BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x400), 0x87654321);
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x20C), 0x8001);
            }, beforeFrame: () => DreamcastBoard.Instance.Sh4.FirmwareContext.Registers[10] = 0x55555555);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PostincrementLoadsRespectWidthAndRegisterAlias(bool useDynarec)
    {
        const uint address = 0xAC001080;
        const uint word = 0xFEDC8182;
        foreach (var (opcode, width, expected) in new (ushort, uint, uint)[]
        {
            (0x6984, 1, 0xFFFFFF82),
            (0x6985, 2, 0xFFFF8182),
            (0x6986, 4, word)
        })
        {
            // First read with separate registers, then read the same address with R10 as both operands.
            ushort aliasedOpcode = (ushort)(0x6AA0 | (opcode & 15));
            WithSyntheticBoot([opcode, aliasedOpcode, 0xAFFE, 0x0009], useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(address + width, cpu.Registers[8]);
                Assert.Equal(expected, cpu.Registers[9]);
                Assert.Equal(expected, cpu.Registers[10]);
                Assert.Equal(0x55AA55AAu, cpu.Registers[11]);
                Assert.Equal(word, cpu.ReadMemory32(address));
            }, beforeFrame: () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.WriteMemory32(address, word);
                cpu.Registers[8] = cpu.Registers[10] = address;
                cpu.Registers[11] = 0x55AA55AAu;
            });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PredecrementByteStoreUsesOriginalAliasedRegister(bool useDynarec)
    {
        const uint address = 0xAC001082;
        WithSyntheticBoot([0x2884, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(address - 1, cpu.Registers[8]);
            Assert.Equal(0x5A5A5A5Au, cpu.Registers[9]);
            Assert.Equal(0x44338211u, cpu.ReadMemory32(address - 2));
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(address - 2, 0x44332211u);
            cpu.Registers[8] = address;
            cpu.Registers[9] = 0x5A5A5A5Au;
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OverwrittenConstantFpuResultStillPublishesInvalid(bool useDynarec)
    {
        WithSyntheticBoot([0xF08D, 0xF18D, 0xF013, 0xF09D, 0x096A, 0xF01D, 0x085A, 0xAFFE, 0x0009],
            useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(0x3F800000u, cpu.Registers[8]);
                Assert.Equal(0x10060u, cpu.Registers[9] & 0x3F07Cu);
            }, beforeFrame: () => DreamcastBoard.Instance.Sh4.FirmwareContext.SetBootStatus(0x600000F0, true, 0x8020u));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PrecisionConversionTrapsBeforeDestination(bool useDynarec)
    {
        const uint entry = 0xA0000000;
        foreach (var (opcode, fpscr, exception, cause) in new (ushort, uint, uint, uint)[]
        {
            (0xF0AD, 0, 0x180, 0), (0xF0BD, 0, 0x180, 0),
            (0xF1AD, 0x80000, 0x180, 0), (0xF1BD, 0x80000, 0x180, 0),
            (0xF0AD, 0x80000, 0x120, 0x20000), (0xF0BD, 0x80000, 0x120, 0x20000)
        })
        {
            WithSyntheticBoot([0x405A, 0xF00D, 0x415A, 0xF10D, 0x425A, opcode, 0xAFFE, 0x0009],
                useDynarec, _ =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    Assert.Equal(exception, cpu.ReadMemory32(0xFF000024));
                    Assert.Equal(entry + 10, cpu.Spc);
                    Assert.Equal(1u, cpu.Registers[8]);
                    Assert.Equal(0u, cpu.Registers[9]);
                    Assert.Equal(2u, cpu.Registers[10]);
                    Assert.Equal(cause | 0x20u, cpu.Registers[11] & 0x3F07Cu);
                }, rom =>
                {
                    ushort[] handler = [0x085A, 0xF01D, 0x095A, 0xF11D, 0x0A5A, 0x0B6A, 0xAFFE, 0x0009];
                    for (int i = 0; i < handler.Length; i++)
                        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100 + i * 2), handler[i]);
                }, () =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    cpu.SetBootStatus(0x600000F0, true, fpscr | 0x20u);
                    cpu.Vbr = entry;
                    cpu.Registers[0] = 0;
                    cpu.Registers[1] = 2;
                    cpu.Registers[2] = 1;
                });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FtrcUsesTruncatedBoundsAndGuestInvalid(bool useDynarec)
    {
        foreach (var (wide, high, low, result, invalid) in new (bool, uint, uint, uint, bool)[]
        {
            (false, 0xBFC00000, 0, uint.MaxValue, false),
            (false, 1, 0, 0, false),
            (false, 0x4F000000, 0, int.MaxValue, true),
            (false, 0xCF000000, 0, 0x80000000, false),
            (false, 0x7FBFFFFF, 0, 0x80000000, true),
            (true, 0x41DFFFFF, uint.MaxValue, int.MaxValue, false),
            (true, 0xC1E00000, 0x001FFFFF, 0x80000000, false),
            (true, 0xC1E00000, 0x00200000, 0x80000000, true),
            (true, 0x7FF00000, 1, 0x80000000, true)
        })
        {
            WithSyntheticBoot([0x405A, 0xF00D, 0x415A, 0xF10D, 0xF03D, 0x085A, 0x096A, 0xAFFE, 0x0009],
                useDynarec, _ =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    Assert.Equal(result, cpu.Registers[8]);
                    Assert.Equal(invalid ? 0x10060u : 0x20u, cpu.Registers[9] & 0x3F07Cu);
                }, beforeFrame: () =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    cpu.SetBootStatus(0x600000F0, true, (wide ? 0x80000u : 0u) | 0x8020u);
                    cpu.Registers[0] = high;
                    cpu.Registers[1] = low;
                });
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ConversionTrapInDelaySlotPreservesFrAndFpul(bool useDynarec, bool truncate)
    {
        const uint entry = 0xA0000000;
        const uint fr = 0x7F800000;
        const uint fpul = 0x01000003;
        WithSyntheticBoot([0x405A, 0xF00D, 0x415A, 0xA001, truncate ? (ushort)0xF03D : (ushort)0xF02D,
            0x0009, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x120u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(entry + 6, cpu.Spc);
            Assert.Equal(fpul, cpu.Registers[8]);
            Assert.Equal(fr, cpu.Registers[9]);
            Assert.Equal(truncate ? 0x10060u : 0x1024u, cpu.Registers[10] & 0x3F07Cu);
        }, rom =>
        {
            ushort[] handler = [0x085A, 0xF01D, 0x095A, 0x0A6A, 0xAFFE, 0x0009];
            for (int i = 0; i < handler.Length; i++)
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100 + i * 2), handler[i]);
        }, () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.SetBootStatus(0x600000F0, true, 0x8020u | (truncate ? 0x800u : 0x80u));
            cpu.Vbr = entry;
            cpu.Registers[0] = fr;
            cpu.Registers[1] = fpul;
        });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(3)]
    public void DreamcastVideoCableSenseUsesPortAInputPins(int cable)
    {
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            const uint control = 0xFF80002C;
            const uint data = 0xFF800030;
            DreamcastBoard.Instance.Sh4.SetCable(cable);
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(cable << 8, bus.ReadMemory16(data) & 0x300);

            bus.WriteMemory16(data, 0x0102);
            Assert.Equal(cable << 8, bus.ReadMemory16(data) & 0x300);
            bus.WriteMemory32(control, 0x00010006);
            Assert.Equal(0x00010006u, bus.ReadMemory32(control));
            Assert.Equal(cable << 8, bus.ReadMemory16(data) & 0x0303);
            bus.WriteMemory32(control, 0xC);
            Assert.Equal((cable << 8) | 3, bus.ReadMemory16(data) & 0x0303);
            bus.WriteMemory32(control, 0xB);
            Assert.Equal(cable << 8, bus.ReadMemory16(data) & 0x0303);

            core.SoftReset();
            Assert.Equal(cable << 8, DreamcastBoard.Instance.Sh4.FirmwareContext.ReadMemory16(data) & 0x300);
        });
    }

    [Fact]
    public void Sh4SavesAndRestoresProcedureAndAccumulatorRegistersOnTheStack()
    {
        const uint stackTop = 0x8D000000;
        ushort[] program =
        [
            0xD117, 0xE011, 0x400A, 0xE022, 0x401A, 0xE033, 0x402A,
            0x4102, 0x4112, 0x4122, // STS.L MACH, MACL, PR to the stack in R1
            0xE000, 0x400A, 0x401A, 0x402A,
            0x4126, 0x4116, 0x4106, // LDS.L restores PR, MACL, MACH in stack order
            0x020A, 0x031A, 0x042A, 0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, true, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(stackTop, cpu.Registers[1]);
            Assert.Equal(0x11u, cpu.ReadMemory32(stackTop - 4));
            Assert.Equal(0x22u, cpu.ReadMemory32(stackTop - 8));
            Assert.Equal(0x33u, cpu.ReadMemory32(stackTop - 12));
            Assert.Equal(0x11u, cpu.Registers[2]);
            Assert.Equal(0x22u, cpu.Registers[3]);
            Assert.Equal(0x33u, cpu.Registers[4]);
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(96), stackTop));
    }

    [Theory]
    [InlineData(false, 33, 6u, 6u)]
    [InlineData(false, 0, 0x80000003u, 0x80000003u)]
    [InlineData(false, 1, 6u, 6u)]
    [InlineData(false, 31, 0x80000000u, 0x80000000u)]
    [InlineData(false, -31, uint.MaxValue, 1u)]
    [InlineData(false, 32, 0x80000003u, 0x80000003u)]
    [InlineData(false, -1, 0xC0000001u, 0x40000001u)]
    [InlineData(false, -32, 0xFFFFFFFFu, 0u)]
    [InlineData(true, 33, 6u, 6u)]
    [InlineData(true, 0, 0x80000003u, 0x80000003u)]
    [InlineData(true, 1, 6u, 6u)]
    [InlineData(true, 31, 0x80000000u, 0x80000000u)]
    [InlineData(true, -31, uint.MaxValue, 1u)]
    [InlineData(true, 32, 0x80000003u, 0x80000003u)]
    [InlineData(true, -1, 0xC0000001u, 0x40000001u)]
    [InlineData(true, -32, 0xFFFFFFFFu, 0u)]
    public void Sh4VariableShiftsUseSignedDirectionAndPreserveT(
        bool useDynarec, int count, uint arithmetic, uint logical)
    {
        ushort[] program = [0xD104, 0xD205, 0x0018, 0x6313, 0x412C, 0x432D, 0x0429, 0xAFFE, 0x0009];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
            Assert.Equal(arithmetic, registers[1]);
            Assert.Equal(logical, registers[3]);
            Assert.Equal(unchecked((uint)count), registers[2]);
            Assert.Equal(1u, registers[4]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(20), 0x80000003);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(24), unchecked((uint)count));
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Sh4CarryAndBorrowPropagateThroughAddSubtractAndNegate(bool useDynarec, bool carryIn)
    {
        ushort setInitialT = carryIn ? (ushort)0x0018 : (ushort)0x0008;
        ushort[] program =
        [
            setInitialT, 0xE1FF, 0xE200, 0x312E, 0x6413, 0x342A, 0x632A, 0x0529,
            setInitialT, 0x388E, 0x6983, 0x0A29, // ADDC R8,R8; save result and carry.
            0x388A, 0x6B83, 0x0C29,              // SUBC R8,R8; save result and borrow.
            0x688A, 0x0D29, 0xAFFE, 0x0009       // NEGC R8,R8; save borrow.
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
            Assert.Equal(carryIn ? 0u : uint.MaxValue, registers[1]);
            Assert.Equal(uint.MaxValue, registers[4]);
            Assert.Equal(carryIn ? uint.MaxValue : 0u, registers[3]);
            Assert.Equal(carryIn ? 1u : 0u, registers[5]);
            Assert.Equal(carryIn ? 1u : 0u, registers[9]);
            Assert.Equal(1u, registers[10]);
            Assert.Equal(uint.MaxValue, registers[11]);
            Assert.Equal(1u, registers[12]);
            Assert.Equal(0u, registers[8]);
            Assert.Equal(1u, registers[13]);
        }, beforeFrame: () => DreamcastBoard.Instance.Sh4.FirmwareContext.Registers[8] = 0x80000000u);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4ByteLogicalInstructionsAccessHollyOncePerBusOperation(bool useDynarec)
    {
        using var output = new StringWriter();
        using var listener = new TextWriterTraceListener(output);
        Trace.Listeners.Add(listener);
        try
        {
            WithSyntheticBoot([0xE020, 0xCCFF, 0x7001, 0xCD0F, 0x7001, 0xCE55, 0x7001, 0xCF80,
                0xAFFE, 0x0009], useDynarec, _ =>
            {
                listener.Flush();
                string[] lines = output.ToString().Split('\n');
                for (int i = 0; i < 4; i++)
                {
                    string address = $"addr={0x500020 + i:x}";
                    Assert.Single(lines, line => line.Contains("Read from area0<1>") && line.Contains(address));
                    Assert.Equal(i == 0 ? 0 : 1, lines.Count(line => line.Contains("Write to area0_32") &&
                        line.Contains(address) && line.Contains("size=1")));
                }
            }, beforeFrame: () => DreamcastBoard.Instance.Sh4.FirmwareContext.Gbr = 0xA0500000);
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4LogicalInstructionsPreserveTUntilTest(bool useDynarec)
    {
        foreach (bool initialT in new[] { false, true })
        {
            ushort setT = initialT ? (ushort)0x0018 : (ushort)0x0008;
            ushort[] program =
            [
                setT, 0xE0FF, 0xC980, 0x6103, 0xCA81, 0x6203, 0xCB40, 0x6303,
                0x2339, 0x233B, 0x6433, 0x233A, 0x6337, 0x0529,
                0xC880, 0x0629, 0xC801, 0x0729, 0xAFFE, 0x0009
            ];
            WithSyntheticBoot(program, useDynarec, _ =>
            {
                Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
                Assert.Equal(new uint[] { 0x41, 0x80, 1, uint.MaxValue, 0x41,
                    initialT ? 1u : 0u, 1, 0 }, registers[..8].ToArray());
            });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4IntegerComparisonsDistinguishSignedBoundsAndEquality(bool useDynarec)
    {
        ushort[] program =
        [
            0x3892, 0x0029, 0x3893, 0x0129, 0x3896, 0x0229, 0x3897, 0x0329,
            0x3882, 0x0429, 0x3883, 0x0529, 0x3886, 0x0629, 0x3887, 0x0729,
            0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
            Assert.Equal(new uint[] { 1, 0, 1, 0, 1, 1, 0, 0 }, registers[..8].ToArray());
            Assert.Equal(0x80000000u, registers[8]);
            Assert.Equal(0x7FFFFFFFu, registers[9]);
        }, beforeFrame: () =>
        {
            Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
            registers[8] = 0x80000000;
            registers[9] = 0x7FFFFFFF;
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4SignedArithmeticReportsOverflowAndClearsBothAccumulatorWords(bool useDynarec)
    {
        ushort[] program = [0xD007, 0xE101, 0x301F, 0x0229, 0x301B, 0x0329, 0x3005, 0x0028, 0x040A, 0x051A, 0xAFFE, 0x0009];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
            Assert.Equal(0x7FFFFFFFu, registers[0]);
            Assert.Equal(1u, registers[2]);
            Assert.Equal(1u, registers[3]);
            Assert.Equal(0u, registers[4]);
            Assert.Equal(0u, registers[5]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), 0x7FFFFFFF);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UnconditionalBranchesExecuteSlotAndOnlyCallsWritePr(bool useDynarec)
    {
        const uint entry = 0xA0000000;
        const uint previousPr = entry + 0x80;
        foreach (var (opcode, initialTarget, alternateTarget) in new (ushort, uint, uint)[]
        {
            (0xA004, 8, 14), (0x0823, 8, 14),
            (0x482B, entry + 12, entry + 18), (0xB004, 8, 14)
        })
        {
            WithSyntheticBoot([opcode, 0x6893, 0xEA01, 0xAFFE, 0x0009, 0x0009,
                0xEA02, 0xAFFE, 0x0009, 0xEA03, 0xAFFE, 0x0009], useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(2u, cpu.Registers[10]);
                Assert.Equal(alternateTarget, cpu.Registers[8]);
                Assert.Equal(opcode == 0xB004 ? entry + 4 : previousPr, cpu.ProcedureRegister);
            }, beforeFrame: () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.ProcedureRegister = previousPr;
                cpu.Registers[8] = initialTarget;
                cpu.Registers[9] = alternateTarget;
            });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RegisterCallsCaptureTargetBeforeSlotAndReturnToSavedPr(bool useDynarec)
    {
        const uint entry = 0xA0000000;
        foreach (bool relative in new[] { false, true })
        {
            ushort call = relative ? (ushort)0x0803 : (ushort)0x480B;
            ushort[] program =
            [
                call, 0x6893, 0xEA11, 0xAFFE, 0x0009, 0x0009,
                0xEB22, 0x000B, 0xEC33, // target at +12, RTS and its slot
                0xEB44, 0xAFFE, 0x0009   // alternate target at +18
            ];
            uint alternate = relative ? 14u : entry + 18;
            WithSyntheticBoot(program, useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(entry + 4, cpu.ProcedureRegister);
                Assert.Equal(alternate, cpu.Registers[8]);
                Assert.Equal(0x11u, cpu.Registers[10]);
                Assert.Equal(0x22u, cpu.Registers[11]);
                Assert.Equal(0x33u, cpu.Registers[12]);
            }, beforeFrame: () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.Registers[8] = relative ? 8u : entry + 12;
                cpu.Registers[9] = alternate;
            });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConditionalBranchesExposeTakenPathAndSlotEffect(bool useDynarec)
    {
        foreach (var (opcode, onTrue, delayed) in new (ushort, bool, bool)[]
        {
            (0x8901, true, false), (0x8B01, false, false),
            (0x8D01, true, true), (0x8F01, false, true)
        })
        {
            foreach (bool initialT in new[] { false, true })
            {
                ushort setT = initialT ? (ushort)0x0018 : (ushort)0x0008;
                ushort reverseT = initialT ? (ushort)0x0008 : (ushort)0x0018;
                bool taken = initialT == onTrue;
                bool expectedT = delayed || !taken ? !initialT : initialT;
                WithSyntheticBoot([setT, opcode, reverseT, 0x7801, 0x0929, 0xAFFE, 0x0009],
                    useDynarec, _ =>
                    {
                        var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                        Assert.Equal(taken ? 10u : 11u, cpu.Registers[8]);
                        Assert.Equal(expectedT ? 1u : 0u, cpu.Registers[9]);
                    }, beforeFrame: () => DreamcastBoard.Instance.Sh4.FirmwareContext.Registers[8] = 10);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4DelayedBranchCapturesConditionBeforeTheSlot(bool useDynarec)
    {
        WithSyntheticBoot([0xE000, 0xE1FF, 0x200C, 0x8D01, 0x210C, 0xE202, 0xE203,
            0x0329, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0u, cpu.Registers[3]);
            Assert.Equal(3u, cpu.Registers[2]);
            Assert.Equal(0xA0000010u, cpu.ProgramCounter);
        });
    }

    [Fact]
    public void Sh4InterpreterExecutesTheNextBranchAfterAnUntakenDelayedBranch()
    {
        WithSyntheticBoot([0x8D01, 0x0009, 0x8B01, 0xE201, 0x0000, 0xE203,
            0xAFFE, 0x0009], false, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(3u, cpu.Registers[2]);
            Assert.Equal(0xA000000Cu, cpu.ProgramCounter);
        });
    }

    [Fact]
    public void Sh4CompiledKnownIndirectCallCapturesTheTargetBeforeTheSlot()
    {
        WithSyntheticBoot([0xC701, 0x6103, 0x410B, 0x7102, 0x022A, 0xAFFE, 0x0009], true, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0xA000000Au, cpu.ProgramCounter);
            Assert.Equal(0xA000000Au, cpu.Registers[1]);
            Assert.Equal(0xA0000008u, cpu.Registers[2]);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4FloatingRegisterTransfersUseTheSelectedBank(bool useDynarec)
    {
        ushort[] program =
        [
            0xF29D, 0xF24D, 0xF42C, 0xF41D, 0x015A, // FLDI1, FNEG, FMOV, FLDS, STS FPUL
            0xFBFD, 0xF29D, 0xF21D, 0x025A,         // Switch bank and read positive one
            0xFBFD, 0xF25D, 0xF21D, 0x035A,         // Restore bank and take the absolute value
            0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
            Assert.Equal(0xBF800000u, registers[1]);
            Assert.Equal(0x3F800000u, registers[2]);
            Assert.Equal(0x3F800000u, registers[3]);
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Sh4IllegalOpcodeRaisesGuestExceptionAndSavesTheResumeAddress(bool useDynarec, bool delaySlot)
    {
        WithSyntheticBoot([delaySlot ? (ushort)0xA006 : (ushort)0x0009, 0xFFFF], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            uint resume = delaySlot ? 0xA0000000u : 0xA0000002u;
            Assert.Equal(delaySlot ? 0x1A0u : 0x180u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(0x102u, cpu.ProgramCounter);
            Assert.Equal(resume, cpu.Spc);
            Assert.Equal(resume, cpu.Registers[0]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100), 0x0042);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x102), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x104), 0x0009);
        }, () => DreamcastBoard.Instance.Sh4.FirmwareContext.SetBootStatus(0x600000F0, false, 0x00040001));
    }

    [Theory]
    [InlineData(false, 0x8D01, 0x8B01)]
    [InlineData(true, 0x8D01, 0x8B01)]
    [InlineData(false, 0x8F01, 0xFFFD)]
    [InlineData(true, 0x8F01, 0xFFFD)]
    [InlineData(false, 0xB006, 0xFFFF)]
    [InlineData(true, 0xB006, 0xFFFF)]
    [InlineData(false, 0xA006, 0xD001)]
    [InlineData(true, 0xA006, 0xD001)]
    [InlineData(false, 0x002B, 0xA006)]
    [InlineData(true, 0x002B, 0xA006)]
    [InlineData(false, 0x002B, 0xFFFF)]
    [InlineData(true, 0x002B, 0xFFFF)]
    public void Sh4IllegalDelaySlotSavesGuestState(bool useDynarec, ushort branch, ushort slot)
    {
        const uint entry = 0xA0000000;
        const uint stack = 0xAC003000;
        const uint status = 0x600000F0;
        WithSyntheticBoot([branch, slot, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x1A0u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(entry, cpu.Spc);
            Assert.Equal(status | (branch == 0x8F01 ? 1u : 0u), cpu.Ssr);
            Assert.Equal(stack, cpu.Sgr);
            Assert.Equal(entry + 0x100, cpu.ProgramCounter);
            Assert.Equal(branch == 0xB006 ? entry + 4 : 0u, cpu.ProcedureRegister);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x102), 0x0009);
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.SetBootStatus(status, branch == 0x8F01, 0x00040001);
            cpu.Vbr = entry;
            cpu.Registers[15] = stack;
            if (branch == 0x002B)
            {
                cpu.Ssr = status;
                cpu.Spc = entry + 16;
            }
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Sh4DisabledFpuSavesTheFaultingPcAndPreservesEarlierEffects(bool useDynarec, bool delaySlot)
    {
        const uint entry = 0xA0000000;
        WithSyntheticBoot([delaySlot ? (ushort)0xB006 : (ushort)0xE82A, 0xF08D], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(delaySlot ? 0x820u : 0x800u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(delaySlot ? entry : entry + 2, cpu.Spc);
            Assert.Equal(entry + 0x100, cpu.ProgramCounter);
            if (delaySlot)
                Assert.Equal(entry + 4, cpu.ProcedureRegister);
            else
                Assert.Equal(42u, cpu.Registers[8]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x102), 0x0009);
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.SetBootStatus(0x600080F0, false, 0x00040001);
            cpu.Vbr = entry;
        });
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    [InlineData(false, false, true)]
    [InlineData(true, false, true)]
    public void Sh4DelaySlotChecksPrivilegeButAllowsGbr(bool useDynarec, bool supervisor, bool gbr)
    {
        const uint entry = 0x0C001000;
        const uint vectorBase = 0xA0000000;
        uint status = supervisor ? 0x400000F0u : 0x000000F0u;
        WithSyntheticBoot([0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            if (supervisor || gbr)
            {
                Assert.Equal(entry + 4, cpu.ProgramCounter);
                Assert.Equal(gbr ? 0x12345678u : status, cpu.Registers[8]);
                return;
            }
            Assert.Equal(0x1A0u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(vectorBase + 0x100, cpu.ProgramCounter);
            Assert.Equal(entry, cpu.Spc);
            Assert.Equal(0u, cpu.Registers[8]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x102), 0x0009);
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory16(entry, 0xA000);
            cpu.WriteMemory16(entry + 2, gbr ? (ushort)0x0812 : (ushort)0x0802);
            cpu.WriteMemory16(entry + 4, 0xAFFE);
            cpu.WriteMemory16(entry + 6, 0x0009);
            cpu.Gbr = 0x12345678;
            cpu.Vbr = vectorBase;
            cpu.SetBootStatus(status, false, 0x00040001);
            cpu.ProgramCounter = entry;
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Sh4MultiplyAccumulateReadsTwoOperandsWhenRegistersAlias(bool useDynarec, bool word)
    {
        const uint address = 0xAC000000;
        ushort[] program =
        [
            0xD007, 0xD208, 0x420A, 0xD309, 0x431A, 0x0048,
            word ? (ushort)0x400F : (ushort)0x000F, 0x040A, 0x051A, 0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
            Assert.Equal(address + (word ? 4u : 8u), registers[0]);
            Assert.Equal(word ? 0x7FFFu : 0x8000u, registers[4]);
            Assert.Equal(word ? 0x80000000u : 0u, registers[5]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), address);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(36), 0x7FFF);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(44), word ? 0x7FFFFFFAu : 0xFFFFFFFAu);
        }, () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Span<byte> operands = cpu.AddressSpace.GetMemory(address, word ? 4u : 8u);
            if (word)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(operands, 2);
                BinaryPrimitives.WriteUInt16LittleEndian(operands[2..], 3);
            }
            else
            {
                BinaryPrimitives.WriteUInt32LittleEndian(operands, 2);
                BinaryPrimitives.WriteUInt32LittleEndian(operands[4..], 3);
            }
        });
    }

    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(true, false, false, false)]
    [InlineData(false, true, false, false)]
    [InlineData(true, true, false, false)]
    [InlineData(false, false, true, false)]
    [InlineData(true, false, true, false)]
    [InlineData(false, true, false, true)]
    [InlineData(true, true, false, true)]
    public void Sh4FloatingComparePublishesInvalidBeforeChangingT(
        bool useDynarec, bool greaterThan, bool signaling, bool trap)
    {
        const uint entry = 0xA0000000;
        const uint enableInvalid = 1u << 11;
        const uint invalidBits = (1u << 16) | (1u << 6);
        bool invalid = greaterThan || signaling;
        ushort comparison = greaterThan ? (ushort)0xF015 : (ushort)0xF014;
        WithSyntheticBoot([0x405A, 0xF00D, 0x415A, 0xF10D, comparison, 0x026A, 0x0329, 0xAFFE, 0x0009],
            useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(trap ? 0x120u : 0u, cpu.ReadMemory32(0xFF000024));
                if (trap)
                    Assert.Equal(entry + 8, cpu.Spc);
                Assert.Equal(invalid ? invalidBits : 0u, cpu.Registers[2] & invalidBits);
                Assert.Equal(trap ? 1u : 0u, cpu.Registers[3]);
            }, rom =>
            {
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100), 0x026A);
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x102), 0x0329);
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x104), 0xAFFE);
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x106), 0x0009);
            }, () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.SetBootStatus(0x600000F0, true, 0x00040001 | (trap ? enableInvalid : 0));
                cpu.Vbr = entry;
                cpu.Registers[0] = signaling ? 0x7FC00000u : 0x7FBFFFFFu;
                cpu.Registers[1] = 0x3F800000;
            });
    }

    [Theory]
    [InlineData(false, true, true, 0x7FFFu, 0x7FFFFFFAu, 3, 0x7FFFu, 0x7FFFFFFFu)]
    [InlineData(true, true, true, 0x7FFFu, 0x7FFFFFFAu, 3, 0x7FFFu, 0x7FFFFFFFu)]
    [InlineData(false, false, true, 0x7FFFu, 0xFFFFFFFAu, 3, 0x7FFFu, 0xFFFFFFFFu)]
    [InlineData(true, false, true, 0x7FFFu, 0xFFFFFFFAu, 3, 0x7FFFu, 0xFFFFFFFFu)]
    [InlineData(false, true, true, 0x12340020u, 0x7FFFFFFEu, 3, 0x12340021u, 0x7FFFFFFFu)]
    [InlineData(true, true, false, 0x12340020u, 0x7FFFFFFEu, 3, 0x12340021u, 0x7FFFFFFFu)]
    [InlineData(false, true, false, 0x12340020u, 0x80000001u, -3, 0x12340021u, 0x80000000u)]
    [InlineData(true, true, true, 0x12340020u, 0x80000001u, -3, 0x12340021u, 0x80000000u)]
    [InlineData(false, true, false, 0x12340020u, 0u, -3, 0x12340020u, 0xFFFFFFFAu)]
    [InlineData(true, true, false, 0x12340020u, 0u, -3, 0x12340020u, 0xFFFFFFFAu)]
    [InlineData(false, false, true, 0xABCD7FFFu, 0xFFFFFFFEu, 3, 0xABCD7FFFu, 0xFFFFFFFFu)]
    [InlineData(true, false, false, 0xABCD7FFFu, 0xFFFFFFFEu, 3, 0xABCD7FFFu, 0xFFFFFFFFu)]
    [InlineData(false, false, false, 0xABCD8000u, 1u, -3, 0xABCD8000u, 0u)]
    [InlineData(true, false, true, 0xABCD8000u, 1u, -3, 0xABCD8000u, 0u)]
    [InlineData(false, false, false, 0xABCD0000u, 0u, -3, 0xABCDFFFFu, 0xFFFFFFFAu)]
    [InlineData(true, false, false, 0xABCD0000u, 0u, -3, 0xABCDFFFFu, 0xFFFFFFFAu)]
    public void Sh4MultiplyAccumulateSaturatesAndPreservesDefinedMachBits(
        bool useDynarec, bool word, bool alias, uint mach, uint macl, int operand, uint expectedMach, uint expectedMacl)
    {
        const uint address = 0xAC000000;
        uint stride = word ? 2u : 4u;
        ushort mac = (ushort)((word ? 0x400F : 0x000F) | (alias ? 0 : 0x10));
        WithSyntheticBoot([0x420A, 0x431A, 0x0058, mac, 0x040A, 0x051A, 0xAFFE, 0x0009],
            useDynarec, _ =>
            {
                var registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
                Assert.Equal(address + (alias ? 2 * stride : stride), registers[0]);
                if (!alias)
                    Assert.Equal(address + 2 * stride, registers[1]);
                Assert.Equal(expectedMach, registers[4]);
                Assert.Equal(expectedMacl, registers[5]);
            }, beforeFrame: () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.Registers[0] = address;
                cpu.Registers[1] = address + stride;
                cpu.Registers[2] = mach;
                cpu.Registers[3] = macl;
                if (word)
                {
                    cpu.WriteMemory16(address, 2);
                    cpu.WriteMemory16(address + stride, unchecked((ushort)operand));
                }
                else
                {
                    cpu.WriteMemory32(address, 2);
                    cpu.WriteMemory32(address + stride, unchecked((uint)operand));
                }
            });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Sh4MultiplyAccumulatePreservesOperandsAndAccumulatorOnSecondReadFault(bool useDynarec, bool word)
    {
        const uint entry = 0xA0000000;
        const uint firstAddress = 0xAC000000;
        const uint faultAddress = 0x00400000;
        const uint high = 0x12340020;
        const uint low = 0x7FFFFFFE;
        ushort mac = word ? (ushort)0x401F : (ushort)0x001F;
        WithSyntheticBoot([0x420A, 0x431A, 0x0058, mac], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x40u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(faultAddress, cpu.ReadMemory32(0xFF00000C));
            Assert.Equal(entry + 6, cpu.Spc);
            Assert.Equal(firstAddress, cpu.Registers[0]);
            Assert.Equal(faultAddress, cpu.Registers[1]);
            Assert.Equal(high, cpu.Registers[4]);
            Assert.Equal(low, cpu.Registers[5]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x400), 0x040A);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x402), 0x051A);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x404), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x406), 0x0009);
        }, () =>
        {
            EnableSyntheticMmu();
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.Vbr = entry;
            cpu.Registers[0] = firstAddress;
            cpu.Registers[1] = faultAddress;
            cpu.Registers[2] = high;
            cpu.Registers[3] = low;
            cpu.WriteMemory32(firstAddress, 2);
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Sh4FloatingCompareDoubleInDelaySlotClearsCauseWithoutClearingFlag(bool useDynarec, bool trap)
    {
        const uint entry = 0xA0000000;
        const uint enableInvalid = 1u << 11;
        const uint causeInvalid = 1u << 16;
        const uint flagInvalid = 1u << 6;
        WithSyntheticBoot(
            [0x405A, 0xF00D, 0x415A, 0xF10D, 0xF20D, 0xF30D, 0xB000, 0xF025,
             0x046A, 0x0529, 0x425A, 0xF00D, 0xF024, 0x066A, 0x0729, 0xAFFE, 0x0009],
            useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(trap ? 0x120u : 0u, cpu.ReadMemory32(0xFF000024));
                Assert.Equal(entry + 16, cpu.ProcedureRegister);
                Assert.Equal(causeInvalid | flagInvalid, cpu.Registers[4] & (causeInvalid | flagInvalid));
                Assert.Equal(trap ? 1u : 0u, cpu.Registers[5]);
                if (trap)
                    Assert.Equal(entry + 12, cpu.Spc);
                else
                {
                    Assert.Equal(flagInvalid, cpu.Registers[6] & (causeInvalid | flagInvalid));
                    Assert.Equal(1u, cpu.Registers[7]);
                }
            }, rom =>
            {
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100), 0x046A);
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x102), 0x0529);
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x104), 0xAFFE);
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x106), 0x0009);
            }, () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.SetBootStatus(0x600000F0, true, 0x000C0001 | (trap ? enableInvalid : 0));
                cpu.Vbr = entry;
                cpu.Registers[0] = 0x7FF7FFFF;
                cpu.Registers[1] = 0;
                cpu.Registers[2] = 0x80000000;
            });
    }

    [Theory]
    [InlineData(false, 0x80000000u, 0u, 0xF014, 1u)]
    [InlineData(true, 0x80000000u, 0u, 0xF014, 1u)]
    [InlineData(false, 0x40000000u, 0x3F800000u, 0xF015, 1u)]
    [InlineData(true, 0x40000000u, 0x3F800000u, 0xF015, 1u)]
    [InlineData(true, 0xBF800000u, 0x40000000u, 0xF015, 0u)]
    public void Sh4FloatingCompareNormalOperandsWriteTAndClearCause(
        bool useDynarec, uint left, uint right, int opcode, uint expectedT)
    {
        const uint fpscr = 0x00050041;
        WithSyntheticBoot([0x405A, 0xF00D, 0x415A, 0xF10D, (ushort)opcode, 0x026A, 0x0329, 0xAFFE, 0x0009],
            useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(0x00040041u, cpu.Registers[2]);
                Assert.Equal(expectedT, cpu.Registers[3]);
            }, beforeFrame: () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.SetBootStatus(0x600000F0, false, fpscr);
                cpu.Registers[0] = left;
                cpu.Registers[1] = right;
            });
    }

    [Theory]
    [InlineData(false, 0xF024, 0u)]
    [InlineData(true, 0xF024, 0u)]
    [InlineData(false, 0xF025, 1u)]
    [InlineData(true, 0xF025, 1u)]
    public void Sh4FloatingCompareDoubleNormalOperandsUseTheLowWord(bool useDynarec, int opcode, uint expectedT)
    {
        WithSyntheticBoot(
            [0x405A, 0xF00D, 0xF20D, 0x415A, 0xF10D, 0x425A, 0xF30D, (ushort)opcode,
             0x046A, 0x0529, 0xAFFE, 0x0009], useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(0x000C0041u, cpu.Registers[4]);
                Assert.Equal(expectedT, cpu.Registers[5]);
            }, beforeFrame: () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.SetBootStatus(0x600000F0, false, 0x000D0041);
                cpu.Registers[0] = 0x3FF00000;
                cpu.Registers[1] = 1;
                cpu.Registers[2] = 0;
            });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LoadTlbCopiesCcnRegistersAndFlushInvalidatesEntry(bool useDynarec)
    {
        const uint entryAddress = 0xF6000500;
        const uint entryData = 0xF7000500;
        const uint virtualPage = 0x00345027;
        const uint physicalPageAndFlags = 0x0C001174;
        const uint mmucr = 0xFF000010;
        WithSyntheticBoot([0x0038, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(virtualPage | 0x300u, cpu.ReadMemory32(entryAddress));
            Assert.Equal(physicalPageAndFlags, cpu.ReadMemory32(entryData));

            cpu.WriteMemory32(mmucr, 4);
            Assert.Equal(0u, cpu.ReadMemory32(mmucr) & 4u);
            Assert.Equal(virtualPage | 0x200u, cpu.ReadMemory32(entryAddress));
            Assert.Equal(physicalPageAndFlags & ~0x100u, cpu.ReadMemory32(entryData));
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(0xFF000000, virtualPage);
            cpu.WriteMemory32(0xFF000004, physicalPageAndFlags);
            cpu.WriteMemory32(mmucr, 5 << 10);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MmuInstructionMissRunsTheRefillHandler(bool useDynarec)
    {
        const uint virtualPage = 0x00400000;
        WithSyntheticBoot([0xD202, 0x422E, 0xD102, 0x412B, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x40u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(0xA0000402u, cpu.ProgramCounter);
            Assert.Equal(7u, cpu.Registers[3]);
            Assert.Equal(virtualPage, cpu.ReadMemory32(0xFF00000C));
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(12), 0xA0000000);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(16), virtualPage);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x400), 0xE307);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x402), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x404), 0x0009);
        }, () =>
        {
            EnableSyntheticMmu();
        });
    }

    [Theory]
    [InlineData(false, 0x00400000u)]
    [InlineData(true, 0x00400000u)]
    [InlineData(false, 0xC0400000u)]
    [InlineData(true, 0xC0400000u)]
    public void FastMmuTranslatesInstructionsAndData(bool useDynarec, uint virtualPage)
    {
        const uint physicalPage = 0x0C002000;
        const uint uncachedRam = 0xAC002000;
        WithSyntheticBoot([0xD101, 0x412B, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0xE3006212u, cpu.Registers[2]);
            Assert.Equal(0u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(virtualPage + 6, cpu.ProgramCounter);
            Assert.Equal(0u, cpu.ReadMemory32(uncachedRam));
            cpu.WriteMemory32(0xF6000000, virtualPage);
            cpu.WriteMemory32(0xF7000000, physicalPage);
            const System.Reflection.BindingFlags internalInstance =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            object memory = cpu.AddressSpace.GetType().GetField("_memory", internalInstance)!
                .GetValue(cpu.AddressSpace)!;
            object mmu = memory.GetType().GetProperty("Mmu", internalInstance)!.GetValue(memory)!;
            var instruction = mmu.GetType().GetMethod("TranslateInstruction", internalInstance)!;
            object?[] fetchArguments = [virtualPage, 0u];
            Assert.NotEqual(0, Convert.ToInt32(instruction.Invoke(mmu, fetchArguments)));
            var data = mmu.GetType().GetMethod("TranslateData", internalInstance, null,
                [typeof(uint), typeof(bool), typeof(uint).MakeByRefType()], null)!;
            foreach (bool write in new[] { false, true })
            {
                object?[] arguments = [virtualPage, write, 0u];
                Assert.NotEqual(0, Convert.ToInt32(data.Invoke(mmu, arguments)));
            }
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), virtualPage);
        }, () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(uncachedRam, 0xE3006212);
            cpu.WriteMemory16(uncachedRam + 4, 0x2132);
            cpu.WriteMemory16(uncachedRam + 6, 0xAFFE);
            cpu.WriteMemory16(uncachedRam + 8, 0x0009);
            cpu.WriteMemory32(0xF6000000, virtualPage | 0x100u);
            cpu.WriteMemory32(0xF7000000, physicalPage | 0x174u);
            EnableSyntheticMmu();
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IndexedAndGlobalMemoryOperandsUseTheBusAndExtendSignedValues(bool useDynarec)
    {
        ushort[] program =
        [
            0xD10F, 0x411E, 0xE080, 0xC0FF, 0xE004, 0xE280, 0x0125, 0x031D,
            0xCF01, 0xCC01, 0xC502, 0x6403, 0x8414, 0x6503, 0xC4FF, 0x0602,
            0x6803, 0xE008, 0x0126, 0x071E, 0x6073, 0xC2FF, 0xE000, 0xC6FF, 0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal((ushort)0xFF81, cpu.ReadMemory16(0xAC000004));
            Assert.Equal(0xFFFFFF80u, cpu.Registers[3]);
            Assert.Equal(0xFFFFFF81u, cpu.Registers[4]);
            Assert.Equal(0xFFFFFF81u, cpu.Registers[5]);
            Assert.Equal(0xFFFFFF80u, cpu.Registers[0]);
            Assert.Equal(0u, cpu.Registers[6] & 1u);
            Assert.Equal(0xFFFFFF80u, cpu.Registers[8]); // Original MOV.B @(255,GBR),R0 result.
            Assert.Equal(0xFFFFFF80u, cpu.Registers[7]);
            Assert.Equal(0xFFFFFF80u, cpu.ReadMemory32(0xAC000008));
            Assert.Equal(0xFFFFFF80u, cpu.ReadMemory32(0xAC0003FC));
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x40), 0x8C000000));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StatusTransfersMaskReservedBitsAndFlagOperationsPreserveUnrelatedBits(bool useDynarec)
    {
        WithSyntheticBoot([0x480E, 0x0002, 0x0048, 0x0102, 0x0008, 0x0202,
            0x0058, 0x0302, 0x0018, 0x0402, 0x0019, 0x0502, 0x0009, 0x0602,
            0xAFFE, 0x0009], useDynarec, _ =>
        {
            Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
            Assert.Equal(new uint[] { 0x700083F3, 0x700083F1, 0x700083F0, 0x700083F2,
                0x700083F3, 0x700080F2, 0x700080F2 }, registers[..7].ToArray());
            Assert.Equal(uint.MaxValue, registers[8]);
        }, beforeFrame: () => DreamcastBoard.Instance.Sh4.FirmwareContext.Registers[8] = uint.MaxValue);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SgrAndDbrTransfersUseTheirOwnRegisterAndAdvanceByFour(bool useDynarec)
    {
        const uint top = 0xAC002020;
        const uint first = 0x13572468;
        const uint second = 0x89ABCDEF;
        WithSyntheticBoot([0x493A, 0x4AFA, 0x4832, 0x48F2, 0x6B83,
            0x4836, 0x6C83, 0x48F6, 0x0D3A, 0x0EFA, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(first, cpu.ReadMemory32(top - 4));
            Assert.Equal(second, cpu.ReadMemory32(top - 8));
            Assert.Equal(top - 8, cpu.Registers[11]);
            Assert.Equal(top - 4, cpu.Registers[12]);
            Assert.Equal(top, cpu.Registers[8]);
            Assert.Equal(second, cpu.Sgr);
            Assert.Equal(first, cpu.Dbr);
            Assert.Equal(second, cpu.Registers[13]);
            Assert.Equal(first, cpu.Registers[14]);
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.Registers[8] = top;
            cpu.Registers[9] = first;
            cpu.Registers[10] = second;
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4LoadStatusIncrementsTheAddressInTheOutgoingRegisterBank(bool useDynarec)
    {
        WithSyntheticBoot([0xD007, 0xE255, 0x428E, 0x0009, 0x4007, 0x0182, 0x0202, 0xAFFE, 0x0009],
            useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(0x40000000u, cpu.Registers[2]);
                Assert.Equal(0x55u, cpu.Registers[0]);
                Assert.Equal(0xA0000028u, cpu.Registers[1]);
            }, rom =>
            {
                BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), 0xA0000024);
                BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(36), 0x40000000);
            });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ResetRomWritesToDreamcastRamThroughItsMirrors(bool useDynarec)
    {
        ushort[] program =
        [
            0xE001, 0x7002, 0x6103, 0xD204, 0xA002, 0x7104,
            0xE17F, 0xE17F, 0x2212, 0x6322, 0xAFFE, 0x0402
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0xA0000014u, cpu.ProgramCounter);
            Assert.Equal(0x700000F0u, cpu.Registers[4]);
            Assert.Equal(7u, cpu.Registers[3]);
            Assert.Equal(7u, cpu.ReadMemory32(0x0C000000));
            Assert.Equal(7u, cpu.ReadMemory32(0x0D000000));
            Assert.Equal(7u, cpu.ReadMemory32(0xAC000000));
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x18), 0x8C000000), () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0xA0000000u, cpu.ProgramCounter);
            cpu.WriteMemory16(0xA0000000, 0);
            Assert.Equal((ushort)0xE001, cpu.ReadMemory16(0));
        });
    }

    [Fact]
    public void AicaWaveRamAndArmControlUseLittleEndianSh4BusAccesses()
    {
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(0xA09FFFFC, 0x78563412);
            Assert.Equal(0x3412, bus.ReadMemory16(0x009FFFFC));
            Assert.Equal(0x78, bus.ReadMemory8(0x009FFFFF));
            bus.WriteMemory8(0xA09FFFFD, 0xAB);
            Assert.Equal(0x7856AB12u, bus.ReadMemory32(0x009FFFFC));
            Assert.Equal(0x7856AB12u, bus.ReadMemory32(0x00BFFFFC));
            bus.WriteMemory16(0xA0DFFFFE, 0x4321);
            Assert.Equal(0x4321AB12u, bus.ReadMemory32(0x00FFFFFC));

            bus.WriteMemory32(0xA0702000, 0x78563412);
            bus.WriteMemory8(0xA0702001, 0xAB);
            Assert.Equal(0xAB12u, bus.ReadMemory32(0x00702000));
            Assert.Equal(0u, bus.ReadMemory16(0x00702002));

            bus.WriteMemory32(0xA0702C00, 0xFFFF6DFF);
            Assert.Equal(0x6D01u, bus.ReadMemory32(0x00702C00));
            bus.WriteMemory8(0xA0702C00, 0);
            Assert.Equal(0x6D00, bus.ReadMemory16(0x00702C00));
        });
    }

    [Theory]
    [InlineData(OptionConstants.Interpreter)]
    [InlineData(OptionConstants.Dynarec)]
    public void Arm7ObservesAicaTimerBetweenSuccessiveAudioSamples(string armMode)
    {
        const uint waveRam = 0xA0800000;
        const uint timerA = 0xA0702890;
        uint[] observations = new uint[4];
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            Assert.Equal(new uint[] { 0x40, uint.MaxValue, 0x40, 0x41 }, observations);
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            uint[] armProgram =
            [
                0xE59F0020, // LDR r0,[pc,#32] : timer A address
                0xE3A02C01, // MOV r2,#0x100
                0xE5D01000, // LDRB r1,[r0]
                0xE5821000, // STR r1,[r2]
                0xE5D03000, // poll: LDRB r3,[r0]
                0xE1530001, // CMP r3,r1
                0x0AFFFFFC, // BEQ poll
                0xE5823004, // STR r3,[r2,#4]
                0xEAFFFFFE, // B .
                0, 0x00802890
            ];
            bus.WriteMemory8(0xA0702C00, 1);
            for (int i = 0; i < armProgram.Length; i++)
                bus.WriteMemory32(waveRam + (uint)i * 4, armProgram[i]);
            bus.WriteMemory32(waveRam + 0x100, uint.MaxValue);
            bus.WriteMemory32(waveRam + 0x104, uint.MaxValue);
            bus.WriteMemory16(timerA, 0x40);
            bus.WriteMemory8(0xA0702C00, 0);
            void Observe(int index, int deadline)
            {
                int timer = bus.RegisterTimer(0, (_, _, _, _) =>
                {
                    observations[index] = bus.ReadMemory32(waveRam + 0x100);
                    observations[index + 1] = bus.ReadMemory32(waveRam + 0x104);
                    return 0;
                });
                bus.RequestTimer(timer, deadline);
            }
            Observe(0, 7000);
            Observe(2, 11000);
        }, armMode: armMode);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    [InlineData(true, 2)]
    public void AicaDividedTimerLatchesExternalInterruptUntilSourceIsCleared(bool useDynarec, int timerIndex)
    {
        uint timerA = 0xA0702890u + (uint)timerIndex * 4;
        const uint mainEnable = 0xA07028B4;
        const uint mainPending = 0xA07028B8;
        const uint mainClear = 0xA07028BC;
        const uint soundPending = 0xA07028A0;
        const uint externalStatus = 0xA05F6904;
        uint timerFlag = 1u << (6 + timerIndex);
        const uint sampleFlag = 1u << 10;
        const uint aicaExternal = 2;
        const uint resetPc = 0xA0000000;
        const int interruptVector = 0x600;
        uint[] observed = new uint[12];
        int observations = 0;
        WithSyntheticBoot([0xD001, 0x400E, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            Assert.Equal(2, observations);
            Assert.Equal(
                new uint[] { 0x01FF, sampleFlag, 0, 0x0100, sampleFlag | timerFlag,
                    sampleFlag | timerFlag, aicaExternal, aicaExternal, 0, sampleFlag,
                    sampleFlag | timerFlag, 1u << 30 },
                observed);
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x320u, cpu.ReadMemory32(0xFF000028));
            Assert.Equal(resetPc + 4, cpu.Spc);
            Assert.Equal(0x2Au, cpu.Registers[3]);
            Assert.Equal(resetPc + interruptVector + 2, cpu.ProgramCounter);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), 0x40000000);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(interruptVector), 0xE32A);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(interruptVector + 2), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(interruptVector + 4), 0x0009);
        }, () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.Vbr = resetPc;
            bus.WriteMemory8(timerA + 1, 1);
            bus.WriteMemory8(timerA, 0xFF);
            bus.WriteMemory16(mainEnable, (ushort)timerFlag);
            bus.WriteMemory32(0xA05F6934, aicaExternal);
            int beforeOverflow = bus.RegisterTimer(0, (_, _, _, _) =>
            {
                observed[0] = bus.ReadMemory32(timerA);
                observed[1] = bus.ReadMemory32(mainPending);
                observed[2] = bus.ReadMemory32(externalStatus) & aicaExternal;
                observations++;
                return 0;
            });
            int afterOverflow = bus.RegisterTimer(0, (_, _, _, _) =>
            {
                observed[3] = bus.ReadMemory32(timerA);
                observed[4] = bus.ReadMemory32(mainPending);
                observed[5] = bus.ReadMemory32(soundPending);
                observed[6] = bus.ReadMemory32(externalStatus) & aicaExternal;
                observed[11] = bus.ReadMemory32(0xA05F6900) & (1u << 30);
                const uint sortCompletion = 1u << 20;
                uint priorErrors = bus.ReadMemory32(0xA05F6908);
                bus.WriteMemory32(0x0C002000, 2);
                bus.WriteMemory32(0xA05F6810, 0x0C002000);
                bus.WriteMemory32(0xA05F6820, 1);
                Assert.Equal(sortCompletion | (1u << 30),
                    bus.ReadMemory32(0xA05F6900) & (sortCompletion | (1u << 30)));
                bus.WriteMemory32(0xA05F6900, sortCompletion);
                Assert.Equal(0u, bus.ReadMemory32(0xA05F6900) & sortCompletion);
                Assert.Equal(aicaExternal, bus.ReadMemory32(externalStatus) & aicaExternal);
                Assert.Equal(1u << 30, bus.ReadMemory32(0xA05F6900) & (1u << 30));
                Assert.Equal(priorErrors, bus.ReadMemory32(0xA05F6908));
                bus.WriteMemory32(externalStatus, aicaExternal);
                observed[7] = bus.ReadMemory32(externalStatus) & aicaExternal;
                bus.WriteMemory16(mainClear, (ushort)timerFlag);
                observed[8] = bus.ReadMemory32(externalStatus) & aicaExternal;
                observed[9] = bus.ReadMemory32(mainPending);
                observed[10] = bus.ReadMemory32(soundPending);
                observations++;
                return 0;
            });
            bus.RequestTimer(beforeOverflow, 7000);
            bus.RequestTimer(afterOverflow, 11000);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PowerVrManualDmaCopiesPaletteAndSignalsCompletion(bool wrap)
    {
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            uint ram = wrap ? 0x8CFFFFE0u : 0x8C002000u;
            const uint palette = 0xA05F9000;
            const uint dmaStart = 0xA05F7C18;
            const uint interruptStatus = 0xA05F6900;
            const uint dmaEnd = 1u << 11;
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(ram, 0x11223344);
            bus.WriteMemory32(ram + 60, 0x55667788);
            bus.WriteMemory32(0xFFA00040, 0x8201);
            bus.WriteMemory32(0xA05F7C00, palette);
            bus.WriteMemory32(0xA05F7C04, ram);
            bus.WriteMemory32(0xA05F7C08, 64);
            bus.WriteMemory32(0xA05F7C10, 0);
            bus.WriteMemory32(0xA05F7C14, 1);
            Assert.Equal(0u, bus.ReadMemory32(interruptStatus) & dmaEnd);

            bus.WriteMemory32(dmaStart, 1);
            Assert.Equal(0x11223344u, bus.ReadMemory32(palette));
            Assert.Equal(0x55667788u, bus.ReadMemory32(palette + 60));
            Assert.Equal(0u, bus.ReadMemory32(dmaStart));
            Assert.Equal(1u, bus.ReadMemory32(0xA05F7C14));
            Assert.Equal(dmaEnd, bus.ReadMemory32(interruptStatus) & dmaEnd);
            bus.WriteMemory32(interruptStatus, dmaEnd);
            Assert.Equal(0u, bus.ReadMemory32(interruptStatus) & dmaEnd);
        });
    }

    [Theory]
    [InlineData(0x8C0FFFE0u, 64u, 0x11223344u)]
    [InlineData(0x8C100000u, 32u, 0x55667788u)]
    public void PowerVrPaletteDmaReportsTheFirstProtectedBurstAndCanRetry(uint source, uint length, uint firstWord)
    {
        const uint boundary = 0x8C100000;
        const uint palette = 0xA05F9000;
        const uint dmaEnd = 1u << 11;
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(0xFFA00040, 0x8201);
            bus.WriteMemory32(boundary - 32, 0x11223344);
            bus.WriteMemory32(boundary, 0x55667788);
            bus.WriteMemory32(0xA05F7C80, 0x67024040);
            bus.WriteMemory32(0xA05F7C00, palette);
            bus.WriteMemory32(0xA05F7C04, source);
            bus.WriteMemory32(0xA05F7C08, length);
            bus.WriteMemory32(0xA05F7C14, 1);
            bus.WriteMemory32(0xA05F7C18, 1);
            uint copied = boundary - source;
            uint error = copied == 0 ? 1u << 6 : 1u << 7;
            Assert.Equal(error, bus.ReadMemory32(0xA05F6908) & 0xC0u);
            Assert.Equal(0u, bus.ReadMemory32(0xA05F6900) & dmaEnd);
            Assert.Equal(copied, bus.ReadMemory32(0xA05F7CF8));
            Assert.Equal((source & 0x1FFFFFFFu) + copied, bus.ReadMemory32(0xA05F7CF4));
            Assert.Equal((palette & 0x1FFFFFFFu) + copied, bus.ReadMemory32(0xA05F7CF0));
            Assert.Equal(0u, bus.ReadMemory32(palette + copied));
            bus.WriteMemory32(0xA05F6908, error);
            bus.WriteMemory32(0xA05F7C80, 0x67024140);
            bus.WriteMemory32(0xA05F7C18, 1);
            Assert.Equal(firstWord, bus.ReadMemory32(palette));
            Assert.Equal(0x55667788u, bus.ReadMemory32(palette + (boundary - source)));
            Assert.Equal(0u, bus.ReadMemory32(0xA05F6908) & 0xC0u);
            Assert.Equal(dmaEnd, bus.ReadMemory32(0xA05F6900) & dmaEnd);
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void HollySortDmaFollowsLinkedPacketsBeforeCompleting(bool wideShifted, bool wrap)
    {
        const uint table = 0x8C012000;
        const uint tableRegister = 0xA05F6810;
        const uint status = 0xA05F6900;
        const uint completion = 1u << 20;
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            uint packetBase = wrap ? 0x8CFFFF60u : table;
            bus.WriteMemory32(table, wideShifted ? 4u : 0x00020080u);
            bus.WriteMemory32(table + 4, wideShifted ? 2u : 0u);
            bus.WriteMemory32(packetBase + 0x98, 4);
            bus.WriteMemory32(packetBase + 0x9C, wideShifted ? 8u : 0x100u);
            bus.WriteMemory32(packetBase + 0x118, 4);
            bus.WriteMemory32(packetBase + 0x11C, 1);
            bus.WriteMemory32(tableRegister, table);
            bus.WriteMemory32(0xA05F6814, packetBase);
            bus.WriteMemory32(0xA05F6818, wideShifted ? 1u : 0u);
            bus.WriteMemory32(0xA05F681C, wideShifted ? 1u : 0u);
            bus.WriteMemory32(0xA05F6820, 1);
            Assert.Equal(0x0C012020u, bus.ReadMemory32(tableRegister));
            Assert.Equal(2u, bus.ReadMemory32(0xA05F6860));
            Assert.Equal(completion, bus.ReadMemory32(status) & completion);
        });
    }

    [Fact]
    public void HollySortDmaInterruptCanBeAcknowledgedThroughSegaEmu()
    {
        const uint table = 0x8C012000;
        const uint tableRegister = 0xA05F6810;
        const uint start = 0xA05F6820;
        const uint status = 0xA05F6900;
        const uint completion = 1u << 20;
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(table, 2);
            bus.WriteMemory32(tableRegister, table + 3);
            Assert.Equal(0x0C012000u, bus.ReadMemory32(tableRegister));
            Assert.Equal(0u, bus.ReadMemory32(status) & completion);
            bus.WriteMemory32(start, 1);
            Assert.Equal(0u, bus.ReadMemory32(start));
            Assert.Equal(completion, bus.ReadMemory32(status) & completion);
            bus.WriteMemory32(status, completion);
            Assert.Equal(0u, bus.ReadMemory32(status) & completion);
            bus.WriteMemory32(table, 0x80);
            bus.WriteMemory32(table + 0x98, 0);
            bus.WriteMemory32(table + 0x9C, 0x80);
            bus.WriteMemory32(tableRegister, table);
            bus.WriteMemory32(0xA05F6814, table);
            bus.WriteMemory32(start, 1);
            Assert.Equal(1u, bus.ReadMemory32(start));
            Assert.Equal(0x0C012000u, bus.ReadMemory32(tableRegister));
            Assert.Equal(0u, bus.ReadMemory32(status) & completion);
            core.RunFrame();
            Assert.Equal(1u, bus.ReadMemory32(start));
            Assert.Equal(0u, bus.ReadMemory32(status) & completion);

            // Stalled work can be cancelled without manufacturing a completion interrupt.
            bus.WriteMemory32(start, 0);
            Assert.Equal(0u, bus.ReadMemory32(start));
            Assert.Equal(0u, bus.ReadMemory32(status) & completion);

            // An empty first list is a marker, not a packet at the base address.
            bus.WriteMemory32(table, 0x00020001);
            bus.WriteMemory32(tableRegister, table);
            bus.WriteMemory32(start, 1);
            Assert.Equal(0u, bus.ReadMemory32(start));
            Assert.Equal(2u, bus.ReadMemory32(0xA05F6860));
            Assert.Equal(completion, bus.ReadMemory32(status) & completion);
            bus.WriteMemory32(status, completion);

            foreach (uint reservedSize in new uint[] { 1, 2, 3, 256, uint.MaxValue })
            {
                bus.WriteMemory32(table, 0x80);
                bus.WriteMemory32(table + 0x98, reservedSize);
                bus.WriteMemory32(table + 0x9C, 2);
                bus.WriteMemory32(tableRegister, table);
                bus.WriteMemory32(start, 1);
                Assert.Equal(1u, bus.ReadMemory32(start));
                Assert.Equal(0u, bus.ReadMemory32(status) & completion);
                bus.WriteMemory32(start, 0);
                Assert.Equal(0u, bus.ReadMemory32(start));
            }

            // A tail followed by a two-packet cycle must return with no normal IRQ.
            bus.WriteMemory32(table + 0x98, 4);
            bus.WriteMemory32(table + 0x9C, 0x100);
            bus.WriteMemory32(table + 0x118, 4);
            bus.WriteMemory32(table + 0x11C, 0x180);
            bus.WriteMemory32(table + 0x198, 4);
            bus.WriteMemory32(table + 0x19C, 0x100);
            bus.WriteMemory32(tableRegister, table);
            bus.WriteMemory32(start, 1);
            Assert.Equal(1u, bus.ReadMemory32(start));
            Assert.Equal(0u, bus.ReadMemory32(status) & completion);
            bus.WriteMemory32(start, 0);
            bus.WriteMemory32(table, 2);
            bus.WriteMemory32(tableRegister, table);
            bus.WriteMemory32(start, 1);
            Assert.Equal(0u, bus.ReadMemory32(start));
            Assert.Equal(completion, bus.ReadMemory32(status) & completion);
        });
    }

    [Fact]
    public void PowerVrPaletteDmaRemainsIdleOnVBlankInCurrentCore()
    {
        const uint ram = 0x8C002000;
        const uint palette = 0xA05F9000;
        const uint status = 0xA05F6900;
        const uint scanIn = 1u << 3;
        const uint dmaEnd = 1u << 11;
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(scanIn, bus.ReadMemory32(status) & (scanIn | dmaEnd));
            Assert.Equal(0u, bus.ReadMemory32(0xA05F7C18));
            Assert.Equal(0u, bus.ReadMemory32(palette));
            Assert.Equal(0u, bus.ReadMemory32(palette + 60));
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(0xFFA00040, 0x8201);
            bus.WriteMemory32(ram, 0x11223344);
            bus.WriteMemory32(ram + 60, 0x55667788);
            bus.WriteMemory32(0xA05F7C00, palette);
            bus.WriteMemory32(0xA05F7C04, ram);
            bus.WriteMemory32(0xA05F7C08, 64);
            bus.WriteMemory32(0xA05F7C10, 1);
            bus.WriteMemory32(0xA05F7C14, 1);
            bus.WriteMemory32(0xA05F80CC, (3u << 16) | 1u);
            bus.WriteMemory32(0xA05F6940, scanIn);
            Assert.Equal(0u, bus.ReadMemory32(status) & (scanIn | dmaEnd));
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void PowerVrVBlankInterruptsLatchAndAcknowledgeIndependently(bool useDynarec, bool threadedRendering)
    {
        const uint blankInterruptLines = 0xA05F80CC;
        const uint normalInterrupts = 0xA05F6900;
        const uint scanIn = 1u << 3;
        const uint scanOut = 1u << 4;
        const uint scanInterrupts = scanIn | scanOut;
        const uint resetPc = 0xA0000000;
        const int interruptVector = 0x600;
        WithSyntheticBoot([0xD001, 0x400E, 0xAFFE, 0x0009], useDynarec, core =>
        {
            Assert.Equal(threadedRendering, DreamcastOptions.ThreadedRendering.Value);
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x320u, bus.ReadMemory32(0xFF000028));
            Assert.Equal(resetPc + 4, bus.Spc);
            Assert.Equal(1u, bus.Registers[3] & 0x3FF);
            Assert.Equal(scanInterrupts, bus.ReadMemory32(normalInterrupts) & scanInterrupts);
            bus.WriteMemory32(normalInterrupts, scanIn);
            Assert.Equal(scanOut, bus.ReadMemory32(normalInterrupts) & scanInterrupts);
            bus.WriteMemory32(normalInterrupts, scanOut);
            Assert.Equal(0u, bus.ReadMemory32(normalInterrupts) & scanInterrupts);

            const uint scanControl = 0xA05F80D0;
            const uint scanLoad = 0xA05F80D8;
            const uint readControl = 0xA05F8044;
            const uint hblankInterrupt = 0xA05F80C8;
            const uint scanStatus = 0xA05F810C;
            const uint interlace = 1u << 4;
            const uint hblank = 1u << 5;
            const uint allScanInterrupts = scanInterrupts | hblank;
            bus.WriteMemory32(0xA05F6930, 0);
            uint control = bus.ReadMemory32(scanControl) & ~interlace;
            bus.WriteMemory32(scanControl, control);
            bus.WriteMemory32(readControl, bus.ReadMemory32(readControl) | (1u << 23));
            bus.WriteMemory32(scanLoad, (31u << 16) | 269u);
            bus.WriteMemory32(hblankInterrupt, 4);
            bus.WriteMemory32(blankInterruptLines, (16u << 16) | 8u);
            Assert.Equal(200_000_000d / (32 * 2_000), core.FramesPerSecond);
            bus.WriteMemory32(scanControl, control | interlace);
            Assert.Equal(200_000_000d / (32 * 1_000), core.FramesPerSecond);
            uint previousField = (bus.ReadMemory32(scanStatus) >> 10) & 1;
            for (int field = 0; field < 3; field++)
            {
                bus.WriteMemory32(normalInterrupts, allScanInterrupts);
                Assert.Equal(0u, bus.ReadMemory32(normalInterrupts) & allScanInterrupts);
                core.RunFrame();
                uint currentField = (bus.ReadMemory32(scanStatus) >> 10) & 1;
                Assert.Equal(previousField ^ 1, currentField);
                previousField = currentField;
                Assert.Equal(allScanInterrupts, bus.ReadMemory32(normalInterrupts) & allScanInterrupts);
                uint remaining = allScanInterrupts;
                foreach (uint interrupt in new[] { hblank, scanIn, scanOut })
                {
                    bus.WriteMemory32(normalInterrupts, interrupt);
                    remaining &= ~interrupt;
                    Assert.Equal(remaining, bus.ReadMemory32(normalInterrupts) & allScanInterrupts);
                }
            }

            const uint renderInterrupts = 7;
            bus.WriteMemory32(normalInterrupts, renderInterrupts);
            bus.WriteMemory32(0xA05F8014, 1);
            Assert.Equal(0u, bus.ReadMemory32(normalInterrupts) & renderInterrupts);
            for (int frame = 0; frame < 32 && (bus.ReadMemory32(normalInterrupts) & renderInterrupts) != renderInterrupts; frame++)
                core.RunFrame();
            Assert.Equal(renderInterrupts, bus.ReadMemory32(normalInterrupts) & renderInterrupts);
            uint remainingRender = renderInterrupts;
            foreach (uint interrupt in new[] { 1u, 2u, 4u })
            {
                bus.WriteMemory32(normalInterrupts, interrupt);
                remainingRender &= ~interrupt;
                Assert.Equal(remainingRender, bus.ReadMemory32(normalInterrupts) & renderInterrupts);
            }

            const uint triggerPosition = 0xA05F80C4;
            const System.Reflection.BindingFlags scanFlags = System.Reflection.BindingFlags.Static
                | System.Reflection.BindingFlags.NonPublic;
            Type scanGenerator = typeof(Sh4FirmwareContext).Assembly.GetType(
                "RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrScanGenerator", throwOnError: true)!;
            var measure = scanGenerator.GetMethod("ReadLightgunPosition", scanFlags)!
                .CreateDelegate<Action<int, int>>();
            var pendingLine = scanGenerator.GetField("_lightgunLine", scanFlags)!;
            bus.WriteMemory32(normalInterrupts, allScanInterrupts | renderInterrupts);
            measure(123, 8);
            uint savedLine = (uint)pendingLine.GetValue(null)!;
            Assert.InRange(savedLine, 0u, 31u);
            uint savedField = (bus.ReadMemory32(scanStatus) >> 10) & 1;
            uint savedTrigger = bus.ReadMemory32(triggerPosition);
            byte[] saved = DreamcastStateFiles.Capture();
            core.RunFrame();
            var continuous = ((bus.ReadMemory32(scanStatus) >> 10) & 1,
                bus.ReadMemory32(normalInterrupts) & (allScanInterrupts | renderInterrupts),
                bus.ReadMemory32(triggerPosition));
            Assert.Equal(savedField ^ 1, continuous.Item1);
            Assert.Equal(allScanInterrupts, continuous.Item2);
            Assert.NotEqual(savedTrigger, continuous.Item3);
            Assert.Equal(0xFFFFu, (uint)pendingLine.GetValue(null)!);

            DreamcastStateFiles.Restore(DreamcastEmulator.Instance, saved);
            Assert.Equal(threadedRendering, DreamcastOptions.ThreadedRendering.Value);
            bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(savedField, (bus.ReadMemory32(scanStatus) >> 10) & 1);
            Assert.Equal(savedTrigger, bus.ReadMemory32(triggerPosition));
            Assert.Equal(0u, bus.ReadMemory32(normalInterrupts) & (allScanInterrupts | renderInterrupts));
            Assert.Equal(savedLine, (uint)pendingLine.GetValue(null)!);
            core.RunFrame();
            var resumed = ((bus.ReadMemory32(scanStatus) >> 10) & 1,
                bus.ReadMemory32(normalInterrupts) & (allScanInterrupts | renderInterrupts),
                bus.ReadMemory32(triggerPosition));
            Assert.Equal(continuous, resumed);
            Assert.Equal(0xFFFFu, (uint)pendingLine.GetValue(null)!);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), 0x40000000);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(interruptVector), 0xD001);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(interruptVector + 2), 0x6302);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(interruptVector + 4), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(interruptVector + 6), 0x0009);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(interruptVector + 8), 0xA05F810C);
        }, () =>
        {
            Assert.Equal(threadedRendering, DreamcastOptions.ThreadedRendering.Value);
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.Vbr = resetPc;
            bus.WriteMemory32(blankInterruptLines, (3u << 16) | 1u);
            bus.WriteMemory32(0xA05F6930, scanIn);
            Assert.Equal(0u, bus.ReadMemory32(normalInterrupts) & scanInterrupts);
        }, threadedRendering: threadedRendering);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void DreamcastFramesFollowTheScanGeneratorAndDrainAica(bool useDynarec, bool injectProducerFailure)
    {
        WithSyntheticBoot([0xAFFE, 0x0009], useDynarec, core =>
        {
            Assert.InRange(core.FramesPerSecond, 59.8, 60.0);
            Assert.True(core.TryDequeueAudio(out _));
            Assert.False(core.TryDequeueAudio(out _));

            var machine = DreamcastEmulator.Instance;
            var producerField = typeof(DreamcastEmulator).GetField("_vblankProducer",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var firstProducer = Assert.IsType<DreamcastVblankProducer>(producerField.GetValue(machine));
            int threadId = firstProducer.ThreadId;
            Assert.True(firstProducer.IsAlive);

            int vblanks = 0;
            void CountVblank(DreamcastEvent _, nint argument) => vblanks++;
            DreamcastEvents.Listen(DreamcastEvent.VBlank, CountVblank);
            try
            {
                const int framesToMeasure = 8;
                const int aicaBlockFrames = 512;
                int audioFrames = 0;
                for (int frame = 1; frame <= framesToMeasure; frame++)
                {
                    core.RunFrame();
                    Assert.Same(firstProducer, producerField.GetValue(machine));
                    Assert.Equal(threadId, firstProducer.ThreadId);
                    Assert.Equal(frame, vblanks);
                    Assert.True(core.TryDequeueAudio(out var audio));
                    Assert.NotNull(audio);
                    Assert.True(audio.FrameCount > 0);
                    Assert.Equal(0, audio.FrameCount % aicaBlockFrames);
                    audioFrames += audio.FrameCount;
                    Assert.False(core.TryDequeueAudio(out _));
                }
                // AICA publishes complete blocks. The two endpoints may have different pending samples.
                double expected = framesToMeasure * core.SampleRate / core.FramesPerSecond;
                Assert.InRange(Math.Abs(audioFrames - expected), 0, aicaBlockFrames);
            }
            finally
            {
                DreamcastEvents.Unlisten(DreamcastEvent.VBlank, CountVblank);
            }
            machine.Stop();
            Assert.False(firstProducer.IsAlive);
            Assert.Null(producerField.GetValue(machine));
            machine.Start();
            core.RunFrame();
            var secondProducer = Assert.IsType<DreamcastVblankProducer>(producerField.GetValue(machine));
            Assert.NotSame(firstProducer, secondProducer);
            Assert.True(secondProducer.IsAlive);
            machine.Stop();
            Assert.False(secondProducer.IsAlive);
            Assert.Null(producerField.GetValue(machine));
            machine.Stop();
            Assert.False(secondProducer.IsAlive);
            if (injectProducerFailure)
            {
                const System.Reflection.BindingFlags producerFlags = System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.NonPublic;
                var producerType = typeof(DreamcastVblankProducer);
                var cancel = (Action)producerType.GetField("_cancel", producerFlags)!.GetValue(secondProducer)!;
                var wake = (Action)producerType.GetField("_wake", producerFlags)!.GetValue(secondProducer)!;
                var expectedFailure = new InvalidOperationException(nameof(injectProducerFailure));
                machine.Start();
                using var failedProducer = new DreamcastVblankProducer(() => throw expectedFailure, cancel, wake);
                producerField.SetValue(machine, failedProducer);
                var observed = Assert.Throws<InvalidOperationException>(() => core.RunFrame());
                Assert.Same(expectedFailure, observed);
                Assert.False(failedProducer.IsAlive);
                Assert.Null(producerField.GetValue(machine));

                using var entered = new ManualResetEventSlim();
                using var release = new ManualResetEventSlim();
                var consumerFailure = new InvalidOperationException(nameof(DreamcastVblankProducer));
                using var cancelFailureProducer = new DreamcastVblankProducer(
                    () => { entered.Set(); release.Wait(); },
                    () => { release.Set(); throw consumerFailure; },
                    () => { });
                long generation = cancelFailureProducer.Request();
                Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));
                var cancellation = Assert.Throws<InvalidOperationException>(() => cancelFailureProducer.Dispose());
                Assert.Same(consumerFailure, cancellation);
                Assert.False(cancelFailureProducer.IsAlive);
                Assert.True(cancelFailureProducer.IsCompleted(generation));

                using var blockedStarted = new ManualResetEventSlim();
                using var blockedRelease = new ManualResetEventSlim();
                using var blockedProducer = new DreamcastVblankProducer(
                    () => { blockedStarted.Set(); blockedRelease.Wait(); },
                    blockedRelease.Set,
                    () => { });
                long blockedGeneration = blockedProducer.Request();
                Assert.True(blockedStarted.Wait(TimeSpan.FromSeconds(5)));
                Task drain = Task.Run(blockedProducer.Drain);
                try
                {
                    Assert.True(drain.Wait(TimeSpan.FromSeconds(5)));
                    Assert.True(blockedProducer.IsCompleted(blockedGeneration));
                }
                finally
                {
                    blockedRelease.Set();
                    drain.GetAwaiter().GetResult();
                }
                blockedProducer.Dispose();
                Assert.False(blockedProducer.IsAlive);
            }
        }, threadedRendering: true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PowerVrScanClockAndInterlaceUpdateTheFrameRate(bool useDynarec)
    {
        WithSyntheticBoot([0xAFFE, 0x0009], useDynarec, core =>
        {
            const uint frameBufferReadControl = 0xA05F8044;
            const uint scanControl = 0xA05F80D0;
            const uint scanLoad = 0xA05F80D8;
            const uint pixelClockSelect = 1u << 23;
            const uint interlace = 1u << 4;
            const int mainClock = 200_000_000;
            const int lines = 4;
            const int fullClockLineCycles = 200;
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            uint readControl = bus.ReadMemory32(frameBufferReadControl);
            uint control = bus.ReadMemory32(scanControl) & ~interlace;
            bus.WriteMemory32(scanControl, control);
            bus.WriteMemory32(scanLoad, ((lines - 1u) << 16) | 26u);
            bus.WriteMemory32(frameBufferReadControl, readControl & ~pixelClockSelect);
            Assert.Equal((double)mainClock / (lines * fullClockLineCycles * 2), core.FramesPerSecond);

            bus.WriteMemory32(frameBufferReadControl, readControl | pixelClockSelect);
            Assert.Equal((double)mainClock / (lines * fullClockLineCycles), core.FramesPerSecond);

            bus.WriteMemory32(scanControl, control | interlace);
            Assert.Equal((double)mainClock / (lines * (fullClockLineCycles / 2)), core.FramesPerSecond);
        });

        List<(int Tag, ulong Cycles, uint Interrupts)> Observe(bool threaded)
        {
            const int schedulerTimeSlice = 448;
            var samples = new List<(int, ulong, uint)>();
            WithSyntheticBoot([0xAFFE, 0x0009], useDynarec, core =>
            {
                Assert.Equal(threaded, DreamcastOptions.ThreadedRendering.Value);
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.WriteMemory32(0xA05F6930, 0);
                cpu.WriteMemory32(0xA05F80D0, cpu.ReadMemory32(0xA05F80D0) & ~(1u << 4));
                cpu.WriteMemory32(0xA05F8044, cpu.ReadMemory32(0xA05F8044) | (1u << 23));
                cpu.WriteMemory32(0xA05F80D8, (31u << 16) | 269u);
                cpu.WriteMemory32(0xA05F80C8, 4);
                cpu.WriteMemory32(0xA05F80CC, (16u << 16) | 8u);
                cpu.WriteMemory32(0xA05F6900, 0x38);
                ulong start = DreamcastBoard.Instance.Sh4.GetClockCycles();
                var timers = new List<int>();
                try
                {
                    int tag = 0;
                    foreach (int line in new[] { 4, 8, 16 })
                    foreach (int side in new[] { -1, 1 })
                    {
                        int delay = line * 2000 + side * (schedulerTimeSlice + 1);
                        int id = cpu.RegisterTimer(++tag, (number, cycles, jitter, _) =>
                        {
                            ulong elapsed = DreamcastBoard.Instance.Sh4.GetClockCycles() - start;
                            Assert.Equal((ulong)(cycles + jitter), elapsed);
                            samples.Add((number, elapsed, cpu.ReadMemory32(0xA05F6900) & 0x38));
                            return 0;
                        });
                        timers.Add(id);
                        cpu.RequestTimer(id, delay);
                    }
                    core.RunFrame();
                    Assert.Equal(6, samples.Count);
                    Assert.Equal(new uint[] { 0, 0x20, 0x20, 0x28, 0x28, 0x38 }, samples.Select(sample => sample.Item3));
                }
                finally
                {
                    foreach (int id in timers) cpu.UnregisterTimer(id);
                }
            }, threadedRendering: threaded);
            return samples;
        }

        Assert.Equal(Observe(false), Observe(true));
    }

    [Fact]
    public void AicaRtcCountsSecondsAndRequiresTheWriteLatch()
    {
        const uint high = 0xA0710000;
        const uint low = 0xA0710004;
        const uint control = 0xA0710008;
        var readings = new List<uint>(2);
        WithSyntheticBoot([0xAFFE, 0x0009], true, core =>
        {
            for (int frame = 0; frame < 180 && readings.Count < 2; frame++)
                core.RunFrame();

            Assert.Equal(new uint[] { 0x1234FFFF, 0x12350000 }, readings);
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            uint initialHigh = bus.ReadMemory32(high);
            ushort initialLow = bus.ReadMemory16(low);
            bus.WriteMemory16(high, 0);
            bus.WriteMemory16(low, 0);
            Assert.Equal(initialHigh, bus.ReadMemory32(high));
            Assert.Equal(initialLow, bus.ReadMemory16(low));

            bus.WriteMemory8(control, 1);
            bus.WriteMemory16(low, ushort.MaxValue);
            bus.WriteMemory32(high, 0xAAAA1234);
            bus.WriteMemory16(low, 0);
            Assert.Equal(0x1234u, bus.ReadMemory32(high));
            Assert.Equal(ushort.MaxValue, bus.ReadMemory16(low));
            Assert.Equal(0u, bus.ReadMemory32(control));
            Assert.Equal(0, bus.ReadMemory8(low + 1));
            bus.WriteMemory8(control + 1, 1);
            bus.WriteMemory16(low, 0);
            Assert.Equal(ushort.MaxValue, bus.ReadMemory16(low));

            int timer = bus.RegisterTimer(0, (_, _, _, _) =>
            {
                readings.Add((bus.ReadMemory32(high) << 16) | bus.ReadMemory16(low));
                return readings.Count == 1 ? 20_000 : 0;
            });
            bus.RequestTimer(timer, 199_990_000);
        });
    }

    [Fact]
    public void PowerVrSoftResetPreservesScanoutAndTileListInitLoadsWritePointers()
    {
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            const uint pvr = 0xA05F8000;
            const uint vram = 0xA5000000;
            const uint softReset = pvr + 0x08;
            const uint borderColor = pvr + 0x40;
            const uint scanStatus = pvr + 0x10C;
            const uint ispBase = pvr + 0x128;
            const uint nextObjectPointer = pvr + 0x134;
            const uint currentIspPointer = pvr + 0x138;
            const uint listInit = pvr + 0x144;
            const uint initialObjectPointer = pvr + 0x164;
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(vram, 0xAABBCCDD);
            bus.WriteMemory32(borderColor, 0x00334455);
            uint scanBefore = bus.ReadMemory32(scanStatus);
            uint resetBefore = bus.ReadMemory32(softReset);
            Assert.Equal(7u, resetBefore);

            bus.WriteMemory32(softReset, 3);
            bus.WriteMemory32(softReset, 0);
            Assert.Equal(resetBefore, bus.ReadMemory32(softReset));
            Assert.Equal(scanBefore, bus.ReadMemory32(scanStatus));
            Assert.Equal(0x00334455u, bus.ReadMemory32(borderColor));
            Assert.Equal(0xAABBCCDDu, bus.ReadMemory32(vram));

            uint objectBefore = bus.ReadMemory32(nextObjectPointer);
            uint ispBefore = bus.ReadMemory32(currentIspPointer);
            bus.WriteMemory32(ispBase, 0x00123400);
            bus.WriteMemory32(initialObjectPointer, 0x00246000);
            bus.WriteMemory32(listInit, 1);
            Assert.Equal(objectBefore, bus.ReadMemory32(nextObjectPointer));
            Assert.Equal(ispBefore, bus.ReadMemory32(currentIspPointer));
            bus.WriteMemory32(listInit, 0x80000000);
            Assert.Equal(0x00246000u, bus.ReadMemory32(nextObjectPointer));
            Assert.Equal(0x00123400u, bus.ReadMemory32(currentIspPointer));
            bus.WriteMemory32(currentIspPointer, 0x00123420);
            Assert.Equal(0x00123420u, bus.ReadMemory32(currentIspPointer));
        });
    }

    [Fact]
    public void PowerVrVramAperturesShareBothBanks()
    {
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x17FD11DBu, bus.ReadMemory32(0xA05F8000));
            bus.WriteMemory32(0xA4000000, 0x07E0F800);
            bus.WriteMemory32(0xA4000004, 0x11223344);
            bus.WriteMemory32(0xA6000010, 0xFFE0F81F);
            Assert.Equal(0x07E0F800u, bus.ReadMemory32(0xA7000000));
            Assert.Equal(0x11223344u, bus.ReadMemory32(0x05400000));
            Assert.Equal(0xFFE0F81Fu, bus.ReadMemory32(0xA5000008));
        });
    }

    [Fact]
    public void PowerVrInterlacedScanoutPublishesBothFields()
    {
        RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrFrameOutput? closedOutput = null;
        const uint framebuffer = 0xA5000000;
        const uint readControl = 0xA05F8044;
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            for (int frame = 0; frame < 4 && core.LatestVideoFrame is null; frame++)
                core.RunFrame();

            var video = Assert.IsType<VideoFrame>(core.LatestVideoFrame);
            ReadOnlySpan<byte> pixels = video.Pixels.Span;
            bool red = false;
            bool green = false;
            for (int y = 0; y < video.Height; y++)
            {
                for (int x = 0; x < video.Width; x++)
                {
                    int offset = y * video.Pitch + x * 4;
                    red |= pixels[offset + 2] >= 240 && pixels[offset + 1] < 16 && pixels[offset] < 16;
                    green |= pixels[offset + 1] >= 240 && pixels[offset + 2] < 16 && pixels[offset] < 16;
                }
            }
            Assert.True(red, "Le champ rouge est absent.");
            Assert.True(green, "Le champ vert est absent.");

            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            byte[] expected = video.Pixels.ToArray();
            byte[]? borrowed = null;
            VideoFrame? refused = null;
            core.SetBorrowedFramePresenter((ReadOnlySpan<byte> image, int width, int height,
                int pitch, long sequence, TimeSpan timestamp) =>
            {
                Assert.Equal(video.Width, width);
                Assert.Equal(video.Height, height);
                Assert.Equal(video.Pitch, pitch);
                borrowed = image.ToArray();
                return true;
            });
            try
            {
                bus.WriteMemory32(framebuffer, bus.ReadMemory32(framebuffer));
                for (int attempt = 0; attempt < 4 && borrowed is null; attempt++) core.RunFrame();
                Assert.Equal(expected, borrowed);
                Assert.Null(core.LatestVideoFrame);
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.NonPublic;
                object output = typeof(ManagedCore).GetField("_dreamcastVideo", flags)!.GetValue(core)!;
                var bufferField = output.GetType().GetField("_borrowedPixels", flags)!;
                byte[] reusedBuffer = Assert.IsType<byte[]>(bufferField.GetValue(output));

                core.SetBorrowedFramePresenter((ReadOnlySpan<byte> image, int width, int height,
                    int pitch, long sequence, TimeSpan timestamp) => false);
                bus.WriteMemory32(framebuffer, bus.ReadMemory32(framebuffer));
                for (int attempt = 0; attempt < 4 && core.LatestVideoFrame is null; attempt++) core.RunFrame();
                refused = Assert.IsType<VideoFrame>(core.LatestVideoFrame);
                Assert.Equal(expected, refused.Pixels.ToArray());
                Assert.Same(reusedBuffer, bufferField.GetValue(output));
                Assert.True(System.Runtime.InteropServices.MemoryMarshal.TryGetArray(refused.Pixels, out var owned));
                Assert.NotSame(reusedBuffer, owned.Array);
            }
            finally { core.SetBorrowedFramePresenter(null); }
            bus.WriteMemory32(0xA05F8040, 0x00123456);
            bus.WriteMemory32(0xA05F80E8, 8);
            bus.WriteMemory32(framebuffer + 4, 0);
            for (int frame = 0; frame < 4 && core.LatestVideoFrame?.Sequence == refused!.Sequence; frame++)
                core.RunFrame();

            var blanked = Assert.IsType<VideoFrame>(core.LatestVideoFrame);
            Assert.NotEqual(video.Sequence, blanked.Sequence);
            int center = (blanked.Height / 2) * blanked.Pitch + (blanked.Width / 2) * sizeof(uint);
            Assert.Equal(0x00123456u, BinaryPrimitives.ReadUInt32LittleEndian(blanked.Pixels.Span[center..]) & 0x00FFFFFFu);
            foreach (int corner in new[] { 0, (blanked.Width - 1) * 4,
                (blanked.Height - 1) * blanked.Pitch, (blanked.Height - 1) * blanked.Pitch + (blanked.Width - 1) * 4 })
                Assert.Equal(0x00123456u, BinaryPrimitives.ReadUInt32LittleEndian(blanked.Pixels.Span[corner..]) & 0x00FFFFFFu);
            Assert.Equal(expected, refused!.Pixels.ToArray());
            byte[] expectedDeferred = blanked.Pixels.ToArray();
            int deferredCalls = 0;
            core.SetBorrowedFramePresenter((ReadOnlySpan<byte> image, int width, int height,
                int pitch, long sequence, TimeSpan timestamp) =>
            {
                deferredCalls++;
                Assert.Equal(expectedDeferred, image.ToArray());
                return false;
            }, allowDeferred: static () => true);
            try
            {
                core.RunFrame();
                Assert.Equal(0, deferredCalls);
                Assert.Null(core.LatestVideoFrame);
                var submitted = Assert.IsType<AudioChunk>(core.LatestAudioChunk);
                var timeout = Stopwatch.StartNew();
                while (deferredCalls == 0 && timeout.Elapsed < TimeSpan.FromSeconds(5)) core.RunFrame();
                Assert.Equal(1, deferredCalls);
                var deferredFallback = Assert.IsType<VideoFrame>(core.LatestVideoFrame);
                Assert.Equal(submitted.Sequence, deferredFallback.Sequence);
                Assert.Equal(submitted.Timestamp, deferredFallback.Timestamp);
                Assert.Equal(expectedDeferred, deferredFallback.Pixels.ToArray());

                core.SetBorrowedFramePresenter((ReadOnlySpan<byte> image, int width, int height,
                    int pitch, long sequence, TimeSpan timestamp) =>
                {
                    deferredCalls++;
                    return true;
                }, allowDeferred: static () => true);
                timeout.Restart();
                while (deferredCalls == 1 && timeout.Elapsed < TimeSpan.FromSeconds(5)) core.RunFrame();
                Assert.True(deferredCalls > 1);
                Assert.Equal(expectedDeferred, deferredFallback.Pixels.ToArray());
            }
            finally { core.SetBorrowedFramePresenter(null); }
            core.RunFrame();
            var current = Assert.IsType<VideoFrame>(core.LatestVideoFrame);
            const System.Reflection.BindingFlags readbackFlags = System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            object outputOwner = typeof(ManagedCore).GetField("_dreamcastVideo", readbackFlags)!.GetValue(core)!;
            closedOutput = (RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrFrameOutput)
                outputOwner.GetType().GetField("_output", readbackFlags)!.GetValue(outputOwner)!;
            object renderer = typeof(RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrFrameOutput).Assembly
                .GetType("RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrRenderer")!
                .GetField("Backend", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!.GetValue(null)!;
            var rendererType = renderer.GetType();
            var enqueue = rendererType.GetMethod("EnqueueFrameReadback", readbackFlags)!;
            var read = rendererType.GetMethod("ReadQueuedVideoFrame", readbackFlags)!;
            var invalidate = rendererType.GetMethod("InvalidateFrameReadbacks", readbackFlags)!;
            var widthField = rendererType.GetField("Width", readbackFlags)!;
            var heightField = rendererType.GetField("Height", readbackFlags)!;
            uint oldWidth = (uint)widthField.GetValue(renderer)!;
            uint oldHeight = (uint)heightField.GetValue(renderer)!;
            object texture = rendererType.GetField("FbTex", readbackFlags)!.GetValue(renderer)!;
            var description = (Vortice.Direct3D11.Texture2DDescription)texture.GetType().GetProperty("Description")!.GetValue(texture)!;
            Assert.Equal(1u, description.SampleDescription.Count);
            try
            {
                invalidate.Invoke(renderer, null);
                Assert.True((bool)enqueue.Invoke(renderer, [9001L, TimeSpan.FromSeconds(1)])!);
                widthField.SetValue(renderer, checked(oldWidth * 2));
                heightField.SetValue(renderer, checked(oldHeight * 2));
                Assert.True((bool)enqueue.Invoke(renderer, [9002L, TimeSpan.FromSeconds(2)])!);
                Assert.False((bool)enqueue.Invoke(renderer, [9003L, TimeSpan.FromSeconds(3)])!);
                object?[] firstArgs = [0, 0, 0L, TimeSpan.Zero, null, true];
                var firstPixels = Assert.IsType<byte[]>(read.Invoke(renderer, firstArgs));
                Assert.Equal(current.Width, firstArgs[0]);
                Assert.Equal(current.Height, firstArgs[1]);
                Assert.Equal(9001L, firstArgs[2]);
                Assert.Equal(TimeSpan.FromSeconds(1), firstArgs[3]);
                Assert.Equal(current.Pixels.ToArray(), firstPixels);
                object?[] secondArgs = [0, 0, 0L, TimeSpan.Zero, null, true];
                var secondPixels = Assert.IsType<byte[]>(read.Invoke(renderer, secondArgs));
                Assert.Equal(current.Width * 2, secondArgs[0]);
                Assert.Equal(current.Height * 2, secondArgs[1]);
                Assert.Equal(9002L, secondArgs[2]);
                Assert.Equal(TimeSpan.FromSeconds(2), secondArgs[3]);
                Assert.Equal(checked(current.Width * current.Height * 16), secondPixels.Length);
                Assert.Equal(0x00123456u, BinaryPrimitives.ReadUInt32LittleEndian(secondPixels) & 0x00FFFFFFu);
                Assert.True((bool)enqueue.Invoke(renderer, [9004L, TimeSpan.FromSeconds(4)])!);
                Assert.True((bool)enqueue.Invoke(renderer, [9005L, TimeSpan.FromSeconds(5)])!);
                var status = closedOutput.ReadQueuedVideoFrame(9006, TimeSpan.FromSeconds(6),
                    out var completedPixels, out _, out _, out long completedSequence, out var completedTimestamp);
                Assert.True((status & ReadbackStatus.RequestAccepted) != 0);
                Assert.True((status & ReadbackStatus.FrameReady) != 0);
                Assert.False((status & ReadbackStatus.RequestRejected) != 0);
                Assert.NotNull(completedPixels);
                Assert.Equal(9004L, completedSequence);
                Assert.Equal(TimeSpan.FromSeconds(4), completedTimestamp);
                foreach (long queuedSequence in new[] { 9005L, 9006L })
                {
                    object?[] args = [0, 0, 0L, TimeSpan.Zero, null, true];
                    Assert.IsType<byte[]>(read.Invoke(renderer, args));
                    Assert.Equal(queuedSequence, args[2]);
                    Assert.Equal(TimeSpan.FromSeconds(queuedSequence - 9000), args[3]);
                }
                var rendered = rendererType.GetField("FrameRenderedOnce", readbackFlags)!;
                object wasRendered = rendered.GetValue(renderer)!;
                long rejected = closedOutput.RejectedReadbackRequests;
                try
                {
                    rendered.SetValue(renderer, false);
                    Assert.Equal(ReadbackStatus.RequestRejected,
                        closedOutput.ReadQueuedVideoFrame(9007, TimeSpan.FromSeconds(7),
                            out var refusedPixels, out _, out _, out _, out _));
                    Assert.Null(refusedPixels);
                    Assert.Equal(rejected + 1, closedOutput.RejectedReadbackRequests);
                }
                finally { rendered.SetValue(renderer, wasRendered); }
            }
            finally
            {
                widthField.SetValue(renderer, oldWidth);
                heightField.SetValue(renderer, oldHeight);
                invalidate.Invoke(renderer, null);
            }
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(readControl, 5);
            bus.WriteMemory32(0xA05F8050, 0);
            bus.WriteMemory32(0xA05F8054, 4);
            bus.WriteMemory32(0xA05F805C, (2u << 20) | (1u << 10));
            bus.WriteMemory32(0xA05F80D0, 0x10);
            bus.WriteMemory32(0xA05F80E8, 0);
            bus.WriteMemory32(framebuffer, 0xF800F800);
            bus.WriteMemory32(framebuffer + 4, 0x07E007E0);
            bus.WriteMemory32(framebuffer + 8, 0xF800F800);
            bus.WriteMemory32(framebuffer + 12, 0x07E007E0);
        }, verifyVideoSubscribers: (core, machine) =>
        {
            byte[] expected = Assert.IsType<VideoFrame>(core.LatestVideoFrame).Pixels.ToArray();
            int calls = 0;
            EventHandler<VideoFrame> presentation = (_, _) => { };
            EventHandler<VideoFrame> observer = (_, _) => { };
            var video = machine.Video;
            Task? subscriptionChange = null;
            bool subscriptionChangedDuringCallback = false;
            video.FrameReady += presentation;
            try
            {
                Assert.True(video.TrySetBorrowedFramePresenter((ReadOnlySpan<byte> pixels, int width,
                    int height, int pitch, long sequence, TimeSpan timestamp) =>
                {
                    Assert.Equal(expected, pixels.ToArray());
                    if (calls == 0)
                    {
                        subscriptionChange = Task.Run(() =>
                        {
                            video.FrameReady += observer;
                            video.FrameReady -= observer;
                        });
                        subscriptionChangedDuringCallback = subscriptionChange.Wait(TimeSpan.FromSeconds(5));
                    }
                    calls++;
                    return true;
                }, presentation));
                void RequestScanout()
                {
                    var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    bus.WriteMemory32(framebuffer, bus.ReadMemory32(framebuffer));
                    core.RunFrame();
                }
                for (int attempt = 0; attempt < 4 && calls == 0; attempt++) RequestScanout();
                Assert.True(calls > 0);
                Assert.True(subscriptionChangedDuringCallback);
                Assert.Null(video.LatestFrame);
                int beforeObserver = calls;
                video.FrameReady += observer;
                try
                {
                    for (int attempt = 0; attempt < 4 && video.LatestFrame is null; attempt++) RequestScanout();
                    Assert.Equal(beforeObserver, calls);
                    Assert.Equal(expected, Assert.IsType<VideoFrame>(video.LatestFrame).Pixels.ToArray());
                }
                finally { video.FrameReady -= observer; }
                for (int attempt = 0; attempt < 4 && calls == beforeObserver; attempt++) RequestScanout();
                Assert.True(calls > beforeObserver);
                Assert.Null(video.LatestFrame);
            }
            finally
            {
                try { subscriptionChange?.GetAwaiter().GetResult(); }
                finally
                {
                    try { video.TrySetBorrowedFramePresenter(null); }
                    finally { video.FrameReady -= presentation; }
                }
            }
            int declinedOffers = 0;
            var declinedGenerations = new HashSet<long>();
            for (int attempt = 0; attempt < 4; attempt++)
                Assert.False(closedOutput!.TryPresentSharedD3D11Frame(offer =>
                {
                    Assert.NotEqual(0, offer.SharedHandle);
                    Assert.True(offer.Generation > 0);
                    declinedGenerations.Add(offer.Generation);
                    declinedOffers++;
                    return false;
                }));
            Assert.True(declinedOffers > 0);
            Assert.NotNull(closedOutput!.ReadVideoFrame(out _, out _));
            Assert.False(closedOutput.TryPresentSharedD3D11Frame(offer =>
            {
                Assert.Contains(offer.Generation, declinedGenerations);
                return false;
            }));
            Assert.Equal(ReadbackStatus.RequestAccepted,
                closedOutput!.ReadQueuedVideoFrame(9999, TimeSpan.FromSeconds(9),
                    out var pending, out _, out _, out _, out _));
            Assert.Null(pending);
        }, afterDispose: () =>
        {
            Assert.NotNull(closedOutput);
            Assert.Equal(ReadbackStatus.Unsupported,
                closedOutput.ReadQueuedVideoFrame(10000, TimeSpan.FromSeconds(10),
                    out _, out _, out _, out _, out _));
            Assert.False(closedOutput.TryReadQueuedVideoFrame(10000, TimeSpan.FromSeconds(10),
                out var pixels, out _, out _, out _, out _));
            Assert.Null(pixels);
            Assert.Null(closedOutput.ReadVideoFrame(out _, out _));
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PrefetchTransfersBothStoreQueuesViaQacr(bool useDynarec) =>
        VerifyStoreQueues(useDynarec, translated: false);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PrefetchTransfersBothStoreQueuesViaMmu(bool useDynarec) =>
        VerifyStoreQueues(useDynarec, translated: true);

    private static void VerifyStoreQueues(bool useDynarec, bool translated)
    {
        uint firstRam = translated ? 0xAC001100u : 0xAC000100u;
        uint secondRam = translated ? 0xAC001420u : 0xAC000420u;
        ushort[] program =
        [
            0xD107, 0xD208, 0xE334, 0x2132, 0x0009, 0x0183, 0x6542,
            0xF09D, 0xF18D, 0xF3FD, 0xF20A, 0x0009, 0x0283, 0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0xA000001Au, cpu.ProgramCounter);
            Assert.Equal(0u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(0u, cpu.Registers[5]);
            for (uint word = 0; word < 8; word++)
                Assert.Equal(word == 3 ? 0x34u : 0x12340000 + word, cpu.ReadMemory32(firstRam + word * 4));
            Assert.Equal(0x3F800000u, cpu.ReadMemory32(secondRam));
            Assert.Equal(0u, cpu.ReadMemory32(secondRam + 4));
            for (uint word = 2; word < 8; word++)
                Assert.Equal(0x56780000 + word, cpu.ReadMemory32(secondRam + word * 4));
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), 0xE000010C);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(36), 0xE1000420);
        }, () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(0xFF000038, 0xFFFF000D);
            cpu.WriteMemory32(0xFF00003C, 0x0C);
            Assert.Equal(0x0Cu, cpu.ReadMemory32(0xFF000038));
            Assert.Equal(0x0Cu, cpu.ReadMemory32(0xFF00003C));
            if (translated)
            {
                EnableSyntheticMmu();
                cpu.WriteMemory32(0xF6000000, 0xE0000100);
                cpu.WriteMemory32(0xF7000000, 0x0C001174);
                cpu.WriteMemory32(0xF6000100, 0xE1000100);
                cpu.WriteMemory32(0xF7000100, 0x0D001174);
            }
            cpu.Registers[4] = secondRam;
            for (uint word = 0; word < 8; word++)
            {
                cpu.WriteMemory32(0xE0000000 + word * 4, 0x12340000 + word);
                cpu.WriteMemory32(0xE0000020 + word * 4, 0x56780000 + word);
            }
        });
    }

    [Fact]
    public void PrefetchInvalidatesDynarecBlockOverwrittenThroughRamMirror()
    {
        const uint ram = 0x8C002000;
        const uint storeQueue = 0xE1002000;
        const uint writebackEntry = 0xA0000010;
        const uint originalInstructions = 0xAFFDE001;
        const uint replacementInstructions = 0xAFFDE002;
        WithSyntheticBoot([0xD101, 0x412B, 0x0009], true, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(1u, cpu.Registers[0]);
            Assert.Equal(originalInstructions, cpu.ReadMemory32(ram));

            cpu.WriteMemory32(storeQueue, replacementInstructions);
            cpu.WriteMemory32(storeQueue + 4, 0x00090009);
            cpu.Registers[2] = storeQueue;
            cpu.ProgramCounter = writebackEntry;
            core.RunFrame();

            Assert.Equal(replacementInstructions, cpu.ReadMemory32(ram));
            Assert.Equal(2u, cpu.Registers[0]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), ram);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(16), 0x0283);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(18), 0xAFF5);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(20), 0x0009);
        }, () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(0xFF000038, 0x0C);
            cpu.WriteMemory32(ram, originalInstructions);
            cpu.WriteMemory16(ram + 4, 0x0009);
        });
    }

    [Fact]
    public void DynarecExecutesCodeChangedThroughAnotherRamMirror()
    {
        const uint code = 0x8C010000;
        const uint mirror = 0xAD010000;
        const uint physicalCode = 0x0C010000;
        WithSyntheticBoot([0xD101, 0x412B, 0x0009], true, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(3u, cpu.Registers[0]);
            object? original = FindCompiledBlock(physicalCode);
            Assert.NotNull(original);

            cpu.WriteMemory8(mirror + 0x80, 42);
            core.RunFrame();
            Assert.Equal(42, cpu.ReadMemory8(code + 0x80));
            Assert.Equal(3u, cpu.Registers[0]);
            object? recompiled = FindCompiledBlock(physicalCode);
            Assert.NotNull(recompiled);
            Assert.NotSame(original, recompiled);

            cpu.WriteMemory8(mirror + 0x80, 43);
            core.RunFrame();
            Assert.Equal(43, cpu.ReadMemory8(code + 0x80));
            Assert.Equal(3u, cpu.Registers[0]);
            Assert.Same(recompiled, FindCompiledBlock(physicalCode));

            cpu.WriteMemory8(mirror, 9);
            core.RunFrame();
            Assert.Equal((ushort)0xE009, cpu.ReadMemory16(code));
            Assert.Equal(11u, cpu.Registers[0]);
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), code), () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(code, 0x7002E001);
            cpu.WriteMemory32(code + 4, 0x0009AFFC);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TrapSavesStateAndReturnExecutesDelaySlotUsingRestoredBank(bool useDynarec)
    {
        const uint stack = 0xAC003000;
        const uint returnAddress = 0xA000000E;
        ushort[] program =
        [
            0xD107, 0xD208, 0x412E, 0x420E, 0xE005, 0xDF07, 0xC32A, 0x6D03,
            0x0E02, 0x0C82, 0xAFFE, 0x0009
        ];
        ushort[] handler =
        [
            0x0832, 0x0942, 0x0A3A, 0x4F33, 0x4F43, 0x4F32, 0x484E, 0x493E,
            0x7F04, 0x4F47, 0x4F37, 0x0B02, 0x002B, 0x7001
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0xA8u, cpu.ReadMemory32(0xFF000020));
            Assert.Equal(0x160u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(0x40000000u, cpu.ReadMemory32(stack - 4));
            Assert.Equal(returnAddress, cpu.ReadMemory32(stack - 8));
            Assert.Equal(stack, cpu.ReadMemory32(stack - 12));
            Assert.Equal(0x40000000u, cpu.Registers[8]);
            Assert.Equal(returnAddress, cpu.Registers[9]);
            Assert.Equal(stack, cpu.Registers[10]);
            Assert.Equal(0x70000000u, cpu.Registers[11]);
            Assert.Equal(stack, cpu.Registers[15]);
            Assert.Equal(6u, cpu.Registers[0]);
            Assert.Equal(6u, cpu.Registers[13]);
            Assert.Equal(0u, cpu.Registers[12]);
            Assert.Equal(0x40000000u, cpu.Registers[14]);
            Assert.Equal(0xA0000014u, cpu.ProgramCounter);
        }, rom =>
        {
            for (int i = 0; i < handler.Length; i++)
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100 + i * 2), handler[i]);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x20), 0xA0000000);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x24), 0x40000000);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x28), stack);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReturnFromExceptionDeliversPendingInterruptAfterItsSlot(bool useDynarec)
    {
        const uint entry = 0xA0000000;
        const uint returnAddress = entry + 4;
        const int interruptVector = 0x600;
        WithSyntheticBoot([0x002B, 0xE02A, 0xE063, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x320u, cpu.ReadMemory32(0xFF000028));
            Assert.Equal(returnAddress, cpu.Spc);
            Assert.Equal(returnAddress, cpu.Registers[10]);
            Assert.Equal(42u, cpu.Registers[8]);
        }, rom =>
        {
            ushort[] handler = [0x0882, 0x0A42, 0xAFFE, 0x0009];
            for (int i = 0; i < handler.Length; i++)
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(interruptVector + i * 2), handler[i]);
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.SetBootStatus(0x700000F0, false, 0x00040001);
            cpu.Vbr = entry;
            cpu.Spc = returnAddress;
            cpu.Ssr = 0x40000000;
            cpu.WriteMemory32(0xA05F6930, 1u << 14);
            RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.Holly.RaiseGdRomDmaInterrupt();
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReturnFromExceptionFetchesSlotAsSupervisorAndLoadsUserData(bool useDynarec)
    {
        const uint userPage = 0x00400000;
        const uint physicalPage = 0x0C002000;
        const uint ram = 0xAC002000;
        const uint data = 0x12345678;
        WithSyntheticBoot([0x002B, 0x6082], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(userPage, cpu.ProgramCounter);
            Assert.Equal(data, cpu.Registers[0]);
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory16(ram, 0xAFFE);
            cpu.WriteMemory16(ram + 2, 0x0009);
            cpu.WriteMemory32(ram + 16, data);
            EnableSyntheticMmu();
            cpu.WriteMemory32(0xF6000000, userPage | 0x100u);
            cpu.WriteMemory32(0xF7000000, physicalPage | 0x170u);
            cpu.Registers[8] = userPage + 16;
            cpu.Spc = userPage;
            cpu.Ssr = 0;
        });
    }

    [Theory]
    [InlineData(false, 0x05060704u, 1)]
    [InlineData(false, 0x05060308u, 1)]
    [InlineData(false, 0x05020708u, 1)]
    [InlineData(false, 0x01060708u, 1)]
    [InlineData(false, 0x04030201u, 0)]
    [InlineData(true, 0x05060704u, 1)]
    [InlineData(true, 0x05060308u, 1)]
    [InlineData(true, 0x05020708u, 1)]
    [InlineData(true, 0x01060708u, 1)]
    [InlineData(true, 0x04030201u, 0)]
    public void Sh4CmpStrComparesCorrespondingBytesAndOverwritesT(bool useDynarec, uint operand, int expected)
    {
        const uint left = 0x01020304;
        WithSyntheticBoot([0xD103, 0xD204, 0x0018, 0x212C, 0xE400, 0x0329, 0xAFFE, 0x0009],
            useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal((uint)expected, cpu.Registers[3]);
                Assert.Equal(left, cpu.Registers[1]);
                Assert.Equal(operand, cpu.Registers[2]);
            }, rom =>
            {
                BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(16), left);
                BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(20), operand);
            });
    }

    [Theory]
    [InlineData(false, 123456, 123)]
    [InlineData(true, 0xFFFE0001, 0xFFFF)]
    [InlineData(true, 17, 19)]
    public void IntegerDivideSequenceAndLongProductsMatchTheSh4(bool useDynarec, uint dividend, uint divisor)
    {
        ushort[] program =
        [
            0xD01F, 0xD120, 0x4028, 0x0019, // Load divisor and dividend, SHLL16 R0, DIV0U
            .. Enumerable.Repeat((ushort)0x3104, 16), // DIV1 R0,R1
            0x4124, 0x611D, // ROTCL and EXTU.W R1
            0xE2FD, 0xE707, // R2 = -3, R7 = 7
            0x327D, 0x030A, 0x041A, // DMULS.L R7,R2, STS MACH,R3, STS MACL,R4
            0x3275, 0x050A, 0x061A, // DMULU.L R7,R2, STS MACH,R5, STS MACL,R6
            0x327D, 0x2277, 0x0802, 0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(dividend / divisor, cpu.Registers[1]);
            Assert.Equal(0xFFFFFFFFu, cpu.Registers[3]);
            Assert.Equal(0xFFFFFFEBu, cpu.Registers[4]);
            Assert.Equal(6u, cpu.Registers[5]);
            Assert.Equal(0xFFFFFFEBu, cpu.Registers[6]);
            Assert.Equal(0x101u, cpu.Registers[8] & 0x301u);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x80), divisor);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x84), dividend);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DivisionStepsExposePartialRemaindersAndStatus(bool useDynarec)
    {
        foreach (bool signed in new[] { false, true })
        {
            ushort initialize = signed ? (ushort)0x2897 : (ushort)0x0019;
            uint divisor = signed ? 0xFFFFFFFDu : 3u;
            WithSyntheticBoot([initialize, 0x0002, 0x3894, 0x6183, 0x0202,
                0x3894, 0x6383, 0x0402, 0x3894, 0x6583, 0x0602, 0xAFFE, 0x0009], useDynarec, _ =>
            {
                Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
                uint[] status = [registers[0] & 0x301, registers[2] & 0x301,
                    registers[4] & 0x301, registers[6] & 0x301];
                uint[] partial = [registers[1], registers[3], registers[5]];
                Assert.Equal(signed ? new uint[] { 0x201, 0x200, 0x301, 0x301 }
                    : new uint[] { 0, 0x100, 1, 1 }, status);
                Assert.Equal(signed ? new uint[] { 0, 0xFFFFFFFD, 0xFFFFFFFE }
                    : new uint[] { uint.MaxValue, 1, 0 }, partial);
                Assert.Equal(divisor, registers[9]);
            }, beforeFrame: () =>
            {
                Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
                registers[8] = 1;
                registers[9] = divisor;
            });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IntegerProductsDistinguishWordSignAndPreserveMach(bool useDynarec)
    {
        ushort[] program =
        [
            0x4A0A, 0x0018, // LDS R10,MACH and SETT.
            0x0897, 0x001A, 0x010A, 0x0229,
            0x289F, 0x031A, 0x040A, 0x0529,
            0x289E, 0x061A, 0x070A, 0x0B29, 0xAFFE, 0x0009
        ];
        const uint high = 0x13572468;
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
            Assert.Equal(new uint[] { 0x369EFFFA, high, 1, 0xFFFFFFFA, high, 1, 0x2FFFA, high },
                registers[..8].ToArray());
            Assert.Equal(0x1234FFFEu, registers[8]);
            Assert.Equal(3u, registers[9]);
            Assert.Equal(1u, registers[11]);
        }, beforeFrame: () =>
        {
            Span<uint> registers = DreamcastBoard.Instance.Sh4.FirmwareContext.Registers;
            registers[8] = 0x1234FFFE;
            registers[9] = 3;
            registers[10] = high;
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FloatingTransfersPreserveWordsAndSelectTheAlternateRegisterBank(bool useDynarec)
    {
        const uint source = 0x8C002004;
        const uint destination = 0x8C002020;
        ushort[] program =
        [
            0xD10B, 0xD20C, 0x066A, 0xF019, 0xF3FD, 0xF319,
            0xF23A, 0xFBFD, 0xF21D, 0x045A, 0xF31D, 0x055A,
            0xFBFD, 0xF01D, 0x075A, 0x086A, 0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x00040001u, cpu.Registers[6]);
            Assert.Equal(source + 12, cpu.Registers[1]);
            Assert.Equal(0x12345678u, cpu.ReadMemory32(destination));
            Assert.Equal(0x400ABCDEu, cpu.ReadMemory32(destination + 4));
            Assert.Equal(0x12345678u, cpu.Registers[4]);
            Assert.Equal(0x400ABCDEu, cpu.Registers[5]);
            Assert.Equal(0x3F800000u, cpu.Registers[7]);
            Assert.Equal(0x00140001u, cpu.Registers[8]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(48), source);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(52), destination);
        }, () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(source, 0x3F800000);
            cpu.WriteMemory32(source + 4, 0x12345678);
            cpu.WriteMemory32(source + 8, 0x400ABCDE);
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void FloatingArithmeticFollowsFpscrPrecision(bool useDynarec, bool wide)
    {
        const uint source = 0x8C002000;
        uint fpscr = wide ? 0x000C0001u : 0x00040001u;
        ushort[] program =
        [
            0xD117, 0xD218, 0x426A, 0xF019, 0xF119, 0xF219, 0xF319,
            0xF020, 0xF021, 0xF022, 0xF023, 0xF023,
            0xF01D, 0x045A, 0xF11D, 0x055A, 0x066A, 0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(wide ? 0x3FD55555u : 0x3EAAAAAAu, cpu.Registers[4]);
            Assert.Equal(wide ? 0x55555555u : 0u, cpu.Registers[5]);
            const uint inexactCauseAndFlag = (1u << 12) | (1u << 2);
            Assert.Equal(fpscr | inexactCauseAndFlag, cpu.Registers[6]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(96), source);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(100), fpscr);
        }, () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(source, wide ? 0x3FF00000u : 0x3F800000u);
            cpu.WriteMemory32(source + 8, wide ? 0x40080000u : 0x40400000u);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FloatingGeometryUsesTheOppositeBankForTheMatrix(bool useDynarec)
    {
        const uint source = 0x8C002000;
        ushort[] program =
        [
            0xD117, 0xFBFD, // MOV.L @(23,PC),R1, FRCHG
            0xF019, 0xF119, 0xF219, 0xF319, 0xF419, 0xF519, 0xF619, 0xF719,
            0xF819, 0xF919, 0xFA19, 0xFB19, 0xFC19, 0xFD19, 0xFE19, 0xFF19,
            0xFBFD, 0xF019, 0xF119, 0xF219, 0xF319,
            0xF1FD, // FTRV XMTRX,FV0
            0xF01D, 0x045A, 0xF11D, 0x055A, 0xF21D, 0x065A, 0xF31D, 0x075A,
            0xF0ED, // FIPR FV0,FV0
            0xF31D, 0x085A, 0x096A, 0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(6f, BitConverter.UInt32BitsToSingle(cpu.Registers[4]));
            Assert.Equal(8f, BitConverter.UInt32BitsToSingle(cpu.Registers[5]));
            Assert.Equal(12f, BitConverter.UInt32BitsToSingle(cpu.Registers[6]));
            Assert.Equal(1f, BitConverter.UInt32BitsToSingle(cpu.Registers[7]));
            Assert.Equal(245f, BitConverter.UInt32BitsToSingle(cpu.Registers[8]));
            Assert.Equal(0x00041005u, cpu.Registers[9]);
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(96), source), () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            float[] operands = [1, 2, 0, 0, 0, 3, 0, 0, 0, 0, 4, 0, 5, 0, 0, 1, 1, 2, 3, 1];
            for (int i = 0; i < operands.Length; i++)
                cpu.WriteMemory32(source + (uint)i * 4, BitConverter.SingleToUInt32Bits(operands[i]));
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void InnerProductPreservesAliasedOperandsAndPublishesVectorStatus(bool useDynarec, bool alias)
    {
        foreach (var (first, last, expected, cause, enable) in new (uint, uint, uint, uint, uint)[]
        {
            (0x3f800000, 0x3f800000, 0x40800000, 0x1004, 0),
            (0x3f800000, 0x3f800000, 0x40800000, 0x1004, 0x800),
            (0x7fbfffff, 0x3f800000, 0x7fbfffff, 0, 0),
            (0x7fc00000, 0x3f800000, 0x7fbfffff, 0x10040, 0)
        })
        {
            WithSyntheticBoot([0xd117, 0xf019, 0xf119, 0xf219, 0xf319,
                0xf419, 0xf519, 0xf619, 0xf719, alias ? (ushort)0xf0ed : (ushort)0xf1ed,
                0xf31d, 0x085a, 0x096a, 0xaffe, 0x0009], useDynarec, _ =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    Assert.Equal(expected, cpu.Registers[8]);
                    Assert.Equal(enable | cause | 0x20u, cpu.Registers[9]);
                }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(96), 0x8c002000), () =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    cpu.SetBootStatus(0x600000f0, true, enable | 0x8020u);
                    for (int i = 0; i < 8; i++)
                        cpu.WriteMemory32(0x8c002000 + (uint)i * 4,
                            i == 0 ? first : i == 3 ? last : 0x3f800000);
                });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VectorTransformEnabledInvalidTrapsBeforeAllDestinations(bool useDynarec)
    {
        ushort[] program = [0xd117, 0xfbfd, 0xf019, 0xf119, 0xf219, 0xf319,
            0xf419, 0xf519, 0xf619, 0xf719, 0xf819, 0xf919, 0xfa19, 0xfb19,
            0xfc19, 0xfd19, 0xfe19, 0xff19, 0xfbfd, 0xf019, 0xf119, 0xf219,
            0xf319, 0xf1fd, 0xe701, 0xaffe, 0x0009];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x120u, cpu.ReadMemory32(0xff000024));
            Assert.Equal(0xa000002eu, cpu.Spc);
            Assert.Equal(0x3f800000u, cpu.Registers[8]);
            Assert.Equal(0x40000000u, cpu.Registers[9]);
            Assert.Equal(0x40400000u, cpu.Registers[10]);
            Assert.Equal(0x3f800000u, cpu.Registers[11]);
            Assert.Equal(0x41804u, cpu.Registers[12]);
            Assert.Equal(0u, cpu.Registers[7]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(96), 0x8c002000);
            ushort[] handler = [0xf01d, 0x085a, 0xf11d, 0x095a, 0xf21d, 0x0a5a,
                0xf31d, 0x0b5a, 0x0c6a, 0xaffe, 0x0009];
            for (int i = 0; i < handler.Length; i++)
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100 + i * 2), handler[i]);
        }, () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.SetBootStatus(0x600000f0, true, 0x40800);
            cpu.Vbr = 0xa0000000;
            float[] values = [1, 2, 0, 0, 0, 3, 0, 0, 0, 0, 4, 0, 5, 0, 0, 1, 1, 2, 3, 1];
            for (int i = 0; i < values.Length; i++)
                cpu.WriteMemory32(0x8c002000 + (uint)i * 4, BitConverter.SingleToUInt32Bits(values[i]));
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4FscaUsesTheLowWordOfFpul(bool useDynarec)
    {
        foreach (uint mode in new uint[] { 0, 0x100000, 0x200000, 0x300000 })
        {
            uint fpscr = 0x00040001 | mode;
            WithSyntheticBoot(
                [0x485A, 0xFEFD, 0xFE1D, 0x035A, 0xFF1D, 0x045A,
                 0x495A, 0xFEFD, 0xFE1D, 0x065A, 0xFF1D, 0x075A, 0x056A, 0xAFFE, 0x0009],
                useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(0xBF800000u, cpu.Registers[3]);
                Assert.Equal(0u, cpu.Registers[4]);
                Assert.Equal(0xBF800000u, cpu.Registers[6]);
                Assert.Equal(0u, cpu.Registers[7]);
                Assert.Equal(fpscr, cpu.Registers[5]);
            }, beforeFrame: () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.SetBootStatus(0x600000F0, false, fpscr);
                cpu.Registers[8] = 0xABCDC000;
                cpu.Registers[9] = 0x1234C000;
            });
        }
    }

    [Theory]
    [InlineData(false, 0x00040000u, 0x3F812345u, 0x3F7EDEA8u)]
    [InlineData(true, 0x00040000u, 0x3F812345u, 0x3F7EDEA8u)]
    [InlineData(false, 0x00040001u, 0x40345678u, 0x3F188182u)]
    [InlineData(true, 0x00040001u, 0x40345678u, 0x3F188182u)]
    [InlineData(false, 0x00040000u, 0x80000000u, 0xFF800000u)]
    [InlineData(true, 0x00040000u, 0x80000000u, 0xFF800000u)]
    [InlineData(false, 0x00040080u, 0x7F800000u, 0u)]
    [InlineData(true, 0x00040080u, 0x7F800000u, 0u)]
    public void Sh4FsrraCalculatesTheReciprocalSquareRoot(bool useDynarec, uint fpscr, uint input, uint expected)
    {
        WithSyntheticBoot(
            [0xD105, 0xD206, 0x416A, 0x425A, 0xFB0D, 0xE000, 0xFB7D, 0xFB1D, 0x035A, 0x046A, 0xAFFE, 0x0009],
            useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(expected, cpu.Registers[3]);
                uint magnitude = input & 0x7fffffffu;
                uint status = magnitude == 0 ? 0x8020u : magnitude < 0x7f800000u ? 0x1004u : 0u;
                Assert.Equal(fpscr | status, cpu.Registers[4]);
                Assert.Equal(0u, cpu.ReadMemory32(0xFF000024));
                Assert.Equal(0xA0000014u, cpu.ProgramCounter);
            }, rom =>
            {
                BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(24), fpscr);
                BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(28), input);
            });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FloatingSquareRootAndMultiplyAccumulate(bool useDynarec)
    {
        const uint source = 0x8C002000;
        ushort[] program =
        [
            0xD117, 0xD218, 0x426A, 0xF419, 0xF519, 0xF46D,
            0xF41D, 0x065A, 0xF51D, 0x075A, 0x086A,
            0xE301, 0x436A, 0xF019, 0xF119, 0xF219,
            0xF21E, 0xF21D, 0x095A, 0x0A6A, 0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x3FF6A09Eu, cpu.Registers[6]);
            Assert.Equal(0x667F3BCCu, cpu.Registers[7]);
            Assert.Equal(0x000C1005u, cpu.Registers[8]); // sqrt(2) sets Cause.I and Flag.I.
            Assert.Equal(0xA8800000u, cpu.Registers[9]);
            Assert.Equal(1u, cpu.Registers[10]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(96), source);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(100), 0x000C0001);
        }, () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(source, 0x40000000);
            cpu.WriteMemory32(source + 8, 0x3F800001);
            cpu.WriteMemory32(source + 12, 0x3F7FFFFE);
            cpu.WriteMemory32(source + 16, 0xBF800000);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReciprocalSquareRootPublishesItsOwnExceptions(bool useDynarec)
    {
        foreach (var (input, mode, result, status) in new (uint, uint, uint, uint)[]
        {
            (0x40800000, 0, 0x3f000000, 0x1004),
            (0, 0, 0x7f800000, 0x8020),
            (0x80000000, 0, 0xff800000, 0x8020),
            (0x7f800000, 0, 0, 0),
            (0xff800000, 0, 0x7fbfffff, 0x10040),
            (0xbf800000, 0, 0x7fbfffff, 0x10040),
            (0x7fbfffff, 0, 0x7fbfffff, 0),
            (0x7fc00000, 0, 0x7fbfffff, 0x10040),
            (1, 0x40000, 0x7f800000, 0x8020),
            (0x80000001, 0x40000, 0xff800000, 0x8020)
        })
        {
            WithSyntheticBoot([0x405a, 0xf00d, 0xf07d, 0xf01d, 0x045a, 0x056a, 0x0629, 0xaffe, 0x0009],
                useDynarec, _ =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    Assert.Equal(result, cpu.Registers[4]);
                    Assert.Equal(mode | status | 0x20u, cpu.Registers[5]);
                    Assert.Equal(1u, cpu.Registers[6]);
                }, beforeFrame: () =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    cpu.SetBootStatus(0x600000f1, true, mode | 0x8020u);
                    cpu.Registers[0] = input;
                });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FusedMultiplyAccumulatePublishesCauseAfterOneRounding(bool useDynarec)
    {
        foreach (var (left, right, addend, result, status, mode) in new (uint, uint, uint, uint, uint, uint)[]
        {
            (0x3f800000, 0x3f800000, 0x3f800000, 0x40000000, 0, 0),
            (0x3f800001, 0x3f7ffffe, 0xbf800000, 0xa8800000, 0, 0),
            (0x3f800000, 0x3f800000, 0x33000000, 0x3f800000, 0x1004, 0),
            (0x3f800000, 0x3f800000, 0xb3000000, 0x3f800000, 0x1004, 0),
            (0x3f800000, 0x3f800000, 0xb3000000, 0x3f7fffff, 0x1004, 1),
            (0x7f7fffff, 0x40000000, 0, 0x7f800000, 0x5014, 0),
            (0x7f7fffff, 0x40000000, 0, 0x7f7fffff, 0x5014, 1),
            (0x00800000, 0x00800000, 0, 0, 0x300c, 0),
            (0x00800000, 0x3f000000, 0, 0x00400000, 0, 0),
            (0x00800000, 0x3f000000, 0, 0, 0x300c, 0x40000),
            (0, 0x7f800000, 0, 0x7fbfffff, 0x10040, 0),
            (0x7fbfffff, 0x3f800000, 0, 0x7fbfffff, 0, 0),
            (0x3f800000, 0x3f800000, 0x7fc00000, 0x7fbfffff, 0x10040, 0),
            (0x7f800000, 0x3f800000, 0xff800000, 0x7fbfffff, 0x10040, 0)
        })
        {
            WithSyntheticBoot([0x405a, 0xf00d, 0x415a, 0xf10d, 0x425a, 0xf20d,
                0xf21e, 0xf21d, 0x085a, 0x096a, 0xaffe, 0x0009], useDynarec, _ =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    Assert.Equal(result, cpu.Registers[8]);
                    Assert.Equal(mode | status | 0x20u, cpu.Registers[9]);
                }, beforeFrame: () =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    cpu.SetBootStatus(0x600000f0, true, mode | 0x8020u);
                    cpu.Registers[0] = left;
                    cpu.Registers[1] = right;
                    cpu.Registers[2] = addend;
                });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FusedMultiplyAccumulateTrapsBeforeDestination(bool useDynarec)
    {
        foreach (uint enable in new uint[] { 0x80, 0x100, 0x200 })
        {
            WithSyntheticBoot([0x405a, 0xf00d, 0x415a, 0xf10d, 0x425a, 0xf20d,
                0xf21e, 0xe801, 0xaffe, 0x0009], useDynarec, _ =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    Assert.Equal(0x120u, cpu.ReadMemory32(0xff000024));
                    Assert.Equal(0xa000000cu, cpu.Spc);
                    Assert.Equal(0x3f800000u, cpu.Registers[9]);
                    Assert.Equal(enable | 0x20u, cpu.Registers[10]);
                    Assert.Equal(0u, cpu.Registers[8]);
                }, rom =>
                {
                    ushort[] handler = [0xf21d, 0x095a, 0x0a6a, 0xaffe, 0x0009];
                    for (int i = 0; i < handler.Length; i++)
                        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100 + i * 2), handler[i]);
                }, () =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    cpu.SetBootStatus(0x600000f0, true, enable | 0x8020u);
                    cpu.Vbr = 0xa0000000;
                    cpu.Registers[0] = cpu.Registers[1] = cpu.Registers[2] = 0x3f800000;
                });
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void ReciprocalSquareRootTrapPreservesItsDestination(bool useDynarec, bool delaySlot)
    {
        foreach (var (input, enable, cause) in new (uint, uint, uint)[]
        {
            (0x40800000, 0x80, 0x1004),
            (0, 0x400, 0x8020),
            (0xbf800000, 0x800, 0x10040),
            (1, 0, 0x20000),
            (0x80000001, 0x800, 0x10040)
        })
        {
            WithSyntheticBoot(delaySlot
                    ? [0x405a, 0xf00d, 0xa000, 0xf07d, 0xe801, 0xaffe, 0x0009]
                    : [0x405a, 0xf00d, 0xf07d, 0xe801, 0xaffe, 0x0009],
                useDynarec, _ =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    Assert.Equal(0x120u, cpu.ReadMemory32(0xff000024));
                    Assert.Equal(0xa0000004u, cpu.Spc);
                    Assert.Equal(input, cpu.Registers[4]);
                    Assert.Equal(enable | cause | 0x20u, cpu.Registers[5]);
                    Assert.Equal(0u, cpu.Registers[8]);
                }, rom =>
                {
                    ushort[] handler = [0xf01d, 0x045a, 0x056a, 0xaffe, 0x0009];
                    for (int i = 0; i < handler.Length; i++)
                        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100 + i * 2), handler[i]);
                }, () =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    cpu.SetBootStatus(0x600000f0, true, enable | 0x8020u);
                    cpu.Vbr = 0xa0000000;
                    cpu.Registers[0] = input;
                });
        }
    }

    [Theory]
    [InlineData(false, 0u, false)]
    [InlineData(true, 0u, false)]
    [InlineData(false, 1u, false)]
    [InlineData(true, 1u, false)]
    [InlineData(false, 0u, true)]
    [InlineData(true, 0u, true)]
    public void FloatingPrecisionConversionUsesFpscrRounding(bool useDynarec, uint rounding, bool enableInexact)
    {
        const uint source = 0x8C002000;
        uint fpscr = 0x000C0000u | rounding | (enableInexact ? 0x80u : 0u);
        ushort[] program =
        [
            0xD10B, 0xD20C, 0x426A, 0xD00C, 0x405A,
            0xF2AD, 0xF21D, 0x045A, 0xF31D, 0x055A,
            0x405A, 0xF419, 0xF519, 0xF4BD, 0x065A, 0x076A,
            0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0xBFF80000u, cpu.Registers[4]);
            Assert.Equal(0u, cpu.Registers[5]);
            uint expectedFpul = enableInexact ? 0xBFC00000u : rounding == 0 ? 0x3F800001u : 0x3F800000u;
            Assert.Equal(expectedFpul, cpu.Registers[6]);
            Assert.Equal(fpscr | 0x1004u, cpu.Registers[7]);
            Assert.Equal(enableInexact ? 0x120u : 0u, cpu.ReadMemory32(0xFF000024));
            if (enableInexact)
                Assert.Equal(0xA000001Au, cpu.Spc);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(48), source);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(52), fpscr);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(56), 0xBFC00000);
            ushort[] handler = [0x065A, 0x076A, 0xAFFE, 0x0009];
            for (int i = 0; i < handler.Length; i++)
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100 + i * 2), handler[i]);
        }, () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.SetBootStatus(0x600000F0, true, fpscr);
            cpu.Vbr = 0xA0000000;
            cpu.WriteMemory32(source, 0x3FF00000);
            cpu.WriteMemory32(source + 4, 0x18000000);
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void FloatingDivisionByZeroPublishesCauseEvenInDelaySlot(bool useDynarec, bool delaySlot)
    {
        const uint fpscr = 0x00040001;
        ushort branchOrNop = delaySlot ? (ushort)0xA001 : (ushort)0x0009;
        WithSyntheticBoot([0xD207, 0x426A, 0xF09D, 0xF18D, 0x7B01, branchOrNop, 0xF013, 0x7A01,
            0xF01D, 0x085A, 0x096A, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x7F800000u, cpu.Registers[8]);
            Assert.Equal(fpscr | (1u << 15) | (1u << 5), cpu.Registers[9]);
            Assert.Equal(delaySlot ? 0u : 1u, cpu.Registers[10]);
            Assert.Equal(1u, cpu.Registers[11]);
            Assert.Equal(0u, cpu.ReadMemory32(0xFF000024));
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), fpscr));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void FloatingDivisionByZeroTrapsBeforeWritingFr(bool useDynarec, bool delaySlot)
    {
        const uint entry = 0xA0000000;
        WithSyntheticBoot([0xF09D, 0xF18D, delaySlot ? (ushort)0xA001 : (ushort)0x0009,
            0xF013, 0x0009, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x120u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(entry + (delaySlot ? 4u : 6u), cpu.Spc);
            Assert.Equal(0x3F800000u, cpu.Registers[8]);
            Assert.Equal(0x8020u, cpu.Registers[9] & 0x3F07Cu);
        }, rom =>
        {
            ushort[] handler = [0xF01D, 0x085A, 0x096A, 0xAFFE, 0x0009];
            for (int i = 0; i < handler.Length; i++)
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100 + i * 2), handler[i]);
        }, () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.SetBootStatus(0x600000F0, true, 0x00040401);
            cpu.Vbr = entry;
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void FloatingDivisionOfNormalOperandsPreservesSignAndLowWord(bool useDynarec, bool wide)
    {
        WithSyntheticBoot([0x405A, 0xF00D, 0x415A, 0xF10D, 0x425A, 0xF20D, 0x435A, 0xF30D,
            0xF023, 0xF01D, 0x085A, 0xF11D, 0x095A, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(wide ? 0xBFF80000u : 0xBFC00001u, cpu.Registers[8]);
            Assert.Equal(1u, cpu.Registers[9]);
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.SetBootStatus(0x600000F0, true, wide ? 0x000C0000u : 0x00040000u);
            cpu.Registers[0] = wide ? 0xC0080000u : 0xC0400001u;
            cpu.Registers[1] = 1;
            cpu.Registers[2] = 0x40000000;
            cpu.Registers[3] = 0;
        });
    }

    [Theory]
    [InlineData(false, false, 0)]
    [InlineData(false, true, 0)]
    [InlineData(true, false, 0)]
    [InlineData(true, true, 0)]
    [InlineData(false, false, 1)]
    [InlineData(false, true, 1)]
    [InlineData(true, false, 1)]
    [InlineData(true, true, 1)]
    [InlineData(false, false, 2)]
    [InlineData(false, true, 2)]
    [InlineData(true, false, 2)]
    [InlineData(true, true, 2)]
    [InlineData(false, false, 3)]
    [InlineData(false, true, 3)]
    [InlineData(true, false, 3)]
    [InlineData(true, true, 3)]
    [InlineData(false, false, 4)]
    [InlineData(false, true, 4)]
    [InlineData(true, false, 4)]
    [InlineData(true, true, 4)]
    public void DivisionPublishesGuestQuietNaN(bool useDynarec, bool wide, int operands)
    {
        WithSyntheticBoot([0x405A, 0xF00D, 0x415A, 0xF20D, 0x425A, 0xF10D, 0xF30D,
            0xF023, 0xF01D, 0x085A, 0xF11D, 0x095A, 0x0A6A, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(wide ? 0x7FF7FFFFu : 0x7FBFFFFFu, cpu.Registers[8]);
            Assert.Equal(wide ? uint.MaxValue : 0u, cpu.Registers[9]);
            Assert.Equal(operands == 2 ? 0x20u : 0x10060u, cpu.Registers[10] & 0x3F07Cu);
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.SetBootStatus(0x600000F0, true, (wide ? 0x000C0000u : 0x00040000u) | 0x8020u);
            uint magnitude = operands == 1 ? (wide ? 0x7FF00000u : 0x7F800000u) : 0;
            cpu.Registers[0] = magnitude | 0x80000000u;
            cpu.Registers[1] = magnitude;
            cpu.Registers[2] = 0;
            if (operands >= 2)
            {
                uint quiet = wide ? 0x7FF10000u : 0x7F900000u;
                uint signaling = wide ? 0x7FF80000u : 0x7FC00000u;
                cpu.Registers[0] = operands == 3 ? signaling : quiet;
                cpu.Registers[1] = operands == 4 ? signaling : 0x40000000u;
            }
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void DivisionSpecialOperandsReplaceCauseAndPreserveSign(bool useDynarec, bool wide)
    {
        uint inf = wide ? 0x7FF00000u : 0x7F800000u;
        const uint sign = 0x80000000u;
        const uint two = 0x40000000u;
        foreach (var (n, d, dn, expected, cause) in new (uint, uint, bool, uint, uint)[]
        {
            (sign, two, false, sign, 0), (two | sign, inf, false, sign, 0),
            (inf, sign, false, inf | sign, 0), (inf | sign, two, false, inf | sign, 0),
            (two, sign | 1, true, inf | sign, 0x8020), (sign | 1, two, true, sign, 0),
            (two, 1, false, two, 0x20000)
        })
        {
            WithSyntheticBoot([0x405A, 0xF00D, 0x415A, 0xF20D, 0x425A, 0xF10D, 0xF30D,
                0xF023, 0xF01D, 0x085A, 0x096A, 0xAFFE, 0x0009], useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(expected, cpu.Registers[8]);
                Assert.Equal(cause | 0x40u, cpu.Registers[9] & 0x3F07Cu);
                Assert.Equal(cause == 0x20000 ? 0x120u : 0u, cpu.ReadMemory32(0xFF000024));
            }, rom =>
            {
                ushort[] handler = [0xF01D, 0x085A, 0x096A, 0xAFFE, 0x0009];
                for (int i = 0; i < handler.Length; i++)
                    BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100 + i * 2), handler[i]);
            }, () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.SetBootStatus(0x600000F0, true, 0x10040u | (wide ? 0x80000u : 0u) | (dn ? 0x40000u : 0u));
                cpu.Vbr = 0xA0000000;
                cpu.Registers[0] = n;
                cpu.Registers[1] = d;
                cpu.Registers[2] = 0;
            });
        }
    }

    [Theory]
    [InlineData(0xF010, 0x3F800000u, 0x33000000u)]
    [InlineData(0xF011, 0x3F800000u, 0x33000000u)]
    [InlineData(0xF012, 0x3F800001u, 0x3F800001u)]
    [InlineData(0xF013, 0x3F800000u, 0x40400000u)]
    public void ArithmeticWithEnabledInexactTrapsBeforeDestination(ushort opcode, uint leftInexact, uint rightInexact)
    {
        const uint entry = 0xA0000000;
        foreach (bool useDynarec in new[] { false, true })
        foreach (bool inexact in new[] { false, true })
        {
            WithSyntheticBoot([0x405A, 0xF00D, 0x415A, 0xF10D, 0xA001, opcode, 0x0009, 0xAFFE, 0x0009],
                useDynarec, _ =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    Assert.Equal(0x120u, cpu.ReadMemory32(0xFF000024));
                    Assert.Equal(entry + 8, cpu.Spc);
                    Assert.Equal(inexact ? leftInexact : 0x3F800000u, cpu.Registers[8]);
                    Assert.Equal(inexact ? 0x1024u : 0x20u, cpu.Registers[9] & 0x3F07Cu);
                }, rom =>
                {
                    ushort[] handler = [0xF01D, 0x085A, 0x096A, 0xAFFE, 0x0009];
                    for (int i = 0; i < handler.Length; i++)
                        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100 + i * 2), handler[i]);
                }, () =>
                {
                    var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                    cpu.SetBootStatus(0x600000F0, true, 0x480A0u);
                    cpu.Vbr = entry;
                    cpu.Registers[0] = inexact ? leftInexact : 0x3F800000u;
                    cpu.Registers[1] = inexact ? rightInexact : 0x40000000u;
                });
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void NormalDivisionPublishesOnlyCurrentCauses(bool useDynarec, bool wide, bool flushSubnormal = false)
    {
        uint one = wide ? 0x3FF00000u : 0x3F800000u;
        uint three = wide ? 0x40080000u : 0x40400000u;
        uint tiny = wide ? 0x00100000u : 0x00800000u;
        foreach (var (n, d, expected, low, status) in new (uint, uint, uint, uint, uint)[]
        {
            (one, one, one, 0, 0),
            (one, three, wide ? 0x3FD55555u : 0x3EAAAAABu, wide ? 0x55555555u : 0, 0x1004),
            (three, tiny, wide ? 0x7FE80000u : 0x7F400000u, 0, 0),
            (0x41000000, tiny, wide ? 0x7FF00000u : 0x7F800000u, 0, 0x5014),
            (tiny, three, flushSubnormal ? 0u : wide ? 0x00055555u : 0x002AAAABu,
                wide && !flushSubnormal ? 0x55555555u : 0, 0x300C)
        })
        {
            WithSyntheticBoot([0x405A, 0xF00D, 0x415A, 0xF20D, 0x425A, 0xF10D, 0xF30D,
                0xF023, 0xF01D, 0x085A, 0xF11D, 0x095A, 0x0A6A, 0xAFFE, 0x0009], useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(expected, cpu.Registers[8]);
                Assert.Equal(low, cpu.Registers[9]);
                Assert.Equal(status | 0x20u, cpu.Registers[10] & 0x3F07Cu);
            }, beforeFrame: () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.SetBootStatus(0x600000F0, true, (wide ? 0x80000u : 0u) | (flushSubnormal ? 0x40000u : 0u) | 0x8020u);
                cpu.Registers[0] = n;
                cpu.Registers[1] = d;
                cpu.Registers[2] = 0;
            });
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void SquareRootPublishesCurrentCause(bool useDynarec, bool wide)
    {
        uint inf = wide ? 0x7FF00000u : 0x7F800000u;
        uint nan = wide ? 0x7FF7FFFFu : 0x7FBFFFFFu;
        foreach (var (operand, high, low, status) in new (uint, uint, uint, uint)[]
        {
            (wide ? 0x40100000u : 0x40800000u, 0x40000000, 0, 0),
            (0x40000000, wide ? 0x3FF6A09Eu : 0x3FB504F3u, wide ? 0x667F3BCDu : 0, 0x1004),
            (0x80000000, 0x80000000, 0, 0), (inf, inf, 0, 0),
            (0xC0000000, nan, wide ? uint.MaxValue : 0, 0x10040),
            (nan, nan, wide ? uint.MaxValue : 0, 0),
            (inf | (wide ? 0x80000u : 0x400000u), nan, wide ? uint.MaxValue : 0, 0x10040)
        })
        {
            WithSyntheticBoot([0x405A, 0xF00D, 0x415A, 0xF10D, 0xF06D, 0xF01D, 0x085A,
                0xF11D, 0x095A, 0x0A6A, 0xAFFE, 0x0009], useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(high, cpu.Registers[8]);
                Assert.Equal(low, cpu.Registers[9]);
                Assert.Equal(status | 0x20u, cpu.Registers[10] & 0x3F07Cu);
            }, beforeFrame: () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.SetBootStatus(0x600000F0, true, (wide ? 0x80000u : 0u) | 0x8020u);
                cpu.Registers[0] = operand;
                cpu.Registers[1] = 0;
            });
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void FloatingMultiplyPublishesCurrentCause(bool useDynarec, bool wide)
    {
        uint infinity = wide ? 0x7FF00000u : 0x7F800000u;
        uint minimumNormal = wide ? 0x00100000u : 0x00800000u;
        foreach (var (left, right, high, low, status, mode) in new (uint, uint, uint, uint, uint, uint)[]
        {
            (0, infinity, wide ? 0x7FF7FFFFu : 0x7FBFFFFFu, wide ? uint.MaxValue : 0, 0x10040, 0),
            (0x80000000, 0x40000000, 0x80000000, 0, 0, 0),
            (0x80000000, 0x80000000, 0, 0, 0, 0),
            (0x40000000, 0x40000000, wide ? 0x40100000u : 0x40800000u, 0, 0, 0),
            (infinity - minimumNormal, 0x40000000, infinity, 0, 0x5014, 0),
            (infinity - minimumNormal, 0x40000000, infinity - 1, wide ? uint.MaxValue : 0, 0x5014, 1),
            (infinity - minimumNormal, 0x40000000, infinity, 0, 0x5014, 0x40000),
            (minimumNormal, minimumNormal, 0, 0, 0x300C, 0),
            (minimumNormal, wide ? 0x3FE00000u : 0x3F000000u, minimumNormal >> 1, 0, 0, 0),
            (minimumNormal, wide ? 0x3FE00000u : 0x3F000000u, 0, 0, 0x300C, 0x40000)
        })
        {
            WithSyntheticBoot([0x405A, 0xF00D, 0x415A, 0xF10D, 0x425A, 0xF20D,
                0x435A, 0xF30D, 0xF022, 0xF01D, 0x085A, 0xF11D, 0x095A,
                0x0A6A, 0xAFFE, 0x0009], useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(status | 0x20u, cpu.Registers[10] & 0x3F07Cu);
                Assert.Equal(high, cpu.Registers[8]);
                Assert.Equal(low, cpu.Registers[9]);
            }, beforeFrame: () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.SetBootStatus(0x600000F0, true, (wide ? 0x80000u : 0u) | 0x8020u | mode);
                cpu.Registers[0] = left;
                cpu.Registers[1] = 0;
                cpu.Registers[2] = right;
                cpu.Registers[3] = 0;
            });
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void FloatingAddSubtractPublishesCurrentCause(bool useDynarec, bool wide)
    {
        uint infinity = wide ? 0x7FF00000u : 0x7F800000u;
        uint minimumNormal = wide ? 0x00100000u : 0x00800000u;
        uint one = wide ? 0x3FF00000u : 0x3F800000u;
        uint halfUlp = wide ? 0x3CA00000u : 0x33800000u;
        uint quietNaN = wide ? 0x7FF7FFFFu : 0x7FBFFFFFu;
        foreach (bool subtract in new[] { false, true })
        foreach (var (left, addend, high, low, status, mode) in new (uint, uint, uint, uint, uint, uint)[]
        {
            (one, one, 0x40000000, 0, 0, 0),
            (one, one | 0x80000000, 0, 0, 0, 0x40000),
            (one, halfUlp, one, 0, 0x1004, 0),
            (quietNaN, one, quietNaN, wide ? uint.MaxValue : 0, 0, 0),
            (one, infinity | (minimumNormal >> 1), quietNaN, wide ? uint.MaxValue : 0, 0x10040, 0),
            (0x80000000, 0x80000000, 0x80000000, 0, 0, 0),
            (0x80000000, 0, 0, 0, 0, 0),
            (one, minimumNormal | 0x80000000, one - 1, wide ? uint.MaxValue : 0, 0x1004, 1),
            (minimumNormal + 1, minimumNormal | 0x80000000, 1, 0, 0, 0),
            (minimumNormal + 1, minimumNormal | 0x80000000, 0, 0, 0x300C, 0x40000),
            (infinity, infinity | 0x80000000, wide ? 0x7FF7FFFFu : 0x7FBFFFFFu, wide ? uint.MaxValue : 0, 0x10040, 0),
            (infinity - minimumNormal, infinity - minimumNormal, infinity, 0, 0x5014, 0)
        })
        {
            WithSyntheticBoot([0x405A, 0xF00D, 0x415A, 0xF10D, 0x425A, 0xF20D,
                0x435A, 0xF30D, subtract ? (ushort)0xF021 : (ushort)0xF020, 0xF01D, 0x085A, 0xF11D, 0x095A,
                0x0A6A, 0xAFFE, 0x0009], useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(status | 0x20u, cpu.Registers[10] & 0x3F07Cu);
                Assert.Equal(high, cpu.Registers[8]);
                Assert.Equal(low, cpu.Registers[9]);
            }, beforeFrame: () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.SetBootStatus(0x600000F0, true, (wide ? 0x80000u : 0u) | 0x8020u | mode);
                cpu.Registers[0] = left;
                cpu.Registers[1] = 0;
                cpu.Registers[2] = subtract ? addend ^ 0x80000000u : addend;
                cpu.Registers[3] = 0;
            });
        }
    }

    [Fact]
    public void CacheControlSelectsOperandRamBankIndexAndDecodesAliases()
    {
        const uint cacheControl = 0xFF00001C;
        const uint operandRam = 0x7C00001C;
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(operandRam, uint.MaxValue);
            Assert.Equal(0u, bus.ReadMemory32(operandRam));

            bus.WriteMemory32(cacheControl, 0x829);
            Assert.Equal(0x21u, bus.ReadMemory32(cacheControl));
            Assert.Equal(0u, bus.ReadMemory32(operandRam));
            bus.WriteMemory32(operandRam, 0x11223344);
            bus.WriteMemory32(operandRam + 0x2000, 0x55667788);
            Assert.Equal(0x11223344u, bus.ReadMemory32(operandRam + 0x1000));
            Assert.Equal(0x55667788u, bus.ReadMemory32(operandRam + 0x3000));
            Assert.Equal((ushort)0x1122, bus.ReadMemory16(operandRam + 0x4002));
            Assert.Equal((byte)0x77, bus.ReadMemory8(operandRam + 0x2001));

            bus.WriteMemory32(cacheControl, 0xA1);
            Assert.Equal(0x11223344u, bus.ReadMemory32(operandRam + 0x2000));
            Assert.Equal(0x55667788u, bus.ReadMemory32(0x7E00001C));
            Assert.Equal(0x55667788u, bus.ReadMemory32(0x7F00001C));
            core.HardReset();
            Assert.Equal(0u, DreamcastBoard.Instance.Sh4.FirmwareContext.ReadMemory32(cacheControl));
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MovcaStoresOneLongAndReportsTranslationFault(bool useDynarec)
    {
        const uint entry = 0xA0000000;
        const uint ram = 0xAC00401C;
        const uint value = 0x89ABCDEF;
        foreach (bool fault in new[] { false, true })
        {
            uint target = fault ? 0x0040001Cu : ram;
            WithSyntheticBoot([0x08C3, 0xE922, 0xAFFE, 0x0009], useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(0x11111111u, cpu.ReadMemory32(ram - 4));
                Assert.Equal(fault ? 0x22222222u : value, cpu.ReadMemory32(ram));
                Assert.Equal(0x33333333u, cpu.ReadMemory32(ram + 4));
                Assert.Equal(target, cpu.Registers[8]);
                Assert.Equal(fault ? 0u : 0x22u, cpu.Registers[9]);
                if (fault)
                {
                    Assert.Equal(0x60u, cpu.ReadMemory32(0xFF000024));
                    Assert.Equal(target, cpu.ReadMemory32(0xFF00000C));
                    Assert.Equal(entry, cpu.Spc);
                }
                else
                    Assert.Equal(value, cpu.Registers[0]);
            }, rom =>
            {
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x400), 0xAFFE);
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x402), 0x0009);
            }, beforeFrame: () =>
            {
                EnableSyntheticMmu();
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.Vbr = entry;
                cpu.Registers[0] = value;
                cpu.Registers[8] = target;
                cpu.Registers[9] = 0;
                cpu.WriteMemory32(ram - 4, 0x11111111);
                cpu.WriteMemory32(ram, 0x22222222);
                cpu.WriteMemory32(ram + 4, 0x33333333);
            });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4TestAndSetUpdatesTheBusByte(bool useDynarec)
    {
        const uint address = 0x8C004000;
        const uint mirror = 0xAC004000;
        ushort[] program =
        [
            0xD106, 0xE002, 0x2100, 0x411B, 0x0229, 0x7120, 0x411B, 0x0329,
            0xAFFE, 0x0009, 0x6410, 0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, useDynarec, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal((byte)0x82, cpu.ReadMemory8(mirror));
            Assert.Equal((byte)0x80, cpu.ReadMemory8(mirror + 32));
            Assert.Equal(0u, cpu.Registers[2]);
            Assert.Equal(1u, cpu.Registers[3]);

            cpu.WriteMemory8(mirror + 32, 3);
            cpu.ProgramCounter = 0xA0000014;
            core.RunFrame();
            Assert.Equal(3u, cpu.Registers[4]);
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(28), address),
            () => DreamcastBoard.Instance.Sh4.FirmwareContext.WriteMemory32(0xFF00001C, 5));
    }

    [Fact]
    public void OperandCacheArraysWriteBackDirtyLines()
    {
        const uint ram = 0xAC004120;
        const uint tags = 0xF4000120;
        const uint data = 0xF5000120;
        const uint tag = 0x0C004000;
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(0xFF00001C, 5);
            bus.WriteMemory32(tags, tag | 3);
            bus.WriteMemory32(data, 0x11223344);
            Assert.Equal(tag | 3, bus.ReadMemory32(tags));
            Assert.Equal(0x11223344u, bus.ReadMemory32(data));
            Assert.Equal(0u, bus.ReadMemory32(ram));

            bus.WriteMemory32(tags | 8, 0x0C008001);
            Assert.Equal(tag | 3, bus.ReadMemory32(tags));
            Assert.Equal(0u, bus.ReadMemory32(ram));
            bus.WriteMemory32(data, 0xDEADBEEF);
            bus.WriteMemory32(tags | 8, tag | 1);
            Assert.Equal(tag | 1, bus.ReadMemory32(tags));
            Assert.Equal(0xDEADBEEFu, bus.ReadMemory32(ram));
            Assert.Equal(0xDEADBEEFu,
                BinaryPrimitives.ReadUInt32LittleEndian(bus.AddressSpace.GetMemory(ram & 0x1FFFFFFF, 4)));

            bus.WriteMemory32(data + 4, 0xAABBCCDD);
            bus.WriteMemory32(tags, 0);
            Assert.Equal(0u, bus.ReadMemory32(tags));
            Assert.Equal(0u, bus.ReadMemory32(ram + 4));
        });
    }

#if SH4_STRICT_MODE
    [Fact]
    public void AicaG2DmaReportsInvalidDestinationThroughHolly()
    {
        const uint dma = 0xA05F7800;
        const uint normalStatus = 0xA05F6900;
        const uint errorStatus = 0xA05F6908;
        const uint invalidAddress = 1u << 15;
        const uint source = 0x0C002000;
        const uint invalidDestination = 0x0C003000;
        const uint resetPc = 0xA0000000;
        const int vector = 0x600;
        WithSyntheticBoot([0xD001, 0x400E, 0xAFFE, 0x0009], false, core =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(source, 0x12345678);
            bus.WriteMemory32(dma, invalidDestination);
            Assert.Equal(invalidAddress, bus.ReadMemory32(errorStatus) & invalidAddress);
            bus.WriteMemory32(errorStatus, invalidAddress);
            Assert.Equal(0u, bus.ReadMemory32(errorStatus) & invalidAddress);

            bus.WriteMemory32(dma + 4, source);
            bus.WriteMemory32(dma + 8, 32);
            bus.WriteMemory32(0xA05F6928, invalidAddress);
            bus.WriteMemory32(dma + 20, 1);
            bus.WriteMemory32(dma + 24, 1);

            Assert.Equal(invalidAddress, bus.ReadMemory32(errorStatus) & invalidAddress);
            Assert.Equal(1u << 31, bus.ReadMemory32(normalStatus) & 0x80008000);
            Assert.Equal(0u, bus.ReadMemory32(dma + 20));
            Assert.Equal(0u, bus.ReadMemory32(dma + 24));
            Assert.Equal(0u, bus.ReadMemory32(invalidDestination));
            core.RunFrame();
            Assert.Equal(0x360u, bus.ReadMemory32(0xFF000028));
            Assert.Equal(resetPc + 4, bus.Spc);
            Assert.Equal(1u, bus.Registers[3]);
            Assert.Equal(resetPc + vector + 2, bus.ProgramCounter);
            bus.WriteMemory32(errorStatus, invalidAddress);
            Assert.Equal(0u, bus.ReadMemory32(errorStatus) & invalidAddress);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), 0x40000000);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(vector), 0xE301);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(vector + 2), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(vector + 4), 0x0009);
        }, () => DreamcastBoard.Instance.Sh4.FirmwareContext.Vbr = resetPc);
    }

    [Fact]
    public void Sh4InstructionCacheRetainsOldCodeUntilCcrInvalidatesIt()
    {
        const uint physicalCode = 0x0C002000;
        const uint cachedCode = 0x8C002000;
        const uint uncachedCode = 0xAC002000;
        const uint cacheControl = 0xFF00001C;
        const uint instructionCacheTag = 0xF0000000;
        WithSyntheticBoot([0xD101, 0x412B, 0x0009], false, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(1u, cpu.Registers[0]);
            Assert.Equal(physicalCode | 1, cpu.ReadMemory32(instructionCacheTag));

            cpu.WriteMemory16(uncachedCode, 0xE002);
            Assert.Equal((ushort)0xE002, cpu.ReadMemory16(uncachedCode));
            core.RunFrame();
            Assert.Equal(1u, cpu.Registers[0]);

            cpu.WriteMemory32(cacheControl, 0x0900);
            Assert.Equal(0x0100u, cpu.ReadMemory32(cacheControl));
            Assert.Equal(physicalCode, cpu.ReadMemory32(instructionCacheTag));
            core.RunFrame();
            Assert.Equal(2u, cpu.Registers[0]);
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), cachedCode), () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(uncachedCode, 0xAFFDE001);
            cpu.WriteMemory16(uncachedCode + 4, 0x0009);
            cpu.WriteMemory32(cacheControl, 0x0100);
        });
    }

    [Fact]
    public void OperandCacheMaintenanceControlsVisibilityOnTheBus()
    {
        const uint cachedAddress = 0x8C004000;
        const uint uncachedAddress = 0xAC004000;
        ushort[] instructions =
        [
            0xD10F, 0xE012, 0x2102, 0x6652, 0x0193, 0x6212,
            0x2102, 0x01B3, 0x6752, 0xE002, 0x2502, 0x6312,
            0xE034, 0x2102, 0x01A3, 0x6852, 0xE003, 0x2502, 0x6412,
            0xE044, 0x2502, 0x01B3, 0x6952, 0x6A12, // OCBWB on the clean line holding 3.
            0x01A3, 0x6B52, 0x6C12,                // OCBP invalidates it before the refill.
            0xAFFE, 0x0009
        ];
        WithSyntheticBoot(instructions, false, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(1u, cpu.Registers[6]);
            Assert.Equal(1u, cpu.Registers[2]);
            Assert.Equal(0x12u, cpu.Registers[7]);
            Assert.Equal(0x12u, cpu.Registers[3]);
            Assert.Equal(0x34u, cpu.Registers[8]);
            Assert.Equal(3u, cpu.Registers[4]);
            Assert.Equal(0x44u, cpu.Registers[9]);
            Assert.Equal(3u, cpu.Registers[10]);
            Assert.Equal(0x44u, cpu.Registers[11]);
            Assert.Equal(0x44u, cpu.Registers[12]);
            Assert.Equal(0x44u,
                BinaryPrimitives.ReadUInt32LittleEndian(cpu.AddressSpace.GetMemory(uncachedAddress & 0x1FFFFFFF, 4)));
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(64), cachedAddress), () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.Registers[5] = uncachedAddress;
            cpu.WriteMemory32(uncachedAddress, 1);
            cpu.WriteMemory32(0xFF00001C, 5);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StrictMmuTranslatesInstructionsAndRejectsWritesToReadOnlyPage(bool useDynarec)
    {
        const uint virtualPage = 0x00400000;
        const uint physicalPage = 0x0C002000;
        const uint uncachedRam = 0xAC002000;
        const uint instructionPair = 0xE3006212;
        WithSyntheticBoot([0xD101, 0x412B, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(instructionPair, cpu.Registers[2]);
            Assert.Equal(0xC0u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(virtualPage, cpu.ReadMemory32(0xFF00000C));
            Assert.Equal(virtualPage + 4, cpu.Spc);
            Assert.Equal(0xA0000100u, cpu.ProgramCounter);
            Assert.Equal(instructionPair, cpu.ReadMemory32(uncachedRam));
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), virtualPage);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x102), 0x0009);
        }, () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.Vbr = 0xA0000000;
            cpu.WriteMemory32(uncachedRam, instructionPair);
            cpu.WriteMemory16(uncachedRam + 4, 0x2132);
            cpu.WriteMemory16(uncachedRam + 6, 0xAFFE);
            cpu.WriteMemory16(uncachedRam + 8, 0x0009);
            cpu.WriteMemory32(0xF6000000, virtualPage | 0x100);
            cpu.WriteMemory32(0xF7000000, physicalPage | 0x100);
            EnableSyntheticMmu();
        });
    }

    [Fact]
    public void OperandCacheArraysShareTheInterpreterCache()
    {
        const uint ram = 0xAC004120;
        const uint cachedRam = 0x8C004120;
        const uint tags = 0xF4000120;
        const uint data = 0xF5000120;
        const uint tag = 0x0C004000;
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(0xFF00001C, 5);
            bus.WriteMemory32(cachedRam, 0x11223344);
            Assert.Equal(tag | 3, bus.ReadMemory32(tags));
            Assert.Equal(0x11223344u, bus.ReadMemory32(data));
            Assert.Equal(0u, bus.ReadMemory32(ram));
            bus.WriteMemory32(tags | 8, 0x0C008000);
            Assert.Equal(tag | 3, bus.ReadMemory32(tags));
            bus.WriteMemory32(data, 0xDEADBEEF);
            Assert.Equal(0xDEADBEEFu, bus.ReadMemory32(cachedRam));
            bus.WriteMemory32(tags | 8, tag | 1);
            Assert.Equal(tag | 1, bus.ReadMemory32(tags));
            Assert.Equal(0xDEADBEEFu, bus.ReadMemory32(ram));
            bus.WriteMemory32(data + 4, 0xAABBCCDD);
            Assert.Equal(0xAABBCCDDu, bus.ReadMemory32(cachedRam + 4));
            Assert.Equal(tag | 1, bus.ReadMemory32(tags));
            bus.WriteMemory32(tags, 0);
            Assert.Equal(0u, bus.ReadMemory32(ram + 4));
        });
    }
#endif

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DynarecFetchesNewCodeAfterVirtualPageRemap(bool useLdtlb)
    {
        const uint virtualPage = 0x00400000;
        const uint firstPage = 0x0C002000;
        const uint secondPage = 0x0C003000;
        const uint uncachedAlias = 0xA0000000;
        ushort install = useLdtlb ? (ushort)0x0038 : (ushort)0x0009;
        WithSyntheticBoot([install, 0xD101, 0x412B, 0x0009], true, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(1u, cpu.Registers[0]);
            Assert.Equal(virtualPage + 2, cpu.ProgramCounter);
            object? originalBlock = FindCompiledBlock(firstPage);
            Assert.NotNull(originalBlock);
            cpu.ProgramCounter = virtualPage;
            cpu.Registers[0] = 0;
            core.RunFrame();
            Assert.Equal(1u, cpu.Registers[0]);
            Assert.Same(originalBlock, FindCompiledBlock(firstPage));

            cpu.WriteMemory32(0xFF000010, 5);
            PrepareTlbLoad(cpu, secondPage);
            cpu.ProgramCounter = uncachedAlias;
            core.RunFrame();
            Assert.Equal(4u, cpu.Registers[0]);
            object? remappedBlock = FindCompiledBlock(secondPage);
            Assert.NotNull(remappedBlock);
            Assert.NotSame(originalBlock, remappedBlock);
            Assert.Equal(virtualPage + 2, cpu.ProgramCounter);
            Assert.Equal(0u, cpu.ReadMemory32(0xFF000024));
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), virtualPage), () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(uncachedAlias | firstPage, 0xAFFEE001);
            cpu.WriteMemory16((uncachedAlias | firstPage) + 4, 0x0009);
            cpu.WriteMemory32(uncachedAlias | secondPage, 0xAFFEE004);
            cpu.WriteMemory16((uncachedAlias | secondPage) + 4, 0x0009);
            EnableSyntheticMmu();
            PrepareTlbLoad(cpu, firstPage);
        });

        void PrepareTlbLoad(Sh4FirmwareContext cpu, uint page)
        {
            if (!useLdtlb)
            {
                cpu.WriteMemory32(0xF6000000, virtualPage | 0x100u);
                cpu.WriteMemory32(0xF7000000, page | 0x110u);
                return;
            }
            cpu.WriteMemory32(0xFF000000, virtualPage);
            cpu.WriteMemory32(0xFF000004, page | 0x110u);
        }
    }

    [Fact]
    public void DynarecReusesCompiledFloatingArithmeticBlock()
    {
        const uint loop = 0xA0000004;
        WithSyntheticBoot([0xF09D, 0xF19D, 0xF010, 0x7201, 0xAFFC, 0x0009], true, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(loop, cpu.ProgramCounter);
            uint firstCount = cpu.Registers[2];
            Assert.NotEqual(0u, firstCount);
            object? block = FindCompiledBlock(loop);
            Assert.NotNull(block);
            var operations = Assert.IsAssignableFrom<System.Collections.IEnumerable>(
                block.GetType().GetProperty("Opcodes")!.GetValue(block));
            object add = Assert.Single(operations.Cast<object>(), operation =>
                operation.GetType().GetField("Operation", System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.NonPublic)!.GetValue(operation)!.ToString() == "shop_fadd");
            const System.Reflection.BindingFlags fields = System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.NonPublic;
            Assert.True((bool)add.GetType().GetField("HasFpscrEffects", fields)!.GetValue(add)!);
            Assert.Equal(0xF010u, add.GetType().GetField("GuestOpcode", fields)!.GetValue(add));
            core.RunFrame();
            Assert.True(cpu.Registers[2] > firstCount);
            Assert.Equal(loop, cpu.ProgramCounter);
            Assert.Same(block, FindCompiledBlock(loop));
        });
    }

    [Fact]
    public void DynarecReusesBranchWithFloatingTransferInDelaySlot()
    {
        const uint loop = 0xA0000000;
        WithSyntheticBoot([0xAFFE, 0xF01C], true, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(loop, cpu.ProgramCounter);
            object? block = FindCompiledBlock(loop);
            Assert.NotNull(block);
            core.RunFrame();
            Assert.Equal(loop, cpu.ProgramCounter);
            Assert.Same(block, FindCompiledBlock(loop));
        });
    }

    [Fact]
    public void DynarecReusesInterpreterFallbackInDelaySlot()
    {
        const uint entry = 0xA0000000;
        const uint pteh = 0xFF000000;
        const uint ptel = 0xFF000004;
        const uint utlbData = 0xF7000000;
        WithSyntheticBoot([0xA000, 0x0038, 0xAFFE, 0x0009], true, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(entry + 4, cpu.ProgramCounter);
            Assert.Equal(0x0C001174u, cpu.ReadMemory32(utlbData));
            object? block = FindCompiledBlock(entry);
            Assert.NotNull(block);
            cpu.WriteMemory32(ptel, 0x0C002174);
            cpu.ProgramCounter = entry;
            core.RunFrame();
            Assert.Equal(entry + 4, cpu.ProgramCounter);
            Assert.Equal(0x0C002174u, cpu.ReadMemory32(utlbData));
            Assert.Same(block, FindCompiledBlock(entry));
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(pteh, 0x00345027);
            cpu.WriteMemory32(ptel, 0x0C001174);
            cpu.WriteMemory32(0xFF000010, 0);
        });
    }

    [Fact]
    public void DynarecReachesBranchTargetAfterPowerVrWriteInDelaySlot()
    {
        const uint framebufferControl = 0xA05F8044;
        ushort[] program =
        [
            0xD105, 0xE20B, 0xB002, 0x2122, 0xE37F, 0x0009,
            0x7301, 0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, true, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0xBu, cpu.ReadMemory32(framebufferControl));
            Assert.Equal(0xA0000008u, cpu.ProcedureRegister);
            Assert.Equal(0xA000000Eu, cpu.ProgramCounter);
            Assert.Equal(1u, cpu.Registers[3]);
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(24), framebufferControl));
    }

    [Theory]
    [InlineData(0xAC010000u)]
    [InlineData(0xAD010000u)]
    [InlineData(0xAE010000u)]
    [InlineData(0xAF010000u)]
    public void DynarecRamStoreThroughP2MirrorInvalidatesCompiledCode(uint mirror)
    {
        const uint physicalCode = 0x0C010000;
        const uint entry = 0x8C010000;
        const uint original = 0xAFFDE001;
        const uint replacement = 0xAFFDE009;
        WithSyntheticBoot([0xD101, 0x412B, 0x0009], true, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(1u, cpu.Registers[0]);
            object? block = FindCompiledBlock(physicalCode);
            Assert.NotNull(block);
            cpu.ProgramCounter = 0xA0000010;
            core.RunFrame();
            Assert.Equal(replacement, cpu.ReadMemory32(entry));
            Assert.Equal(9u, cpu.Registers[0]);
            object? newBlock = FindCompiledBlock(physicalCode);
            Assert.NotNull(newBlock);
            Assert.NotSame(block, newBlock);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), entry);
            ushort[] writer = [0xD204, 0xD305, 0x2232, 0xAFF3, 0x0009];
            for (int i = 0; i < writer.Length; i++)
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(16 + i * 2), writer[i]);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(36), mirror);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(40), replacement);
        }, () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(entry, original);
            cpu.WriteMemory16(entry + 4, 0x0009);
        });
    }

    [Fact]
    public void DynarecReusesBootRomBlockAndLoadsItsPcRelativeLiteral()
    {
        const uint entry = 0xA0000000;
        const uint literal = 0xDEADBEEF;
        WithSyntheticBoot([0xD101, 0xAFFD, 0x0009], true, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(literal, cpu.Registers[1]);
            Assert.Equal(entry, cpu.ProgramCounter);
            object? block = FindCompiledBlock(entry);
            Assert.NotNull(block);
            cpu.Registers[1] = 0;
            core.RunFrame();
            Assert.Equal(literal, cpu.Registers[1]);
            Assert.Equal(entry, cpu.ProgramCounter);
            Assert.Same(block, FindCompiledBlock(entry));
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), literal));
    }

    [Theory]
    [InlineData(false, 0xA05F6910u, 0x3A0u)]
    [InlineData(true, 0xA05F6910u, 0x3A0u)]
    [InlineData(false, 0xA05F6920u, 0x360u)]
    [InlineData(true, 0xA05F6920u, 0x360u)]
    [InlineData(false, 0xA05F6930u, 0x320u)]
    [InlineData(true, 0xA05F6930u, 0x320u)]
    public void Sh4SleepAdvancesDevicesAndResumesAfterHollyInterrupt(bool useDynarec, uint maskRegister, uint interruptEvent)
    {
        const uint resetPc = 0xA0000000;
        const int vector = 0x600;
        const uint normalInterrupts = 0xA05F6900;
        uint? resultBeforeInterrupt = null;
        WithSyntheticBoot([0xD105, 0x410E, 0x0009, 0x001B, 0xE32A, 0xAFFE, 0x0009],
            useDynarec, _ =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                Assert.Equal(0u, resultBeforeInterrupt);
                Assert.Equal(interruptEvent, cpu.ReadMemory32(0xFF000028));
                Assert.Equal(resetPc + 8, cpu.Registers[10]);
                Assert.Equal(42u, cpu.Registers[3]);
                Assert.Equal(resetPc + 10, cpu.ProgramCounter);
            }, rom =>
            {
                BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(24), 0x40000000);
                ushort[] handler = [0xD803, 0xE908, 0x2892, 0x0A42, 0x002B, 0x0009];
                for (int i = 0; i < handler.Length; i++)
                    BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(vector + i * 2), handler[i]);
                BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(vector + 16), normalInterrupts);
            }, () =>
            {
                var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
                cpu.Vbr = resetPc;
                cpu.WriteMemory32(0xA05F80CC, (3u << 16) | 2u);
                cpu.WriteMemory32(maskRegister, 1u << 3);
                int timer = cpu.RegisterTimer(0, (_, _, _, _) =>
                {
                    resultBeforeInterrupt = cpu.Registers[3];
                    return 0;
                });
                cpu.RequestTimer(timer, 4000);
            });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MmuReadMissUsesTheRefillVector(bool useDynarec)
    {
        const uint address = 0x00400000;
        const uint resetPc = 0xA0000000;
        WithSyntheticBoot([0xD100, 0x6012], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x40u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(address, cpu.ReadMemory32(0xFF00000C));
            Assert.Equal(resetPc + 2, cpu.Spc);
            Assert.Equal(resetPc + 0x402, cpu.ProgramCounter);
            Assert.Equal(7u, cpu.Registers[3]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(4), address);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x400), 0xE307);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x402), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x404), 0x0009);
        }, () =>
        {
            EnableSyntheticMmu();
            DreamcastBoard.Instance.Sh4.FirmwareContext.Vbr = resetPc;
        });
    }

    [Theory]
    [InlineData(false, 2u)]
    [InlineData(true, 4u)]
    public void DynarecReusesShortLoopWithItsDecodedCycleCost(bool loadDependency, uint expectedCycles)
    {
        const uint entry = 0xA0000000;
        const uint literal = 7;
        ushort[] program = loadDependency
            ? [0xD002, 0x320C, 0xAFFC, 0x0009]
            : [0x7201, 0xAFFD, 0x0009];
        WithSyntheticBoot(program, true, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            object block = Assert.IsAssignableFrom<object>(FindCompiledBlock(entry));
            object? guestCycles = block.GetType().GetProperty("GuestCycles")!.GetValue(block);
            Assert.Equal(expectedCycles, Assert.IsType<uint>(guestCycles));
            uint firstCount = cpu.Registers[2];
            Assert.NotEqual(0u, firstCount);
            core.RunFrame();
            Assert.True(cpu.Registers[2] > firstCount);
            Assert.Equal(entry, cpu.ProgramCounter);
            Assert.Same(block, FindCompiledBlock(entry));
            if (loadDependency)
                Assert.Equal(0u, cpu.Registers[2] % literal);
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(12), literal));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AicaG2DmaCopiesBothDirectionsAndLatchesHollyCompletion(bool toSystem)
    {
        const uint wave = 0x00804000;
        const uint system = 0x0C002000;
        const uint dma = 0xA05F7800;
        const uint interruptStatus = 0xA05F6900;
        const uint completion = 1u << 15;
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            uint source = toSystem ? wave : system;
            uint destination = toSystem ? system : wave;
            Assert.Equal(0x12u, bus.ReadMemory32(dma + 0x80));
            bus.WriteMemory32(dma + 0x90, 0x24);
            bus.WriteMemory32(dma + 0x94, 0x48);
            bus.WriteMemory32(dma + 0x98, 0xFF);
            bus.WriteMemory32(dma + 0x9C, 0x07);
            Assert.Equal(0x24u, bus.ReadMemory32(dma + 0x90));
            Assert.Equal(0x48u, bus.ReadMemory32(dma + 0x94));
            Assert.Equal(8u, bus.ReadMemory32(dma + 0x98));
            Assert.Equal(0u, bus.ReadMemory32(dma + 0x9C));
            bus.WriteMemory32(source, 0x12345678);
            bus.WriteMemory32(source + 32, 0xABCDEF01);
            bus.WriteMemory32(dma, wave);
            bus.WriteMemory32(dma + 4, system);
            bus.WriteMemory32(dma + 8, 0x80000040);
            bus.WriteMemory32(dma + 12, toSystem ? 1u : 0u);
            bus.WriteMemory32(dma + 16, 0);
            Assert.Equal(0u, bus.ReadMemory32(dma + 16));
            bus.WriteMemory32(dma + 24, 1);
            Assert.Equal(0u, bus.ReadMemory32(dma + 24));
            Assert.Equal(0u, bus.ReadMemory32(destination));
            Assert.Equal(0u, bus.ReadMemory32(interruptStatus) & completion);

            bus.WriteMemory32(dma + 20, 1);
            Assert.Equal(0u, bus.ReadMemory32(dma + 24));
            Assert.Equal(0u, bus.ReadMemory32(destination));
            Assert.Equal(0u, bus.ReadMemory32(interruptStatus) & completion);
            bus.WriteMemory32(dma + 24, 1);
            Assert.Equal(0x12345678u, bus.ReadMemory32(destination));
            Assert.Equal(0xABCDEF01u, bus.ReadMemory32(destination + 32));
            Assert.Equal(wave + 64, bus.ReadMemory32(dma));
            Assert.Equal(system + 64, bus.ReadMemory32(dma + 4));
            Assert.Equal(0u, bus.ReadMemory32(dma + 20));
            Assert.Equal(completion, bus.ReadMemory32(interruptStatus) & completion);
            bus.WriteMemory32(interruptStatus, completion);
            Assert.Equal(0u, bus.ReadMemory32(dma + 24));
            Assert.Equal(0u, bus.ReadMemory32(interruptStatus) & completion);
        });
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    public void AicaG2DmaExternalTriggerDoesNotStartOnCurrentCore(uint triggerSelection)
    {
        const uint dma = 0xA05F7800;
        const uint interrupts = 0xA05F6900;
        const uint scanIn = 1u << 3;
        const uint completion = 1u << 15;
        const uint wave = 0x00804000;
        const uint system = 0x0C002000;
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(scanIn, bus.ReadMemory32(interrupts) & scanIn);
            Assert.Equal(0u, bus.ReadMemory32(interrupts) & completion);
            Assert.Equal(0u, bus.ReadMemory32(wave));
            Assert.Equal(triggerSelection, bus.ReadMemory32(dma + 16));
            Assert.Equal(0u, bus.ReadMemory32(dma + 24));
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(system, 0x10203040);
            bus.WriteMemory32(dma, wave);
            bus.WriteMemory32(dma + 4, system);
            bus.WriteMemory32(dma + 8, 32);
            bus.WriteMemory32(dma + 16, triggerSelection);
            bus.WriteMemory32(dma + 20, 1);
            bus.WriteMemory32(0xA05F80CC, (3u << 16) | 1u);
            bus.WriteMemory32(0xA05F6950, scanIn);
            Assert.Equal(0u, bus.ReadMemory32(interrupts) & scanIn);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AicaLongG2DmaDefersCompletionUntilScheduledDeadline(bool useDynarec)
    {
        const uint wave = 0x00804000;
        const uint system = 0x0C002000;
        const uint dma = 0xA05F7800;
        const uint interruptStatus = 0xA05F6900;
        const uint completion = 1u << 15;
        const uint length = 4096;
        const int expectedCycles = (int)length * 4;
        const int samplingMargin = 1024;
        const uint resetPc = 0xA0000000;
        const int vector = 0x600;
        (uint Start, uint Interrupt, uint Length, uint Source, uint Destination, uint Suspension, uint First, uint Last)?
            initial = null, immediate = null, beforeCompletion = null, afterCompletion = null;
        uint? suspensionBeforeCompletion = null;

        (uint, uint, uint, uint, uint, uint, uint, uint) Snapshot()
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            return (bus.ReadMemory32(dma + 24), bus.ReadMemory32(interruptStatus) & completion,
                bus.ReadMemory32(dma + 8), bus.ReadMemory32(dma + 4), bus.ReadMemory32(dma),
                bus.ReadMemory32(dma + 28) & 0x11u, bus.ReadMemory32(wave), bus.ReadMemory32(wave + length - 4));
        }

        WithSyntheticBoot([0xD001, 0x400E, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            Assert.Equal((0u, 0u, 0x80000000u | length, system, wave, 0u, 0u, 0u), initial);
            Assert.Equal((1u, 0u, 0x80000000u | length, system, wave, 0u, 0x10203040u, 0xABCDEF01u), immediate);
            Assert.Equal(immediate, beforeCompletion);
            // ReadSbAdst returns one once after completion, consuming its polling latch.
            Assert.Equal((1u, completion, 0u, system + length, wave + length, 0x11u, 0x10203040u, 0xABCDEF01u), afterCompletion);
            Assert.Equal(1u, suspensionBeforeCompletion);
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0u, bus.ReadMemory32(dma + 24));
            Assert.Equal(0x11u, bus.ReadMemory32(dma + 28) & 0x11u);
            Assert.Equal(0x10203040u, bus.ReadMemory32(wave));
            Assert.Equal(0xABCDEF01u, bus.ReadMemory32(wave + length - 4));
            Assert.Equal(wave + length, bus.ReadMemory32(dma));
            Assert.Equal(system + length, bus.ReadMemory32(dma + 4));
            Assert.Equal(0x320u, bus.ReadMemory32(0xFF000028));
            Assert.Equal(resetPc + 4, bus.Spc);
            Assert.Equal(1u, bus.Registers[3]);
            Assert.Equal(resetPc + vector + 2, bus.ProgramCounter);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), 0x40000000);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(vector), 0xE301);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(vector + 2), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(vector + 4), 0x0009);
        }, () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.Vbr = resetPc;
            bus.WriteMemory32(0xA05F6930, completion);
            bus.WriteMemory32(system, 0x10203040);
            bus.WriteMemory32(system + length - 4, 0xABCDEF01);
            bus.WriteMemory32(dma, wave);
            bus.WriteMemory32(dma + 4, system);
            bus.WriteMemory32(dma + 8, 0x80000000u | length);
            bus.WriteMemory32(dma + 20, 1);
            initial = Snapshot();
            bus.WriteMemory32(dma + 24, 1);
            immediate = Snapshot();
            int before = bus.RegisterTimer(0, (_, _, _, _) =>
            {
                beforeCompletion = Snapshot();
                bus.WriteMemory32(dma + 28, 1);
                suspensionBeforeCompletion = bus.ReadMemory32(dma + 28) & 0x11u;
                return 0;
            });
            int after = bus.RegisterTimer(0, (_, _, _, _) =>
            {
                afterCompletion = Snapshot();
                return 0;
            });
            bus.RequestTimer(before, expectedCycles - samplingMargin);
            bus.RequestTimer(after, expectedCycles + samplingMargin);
        });
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ExternalG2DmaSignalsCompletionWithoutAPeripheral(int channel)
    {
        const uint ram = 0x0C002000;
        const uint peripheral = 0x01000000;
        const uint length = 32;
        const uint normalInterrupts = 0xA05F6900;
        const uint errorInterrupts = 0xA05F6908;
        uint dma = 0xA05F7800u + (uint)channel * 0x20;
        uint completion = 1u << (15 + channel);
        uint timeout = 1u << (23 + channel);
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(ram, 0x12345678);
            bus.WriteMemory32(0xA05F78BC, 0x4659007F);
            bus.WriteMemory32(0xA05F7890, length);
            bus.WriteMemory32(dma, peripheral);
            bus.WriteMemory32(dma + 4, ram);
            bus.WriteMemory32(dma + 8, length);
            bus.WriteMemory32(dma + 12, 1);
            bus.WriteMemory32(dma + 20, 1);
            Assert.Equal(0u, bus.ReadMemory32(normalInterrupts) & completion);
            bus.WriteMemory32(dma + 24, 1);

            Assert.Equal(0u, bus.ReadMemory32(dma + 24));
            Assert.Equal(0u, bus.ReadMemory32(dma + 8));
            Assert.Equal(peripheral + length, bus.ReadMemory32(dma));
            Assert.Equal(ram + length, bus.ReadMemory32(dma + 4));
            Assert.Equal(0u, bus.ReadMemory32(errorInterrupts) & timeout);
            Assert.Equal(completion, bus.ReadMemory32(normalInterrupts) & completion);
            bus.WriteMemory32(normalInterrupts, completion);
            Assert.Equal(0u, bus.ReadMemory32(normalInterrupts) & completion);
        });
    }

    private static object? FindCompiledBlock(uint physicalAddress)
    {
        const System.Reflection.BindingFlags internalStatic =
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        const System.Reflection.BindingFlags internalInstance =
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        Type driverType = typeof(Sh4FirmwareContext).Assembly.GetType(
            "RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4RecompilerDriver", throwOnError: true)!;
        object driver = driverType.GetProperty("Current", internalStatic)!.GetValue(null)!;
        object manager = driverType.GetProperty("BlockManager", internalInstance)!.GetValue(driver)!;
        return manager.GetType().GetMethod("GetBlock", [typeof(uint)])!.Invoke(manager, [physicalAddress]);
    }

    private static void EnableSyntheticMmu()
    {
        var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
        cpu.SetBootStatus(0x600000F0, false, 0x00040001);
        ReadOnlySpan<byte> kernelSignature = System.Text.Encoding.Unicode.GetBytes("SH-4 Kernel");
        kernelSignature.CopyTo(cpu.AddressSpace.GetMemory(0x8C0110A8, (uint)kernelSignature.Length));
        cpu.WriteMemory32(0xFF000010, 1);
        Assert.True(cpu.MmuEnabled);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SchedulerPreservesSlotOrderAndJitterForSimultaneousEvents(bool useDynarec)
    {
        const int deadline = 1000;
        var delivered = new List<(int Tag, int Interval, int Jitter)>();
        int Callback(int tag, int interval, int jitter, nint argument)
        {
            delivered.Add((tag, interval, jitter));
            return 0;
        }

        WithSyntheticBoot([0xAFFE, 0x0009], useDynarec, core =>
        {
            Assert.Collection(delivered,
                first =>
                {
                    Assert.Equal(1, first.Tag);
                    Assert.Equal(deadline, first.Interval);
                    Assert.InRange(first.Jitter, 0, 448);
                },
                second => Assert.Equal((2, deadline, delivered[0].Jitter), second),
                third =>
                {
                    Assert.Equal(3, third.Tag);
                    Assert.Equal(deadline * 4, third.Interval);
                    Assert.InRange(third.Jitter, 0, 448);
                });
            delivered.Clear();
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            int current = -1, last = -1, replacement = -1;
            current = cpu.RegisterTimer(4, (tag, interval, jitter, argument) =>
            {
                delivered.Add((tag, interval, jitter));
                cpu.UnregisterTimer(last);
                cpu.UnregisterTimer(current);
                replacement = cpu.RegisterTimer(6, Callback);
                cpu.RequestTimer(replacement, 32);
                return 200;
            });
            last = cpu.RegisterTimer(5, Callback);
            try
            {
                cpu.RequestTimer(current, deadline);
                cpu.RequestTimer(last, deadline);
                core.RunFrame();
                Assert.Equal(new[] { 4, 6 }, delivered.Select(item => item.Tag));
            }
            finally
            {
                if (replacement >= 0)
                    cpu.UnregisterTimer(replacement);
            }
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            int first = cpu.RegisterTimer(1, Callback);
            int second = cpu.RegisterTimer(2, Callback);
            int third = cpu.RegisterTimer(3, Callback);
            cpu.RequestTimer(third, deadline * 4);
            cpu.RequestTimer(second, deadline);
            cpu.RequestTimer(first, deadline);
        });
    }

    private static void WithSyntheticBoot(ushort[] program, bool useDynarec, Action<ManagedCore> verify, Action<byte[]>? initializeRom = null, Action? beforeFrame = null, string? armMode = null, bool supplyFlash = true, string? dspMode = null, Action<byte[]>? initializeFlash = null, bool threadedRendering = false, Action<ManagedCore, SegaMachine>? verifyVideoSubscribers = null, Action? afterDispose = null)
    {
        string directory = Directory.CreateTempSubdirectory("rml-dreamcast-boot-").FullName;
        try
        {
            string bootPath = Path.Combine(directory, "synthetic-boot.bin");
            string flashPath = Path.Combine(directory, "synthetic-flash.bin");
            var rom = new byte[2 * 1024 * 1024];
            for (int i = 0; i < program.Length; i++)
                BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * sizeof(ushort)), program[i]);
            initializeRom?.Invoke(rom);
            File.WriteAllBytes(bootPath, rom);
            var flash = new byte[128 * 1024];
            Array.Fill(flash, byte.MaxValue);
            initializeFlash?.Invoke(flash);
            if (supplyFlash)
                File.WriteAllBytes(flashPath, flash);

            var firmware = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [SegaFirmware.All.Single(slot => slot.FileName == SegaFirmware.DreamcastBootRom).FieldId] = bootPath
            };
            if (supplyFlash)
                firmware[SegaFirmware.All.Single(slot => slot.FileName == SegaFirmware.DreamcastFlashRom).FieldId] = flashPath;
            var options = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [OptionConstants.DreamcastRendererKey] = "Direct3D11",
                [OptionConstants.DreamcastThreadedRenderingKey] = threadedRendering ? "enabled" : "disabled"
            };
            if (dspMode is not null)
                options["segaemu_" + OptionConstants.DreamcastDsp] = dspMode;
            if (armMode is not null)
                options["segaemu_" + OptionConstants.DreamcastArm7] = armMode;
            var core = new ManagedCore { DreamcastUseDynarec = useDynarec };
            SegaMachine? owner = null;
            bool verified = false;
            try
            {
                var configuration = new MachineConfiguration(ModelConstants.Dreamcast, "segaemu", options,
                    FirmwarePaths: firmware);
                string session = Path.Combine(directory, "session");
                core.Initialize(configuration, session);
                beforeFrame?.Invoke();
                core.RunFrame();
                verify(core);
                if (verifyVideoSubscribers is not null)
                {
                    owner = new SegaMachine(Guid.NewGuid(), configuration, core, [], session, deleteSession: _ => { });
                    verifyVideoSubscribers(core, owner);
                }
                verified = true;
            }
            finally
            {
                if (owner is not null) owner.DisposeAsync().AsTask().GetAwaiter().GetResult();
                else core.Dispose();
                if (verified) afterDispose?.Invoke();
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(511)]
    [InlineData(512)]
    public void AicaPartialAudioResumesAtTheExactStereoSample(int cut)
    {
        var previousSink = global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.SampleOutput;
        var field = typeof(DreamcastAudioOutput).GetField("_submit", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        var previous = (DreamcastAudioOutput.SubmitSamples?)field.GetValue(null);
        using var original = new MemoryStream();
        using (var writer = new BinaryWriter(original, System.Text.Encoding.UTF8, true))
            DreamcastAudioOutput.WritePendingSamples(writer);
        var output = new List<short>();
        try
        {
            DreamcastAudioOutput.Bind(samples => output.AddRange(samples.ToArray()));
            void Emit(int index) => DreamcastAudioOutput.WriteSample((short)(-index - 1), (short)(index + 1));
            for (int i = 0; i < cut; i++)
                Emit(i);
            using var state = new MemoryStream();
            using (var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, true))
                DreamcastAudioOutput.WritePendingSamples(writer);
            output.Clear();
            for (int i = cut; i < cut + 1024; i++)
                Emit(i);
            short[] continuous = output.ToArray();
            output.Clear();
            DreamcastAudioOutput.Reset();
            state.Position = 0;
            using (var reader = new BinaryReader(state, System.Text.Encoding.UTF8, true))
                DreamcastAudioOutput.ReadPendingSamples(reader);
            for (int i = cut; i < cut + 1024; i++)
                Emit(i);
            Assert.Equal(2048, continuous.Length);
            Assert.Equal(continuous, output.ToArray());
            Assert.Contains(continuous, sample => sample != 0);
        }
        finally
        {
            DreamcastAudioOutput.Bind(previous);
            original.Position = 0;
            using var reader = new BinaryReader(original, System.Text.Encoding.UTF8, true);
            DreamcastAudioOutput.ReadPendingSamples(reader);
            global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.SampleOutput = previousSink;
        }
    }

    [Fact]
    public void VmuToneKeepsItsWaveformAndStateAndMixesOutsideTheAicaSignal()
    {
        bool enabled = DreamcastMapleVmu.SoundEnabled;
        var previousSink = global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.SampleOutput;
        var field = typeof(DreamcastAudioOutput).GetField("_submit", BindingFlags.Static | BindingFlags.NonPublic)!;
        var previous = (DreamcastAudioOutput.SubmitSamples?)field.GetValue(null);
        using var originalTone = new MemoryStream();
        using var originalOutput = new MemoryStream();
        using (var writer = new BinaryWriter(originalTone, System.Text.Encoding.UTF8, true)) DreamcastMapleVmu.SerializeTone(writer);
        using (var writer = new BinaryWriter(originalOutput, System.Text.Encoding.UTF8, true)) DreamcastAudioOutput.WritePendingSamples(writer);
        try
        {
            DreamcastMapleVmu.SoundEnabled = true;
            DreamcastMapleVmu.ResetTone();
            DreamcastMapleVmu.SetTone(8, 64);
            using var state = new MemoryStream();
            using (var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, true)) DreamcastMapleVmu.SerializeTone(writer);
            Assert.Equal(13, state.Length);
            Assert.Equal(1, state.ToArray()[0]);
            Assert.Equal(5930, BinaryPrimitives.ReadInt32LittleEndian(state.ToArray().AsSpan(9)));
            int[] samples = Enumerable.Range(0, 160).Select(_ => DreamcastMapleVmu.ReadToneSample()).ToArray();
            Assert.Equal(new[] { 16426, -11056, -8062, 16420, -16430, 290, 16418, -16424,
                8660, 10440, -16422, 15036, 2076, -16206, 16416, -6286 }, samples[128..144]);
            state.SetLength(0);
            using (var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, true)) DreamcastMapleVmu.SerializeTone(writer);
            int[] continuous = Enumerable.Range(0, 64).Select(_ => DreamcastMapleVmu.ReadToneSample()).ToArray();
            state.Position = 0;
            using (var reader = new BinaryReader(state, System.Text.Encoding.UTF8, true)) DreamcastMapleVmu.DeserializeTone(reader, 851);
            Assert.Equal(continuous, Enumerable.Range(0, 64).Select(_ => DreamcastMapleVmu.ReadToneSample()).ToArray());

            var mixed = new List<short>();
            DreamcastAudioOutput.Bind(block => mixed.AddRange(block.ToArray()));
            for (int i = 0; i < 1024; i++) global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.SampleOutput!(0, 0); // Hardware output can be completely silent.
            Assert.Equal(2048, mixed.Count);
            Assert.Contains(mixed, sample => sample != 0);
            for (int i = 0; i < mixed.Count; i += 2) Assert.Equal(mixed[i], mixed[i + 1]);
            DreamcastMapleVmu.SetTone(0, 0);
            for (int i = 0; i < 256; i++) DreamcastMapleVmu.ReadToneSample();
            Assert.Equal(0, DreamcastMapleVmu.ReadToneSample());
        }
        finally
        {
            DreamcastMapleVmu.SoundEnabled = enabled;
            originalTone.Position = 0;
            using (var reader = new BinaryReader(originalTone, System.Text.Encoding.UTF8, true)) DreamcastMapleVmu.DeserializeTone(reader, 851);
            DreamcastAudioOutput.Bind(previous);
            originalOutput.Position = 0;
            using (var reader = new BinaryReader(originalOutput, System.Text.Encoding.UTF8, true)) DreamcastAudioOutput.ReadPendingSamples(reader);
            global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.SampleOutput = previousSink;
        }
    }


}
