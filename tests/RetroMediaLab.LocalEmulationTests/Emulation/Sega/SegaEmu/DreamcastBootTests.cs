using System.Buffers.Binary;
using RetroMediaLab.Chips.Controllers.Sega.Holly;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu;

public sealed class DreamcastBootTests
{
    [Fact]
    public void BootstrapFirmwareProvidesFormattedSystemPreferencesWithoutAFlashImage()
    {
        ISh4Bus bus = DreamcastMachine.CreateWithBootstrapFirmware(new byte[32 * 1024], [0x09, 0x00]);
        const uint user = 0xA021C000;
        for (int i = 0; i < 16; i++)
            Assert.Equal("KATANA_FLASH____"u8[i], bus.Read8(user + (uint)i));
        Assert.Equal((byte)2, bus.Read8(user + 16));
        Assert.Equal((ushort)5, bus.Read16(user + 64));
        Assert.Equal((byte)1, bus.Read8(user + 64 + 7));
        Assert.Equal((ushort)0x9D34, bus.Read16(user + 64 + 62));
        Assert.Equal((byte)0x7F, bus.Read8(0xA021FFC0));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4RotateInstructionsWrapTheOutgoingBitAndReportItInT(bool useDynarec)
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        byte[] instructions = [0x01, 0xE0, 0x05, 0x40, 0x04, 0x40, 0x04, 0x40, 0x05, 0x40];
        instructions.CopyTo(rom, 0);
        var machine = new DreamcastMachine(rom);

        machine.Cpu.Run(2, useDynarec);
        Assert.Equal(0x80000000u, machine.Cpu.Registers[0]);
        Assert.Equal(1u, machine.Cpu.StatusRegister & 1);
        machine.Cpu.Run(1, useDynarec);
        Assert.Equal(1u, machine.Cpu.Registers[0]);
        Assert.Equal(1u, machine.Cpu.StatusRegister & 1);
        machine.Cpu.Run(2, useDynarec);
        Assert.Equal(1u, machine.Cpu.Registers[0]);
        Assert.Equal(0u, machine.Cpu.StatusRegister & 1);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void G2ExpansionDmaTimesOutWithoutADevice(int channel)
    {
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        uint dma = 0xA05F7800 + (uint)(0x20 * channel);
        uint timeout = 1u << (23 + channel);
        const uint ram = 0x0C002000;
        bus.Write32(ram, 0x12345678);
        bus.Write32(0xA05F78BC, 0x4659007F);
        bus.Write32(0xA05F7890, 32);
        bus.Write32(dma, 0x01000000);
        bus.Write32(dma + 4, ram);
        bus.Write32(dma + 8, 32);
        bus.Write32(dma + 12, 1);
        bus.Write32(dma + 20, 1);
        bus.Write32(dma + 24, 1);

        bus.AdvanceInstructions(255);
        Assert.Equal(1u, bus.Read32(dma + 24));
        Assert.Equal(0u, bus.Read32(0xA05F6908));

        bus.AdvanceInstructions(1);
        Assert.Equal(0u, bus.Read32(dma + 24));
        Assert.Equal(timeout, bus.Read32(0xA05F6908));
        Assert.Equal(0u, bus.Read32(0xA05F6900) & (1u << (15 + channel)));
        Assert.Equal(0x12345678u, bus.Read32(ram));
        bus.Write32(0xA05F6908, timeout);
        Assert.Equal(0u, bus.Read32(0xA05F6908));
    }


    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MapleDmaReadsControllerAndReportsDisconnectedPort(bool fromVblank)
    {
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        machine.AttachController(0, new DreamcastMapleController
        {
            PressedButtons = 4,
            RightTrigger = 0x83,
            LeftTrigger = 0x21,
            AnalogX = 0x68,
            AnalogY = 0x9A
        });
        ISh4Bus bus = machine;
        const uint table = 0x0C002000;
        const uint reply = 0x0C003000;
        const uint status = 0xA05F6900;
        const uint mapleEnd = 1u << 12;
        uint[] commands = [0, reply, 0x00002001, 1, reply + 128, 0x01002009, 1,
            0x80010000, reply + 160, 0x00406001];
        for (int i = 0; i < commands.Length; i++)
            bus.Write32(table + (uint)(i * 4), commands[i]);
        bus.Write32(0xA05F6C04, table);
        bus.Write32(0xA05F6C10, fromVblank ? 1u : 0u);
        bus.Write32(0xA05F6C14, 1);
        if (fromVblank)
        {
            bus.Write32(0xA05F8044, 1 << 23);
            bus.Write32(0xA05F80D8, (3 << 16) | 26);
            bus.Write32(0xA05F80DC, (3 << 16) | 1);
            bus.AdvanceInstructions(200);
        }
        else
        {
            bus.Write32(0xA05F6C18, 1);
        }
        Assert.Equal(1u, bus.Read32(0xA05F6C18));
        Assert.Equal(0u, bus.Read32(reply));
        // Move the next vertical blank beyond the end of the transaction.
        if (fromVblank)
            bus.Write32(0xA05F80DC, 0x03FF03FF);
        bus.AdvanceInstructions(500_000);
        Assert.Equal(0x1C200005u, bus.Read32(reply));
        Assert.Equal(1u, bus.Read32(reply + 4));
        Assert.Equal(0x03200008u, bus.Read32(reply + 128));
        Assert.Equal(0x2183FFFBu, bus.Read32(reply + 136));
        Assert.Equal(0x80809A68u, bus.Read32(reply + 140));
        Assert.Equal(uint.MaxValue, bus.Read32(reply + 160));
        Assert.Equal(0u, bus.Read32(0xA05F6C18));
        Assert.Equal(mapleEnd, bus.Read32(status) & mapleEnd);
        bus.Write32(status, mapleEnd);
        Assert.Equal(0u, bus.Read32(status) & mapleEnd);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AicaG2DmaStartsOnBufferReadyOrVblank(bool fromInterrupt)
    {
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        const uint dma = 0xA05F7800;
        const uint wave = 0x00804000;
        const uint ram = 0x0C002000;
        bus.Write32(ram, 0x10203040);
        bus.Write32(dma, wave);
        bus.Write32(dma + 4, ram);
        bus.Write32(dma + 8, 32);
        bus.Write32(dma + 16, fromInterrupt ? 2u : 1u);
        bus.Write32(dma + 20, 1);
        if (fromInterrupt)
        {
            bus.Write32(dma + 24, 1);
            bus.Write32(0xA05F8044, 1 << 23);
            bus.Write32(0xA05F80D8, (3 << 16) | 26);
            bus.Write32(0xA05F80CC, (3 << 16) | 1);
            bus.Write32(0xA05F6950, 0xFFC00008);
            bus.Write32(0xA05F6954, 0xFFFFFFF0);
            Assert.Equal(8u, bus.Read32(0xA05F6950));
            Assert.Equal(0u, bus.Read32(0xA05F6954));
            bus.AdvanceInstructions(199);
            Assert.Equal(0u, bus.Read32(dma + 24));
            bus.AdvanceInstructions(1);
        }

        Assert.Equal(1u, bus.Read32(dma + 24));
        bus.AdvanceInstructions(127);
        Assert.Equal(0u, bus.Read32(wave));
        bus.AdvanceInstructions(1);
        Assert.Equal(0x10203040u, bus.Read32(wave));
        Assert.Equal(0u, bus.Read32(dma + 24));
        Assert.NotEqual(0u, bus.Read32(0xA05F6900) & (1u << 15));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PowerVrDmaCopiesPaletteAndSignalsCompletion(bool fromVblank)
    {
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        const uint ram = 0x8C002000;
        const uint palette = 0xA05F9000;
        const uint dmaEnd = 1u << 11;
        bus.Write32(ram, 0x11223344);
        bus.Write32(ram + 60, 0x55667788);
        bus.Write32(0xA05F7C00, palette);
        bus.Write32(0xA05F7C04, ram);
        bus.Write32(0xA05F7C08, 64);
        bus.Write32(0xA05F7C10, fromVblank ? 1u : 0u);
        bus.Write32(0xA05F7C14, 1);
        if (fromVblank)
        {
            bus.Write32(0xA05F8044, 1 << 23);
            bus.Write32(0xA05F80D8, (3 << 16) | 26);
            bus.Write32(0xA05F80CC, (3 << 16) | 1);
            bus.Write32(0xA05F6940, 8);
            bus.AdvanceInstructions(199);
            Assert.Equal(0u, bus.Read32(0xA05F7C18));
            bus.AdvanceInstructions(1);
        }
        else
        {
            bus.Write32(0xA05F7C18, 1);
        }

        Assert.Equal(1u, bus.Read32(0xA05F7C18));
        bus.AdvanceInstructions(16);
        Assert.Equal(0x11223344u, bus.Read32(palette));
        Assert.Equal(0u, bus.Read32(palette + 60));
        Assert.Equal(32u, bus.Read32(0xA05F7CF8));
        bus.AdvanceInstructions(16);
        Assert.Equal(0x55667788u, bus.Read32(palette + 60));
        Assert.Equal(0u, bus.Read32(0xA05F7C18));
        Assert.Equal(1u, bus.Read32(0xA05F7C14));
        Assert.Equal(dmaEnd, bus.Read32(0xA05F6900) & dmaEnd);
        bus.Write32(0xA05F6900, dmaEnd);
        Assert.Equal(0u, bus.Read32(0xA05F6900) & dmaEnd);
    }

    [Fact]
    public void PowerVrDmaHonorsProtectedRamRange()
    {
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        const uint ramStart = 0x8C0FFFE0;
        const uint palette = 0xA05F9000;
        const uint errors = 0xA05F6908;
        const uint protection = 0xA05F7C80;
        const uint start = 0xA05F7C18;

        bus.Write32(ramStart, 0x11223344);
        bus.Write32(ramStart + 32, 0x55667788);
        bus.Write32(protection, 0x67024040);
        bus.Write32(protection, 0x00007F00);
        bus.Write32(0xA05F7C00, palette);
        bus.Write32(0xA05F7C08, 64);
        bus.Write32(0xA05F7C14, 1);

        bus.Write32(0xA05F7C04, ramStart + 32);
        bus.Write32(start, 1);
        Assert.Equal(0u, bus.Read32(start));
        Assert.Equal(1u << 6, bus.Read32(errors));
        bus.Write32(errors, 1u << 6);

        bus.Write32(0xA05F7C04, ramStart);
        bus.Write32(start, 1);
        bus.AdvanceInstructions(32);
        Assert.Equal(0x11223344u, bus.Read32(palette));
        Assert.Equal(0u, bus.Read32(palette + 32));
        Assert.Equal(32u, bus.Read32(0xA05F7CF8));
        Assert.Equal(1u << 7, bus.Read32(errors));
        Assert.Equal(0u, bus.Read32(start));
        Assert.Equal(0u, bus.Read32(0xA05F6900) & (1u << 11));

        bus.Write32(protection, 0x67027F00);
        bus.Write32(start, 1);
        bus.AdvanceInstructions(32);
        Assert.Equal(0x55667788u, bus.Read32(palette + 32));
    }

    [Fact]
    public void HollyBusControlMasksWritesAndReportsIdleStatus()
    {
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        (uint Address, uint Initial, uint AfterWrite)[] registers =
        [
            (0xA05F6840, 0, 1), (0xA05F6844, 0, 31), (0xA05F6848, 0, 15), (0xA05F684C, 0, 3),
            (0xA05F6880, 8, 8), (0xA05F688C, 0, 0), (0xA05F689C, 0xB, 0xB), (0xA05F68A0, 0, 0x80000000)
        ];
        foreach (var (address, initial, afterWrite) in registers)
        {
            Assert.Equal(initial, bus.Read32(address));
            bus.Write32(address, uint.MaxValue);
            Assert.Equal(afterWrite, bus.Read32(address));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HollySortDmaFollowsLinksAndSubmitsEveryBurst(bool wideShifted)
    {
        var ram = new byte[1024];
        ram[0] = wideShifted ? (byte)4 : (byte)128;
        ram[wideShifted ? 4 : 2] = 2;
        ram[0x83] = ram[0x103] = 0x80;
        ram[0x98] = ram[0x118] = 4;
        ram[0x9C] = wideShifted ? (byte)8 : (byte)0;
        ram[0x9D] = wideShifted ? (byte)0 : (byte)1;
        ram[0x11C] = 1;
        ram[0xA0] = 0xAB;
        ram[0x120] = 0xCD;
        var received = new List<byte>();
        var dma = new HollySortDma(ram, burst => received.Add(burst[0]));
        dma.WriteRegister(0x005F6818, wideShifted ? 1u : 0u);
        dma.WriteRegister(0x005F681C, wideShifted ? 1u : 0u);
        dma.WriteRegister(0x005F6820, 1);

        Assert.Equal(1u, dma.ReadRegister(0x005F6820));
        dma.AdvanceCpuClocks(1024);

        Assert.Equal(new byte[] { 0, 0xAB, 0, 0, 0, 0xCD, 0, 0 }, received);
        Assert.Equal(0x08000020u, dma.ReadRegister(0x005F6810));
        Assert.Equal(2u, dma.ReadRegister(0x005F6860));
        Assert.True(dma.CompletionPending);
    }

    [Fact]
    public void HollySortDmaInterruptCanBeAcknowledgedThroughTheMachineBus()
    {
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        const uint sortInterrupt = 1u << 20;
        bus.Write32(0x8C012000, 2);
        bus.Write32(0xA05F6810, 0x8C012003);
        Assert.Equal(0x0C012000u, bus.Read32(0xA05F6810));
        bus.Write32(0xA05F6820, 1);
        bus.AdvanceInstructions(64);
        Assert.Equal(0u, bus.Read32(0xA05F6820));
        Assert.Equal(sortInterrupt, bus.Read32(0xA05F6900) & sortInterrupt);
        bus.Write32(0xA05F6900, sortInterrupt);
        Assert.Equal(0u, bus.Read32(0xA05F6900) & sortInterrupt);
    }

    [Fact]
    public void BootstrapFirmwareProgramsAndErasesFlashWithoutChangingFactoryData()
    {
        const uint factory = 0x1A000, user = 0x1C000, flashBase = 0xA0200000;
        const uint source = 0x8C002000;
        var flashImage = new byte[128 * 1024];
        Array.Fill(flashImage, byte.MaxValue);
        flashImage[factory] = 0x5A;
        var machine = DreamcastMachine.CreateWithBootstrapFirmware(new byte[32 * 1024], [0x09, 0x00], flashImage);
        ISh4Bus bus = machine;
        bus.Write32(0xFF00001C, 5);
        machine.Cpu.WriteOperand8(source, 0xAA);
        machine.Cpu.WriteOperand8(source + 1, 0x55);

        uint Invoke(uint command, uint offset, uint length)
        {
            uint[] registers = [0, 0, 0, 0, offset, source, length, command];
            Assert.True(bus.TryHandleFirmwareTrap(DreamcastBootstrapFirmware.FlashRomEntry,
                DreamcastBootstrapFirmware.ServiceTrap, registers, out uint result));
            return result;
        }

        Assert.Equal(2u, Invoke(2, user, 2));
        Assert.Equal((byte)0xAA, bus.Read8(flashBase + user));
        Assert.Equal((byte)0x55, bus.Read8(flashBase + user + 1));
        machine.Cpu.WriteOperand8(source, 0xF0);
        Assert.Equal(1u, Invoke(2, user, 1));
        Assert.Equal((byte)0xA0, bus.Read8(flashBase + user));

        Assert.Equal(uint.MaxValue, Invoke(2, factory - 1, 2));
        Assert.Equal(uint.MaxValue, Invoke(3, factory, 0));
        Assert.Equal(uint.MaxValue, Invoke(3, user + 1, 0));
        Assert.Equal((byte)0xFF, bus.Read8(flashBase + factory - 1));
        Assert.Equal((byte)0x5A, bus.Read8(flashBase + factory));
        Assert.Equal(0u, Invoke(3, user, 0));
        Assert.Equal(0xFFFFFFFFu, bus.Read32(flashBase + user));
    }

    [Theory]
    [InlineData(0u, 0x1A000u, 0x2000u)]
    [InlineData(1u, 0x18000u, 0x2000u)]
    [InlineData(2u, 0x1C000u, 0x4000u)]
    [InlineData(3u, 0x10000u, 0x8000u)]
    [InlineData(4u, 0u, 0x10000u)]
    [InlineData(5u, uint.MaxValue, uint.MaxValue)]
    public void BootstrapFirmwareReportsFlashPartitionBounds(uint partition, uint offset, uint length)
    {
        const uint buffer = 0x8C002000;
        var bootstrap = new byte[32 * 1024];
        ushort[] code = [0xD106, 0x6112, 0xE400, 0xD506, 0xE600, 0xE700, 0x410B, 0x0009];
        for (int i = 0; i < code.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(bootstrap.AsSpan(0x300 + i * 2), code[i]);
        BinaryPrimitives.WriteUInt16LittleEndian(bootstrap.AsSpan(0x304), (ushort)(0xE400 | partition));
        BinaryPrimitives.WriteUInt32LittleEndian(bootstrap.AsSpan(0x31C), 0x8C0000B8);
        BinaryPrimitives.WriteUInt32LittleEndian(bootstrap.AsSpan(0x320), buffer);
        var machine = DreamcastMachine.CreateWithBootstrapFirmware(bootstrap, [0x09, 0x00]);
        ISh4Bus bus = machine;
        bus.Write32(buffer, uint.MaxValue);
        bus.Write32(buffer + 4, uint.MaxValue);

        machine.Cpu.Run(21, useDynarec: true);

        Assert.Equal(length == uint.MaxValue ? uint.MaxValue : 0u, machine.Cpu.Registers[0]);
        Assert.Equal(offset, bus.Read32(buffer));
        Assert.Equal(length, bus.Read32(buffer + 4));
    }

    [Theory]
    [InlineData(false, 2u, 2u)]
    [InlineData(true, 2u, 2u)]
    [InlineData(false, 3u, uint.MaxValue)]
    [InlineData(true, 3u, uint.MaxValue)]
    public void BootstrapFirmwareReadsFlashWithinBounds(bool useDynarec, uint count, uint result)
    {
        const uint buffer = 0x8C002000;
        var bootstrap = new byte[32 * 1024];
        ushort[] code = [0xD106, 0x6112, 0xD406, 0xD507, 0xD607, 0xE701, 0x410B, 0x0009];
        for (int i = 0; i < code.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(bootstrap.AsSpan(0x300 + i * 2), code[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(bootstrap.AsSpan(0x31C), 0x8C0000B8);
        BinaryPrimitives.WriteUInt32LittleEndian(bootstrap.AsSpan(0x320), 0x1FFFE);
        BinaryPrimitives.WriteUInt32LittleEndian(bootstrap.AsSpan(0x324), buffer);
        BinaryPrimitives.WriteUInt32LittleEndian(bootstrap.AsSpan(0x328), count);
        var flash = new byte[128 * 1024];
        flash[^2] = 0x3A;
        flash[^1] = 0xCC;
        var machine = DreamcastMachine.CreateWithBootstrapFirmware(bootstrap, [0x09, 0x00], flash);
        ISh4Bus bus = machine;
        bus.Write32(buffer, 0x11223344);

        machine.Cpu.Run(21, useDynarec);

        Assert.Equal(0xAC008310u, machine.Cpu.ProgramCounter);
        Assert.Equal(0u, machine.Cpu.ExceptionEvent);
        Assert.Equal(result, machine.Cpu.Registers[0]);
        Assert.Equal(count == 2 ? 0x1122CC3Au : 0x11223344u, bus.Read32(buffer));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BootstrapFirmwareCopiesFlashSystemInfoAndReturnsItsAddress(bool useDynarec)
    {
        const uint systemInfo = 0x8C000068;
        var bootstrap = new byte[32 * 1024];
        ushort[] code = [0xD106, 0x6112, 0xE700, 0x410B, 0x0009, 0x6803, 0xE703, 0x410B, 0x0009];
        for (int i = 0; i < code.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(bootstrap.AsSpan(0x300 + i * 2), code[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(bootstrap.AsSpan(0x31C), 0x8C0000B0);
        var flash = new byte[128 * 1024];
        ReadOnlySpan<byte> identifier = "ABCD1234"u8;
        ReadOnlySpan<byte> factorySettings = "00110"u8;
        identifier.CopyTo(flash.AsSpan(0x1A056));
        factorySettings.CopyTo(flash.AsSpan(0x1A000));
        var machine = DreamcastMachine.CreateWithBootstrapFirmware(bootstrap, [0x09, 0x00], flash);
        ISh4Bus bus = machine;
        for (uint i = 0; i < 24; i++)
            bus.Write8(systemInfo + i, 0xFF);

        machine.Cpu.Run(25, useDynarec);

        Assert.Equal(0xAC008312u, machine.Cpu.ProgramCounter);
        Assert.Equal(0u, machine.Cpu.ExceptionEvent);
        Assert.Equal(0u, machine.Cpu.Registers[8]);
        Assert.Equal(systemInfo, machine.Cpu.Registers[0]);
        for (int i = 0; i < 24; i++)
        {
            byte expected = i < 8 ? identifier[i] : i < 13 ? factorySettings[i - 8] : (byte)0;
            Assert.Equal(expected, bus.Read8(systemInfo + (uint)i));
        }
    }

    [Theory]
    [InlineData(false, 0x11u)]
    [InlineData(true, 0x11u)]
    [InlineData(false, 0x18u)]
    [InlineData(true, 0x18u)]
    [InlineData(false, 0x1Eu)]
    [InlineData(true, 0x1Eu)]
    [InlineData(false, 0x1Fu)]
    [InlineData(true, 0x1Fu)]
    [InlineData(false, 0x28u)]
    [InlineData(true, 0x28u)]
    public void BootstrapFirmwareProcessesGdRomRequests(bool useDynarec, uint command)
    {
        const uint parameters = 0x8C002000;
        const uint mode = 0x8C002100;
        const uint status = 0x8C002200;
        ReadOnlySpan<byte> version = "GDC Version 1.10 1999-03-31"u8;
        var bootstrap = new byte[32 * 1024];
        ushort[] code =
        [
            0xD10A, 0x6112, 0xD40A, 0xD50B, 0xE600, 0xE700, 0x410B, 0x0009,
            0x6803, 0xE702, 0x410B, 0x0009, 0x6483, 0xD507, 0xE701, 0x410B, 0x0009
        ];
        for (int i = 0; i < code.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(bootstrap.AsSpan(0x300 + i * 2), code[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(bootstrap.AsSpan(0x32C), 0x8C0000BC);
        BinaryPrimitives.WriteUInt32LittleEndian(bootstrap.AsSpan(0x330), command);
        BinaryPrimitives.WriteUInt32LittleEndian(bootstrap.AsSpan(0x334), command == 0x18 ? 0u : parameters);
        BinaryPrimitives.WriteUInt32LittleEndian(bootstrap.AsSpan(0x338), status);
        var machine = DreamcastMachine.CreateWithBootstrapFirmware(bootstrap, [0x09, 0x00]);
        ISh4Bus bus = machine;
        bus.Write32(parameters, mode);
        bus.Write32(parameters + 4, 0x160);
        bus.Write32(parameters + 8, 0xFF);
        bus.Write32(parameters + 12, 4);
        if (command == 0x11)
        {
            machine.DiscDrive.SetDisc([new(2, 3, 45150, 45152, false)], (frame, destination) =>
            {
                destination.Span.Fill((byte)(frame - 45149));
                return true;
            });
            bus.Write32(parameters, 45150);
            bus.Write32(parameters + 4, 2);
            bus.Write32(parameters + 8, 0x8C004000);
        }
        bus.Write32(0xFF00001C, 0x23);
        bus.Write32(mode + 4, uint.MaxValue);
        bus.Write8(mode + (uint)version.Length + 1, 0xA5);
        bus.Write32(status + 8, uint.MaxValue);
        Assert.Equal(uint.MaxValue, machine.Cpu.ReadOperand32(mode + 4));
        Assert.Equal(uint.MaxValue, machine.Cpu.ReadOperand32(status + 8));

        machine.Cpu.Run(36, useDynarec);

        Assert.Equal(0xAC008322u, machine.Cpu.ProgramCounter);
        Assert.Equal(0u, machine.Cpu.ExceptionEvent);
        Assert.Equal(1u, machine.Cpu.Registers[8]);
        if (command == 0x11)
        {
            Assert.Equal(1u, machine.Cpu.Registers[0]);
            Assert.Equal(0u, bus.Read32(status + 8));
            Assert.Equal(0u, bus.Read32(0x8C004000));

            bus.AdvanceInstructions(60_000);
            Assert.Equal(1u << 14, bus.Read32(0xA05F6900) & (1u << 14));
            uint[] acknowledge = [0, 0, 0, 0, 0, 0, 0, 5];
            Assert.True(bus.TryHandleFirmwareTrap(DreamcastBootstrapFirmware.GdRomEntry,
                DreamcastBootstrapFirmware.ServiceTrap, acknowledge, out uint acknowledgeResult));
            Assert.Equal(0u, acknowledgeResult);
            Assert.Equal(0u, bus.Read32(0xA05F6900) & (1u << 14));
            Assert.Equal(4096u, bus.Read32(0xA05F74F8));

            uint[] check = [0, 0, 0, 0, 1, status, 0, 1];
            Assert.True(bus.TryHandleFirmwareTrap(DreamcastBootstrapFirmware.GdRomEntry,
                DreamcastBootstrapFirmware.ServiceTrap, check, out uint result));
            Assert.Equal(2u, result);
            Assert.Equal(4096u, bus.Read32(status + 8));
            Assert.Equal(0x01010101u, bus.Read32(0x8C0047FC));
            Assert.Equal(0x02020202u, bus.Read32(0x8C004800));
            return;
        }
        Assert.Equal(2u, machine.Cpu.Registers[0]);
        if (command == 0x1E)
        {
            Assert.Equal(0u, bus.Read32(mode));
            Assert.Equal(0xB4u, bus.Read32(mode + 4));
            Assert.Equal(0xB4u, machine.Cpu.ReadOperand32(mode + 4));
            Assert.Equal(0x19u, bus.Read32(mode + 8));
            Assert.Equal(8u, bus.Read32(mode + 12));
        }
        else if (command == 0x1F)
        {
            Assert.Equal(((byte)0, (ushort)0x160, (byte)0x39, (byte)4), machine.DiscDrive.ReadModeSettings);
        }
        else if (command == 0x28)
        {
            for (int i = 0; i < version.Length; i++)
                Assert.Equal(version[i], bus.Read8(mode + (uint)i));
            Assert.Equal((byte)2, bus.Read8(mode + (uint)version.Length));
            Assert.Equal((byte)0xA5, bus.Read8(mode + (uint)version.Length + 1));
        }
        uint transferred = command is 0x1E or 0x1F ? 10u : 0u;
        Assert.Equal(transferred, bus.Read32(status + 8));
        Assert.Equal(transferred, machine.Cpu.ReadOperand32(status + 8));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4LoadUseAndTakenBranchAdvanceTheTimerByElapsedClocks(bool useDynarec)
    {
        const uint timer = 0xFFD80000;
        var rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] code = [0xD107, 0x7101, 0x0008, 0x8B01, 0xE2FF, 0xE200, 0x7201, 0x7201];
        for (int i = 0; i < 16; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), i < code.Length ? code[i] : (ushort)9);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), 41);
        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;
        bus.Write32(timer + 8, 7);
        bus.Write32(timer + 12, 0);
        bus.Write8(timer + 4, 1);

        machine.Cpu.Run(12, useDynarec);
        Assert.Equal(42u, machine.Cpu.Registers[1]);
        Assert.Equal(2u, machine.Cpu.Registers[2]);
        Assert.Equal(0u, bus.Read32(timer + 12));
        machine.Cpu.Step();
        Assert.Equal(7u, bus.Read32(timer + 12));
    }

    [Theory]
    [InlineData(0, 0x320u)]
    [InlineData(0x80, 0x2A0u)]
    public void Sh4InterruptControlSelectsHowHollyPinsAreDecoded(int control, uint interruptEvent)
    {
        const uint icr = 0xFFD00000;
        const uint iprb = 0xFFD00008;
        var rom = new byte[DreamcastMachine.BootRomSize];
        BinaryPrimitives.WriteUInt32LittleEndian(rom, 0x400EE000); // MOV #0,R0, LDC R0,SR
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x600), 0xE929);
        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;
        bus.Write16(icr, (ushort)(control | 0x803F));
        Assert.Equal(0x8000 | control, bus.Read16(icr));
        bus.Write16(iprb, 0xFFFF);
        Assert.Equal(0xFFF0, bus.Read16(iprb));

        machine.Cpu.Run(2, useDynarec: false);
        bus.Write32(0xA05F8044, 1 << 23);
        bus.Write32(0xA05F80D8, (3 << 16) | 26);
        bus.Write32(0xA05F80CC, (3 << 16) | 1);
        bus.Write32(0xA05F6930, 1 << 3);
        bus.AdvanceInstructions(200);
        Assert.Equal(6, bus.InterruptLevel);
        machine.Cpu.Step();

        Assert.Equal(interruptEvent, machine.Cpu.InterruptEvent);
        Assert.Equal(0x29u, machine.Cpu.Registers[9]);
        machine.Cpu.Reset();
        Assert.Equal(0x8000, bus.Read16(icr));
        Assert.Equal(0, bus.Read16(iprb));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PowerVrTileFifoTreatsTheSecondHalfOfAVertexAsData(bool useDma)
    {
        const uint fifo = 0x12000000;
        const uint punchThrough = 1u << 21;
        const uint dmaDone = 1u << 19;
        const uint status = 0xA05F6900;
        const uint source = 0x0C001000;
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        bus.Write32(0xA05F8144, 0x80000000);
        uint destination = useDma ? source : fifo;
        uint[] packetHeaders = [0x84000018, 0xF0000000, 0, 0];
        for (int burst = 0; burst < packetHeaders.Length; burst++)
        {
            for (uint word = 0; word < 8; word++)
                bus.Write32(destination + (uint)burst * 32 + word * 4, word == 0 ? packetHeaders[burst] : word);
            if (!useDma && burst == 2)
                Assert.Equal(0u, bus.Read32(status) & punchThrough);
        }

        if (useDma)
        {
            bus.Write32(0xFFA00020, source);
            bus.Write32(0xFFA00028, 4);
            bus.Write32(0xFFA0002C, 0x12C1);
            bus.Write32(0xFFA00040, 0x8201);
            bus.Write32(0xA05F6800, fifo);
            bus.Write32(0xA05F6804, 128);
            bus.Write32(0xA05F6808, 1);
            bus.AdvanceInstructions(48);
            Assert.Equal(0u, bus.Read32(status) & (punchThrough | dmaDone));
            bus.AdvanceInstructions(16);
            Assert.Equal(fifo, bus.Read32(0xA05F6800));
        }

        uint expected = punchThrough | (useDma ? dmaDone : 0u);
        Assert.Equal(expected, bus.Read32(status) & (punchThrough | dmaDone));
        Assert.Equal(128, machine.Video.TileParameters.Length);
        Assert.Equal(0xF0000000u, BinaryPrimitives.ReadUInt32LittleEndian(machine.Video.TileParameters[32..]));
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(machine.Video.TileParameters[92..]));
        bus.Write32(status, expected);
        Assert.Equal(0u, bus.Read32(status) & expected);
        bus.Write32(0xA05F8144, 0x80000000);
        Assert.True(machine.Video.TileParameters.IsEmpty);
    }

    [Fact]
    public void PowerVrRenderWritesTheClippedBackgroundBeforeSignalingCompletion()
    {
        const uint target = 0xA5001000;
        const uint interruptStatus = 0xA05F6900;
        const int rowBytes = 80;
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        bus.Write32(0xA05F8020, 0x00100000);
        bus.Write32(0xA05F808C, 0x01000000);
        bus.Write32(0xA5100018, 0xFF00FC00);
        bus.Write32(0xA05F8048, 1);
        bus.Write32(0xA05F804C, 10);
        bus.Write32(0xA05F8060, 0x1000);
        bus.Write32(0xA05F8068, 0x00030002);
        bus.Write32(0xA05F806C, 0x00020001);
        bus.Write32(0xA05F6930, 7);
        bus.Write32(0xA05F8014, 1);

        Assert.Equal(4096, machine.Video.CpuClocksUntilRenderEnd);
        bus.AdvanceInstructions(4095);
        Assert.Equal(0, bus.Read16(target + rowBytes + 4));
        Assert.Equal(0u, bus.Read32(interruptStatus) & 7);

        bus.AdvanceInstructions(1);
        Assert.Equal(0x07E0, bus.Read16(target + rowBytes + 4));
        Assert.Equal(0x07E0, bus.Read16(target + rowBytes + 6));
        Assert.Equal(0x07E0, bus.Read16(target + 2 * rowBytes + 4));
        Assert.Equal(0, bus.Read16(target + rowBytes + 2));
        Assert.Equal(0, bus.Read16(target + rowBytes + 8));
        Assert.Equal(0, bus.Read16(target + 3 * rowBytes + 4));
        Assert.Equal(7u, bus.Read32(interruptStatus) & 7);
        bus.Write32(interruptStatus, 7);
        Assert.Equal(0u, bus.Read32(interruptStatus) & 7);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DreamcastFramesFollowTheScanGeneratorAndDrainAica(bool useDynarec)
    {
        var boot = new byte[DreamcastMachine.BootRomSize];
        boot[0] = 0xFE;
        boot[1] = 0xAF; // BRA back to the reset address.
        boot[2] = 0x09; // NOP in the delay slot.
        var machine = new DreamcastMachine(boot);
        ISh4Bus bus = machine;
        bus.Write32(0xA05F80DC, 0x03FF03FF);
        var samples = new short[2048];
        Assert.InRange(machine.Video.VerticalRefreshRate, 59.8, 60.0);

        int first = machine.ExecuteFrame(samples, useDynarec);
        Assert.Equal(1u, machine.Video.ScanFieldCount);
        int second = machine.ExecuteFrame(samples, useDynarec);
        Assert.Equal(2u, machine.Video.ScanFieldCount);
        Assert.Equal(0u, machine.Video.VerticalBlankCount);
        Assert.InRange(first, 736, 737);
        Assert.InRange(second, 736, 738);
        Assert.Equal(0, machine.ReadAudio(samples));
    }

    [Fact]
    public void PowerVrRenderBlendsBothTrianglesOfATexturedQuad()
    {
        const uint fifo = 0x12000000;
        const uint framebuffer = 0xA5001000;
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        bus.Write32(0xA05F8020, 0x00100000);
        bus.Write32(0xA05F808C, 0x01000000);
        bus.Write32(0xA5100018, 0xFF0000FF);
        bus.Write16(0xA4000004, 0xFC00);
        bus.Write32(0xA05F8048, 6);
        bus.Write32(0xA05F804C, 16);
        bus.Write32(0xA05F8060, 0x1000);
        bus.Write32(0xA05F8068, 0x00070000);
        bus.Write32(0xA05F806C, 0x00070000);
        bus.Write32(0xA05F8144, 0x80000000);

        void Send(params uint[] words)
        {
            for (int i = 0; i < 8; i++)
                bus.Write32(fifo + (uint)(i * 4), i < words.Length ? words[i] : 0);
        }

        void Vertex(float x, float y, bool last = false) =>
            Send(last ? 0xF0000000u : 0xE0000000u, BitConverter.SingleToUInt32Bits(x),
                BitConverter.SingleToUInt32Bits(y), 0x3F800000, 0x3E400000, 0x3D800000, 0x80FFFFFF);

        Send(0x8200000A, 0xE0000000, 0x949020C0, 0);
        Vertex(1, 1);
        Vertex(5, 1);
        Vertex(1, 5);
        Vertex(5, 5, last: true);
        Send(0);
        bus.Write32(0xA05F8014, 1);
        bus.AdvanceInstructions(machine.Video.CpuClocksUntilRenderEnd);

        const uint blended = 0xBF80007F;
        Assert.Equal(blended, bus.Read32(framebuffer + 128 + 4));
        Assert.Equal(blended, bus.Read32(framebuffer + 128 + 16));
        Assert.Equal(blended, bus.Read32(framebuffer + 4 * 128 + 16));
        Assert.Equal(0xFF0000FFu, bus.Read32(framebuffer + 4 * 128 + 20));
        Assert.Equal(7u, bus.Read32(0xA05F6900) & 7);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PowerVrYuvConvertsStoreQueueAndDmaBursts(bool dma)
    {
        const uint input = 0x12800000;
        const uint source = 0x0C000100;
        const uint texture = 0xA5000200;
        const uint counter = 0xA05F8150;
        const uint interrupts = 0xA05F6900;
        const uint yuvComplete = 1u << 6;
        const int clocksPerBurst = 16;
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        byte[] macroblock = new byte[384];
        macroblock[0] = 0x12;
        macroblock[64] = 0x34;
        macroblock[128] = 0x56;
        macroblock[129] = 0x78;
        macroblock[136] = 0x9A;
        macroblock[4] = 0xBC;
        macroblock[192] = 0xDE;
        bus.Write32(0xA05F8148, 0x200);
        bus.Write32(0xA05F814C, 0);
        bus.Write32(counter, uint.MaxValue);

        if (dma)
        {
            for (int offset = 0; offset < macroblock.Length; offset += sizeof(uint))
                bus.Write32(source + (uint)offset, BinaryPrimitives.ReadUInt32LittleEndian(macroblock.AsSpan(offset)));
            bus.Write32(0xFFA00020, source);
            bus.Write32(0xFFA00028, 12);
            bus.Write32(0xFFA0002C, 0x12C1);
            bus.Write32(0xFFA00040, 0x8201);
            bus.Write32(0xA05F6800, input);
            bus.Write32(0xA05F6804, (uint)macroblock.Length);
            bus.Write32(0xA05F6808, 1);
            bus.AdvanceInstructions(11 * clocksPerBurst);
        }
        else
        {
            for (int offset = 0; offset < macroblock.Length - 32; offset += 32)
                SubmitBurst(offset);
        }

        Assert.Equal(0u, bus.Read32(counter));
        Assert.Equal(0u, bus.Read32(interrupts) & yuvComplete);
        if (dma)
            bus.AdvanceInstructions(clocksPerBurst);
        else
            SubmitBurst(macroblock.Length - 32);

        Assert.Equal(1u, bus.Read32(counter));
        Assert.Equal(yuvComplete, bus.Read32(interrupts) & yuvComplete);
        Assert.Equal(0x78345612u, bus.Read32(texture));
        Assert.Equal(0x00349A12u, bus.Read32(texture + 32));
        Assert.Equal(0x0000DEBCu, bus.Read32(texture + 16));
        bus.Write32(interrupts, yuvComplete);
        Assert.Equal(0u, bus.Read32(interrupts) & yuvComplete);

        void SubmitBurst(int offset)
        {
            Span<uint> words = stackalloc uint[8];
            for (int i = 0; i < words.Length; i++)
                words[i] = BinaryPrimitives.ReadUInt32LittleEndian(macroblock.AsSpan(offset + i * sizeof(uint)));
            bus.WriteStoreQueueBurst(input, words);
        }
    }

    [Theory]
    [InlineData(0u, 0xA4000000u)]
    [InlineData(1u, 0xA5000000u)]
    public void HollyChannel2DmaTransfersTextureBurstsAndCanResumeAfterAbort(uint mode, uint vram)
    {
        const uint sar = 0xFFA00020;
        const uint count = 0xFFA00028;
        const uint control = 0xFFA0002C;
        const uint dmaor = 0xFFA00040;
        const uint destination = 0xA05F6800;
        const uint length = 0xA05F6804;
        const uint start = 0xA05F6808;
        const uint interrupts = 0xA05F6900;
        const uint completion = 1u << 19;
        const uint source = 0x0C000100;
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        for (uint offset = 0; offset < 64; offset += 4)
            bus.Write32(source + offset, 0xA5A50000 | offset);

        bus.Write32(0xA05F6888, mode);
        bus.Write32(0xA05F6930, completion);
        bus.Write32(sar, source);
        bus.Write32(count, 2);
        bus.Write32(control, 0x12C1);
        bus.Write32(destination, 0x13000000);
        bus.Write32(length, 64);
        bus.Write32(start, 1);
        Assert.Equal(0u, bus.Read32(start)); // DMAOR has not enabled direct transfers.
        bus.Write32(dmaor, 0x8201);
        bus.Write32(start, 1);

        bus.AdvanceInstructions(15);
        Assert.Equal(1u, bus.Read32(start));
        Assert.Equal(0u, bus.Read32(vram));
        bus.AdvanceInstructions(1);
        Assert.Equal(source + 32, bus.Read32(sar));
        Assert.Equal(1u, bus.Read32(count));
        Assert.Equal(32u, bus.Read32(length));
        Assert.Equal(0xA5A50004u, bus.Read32(vram + 4));
        Assert.Equal(0u, bus.Read32(vram + 32));

        bus.Write32(start, 0);
        bus.AdvanceInstructions(16);
        Assert.Equal(0u, bus.Read32(start));
        Assert.Equal(0u, bus.Read32(interrupts) & completion);
        bus.Write32(start, 1);
        bus.AdvanceInstructions(16);
        Assert.Equal(0u, bus.Read32(start));
        Assert.Equal(0u, bus.Read32(length));
        Assert.Equal(0x13000040u, bus.Read32(destination));
        Assert.Equal(source + 64, bus.Read32(sar));
        Assert.Equal(0u, bus.Read32(count));
        Assert.Equal(0x12C3u, bus.Read32(control));
        Assert.Equal(0xA5A50024u, bus.Read32(vram + 36));
        Assert.Equal(completion, bus.Read32(interrupts) & completion);
        Assert.Equal(6, bus.InterruptLevel);

        bus.Write32(control, 0x12C0);
        Assert.Equal(0x12C0u, bus.Read32(control));
        bus.Write32(interrupts, completion);
        Assert.Equal(0, bus.InterruptLevel);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BootstrapFirmwareRunsTheGuestMiscServiceAndReturnsToTheDisc(bool useDynarec)
    {
        const uint miscVector = 0xAC0000E0;
        const uint normalInterruptMask = 0xA05F6910;
        byte[] bootstrap = new byte[32 * 1024];
        ushort[] code = [0xD102, 0x6112, 0x410B, 0x0009, 0xE505];
        for (int i = 0; i < code.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(bootstrap.AsSpan(0x300 + i * 2), code[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(bootstrap.AsSpan(0x30C), miscVector);
        byte[] executable = new byte[2048 + 1];
        executable[2048] = 0xA5;
        var machine = DreamcastMachine.CreateWithBootstrapFirmware(bootstrap, executable);
        ISh4Bus bus = machine;
        bus.Write32(normalInterruptMask, 8);

        machine.Cpu.Run(25, useDynarec);

        Assert.Equal(0xAC00830Au, machine.Cpu.ProgramCounter);
        Assert.Equal(0x8D000000u, machine.Cpu.Registers[15]);
        Assert.Equal(5u, machine.Cpu.Registers[5]);
        Assert.Equal(0x00C0BEBCu, machine.Cpu.Registers[0]);
        Assert.Equal(0x00C0BEBCu, bus.Read32(0xA05F8040));
        Assert.Equal(0u, bus.Read32(normalInterruptMask));
        Assert.Equal(0x0C010800u, bus.Read32(0xA05F74F4));
        Assert.Equal(0xA5, bus.Read8(0x8C010800));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(3)]
    public void DreamcastVideoCableSenseUsesPortAInputPins(int cable)
    {
        const uint control = 0xFF80002C;
        const uint data = 0xFF800030;
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize],
            videoCable: (DreamcastMachine.VideoCable)cable);
        ISh4Bus bus = machine;
        Assert.Equal(cable << 8, bus.Read16(data) & 0x300);

        bus.Write16(data, 0x0102);
        Assert.Equal(cable << 8, bus.Read16(data) & 0x300);
        bus.Write32(0x1F80002C, 0x00010006); // Pin 8 and pin 1 output, pin 0 input without pull-up.
        Assert.Equal(0x00010006u, bus.Read32(control));
        Assert.Equal(((cable & 2) << 8) | 0x0102, bus.Read16(data) & 0x0303);

        machine.Cpu.Reset();
        Assert.Equal(cable << 8, bus.Read16(data) & 0x300);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4TimerUnderflowReloadsAndPicksTheHighestPriorityChannel(bool useDynarec)
    {
        const uint tmu = 0xFFD80000;
        const uint priority = 0xFFD00004;
        var rom = new byte[DreamcastMachine.BootRomSize];
        BinaryPrimitives.WriteUInt32LittleEndian(rom, 0x400EE000); // MOV #0,R0, LDC R0,SR
        for (int i = 2; i < 16; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), 0x7801);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(32), 0x0009);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x600), 0xE929);
        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;
        Assert.Equal(uint.MaxValue, bus.Read32(tmu + 12));
        bus.Write8(tmu, 0xFF);
        Assert.Equal((byte)1, bus.Read8(tmu));
        bus.Write16(priority, 0x3700);
        bus.Write32(tmu + 8, 2);
        bus.Write32(tmu + 12, 0);
        bus.Write16(tmu + 16, 0x20);
        bus.Write32(tmu + 20, 5);
        bus.Write32(tmu + 24, 0);
        bus.Write16(tmu + 28, 0x20);
        bus.Write8(0x1FD80004, 3);

        machine.Cpu.Run(16, useDynarec);

        Assert.Equal(14u, machine.Cpu.Registers[8]);
        Assert.Equal(0u, machine.Cpu.InterruptEvent);
        Assert.Equal(2u, bus.Read32(tmu + 12));
        Assert.Equal(5u, bus.Read32(tmu + 24));
        Assert.Equal((ushort)0x120, bus.Read16(tmu + 28));
        machine.Cpu.Step();
        Assert.Equal(0x420u, machine.Cpu.InterruptEvent);
        Assert.Equal(0x29u, machine.Cpu.Registers[9]);
        bus.Write16(tmu + 28, 0x20);
        Assert.Equal((ushort)0x20, bus.Read16(tmu + 28));
        machine.Cpu.Reset();
        Assert.Equal((byte)0, bus.Read8(tmu + 4));
        Assert.Equal(uint.MaxValue, bus.Read32(tmu + 12));
    }

    [Fact]
    public void Sh4SavesAndRestoresProcedureAndAccumulatorRegistersOnTheStack()
    {
        const uint stackTop = 0x8D000000;
        var rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xD117, 0xE011, 0x400A, 0xE022, 0x401A, 0xE033, 0x402A,
            0x4102, 0x4112, 0x4122, // STS.L MACH, MACL, PR to the stack in R1
            0xE000, 0x400A, 0x401A, 0x402A,
            0x4126, 0x4116, 0x4106, // LDS.L restores PR, MACL, MACH in stack order
            0x020A, 0x031A, 0x042A
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(96), stackTop);
        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;

        machine.Cpu.Run(program.Length, useDynarec: true);

        Assert.Equal(stackTop, machine.Cpu.Registers[1]);
        Assert.Equal(0x11u, bus.Read32(stackTop - 4));
        Assert.Equal(0x22u, bus.Read32(stackTop - 8));
        Assert.Equal(0x33u, bus.Read32(stackTop - 12));
        Assert.Equal(0x11u, machine.Cpu.Registers[2]);
        Assert.Equal(0x22u, machine.Cpu.Registers[3]);
        Assert.Equal(0x33u, machine.Cpu.Registers[4]);
    }

    [Fact]
    public void GdRomAudioFeedsBothAicaInputsAndResumesAtTheNextSample()
    {
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        int reads = 0;
        machine.DiscDrive.SetDisc([new(1, 2, 150, 151, true)], (_, _) => false, (frame, data) =>
        {
            Assert.Equal(150, frame);
            reads++;
            BinaryPrimitives.WriteInt16LittleEndian(data.Span, 1024);
            BinaryPrimitives.WriteInt16LittleEndian(data.Span[2..], 2048);
            BinaryPrimitives.WriteInt16LittleEndian(data.Span[4..], 3072);
            BinaryPrimitives.WriteInt16LittleEndian(data.Span[6..], 4096);
            return true;
        });

        bus.Write16(0xA0702800, 15);
        bus.Write16(0xA0702040, 0x0F1F); // External input 0 to left.
        bus.Write16(0xA0702044, 0x0F0F); // External input 1 to right.
        Send([0x20, 1, 0, 0, 150, 0, 0, 0, 0, 0, 151, 0]);
        Assert.Equal(0x83u, bus.Read8(0xA05F708C));
        bus.AdvanceInstructions(4536);
        var output = new short[2];
        Assert.Equal(1, machine.ReadAudio(output));
        Assert.Equal(new short[] { 1024, 2048 }, output);
        Assert.Equal(1024u, bus.Read16(0xA07045C0));
        Assert.Equal(2048u, bus.Read16(0xA07045C4));

        Send([0x21, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);
        bus.AdvanceInstructions(4535);
        Assert.Equal(1, machine.ReadAudio(output));
        Assert.Equal(new short[] { 0, 0 }, output);

        Send([0x20, 7, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);
        bus.AdvanceInstructions(4535);
        Assert.Equal(1, machine.ReadAudio(output));
        Assert.Equal(new short[] { 3072, 4096 }, output);
        Assert.Equal(1, reads);

        void Send(ReadOnlySpan<byte> packet)
        {
            bus.Write8(0xA05F709C, 0xA0);
            for (int offset = 0; offset < packet.Length; offset += sizeof(ushort))
                bus.Write16(0xA05F7080, BinaryPrimitives.ReadUInt16LittleEndian(packet[offset..]));
        }
    }

    [Fact]
    public void AicaDspRoutesAVoiceThroughMicrocodeAndReturnsItToTheStereoMixer()
    {
        const uint aica = 0xA0700000;
        const uint program = aica + 0x3400;
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        bus.Write16(0xA0804000, 16384);
        bus.Write16(aica + 0x2800, 15);
        bus.Write16(aica + 0x2000, 0x0F1F); // Effect 0, full level, left only.
        bus.Write16(aica + 0x3000, 0x4000); // Step 0 coefficient = 0.5.
        bus.Write16(program + 4, 0xB180); // X = MIXS[3], Y = coefficient.
        bus.Write16(program + 8, 0x0002); // No addend.
        bus.Write16(program + 0x18, 0x1002); // Step 1: send the previous accumulator to EFREG[0].
        bus.Write16(aica + 4, 0x4000);
        bus.Write16(aica + 12, 1);
        bus.Write16(aica + 0x20, 0x00F3); // Send to DSP bus 3 only.
        bus.Write16(aica + 0x28, 0x0040);
        bus.Write16(aica, 0xC200);

        bus.AdvanceInstructions(4536);
        var output = new short[2];
        Assert.Equal(1, machine.ReadAudio(output));
        Assert.Equal(new short[] { 8192, 0 }, output);
        Assert.Equal(8192, bus.Read16(aica + 0x4580));
        Assert.Equal(0, bus.Read16(aica + 0x4518));

        bus.Write16(program + 0x18, 0x1012); // Double the previous accumulator before writing EFREG[0].
        bus.AdvanceInstructions(4535);
        Assert.Equal(1, machine.ReadAudio(output));
        Assert.Equal(new short[] { 16384, 0 }, output);

        bus.Write16(program + 4, 0);
        bus.Write16(program + 8, 0);
        bus.Write16(program + 0x18, 0);
        bus.AdvanceInstructions(4535);
        Assert.Equal(1, machine.ReadAudio(output));
        Assert.Equal(new short[] { 0, 0 }, output);
    }

    [Fact]
    public void AicaDspWritesPackedDelayMemoryAndReadsItThroughItsPipeline()
    {
        const uint aica = 0xA0700000;
        const uint program = aica + 0x3400;
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        bus.Write16(aica + 0x2804, 4); // Ring base at wave RAM byte 0x2000.
        bus.Write16(aica + 0x3200, 0x100);
        bus.Write16(aica + 0x4404, 0x4000); // MEMS[0] = 0x400000.
        bus.Write16(aica + 0x3000, 0x4000);
        bus.Write16(program + 4, 0xA000); // Step 0: MEMS[0] times 0.5.
        bus.Write16(program + 8, 0x0002);
        bus.Write16(program + 0x18, 0xC002); // Step 1: table-addressed memory write.
        bus.Write16(program + 0x38, 0xA002); // Step 3: table-addressed memory read.
        bus.Write16(program + 0x54, 0x0042); // Step 5: store the read result in MEMS[1].

        bus.AdvanceInstructions(4536);
        Assert.Equal(0x0800, bus.Read16(0xA0802200));
        Assert.Equal(0x2000, bus.Read16(aica + 0x440C));
    }

    [Fact]
    public void AicaAmplitudeLfoAttenuatesAndResetsAtTheProgrammedPhase()
    {
        const uint voice = 0xA0700000;
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        bus.Write16(0xA0804000, 30000);
        bus.Write16(0xA0702800, 15);
        bus.Write16(voice + 4, 0x4000);
        bus.Write16(voice + 12, 1);
        bus.Write16(voice + 0x10, 31);
        bus.Write16(voice + 0x24, 0x0F00);
        bus.Write16(voice + 0x1C, 0xFC0F); // Reset phase, fastest frequency, square amplitude at maximum depth.
        bus.Write16(voice, 0xC200);

        bus.AdvanceInstructions(589570);
        var samples = new short[260];
        Assert.Equal(130, machine.ReadAudio(samples));
        Assert.Equal(30000, samples[127 * 2]);
        Assert.InRange(samples[128 * 2], 100, 150);
        Assert.Equal(samples[128 * 2], samples[129 * 2]);

        bus.Write8(voice + 0x1D, 0xFC); // Reset via the high byte only.
        bus.AdvanceInstructions(4535);
        Assert.Equal(1, machine.ReadAudio(samples));
        Assert.Equal(30000, samples[0]);
        Assert.Equal(30000, samples[1]);
    }

    [Theory]
    [InlineData(0, 1024)]
    [InlineData(0x81E0, 896)]
    public void AicaPitchLfoChangesTheReadPositionWithoutChangingTheOutputRate(int lfo, int expected)
    {
        const uint voice = 0xA0700000;
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        bus.Write16(0xA0804000, 0);
        bus.Write16(0xA0804002, 1024);
        bus.Write16(0xA0702800, 15);
        bus.Write16(voice + 4, 0x4000);
        bus.Write16(voice + 12, 4);
        bus.Write16(voice + 0x1C, (ushort)lfo);
        bus.Write16(voice + 0x24, 0x0F00);
        bus.Write16(voice + 0x28, 0x40);
        bus.Write16(voice, 0xC000);

        bus.AdvanceInstructions(9071);
        var samples = new short[4];
        Assert.Equal(2, machine.ReadAudio(samples));
        Assert.Equal(new short[] { 0, 0, (short)expected, (short)expected }, samples);
    }

    [Fact]
    public void AicaReportsAttackDecayAndReleaseAndKeepsOutputDuringRelease()
    {
        const uint voice = 0xA0700080;
        const uint monitor = 0xA0702810;
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        bus.Write16(0xA0804000, 30000);
        bus.Write16(0xA0702800, 15);
        bus.Write16(0xA070280C, 0x0100); // Monitor voice 1.
        bus.Write16(voice + 4, 0x4000);
        bus.Write16(voice + 12, 1);
        bus.Write16(voice + 0x10, 31 | (31 << 6)); // Fast attack and first decay, sustain the second decay.
        bus.Write16(voice + 0x14, 31 | (1 << 5)); // Fast release and a first decay level of 32.
        bus.Write16(voice + 0x24, 0x0F00);
        bus.Write16(voice, 0xC200);

        Assert.Equal(0x0280, bus.Read16(monitor));
        bus.AdvanceInstructions(4536);
        Assert.Equal(0xA000, bus.Read16(monitor));
        Assert.Equal(0x2000, bus.Read16(monitor)); // Reading the status acknowledges the loop flag.
        bus.AdvanceInstructions(4535);
        short[] first = new short[4];
        Assert.Equal(2, machine.ReadAudio(first));
        Assert.InRange(first[0], 1, 100);
        Assert.Equal(30000, first[2]);

        bus.AdvanceInstructions(45352);
        Assert.Equal(2, (bus.Read16(monitor) >> 13) & 3);
        short[] samples = new short[400];
        machine.ReadAudio(samples);
        bus.Write8(voice + 1, 0x82);
        Assert.Equal(3, (bus.Read16(monitor) >> 13) & 3);
        bus.AdvanceInstructions(750000);
        int frames = machine.ReadAudio(samples);
        Assert.True(frames > 150);
        Assert.True(samples[0] > samples[20]);
        Assert.True(samples[20] > 0);
        Assert.Equal(0, samples[(frames - 1) * 2]);
        Assert.Equal(0x7FFF, bus.Read16(monitor) & 0x7FFF);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AicaAdpcmLoopsWithTheSelectedPredictorMode(bool streaming)
    {
        const uint registers = 0xA0700000;
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        bus.Write16(0xA0804000, 0x8077); // Nibbles 7, 7, 0, 8.
        bus.Write16(registers + 0x2800, 15);
        bus.Write16(registers + 4, 0x4000);
        bus.Write16(registers + 8, 1);
        bus.Write16(registers + 12, 3);
        bus.Write16(registers + 0x24, 0x0F00);
        bus.Write16(registers + 0x28, 0x40); // Bypass attenuation to compare decoded samples.
        bus.Write16(registers, streaming ? (ushort)0xC380 : (ushort)0xC300);

        bus.AdvanceInstructions(27211);
        var output = new short[12];
        Assert.Equal(6, machine.ReadAudio(output));
        short[] expected = streaming ? [238, 808, 899, 818, 1918, 2093] : [238, 808, 899, 808, 899, 808];
        for (int frame = 0; frame < expected.Length; frame++)
        {
            Assert.Equal(expected[frame], output[frame * 2]);
            Assert.Equal(expected[frame], output[frame * 2 + 1]);
        }
    }

    [Fact]
    public void AicaAdpcmPredictorProcessesSourceSamplesSkippedByPitch()
    {
        const uint registers = 0xA0700000;
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        bus.Write16(0xA0804000, 0x8077);
        bus.Write16(registers + 0x2800, 15);
        bus.Write16(registers + 4, 0x4000);
        bus.Write16(registers + 12, 4);
        bus.Write16(registers + 0x18, 0x0800); // One octave up.
        bus.Write16(registers + 0x24, 0x0F00);
        bus.Write16(registers + 0x28, 0x40);
        bus.Write16(registers, 0xC100);

        bus.AdvanceInstructions(13606);
        var output = new short[6];
        Assert.Equal(3, machine.ReadAudio(output));
        Assert.Equal(new short[] { 238, 238, 899, 899, 0, 0 }, output);
    }

    [Theory]
    [InlineData(false, 1000, -2000, 3000)]
    [InlineData(true, 1024, -32768, 32512)]
    public void AicaPlaysPcmWithLoopingAndStereoPan(bool pcm8, int first, int second, int third)
    {
        const uint registers = 0xA0700000;
        const uint samples = 0xA0804000;
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        if (pcm8)
            bus.Write32(samples, 0x007F8004);
        else
        {
            bus.Write16(samples, 1000);
            bus.Write16(samples + 2, unchecked((ushort)-2000));
            bus.Write16(samples + 4, 3000);
        }

        bus.Write16(registers + 0x2800, 15);
        bus.Write16(registers + 4, 0x4000);
        bus.Write16(registers + 8, 1);
        bus.Write16(registers + 12, 3);
        bus.Write16(registers + 0x24, 0x0F1F); // Full send, left only.
        bus.Write16(registers + 0x28, 0x40);
        bus.Write16(registers + 0x14, 31);
        bus.Write16(registers, (ushort)(0xC200 | (pcm8 ? 0x80 : 0)));
        Assert.Equal(0, bus.Read16(registers) & 0x8000); // KYONEX self-clears.

        short[] output = new short[14];
        bus.AdvanceInstructions(4535);
        Assert.Equal(0, machine.ReadAudio(output));
        bus.AdvanceInstructions(27212); // Seven output frames in total at 44.1 kHz.
        Assert.Equal(7, machine.ReadAudio(output));
        Assert.Equal(new short[]
        {
            (short)first, 0, (short)second, 0, (short)third, 0, (short)second, 0,
            (short)third, 0, (short)second, 0, (short)third, 0
        }, output);
        Assert.Equal(0, machine.ReadAudio(output));

        bus.Write8(registers + 1, 0x82); // Key off and execute.
        bus.AdvanceInstructions(750000);
        var release = new short[400];
        int frames = machine.ReadAudio(release);
        Assert.True(frames > 150);
        Assert.Equal(0, release[(frames - 1) * 2]);
        Assert.Equal(0, release[(frames - 1) * 2 + 1]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AicaArmAcknowledgesItsLatchedFiqAndReturnsWithTheOriginalRegisters(bool returnThroughStack)
    {
        const uint wave = 0xA0800000;
        const uint reset = 0xA0702C00;
        const uint enable = 0xA070289C;
        const uint pending = 0xA07028A0;
        const uint software = 1u << 5;
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        bus.Write32(wave, 0xE3A00C01); // MOV r0, #0x100
        bus.Write32(wave + 4, 0xE3A08011); // MOV r8, #0x11 (supervisor bank)
        bus.Write32(wave + 8, 0xE321F093); // MSR CPSR_c, #0x93 (unmask FIQ)
        bus.Write32(wave + 12, 0xE5808000); // STR r8, [r0]
        bus.Write32(wave + 16, 0xEAFFFFFD); // B 0x0C
        bus.Write32(wave + 0x1C, 0xEA000007); // FIQ vector: B 0x40
        uint[] handler =
        [
            0xE59F103C, // LDR r1, [pc, #0x3C]
            0xE5912000, // LDR r2, [r1] (latched level)
            0xE5802004, // STR r2, [r0, #4]
            0xE3A08077, // MOV r8, #0x77 (FIQ bank)
            0xE5808008, // STR r8, [r0, #8]
            0xE59F102C, // LDR r1, [pc, #0x2C]
            0xE3A02020, // MOV r2, #32
            0xE5812000, // STR r2, [r1] (clear source)
            0xE3A02001, // MOV r2, #1
            0xE5812460, // STR r2, [r1, #0x460] (accept latched interrupt)
            0xE2899001, // ADD r9, r9, #1
            0xE580900C, // STR r9, [r0, #12]
            returnThroughStack ? 0xE3A0DC02u : 0xE25EF004u, // MOV sp, #0x200 or SUBS pc, lr, #4
            0xE24EE004, // SUB lr, lr, #4
            0xE92D4000, // STMDB sp!, {lr}
            0xE8FD8000, // LDMIA sp!, {pc}^ (restore CPSR)
            0,
            0x00802D00, // Level register in ARM address space
            0x008028A4  // Source clear register in ARM address space
        ];
        for (int index = 0; index < handler.Length; index++)
            bus.Write32(wave + 0x40 + (uint)index * 4, handler[index]);

        bus.Write32(0xA07028A8, software); // Level bit 0
        bus.Write32(0xA07028B0, software); // Level bit 2
        bus.Write32(enable, software);
        bus.Write32(pending, software);
        bus.Write32(0xA07028A4, software); // The ARM-side interrupt remains latched.
        bus.Write8(reset, 0);
        bus.AdvanceInstructions(1000);

        Assert.Equal(0x11u, bus.Read32(wave + 0x100));
        Assert.Equal(5u, bus.Read32(wave + 0x104));
        Assert.Equal(0x77u, bus.Read32(wave + 0x108));
        Assert.Equal(1u, bus.Read32(wave + 0x10C));
        if (returnThroughStack)
            Assert.Equal(0x0Cu, bus.Read32(wave + 0x1FC));
        bus.AdvanceInstructions(1000);
        Assert.Equal(1u, bus.Read32(wave + 0x10C));

        bus.Write32(pending, software);
        bus.AdvanceInstructions(1000);
        Assert.Equal(2u, bus.Read32(wave + 0x10C));
        Assert.Equal(0u, bus.Read32(pending) & software);
        Assert.Equal(0x11u, bus.Read32(wave + 0x100));
    }

    [Fact]
    public void AicaArmRunsFromWaveRamAndRestartsFromItsResetVector()
    {
        const uint waveRam = 0xA0800000;
        const uint reset = 0xA0702C00;
        const uint sampleWord = waveRam + 0x100;
        const uint mainPending = 0xA07028B8;
        const uint softwareInterrupt = 1u << 5;
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        uint[] program =
        [
            0xE3A00C01, // MOV r0, #0x100
            0xE5901000, // LDR r1, [r0]
            0xE2811001, // ADD r1, r1, #1
            0xE5801000, // STR r1, [r0]
            0xE59F2008, // LDR r2, [pc, #8]
            0xE3A03020, // MOV r3, #32
            0xE5823000, // STR r3, [r2]
            0xEAFFFFFE, // B .
            0x008028B8  // ARM view of MCIPD
        ];
        for (int index = 0; index < program.Length; index++)
            bus.Write32(waveRam + (uint)index * 4, program[index]);

        bus.Write32(0xA07028B4, softwareInterrupt);
        bus.Write32(0xA05F6934, 2);
        bus.AdvanceInstructions(200);
        Assert.Equal(0u, bus.Read32(sampleWord));
        bus.Write8(reset, 0);
        bus.AdvanceInstructions(8); // Fewer than one ARM clock.
        Assert.Equal(0u, bus.Read32(sampleWord));
        bus.AdvanceInstructions(192);
        Assert.Equal(1u, bus.Read32(sampleWord));
        Assert.Equal(softwareInterrupt, bus.Read32(mainPending));
        Assert.Equal(6, bus.InterruptLevel);
        bus.Write32(0xA07028BC, softwareInterrupt);
        bus.AdvanceInstructions(200);
        Assert.Equal(0, bus.InterruptLevel);

        bus.Write8(reset, 1);
        bus.AdvanceInstructions(200);
        Assert.Equal(1u, bus.Read32(sampleWord));
        bus.Write8(reset, 0);
        bus.AdvanceInstructions(200);
        Assert.Equal(2u, bus.Read32(sampleWord));
        Assert.Equal(6, bus.InterruptLevel);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AicaG2DmaMovesTimedBurstsAndInterruptsHolly(bool toSystem)
    {
        const uint wave = 0x00804000;
        const uint system = 0x0C002000;
        const uint dma = 0xA05F7800;
        const uint status = 0xA05F6900;
        const uint completion = 1u << 15;
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        uint source = toSystem ? wave : system;
        uint destination = toSystem ? system : wave;
        Assert.Equal(0x12u, bus.Read32(dma + 0x80));
        bus.Write32(dma + 0x90, 0x24);
        bus.Write32(dma + 0x94, 0x48);
        bus.Write32(dma + 0x98, 0xFF);
        bus.Write32(dma + 0x9C, 0x07);
        Assert.Equal(0x24u, bus.Read32(0x005F7890));
        Assert.Equal(0x48u, bus.Read32(dma + 0x94));
        Assert.Equal(8u, bus.Read32(dma + 0x98));
        Assert.Equal(0u, bus.Read32(dma + 0x9C));
        bus.Write32(source, 0x12345678);
        bus.Write32(source + 32, 0xABCDEF01);
        bus.Write32(0xA05F6930, completion);
        bus.Write32(dma, wave);
        bus.Write32(dma + 4, system);
        bus.Write32(dma + 8, 0x80000040);
        bus.Write32(dma + 12, toSystem ? 1u : 0u);
        bus.Write32(dma + 24, 1);
        Assert.Equal(0u, bus.Read32(dma + 24));
        bus.Write32(dma + 20, 1);
        bus.Write32(dma + 24, 1);

        Assert.Equal(128, bus.InstructionsUntilEvent);
        bus.AdvanceInstructions(127);
        Assert.Equal(0u, bus.Read32(destination));
        bus.AdvanceInstructions(1);
        Assert.Equal(0x12345678u, bus.Read32(destination));
        Assert.Equal(0u, bus.Read32(destination + 32));
        Assert.Equal(0, bus.InterruptLevel);

        bus.Write32(dma + 28, 1);
        bus.AdvanceInstructions(128);
        Assert.Equal(0u, bus.Read32(destination + 32));
        bus.Write32(dma + 28, 0);
        bus.AdvanceInstructions(128);
        Assert.Equal(0xABCDEF01u, bus.Read32(destination + 32));
        Assert.Equal(wave + 64, bus.Read32(dma));
        Assert.Equal(system + 64, bus.Read32(dma + 4));
        Assert.Equal(0u, bus.Read32(dma + 20));
        Assert.Equal(0u, bus.Read32(dma + 24));
        Assert.Equal(6, bus.InterruptLevel);
        bus.Write32(status, completion);
        Assert.Equal(0, bus.InterruptLevel);
    }

    [Fact]
    public void AicaG2DmaReportsAnIllegalEndpointThroughHolly()
    {
        const uint dma = 0xA05F7800;
        const uint error = 1u << 15;
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        bus.Write32(dma, 0x00702880); // This address is not wave RAM.
        bus.Write32(dma + 4, 0x0C002000);
        bus.Write32(dma + 8, 32);
        bus.Write32(0xA05F6928, error);
        bus.Write32(dma + 20, 1);
        bus.Write32(dma + 24, 1);
        bus.AdvanceInstructions(128);

        Assert.Equal(error, bus.Read32(0xA05F6908));
        Assert.Equal(1u << 31, bus.Read32(0xA05F6900) & 0x80008000u);
        Assert.Equal(4, bus.InterruptLevel);
        Assert.Equal(0u, bus.Read32(dma + 24));
        Assert.Equal(0u, bus.Read32(dma + 20));
        bus.Write32(0xA05F6908, error);
        Assert.Equal(0, bus.InterruptLevel);
    }

    [Fact]
    public void AicaWaveRamAndArmControlUseLittleEndianSh4BusAccesses()
    {
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        bus.Write32(0xA09FFFFC, 0x78563412);
        Assert.Equal(0x3412, bus.Read16(0x009FFFFC));
        Assert.Equal(0x78, bus.Read8(0x009FFFFF));
        bus.Write8(0xA09FFFFD, 0xAB);
        Assert.Equal(0x7856AB12u, bus.Read32(0x009FFFFC));
        Assert.Equal(0x7856AB12u, bus.Read32(0x00BFFFFC));
        bus.Write16(0xA0DFFFFE, 0x4321);
        Assert.Equal(0x4321AB12u, bus.Read32(0x00FFFFFC));

        bus.Write32(0xA0702000, 0x78563412);
        bus.Write8(0xA0702001, 0xAB);
        Assert.Equal(0xAB12u, bus.Read32(0x00702000));
        Assert.Equal(0u, bus.Read16(0x00702002));

        bus.Write32(0xA0702C00, 0xFFFF6DFF);
        Assert.Equal(0x6D01u, bus.Read32(0x00702C00));
        bus.Write8(0xA0702C00, 0);
        Assert.Equal(0x6D00, bus.Read16(0x00702C00));
    }

    [Fact]
    public void AicaDividedTimerRaisesAnExternalInterruptUntilAcknowledgedAtTheSource()
    {
        const uint timerA = 0xA0702890;
        const uint mainEnable = 0xA07028B4;
        const uint mainPending = 0xA07028B8;
        const uint mainClear = 0xA07028BC;
        const uint soundPending = 0xA07028A0;
        const uint externalStatus = 0xA05F6904;
        const uint timerFlag = 1u << 6;
        const uint sampleFlag = 1u << 10;
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        bus.Write8(timerA + 1, 1); // Tick every second audio sample.
        bus.Write8(timerA, 0xFF);
        bus.Write16(mainEnable, (ushort)timerFlag);
        bus.Write32(0xA05F6934, 2); // Route AICA to SH-4 interrupt level 6.

        bus.AdvanceInstructions(9070);
        Assert.Equal(0x01FFu, bus.Read32(timerA));
        Assert.Equal(sampleFlag, bus.Read32(mainPending));
        Assert.Equal(0, bus.InterruptLevel);
        bus.AdvanceInstructions(1);
        Assert.Equal(0x0100u, bus.Read32(timerA));
        Assert.Equal(sampleFlag | timerFlag, bus.Read32(mainPending));
        Assert.Equal(sampleFlag | timerFlag, bus.Read32(soundPending));
        Assert.Equal(2u, bus.Read32(externalStatus));
        Assert.Equal(1u << 30, bus.Read32(0xA05F6900) & (1u << 30));
        Assert.Equal(6, bus.InterruptLevel);

        bus.Write32(externalStatus, 2);
        Assert.Equal(6, bus.InterruptLevel);
        bus.Write8(mainClear, (byte)timerFlag);
        Assert.Equal(0, bus.InterruptLevel);
        Assert.Equal(sampleFlag, bus.Read32(mainPending));
        Assert.Equal(sampleFlag | timerFlag, bus.Read32(soundPending));
    }

    [Fact]
    public void PowerVrScanlineInterruptsAreLatchedAndAcknowledgedThroughHolly()
    {
        const uint scanStatus = 0xA05F810C;
        const uint normalInterrupts = 0xA05F6900;
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        bus.Write32(0xA05F8044, 1 << 23); // 27 MHz pixel clock.
        bus.Write32(0xA05F80D8, (3 << 16) | 26); // Four lines, 27 pixels per line.
        bus.Write32(0xA05F80C8, 2);
        bus.Write32(0xA05F80CC, (3 << 16) | 1);
        bus.Write32(0xA05F80DC, (3 << 16) | 1);
        bus.Write32(0xA05F6930, 1 << 3);

        Assert.Equal(200, bus.InstructionsUntilEvent);
        bus.AdvanceInstructions(199);
        Assert.Equal(0u, bus.Read32(scanStatus));
        Assert.Equal(0, bus.InterruptLevel);
        bus.AdvanceInstructions(1);
        Assert.Equal(0x2001u, bus.Read32(scanStatus));
        Assert.Equal(8u, bus.Read32(normalInterrupts));
        Assert.Equal(6, bus.InterruptLevel);

        bus.AdvanceInstructions(200);
        Assert.Equal(0x2002u, bus.Read32(scanStatus));
        Assert.Equal(0x28u, bus.Read32(normalInterrupts));
        bus.Write32(normalInterrupts, 8);
        Assert.Equal(0x20u, bus.Read32(normalInterrupts));
        Assert.Equal(0, bus.InterruptLevel);

        bus.AdvanceInstructions(200);
        Assert.Equal(3u, bus.Read32(scanStatus));
        Assert.Equal(0x30u, bus.Read32(normalInterrupts));
        bus.Write32(0xA05F80D0, 0x10);
        Assert.Equal(100, bus.InstructionsUntilEvent);
        bus.AdvanceInstructions(400);
        Assert.Equal(1u << 10, bus.Read32(scanStatus));
    }

    [Fact]
    public void HollyDirectTextureWindowsSelectTheirVramBankOrderIndependently()
    {
        const uint lowerMode = 0xA05F6884;
        const uint upperMode = 0xA05F6888;
        const uint lowerWindow = 0x11000000;
        const uint upperWindow = 0x13000000;
        const uint bankedVram = 0xA5000000;
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);

        bus.Write32(lowerWindow + 4, 0x5555AAAA);
        Assert.Equal(0x5555AAAAu, bus.Read32(bankedVram + 0x400000));
        bus.Write32(upperMode, 3);
        Assert.Equal(0u, bus.Read32(lowerMode));
        Assert.Equal(1u, bus.Read32(upperMode));

        bus.Write32(upperWindow + 4, 0x12345678);
        bus.Write8(upperWindow + 4, 0xFF);
        bus.Write8(lowerWindow + 4, 0xAB);
        Assert.Equal(0x12345678u, bus.Read32(bankedVram + 4));
        Assert.Equal(0x5555AAABu, bus.Read32(upperWindow + 0x400000));
        Assert.Equal(0x5555AAABu, bus.Read32(lowerWindow + 0x800004));
    }

    [Fact]
    public void PowerVrConfigurationAndFogTableRetainIndependentValues()
    {
        const uint pvr = 0xA05F8000;
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        Assert.Equal(7u, bus.Read32(pvr + 0x80));
        Assert.Equal(0x00090639u, bus.Read32(pvr + 0x110));

        bus.Write32(pvr + 0x30, 0x101);
        bus.Write32(pvr + 0xB8, 0xFF07);
        bus.Write32(pvr + 0x60, 0x80001237);
        bus.Write32(pvr + 0x200, 0xFFFE);
        bus.Write32(pvr + 0x3FC, 0x1234);
        Assert.Equal(0x101u, bus.Read32(pvr + 0x30));
        Assert.Equal(0xFF07u, bus.Read32(pvr + 0xB8));
        Assert.Equal(0x1234u, bus.Read32(pvr + 0x60));
        Assert.Equal(0xFFFEu, bus.Read32(pvr + 0x200));
        Assert.Equal(0x1234u, bus.Read32(pvr + 0x3FC));
        Assert.Throws<NotSupportedException>(() => bus.Write32(pvr + 0x400, 0));
    }

    [Fact]
    public void PowerVrResetPreservesScanoutAndTileListInitLoadsWritePointers()
    {
        const uint pvr = 0xA05F8000;
        const uint vram = 0xA5000000;
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        bus.Write32(vram, 0xAABBCCDD);
        bus.Write32(pvr + 0x40, 0x00334455);
        bus.AdvanceInstructions(bus.InstructionsUntilEvent);
        uint scanStatus = bus.Read32(pvr + 0x10C);

        bus.Write32(pvr + 8, 3);
        Assert.Equal(3u, bus.Read32(pvr + 8));
        bus.Write32(pvr + 8, 0);
        Assert.Equal(0u, bus.Read32(pvr + 8));
        Assert.Equal(scanStatus, bus.Read32(pvr + 0x10C));
        Assert.Equal(0x00334455u, bus.Read32(pvr + 0x40));
        Assert.Equal(0xAABBCCDDu, bus.Read32(vram));

        bus.Write32(pvr + 0x128, 0x00123400);
        bus.Write32(pvr + 0x164, 0x00246000);
        bus.Write32(pvr + 0x144, 1);
        Assert.Equal(0u, bus.Read32(pvr + 0x134));
        Assert.Equal(0u, bus.Read32(pvr + 0x138));
        bus.Write32(pvr + 0x144, 0x80000000);
        bus.Write32(pvr + 0x138, uint.MaxValue);
        Assert.Equal(0x00246000u, bus.Read32(pvr + 0x134));
        Assert.Equal(0x00123400u, bus.Read32(pvr + 0x138));
    }

    [Fact]
    public void PowerVrAperturesShareBanksAndFramebufferCombinesBothFields()
    {
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        Assert.Equal(0x17FD11DBu, bus.Read32(0xA05F8000));
        bus.Write32(0xA4000000, 0x07E0F800); // Bank 0: red and green.
        bus.Write32(0xA4000004, 0x11223344); // Bank 1.
        bus.Write32(0xA6000010, 0xFFE0F81F); // Bank 0, offset 8.
        Assert.Equal(0x07E0F800u, bus.Read32(0xA7000000));
        Assert.Equal(0x11223344u, bus.Read32(0x05400000));
        Assert.Equal(0xFFE0F81Fu, bus.Read32(0xA5000008));

        bus.Write32(0xA5000040, 0xFFFF001F);
        bus.Write32(0xA5000048, 0x07FF1234);
        bus.Write32(0xA05F8044, 5);
        bus.Write32(0xA05F8050, 0);
        bus.Write32(0xA05F8054, 0x40);
        bus.Write32(0xA05F805C, (2 << 20) | (1 << 10)); // Two rows per field, one word plus padding.
        bus.Write32(0xA05F80D0, 0x10);
        bus.Write32(0xA05F80E8, 0);

        Assert.Equal((2, 4), machine.Video.FramebufferSize);
        uint[] pixels = new uint[8];
        machine.Video.CopyFramebuffer(pixels);
        Assert.Equal(new uint[]
        {
            0xFFF80000, 0xFF00FC00, 0xFF0000F8, 0xFFF8FCF8,
            0xFFF800F8, 0xFFF8FC00, 0xFF1044A0, 0xFF00FCF8
        }, pixels);

        bus.Write32(0xA05F8040, 0x00123456);
        bus.Write32(0xA05F80E8, 8);
        machine.Video.CopyFramebuffer(pixels);
        Assert.All(pixels, pixel => Assert.Equal(0xFF123456u, pixel));
    }

    [Theory]
    [InlineData(16777219, 0u, 16777220, 0x1004u, 0x4u)]
    [InlineData(16777219, 1u, 16777218, 0x1004u, 0x4u)]
    [InlineData(-16777219, 1u, -16777218, 0x1004u, 0x4u)]
    [InlineData(int.MaxValue, 0u, int.MaxValue, 0x1004u, 0x10044u)]
    [InlineData(int.MaxValue, 0x80000u, int.MaxValue, 0u, 0u)]
    [InlineData(int.MinValue, 0x80000u, int.MinValue, 0u, 0u)]
    public void FloatAndFtrcRespectRoundingAndSignedLimits(
        int value, uint fpscr, int expected, uint floatStatus, uint truncateStatus)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xD107, 0xD208, 0x416A, 0x425A, // LDS R1,FPSCR and LDS R2,FPUL
            0xF02D, 0x066A, 0xF03D, 0x075A, 0x086A // FLOAT, FTRC and read flags and result
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), fpscr);
        BinaryPrimitives.WriteInt32LittleEndian(rom.AsSpan(36), value);
        var machine = new DreamcastMachine(rom);

        machine.Cpu.Run(program.Length, true);

        Assert.Equal(unchecked((uint)expected), machine.Cpu.Registers[7]);
        Assert.Equal(fpscr | floatStatus, machine.Cpu.Registers[6]);
        Assert.Equal(fpscr | truncateStatus, machine.Cpu.Registers[8]);
    }

    [Theory]
    [InlineData(0x80000000u, 0u, false, 0u, true, false)]
    [InlineData(0x00000001u, 0u, true, 0u, true, false)]
    [InlineData(0x00000001u, 0u, true, 0x40000u, false, false)]
    [InlineData(0x7F800001u, 0u, false, 0u, false, false)]
    [InlineData(0x7F800001u, 0u, true, 0u, false, true)]
    [InlineData(0x7FC00000u, 0u, false, 0u, false, true)]
    [InlineData(0x7FC00000u, 0u, false, 0x800u, false, true)]
    public void FloatingCompareMatchesSh4NaNAndZeroRules(
        uint left, uint right, bool greaterThan, uint fpscr, bool expectedT, bool invalid)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xD107, 0xD208, 0x426A, 0xF019, 0xF118,
            greaterThan ? (ushort)0xF015 : (ushort)0xF014,
            0x0429, 0x066A, 0xF05D, 0xF04D, 0xF01D, 0x055A
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), 0x8C000000);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(36), fpscr);
        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;
        bus.Write32(0x8C000000, left);
        bus.Write32(0x8C000004, right);

        if ((fpscr & 0x800) != 0)
        {
            machine.Cpu.Run(6, true);
            Assert.Equal(0x120u, bus.Read32(0xFF000024));
            Assert.Equal(0x100u, machine.Cpu.ProgramCounter);
            return;
        }

        machine.Cpu.Run(program.Length, true);

        Assert.Equal(expectedT ? 1u : 0u, machine.Cpu.Registers[4]);
        Assert.Equal(invalid ? 0x10040u : 0u, machine.Cpu.Registers[6] & 0x10040u);
        Assert.Equal(left | 0x80000000u, machine.Cpu.Registers[5]);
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
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program = [0xD103, 0xD204, 0x0018, 0x212C, 0xE400, 0x0329];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(16), left);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(20), operand);
        var machine = new DreamcastMachine(rom);

        machine.Cpu.Run(program.Length, useDynarec);

        Assert.Equal((uint)expected, machine.Cpu.Registers[3]);
        Assert.Equal(left, machine.Cpu.Registers[1]);
        Assert.Equal(operand, machine.Cpu.Registers[2]);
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
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program = [0xD103, 0xD204, 0x0018, 0x6313, 0x412C, 0x432D, 0x0429];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(16), 0x80000003);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(20), unchecked((uint)count));
        var machine = new DreamcastMachine(rom);

        machine.Cpu.Run(program.Length, useDynarec);

        Assert.Equal(arithmetic, machine.Cpu.Registers[1]);
        Assert.Equal(logical, machine.Cpu.Registers[3]);
        Assert.Equal(1u, machine.Cpu.Registers[4]);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Sh4CarryAndBorrowPropagateThroughAddSubtractAndNegate(bool useDynarec, bool carryIn)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort setInitialT = carryIn ? (ushort)0x0018 : (ushort)0x0008;
        ushort[] program = [setInitialT, 0xE1FF, 0xE200, 0x312E, 0x6413, 0x342A, 0x632A, 0x0529];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        var machine = new DreamcastMachine(rom);

        machine.Cpu.Run(program.Length, useDynarec);

        Assert.Equal(carryIn ? 0u : uint.MaxValue, machine.Cpu.Registers[1]);
        Assert.Equal(uint.MaxValue, machine.Cpu.Registers[4]);
        Assert.Equal(carryIn ? uint.MaxValue : 0u, machine.Cpu.Registers[3]);
        Assert.Equal(carryIn ? 1u : 0u, machine.Cpu.Registers[5]);
    }

    [Theory]
    [InlineData(false, 123456, 123)]
    [InlineData(true, 0xFFFE0001, 0xFFFF)]
    [InlineData(true, 17, 19)]
    public void IntegerDivideSequenceAndLongProductsMatchTheSh4(bool useDynarec, uint dividend, uint divisor)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xD01F, 0xD120, 0x4028, 0x0019, // Load divisor and dividend, SHLL16 R0, DIV0U
            .. Enumerable.Repeat((ushort)0x3104, 16), // DIV1 R0,R1
            0x4124, 0x611D, // ROTCL and EXTU.W R1
            0xE2FD, 0xE707, // R2 = -3, R7 = 7
            0x327D, 0x030A, 0x041A, // DMULS.L R7,R2, STS MACH,R3, STS MACL,R4
            0x3275, 0x050A, 0x061A, // DMULU.L R7,R2, STS MACH,R5, STS MACL,R6
            0x327D, 0x2277, 0x0802 // DIV0S R7,R2 and inspect Q, M and T
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x80), divisor);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x84), dividend);
        var machine = new DreamcastMachine(rom);

        machine.Cpu.Run(program.Length, useDynarec);

        Assert.Equal(dividend / divisor, machine.Cpu.Registers[1]);
        Assert.Equal(0xFFFFFFFFu, machine.Cpu.Registers[3]);
        Assert.Equal(0xFFFFFFEBu, machine.Cpu.Registers[4]);
        Assert.Equal(6u, machine.Cpu.Registers[5]);
        Assert.Equal(0xFFFFFFEBu, machine.Cpu.Registers[6]);
        Assert.Equal(0x101u, machine.Cpu.Registers[8] & 0x301u);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FloatingTransfersPreserveWordsAndSelectTheAlternateRegisterBank(bool useDynarec)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xD107, 0xD208, 0x066A, // MOV.L literals to R1 and R2, STS FPSCR,R6
            0xF019, 0xF3FD, 0xF319, // FMOV.S @R1+,FR0, FSCHG, FMOV @R1+,XD2
            0xF23A, 0xFBFD, 0xF21D, 0x045A // FMOV XD2,@R2, FRCHG, FLDS FR2,FPUL, STS FPUL,R4
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), 0x8C000004);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(36), 0x8C000020);
        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;
        bus.Write32(0x8C000004, 0x3F800000);
        bus.Write32(0x8C000008, 0x12345678);
        bus.Write32(0x8C00000C, 0x400ABCDE);

        machine.Cpu.Run(program.Length, useDynarec);

        Assert.Equal(0x00040001u, machine.Cpu.Registers[6]);
        Assert.Equal(0x8C000010u, machine.Cpu.Registers[1]);
        Assert.Equal(0x12345678u, bus.Read32(0x8C000020));
        Assert.Equal(0x400ABCDEu, bus.Read32(0x8C000024));
        Assert.Equal(0x400ABCDEu, machine.Cpu.Registers[4]);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void FloatingArithmeticUsesFpscrPrecisionAndRoundsTowardZero(bool useDynarec, bool wide)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xD117, 0xD218, 0x426A,
            0xF019, 0xF119, 0xF219, 0xF319,
            0xF020, 0xF021, 0xF022, 0xF023, // (1 + 3 - 3) * 3 / 3
            0xF023, // 1 / 3
            0xF01D, 0x045A, 0xF11D, 0x055A, 0x066A
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(96), 0x8C000000);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(100), wide ? 0x000C0001u : 0x00040001u);
        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;
        bus.Write32(0x8C000000, wide ? 0x3FF00000u : 0x3F800000u);
        bus.Write32(0x8C000008, wide ? 0x40080000u : 0x40400000u);

        machine.Cpu.Run(program.Length, useDynarec);

        Assert.Equal(wide ? 0x3FD55555u : 0x3EAAAAAAu, machine.Cpu.Registers[4]);
        Assert.Equal(wide ? 0x55555555u : 0u, machine.Cpu.Registers[5]);
        Assert.Equal(wide ? 0x000C1005u : 0x00041005u, machine.Cpu.Registers[6]);
    }

    [Theory]
    [InlineData(false, 0u, false)]
    [InlineData(true, 0u, false)]
    [InlineData(false, 1u, false)]
    [InlineData(true, 1u, false)]
    [InlineData(false, 0u, true)]
    [InlineData(true, 0u, true)]
    public void FloatingPrecisionConversionUsesFpscrAndPreservesFpulOnTrap(bool useDynarec, uint rounding, bool trap)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xD107, 0xD208, 0x426A, 0xD008, 0x405A, // Load RAM address, FPSCR, and FPUL
            0xF2AD, 0xF21D, 0x045A, 0xF31D, 0x055A, // FCNVSD FPUL,DR2 and read both words
            0x405A, 0xF419, 0xF519, 0xF4BD, // Reload FPUL, then FCNVDS DR4,FPUL
            0x065A, 0x076A
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), 0x8C000000);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(36), 0x000C0000u | rounding | (trap ? 0x80u : 0u));
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(40), 0xBFC00000);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100), 0x065A);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x102), 0x076A);
        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;
        bus.Write32(0x8C000000, 0x3FF00000);
        bus.Write32(0x8C000004, 0x18000000); // 1 + 3 × 2^-25

        machine.Cpu.Run(program.Length, useDynarec);

        Assert.Equal(0xBFF80000u, machine.Cpu.Registers[4]);
        Assert.Equal(0u, machine.Cpu.Registers[5]);
        Assert.Equal(trap ? 0x120u : 0u, machine.Cpu.ExceptionEvent);
        Assert.Equal(trap ? 0xBFC00000u : rounding == 0 ? 0x3F800001u : 0x3F800000u, machine.Cpu.Registers[6]);
        Assert.Equal(0x000C1004u | rounding | (trap ? 0x80u : 0u), machine.Cpu.Registers[7]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FloatingSquareRootRoundsTowardZeroAndMultiplyAccumulateRoundsOnce(bool useDynarec)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xD117, 0xD218, 0x426A, 0xF419, 0xF519, 0xF46D, // FSQRT DR4 in double precision
            0xF41D, 0x065A, 0xF51D, 0x075A, 0x086A, // Read both words and FPSCR
            0xE301, 0x436A, 0xF019, 0xF119, 0xF219, // Select single precision and load FR0, FR1, FR2
            0xF21E, 0xF21D, 0x095A, 0x0A6A // FMAC FR0,FR1,FR2, then read the result and FPSCR
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(96), 0x8C000000);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(100), 0x000C0001);
        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;
        bus.Write32(0x8C000000, 0x40000000); // High word of binary64 2
        bus.Write32(0x8C000008, 0x3F800001); // 1 + 2^-23
        bus.Write32(0x8C00000C, 0x3F7FFFFE); // 1 - 2^-23
        bus.Write32(0x8C000010, 0xBF800000); // -1

        machine.Cpu.Run(program.Length, useDynarec);

        Assert.Equal(0x3FF6A09Eu, machine.Cpu.Registers[6]);
        Assert.Equal(0x667F3BCCu, machine.Cpu.Registers[7]);
        Assert.Equal(0x000C1005u, machine.Cpu.Registers[8]);
        Assert.Equal(0xA8800000u, machine.Cpu.Registers[9]); // -2^-46
        Assert.Equal(1u, machine.Cpu.Registers[10]);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void FloatingDivisionTrapPreservesTheDestination(bool useDynarec, bool delaySlot)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort branchOrNop = delaySlot ? (ushort)0xA001 : (ushort)0x0009;
        ushort[] program = [0xD207, 0x426A, 0xF09D, 0xF18D, 0x7B01, branchOrNop, 0xF013, 0x7A01];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), 0x00040401);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100), 0xF01D);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x102), 0x085A);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x104), 0x096A);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x106), 0x0C42); // STC SPC,R12
        var machine = new DreamcastMachine(rom);

        machine.Cpu.Run(program.Length + 3, useDynarec);

        Assert.Equal(0x120u, machine.Cpu.ExceptionEvent);
        Assert.Equal(0x3F800000u, machine.Cpu.Registers[8]);
        Assert.Equal(0x00048421u, machine.Cpu.Registers[9]);
        Assert.Equal(0u, machine.Cpu.Registers[10]);
        Assert.Equal(1u, machine.Cpu.Registers[11]);
        Assert.Equal(delaySlot ? 0xA000000Au : 0xA000000Cu, machine.Cpu.Registers[12]);
    }

    [Theory]
    [InlineData(false, 0x00040000u, 0x3F812345u, 0x3F7EDEA9u, 0x00041004u, 0u)]
    [InlineData(true, 0x00040000u, 0x3F812345u, 0x3F7EDEA9u, 0x00041004u, 0u)]
    [InlineData(false, 0x00040001u, 0x40345678u, 0x3F188181u, 0x00041005u, 0u)]
    [InlineData(true, 0x00040001u, 0x40345678u, 0x3F188181u, 0x00041005u, 0u)]
    [InlineData(false, 0x00040000u, 0x80000000u, 0xFF800000u, 0x00048020u, 0u)]
    [InlineData(true, 0x00040000u, 0x80000000u, 0xFF800000u, 0x00048020u, 0u)]
    [InlineData(false, 0x00040080u, 0x7F800000u, 0x7F800000u, 0x00040080u, 0x120u)]
    [InlineData(true, 0x00040080u, 0x7F800000u, 0x7F800000u, 0x00040080u, 0x120u)]
    public void Sh4FsrraMatchesMeasuredResultsAndExceptions(bool useDynarec, uint fpscr, uint input,
        uint expectedResult, uint expectedStatus, uint expectedException)
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xD105, 0xD206, 0x416A, 0x425A, 0xFB0D, 0xE000, 0xFB7D, 0xFB1D, 0x035A, 0x046A
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), program[i]);
        rom.AsSpan(7 * 2, 3 * 2).CopyTo(rom.AsSpan(0x100));
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(24), fpscr);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(28), input);
        var machine = new DreamcastMachine(rom);

        machine.Cpu.Run(program.Length, useDynarec);

        Assert.Equal(expectedResult, machine.Cpu.Registers[3]);
        Assert.Equal(expectedStatus, machine.Cpu.Registers[4]);
        Assert.Equal(expectedException, machine.Cpu.ExceptionEvent);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4FscaUsesTheLowWordOfFpulAndSetsInexact(bool useDynarec)
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xD105, 0x415A, 0xE200, 0xFEFD, // Load FPUL, then FSCA FPUL,DR14.
            0xFE1D, 0x035A, 0xFF1D, 0x045A, 0x056A
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(24), 0xABCDC000);
        var machine = new DreamcastMachine(rom);

        machine.Cpu.Run(program.Length, useDynarec);

        Assert.Equal(0xBF800000u, machine.Cpu.Registers[3]);
        Assert.Equal(0u, machine.Cpu.Registers[4]);
        Assert.Equal(0x00041005u, machine.Cpu.Registers[5]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FloatingGeometryUsesTheOppositeBankForTheMatrix(bool useDynarec)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xD117, 0xFBFD, // MOV.L @(23,PC),R1, FRCHG
            0xF019, 0xF119, 0xF219, 0xF319, 0xF419, 0xF519, 0xF619, 0xF719,
            0xF819, 0xF919, 0xFA19, 0xFB19, 0xFC19, 0xFD19, 0xFE19, 0xFF19,
            0xFBFD, 0xF019, 0xF119, 0xF219, 0xF319,
            0xF1FD, // FTRV XMTRX,FV0
            0xF01D, 0x045A, 0xF11D, 0x055A, 0xF21D, 0x065A, 0xF31D, 0x075A,
            0xF0ED, // FIPR FV0,FV0
            0xF31D, 0x085A, 0x096A // FLDS FR3,FPUL, STS FPUL,R8, STS FPSCR,R9
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(96), 0x8C000000);

        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;
        float[] operands = [1, 2, 0, 0, 0, 3, 0, 0, 0, 0, 4, 0, 5, 0, 0, 1, 1, 2, 3, 1];
        for (int i = 0; i < operands.Length; i++)
            bus.Write32(0x8C000000 + (uint)i * 4, BitConverter.SingleToUInt32Bits(operands[i]));

        machine.Cpu.Run(program.Length, useDynarec);

        Assert.Equal(6f, BitConverter.UInt32BitsToSingle(machine.Cpu.Registers[4]));
        Assert.Equal(8f, BitConverter.UInt32BitsToSingle(machine.Cpu.Registers[5]));
        Assert.Equal(12f, BitConverter.UInt32BitsToSingle(machine.Cpu.Registers[6]));
        Assert.Equal(1f, BitConverter.UInt32BitsToSingle(machine.Cpu.Registers[7]));
        Assert.Equal(245f, BitConverter.UInt32BitsToSingle(machine.Cpu.Registers[8]));
        Assert.Equal(0x00041005u, machine.Cpu.Registers[9]);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void PrefetchTransfersBothStoreQueuesInOrder(bool useDynarec, bool translated)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xD105, // MOV.L @(5,PC),R1
            0xD206, // MOV.L @(6,PC),R2
            0xE334, // MOV #0x34,R3
            0x2132, // MOV.L R3,@R1
            0x0009, // NOP
            0x0183, // PREF @R1
            0xF09D, // FLDI1 FR0
            0xF18D, // FLDI0 FR1
            0xF3FD, // FSCHG
            0xF20A, // FMOV DR0,@R2
            0x0009, // NOP
            0x0283  // PREF @R2
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(24), 0xE000010C);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(28), 0xE1000420); // Main RAM mirror.
        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;
        bus.Write32(0xFF000038, 0xFFFF000D);
        bus.Write32(0x1F00003C, 0x0C);
        Assert.Equal(0x0Cu, bus.Read32(0x1F000038));
        Assert.Equal(0x0Cu, bus.Read32(0xFF00003C));
        if (translated)
        {
            Assert.True(machine.Cpu.TryWritePeripheralRegister(0xF6000000, 4, 0xE0000100));
            Assert.True(machine.Cpu.TryWritePeripheralRegister(0xF7000000, 4, 0x0C000164));
            Assert.True(machine.Cpu.TryWritePeripheralRegister(0xF6000100, 4, 0xE1000500));
            Assert.True(machine.Cpu.TryWritePeripheralRegister(0xF7000100, 4, 0x0D000564));
            Assert.True(machine.Cpu.TryWritePeripheralRegister(0x1F000010, 4, 1));
        }

        for (uint word = 0; word < 8; word++)
        {
            bus.Write32(0xE0000000 + word * 4, 0x12340000 + word);
            bus.Write32(0xE0000020 + word * 4, 0x56780000 + word);
        }

        Assert.Equal(0u, bus.Read32(0x0C000100));
        Assert.Equal(0u, bus.Read32(0x0C000420));
        machine.Cpu.Run(6, useDynarec);
        for (uint word = 0; word < 8; word++)
            Assert.Equal(word == 3 ? 0x34u : 0x12340000 + word, bus.Read32(0x0C000100 + word * 4));
        Assert.Equal(0u, bus.Read32(0x0C000420));
        Assert.True(bus.TryGetCodePageVersion(0x0C000000, out ulong versionBefore));
        machine.Cpu.Run(6, useDynarec);
        Assert.Equal(0u, bus.Read32(0x0C000420));
        Assert.Equal(0x3F800000u, bus.Read32(0x0C000424));
        for (uint word = 2; word < 8; word++)
            Assert.Equal(0x56780000 + word, bus.Read32(0x0C000420 + word * 4));
        Assert.True(bus.TryGetCodePageVersion(0x0C000000, out ulong versionAfter));
        Assert.NotEqual(versionBefore, versionAfter);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OperandCacheMaintenanceControlsVisibilityOnTheBus(bool useDynarec)
    {
        const uint cachedAddress = 0x8C004000;
        const uint physicalAddress = 0x0C004000;
        var rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] instructions =
        [
            0xD107, // MOV.L @(7,PC),R1
            0xE012, // MOV #0x12,R0
            0x2102, // MOV.L R0,@R1
            0x0193, // OCBI @R1
            0x6212, // MOV.L @R1,R2
            0x2102, // MOV.L R0,@R1
            0x01B3, // OCBWB @R1
            0x6312, // MOV.L @R1,R3
            0xE034, // MOV #0x34,R0
            0x2102, // MOV.L R0,@R1
            0x01A3, // OCBP @R1
            0x6412  // MOV.L @R1,R4
        ];
        for (int index = 0; index < instructions.Length; index++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(index * 2), instructions[index]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), cachedAddress);
        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;
        bus.Write32(physicalAddress, 1);
        bus.Write32(0xFF00001C, 5);

        machine.Cpu.Run(3, useDynarec);
        Assert.Equal(1u, bus.Read32(physicalAddress));
        machine.Cpu.Run(2, useDynarec);
        Assert.Equal(1u, machine.Cpu.Registers[2]);
        machine.Cpu.Run(2, useDynarec);
        Assert.Equal(0x12u, bus.Read32(physicalAddress));
        bus.Write32(physicalAddress, 2);
        machine.Cpu.Run(4, useDynarec);
        Assert.Equal(0x12u, machine.Cpu.Registers[3]);
        Assert.Equal(0x34u, bus.Read32(physicalAddress));
        bus.Write32(physicalAddress, 3);
        machine.Cpu.Run(1, useDynarec);
        Assert.Equal(3u, machine.Cpu.Registers[4]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4TestAndSetPurgesCacheAndUpdatesTheBusByte(bool useDynarec)
    {
        const uint address = 0x8C004000;
        var rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] code =
        [
            0xD106, 0xE002, 0x2100, // Load R1 and write 2 to the cache.
            0x411B, 0x0229,         // Test and set the dirty byte; save T in R2.
            0x7120, 0x411B, 0x0329, // Test and set an untouched byte; save T in R3.
            0x6410                  // Read the byte again through the cached alias.
        ];
        for (int i = 0; i < code.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), code[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(28), address);

        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;
        bus.Write32(0xFF00001C, 5);
        machine.Cpu.Run(3, useDynarec);
        Assert.Equal((byte)0, bus.Read8(address));

        machine.Cpu.Run(5, useDynarec);
        Assert.Equal((byte)0x82, bus.Read8(address));
        Assert.Equal((byte)0x80, bus.Read8(address + 32));
        Assert.Equal(0u, machine.Cpu.Registers[2]);
        Assert.Equal(1u, machine.Cpu.Registers[3]);

        bus.Write8(address + 32, 3);
        machine.Cpu.Run(1, useDynarec);
        Assert.Equal(3u, machine.Cpu.Registers[4]);
    }

    [Fact]
    public void AicaRtcCountsSecondsAndRequiresTheWriteLatch()
    {
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        const uint high = 0xA0710000;
        const uint low = 0xA0710004;
        const uint control = 0xA0710008;

        uint initialHigh = bus.Read32(high);
        uint initialLow = bus.Read16(low);
        bus.Write16(high, 0);
        bus.Write16(low, 0);
        Assert.Equal(initialHigh, bus.Read32(high));
        Assert.Equal(initialLow, bus.Read16(low));

        bus.Write8(control, 1);
        bus.Write16(low, ushort.MaxValue);
        bus.Write32(high, 0xAAAA1234);
        bus.Write16(low, 0);
        Assert.Equal(0x1234u, bus.Read32(high));
        Assert.Equal(ushort.MaxValue, bus.Read16(low));
        Assert.Equal(0u, bus.Read32(control));
        Assert.Equal(0u, bus.Read8(low + 1));
        bus.Write8(control + 1, 1);
        bus.Write16(low, 0);
        Assert.Equal(ushort.MaxValue, bus.Read16(low));

        bus.AdvanceInstructions(199_999_999);
        Assert.Equal(ushort.MaxValue, bus.Read16(low));
        bus.AdvanceInstructions(1);
        Assert.Equal(0x1235u, bus.Read32(high));
        Assert.Equal((ushort)0, bus.Read16(low));
    }

    [Fact]
    public void OperandCacheArraysShareTheCpuCacheAndWriteBackModifiedLines()
    {
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        const uint ram = 0x0C004120;
        const uint p1Alias = 0x8C004120;
        const uint tags = 0xF4000120;
        const uint data = 0xF5000120;
        const uint tag = 0x0C004000;
        bus.Write32(0xFF00001C, 5);
        machine.Cpu.WriteOperand32(p1Alias, 0x11223344);
        Assert.Equal(tag | 3, bus.Read32(tags));
        Assert.Equal(0x11223344u, bus.Read32(data));
        Assert.Equal(0u, bus.Read32(ram));

        bus.Write32(tags | 8, 0x0C008000);
        Assert.Equal(tag | 3, bus.Read32(tags));
        bus.Write32(data, 0xDEADBEEF);
        Assert.Equal(0xDEADBEEFu, machine.Cpu.ReadOperand32(p1Alias));
        bus.Write32(tags | 8, tag);
        Assert.Equal(tag, bus.Read32(tags));
        Assert.Equal(0xDEADBEEFu, bus.Read32(ram));

        bus.Write32(tags, tag | 1);
        bus.Write32(data + 4, 0xAABBCCDD);
        Assert.Equal(0xAABBCCDDu, machine.Cpu.ReadOperand32(p1Alias + 4));
        Assert.Equal(tag | 1, bus.Read32(tags));
        bus.Write32(tags, 0);
        Assert.Equal(0u, bus.Read32(ram + 4));
    }

    [Fact]
    public void CacheControlSelectsOperandRamBankIndexAndDecodesAliases()
    {
        const uint cacheControl = 0xFF00001C;
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        ISh4Bus bus = machine;
        Assert.Throws<NotSupportedException>(() => bus.Read32(0x7C00001C));

        bus.Write32(cacheControl, 0x829);
        Assert.Equal(0x21u, bus.Read32(0x1F00001C));
        bus.Write32(0x7C00001C, 0x11223344);
        bus.Write32(0x7C00201C, 0x55667788);
        Assert.Equal(0x11223344u, bus.Read32(0x7C00101C));
        Assert.Equal(0x55667788u, bus.Read32(0x7C00301C));
        Assert.Equal((ushort)0x1122, bus.Read16(0x7C00401E));
        Assert.Equal((byte)0x77, bus.Read8(0x7C00201D));

        bus.Write32(0x1F00001C, 0xA1);
        Assert.Equal(0x11223344u, bus.Read32(0x7C00201C));
        Assert.Equal(0x55667788u, bus.Read32(0x7E00001C));
        Assert.Equal(0x55667788u, bus.Read32(0x7F00001C));
        Assert.False(bus.TryGetCodePageVersion(0x7C000000, out _));
        machine.Cpu.Reset();
        Assert.Equal(0u, bus.Read32(cacheControl));
    }

    [Theory]
    [InlineData(0x555u, 0x2AAu)]
    [InlineData(0x5555u, 0x2AAAu)]
    [InlineData(0xAAAu, 0x555u)]
    public void SystemFlashProgramsBitsAndPreservesFactorySettings(uint first, uint second)
    {
        const uint flashBase = 0xA0200000;
        const uint factory = flashBase + 0x1A000;
        const uint user = flashBase + 0x1C000;
        byte[] image = new byte[0x20000];
        Array.Fill(image, byte.MaxValue);
        image[0x1A000] = 0x36;
        image[0x18000] = 0x12;
        ISh4Bus bus = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize], image);

        void Unlock()
        {
            bus.Write8(flashBase + first, 0xAA);
            bus.Write8(flashBase + second, 0x55);
        }

        bus.Write8(user, 0);
        bus.Write32(user, 0);
        Assert.Equal(uint.MaxValue, bus.Read32(user));

        Unlock();
        bus.Write8(flashBase + 0x5555, 0x90);
        Assert.Equal((byte)0x04, bus.Read8(flashBase));
        Assert.Equal(byte.MaxValue, bus.Read8(flashBase));

        Unlock();
        bus.Write8(flashBase + first, 0xA0);
        bus.Write8(user, 0xF0);
        Unlock();
        bus.Write8(flashBase + first, 0xA0);
        bus.Write8(user, 0x0F);
        Assert.Equal((byte)0, bus.Read8(0x0021C000));

        Unlock();
        bus.Write8(flashBase + first, 0xA0);
        bus.Write8(factory, 0);
        Assert.Equal((byte)0x36, bus.Read8(factory));

        Unlock();
        bus.Write8(flashBase + first, 0x80);
        Unlock();
        bus.Write8(user, 0x30);
        Assert.Equal(uint.MaxValue, bus.Read32(user));
        Assert.Equal((byte)0x12, bus.Read8(flashBase + 0x18000));

        Unlock();
        bus.Write8(flashBase + first, 0x80);
        Unlock();
        bus.Write8(flashBase + first, 0x10);
        Assert.Equal((byte)0xFF, bus.Read8(flashBase + 0x18000));
        Assert.Equal((byte)0x36, bus.Read8(factory));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GdRomDmaCopiesToRamAndInterruptsTheSh4ThroughHolly(bool useDynarec)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] boot = [0xD107, 0xD208, 0x412E, 0x420E, 0x0009, 0x0009, 0xE700, 0x7701, 0xAFFC, 0x0009];
        for (int i = 0; i < boot.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), boot[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x20), 0xA0000000);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x24), 0x40000000);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x600), 0x0842); // STC SPC,R8
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x602), 0x0009);
        var machine = new DreamcastMachine(rom);
        var bus = (ISh4Bus)machine;
        machine.DiscDrive.SetDisc([new(2, 3, 45150, 45152, false)], (frame, destination) =>
        {
            destination.Span.Fill(frame == 45150 ? (byte)0x12 : (byte)0x34);
            return true;
        });

        machine.Cpu.Run(4, useDynarec);
        bus.Write32(0xA05F6930, 1u << 14);

        bus.Write32(0xA05F7490, 0x00000222);
        bus.Write32(0xA05F7494, 0x00000222);
        bus.Write32(0xA05F74A0, 0x00000444);
        Assert.Equal(0u, bus.Read32(0x005F7490));
        Assert.Equal(1u, bus.Read32(0xA05F74B0));
        bus.Write32(0xA05F74B0, 0);
        Assert.Equal(1u, bus.Read32(0xA05F74B0));
        bus.Write32(0xA05F74B8, 0x8843407F);
        bus.Write32(0xA05F7404, 0x8C000000);
        bus.Write32(0xA05F7408, 4096);
        bus.Write32(0xA05F740C, 1);
        bus.Write32(0xA05F7414, 1);
        bus.Write8(0xA05F7084, 1);
        bus.Write8(0xA05F709C, 0xA0);
        ReadOnlySpan<byte> packet = [0x30, 0x20, 0, 0xB0, 0x5E, 0, 0, 0, 0, 0, 2, 0];
        for (int i = 0; i < packet.Length; i += 2)
            bus.Write16(0xA05F7080, BinaryPrimitives.ReadUInt16LittleEndian(packet[i..]));
        bus.Write32(0xA05F7418, 1);

        machine.Cpu.Run(444, useDynarec);
        Assert.Equal(0u, bus.Read32(0xA05F74F8));
        machine.Cpu.Step();
        Assert.Equal(1u, bus.Read32(0xA05F7418));
        Assert.Equal(32u, bus.Read32(0xA05F74F8));
        Assert.Equal(0x12121212u, bus.Read32(0x8C00001C));
        Assert.Equal(0u, bus.Read32(0x8C000020));

        machine.Cpu.Run(56_444, useDynarec);
        Assert.Equal(0u, bus.Read32(0xA05F7418));
        Assert.Equal(4096u, bus.Read32(0xA05F74F8));
        Assert.Equal(0x0C001000u, bus.Read32(0xA05F74F4));
        Assert.Equal(0x12121212u, bus.Read32(0x8C0007FC));
        Assert.Equal(0x34343434u, bus.Read32(0x8C000800));
        Assert.Equal(1u << 14, bus.Read32(0xA05F6900) & (1u << 14));
        Assert.Equal(1u, bus.Read32(0xA05F6904));
        Assert.Equal(0u, bus.Read32(0xFF000028));
        machine.Cpu.Run(2, useDynarec);
        Assert.Equal(0x320u, bus.Read32(0xFF000028));
        Assert.Equal(0xA000000Cu, machine.Cpu.Registers[8]);
        bus.Write32(0xA05F6900, 1u << 14);
        bus.Read8(0xA05F709C);
        Assert.Equal(0u, bus.Read32(0xA05F6900));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IndexedAndGlobalMemoryOperandsUseTheBusAndExtendSignedValues(bool useDynarec)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xD10A, 0x411E, // Load the RAM address into GBR through R1.
            0xE080, 0xC0FF, // Store a byte at GBR + 255.
            0xE004, 0xE280, 0x0125, 0x031D, // Store and load a word at R1 + R0.
            0xCF01, 0xCC01, // Set and test a bit in that same byte through GBR + R0.
            0xC502, 0x6403, 0x8414, 0x6503, 0xC4FF
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x2C), 0x8C000000);

        var machine = new DreamcastMachine(rom);
        machine.Cpu.Run(program.Length, useDynarec);
        Assert.Equal((ushort)0xFF81, ((ISh4Bus)machine).Read16(0x0C000004));
        Assert.Equal(0xFFFFFF80u, machine.Cpu.Registers[3]);
        Assert.Equal(0xFFFFFF81u, machine.Cpu.Registers[4]);
        Assert.Equal(0xFFFFFF81u, machine.Cpu.Registers[5]);
        Assert.Equal(0xFFFFFF80u, machine.Cpu.Registers[0]);
        Assert.Equal(0u, machine.Cpu.StatusRegister & 1u);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TrapSavesStateAndReturnExecutesDelaySlotUsingRestoredBank(bool useDynarec)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        const uint stack = 0xAC003000;
        ushort[] program = [0xD107, 0xD208, 0x412E, 0x420E, 0xE005, 0xDF07, 0xC32A, 0x6D03];
        ushort[] handler =
        [
            0x0832, 0x0942, 0x0A3A, // STC SSR,R8; STC SPC,R9; STC SGR,R10
            0x4F33, 0x4F43, 0x4F32, // Push SSR, SPC and SGR
            0x484E, 0x493E,         // Overwrite SPC and SSR before restoring them
            0x7F04, 0x4F47, 0x4F37, // Skip SGR and restore SPC and SSR
            0x002B, 0x7001           // RTE; ADD #1,R0 in the delay slot
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), program[i]);
        for (int i = 0; i < handler.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100 + i * 2), handler[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x20), 0xA0000000);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x24), 0x40000000);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x28), stack);

        var machine = new DreamcastMachine(rom);
        var bus = (ISh4Bus)machine;
        machine.Cpu.Run(7, useDynarec);
        Assert.Equal(0xA0000100u, machine.Cpu.ProgramCounter);
        Assert.Equal(0x70000000u, machine.Cpu.StatusRegister);
        Assert.Equal(0xA8u, bus.Read32(0xFF000020));
        Assert.Equal(0x160u, bus.Read32(0xBF000024));

        machine.Cpu.Run(6, useDynarec);
        Assert.Equal(0x40000000u, bus.Read32(stack - 4));
        Assert.Equal(0xA000000Eu, bus.Read32(stack - 8));
        Assert.Equal(stack, bus.Read32(stack - 12));

        machine.Cpu.Run(6, useDynarec);
        Assert.Equal(0xA0000118u, machine.Cpu.ProgramCounter);
        Assert.Equal(0x70000000u, machine.Cpu.StatusRegister);
        Assert.Equal(0x40000000u, machine.Cpu.Registers[8]);
        Assert.Equal(0xA000000Eu, machine.Cpu.Registers[9]);
        Assert.Equal(stack, machine.Cpu.Registers[10]);
        Assert.Equal(stack, machine.Cpu.Registers[15]);

        machine.Cpu.Run(1, useDynarec);
        Assert.Equal(0xA000000Eu, machine.Cpu.ProgramCounter);
        Assert.Equal(0x40000000u, machine.Cpu.StatusRegister);
        Assert.Equal(6u, machine.Cpu.Registers[0]);

        machine.Cpu.Run(1, useDynarec);
        Assert.Equal(0xA0000010u, machine.Cpu.ProgramCounter);
        Assert.Equal(6u, machine.Cpu.Registers[13]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ResetRomWritesToDreamcastRamThroughItsMirrors(bool useDynarec)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xE001, // MOV #1,R0
            0x7002, // ADD #2,R0
            0x6103, // MOV R0,R1
            0xD204, // MOV.L @(4,PC),R2
            0xA002, // BRA +2 words
            0x7104, // ADD #4,R1 in the delay slot
            0xE17F, 0xE17F,
            0x2212, // MOV.L R1,@R2
            0x6322  // MOV.L @R2,R3
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x18), 0x8C000000);

        var machine = new DreamcastMachine(rom);
        var bus = (ISh4Bus)machine;
        Assert.Equal(0xA0000000u, machine.Cpu.ProgramCounter);
        Assert.Equal(0x700000F0u, machine.Cpu.StatusRegister);
        bus.Write16(0xA0000000, 0);
        Assert.Equal((ushort)0xE001, bus.Read16(0));

        machine.Cpu.Run(5, useDynarec);
        Assert.Equal(0xA000000Au, machine.Cpu.ProgramCounter);
        machine.Cpu.Run(3, useDynarec);
        Assert.Equal(0xA0000014u, machine.Cpu.ProgramCounter);
        Assert.Equal(7u, machine.Cpu.Registers[3]);
        Assert.Equal(7u, bus.Read32(0x0C000000));
        Assert.Equal(7u, bus.Read32(0x0D000000));
        Assert.Equal(7u, bus.Read32(0xAC000000));
    }

    [Fact]
    public void Sh4RecompilesRamAfterProgramChangesThroughAnotherMirror()
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        BinaryPrimitives.WriteUInt16LittleEndian(rom, 0xD101); // MOV.L @(1,PC),R1
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2), 0x412B); // JMP @R1
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(4), 0x0009); // NOP
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), 0x8C000000);

        var bus = new FetchCountingBus(new DreamcastMachine(rom), exposeDirectRam: true);
        var cpu = new Sh4(bus);
        bus.Write32(0x0C000000, 0x7002E001); // MOV #1,R0 then ADD #2,R0
        bus.Write32(0x0C000004, 0x0009AFFC); // BRA back to the beginning, with NOP in the delay slot
        cpu.Run(3, useDynarec: true);
        cpu.Run(4, useDynarec: true);
        Assert.Equal(0x8C000000u, cpu.ProgramCounter);
        Assert.Equal(3u, cpu.Registers[0]);

        int fetches = bus.OpcodeReads;
        bus.Write8(0xAD000080, 42); // Data in the same page, outside the compiled instructions.
        cpu.Run(4, useDynarec: true);
        Assert.Equal(3u, cpu.Registers[0]);
        Assert.Equal(fetches, bus.OpcodeReads);

        bus.Write8(0xAD000000, 9); // Change the immediate via a different RAM mirror
        cpu.Run(4, useDynarec: true);
        Assert.Equal(0x8C000000u, cpu.ProgramCounter);
        Assert.Equal(11u, cpu.Registers[0]);
        Assert.True(bus.OpcodeReads > fetches);
    }

    [Fact]
    public void Sh4ReusesTheCompiledFloatingBlockWithoutFetchingItsOpcodes()
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program = [0xF09D, 0xF19D, 0xF010, 0x7201, 0xAFFC, 0x0009];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        var bus = new FetchCountingBus(new DreamcastMachine(rom));
        var cpu = new Sh4(bus);

        cpu.Run(2, useDynarec: false);
        cpu.Run(4, useDynarec: true);
        bus.OpcodeReads = 0;
        cpu.Run(4, useDynarec: true);

        Assert.Equal(0, bus.OpcodeReads);
        Assert.Equal(2u, cpu.Registers[2]);
        Assert.Equal(0xA0000004u, cpu.ProgramCounter);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4DelayedBranchCapturesConditionBeforeTheSlot(bool useDynarec)
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program = [0xE000, 0xE1FF, 0x200C, 0x8D01, 0x210C, 0xE202, 0xE203];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        var machine = new DreamcastMachine(rom);

        machine.Cpu.Run(6, useDynarec);

        Assert.Equal(0u, machine.Cpu.StatusRegister & 1);
        Assert.Equal(3u, machine.Cpu.Registers[2]);
        Assert.Equal(0xA000000Eu, machine.Cpu.ProgramCounter);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4UntakenDelayedBranchDoesNotPutTheNextBranchInADelaySlot(bool useDynarec)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program = [0x8D01, 0x8B01, 0xE201, 0xE202, 0x0000, 0xE203];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        var cpu = new Sh4(new DreamcastMachine(rom));

        cpu.Run(4, useDynarec);

        Assert.Equal(0u, cpu.ExceptionEvent);
        Assert.Equal(3u, cpu.Registers[2]);
        Assert.Equal(0xA000000Cu, cpu.ProgramCounter);
    }

    [Fact]
    public void Sh4CompiledKnownIndirectCallCapturesTheTargetBeforeTheSlot()
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program = [0xC701, 0x6103, 0x410B, 0x7102, 0x022A];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), program[i]);

        var bus = new FetchCountingBus(new DreamcastMachine(rom));
        var cpu = new Sh4(bus);
        cpu.Run(5, useDynarec: true);

        Assert.Equal(0xA000000Au, cpu.ProgramCounter);
        Assert.Equal(0xA000000Au, cpu.Registers[1]);
        Assert.Equal(0xA0000008u, cpu.Registers[2]);
    }

    [Fact]
    public void Sh4DynarecCachesBranchWithFloatingRegisterTransferInTheSlot()
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        BinaryPrimitives.WriteUInt16LittleEndian(rom, 0xAFFE); // BRA back to the same block
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2), 0xF01C); // FMOV FR1,FR0
        var bus = new FetchCountingBus(new DreamcastMachine(rom));
        var cpu = new Sh4(bus);
        cpu.Run(2, useDynarec: true);
        bus.OpcodeReads = 0;

        cpu.Run(2, useDynarec: true);

        Assert.Equal(0, bus.OpcodeReads);
        Assert.Equal(0xA0000000u, cpu.ProgramCounter);
    }

    [Fact]
    public void Sh4DynarecReusesInterpreterFallbackInTheDelaySlot()
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        BinaryPrimitives.WriteUInt16LittleEndian(rom, 0xAFFE); // BRA back to the same block.
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2), 0x0038); // LDTLB.
        var bus = new FetchCountingBus(new DreamcastMachine(rom));
        var cpu = new Sh4(bus);
        Assert.True(cpu.TryWritePeripheralRegister(0x1F000000, 4, 0x00345027));
        Assert.True(cpu.TryWritePeripheralRegister(0x1F000004, 4, 0x0C001174));
        cpu.Run(2, useDynarec: true);
        bus.OpcodeReads = 0;
        Assert.True(cpu.TryWritePeripheralRegister(0x1F000004, 4, 0x0C002174));

        cpu.Run(2, useDynarec: true);

        Assert.Equal(0, bus.OpcodeReads);
        Assert.Equal(0xA0000000u, cpu.ProgramCounter);
        Assert.True(cpu.TryReadPeripheralRegister(0xF7000000, 4, out uint data));
        Assert.Equal(0x0C002174u, data);
    }

    [Fact]
    public void Sh4DynarecResumesDeviceWriteInDelaySlotWithoutRepeatingTheBranch()
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program = [0xD102, 0xE20B, 0xAFFE, 0x2122];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(12), 0xA05F8044);

        var bus = new FetchCountingBus(new DreamcastMachine(rom));
        var cpu = new Sh4(bus);
        cpu.Run(2, useDynarec: false);
        cpu.Run(2, useDynarec: true);
        bus.OpcodeReads = 0;

        cpu.Run(2, useDynarec: true);

        Assert.Equal(1, bus.OpcodeReads);
        Assert.Equal(0xA0000004u, cpu.ProgramCounter);
    }

    [Fact]
    public void Sh4CompiledUncachedRamStoreUpdatesTheCanonicalCodePageVersion()
    {
        const uint ramAddress = 0xAD000000; // P2 alias in the second 16 MiB mirror
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program = [0xD102, 0xE207, 0x0009, 0x2122];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(12), ramAddress);

        ISh4Bus bus = new DreamcastMachine(rom);
        var cpu = new Sh4(bus);
        Assert.True(bus.TryGetCodePageVersion(0x8C000000, out ulong before));

        cpu.Run(4, useDynarec: true);

        Assert.Equal(7u, bus.Read32(0x8C000000));
        Assert.True(bus.TryGetCodePageVersion(0x8C000000, out ulong after));
        Assert.Equal(before + 1, after);
    }

    [Fact]
    public void Sh4CompiledBootRomBlockReusesTheEmbeddedLiteral()
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program = [0xD101, 0xAFFD, 0x0009];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), 0xDEADBEEF);

        var bus = new FetchCountingBus(new DreamcastMachine(rom));
        var cpu = new Sh4(bus);
        cpu.RunClocks(3, useDynarec: true);
        bus.LongReads = 0;

        cpu.RunClocks(3, useDynarec: true);

        Assert.Equal(0, bus.LongReads);
        Assert.Equal(0xDEADBEEFu, cpu.Registers[1]);
        Assert.Equal(0xA0000000u, cpu.ProgramCounter);
    }

    [Fact]
    public void Sh4CompiledLoadKeepsItsDependencyCycleInsideTheBlock()
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program = [0xD101, 0x7110, 0xAFFC, 0x0009, 0x0020, 0x0000];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), program[i]);
        var bus = new FetchCountingBus(new DreamcastMachine(rom));
        var cpu = new Sh4(bus);
        cpu.RunClocks(5, useDynarec: true);
        bus.OpcodeReads = 0;
        bus.ElapsedClocks = 0;

        cpu.RunClocks(5, useDynarec: true);

        Assert.Equal(0, bus.OpcodeReads);
        Assert.Equal(5, bus.ElapsedClocks);
        Assert.Equal(0x30u, cpu.Registers[1]);
        Assert.Equal(0xA0000000u, cpu.ProgramCounter);

        cpu.RunClocks(3, useDynarec: true);
        cpu.RunClocks(2, useDynarec: true);
        bus.OpcodeReads = 0;
        bus.ElapsedClocks = 0;

        cpu.RunClocks(3, useDynarec: true);

        Assert.Equal(0, bus.OpcodeReads);
        Assert.Equal(3, bus.ElapsedClocks);
        Assert.Equal(0xA0000004u, cpu.ProgramCounter);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4LoadStatusIncrementsTheAddressInTheOutgoingRegisterBank(bool useDynarec)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program = [0xD007, 0xE255, 0x428E, 0x0009, 0x4007, 0x0182];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), 0xA0000024);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(36), 0x40000000);
        var machine = new DreamcastMachine(rom);

        machine.Cpu.Run(program.Length, useDynarec);

        Assert.Equal(0x40000000u, machine.Cpu.StatusRegister);
        Assert.Equal(0x55u, machine.Cpu.Registers[0]);
        Assert.Equal(0xA0000028u, machine.Cpu.Registers[1]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4SleepAdvancesDevicesAndReturnsToTheInstructionAfterSleep(bool useDynarec)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program = [0xD105, 0x410E, 0x0009, 0x001B, 0xE32A];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(24), 0x40000000);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x600), 0x002B);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x602), 0x0009);
        var bus = new FetchCountingBus(new DreamcastMachine(rom));
        var cpu = new Sh4(bus);

        cpu.RunClocks(5, useDynarec);
        bus.OpcodeReads = 0;
        cpu.RunClocks(100, useDynarec);

        Assert.Equal(105, bus.ElapsedClocks);
        Assert.Equal(0, bus.OpcodeReads);
        Assert.Equal(0xA0000008u, cpu.ProgramCounter);
        Assert.Equal(0u, cpu.Registers[3]);

        bus.InterruptLevel = 8;
        cpu.Step();
        Assert.Equal(0x2E0u, cpu.InterruptEvent);
        bus.InterruptLevel = 0;
        cpu.Run(2, useDynarec);

        Assert.Equal(42u, cpu.Registers[3]);
        Assert.Equal(0xA000000Au, cpu.ProgramCounter);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4SignedArithmeticReportsOverflowAndClearsBothAccumulatorWords(bool useDynarec)
    {
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program = [0xD007, 0xE101, 0x301F, 0x0229, 0x301B, 0x0329, 0x3005, 0x0028, 0x040A, 0x051A];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), 0x7FFFFFFF);
        var machine = new DreamcastMachine(rom);

        machine.Cpu.Run(program.Length, useDynarec);

        Assert.Equal(0x7FFFFFFFu, machine.Cpu.Registers[0]);
        Assert.Equal(1u, machine.Cpu.Registers[2]);
        Assert.Equal(1u, machine.Cpu.Registers[3]);
        Assert.Equal(0u, machine.Cpu.Registers[4]);
        Assert.Equal(0u, machine.Cpu.Registers[5]);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Sh4MultiplyAccumulateSaturatesAndReadsTwoOperandsWhenRegistersAlias(bool useDynarec, bool word)
    {
        const uint address = 0xAC000000;
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xD007, 0xD208, 0x420A, 0xD309, 0x431A, 0x0058,
            word ? (ushort)0x400F : (ushort)0x000F, 0x040A, 0x051A
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2 * i), program[i]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), address);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(36), 0x7FFF);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(44), word ? 0x7FFFFFFAu : 0xFFFFFFFAu);
        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;
        if (word)
        {
            bus.Write16(address, 2);
            bus.Write16(address + 2, 3);
        }
        else
        {
            bus.Write32(address, 2);
            bus.Write32(address + 4, 3);
        }

        machine.Cpu.Run(program.Length, useDynarec);

        Assert.Equal(address + (word ? 4u : 8u), machine.Cpu.Registers[0]);
        Assert.Equal(word ? 1u : 0x7FFFu, machine.Cpu.Registers[4]);
        Assert.Equal(word ? 0x7FFFFFFFu : 0xFFFFFFFFu, machine.Cpu.Registers[5]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LoadTlbCopiesCcnRegistersAndInvalidationClearsValidity(bool useDynarec)
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        rom[0] = 0x38;
        rom[2] = 0x09;
        var machine = new DreamcastMachine(rom);
        var cpu = machine.Cpu;
        const uint entryAddress = 0xF6000500;
        const uint entryData = 0xF7000500;
        const uint virtualPage = 0x00345027;
        const uint physicalPageAndFlags = 0x0C001174;

        Assert.True(cpu.TryWritePeripheralRegister(0x1F000000, 4, virtualPage));
        Assert.True(cpu.TryWritePeripheralRegister(0x1F000004, 4, physicalPageAndFlags));
        Assert.True(cpu.TryWritePeripheralRegister(0x1F000010, 4, 5 << 10));
        cpu.Run(2, useDynarec);

        Assert.True(cpu.TryReadPeripheralRegister(entryAddress, 4, out uint translation));
        Assert.Equal(virtualPage | 0x300, translation);
        Assert.True(cpu.TryReadPeripheralRegister(entryData, 4, out uint data));
        Assert.Equal(physicalPageAndFlags, data);

        Assert.True(cpu.TryWritePeripheralRegister(0x1F000010, 4, 4));
        Assert.True(cpu.TryReadPeripheralRegister(entryAddress, 4, out translation));
        Assert.Equal(virtualPage | 0x200, translation);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MmuTranslatesInstructionsAndDataAndRaisesWriteProtection(bool useDynarec)
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        BinaryPrimitives.WriteUInt16LittleEndian(rom, 0xD101);             // MOV.L @(4,PC),R1
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2), 0x412B);   // JMP @R1
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(4), 0x0009);   // NOP
        const uint virtualPage = 0x00400000;
        const uint physicalPage = 0x0C002000;
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), virtualPage);
        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;
        var cpu = machine.Cpu;
        bus.Write16(physicalPage, 0x6212);     // MOV.L @R1,R2
        bus.Write16(physicalPage + 2, 0x2122); // MOV.L R2,@R1

        Assert.True(cpu.TryWritePeripheralRegister(0xF6000000, 4, virtualPage | 0x100));
        Assert.True(cpu.TryWritePeripheralRegister(0xF7000000, 4, physicalPage | 0x100));
        Assert.True(cpu.TryWritePeripheralRegister(0x1F000010, 4, 1));
        cpu.Run(4, useDynarec);
        Assert.Equal(0x21226212u, cpu.Registers[2]);
        Assert.Equal(virtualPage + 2, cpu.ProgramCounter);
        cpu.Step();
        Assert.Equal(0xC0u, cpu.ExceptionEvent);
        Assert.Equal(0x100u, cpu.ProgramCounter);
        Assert.True(cpu.TryReadPeripheralRegister(0x1F00000C, 4, out uint faultAddress));
        Assert.Equal(virtualPage, faultAddress);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MmuInstructionMissRunsTheRefillHandler(bool useDynarec)
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        BinaryPrimitives.WriteUInt16LittleEndian(rom, 0xD202); // MOV.L @(8,PC),R2
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2), 0x422E); // LDC R2,VBR
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(4), 0xD102); // MOV.L @(8,PC),R1
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(6), 0x412B); // JMP @R1
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(8), 0x0009); // NOP
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(12), 0xA0000000);
        const uint virtualPage = 0x00400000;
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(16), virtualPage);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x400), 0xE307); // MOV #7,R3
        var cpu = new DreamcastMachine(rom).Cpu;
        Assert.True(cpu.TryWritePeripheralRegister(0x1F000010, 4, 1));
        cpu.Run(5, useDynarec: false);
        Assert.Equal(virtualPage, cpu.ProgramCounter);

        cpu.Run(2, useDynarec);

        Assert.Equal(0x40u, cpu.ExceptionEvent);
        Assert.Equal(0xA0000402u, cpu.ProgramCounter);
        Assert.Equal(7u, cpu.Registers[3]);
        Assert.True(cpu.TryReadPeripheralRegister(0x1F00000C, 4, out uint faultAddress));
        Assert.Equal(virtualPage, faultAddress);
    }

    [Fact]
    public void MmuReadMissUsesTheRefillVector()
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        BinaryPrimitives.WriteUInt16LittleEndian(rom, 0xD100);           // MOV.L @(0,PC),R1
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2), 0x6012); // MOV.L @R1,R0
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(4), 0x00400000);
        var cpu = new DreamcastMachine(rom).Cpu;

        Assert.True(cpu.TryWritePeripheralRegister(0x1F000010, 4, 1));
        cpu.Run(2, useDynarec: false);
        Assert.Equal(0x40u, cpu.ExceptionEvent);
        Assert.Equal(0x400u, cpu.ProgramCounter);
    }

    [Fact]
    public void DynarecReusesTranslatedBlockAndFetchesNewCodeAfterRemap()
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        BinaryPrimitives.WriteUInt16LittleEndian(rom, 0xD101);            // MOV.L @(4,PC),R1
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2), 0x412B);  // JMP @R1
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(4), 0x0009);
        const uint virtualPage = 0x00400000;
        const uint firstPage = 0x0C002000;
        const uint secondPage = 0x0C003000;
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), virtualPage);
        var bus = new FetchCountingBus(new DreamcastMachine(rom));
        var cpu = new Sh4(bus);
        WriteLoop(firstPage, 0x7001);
        WriteLoop(secondPage, 0x7004);
        MapPage(firstPage);
        cpu.Run(3, useDynarec: false);
        Assert.Equal(virtualPage, cpu.ProgramCounter);

        cpu.Run(3, useDynarec: true);
        Assert.Equal(1u, cpu.Registers[0]);
        int fetches = bus.OpcodeReads;
        cpu.Run(3, useDynarec: true);
        Assert.Equal(2u, cpu.Registers[0]);
        Assert.Equal(fetches, bus.OpcodeReads);

        MapPage(secondPage);
        cpu.Run(3, useDynarec: true);
        Assert.Equal(6u, cpu.Registers[0]);
        Assert.True(bus.OpcodeReads > fetches);

        void MapPage(uint physical)
        {
            Assert.True(cpu.TryWritePeripheralRegister(0x1F000010, 4, 5));
            Assert.True(cpu.TryWritePeripheralRegister(0xF6000000, 4, virtualPage | 0x100));
            Assert.True(cpu.TryWritePeripheralRegister(0xF7000000, 4, physical | 0x100));
        }

        void WriteLoop(uint address, ushort increment)
        {
            bus.Write16(address, increment);
            bus.Write16(address + 2, 0xAFFD); // BRA to the ADD
            bus.Write16(address + 4, 0x0009);
        }
    }

    [Fact]
    public void Sh4FirstWriteThroughRamMirrorDiscardsProtectedBlock()
    {
        const uint code = 0xAC010000;
        const uint mirroredData = 0xAD010100;
        byte[] rom = new byte[DreamcastMachine.BootRomSize];
        BinaryPrimitives.WriteUInt16LittleEndian(rom, 0xD101); // MOV.L @(4,PC),R1
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2), 0x412B); // JMP @R1
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(4), 0x0009);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), code);
        var bus = new FetchCountingBus(new DreamcastMachine(rom), exposeDirectRam: true);
        bus.Write16(code, 0x7001); // ADD #1,R0
        bus.Write16(code + 2, 0xAFFD); // BRA to the ADD
        bus.Write16(code + 4, 0x0009);
        var cpu = new Sh4(bus);
        cpu.Run(3, useDynarec: false);
        cpu.Run(3, useDynarec: true);
        Assert.Equal(code, cpu.ProgramCounter);

        bus.OpcodeReads = 0;
        bus.Write32(mirroredData, 1);
        cpu.Run(3, useDynarec: true);
        Assert.True(bus.OpcodeReads > 0);

        bus.OpcodeReads = 0;
        bus.Write32(mirroredData, 2);
        cpu.Run(3, useDynarec: true);
        Assert.Equal(0, bus.OpcodeReads);
        Assert.Equal(3u, cpu.Registers[0]);
    }

    [Fact]
    public void DynarecReusesShortLoopAcrossDifferentBudgets()
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        BinaryPrimitives.WriteUInt16LittleEndian(rom, 0x7001);           // ADD #1,R0
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2), 0xAFFD); // BRA to the ADD
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(4), 0x0009);
        var bus = new FetchCountingBus(new DreamcastMachine(rom));
        var cpu = new Sh4(bus);

        cpu.RunClocks(3, useDynarec: true);
        Assert.Equal(1u, cpu.Registers[0]);
        int fetches = bus.OpcodeReads;

        cpu.RunClocks(9, useDynarec: true);
        Assert.Equal(4u, cpu.Registers[0]);
        Assert.Equal(fetches, bus.OpcodeReads);
        Assert.Equal(12, bus.ElapsedClocks);
    }

    [Fact]
    public void DynarecReusesBlockAfterLoadAndChargesTheEntryStall()
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        BinaryPrimitives.WriteUInt16LittleEndian(rom, 0xD002);            // MOV.L @(8,PC),R0
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2), 0x320C);  // ADD R0,R2
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(4), 0xAFFC);  // BRA to the load
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(6), 0x0009);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(12), 7);
        var bus = new FetchCountingBus(new DreamcastMachine(rom));
        var cpu = new Sh4(bus);

        cpu.Step();
        cpu.RunClocks(4, useDynarec: true);
        Assert.Equal(7u, cpu.Registers[2]);
        int fetches = bus.OpcodeReads;

        cpu.Step();
        cpu.RunClocks(4, useDynarec: true);
        Assert.Equal(14u, cpu.Registers[2]);
        Assert.Equal(fetches + 1, bus.OpcodeReads);
        Assert.Equal(10, bus.ElapsedClocks);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4PcRelativeDelaySlotUsesItsInstructionAddress(bool useDynarec)
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        BinaryPrimitives.WriteUInt16LittleEndian(rom, 0xA006);            // BRA to 0x10
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2), 0xD001);  // MOV.L @(4,PC),R0
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), 0x12345678);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(20), 0x87654321);
        var bus = new FetchCountingBus(new DreamcastMachine(rom));
        var cpu = new Sh4(bus);

        cpu.Run(2, useDynarec);
        Assert.Equal(0x12345678u, cpu.Registers[0]);
        Assert.Equal(0xA0000010u, cpu.ProgramCounter);
        Assert.Equal(useDynarec ? 0 : 1, bus.LongReads);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4FloatingRegisterTransfersUseTheSelectedBank(bool useDynarec)
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        ushort[] program =
        [
            0xF29D, 0xF24D, 0xF42C, 0xF41D, 0x015A, // FLDI1, FNEG, FMOV, FLDS, STS FPUL
            0xFBFD, 0xF29D, 0xF21D, 0x025A,         // Switch bank and read positive one
            0xFBFD, 0xF25D, 0xF21D, 0x035A          // Restore bank and take the absolute value
        ];
        for (int i = 0; i < program.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(i * 2), program[i]);
        var cpu = new DreamcastMachine(rom).Cpu;

        cpu.Run(program.Length, useDynarec);

        Assert.Equal(0xBF800000u, cpu.Registers[1]);
        Assert.Equal(0x3F800000u, cpu.Registers[2]);
        Assert.Equal(0x3F800000u, cpu.Registers[3]);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Sh4IllegalOpcodeRaisesGuestExceptionAndSavesTheResumeAddress(bool useDynarec, bool delaySlot)
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        BinaryPrimitives.WriteUInt16LittleEndian(rom, delaySlot ? (ushort)0xA006 : (ushort)0x0009);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2), 0xFFFF);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100), 0x0042); // STC SPC,R0
        var cpu = new DreamcastMachine(rom).Cpu;

        cpu.Run(2, useDynarec);
        Assert.Equal(delaySlot ? 0x1A0u : 0x180u, cpu.ExceptionEvent);
        Assert.Equal(0x100u, cpu.ProgramCounter);

        cpu.Step();
        Assert.Equal(delaySlot ? 0xA0000000u : 0xA0000002u, cpu.Registers[0]);
    }

    [Fact]
    public void Sh4InstructionCacheRetainsOldCodeUntilCcrInvalidatesIt()
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        BinaryPrimitives.WriteUInt16LittleEndian(rom, 0xD101);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(2), 0x412B);
        BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(4), 0x0009);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), 0x8C000000);
        var machine = new DreamcastMachine(rom);
        ISh4Bus bus = machine;
        bus.Write32(0x0C000000, 0xAFFDE001); // MOV #1,R0 ; BRA back to the MOV
        bus.Write16(0x0C000004, 0x0009);
        bus.Write32(0xFF00001C, 0x0100); // ICE
        machine.Cpu.Run(6, useDynarec: false);
        Assert.Equal(1u, machine.Cpu.Registers[0]);
        Assert.Equal(0x0C000001u, bus.Read32(0xF0000000));

        bus.Write16(0xAC000000, 0xE002); // Modify RAM via an uncached mirror.
        machine.Cpu.Run(3, useDynarec: false);
        Assert.Equal(1u, machine.Cpu.Registers[0]);

        bus.Write32(0xFF00001C, 0x0900); // ICE + ICI
        Assert.Equal(0x0100u, bus.Read32(0xFF00001C));
        Assert.Equal(0x0C000000u, bus.Read32(0xF0000000));
        machine.Cpu.Run(3, useDynarec: false);
        Assert.Equal(2u, machine.Cpu.Registers[0]);
    }

    private sealed class FetchCountingBus(ISh4Bus bus, bool exposeDirectRam = false) : ISh4Bus
    {
        public Sh4DirectRam DirectRam => exposeDirectRam ? bus.DirectRam : default;
        public int OpcodeReads { get; set; }
        public int LongReads { get; set; }
        public int ElapsedClocks { get; set; }
        public int InterruptLevel { get; set; }
        public void AdvanceInstructions(int clocks) => ElapsedClocks += clocks;

        public ushort Read16(uint address)
        {
            OpcodeReads++;
            return bus.Read16(address);
        }

        public byte Read8(uint address) => bus.Read8(address);
        public uint Read32(uint address)
        {
            LongReads++;
            return bus.Read32(address);
        }

        public bool TryReadImmutableCode(uint address, int size, out uint value) =>
            bus.TryReadImmutableCode(address, size, out value);
        public void Write8(uint address, byte value) => bus.Write8(address, value);
        public void Write16(uint address, ushort value) => bus.Write16(address, value);
        public void Write32(uint address, uint value) => bus.Write32(address, value);
        public bool TryGetCodePageVersion(uint pageAddress, out ulong version) => bus.TryGetCodePageVersion(pageAddress, out version);
    }

    [Fact]
    public void GdRomPioReportsTocAndStreamsHighDensitySectorsThroughG1()
    {
        const uint data = 0xA05F7080;
        const uint reason = 0xA05F7088;
        const uint byteCountLow = 0xA05F7090;
        const uint byteCountHigh = 0xA05F7094;
        const uint status = 0xA05F709C;
        var machine = new DreamcastMachine(new byte[DreamcastMachine.BootRomSize]);
        var bus = (ISh4Bus)machine;
        var framesRead = new List<int>();

        machine.DiscDrive.SetDisc([new(1, 1, 150, 250, false), new(2, 3, 45150, 45152, false)],
            (frame, destination) =>
            {
                if (frame is < 45150 or >= 45152)
                    return false;
                framesRead.Add(frame);
                destination.Span.Fill(frame == 45150 ? (byte)0x12 : (byte)0x34);
                return true;
            });

        SendPacket([0x14, 1, 0, 1, 0x98, 0, 0, 0, 0, 0, 0, 0]);
        var toc = new byte[408];
        for (int index = 0; index < toc.Length; index += 2)
            BinaryPrimitives.WriteUInt16LittleEndian(toc.AsSpan(index), bus.Read16(data));
        Assert.Equal(0x4100B05Eu, BinaryPrimitives.ReadUInt32BigEndian(toc.AsSpan(8)));
        Assert.Equal(0x41030000u, BinaryPrimitives.ReadUInt32BigEndian(toc.AsSpan(396)));
        Assert.Equal(3, bus.Read8(reason));

        bus.Write8(byteCountLow, 0);
        bus.Write8(byteCountHigh, 4);
        SendPacket([0x30, 0x20, 0, 0xB0, 0x5E, 0, 0, 0, 0, 0, 2, 0]);
        Assert.True(machine.DiscDrive.InterruptPending);
        Assert.Equal(0x58, bus.Read8(status));
        Assert.False(machine.DiscDrive.InterruptPending);
        Assert.Equal(4, bus.Read8(byteCountHigh));
        for (int i = 0; i < 1024; i++)
            Assert.Equal(0x1212, bus.Read16(data));
        Assert.Equal(2, bus.Read8(reason));
        for (int i = 0; i < 1024; i++)
            Assert.Equal(0x3434, bus.Read16(data));
        Assert.Equal(new[] { 45150, 45151 }, framesRead);
        Assert.Equal(0x50, bus.Read8(status));

        SendPacket([0x30, 0x20, 0, 0x20, 0, 0, 0, 0, 0, 0, 1, 0]);
        Assert.Equal(0x51, bus.Read8(status));
        SendPacket([0x13, 0, 0, 0, 10, 0, 0, 0, 0, 0, 0, 0]);
        Assert.Equal(0x00F0, bus.Read16(data));
        Assert.Equal(0x0005, bus.Read16(data));
        Assert.Equal(0, bus.Read16(data));
        Assert.Equal(0, bus.Read16(data));
        Assert.Equal(0x0021, bus.Read16(data));

        SendPacket([0x11, 0, 4, 0, 6, 0, 0, 0, 0, 0, 0, 0]);
        Assert.Equal(0xB400, bus.Read16(data));
        Assert.Equal(0x0019, bus.Read16(data));
        Assert.Equal(0x0800, bus.Read16(data));

        SendPacket([0x12, 0, 5, 0, 5, 0, 0, 0, 0, 0, 0, 0]);
        Assert.Equal(0x58, bus.Read8(status));
        Assert.Equal(2, bus.Read8(reason));
        Assert.Equal(5, bus.Read8(byteCountLow));
        Assert.Equal(0, bus.Read16(data));
        bus.Write16(data, 0xFF60);
        bus.Write16(data, 0xFFFF);
        bus.Write16(data, 0xFF04);
        Assert.Equal(3, bus.Read8(reason));
        Assert.Equal(0x50, bus.Read8(status));

        SendPacket([0x11, 0, 4, 0, 6, 0, 0, 0, 0, 0, 0, 0]);
        Assert.Equal(0x6000, bus.Read16(data));
        Assert.Equal(0x0039, bus.Read16(data));
        Assert.Equal(0x0400, bus.Read16(data));

        SendPacket([0x10, 0, 2, 0, 6, 0, 0, 0, 0, 0, 0, 0]);
        Assert.Equal(0x0341, bus.Read16(data));
        Assert.Equal(0x0001, bus.Read16(data));
        Assert.Equal(0x5FB0, bus.Read16(data));

        SendPacket([0x15, 0, 2, 0, 6, 0, 0, 0, 0, 0, 0, 0]);
        Assert.Equal(0x0001, bus.Read16(data));
        Assert.Equal(0x0003, bus.Read16(data));
        Assert.Equal(0x5EB0, bus.Read16(data));

        SendPacket([0x40, 1, 0, 0, 14, 0, 0, 0, 0, 0, 0, 0]);
        Assert.Equal(0x1500, bus.Read16(data));
        Assert.Equal(0x0E00, bus.Read16(data));
        Assert.Equal(0x0341, bus.Read16(data));
        Assert.Equal(0x0001, bus.Read16(data));
        Assert.Equal(0x0100, bus.Read16(data));
        Assert.Equal(0x0000, bus.Read16(data));
        Assert.Equal(0x5FB0, bus.Read16(data));

        byte[] rawSector = new byte[2352];
        rawSector[0] = 0xFF;
        rawSector[12] = 0x42;
        machine.DiscDrive.SetDisc([new(1, 2, 150, 152, true)], (_, _) => false,
            readRaw: (frame, destination) =>
            {
                rawSector[^1] = (byte)frame;
                rawSector.AsSpan().CopyTo(destination.Span);
                return true;
            });
        SendPacket([0x30, 0xE6, 0, 0, 150, 0, 0, 0, 0, 0, 1, 0]);
        Assert.Equal(0x0042, bus.Read16(data));
        for (int index = 2; index < 2338; index += 2)
            Assert.Equal(0, bus.Read16(data));
        Assert.Equal(0x9600, bus.Read16(data));
        Assert.Equal(3, bus.Read8(reason));

        bus.Write32(0xA05F74B8, 0x8843407F);
        bus.Write32(0xA05F7404, 0x8C000000);
        bus.Write32(0xA05F7408, 4704);
        bus.Write32(0xA05F740C, 1);
        bus.Write32(0xA05F7414, 1);
        bus.Write8(0xA05F7084, 1);
        SendPacket([0x31, 2, 0, 0, 150, 0, 0, 2, 0, 0, 0, 0]);
        bus.Write32(0xA05F7418, 1);
        bus.AdvanceInstructions(300_000);
        Assert.Equal(4704u, bus.Read32(0xA05F74F8));
        Assert.Equal(0x96, bus.Read8(0x8C000000 + 2351));
        Assert.Equal(0xFF, bus.Read8(0x8C000000 + 2352));
        Assert.Equal(0x97, bus.Read8(0x8C000000 + 4703));
        Assert.Equal(3, bus.Read8(reason));

        void SendPacket(ReadOnlySpan<byte> packet)
        {
            bus.Write8(status, 0xA0);
            Assert.Equal(1, bus.Read8(reason));
            for (int index = 0; index < packet.Length; index += 2)
                bus.Write16(data, BinaryPrimitives.ReadUInt16LittleEndian(packet[index..]));
        }
    }
}
