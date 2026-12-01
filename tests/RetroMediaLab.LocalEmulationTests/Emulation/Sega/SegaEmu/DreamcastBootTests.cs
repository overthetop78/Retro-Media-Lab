using System.Buffers.Binary;
using RetroMediaLab.Chips.Controllers.Sega.Holly;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu;

public sealed partial class DreamcastBootTests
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
