using System.Buffers.Binary;
using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using SegaFirmware = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants.FirmwareConstants;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu;

public sealed partial class DreamcastBootTests
{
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
            Span<uint> registers = Sh4FirmwareContext.Active.Registers;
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
            var cpu = Sh4FirmwareContext.Active;
            cpu.Registers[0] = 0x12345678;
            cpu.WriteMemory32(address, 0x89ABCDEF);
            uint programCounter = cpu.ProgramCounter;
            byte[] saved = DreamcastStateFiles.Capture();

            cpu.Registers[0] = 0;
            cpu.ProgramCounter += 2;
            cpu.WriteMemory32(address, 0);
            DreamcastStateFiles.Restore(DreamcastEmulator.Instance, saved);

            cpu = Sh4FirmwareContext.Active;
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
            var bus = Sh4FirmwareContext.Active;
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
            var bus = Sh4FirmwareContext.Active;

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
            var bus = Sh4FirmwareContext.Active;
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
    [InlineData(16777219, 0u, 16777220)]
    [InlineData(16777219, 1u, 16777218)]
    [InlineData(-16777219, 1u, -16777218)]
    [InlineData(int.MaxValue, 0u, int.MaxValue)]
    [InlineData(int.MaxValue, 0x80000u, int.MaxValue)]
    [InlineData(int.MinValue, 0x80000u, int.MinValue)]
    public void FloatAndFtrcRespectRoundingAndSignedLimits(
        int value, uint fpscr, int expected)
    {
        ushort[] program =
        [
            0xD107, 0xD208, 0x416A, 0x425A, // LDS R1,FPSCR and LDS R2,FPUL
            0xF02D, 0x066A, 0xF03D, 0x075A, 0x086A, 0xAFFE, 0x0009 // FLOAT, FTRC and read flags and result
        ];
        WithSyntheticBoot(program, true, _ =>
        {
            Span<uint> registers = Sh4FirmwareContext.Active.Registers;
            Assert.Equal((unchecked((uint)expected), fpscr, fpscr),
                (registers[7], registers[6], registers[8]));
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), fpscr);
            BinaryPrimitives.WriteInt32LittleEndian(rom.AsSpan(36), value);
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
            Sh4Machine.SetCable(cable);
            var bus = Sh4FirmwareContext.Active;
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
            Assert.Equal(cable << 8, Sh4FirmwareContext.Active.ReadMemory16(data) & 0x300);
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
            var cpu = Sh4FirmwareContext.Active;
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
    [InlineData(false, -1, 0xC0000001u, 0x40000001u)]
    [InlineData(false, -32, 0xFFFFFFFFu, 0u)]
    [InlineData(true, 33, 6u, 6u)]
    [InlineData(true, -1, 0xC0000001u, 0x40000001u)]
    [InlineData(true, -32, 0xFFFFFFFFu, 0u)]
    public void Sh4VariableShiftsUseSignedDirectionAndPreserveT(
        bool useDynarec, int count, uint arithmetic, uint logical)
    {
        ushort[] program = [0xD104, 0xD205, 0x0018, 0x6313, 0x412C, 0x432D, 0x0429, 0xAFFE, 0x0009];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            Span<uint> registers = Sh4FirmwareContext.Active.Registers;
            Assert.Equal(arithmetic, registers[1]);
            Assert.Equal(logical, registers[3]);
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
        ushort[] program = [setInitialT, 0xE1FF, 0xE200, 0x312E, 0x6413, 0x342A, 0x632A, 0x0529, 0xAFFE, 0x0009];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            Span<uint> registers = Sh4FirmwareContext.Active.Registers;
            Assert.Equal(carryIn ? 0u : uint.MaxValue, registers[1]);
            Assert.Equal(uint.MaxValue, registers[4]);
            Assert.Equal(carryIn ? uint.MaxValue : 0u, registers[3]);
            Assert.Equal(carryIn ? 1u : 0u, registers[5]);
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
            Span<uint> registers = Sh4FirmwareContext.Active.Registers;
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
    public void Sh4DelayedBranchCapturesConditionBeforeTheSlot(bool useDynarec)
    {
        WithSyntheticBoot([0xE000, 0xE1FF, 0x200C, 0x8D01, 0x210C, 0xE202, 0xE203,
            0x0329, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = Sh4FirmwareContext.Active;
            Assert.Equal(0u, cpu.Registers[3]);
            Assert.Equal(3u, cpu.Registers[2]);
            Assert.Equal(0xA0000010u, cpu.ProgramCounter);
        });
    }

    [Fact]
    public void Sh4InterpreterExecutesTheNextBranchAfterAnUntakenDelayedBranch()
    {
        WithSyntheticBoot([0x8D01, 0x8B01, 0xE201, 0xE202, 0x0000, 0xE203,
            0xAFFE, 0x0009], false, _ =>
        {
            var cpu = Sh4FirmwareContext.Active;
            Assert.Equal(0u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(3u, cpu.Registers[2]);
            Assert.Equal(0xA000000Cu, cpu.ProgramCounter);
        });
    }

    [Fact]
    public void Sh4DynarecRejectsABranchInTheDecodedDelaySlot()
    {
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() =>
            WithSyntheticBoot([0x8D01, 0x8B01, 0xE201, 0xE202, 0x0000, 0xE203,
                0xAFFE, 0x0009], true, _ => { }));
        Assert.Equal("Fatal: SH4 branch instruction in delay slot", error.Message);
    }

    [Fact]
    public void Sh4CompiledKnownIndirectCallCapturesTheTargetBeforeTheSlot()
    {
        WithSyntheticBoot([0xC701, 0x6103, 0x410B, 0x7102, 0x022A, 0xAFFE, 0x0009], true, _ =>
        {
            var cpu = Sh4FirmwareContext.Active;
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
            Span<uint> registers = Sh4FirmwareContext.Active.Registers;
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
            var cpu = Sh4FirmwareContext.Active;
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
        }, () => Sh4FirmwareContext.Active.SetBootStatus(0x600000F0, false, 0x00040001));
    }

    [Fact]
    public void Sh4DynarecRejectsAnUnknownOpcodeInTheDecodedDelaySlot()
    {
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() =>
            WithSyntheticBoot([0xA006, 0xFFFF], true, _ => { }));
        Assert.Equal("Fatal: SH4 branch instruction in delay slot", error.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4PcRelativeDelaySlotLoadsFromTheInstructionAddress(bool useDynarec)
    {
        WithSyntheticBoot([0xA006, 0xD001], useDynarec, _ =>
        {
            var cpu = Sh4FirmwareContext.Active;
            Assert.Equal(0x12345678u, cpu.Registers[0]);
            Assert.Equal(0xA0000010u, cpu.ProgramCounter);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), 0x12345678);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(16), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(18), 0x0009);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(20), 0x87654321);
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
            Span<uint> registers = Sh4FirmwareContext.Active.Registers;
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
            var cpu = Sh4FirmwareContext.Active;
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
    [InlineData(false)]
    [InlineData(true)]
    public void LoadTlbCopiesCcnRegistersAndFastFlushPreservesEntry(bool useDynarec)
    {
        const uint entryAddress = 0xF6000500;
        const uint entryData = 0xF7000500;
        const uint virtualPage = 0x00345027;
        const uint physicalPageAndFlags = 0x0C001174;
        const uint mmucr = 0xFF000010;
        WithSyntheticBoot([0x0038, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = Sh4FirmwareContext.Active;
            Assert.Equal(virtualPage | 0x300u, cpu.ReadMemory32(entryAddress));
            Assert.Equal(physicalPageAndFlags, cpu.ReadMemory32(entryData));

            cpu.WriteMemory32(mmucr, 4);
            Assert.Equal(0u, cpu.ReadMemory32(mmucr) & 4u);
            Assert.Equal(virtualPage | 0x300u, cpu.ReadMemory32(entryAddress));
            Assert.Equal(physicalPageAndFlags, cpu.ReadMemory32(entryData));
        }, beforeFrame: () =>
        {
            var cpu = Sh4FirmwareContext.Active;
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
            var cpu = Sh4FirmwareContext.Active;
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
    [InlineData(false)]
    [InlineData(true)]
    public void FastMmuTranslatesInstructionsAndData(bool useDynarec)
    {
        const uint virtualPage = 0x00400000;
        const uint physicalPage = 0x0C002000;
        const uint uncachedRam = 0xAC002000;
        WithSyntheticBoot([0xD101, 0x412B, 0x0009], useDynarec, _ =>
        {
            var cpu = Sh4FirmwareContext.Active;
            Assert.Equal(0xE3006212u, cpu.Registers[2]);
            Assert.Equal(0u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(virtualPage + 6, cpu.ProgramCounter);
            Assert.Equal(0u, cpu.ReadMemory32(uncachedRam));
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), virtualPage);
        }, () =>
        {
            var cpu = Sh4FirmwareContext.Active;
            cpu.WriteMemory32(uncachedRam, 0xE3006212);
            cpu.WriteMemory16(uncachedRam + 4, 0x2132);
            cpu.WriteMemory16(uncachedRam + 6, 0xAFFE);
            cpu.WriteMemory16(uncachedRam + 8, 0x0009);
            cpu.WriteMemory32(0xF6000000, virtualPage | 0x100u);
            cpu.WriteMemory32(0xF7000000, physicalPage | 0x100u);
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
            0xD10A, 0x411E, 0xE080, 0xC0FF, 0xE004, 0xE280, 0x0125, 0x031D,
            0xCF01, 0xCC01, 0xC502, 0x6403, 0x8414, 0x6503, 0xC4FF, 0x0602, 0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            var cpu = Sh4FirmwareContext.Active;
            Assert.Equal((ushort)0xFF81, cpu.ReadMemory16(0xAC000004));
            Assert.Equal(0xFFFFFF80u, cpu.Registers[3]);
            Assert.Equal(0xFFFFFF81u, cpu.Registers[4]);
            Assert.Equal(0xFFFFFF81u, cpu.Registers[5]);
            Assert.Equal(0xFFFFFF80u, cpu.Registers[0]);
            Assert.Equal(0u, cpu.Registers[6] & 1u);
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x2C), 0x8C000000));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4LoadStatusIncrementsTheAddressInTheOutgoingRegisterBank(bool useDynarec)
    {
        WithSyntheticBoot([0xD007, 0xE255, 0x428E, 0x0009, 0x4007, 0x0182, 0x0202, 0xAFFE, 0x0009],
            useDynarec, _ =>
            {
                var cpu = Sh4FirmwareContext.Active;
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
            var cpu = Sh4FirmwareContext.Active;
            Assert.Equal(0xA0000014u, cpu.ProgramCounter);
            Assert.Equal(0x700000F0u, cpu.Registers[4]);
            Assert.Equal(7u, cpu.Registers[3]);
            Assert.Equal(7u, cpu.ReadMemory32(0x0C000000));
            Assert.Equal(7u, cpu.ReadMemory32(0x0D000000));
            Assert.Equal(7u, cpu.ReadMemory32(0xAC000000));
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x18), 0x8C000000), () =>
        {
            var cpu = Sh4FirmwareContext.Active;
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
            var bus = Sh4FirmwareContext.Active;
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

    [Fact]
    public void AicaDividedTimerLatchesExternalInterruptUntilSourceIsCleared()
    {
        const uint timerA = 0xA0702890;
        const uint mainEnable = 0xA07028B4;
        const uint mainPending = 0xA07028B8;
        const uint mainClear = 0xA07028BC;
        const uint soundPending = 0xA07028A0;
        const uint externalStatus = 0xA05F6904;
        const uint timerFlag = 1u << 6;
        const uint sampleFlag = 1u << 10;
        const uint aicaExternal = 2;
        const uint resetPc = 0xA0000000;
        const int interruptVector = 0x600;
        uint[] observed = new uint[12];
        int observations = 0;
        WithSyntheticBoot([0xD001, 0x400E, 0xAFFE, 0x0009], false, _ =>
        {
            Assert.Equal(2, observations);
            Assert.Equal(
                new uint[] { 0x01FF, sampleFlag, 0, 0x0100, sampleFlag | timerFlag,
                    sampleFlag | timerFlag, aicaExternal, aicaExternal, 0, sampleFlag,
                    sampleFlag | timerFlag, 1u << 30 },
                observed);
            var cpu = Sh4FirmwareContext.Active;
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
            var bus = Sh4FirmwareContext.Active;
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
                bus.WriteMemory32(externalStatus, aicaExternal);
                observed[7] = bus.ReadMemory32(externalStatus) & aicaExternal;
                bus.WriteMemory8(mainClear, (byte)timerFlag);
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

    [Fact]
    public void PowerVrManualDmaCopiesPaletteAndSignalsCompletion()
    {
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            const uint ram = 0x8C002000;
            const uint palette = 0xA05F9000;
            const uint dmaStart = 0xA05F7C18;
            const uint interruptStatus = 0xA05F6900;
            const uint dmaEnd = 1u << 11;
            var bus = Sh4FirmwareContext.Active;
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
    [InlineData(false)]
    [InlineData(true)]
    public void PowerVrVBlankInterruptsLatchAndAcknowledgeIndependently(bool useDynarec)
    {
        const uint blankInterruptLines = 0xA05F80CC;
        const uint normalInterrupts = 0xA05F6900;
        const uint scanIn = 1u << 3;
        const uint scanOut = 1u << 4;
        const uint scanInterrupts = scanIn | scanOut;
        const uint resetPc = 0xA0000000;
        const int interruptVector = 0x600;
        WithSyntheticBoot([0xD001, 0x400E, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var bus = Sh4FirmwareContext.Active;
            Assert.Equal(0x320u, bus.ReadMemory32(0xFF000028));
            Assert.Equal(resetPc + 4, bus.Spc);
            Assert.Equal(1u, bus.Registers[3] & 0x3FF);
            Assert.Equal(scanInterrupts, bus.ReadMemory32(normalInterrupts) & scanInterrupts);
            bus.WriteMemory32(normalInterrupts, scanIn);
            Assert.Equal(scanOut, bus.ReadMemory32(normalInterrupts) & scanInterrupts);
            bus.WriteMemory32(normalInterrupts, scanOut);
            Assert.Equal(0u, bus.ReadMemory32(normalInterrupts) & scanInterrupts);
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
            var bus = Sh4FirmwareContext.Active;
            bus.Vbr = resetPc;
            bus.WriteMemory32(blankInterruptLines, (3u << 16) | 1u);
            bus.WriteMemory32(0xA05F6930, scanIn);
            Assert.Equal(0u, bus.ReadMemory32(normalInterrupts) & scanInterrupts);
        });
    }

    [Fact]
    public void PowerVrScanClockAndInterlaceUpdateTheFrameRate()
    {
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            const uint frameBufferReadControl = 0xA05F8044;
            const uint scanControl = 0xA05F80D0;
            const uint scanLoad = 0xA05F80D8;
            const uint pixelClockSelect = 1u << 23;
            const uint interlace = 1u << 4;
            const int mainClock = 200_000_000;
            const int lines = 4;
            const int fullClockLineCycles = 200;
            var bus = Sh4FirmwareContext.Active;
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
            var bus = Sh4FirmwareContext.Active;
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
            var bus = Sh4FirmwareContext.Active;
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
            var bus = Sh4FirmwareContext.Active;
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

            var bus = Sh4FirmwareContext.Active;
            bus.WriteMemory32(0xA05F8040, 0x00123456);
            bus.WriteMemory32(0xA05F80E8, 8);
            bus.WriteMemory32(framebuffer + 4, 0);
            for (int frame = 0; frame < 4 && core.LatestVideoFrame?.Sequence == video.Sequence; frame++)
                core.RunFrame();

            var blanked = Assert.IsType<VideoFrame>(core.LatestVideoFrame);
            Assert.NotEqual(video.Sequence, blanked.Sequence);
            int center = (blanked.Height / 2) * blanked.Pitch + (blanked.Width / 2) * sizeof(uint);
            Assert.Equal(0x00123456u, BinaryPrimitives.ReadUInt32LittleEndian(blanked.Pixels.Span[center..]) & 0x00FFFFFFu);
        }, beforeFrame: () =>
        {
            var bus = Sh4FirmwareContext.Active;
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
            var cpu = Sh4FirmwareContext.Active;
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
            var cpu = Sh4FirmwareContext.Active;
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
            var cpu = Sh4FirmwareContext.Active;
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
            var cpu = Sh4FirmwareContext.Active;
            cpu.WriteMemory32(0xFF000038, 0x0C);
            cpu.WriteMemory32(ram, originalInstructions);
            cpu.WriteMemory16(ram + 4, 0x0009);
        });
    }

    [Fact]
    public void DynarecExecutesCodeChangedThroughAnotherRamMirror()
    {
        const uint code = 0x8C002000;
        const uint mirror = 0xAD002000;
        WithSyntheticBoot([0xD101, 0x412B, 0x0009], true, core =>
        {
            var cpu = Sh4FirmwareContext.Active;
            Assert.Equal(3u, cpu.Registers[0]);

            cpu.WriteMemory8(mirror + 0x80, 42);
            core.RunFrame();
            Assert.Equal(42, cpu.ReadMemory8(code + 0x80));
            Assert.Equal(3u, cpu.Registers[0]);

            cpu.WriteMemory8(mirror, 9);
            core.RunFrame();
            Assert.Equal((ushort)0xE009, cpu.ReadMemory16(code));
            Assert.Equal(11u, cpu.Registers[0]);
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), code), () =>
        {
            var cpu = Sh4FirmwareContext.Active;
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
            var cpu = Sh4FirmwareContext.Active;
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
            uint result = useDynarec ? 6u : 5u;
            Assert.Equal(result, cpu.Registers[0]);
            Assert.Equal(result, cpu.Registers[13]);
            Assert.Equal(useDynarec ? 0u : 1u, cpu.Registers[12]);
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
                var cpu = Sh4FirmwareContext.Active;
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
            var cpu = Sh4FirmwareContext.Active;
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
    public void FloatingTransfersPreserveWordsAndSelectTheAlternateRegisterBank(bool useDynarec)
    {
        const uint source = 0x8C002004;
        const uint destination = 0x8C002020;
        ushort[] program =
        [
            0xD107, 0xD208, 0x066A, 0xF019, 0xF3FD, 0xF319,
            0xF23A, 0xFBFD, 0xF21D, 0x045A, 0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            var cpu = Sh4FirmwareContext.Active;
            Assert.Equal(0x00040001u, cpu.Registers[6]);
            Assert.Equal(source + 12, cpu.Registers[1]);
            Assert.Equal(0x12345678u, cpu.ReadMemory32(destination));
            Assert.Equal(0x400ABCDEu, cpu.ReadMemory32(destination + 4));
            Assert.Equal(0x12345678u, cpu.Registers[4]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), source);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(36), destination);
        }, () =>
        {
            var cpu = Sh4FirmwareContext.Active;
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
            var cpu = Sh4FirmwareContext.Active;
            Assert.Equal(wide ? 0x3FD55555u : 0x3EAAAAAAu, cpu.Registers[4]);
            Assert.Equal(wide ? 0x55555555u : 0u, cpu.Registers[5]);
            Assert.Equal(fpscr, cpu.Registers[6]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(96), source);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(100), fpscr);
        }, () =>
        {
            var cpu = Sh4FirmwareContext.Active;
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
            var cpu = Sh4FirmwareContext.Active;
            Assert.Equal(6f, BitConverter.UInt32BitsToSingle(cpu.Registers[4]));
            Assert.Equal(8f, BitConverter.UInt32BitsToSingle(cpu.Registers[5]));
            Assert.Equal(12f, BitConverter.UInt32BitsToSingle(cpu.Registers[6]));
            Assert.Equal(1f, BitConverter.UInt32BitsToSingle(cpu.Registers[7]));
            Assert.Equal(245f, BitConverter.UInt32BitsToSingle(cpu.Registers[8]));
            Assert.Equal(0x00040001u, cpu.Registers[9]);
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(96), source), () =>
        {
            var cpu = Sh4FirmwareContext.Active;
            float[] operands = [1, 2, 0, 0, 0, 3, 0, 0, 0, 0, 4, 0, 5, 0, 0, 1, 1, 2, 3, 1];
            for (int i = 0; i < operands.Length; i++)
                cpu.WriteMemory32(source + (uint)i * 4, BitConverter.SingleToUInt32Bits(operands[i]));
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4FscaUsesTheLowWordOfFpul(bool useDynarec)
    {
        WithSyntheticBoot(
            [0xD105, 0x415A, 0xE200, 0xFEFD, 0xFE1D, 0x035A, 0xFF1D, 0x045A, 0x056A, 0xAFFE, 0x0009],
            useDynarec, _ =>
            {
                var cpu = Sh4FirmwareContext.Active;
                Assert.Equal(0xBF800000u, cpu.Registers[3]);
                Assert.Equal(0u, cpu.Registers[4]);
                Assert.Equal(0x00040001u, cpu.Registers[5]);
            }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(24), 0xABCDC000));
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
                var cpu = Sh4FirmwareContext.Active;
                Assert.Equal(expected, cpu.Registers[3]);
                Assert.Equal(fpscr, cpu.Registers[4]);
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
            var cpu = Sh4FirmwareContext.Active;
            Assert.Equal(0x3FF6A09Eu, cpu.Registers[6]);
            Assert.Equal(0x667F3BCCu, cpu.Registers[7]);
            Assert.Equal(0x000C0001u, cpu.Registers[8]);
            Assert.Equal(0xA8800000u, cpu.Registers[9]);
            Assert.Equal(1u, cpu.Registers[10]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(96), source);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(100), 0x000C0001);
        }, () =>
        {
            var cpu = Sh4FirmwareContext.Active;
            cpu.WriteMemory32(source, 0x40000000);
            cpu.WriteMemory32(source + 8, 0x3F800001);
            cpu.WriteMemory32(source + 12, 0x3F7FFFFE);
            cpu.WriteMemory32(source + 16, 0xBF800000);
        });
    }

    private static void EnableSyntheticMmu()
    {
        var cpu = Sh4FirmwareContext.Active;
        cpu.SetBootStatus(0x600000F0, false, 0x00040001);
        ReadOnlySpan<byte> kernelSignature = System.Text.Encoding.Unicode.GetBytes("SH-4 Kernel");
        kernelSignature.CopyTo(cpu.AddressSpace.GetMemory(0x8C0110A8, (uint)kernelSignature.Length));
        cpu.WriteMemory32(0xFF000010, 1);
        Assert.True(cpu.MmuEnabled);
    }

    private static void WithSyntheticBoot(ushort[] program, bool useDynarec, Action<ManagedCore> verify, Action<byte[]>? initializeRom = null, Action? beforeFrame = null)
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
            File.WriteAllBytes(flashPath, flash);

            var firmware = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [SegaFirmware.All.Single(slot => slot.FileName == SegaFirmware.DreamcastBootRom).FieldId] = bootPath,
                [SegaFirmware.All.Single(slot => slot.FileName == SegaFirmware.DreamcastFlashRom).FieldId] = flashPath
            };
            var options = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [OptionConstants.DreamcastRendererKey] = "Direct3D11",
                [OptionConstants.DreamcastThreadedRenderingKey] = "disabled"
            };
            using var core = new ManagedCore { DreamcastUseDynarec = useDynarec };
            core.Initialize(new MachineConfiguration(ModelConstants.Dreamcast, "segaemu", options,
                FirmwarePaths: firmware), Path.Combine(directory, "session"));
            beforeFrame?.Invoke();
            core.RunFrame();

            verify(core);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
