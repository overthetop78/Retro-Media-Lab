using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
using RetroMediaLab.Emulation.Contracts;
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;
using System.Reflection;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu;

[Collection("Dreamcast boot")]
public sealed partial class DreamcastBootTests
{
    [Fact]
    public void BootstrapFirmwareProvidesFormattedSystemPreferencesWithoutAFlashImage()
    {
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            const uint user = 0xA021C000;
            for (int i = 0; i < 16; i++)
                Assert.Equal("KATANA_FLASH____"u8[i], bus.ReadMemory8(user + (uint)i));
            Assert.Equal((byte)2, bus.ReadMemory8(user + 16));
            Assert.Equal((ushort)5, bus.ReadMemory16(user + 64));
            Assert.Equal((byte)1, bus.ReadMemory8(user + 64 + 7));
            const uint preferences = user + 64;
            ushort crc = 0xFFFF;
            for (uint offset = 0; offset < 62; offset++)
            {
                byte data = bus.ReadMemory8(preferences + offset);
                for (int bit = 7; bit >= 0; bit--)
                {
                    bool feedback = ((crc >> 15) ^ ((data >> bit) & 1)) != 0;
                    crc = unchecked((ushort)(crc << 1));
                    if (feedback)
                        crc ^= 0x1021;
                }
            }
            Assert.Equal(unchecked((ushort)~crc), bus.ReadMemory16(preferences + 62));
            Assert.Equal(0, bus.ReadMemory8(0xA021FFC0) & 0x80);
        }, supplyFlash: false);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    [InlineData(false, false, true)]
    public void MapleDmaReadsControllerAndReportsDisconnectedPort(bool fromVblank, bool wrap, bool inputWrap)
    {
        uint table = inputWrap ? 0x0CFFFFE0u : 0x0C002000u;
        uint reply = wrap ? 0x0CFFFFE0u : 0x0C003000u;
        const uint status = 0xA05F6900;
        const uint mapleEnd = 1u << 12;
        const uint mapleProtection = 0xA05F6C8C;
        const uint mapleAccessibleRam = 0x6155007F;
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            core.SetInput(EmulationInputSnapshot.Empty with
            {
                Controllers = [new EmulationControllerState(1, -24 << 8, 26 << 8, 0, 0, 0x21 << 7, 0x83 << 7)]
            });
            core.RunFrame();
            List<uint> commands = [inputWrap ? 6u : 0u, reply, 0x00002001];
            if (inputWrap)
                commands.AddRange(new uint[6]);
            commands.AddRange([1, reply + 128, 0x01002009, 0x01000000,
                0x80010000, reply + 160, 0x00406001]);
            for (int i = 0; i < commands.Count; i++)
                bus.WriteMemory32(table + (uint)(i * 4), commands[i]);
            // The synthetic firmware does not perform the BIOS DMA-area initialization.
            bus.WriteMemory32(mapleProtection, mapleAccessibleRam);
            bus.WriteMemory32(0xA05F6C04, table);
            bus.WriteMemory32(0xA05F6C10, fromVblank ? 1u : 0u);
            bus.WriteMemory32(0xA05F6C14, 1);
            if (!fromVblank)
            {
                bus.WriteMemory32(0xA05F6C18, 1);
                Assert.Equal(1u, bus.ReadMemory32(0xA05F6C18));
            }
            Assert.Equal(0u, bus.ReadMemory32(reply));
            if (!fromVblank && !wrap && !inputWrap)
            {
                using var pendingState = new MemoryStream();
                using (var writer = new BinaryWriter(pendingState, System.Text.Encoding.UTF8, leaveOpen: true))
                    MapleMachine.SerializeDevices(writer);
                pendingState.Position = 0;
                using var reader = new BinaryReader(pendingState, System.Text.Encoding.UTF8, leaveOpen: true);
                MapleMachine.DeserializeDevices(reader, (int)DreamcastStateVersion.Current, rollback: true);
                Assert.Equal(1u, bus.ReadMemory32(0xA05F6C18));
                Assert.Equal(0u, bus.ReadMemory32(reply));
            }
            core.RunFrame();
            bus.WriteMemory32(0xA05F6C10, 0);
            core.RunFrame();
            Assert.Equal(0x1C200005u, bus.ReadMemory32(reply));
            Assert.Equal(0x01000000u, bus.ReadMemory32(reply + 4));
            Assert.Equal(0x03200008u, bus.ReadMemory32(reply + 128));
            Assert.Equal(0x2183FFFBu, bus.ReadMemory32(reply + 136));
            Assert.Equal(0x80809A68u, bus.ReadMemory32(reply + 140));
            Assert.Equal(uint.MaxValue, bus.ReadMemory32(reply + 160));
            Assert.Equal(0u, bus.ReadMemory32(0xA05F6C18));
            Assert.Equal(mapleEnd, bus.ReadMemory32(status) & mapleEnd);
            bus.WriteMemory32(status, mapleEnd);
            Assert.Equal(0u, bus.ReadMemory32(status) & mapleEnd);
            bus.WriteMemory32(reply, 0);
            bus.WriteMemory32(reply + 128, 0);
            bus.WriteMemory32(reply + 160, 0);
            bus.WriteMemory32(0xA05F6C18, 1);
            Assert.Equal(0u, bus.ReadMemory32(reply));
            Assert.Equal(0u, bus.ReadMemory32(reply + 128));
            bus.WriteMemory32(0xA05F6C14, 0);
            core.RunFrame();
            Assert.Equal(0u, bus.ReadMemory32(reply));
            Assert.Equal(0u, bus.ReadMemory32(reply + 128));
            Assert.Equal(0u, bus.ReadMemory32(reply + 160));
            Assert.Equal(0u, bus.ReadMemory32(0xA05F6C18));
            Assert.Equal(0u, bus.ReadMemory32(status) & mapleEnd);
            if (!wrap && !inputWrap && !fromVblank)
            {
                const uint invalidReply = 0x0FFFFFE0;
                const uint overrun = 1u << 9;
                bus.WriteMemory32(invalidReply, 0xA5A5A5A5);
                bus.WriteMemory32(table + 4, invalidReply);
                bus.WriteMemory32(0xA05F6908, overrun);
                bus.WriteMemory32(0xA05F6C14, 1);
                bus.WriteMemory32(0xA05F6C18, 1);
                core.RunFrame();
                Assert.Equal(0xA5A5A5A5u, bus.ReadMemory32(invalidReply));
                Assert.Equal(overrun, bus.ReadMemory32(0xA05F6908) & overrun);
                Assert.Equal(0u, bus.ReadMemory32(0xA05F6C18));
            }
        });
    }

    [Fact]
    public void PowerVrDmaHonorsProtectedRamRange()
    {
        uint[] observations = new uint[9];
        bool completed = false;
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            Assert.True(completed);
            Assert.Equal(new uint[] { 0u, 1u << 6, 0x11223344u, 0u, 32u, 1u << 7, 0u, 0u, 0x55667788u }, observations);
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(0xFFA00040, 0x8201);
            const uint ramStart = 0x8C0FFFE0;
            const uint palette = 0xA05F9000;
            const uint errors = 0xA05F6908;
            const uint protection = 0xA05F7C80;
            const uint start = 0xA05F7C18;

            bus.WriteMemory32(ramStart, 0x11223344);
            bus.WriteMemory32(ramStart + 32, 0x55667788);
            bus.WriteMemory32(protection, 0x67024040);
            bus.WriteMemory32(protection, 0x00007F00);
            bus.WriteMemory32(0xA05F7C00, palette);
            bus.WriteMemory32(0xA05F7C08, 64);
            bus.WriteMemory32(0xA05F7C14, 1);

            bus.WriteMemory32(0xA05F7C04, ramStart + 32);
            bus.WriteMemory32(start, 1);
            observations[0] = bus.ReadMemory32(start);
            observations[1] = bus.ReadMemory32(errors);
            bus.WriteMemory32(errors, 1u << 6);

            bus.WriteMemory32(0xA05F7C04, ramStart);
            bus.WriteMemory32(start, 1);
            int afterFirstTransfer = bus.RegisterTimer(0, (_, _, _, _) =>
            {
                observations[2] = bus.ReadMemory32(palette);
                observations[3] = bus.ReadMemory32(palette + 32);
                observations[4] = bus.ReadMemory32(0xA05F7CF8);
                observations[5] = bus.ReadMemory32(errors);
                observations[6] = bus.ReadMemory32(start);
                observations[7] = bus.ReadMemory32(0xA05F6900) & (1u << 11);

                bus.WriteMemory32(protection, 0x67027F00);
                bus.WriteMemory32(start, 1);
                return 0;
            });
            int afterRetry = bus.RegisterTimer(0, (_, _, _, _) =>
            {
                observations[8] = bus.ReadMemory32(palette + 32);
                completed = true;
                return 0;
            });
            bus.RequestTimer(afterRetry, 2048);
            bus.RequestTimer(afterFirstTransfer, 1024);
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void HollySortDmaFollowsLinksAndSubmitsEveryBurst(bool wideShifted, bool wrap)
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
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            const uint table = 0x0C012000;
            uint packetBase = wrap ? 0x0CFFFF60u : table;
            for (int i = 0; i < ram.Length; i += sizeof(uint))
                bus.WriteMemory32(packetBase + (uint)i, BinaryPrimitives.ReadUInt32LittleEndian(ram.AsSpan(i)));
            if (wrap)
            {
                bus.WriteMemory32(table, BinaryPrimitives.ReadUInt32LittleEndian(ram));
                bus.WriteMemory32(table + 4, BinaryPrimitives.ReadUInt32LittleEndian(ram.AsSpan(4)));
            }

            bus.WriteMemory32(0xA05F8144, 0x80000000); // TA_LIST_INIT
            bus.WriteMemory32(0xA05F6810, table);
            bus.WriteMemory32(0xA05F6814, packetBase);
            bus.WriteMemory32(0xA05F6818, wideShifted ? 1u : 0u);
            bus.WriteMemory32(0xA05F681C, wideShifted ? 1u : 0u);
            bus.WriteMemory32(0xA05F6820, 1);

            byte[] parameters = ReadTileParameters();
            Assert.Equal(256, parameters.Length);
            for (int i = 0; i < 2; i++)
                Assert.Equal(ram.AsSpan(0x80 + i * 0x80, 128).ToArray(),
                    parameters.AsSpan(i * 128, 128).ToArray());

            Assert.Equal(0u, bus.ReadMemory32(0xA05F6820));
            Assert.Equal(table + 32, bus.ReadMemory32(0xA05F6810));
            Assert.Equal(2u, bus.ReadMemory32(0xA05F6860));
            Assert.Equal(1u << 20, bus.ReadMemory32(0xA05F6900) & (1u << 20));
        });
    }

    [Fact]
    public void BootstrapFirmwareProgramsAndErasesFlashWithoutChangingFactoryData()
    {
        const uint factory = 0x1A000, user = 0x1FF80, userPartition = 0x1C000, flashBase = 0xA0200000;
        const uint source = 0x8C002000;
        const uint service = 0x8C001004;
        const uint entry = 0xA0000004;
        WithSyntheticBoot([0xAFFE, 0x0009, 0x410B, 0x0009, 0xAFFE, 0x0009], false, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory16(service, DreamcastReios.Opcode);
            cpu.WriteMemory8(source, 0xAA);
            cpu.WriteMemory8(source + 1, 0x55);

            uint Invoke(uint command, uint offset, uint length)
            {
                cpu.Registers[1] = service;
                cpu.Registers[4] = offset;
                cpu.Registers[5] = source;
                cpu.Registers[6] = length;
                cpu.Registers[7] = command;
                cpu.ProgramCounter = entry;
                core.RunFrame();
                Assert.Equal(entry + 4, cpu.ProgramCounter);
                return cpu.Registers[0];
            }

            byte factoryByte = cpu.ReadMemory8(flashBase + factory);
            Assert.NotEqual(byte.MaxValue, factoryByte);
            Assert.Equal(2u, Invoke(2, user, 2));
            Assert.Equal((byte)0xAA, cpu.ReadMemory8(flashBase + user));
            Assert.Equal((byte)0x55, cpu.ReadMemory8(flashBase + user + 1));
            cpu.WriteMemory8(source, 0xF0);
            Assert.Equal(1u, Invoke(2, user, 1));
            Assert.Equal((byte)0xA0, cpu.ReadMemory8(flashBase + user));
            Assert.Equal(uint.MaxValue, Invoke(2, factory - 1, 2));
            Assert.Equal(uint.MaxValue, Invoke(3, factory, 0));
            Assert.Equal(uint.MaxValue, Invoke(3, user + 1, 0));
            Assert.Equal((byte)0xFF, cpu.ReadMemory8(flashBase + factory - 1));
            Assert.Equal(factoryByte, cpu.ReadMemory8(flashBase + factory));
            Assert.Equal(0u, Invoke(3, userPartition, 0));
            Assert.Equal(uint.MaxValue, cpu.ReadMemory32(flashBase + user));
        });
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
        const uint flashVector = 0x8C0000B8;
        const uint flashService = 0x8C001004;
        WithSyntheticBoot([0x6112, 0x410B, 0x0009, 0xAFFE, 0x0009], true, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0xA0000006u, cpu.ProgramCounter);
            Assert.Equal(length == uint.MaxValue ? uint.MaxValue : 0u, cpu.Registers[0]);
            Assert.Equal(offset, cpu.ReadMemory32(buffer));
            Assert.Equal(length, cpu.ReadMemory32(buffer + 4));
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(flashVector, flashService);
            cpu.WriteMemory16(flashService, DreamcastReios.Opcode);
            cpu.Registers[1] = flashVector;
            cpu.Registers[4] = partition;
            cpu.Registers[5] = buffer;
            cpu.Registers[7] = 0;
            cpu.WriteMemory32(buffer, uint.MaxValue);
            cpu.WriteMemory32(buffer + 4, uint.MaxValue);
        });
    }

    [Theory]
    [InlineData(false, 2u, 2u)]
    [InlineData(true, 2u, 2u)]
    [InlineData(false, 3u, uint.MaxValue)]
    [InlineData(true, 3u, uint.MaxValue)]
    public void BootstrapFirmwareReadsFlashWithinBounds(bool useDynarec, uint count, uint result)
    {
        const uint buffer = 0x8C002000;
        const uint service = 0x8C001004;
        WithSyntheticBoot([0x410B, 0x0009, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0xA0000004u, cpu.ProgramCounter);
            Assert.Equal(0u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(result, cpu.Registers[0]);
            Assert.Equal(count == 2 ? 0x1122CC3Au : 0x11223344u, cpu.ReadMemory32(buffer));
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory16(service, DreamcastReios.Opcode);
            cpu.Registers[1] = service;
            cpu.Registers[4] = 0x1FFFE;
            cpu.Registers[5] = buffer;
            cpu.Registers[6] = count;
            cpu.Registers[7] = 1;
            cpu.WriteMemory32(buffer, 0x11223344);
        }, initializeFlash: flash =>
        {
            "KATANA_FLASH____"u8.CopyTo(flash.AsSpan(0x1C000));
            flash[0x1C010] = 2;
            flash[^2] = 0x3A;
            flash[^1] = 0xCC;
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BootstrapFirmwareCopiesFlashSystemInfoAndReturnsItsAddress(bool useDynarec)
    {
        const uint systemInfo = 0x8C000068;
        const uint systemVector = 0x8C0000B0;
        const uint systemService = 0x8C001000;
        var expected = new byte[24];
        WithSyntheticBoot([0x6112, 0xE700, 0x410B, 0x0009, 0x6803, 0xE703, 0x410B,
            0x0009, 0xAFFE, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0xA0000010u, cpu.ProgramCounter);
            Assert.Equal(0u, cpu.ReadMemory32(0xFF000024));
            Assert.Equal(0u, cpu.Registers[8]);
            Assert.Equal(systemInfo, cpu.Registers[0]);
            for (int i = 0; i < expected.Length; i++)
                Assert.Equal(expected[i], cpu.ReadMemory8(systemInfo + (uint)i));
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(systemVector, systemService);
            cpu.WriteMemory16(systemService, DreamcastReios.Opcode);
            cpu.Registers[1] = systemVector;
            for (uint i = 0; i < 8; i++)
                expected[i] = cpu.ReadMemory8(0xA021A056 + i);
            for (uint i = 0; i < 5; i++)
                expected[8 + i] = cpu.ReadMemory8(0xA021A000 + i);
            for (uint i = 0; i < expected.Length; i++)
                cpu.WriteMemory8(systemInfo + i, (byte)~expected[i]);
        }, initializeFlash: flash =>
        {
            "ABCD1234"u8.CopyTo(flash.AsSpan(0x1A056));
            "00110"u8.CopyTo(flash.AsSpan(0x1A000));
        });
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
        const uint service = 0x8C001006;
        WithSyntheticBoot([0xAFFE, 0x0009, 0x410B, 0x0009, 0xAFFE, 0x0009], useDynarec, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            uint Call(uint operation, uint arg, uint output)
            {
                cpu.Registers[1] = service;
                cpu.Registers[4] = arg;
                cpu.Registers[5] = output;
                cpu.Registers[6] = 0;
                cpu.Registers[7] = operation;
                cpu.ProgramCounter = 0xA0000004;
                core.RunFrame();
                Assert.Equal(0xA0000008u, cpu.ProgramCounter);
                return cpu.Registers[0];
            }
            try
            {
                GdRom.Media.Mount(core, [new(2, 3, 45150, 45152, false)], (frame, buffer) =>
                {
                    if (frame is < 45150 or >= 45152)
                        return false;
                    buffer.Span.Fill((byte)(frame - 45149));
                    return true;
                }, (_, _) => false, (_, _) => false);
                cpu.WriteMemory16(service, DreamcastReios.Opcode);
                Call((uint)DreamcastGdRomHleContracts.EntryPoint.GDROM_INIT_SYSTEM, 0, 0);
                cpu.WriteMemory32(parameters, command == 0x11 ? 45150u : mode);
                cpu.WriteMemory32(parameters + 4, command == 0x11 ? 2u : 0x160u);
                cpu.WriteMemory32(parameters + 8, command == 0x11 ? 0x8C004000u : 0xFFu);
                cpu.WriteMemory32(parameters + 12, 4);
                ReadOnlySpan<byte> version = "GDC Version 1.10 1999-03-31"u8;
                cpu.WriteMemory8(mode + (uint)version.Length + 1, 0xA5);
                cpu.WriteMemory32(status + 8, uint.MaxValue);
                uint request = Call(0, command, command == 0x18 ? 0 : parameters);
                Assert.NotEqual(0u, request);
                Call(2, 0, 0);
                if (command == 0x11)
                {
                    Assert.Equal(1u << 14, cpu.ReadMemory32(0xA05F6900) & (1u << 14));
                    Assert.Equal(0u, Call(5, 0, 0));
                    Assert.Equal(0u, cpu.ReadMemory32(0xA05F6900) & (1u << 14));
                    Assert.Equal(0x01010101u, cpu.ReadMemory32(0x8C0047FC));
                    Assert.Equal(0x02020202u, cpu.ReadMemory32(0x8C004800));
                }
                Assert.Equal(2u, Call(1, request, status));
                Assert.Equal(command switch { 0x11 => 4096u, 0x1E or 0x1F => 10u, _ => 0u },
                    cpu.ReadMemory32(status + 8));
                if (command == 0x1F)
                {
                    uint readMode = Call(0, 0x1E, parameters);
                    Call(2, 0, 0);
                    Assert.Equal(2u, Call(1, readMode, status));
                }
                if (command is 0x1E or 0x1F)
                {
                    Assert.Equal(0u, cpu.ReadMemory32(mode));
                    Assert.Equal(command == 0x1F ? 0x160u : 0xB4u, cpu.ReadMemory32(mode + 4));
                    Assert.Equal(command == 0x1F ? 0x39u : 0x19u, cpu.ReadMemory32(mode + 8));
                    Assert.Equal(command == 0x1F ? 4u : 8u, cpu.ReadMemory32(mode + 12));
                }
                if (command == 0x28)
                {
                    for (int i = 0; i < version.Length; i++)
                        Assert.Equal(version[i], cpu.ReadMemory8(mode + (uint)i));
                    Assert.Equal((byte)2, cpu.ReadMemory8(mode + (uint)version.Length));
                    Assert.Equal((byte)0xA5, cpu.ReadMemory8(mode + (uint)version.Length + 1));
                }
            }
            finally
            {
                GdRom.Media.Unmount(core);
            }
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4LoadUseAndTakenBranchAdvanceTheTimerByElapsedClocks(bool useDynarec)
    {
        const uint timer = 0xFFD80000;
        // Sample TCNT0 in guest code on both sides of the load and taken branch.
        ushort[] program = new ushort[137];
        Array.Fill(program, (ushort)0x0009);
        program[0] = 0x6432; // MOV.L @R3,R4
        program[1] = 0x6152; // MOV.L @R5,R1
        program[2] = 0x7101;
        program[3] = 0x0008;
        program[4] = 0x8B01;
        program[5] = 0xE2FF;
        program[6] = 0xE200;
        program[7] = 0x7201;
        program[8] = 0x7201;
        program[134] = 0x6632; // MOV.L @R3,R6
        program[135] = 0xAFFE;
        WithSyntheticBoot(program, useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(42u, cpu.Registers[1]);
            Assert.Equal(2u, cpu.Registers[2]);
            Assert.True(cpu.Registers[4] > cpu.Registers[6]);
            Assert.Equal(0x100u, (uint)cpu.ReadMemory16(timer + 16) & 0x100);
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.Registers[2] = 0;
            cpu.Registers[3] = timer + 12;
            cpu.Registers[5] = 0xAC002000;
            cpu.WriteMemory32(0xAC002000, 41);
            cpu.WriteMemory32(timer + 8, 1023);
            cpu.WriteMemory32(timer + 12, 1023);
            cpu.WriteMemory8(timer + 4, 1);
        });
    }

    [Theory]
    [InlineData(0, 0x320u)]
    [InlineData(0x80, 0x2A0u)]
    public void Sh4InterruptControlSelectsHowHollyPinsAreDecoded(int control, uint interruptEvent)
    {
        const uint icr = 0xFFD00000;
        const uint iprb = 0xFFD00008;
        const uint entry = 0xA0000000;
        WithSyntheticBoot([0x400E, 0xAFFE, 0x0009], false, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x8000 | control, cpu.ReadMemory16(icr));
            Assert.Equal(0xFFF0, cpu.ReadMemory16(iprb));
            Assert.Equal(interruptEvent, cpu.ReadMemory32(0xFF000028));
            Assert.Equal(0x29u, cpu.Registers[9]);
            core.HardReset();
            var resetCpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x8000, resetCpu.ReadMemory16(icr));
            Assert.Equal(0, resetCpu.ReadMemory16(iprb));
        }, rom =>
        {
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x600), 0xE929);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x602), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x604), 0x0009);
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.Vbr = entry;
            cpu.Registers[0] = 0x40000000;
            cpu.WriteMemory16(icr, (ushort)(control | 0x803F));
            cpu.WriteMemory16(iprb, 0xFFFF);
            cpu.WriteMemory32(0xA05F80CC, (3u << 16) | 1);
            cpu.WriteMemory32(0xA05F6930, 1 << 3);
        });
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
        WithSyntheticBoot([0xAFFE, 0x0009, 0x0183, 0xAFFE, 0x0009], false, core =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            const uint queue = 0xE0000000 | (fifo & 0x03FFFFFF);
            bus.WriteMemory32(0xFF000038, (fifo >> 24) & 0x1C);
            bus.WriteMemory32(0xA05F8144, 0x80000000);
            uint[] packetHeaders = [0x84000018, 0xF0000000, 0, 0];
            var expectedBytes = new byte[128];
            for (int burst = 0; burst < packetHeaders.Length; burst++)
            {
                for (int word = 0; word < 8; word++)
                {
                    uint value = word == 0 ? packetHeaders[burst] : (uint)word;
                    int offset = burst * 32 + word * 4;
                    BinaryPrimitives.WriteUInt32LittleEndian(expectedBytes.AsSpan(offset), value);
                    bus.WriteMemory32(useDma ? source + (uint)offset : queue + (uint)(word * 4), value);
                }
                if (!useDma)
                {
                    bus.Registers[1] = queue;
                    bus.ProgramCounter = 0xA0000004;
                    core.RunFrame();
                    if (burst == 2)
                        Assert.Equal(0u, bus.ReadMemory32(status) & punchThrough);
                }
            }

            if (useDma)
            {
                Assert.Equal(0u, bus.ReadMemory32(status) & (punchThrough | dmaDone));
                bus.WriteMemory32(0xFFA00020, source);
                bus.WriteMemory32(0xFFA00028, 4);
                bus.WriteMemory32(0xFFA0002C, 0x12C1);
                bus.WriteMemory32(0xFFA00040, 0x8201);
                bus.WriteMemory32(0xA05F6800, fifo);
                bus.WriteMemory32(0xA05F6804, 128);
                bus.WriteMemory32(0xA05F6808, 1);
                core.RunFrame();
                Assert.Equal(fifo, bus.ReadMemory32(0xA05F6800));
            }

            uint expected = punchThrough | (useDma ? dmaDone : 0u);
            Assert.Equal(expected, bus.ReadMemory32(status) & (punchThrough | dmaDone));
            Assert.Equal(expectedBytes, ReadTileParameters());
            bus.WriteMemory32(status, expected);
            Assert.Equal(0u, bus.ReadMemory32(status) & expected);
            bus.WriteMemory32(0xA05F8144, 0x80000000);
            Assert.Empty(ReadTileParameters());
        });
    }

    private static byte[] ReadTileParameters()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var holly = DreamcastBoard.Instance.Holly;
        object module = holly.GetType().GetField("_graphicsModule", flags)!.GetValue(holly)!;
        object contexts = module.GetType().GetProperty("Contexts", flags)!.GetValue(module)!;
        Type ta = contexts.GetType();
        var context = ta.GetField("CurrentContext", flags)!.GetValue(contexts);
        Assert.NotNull(context);
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        ta.GetMethod("SerializeContext", flags)!.Invoke(contexts, [writer, context, false]);
        writer.Flush();
        byte[] snapshot = stream.ToArray();
        Assert.Equal((uint)(snapshot.Length - 8), BinaryPrimitives.ReadUInt32LittleEndian(snapshot.AsSpan(4)));
        return snapshot[8..];
    }

    private static void WithRttReadback(ushort[] program,
        Action<RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore> verify,
        bool threadedRendering = false)
    {
        WithSyntheticBoot(program, false, core =>
        {
            var readback = DreamcastOptions.RenderToTextureBuffer;
            bool previous = readback.Value;
            try
            {
                readback.Value = true;
                var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
                const uint region = 0x20000;
                const uint objectList = 0x24000;
                bus.WriteMemory32(0xA05F802C, region);
                bus.WriteMemory32(0xA05F8124, objectList);
                bus.WriteMemory32(0xA05F8140, 0x101);
                bus.WriteMemory32(0xA5000000 + region, 0x80000000);
                bus.WriteMemory32(0xA5000004 + region, objectList);
                bus.WriteMemory32(0xA5000008 + region, 0x80000000);
                bus.WriteMemory32(0xA500000C + region, objectList + 32);
                bus.WriteMemory32(0xA5000010 + region, 0x80000000);
                bus.WriteMemory32(0xA5000014 + region, 0x80000000);
                verify(core);
            }
            finally
            {
                readback.Value = previous;
            }
        }, threadedRendering: threadedRendering);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PowerVrRenderWritesTheClippedBackgroundBeforeSignalingCompletion(bool threadedRendering)
    {
        const uint target = 0xA4001000;
        const uint interruptStatus = 0xA05F6900;
        const int rowBytes = 80;
        WithRttReadback([0xAFFE, 0x0009], core =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(0xA05F8020, 0x00100000);
            bus.WriteMemory32(0xA05F808C, 0x01000000);
            bus.WriteMemory32(0xA5100018, 0xFF00FC00);
            bus.WriteMemory32(0xA5100028, 0xFF00FC00);
            bus.WriteMemory32(0xA5100038, 0xFF00FC00);
            bus.WriteMemory32(0xA05F8048, 1);
            bus.WriteMemory32(0xA05F804C, 10);
            bus.WriteMemory32(0xA05F8060, 0x01001000);
            bus.WriteMemory32(0xA05F8068, 0x00030002);
            bus.WriteMemory32(0xA05F806C, 0x00020001);
            bus.WriteMemory32(0xA05F6930, 7);
            bus.WriteMemory32(0xA05F8144, 0x80000000);
            bus.WriteMemory32(0xA05F8014, 1);
            Assert.Equal(0u, bus.ReadMemory32(interruptStatus) & 7);
            core.RunFrame();
            Assert.Equal(0x07E0, bus.ReadMemory16(target + rowBytes + 4));
            Assert.Equal(0x07E0, bus.ReadMemory16(target + rowBytes + 6));
            Assert.Equal(0x07E0, bus.ReadMemory16(target + 2 * rowBytes + 4));
            Assert.Equal(0, bus.ReadMemory16(target + rowBytes + 2));
            Assert.Equal(0, bus.ReadMemory16(target + rowBytes + 8));
            Assert.Equal(0, bus.ReadMemory16(target + 3 * rowBytes + 4));
            Assert.Equal(7u, bus.ReadMemory32(interruptStatus) & 7);
            bus.WriteMemory32(interruptStatus, 7);
            Assert.Equal(0u, bus.ReadMemory32(interruptStatus) & 7);
        }, threadedRendering);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PowerVrRenderBlendsBothTrianglesOfATexturedQuad(bool threadedRendering)
    {
        const uint fifo = 0x12000000;
        const uint framebuffer = 0xA4001000;
        WithRttReadback([0xAFFE, 0x0009, 0x0183, 0xAFFE, 0x0009], core =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            const uint queue = 0xE0000000 | (fifo & 0x03FFFFFF);
            bus.WriteMemory32(0xFF000038, (fifo >> 24) & 0x1C);
            bus.WriteMemory32(0xA05F8020, 0x00100000);
            bus.WriteMemory32(0xA05F808C, 0x01000000);
            bus.WriteMemory32(0xA5100018, 0xFF0000FF);
            bus.WriteMemory32(0xA5100028, 0xFF0000FF);
            bus.WriteMemory32(0xA5100038, 0xFF0000FF);
            bus.WriteMemory16(0xA4000004, 0xFC00);
            bus.WriteMemory32(0xA05F8048, 6);
            bus.WriteMemory32(0xA05F804C, 16);
            bus.WriteMemory32(0xA05F8060, 0x01001000);
            bus.WriteMemory32(0xA05F8068, 0x00070000);
            bus.WriteMemory32(0xA05F806C, 0x00070000);
            bus.WriteMemory32(0xA05F8144, 0x80000000);

            void Send(params uint[] words)
            {
                for (int i = 0; i < 8; i++)
                    bus.WriteMemory32(queue + (uint)(i * 4), i < words.Length ? words[i] : 0);
                bus.Registers[1] = queue;
                bus.ProgramCounter = 0xA0000004;
                core.RunFrame();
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
            bus.WriteMemory32(0xA05F8014, 1);
            core.RunFrame();

            const uint blended = 0xBF80007F;
            Assert.Equal(blended, bus.ReadMemory32(framebuffer + 128 + 4));
            Assert.Equal(blended, bus.ReadMemory32(framebuffer + 128 + 16));
            Assert.Equal(blended, bus.ReadMemory32(framebuffer + 4 * 128 + 16));
            Assert.Equal(0xFF0000FFu, bus.ReadMemory32(framebuffer + 4 * 128 + 20));
            Assert.Equal(7u, bus.ReadMemory32(0xA05F6900) & 7);
        }, threadedRendering);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PowerVrYuvConvertsStoreQueueAndDmaBursts(bool dma)
    {
        const uint input = 0x12800000;
        const uint source = 0x0C000100;
        const uint texture = 0xA4000200; // Linear 64-bit VRAM aperture.
        const uint counter = 0xA05F8150;
        const uint interrupts = 0xA05F6900;
        const uint yuvComplete = 1u << 6;
        WithSyntheticBoot([0xAFFE, 0x0009, 0x0183, 0xAFFE, 0x0009], false, core =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            byte[] macroblock = new byte[384];
            macroblock[0] = 0x12;
            macroblock[64] = 0x34;
            macroblock[128] = 0x56;
            macroblock[129] = 0x78;
            macroblock[136] = 0x9A;
            macroblock[4] = 0xBC;
            macroblock[192] = 0xDE;
            bus.WriteMemory32(0xA05F814C, 0);
            bus.WriteMemory32(0xA05F8148, 0x200);
            bus.WriteMemory32(counter, uint.MaxValue);

            void Submit(int firstBurst, int count)
            {
                if (dma)
                {
                    uint start = source + (uint)(firstBurst * 32);
                    bus.WriteMemory32(0xFFA00020, start);
                    bus.WriteMemory32(0xFFA00028, (uint)count);
                    bus.WriteMemory32(0xFFA0002C, 0x12C1);
                    bus.WriteMemory32(0xFFA00040, 0x8201);
                    bus.WriteMemory32(0xA05F6800, input);
                    bus.WriteMemory32(0xA05F6804, (uint)(count * 32));
                    bus.WriteMemory32(0xA05F6808, 1);
                    core.RunFrame();
                    return;
                }
                const uint queue = 0xE0000000 | (input & 0x03FFFFFF);
                bus.WriteMemory32(0xFF000038, (input >> 24) & 0x1C);
                for (int burst = firstBurst; burst < firstBurst + count; burst++)
                {
                    for (int word = 0; word < 32; word += 4)
                        bus.WriteMemory32(queue + (uint)word,
                            BinaryPrimitives.ReadUInt32LittleEndian(macroblock.AsSpan(burst * 32 + word)));
                    bus.Registers[1] = queue;
                    bus.ProgramCounter = 0xA0000004;
                    core.RunFrame();
                }
            }

            if (dma)
            {
                for (int offset = 0; offset < macroblock.Length; offset += 4)
                    bus.WriteMemory32(source + (uint)offset,
                        BinaryPrimitives.ReadUInt32LittleEndian(macroblock.AsSpan(offset)));
            }
            Submit(0, 11);
            Assert.Equal(0u, bus.ReadMemory32(counter));
            Assert.Equal(0u, bus.ReadMemory32(interrupts) & yuvComplete);
            Submit(11, 1);
            Assert.Equal(1u, bus.ReadMemory32(counter));
            Assert.Equal(yuvComplete, bus.ReadMemory32(interrupts) & yuvComplete);
            Assert.Equal(0x78345612u, bus.ReadMemory32(texture));
            Assert.Equal(0x00349A12u, bus.ReadMemory32(texture + 32));
            Assert.Equal(0x0000DEBCu, bus.ReadMemory32(texture + 16));
            bus.WriteMemory32(interrupts, yuvComplete);
            Assert.Equal(0u, bus.ReadMemory32(interrupts) & yuvComplete);
        });
    }

    [Fact]
    public void Channel2SchedulerRestoresThePendingStopAndReadsLegacyState()
    {
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.WriteMemory32(0xFFA00040, 0x8201);
            cpu.WriteMemory32(0xFFA00020, 0x0C000100);
            cpu.WriteMemory32(0xFFA00028, 2);
            cpu.WriteMemory32(0xFFA0002C, 0x12C1);
            cpu.WriteMemory32(0xA05F6800, 0x13000000);
            cpu.WriteMemory32(0xA05F6804, 64);
            cpu.WriteMemory32(0xA05F6808, 1);
            cpu.WriteMemory32(0xA05F6808, 0);

            using var state = new MemoryStream();
            using var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, leaveOpen: true);
            DreamcastBoard.Instance.Sh4.SerializeRegisters(writer, rollback: true);
            writer.Flush();
            using var reader = new BinaryReader(state);
            state.Position = 0;
            DreamcastBoard.Instance.Sh4.DeserializeRegisters(reader, (int)DreamcastStateVersion.V60, rollback: true);
            Assert.Equal(state.Length - (3 * sizeof(int) + sizeof(bool)), state.Position);
            state.Position = 0;
            DreamcastBoard.Instance.Sh4.DeserializeRegisters(reader, (int)DreamcastStateVersion.V61, rollback: true);
            Assert.Equal(state.Length, state.Position);
            core.RunFrame();
            Assert.Equal(0u, cpu.ReadMemory32(0xA05F6808));
            Assert.Equal(32u, cpu.ReadMemory32(0xA05F6804));
            Assert.Equal(0x0C000120u, cpu.ReadMemory32(0xFFA00020));
        });
    }

    [Theory]
    [InlineData(0u, 0xA4000000u)]
    [InlineData(1u, 0xA5000000u)]
    [InlineData(0u, 0xA4000000u, true)]
    [InlineData(1u, 0xA5000000u, true)]
    public void HollyChannel2DmaTransfersTextureBurstsAndCanResumeAfterAbort(uint mode, uint vram, bool concurrentManual = false)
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
        WithSyntheticBoot([0xAFFE, 0x0009, 0x2102, 0xAFFE, 0x0009], false, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.Registers[1] = start;
            cpu.Registers[0] = 0;
            for (uint offset = 0; offset < 64; offset += 4)
                cpu.WriteMemory32(source + offset, 0xA5A50000 | offset);

            cpu.WriteMemory32(0xA05F6888, mode);
            cpu.WriteMemory32(0xA05F6930, completion);
            cpu.WriteMemory32(sar, source);
            cpu.WriteMemory32(count, 2);
            cpu.WriteMemory32(control, 0x12C1);
            cpu.WriteMemory32(destination, 0x13000000);
            cpu.WriteMemory32(length, 64);
            cpu.WriteMemory32(start, 1);
            Assert.Equal(0u, cpu.ReadMemory32(start)); // DMAOR has not enabled direct transfers.
            cpu.WriteMemory32(dmaor, 0x8201);
            cpu.WriteMemory32(start, 1);

            // The first burst must still be pending immediately after start.
            Assert.Equal(1u, cpu.ReadMemory32(start));
            Assert.Equal(0u, cpu.ReadMemory32(vram));
            if (concurrentManual)
            {
                cpu.WriteMemory32(0x0C002000, 0x12345678);
                cpu.WriteMemory32(0xFFA00000, 0x0C002000);
                cpu.WriteMemory32(0xFFA00004, 0x0C003000);
                cpu.WriteMemory32(0xFFA00008, 1);
                cpu.WriteMemory32(0xFFA0000C, 0x5431);
                Assert.Equal(0x12345678u, cpu.ReadMemory32(0x0C003000));
                Assert.Equal(0u, cpu.ReadMemory32(0xFFA00008));
                Assert.Equal(2u, cpu.ReadMemory32(0xFFA0000C) & 2u);
                Assert.Equal(source, cpu.ReadMemory32(sar));
                Assert.Equal(2u, cpu.ReadMemory32(count));
                Assert.Equal(64u, cpu.ReadMemory32(length));
                Assert.Equal(1u, cpu.ReadMemory32(start));
                Assert.Equal(0u, cpu.ReadMemory32(interrupts) & completion);
            }
            cpu.ProgramCounter = 0xA0000004;
            core.RunFrame();
            Assert.Equal(source + 32, cpu.ReadMemory32(sar));
            Assert.Equal(1u, cpu.ReadMemory32(count));
            Assert.Equal(32u, cpu.ReadMemory32(length));
            Assert.Equal(0xA5A50004u, cpu.ReadMemory32(vram + 4));
            Assert.Equal(0u, cpu.ReadMemory32(vram + 32));

            Assert.Equal(0u, cpu.ReadMemory32(start));
            core.RunFrame();
            Assert.Equal(0u, cpu.ReadMemory32(start));
            Assert.Equal(0u, cpu.ReadMemory32(interrupts) & completion);
            cpu.WriteMemory32(start, 1);
            core.RunFrame();
            Assert.Equal(0u, cpu.ReadMemory32(start));
            Assert.Equal(0u, cpu.ReadMemory32(length));
            Assert.Equal(0x13000040u, cpu.ReadMemory32(destination));
            Assert.Equal(source + 64, cpu.ReadMemory32(sar));
            Assert.Equal(0u, cpu.ReadMemory32(count));
            Assert.Equal(0x12C3u, cpu.ReadMemory32(control));
            Assert.Equal(0xA5A50024u, cpu.ReadMemory32(vram + 36));
            Assert.Equal(completion, cpu.ReadMemory32(interrupts) & completion);
            Assert.Equal(completion, cpu.ReadMemory32(0xA05F6930) & cpu.ReadMemory32(interrupts));

            cpu.WriteMemory32(control, 0x12C0);
            Assert.Equal(0x12C0u, cpu.ReadMemory32(control));
            cpu.WriteMemory32(interrupts, completion);
            Assert.Equal(0u, cpu.ReadMemory32(0xA05F6930) & cpu.ReadMemory32(interrupts));
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BootstrapFirmwareRunsTheGuestMiscServiceAndReturnsToTheDisc(bool useDynarec)
    {
        const uint miscVector = 0xAC0000E0;
        const uint normalInterruptMask = 0xA05F6910;
        const uint guest = 0xAC008300;
        const uint service = 0x8C001008;
        WithSyntheticBoot([0xD101, 0x412B, 0x0009], useDynarec, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(guest + 10, cpu.ProgramCounter);
            Assert.Equal(0x8D000000u, cpu.Registers[15]);
            Assert.Equal(5u, cpu.Registers[5]);
            Assert.Equal(0x00C0BEBCu, cpu.Registers[0]);
            Assert.Equal(0x00C0BEBCu, cpu.ReadMemory32(0xA05F8040));
            Assert.Equal(0u, cpu.ReadMemory32(normalInterruptMask));
            Assert.Equal(0x0C010000u, cpu.ReadMemory32(0xA05F74F4));
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), guest), beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            ushort[] program = [0xD103, 0x6112, 0x410B, 0x0009, 0xE505, 0xAFFE, 0x0009];
            for (int i = 0; i < program.Length; i++)
                cpu.WriteMemory16(guest + (uint)i * 2, program[i]);
            cpu.WriteMemory32(guest + 16, miscVector);
            cpu.WriteMemory32(miscVector, service);
            cpu.WriteMemory16(service, DreamcastReios.Opcode);
            cpu.Registers[15] = 0x8D000000;
            cpu.Registers[4] = 0;
            cpu.WriteMemory32(normalInterruptMask, 8);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sh4TimerUnderflowReloadsAndPicksTheHighestPriorityChannel(bool useDynarec)
    {
        const uint tmu = 0xFFD80000;
        const uint priority = 0xFFD00004;
        const uint entry = 0xA0000000;
        WithSyntheticBoot([0xAFFE, 0x0009, 0x400E, 0xAFFE, 0x0009], useDynarec, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(uint.MaxValue, cpu.ReadMemory32(tmu + 12));
            cpu.WriteMemory8(tmu, 0xFF);
            Assert.Equal((byte)1, cpu.ReadMemory8(tmu));
            cpu.WriteMemory16(priority, 0x3700);
            cpu.WriteMemory32(tmu + 8, 2);
            cpu.WriteMemory32(tmu + 12, 0);
            cpu.WriteMemory16(tmu + 16, 0x20);
            cpu.WriteMemory32(tmu + 20, 5);
            cpu.WriteMemory32(tmu + 24, 0);
            cpu.WriteMemory16(tmu + 28, 0x20);
            cpu.WriteMemory8(0x1FD80004, 3);
            core.RunFrame();
            cpu.WriteMemory8(tmu + 4, 0);
            Assert.Equal(0u, cpu.ReadMemory32(0xFF000028));
            Assert.InRange(cpu.ReadMemory32(tmu + 12), 0u, 2u);
            Assert.InRange(cpu.ReadMemory32(tmu + 24), 0u, 5u);
            Assert.Equal((ushort)0x120, cpu.ReadMemory16(tmu + 16));
            Assert.Equal((ushort)0x120, cpu.ReadMemory16(tmu + 28));

            cpu.Vbr = entry;
            cpu.Registers[0] = 0x40000000;
            cpu.ProgramCounter = entry + 4;
            core.RunFrame();
            Assert.Equal(0x420u, cpu.ReadMemory32(0xFF000028));
            Assert.Equal(0x29u, cpu.Registers[9]);
            cpu.WriteMemory16(tmu + 28, 0x20);
            Assert.Equal((ushort)0x20, cpu.ReadMemory16(tmu + 28));
            core.HardReset();
            var resetCpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal((byte)0, resetCpu.ReadMemory8(tmu + 4));
            Assert.Equal(uint.MaxValue, resetCpu.ReadMemory32(tmu + 12));
        }, rom =>
        {
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x600), 0xE929);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x602), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x604), 0x0009);
        });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void GdRomAudioFeedsBothAicaInputsAndResumesAtTheNextSample(int transition)
    {
        var owner = new object();
        var sectors = new List<int>();
        ushort? firstLeft = null, firstRight = null;
        try
        {
            WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
            {
                Assert.True(core.TryDequeueAudio(out var audio));
                Assert.NotNull(audio);
                short nextLeft = transition == 0 ? (short)3072 : transition < 3 ? (short)1024 : (short)0;
                short nextRight = transition == 0 ? (short)4096 : transition < 3 ? (short)2048 : (short)0;
                Assert.Equal(new short[] { 1024, 2048, 0, 0, nextLeft, nextRight },
                    audio.InterleavedSamples.Span[..6].ToArray());
                Assert.Equal((ushort)1024, firstLeft);
                Assert.Equal((ushort)2048, firstRight);
                Assert.Equal(transition is 1 or 2 ? new[] { 150, 150 } : new[] { 150 }, sectors);
            }, beforeFrame: () =>
            {
                GdRom.Media.Mount(owner, [new(1, 2, 150, 151, true)], (_, _) => false, (frame, data) =>
                {
                    sectors.Add(frame);
                    data.Span.Clear();
                    BinaryPrimitives.WriteInt16LittleEndian(data.Span, 1024);
                    BinaryPrimitives.WriteInt16LittleEndian(data.Span[2..], 2048);
                    BinaryPrimitives.WriteInt16LittleEndian(data.Span[4..], 3072);
                    BinaryPrimitives.WriteInt16LittleEndian(data.Span[6..], 4096);
                    return true;
                }, (_, _) => false);
                var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
                void Send(ReadOnlySpan<byte> packet)
                {
                    bus.WriteMemory8(0xA05F709C, 0xA0);
                    for (int offset = 0; offset < packet.Length; offset += sizeof(ushort))
                        bus.WriteMemory16(0xA05F7080, BinaryPrimitives.ReadUInt16LittleEndian(packet[offset..]));
                }

                bus.WriteMemory16(0xA0702800, 15);
                bus.WriteMemory16(0xA0702040, 0x0F1F);
                bus.WriteMemory16(0xA0702044, 0x0F0F);
                Send([0x20, 1, 0, 0, 150, 0, 0, 0, 0, 0, 151, 0]);
                Assert.Equal(0x83u, bus.ReadMemory8(0xA05F708C));
                int pause = bus.RegisterTimer(0, (_, _, _, _) =>
                {
                    firstLeft = bus.ReadMemory16(0xA07045C0);
                    firstRight = bus.ReadMemory16(0xA07045C4);
                    Send([0x21, transition == 3 ? (byte)3 : (byte)4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);
                    return 0;
                });
                int resume = bus.RegisterTimer(0, (_, _, _, _) =>
                {
                    if (transition == 1)
                        Send([0x20, 1, 0, 0, 150, 0, 0, 0, 0, 0, 151, 0]);
                    else if (transition == 4)
                        GdRom.Media.BeginDiscSwap();
                    else if (transition != 3)
                    {
                        if (transition == 2)
                            Send([0x21, 1, 0, 0, 150, 0, 0, 0, 0, 0, 0, 0]);
                        Send([0x20, 7, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);
                    }
                    return 0;
                });
                bus.RequestTimer(pause, 7000);
                bus.RequestTimer(resume, 11000);
            });
        }
        finally
        {
            GdRom.Media.Unmount(owner);
        }
    }

    [Theory]
    [InlineData(OptionConstants.Interpreter)]
    [InlineData(OptionConstants.Dynarec)]
    public void AicaDspRoutesAVoiceThroughMicrocodeAndReturnsItToTheStereoMixer(string dspMode)
    {
        const uint aica = 0xA0700000;
        const uint program = aica + 0x3400;
        ushort? effectAfterFirstSample = null;
        ushort? mixerAfterFirstSample = null;
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            Assert.Equal((ushort)8192, effectAfterFirstSample);
            Assert.Equal((ushort)0, mixerAfterFirstSample);
            Assert.True(core.TryDequeueAudio(out var audio));
            Assert.NotNull(audio);
            Assert.Equal(new short[] { 8192, 0, 16384, 0, 0, 0 }, audio.InterleavedSamples.Span[..6].ToArray());
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory16(0xA0804000, 16384);
            bus.WriteMemory16(aica + 0x2800, 15);
            bus.WriteMemory16(aica + 0x2000, 0x0F1F); // Effect 0, full level, left only.
            bus.WriteMemory16(aica + 0x3000, 0x4000); // Step 0 coefficient = 0.5.
            bus.WriteMemory16(program + 4, 0xB180); // X = MIXS[3], Y = coefficient.
            bus.WriteMemory16(program + 8, 0x0002); // No addend.
            bus.WriteMemory16(program + 0x18, 0x1002); // Step 1: send the previous accumulator to EFREG[0].
            bus.WriteMemory16(aica + 4, 0x4000);
            bus.WriteMemory16(aica + 12, 1);
            bus.WriteMemory16(aica + 0x20, 0x00F3); // Send to DSP bus 3 only.
            bus.WriteMemory16(aica + 0x28, 0x0060); // Route unfiltered PCM to the DSP.
            bus.WriteMemory16(aica, 0xC200);
            int doubleEffect = bus.RegisterTimer(0, (_, _, _, _) =>
            {
                effectAfterFirstSample = bus.ReadMemory16(aica + 0x4580);
                mixerAfterFirstSample = bus.ReadMemory16(aica + 0x4518);
                bus.WriteMemory16(program + 0x18, 0x1012);
                return 0;
            });
            int clearEffect = bus.RegisterTimer(0, (_, _, _, _) =>
            {
                bus.WriteMemory16(aica + 0x3000, 0); // Write zero to EFREG through the running microprogram.
                return 0;
            });
            bus.RequestTimer(doubleEffect, 7000);
            bus.RequestTimer(clearEffect, 11000);
        }, dspMode: dspMode);
    }

    [Fact]
    public void AicaDspWritesPackedDelayMemoryAndReadsItThroughItsPipeline()
    {
        const uint aica = 0xA0700000;
        const uint program = aica + 0x3400;
        ushort[] result = new ushort[2];
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            Assert.Equal(new ushort[] { 0x0800, 0x2000 }, result);
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory16(aica + 0x2804, 4); // Ring base at wave RAM byte 0x2000.
            bus.WriteMemory16(aica + 0x3200, 0x100);
            bus.WriteMemory16(aica + 0x4404, 0x4000); // MEMS[0] = 0x400000.
            bus.WriteMemory16(aica + 0x3000, 0x4000);
            bus.WriteMemory16(program + 4, 0xA000); // Step 0: MEMS[0] times 0.5.
            bus.WriteMemory16(program + 8, 0x0002);
            bus.WriteMemory16(program + 0x18, 0xC002); // Step 1: table-addressed memory write.
            bus.WriteMemory16(program + 0x38, 0xA002); // Step 3: table-addressed memory read.
            bus.WriteMemory16(program + 0x54, 0x0042); // Step 5: store the read result in MEMS[1].
            int observer = bus.RegisterTimer(0, (_, _, _, _) =>
            {
                result[0] = bus.ReadMemory16(0xA0802200);
                result[1] = bus.ReadMemory16(aica + 0x440C);
                return 0;
            });
            bus.RequestTimer(observer, 7000); // After the first sample, before the second.
        }, dspMode: OptionConstants.Interpreter);
    }

    [Fact]
    public void AicaAmplitudeLfoAttenuatesAndResetsAtTheProgrammedPhase()
    {
        const uint voice = 0xA0700000;
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            Assert.True(core.TryDequeueAudio(out var audio));
            Assert.NotNull(audio);
            var samples = audio.InterleavedSamples.Span;
            Assert.Equal(30000, samples[127 * 2]);
            Assert.InRange(samples[128 * 2], 100, 150);
            Assert.Equal(samples[128 * 2], samples[129 * 2]);
            Assert.Equal(30000, samples[130 * 2]);
            Assert.Equal(30000, samples[130 * 2 + 1]);
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory16(0xA0804000, 30000);
            bus.WriteMemory16(0xA0702800, 15);
            bus.WriteMemory16(voice + 4, 0x4000);
            bus.WriteMemory16(voice + 12, 1);
            bus.WriteMemory16(voice + 0x10, 31);
            bus.WriteMemory16(voice + 0x24, 0x0F00);
            bus.WriteMemory16(voice + 0x28, 0x20); // Keep amplitude modulation, bypass the low-pass filter.
            bus.WriteMemory16(voice + 0x1C, 0xFC0F); // Reset phase, fastest frequency, square amplitude at maximum depth.
            bus.WriteMemory16(voice, 0xC200);
            int resetPhase = bus.RegisterTimer(0, (_, _, _, _) =>
            {
                bus.WriteMemory8(voice + 0x1D, 0xFC);
                return 0;
            });
            bus.RequestTimer(resetPhase, 591800); // Between samples 130 and 131.
        });
    }

    [Theory]
    [InlineData(0, 1024)]
    [InlineData(0x81E0, 896)]
    public void AicaPitchLfoChangesTheReadPositionWithoutChangingTheOutputRate(int lfo, int expected)
    {
        const uint voice = 0xA0700000;
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            short[] expectedSamples = [0, 0, (short)expected, (short)expected];
            Assert.True(core.TryDequeueAudio(out var audio));
            Assert.NotNull(audio);
            Assert.Equal(44100, audio.SampleRate);
            Assert.Equal(expectedSamples, audio.InterleavedSamples.Span[..expectedSamples.Length].ToArray());
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory16(0xA0804000, 0);
            bus.WriteMemory16(0xA0804002, 1024);
            bus.WriteMemory16(0xA0702800, 15);
            bus.WriteMemory16(voice + 4, 0x4000);
            bus.WriteMemory16(voice + 12, 4);
            bus.WriteMemory16(voice + 0x1C, (ushort)lfo);
            bus.WriteMemory16(voice + 0x24, 0x0F00);
            bus.WriteMemory16(voice + 0x28, 0x60); // Isolate pitch modulation from filtering and attenuation.
            bus.WriteMemory16(voice, 0xC000);
        });
    }

    [Fact]
    public void AicaReportsAttackDecayAndReleaseAndKeepsOutputDuringRelease()
    {
        const uint voice = 0xA0700080;
        const uint monitor = 0xA0702810;
        ushort? afterAttack = null, afterAcknowledge = null, beforeRelease = null, afterKeyOff = null;
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            Assert.Equal((ushort)0xA000, afterAttack);
            Assert.Equal((ushort)0x2000, afterAcknowledge);
            Assert.Equal(2, (beforeRelease >> 13) & 3);
            Assert.Equal(3, (afterKeyOff >> 13) & 3);
            Assert.True(core.TryDequeueAudio(out var audio));
            Assert.NotNull(audio);
            var samples = audio.InterleavedSamples.Span;
            Assert.InRange(samples[0], 1, 100);
            Assert.Equal(30000, samples[2]);
            Assert.True(audio.FrameCount > 177);
            Assert.True(samples[12 * 2] > samples[22 * 2]);
            Assert.True(samples[22 * 2] > 0);
            Assert.Equal(0, samples[177 * 2]);
            Assert.Equal(0x7FFF, DreamcastBoard.Instance.Sh4.FirmwareContext.ReadMemory16(monitor) & 0x7FFF);
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory16(0xA0804000, 30000);
            bus.WriteMemory16(0xA0702800, 15);
            bus.WriteMemory16(0xA070280C, 0x0100); // Monitor voice 1.
            bus.WriteMemory16(voice + 4, 0x4000);
            bus.WriteMemory16(voice + 12, 1);
            bus.WriteMemory16(voice + 0x10, 31 | (31 << 6)); // Fast attack and first decay, sustain the second decay.
            bus.WriteMemory16(voice + 0x14, 31 | (1 << 5)); // Fast release and a first decay level of 32.
            bus.WriteMemory16(voice + 0x24, 0x0F00);
            bus.WriteMemory16(voice + 0x28, 0x20); // Disable only the low-pass filter.
            bus.WriteMemory16(voice, 0xC200);
            Assert.Equal(0x0280, bus.ReadMemory16(monitor));
            int attack = bus.RegisterTimer(0, (_, _, _, _) =>
            {
                afterAttack = bus.ReadMemory16(monitor);
                afterAcknowledge = bus.ReadMemory16(monitor);
                return 0;
            });
            int release = bus.RegisterTimer(0, (_, _, _, _) =>
            {
                beforeRelease = bus.ReadMemory16(monitor);
                bus.WriteMemory8(voice + 1, 0x82);
                afterKeyOff = bus.ReadMemory16(monitor);
                return 0;
            });
            bus.RequestTimer(attack, 7000);
            bus.RequestTimer(release, 56500); // After twelve samples, before sample thirteen.
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AicaAdpcmLoopsWithTheSelectedPredictorMode(bool streaming)
    {
        const uint registers = 0xA0700000;
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            short[] expectedSamples = streaming ? [238, 238, 808, 808, 899, 899, 818, 818, 1918, 1918, 2093, 2093] : [238, 238, 808, 808, 899, 899, 808, 808, 899, 899, 808, 808];
            Assert.True(core.TryDequeueAudio(out var audio));
            Assert.NotNull(audio);
            Assert.Equal(44100, audio.SampleRate);
            Assert.Equal(expectedSamples, audio.InterleavedSamples.Span[..expectedSamples.Length].ToArray());
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory16(0xA0804000, 0x8077); // Nibbles 7, 7, 0, 8.
            bus.WriteMemory16(registers + 0x2800, 15);
            bus.WriteMemory16(registers + 4, 0x4000);
            bus.WriteMemory16(registers + 8, 1);
            bus.WriteMemory16(registers + 12, 3);
            bus.WriteMemory16(registers + 0x24, 0x0F00);
            bus.WriteMemory16(registers + 0x28, 0x60); // VOFF and LPOFF expose the decoded samples.
            bus.WriteMemory16(registers, streaming ? (ushort)0xC380 : (ushort)0xC300);
        });
    }

    [Fact]
    public void AicaAdpcmPredictorProcessesSourceSamplesSkippedByPitch()
    {
        const uint registers = 0xA0700000;
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            short[] expectedSamples = [238, 238, 899, 899, 0, 0];
            Assert.True(core.TryDequeueAudio(out var audio));
            Assert.NotNull(audio);
            Assert.Equal(44100, audio.SampleRate);
            Assert.Equal(expectedSamples, audio.InterleavedSamples.Span[..expectedSamples.Length].ToArray());
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory16(0xA0804000, 0x8077);
            bus.WriteMemory16(registers + 0x2800, 15);
            bus.WriteMemory16(registers + 4, 0x4000);
            bus.WriteMemory16(registers + 12, 4);
            bus.WriteMemory16(registers + 0x18, 0x0800); // One octave up.
            bus.WriteMemory16(registers + 0x24, 0x0F00);
            bus.WriteMemory16(registers + 0x28, 0x60);
            bus.WriteMemory16(registers, 0xC100);
        });
    }

    [Theory]
    [InlineData(false, 1000, -2000, 3000)]
    [InlineData(true, 1024, -32768, 32512)]
    public void AicaPlaysPcmWithLoopingAndStereoPan(bool pcm8, int first, int second, int third)
    {
        const uint registers = 0xA0700000;
        const uint samples = 0xA0804000;
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            Assert.True(core.TryDequeueAudio(out var audio));
            Assert.NotNull(audio);
            Assert.Equal(44100, audio.SampleRate);
            short[] expected = [(short)first, 0, (short)second, 0, (short)third, 0,
                (short)second, 0, (short)third, 0, (short)second, 0, (short)third, 0];
            Assert.Equal(expected, audio.InterleavedSamples.Span[..expected.Length].ToArray());
            Assert.True(audio.FrameCount > 172);
            Assert.Equal(0, audio.InterleavedSamples.Span[172 * 2]);
            Assert.Equal(0, audio.InterleavedSamples.Span[172 * 2 + 1]);
            Assert.False(core.TryDequeueAudio(out _));
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            if (pcm8)
                bus.WriteMemory32(samples, 0x007F8004);
            else
            {
                bus.WriteMemory16(samples, 1000);
                bus.WriteMemory16(samples + 2, unchecked((ushort)-2000));
                bus.WriteMemory16(samples + 4, 3000);
            }

            bus.WriteMemory16(registers + 0x2800, 15);
            bus.WriteMemory16(registers + 4, 0x4000);
            bus.WriteMemory16(registers + 8, 1);
            bus.WriteMemory16(registers + 12, 3);
            bus.WriteMemory16(registers + 0x24, 0x0F1F); // Full send, left only.
            bus.WriteMemory16(registers + 0x28, 0x60);
            bus.WriteMemory16(registers + 0x14, 31);
            bus.WriteMemory16(registers, (ushort)(0xC200 | (pcm8 ? 0x80 : 0)));
            Assert.Equal(0, bus.ReadMemory16(registers) & 0x8000); // KYONEX self-clears.
            int keyOff = bus.RegisterTimer(0, (_, _, _, _) =>
            {
                bus.WriteMemory8(registers + 1, 0x82);
                return 0;
            });
            bus.RequestTimer(keyOff, 34000); // Between samples seven and eight.
        });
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
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(0x11u, bus.ReadMemory32(wave + 0x100));
            Assert.Equal(5u, bus.ReadMemory32(wave + 0x104));
            Assert.Equal(0x77u, bus.ReadMemory32(wave + 0x108));
            Assert.Equal(1u, bus.ReadMemory32(wave + 0x10C));
            if (returnThroughStack)
                Assert.Equal(0x0Cu, bus.ReadMemory32(wave + 0x1FC));
            core.RunFrame();
            Assert.Equal(1u, bus.ReadMemory32(wave + 0x10C));

            bus.WriteMemory32(pending, software);
            core.RunFrame();
            Assert.Equal(2u, bus.ReadMemory32(wave + 0x10C));
            Assert.Equal(0u, bus.ReadMemory32(pending) & software);
            Assert.Equal(0x11u, bus.ReadMemory32(wave + 0x100));
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory8(reset, 1);
            bus.WriteMemory32(wave, 0xE3A00C01); // MOV r0, #0x100
            bus.WriteMemory32(wave + 4, 0xE3A08011); // MOV r8, #0x11 (supervisor bank)
            bus.WriteMemory32(wave + 8, 0xE321F093); // MSR CPSR_c, #0x93 (unmask FIQ)
            bus.WriteMemory32(wave + 12, 0xE5808000); // STR r8, [r0]
            bus.WriteMemory32(wave + 16, 0xEAFFFFFD); // B 0x0C
            bus.WriteMemory32(wave + 0x1C, 0xEA000007); // FIQ vector: B 0x40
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
                bus.WriteMemory32(wave + 0x40 + (uint)index * 4, handler[index]);

            bus.WriteMemory8(reset, 0);
            bus.WriteMemory32(0xA07028A8, software); // Level bit 0
            bus.WriteMemory32(0xA07028B0, software); // Level bit 2
            bus.WriteMemory32(enable, software);
            bus.WriteMemory32(pending, software);
            bus.WriteMemory32(0xA07028A4, software); // The ARM-side interrupt remains latched.
        }, armMode: OptionConstants.Interpreter);
    }

    [Fact]
    public void AicaArmRunsFromWaveRamAndRestartsFromItsResetVector()
    {
        const uint waveRam = 0xA0800000;
        const uint reset = 0xA0702C00;
        const uint sampleWord = waveRam + 0x100;
        const uint mainPending = 0xA07028B8;
        const uint softwareInterrupt = 1u << 5;
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            const uint externalStatus = 0xA05F6904;
            Assert.Equal(0u, bus.ReadMemory32(sampleWord));
            bus.WriteMemory8(reset, 0);
            Assert.Equal(0u, bus.ReadMemory32(sampleWord));
            core.RunFrame();
            Assert.Equal(1u, bus.ReadMemory32(sampleWord));
            Assert.Equal(softwareInterrupt, bus.ReadMemory32(mainPending) & softwareInterrupt);
            Assert.Equal(2u, bus.ReadMemory32(externalStatus) & 2);
            bus.WriteMemory32(0xA07028BC, softwareInterrupt);
            core.RunFrame();
            Assert.Equal(0u, bus.ReadMemory32(externalStatus) & 2);
            bus.WriteMemory8(reset, 1);
            core.RunFrame();
            Assert.Equal(1u, bus.ReadMemory32(sampleWord));
            bus.WriteMemory8(reset, 0);
            core.RunFrame();
            Assert.Equal(2u, bus.ReadMemory32(sampleWord));
            Assert.Equal(2u, bus.ReadMemory32(externalStatus) & 2);
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory8(reset, 1);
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
                bus.WriteMemory32(waveRam + (uint)index * 4, program[index]);

            bus.WriteMemory32(0xA07028B4, softwareInterrupt);
            bus.WriteMemory32(0xA05F6934, 2);
        }, armMode: OptionConstants.Interpreter);
    }

    [Fact]
    public void PowerVrScanlineInterruptsAreLatchedAndAcknowledgedThroughHolly()
    {
        const uint scanStatus = 0xA05F810C;
        const uint normalInterrupts = 0xA05F6900;
        const int lineCycles = 4000;
        const uint scanIrqs = 0x38;
        var lines = new uint[4];
        var pending = new uint[4];
        uint? afterAcknowledge = null;
        int observed = 0;
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            Assert.Equal(4, observed);
            Assert.Equal(new uint[] { 0, 0x2001, 0x2002, 3 }, lines);
            Assert.Equal(new uint[] { 0, 8, 0x28, 0x30 }, pending);
            Assert.Equal(0x20u, afterAcknowledge);
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(0xA05F80D0, 0x10);
            Assert.Equal(25000d, core.FramesPerSecond);
            core.RunFrame();
            uint firstField = bus.ReadMemory32(scanStatus) & (1u << 10);
            core.RunFrame();
            Assert.Equal(firstField ^ (1u << 10), bus.ReadMemory32(scanStatus) & (1u << 10));
        }, beforeFrame: () =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            bus.WriteMemory32(0xA05F8044, 1 << 23);
            bus.WriteMemory32(0xA05F80D0, 0);
            bus.WriteMemory32(0xA05F80C8, 2);
            bus.WriteMemory32(0xA05F80CC, (3u << 16) | 1);
            bus.WriteMemory32(0xA05F80DC, (3u << 16) | 1);
            bus.WriteMemory32(0xA05F6930, 1 << 3);
            bus.WriteMemory32(0xA05F80D8, (3u << 16) | 539);
            for (int line = 0; line < 4; line++)
            {
                int index = line;
                int timer = bus.RegisterTimer(0, (_, _, _, _) =>
                {
                    lines[index] = bus.ReadMemory32(scanStatus);
                    pending[index] = bus.ReadMemory32(normalInterrupts) & scanIrqs;
                    if (index == 2)
                    {
                        bus.WriteMemory32(normalInterrupts, 8);
                        afterAcknowledge = bus.ReadMemory32(normalInterrupts) & scanIrqs;
                    }
                    observed++;
                    return 0;
                });
                bus.RequestTimer(timer, line * lineCycles + lineCycles / 2);
            }
        });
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
        const uint entry = 0xA0000000;
        const uint operands = 0x8C000000;
        ushort[] program =
        [
            0xD107, 0xD208, 0x426A, 0xF019, 0xF118,
            greaterThan ? (ushort)0xF015 : (ushort)0xF014,
            0x0429, 0x066A, 0xF05D, 0xF04D, 0xF01D, 0x055A, 0xAFFE, 0x0009
        ];
        WithSyntheticBoot(program, true, _ =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            if ((fpscr & 0x800) != 0)
            {
                Assert.Equal(0x120u, cpu.ReadMemory32(0xFF000024));
                Assert.Equal(entry + 10, cpu.Spc);
                Assert.Equal(entry + 0x100, cpu.ProgramCounter);
                return;
            }
            Assert.Equal(entry + 24, cpu.ProgramCounter);
            Assert.Equal(expectedT ? 1u : 0u, cpu.Registers[4]);
            Assert.Equal(invalid ? 0x10040u : 0u, cpu.Registers[6] & 0x10040u);
            Assert.Equal(left | 0x80000000u, cpu.Registers[5]);
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(32), operands);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(36), fpscr);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x100), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x102), 0x0009);
        }, beforeFrame: () =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            cpu.Vbr = entry;
            cpu.SetBootStatus(0x600000F0, false, 0x00040001);
            cpu.WriteMemory32(operands, left);
            cpu.WriteMemory32(operands + 4, right);
        });
    }

    [Theory]
    [InlineData(0x555u, 0x2AAu)]
    [InlineData(0x5555u, 0x2AAAu)]
    [InlineData(0xAAAu, 0x555u)]
    public void SystemFlashProgramsBitsAndPreservesFactorySettings(uint first, uint second)
    {
        const uint flashBase = 0xA0200000;
        const uint factory = flashBase + 0x1A000;
        const uint userOffset = 0x1FF80;
        const uint user = flashBase + userOffset;
        WithSyntheticBoot([0xAFFE, 0x0009], false, _ =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            void Unlock()
            {
                bus.WriteMemory8(flashBase + first, 0xAA);
                bus.WriteMemory8(flashBase + second, 0x55);
            }

            bus.WriteMemory8(user, 0);
            bus.WriteMemory32(user, 0);
            Assert.Equal(uint.MaxValue, bus.ReadMemory32(user));

            byte firstArrayByte = bus.ReadMemory8(flashBase);
            byte factoryByte = bus.ReadMemory8(factory);
            Assert.NotEqual(byte.MaxValue, firstArrayByte);
            Assert.NotEqual((byte)0, factoryByte);
            Unlock();
            bus.WriteMemory8(flashBase + 0x5555, 0x90);
            Assert.Equal((byte)0x04, bus.ReadMemory8(flashBase));
            Assert.Equal(firstArrayByte, bus.ReadMemory8(flashBase));

            Unlock();
            bus.WriteMemory8(flashBase + first, 0xA0);
            bus.WriteMemory8(user, 0xF0);
            Unlock();
            bus.WriteMemory8(flashBase + first, 0xA0);
            bus.WriteMemory8(user, 0x0F);
            Assert.Equal((byte)0, bus.ReadMemory8(0x00200000 + userOffset));

            Unlock();
            bus.WriteMemory8(flashBase + first, 0xA0);
            bus.WriteMemory8(factory, 0);
            Assert.Equal(factoryByte, bus.ReadMemory8(factory));

            Unlock();
            bus.WriteMemory8(flashBase + first, 0x80);
            Unlock();
            bus.WriteMemory8(user, 0x30);
            Assert.Equal(uint.MaxValue, bus.ReadMemory32(user));
            Assert.Equal(firstArrayByte, bus.ReadMemory8(flashBase));

            Unlock();
            bus.WriteMemory8(flashBase + first, 0x80);
            Unlock();
            bus.WriteMemory8(flashBase + first, 0x10);
            Assert.Equal(byte.MaxValue, bus.ReadMemory8(flashBase));
            Assert.Equal(factoryByte, bus.ReadMemory8(factory));
        });
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void GdRomDmaCopiesToRamAndInterruptsTheSh4ThroughHolly(bool useDynarec, bool wrap, bool abort)
    {
        const uint entry = 0xA0000000;
        WithSyntheticBoot([0xD107, 0xD208, 0x412E, 0x420E, 0xAFFE, 0x0009], useDynarec, core =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            uint target = wrap ? 0x8CFFFFE0u : 0x8C000000u;
            try
            {
                GdRom.Media.Mount(core, [new(2, 3, 45150, 45152, false)], (frame, destination) =>
                {
                    if (frame is < 45150 or >= 45152)
                        return false;
                    destination.Span.Fill(frame == 45150 ? (byte)0x12 : (byte)0x34);
                    return true;
                }, (_, _) => false, (_, _) => false);
                bus.WriteMemory32(0xA05F6930, 1u << 14);

                bus.WriteMemory32(0xA05F7490, 0x00000222);
                bus.WriteMemory32(0xA05F7494, 0x00000222);
                bus.WriteMemory32(0xA05F74A0, 0x00000444);
                Assert.Equal(0u, bus.ReadMemory32(0x005F7490));
                Assert.Equal(1u, bus.ReadMemory32(0xA05F74B0));
                bus.WriteMemory32(0xA05F74B0, 0);
                Assert.Equal(1u, bus.ReadMemory32(0xA05F74B0));
                bus.WriteMemory32(0xA05F74B8, 0x8843407F);
                bus.WriteMemory32(0xA05F7404, target);
                bus.WriteMemory32(0xA05F7408, 4096);
                bus.WriteMemory32(0xA05F740C, 1);
                bus.WriteMemory32(0xA05F7414, 0);
                bus.WriteMemory32(0xA05F7418, 1);
                Assert.Equal(0u, bus.ReadMemory32(0xA05F7418));
                bus.WriteMemory32(0xA05F7414, 1);
                bus.WriteMemory8(0xA05F7084, 1);
                bus.WriteMemory8(0xA05F709C, 0xA0);
                ReadOnlySpan<byte> packet = [0x30, 0x20, 0, 0xB0, 0x5E, 0, 0, 0, 0, 0, 2, 0];
                for (int i = 0; i < packet.Length; i += 2)
                    bus.WriteMemory16(0xA05F7080, BinaryPrimitives.ReadUInt16LittleEndian(packet[i..]));
                bus.WriteMemory32(0xA05F7418, 1);
                Assert.Equal(0u, bus.ReadMemory32(0xA05F74F8));
                Assert.Equal(1u, bus.ReadMemory32(0xA05F7418));
                Assert.Equal(0u, bus.ReadMemory32(target + 0x1C));
                if (abort)
                {
                    bus.WriteMemory32(0xA05F7414, 0);
                    Assert.False(DreamcastBoard.Instance.Sh4.IsPeripheralEventScheduled(
                        DreamcastEmulator.Instance.Holly.G1.SchedulerId));
                    core.RunFrame();
                    Assert.Equal(0u, bus.ReadMemory32(0xA05F7418));
                    Assert.Equal(0u, bus.ReadMemory32(0xA05F74F8));
                    Assert.Equal(0u, bus.ReadMemory32(target + 0x1C));
                    Assert.Equal(0u, bus.ReadMemory32(target + 0x800));
                    Assert.Equal(0u, bus.ReadMemory32(0xA05F6900) & (1u << 14));
                    return;
                }
                core.RunFrame();
                Assert.Equal(0u, bus.ReadMemory32(0xA05F7418));
                Assert.Equal(4096u, bus.ReadMemory32(0xA05F74F8));
                Assert.Equal((target & 0x1FFFFFFF) + 4096, bus.ReadMemory32(0xA05F74F4));
                Assert.Equal(0x12121212u, bus.ReadMemory32(target + 0x7FC));
                Assert.Equal(0x34343434u, bus.ReadMemory32(target + 0x800));
                Assert.Equal(1u << 14, bus.ReadMemory32(0xA05F6900) & (1u << 14));
                Assert.Equal(1u, bus.ReadMemory32(0xA05F6904) & 1);
                Assert.Equal(0x320u, bus.ReadMemory32(0xFF000028));
                Assert.Equal(entry + 8, bus.Registers[8]);
                bus.WriteMemory32(0xA05F6900, 1u << 14);
                bus.ReadMemory8(0xA05F709C);
                Assert.Equal(0u, bus.ReadMemory32(0xA05F6900) & (1u << 14));
                Assert.Equal(0u, bus.ReadMemory32(0xA05F6904) & 1);
            }
            finally
            {
                GdRom.Media.Unmount(core);
            }
        }, rom =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x20), entry);
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x24), 0x40000000);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x600), 0x0842);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x602), 0xAFFE);
            BinaryPrimitives.WriteUInt16LittleEndian(rom.AsSpan(0x604), 0x0009);
        });
    }

    [Fact]
    public void Sh4DynarecResumesDeviceWriteInDelaySlotWithoutRepeatingTheBranch()
    {
        const uint loop = 0xA0000004;
        const uint framebufferControl = 0xA05F8044;
        WithSyntheticBoot([0xD102, 0xE20B, 0xAFFE, 0x2122], true, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            Assert.Equal(loop, cpu.ProgramCounter);
            Assert.Equal(0xBu, cpu.ReadMemory32(framebufferControl));
            object block = Assert.IsAssignableFrom<object>(FindCompiledBlock(loop));
            cpu.WriteMemory32(framebufferControl, 0);
            core.RunFrame();
            Assert.Equal(0xBu, cpu.ReadMemory32(framebufferControl));
            Assert.Equal(loop, cpu.ProgramCounter);
            Assert.Same(block, FindCompiledBlock(loop));
            Assert.Equal(2u, block.GetType().GetProperty("GuestOpcodes")!.GetValue(block));
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(12), framebufferControl));
    }

    [Fact]
    public void Sh4CompiledBootRomBlockReusesTheEmbeddedLiteral()
    {
        const uint entry = 0xA0000000;
        const uint literal = 0xDEADBEEF;
        WithSyntheticBoot([0xD101, 0xAFFD, 0x0009], true, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            object block = Assert.IsAssignableFrom<object>(FindCompiledBlock(entry));
            var ops = Assert.IsAssignableFrom<System.Collections.IEnumerable>(
                block.GetType().GetProperty("Opcodes")!.GetValue(block));
            var operations = ops.Cast<object>().Select(op =>
                op.GetType().GetField("Operation", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .GetValue(op)!.ToString()).ToArray();
            Assert.NotEmpty(operations);
            Assert.DoesNotContain("shop_readm", operations);
            Assert.DoesNotContain("shop_ifb", operations);
            cpu.Registers[1] = 0;
            core.RunFrame();
            Assert.Same(block, FindCompiledBlock(entry));
            Assert.Equal(literal, cpu.Registers[1]);
            Assert.Equal(entry, cpu.ProgramCounter);
        }, rom => BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(8), literal));
    }

    [Fact]
    public void Sh4CompiledLoadKeepsItsDependencyCycleInsideTheBlock()
    {
        const uint entry = 0xA0000000;
        WithSyntheticBoot([0xD101, 0x7110, 0xAFFC, 0x0009, 0x0020, 0x0000], true, core =>
        {
            var cpu = DreamcastBoard.Instance.Sh4.FirmwareContext;
            object block = Assert.IsAssignableFrom<object>(FindCompiledBlock(entry));
            Assert.Equal(4u, Assert.IsType<uint>(block.GetType().GetProperty("GuestCycles")!.GetValue(block)));
            Assert.Equal(0x30u, cpu.Registers[1]);
            cpu.Registers[1] = 0;
            core.RunFrame();
            Assert.Same(block, FindCompiledBlock(entry));
            Assert.Equal(0x30u, cpu.Registers[1]);
            Assert.Equal(entry, cpu.ProgramCounter);
        });
    }

    [Fact]
    public void GdRomPioReportsTocAndStreamsHighDensitySectorsThroughG1()
    {
        const uint data = 0xA05F7080;
        const uint reason = 0xA05F7088;
        const uint byteCountLow = 0xA05F7090;
        const uint byteCountHigh = 0xA05F7094;
        const uint status = 0xA05F709C;
        WithSyntheticBoot([0xAFFE, 0x0009], false, core =>
        {
            var bus = DreamcastBoard.Instance.Sh4.FirmwareContext;
            try
            {
                var framesRead = new List<int>();

                GdRom.Media.Mount(core, [new(1, 1, 150, 250, false), new(1, 2, 250, 400, true),
                    new(2, 3, 45150, 45152, false)],
                    (frame, destination) =>
                    {
                        if (frame is < 45150 or >= 45152)
                            return false;
                        framesRead.Add(frame);
                        destination.Span.Fill(frame == 45150 ? (byte)0x12 : (byte)0x34);
                        return true;
                    }, (_, _) => false, (_, _) => false);

                GdRom.Media.BeginDiscSwap();
                for (int frame = 0; frame < 90 && GdRomFirmware.SenseKey == 2; frame++)
                    core.RunFrame();
                SendPacket([0x13, 0, 0, 0, 10, 0, 0, 0, 0, 0, 0, 0]);
                Assert.Equal(0x00F0, bus.ReadMemory16(data));
                Assert.Equal(0x0006, bus.ReadMemory16(data));
                Assert.Equal(0, bus.ReadMemory16(data));
                Assert.Equal(0, bus.ReadMemory16(data));
                Assert.Equal(0x0028, bus.ReadMemory16(data));

                SendPacket([0x14, 1, 0, 1, 0x98, 0, 0, 0, 0, 0, 0, 0]);
                var toc = new byte[408];
                for (int index = 0; index < toc.Length; index += 2)
                    BinaryPrimitives.WriteUInt16LittleEndian(toc.AsSpan(index), bus.ReadMemory16(data));
                Assert.Equal(0x4100B05Eu, BinaryPrimitives.ReadUInt32BigEndian(toc.AsSpan(8)));
                Assert.Equal(0x41030000u, BinaryPrimitives.ReadUInt32BigEndian(toc.AsSpan(396)));
                Assert.Equal(3, bus.ReadMemory8(reason));

                bus.WriteMemory8(byteCountLow, 0);
                bus.WriteMemory8(byteCountHigh, 4);
                SendPacket([0x30, 0x20, 0, 0xB0, 0x5E, 0, 0, 0, 0, 0, 2, 0]);
                // SPI 7.1: DRQ and the transfer direction describe the data phase.
                const int dataStatusMask = 0xFF & ~(0x40 | 0x10); // DRDY, DSC
                for (int phase = 0; phase < 4; phase++)
                {
                    Assert.Equal(1u, bus.ReadMemory32(0xA05F6904) & 1);
                    Assert.Equal(0x08, bus.ReadMemory8(status) & dataStatusMask);
                    Assert.Equal(2, bus.ReadMemory8(reason));
                    Assert.Equal(0u, bus.ReadMemory32(0xA05F6904) & 1);
                    Assert.Equal(4, bus.ReadMemory8(byteCountHigh));
                    Assert.Equal(0, bus.ReadMemory8(byteCountLow));
                    for (int word = 0; word < 512; word++)
                    {
                        Assert.Equal(phase < 2 ? 0x1212 : 0x3434, bus.ReadMemory16(data));
                        if (phase == 0 && word == 0)
                        {
                            using var state = new MemoryStream();
                            using var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, leaveOpen: true);
                            GdRomFirmware.Serialize(writer);
                            writer.Flush();
                            Assert.Equal(0x1212, bus.ReadMemory16(data));
                            state.Position = 0;
                            using var reader = new BinaryReader(state);
                            GdRomFirmware.Deserialize(reader, (int)DreamcastStateVersion.Current);
                            Assert.Equal(0xFE, bus.ReadMemory8(byteCountLow));
                        }
                    }
                }
                Assert.Equal(new[] { 45150, 45151 }, framesRead);
                Assert.Equal(3, bus.ReadMemory8(reason));
                Assert.Equal(0x40, bus.ReadMemory8(status) & ~0x10);

                SendPacket([0x30, 0x20, 0, 0x20, 0, 0, 0, 0, 0, 0, 1, 0]);
                Assert.Equal(0x41, bus.ReadMemory8(status) & ~0x10);
                SendPacket([0x13, 0, 0, 0, 10, 0, 0, 0, 0, 0, 0, 0]);
                Assert.Equal(0x00F0, bus.ReadMemory16(data));
                Assert.Equal(0x0005, bus.ReadMemory16(data));
                Assert.Equal(0, bus.ReadMemory16(data));
                Assert.Equal(0, bus.ReadMemory16(data));
                Assert.Equal(0x0021, bus.ReadMemory16(data));

                SendPacket([0x11, 0, 4, 0, 6, 0, 0, 0, 0, 0, 0, 0]);
                Assert.Equal(0xB400, bus.ReadMemory16(data));
                Assert.Equal(0x0019, bus.ReadMemory16(data));
                Assert.Equal(0x0800, bus.ReadMemory16(data));

                SendPacket([0x12, 0, 5, 0, 5, 0, 0, 0, 0, 0, 0, 0]);
                Assert.Equal(0x08, bus.ReadMemory8(status) & dataStatusMask);
                Assert.Equal(0, bus.ReadMemory8(reason));
                Assert.Equal(5, bus.ReadMemory8(byteCountLow));
                Assert.Equal(0, bus.ReadMemory16(data));
                bus.WriteMemory16(data, 0xFF60);
                bus.WriteMemory16(data, 0xFFFF);
                bus.WriteMemory16(data, 0xFF04);
                Assert.Equal(3, bus.ReadMemory8(reason));
                Assert.Equal(0x40, bus.ReadMemory8(status) & ~0x10);

                SendPacket([0x11, 0, 4, 0, 6, 0, 0, 0, 0, 0, 0, 0]);
                Assert.Equal(0x6000, bus.ReadMemory16(data));
                Assert.Equal(0x0039, bus.ReadMemory16(data));
                Assert.Equal(0x0400, bus.ReadMemory16(data));

                SendPacket([0x10, 0, 2, 0, 6, 0, 0, 0, 0, 0, 0, 0]);
                Assert.Equal(0x0341, bus.ReadMemory16(data));
                Assert.Equal(0x0001, bus.ReadMemory16(data));
                Assert.Equal(0x5FB0, bus.ReadMemory16(data));

                SendPacket([0x15, 0, 2, 0, 6, 0, 0, 0, 0, 0, 0, 0]);
                Assert.Equal(0x0001, bus.ReadMemory16(data));
                Assert.Equal(0x0003, bus.ReadMemory16(data));
                Assert.Equal(0x5EB0, bus.ReadMemory16(data));

                SendPacket([0x40, 1, 0, 0, 14, 0, 0, 0, 0, 0, 0, 0]);
                Assert.Equal(0x1500, bus.ReadMemory16(data));
                Assert.Equal(0x0E00, bus.ReadMemory16(data));
                Assert.Equal(0x0341, bus.ReadMemory16(data));
                Assert.Equal(0x0001, bus.ReadMemory16(data));
                Assert.Equal(0x0100, bus.ReadMemory16(data));
                Assert.Equal(0x0000, bus.ReadMemory16(data));
                Assert.Equal(0x5FB0, bus.ReadMemory16(data));

                byte[] rawSector = new byte[2352];
                rawSector[0] = 0xFF;
                rawSector[12] = 0x42;
                GdRom.Media.Mount(core, [new(1, 1, 150, 152, false)], (_, _) => false,
                    readAudio: (_, _) => false, readRaw: (frame, destination) =>
                    {
                        rawSector[^1] = (byte)frame;
                        rawSector.AsSpan().CopyTo(destination.Span);
                        return true;
                    });
                SendPacket([0x30, 0xE6, 0, 0, 150, 0, 0, 0, 0, 0, 1, 0]);
                Assert.Equal(0x0042, bus.ReadMemory16(data));
                for (int index = 2; index < 2338; index += 2)
                    Assert.Equal(0, bus.ReadMemory16(data));
                Assert.Equal(0x9600, bus.ReadMemory16(data));
                Assert.Equal(3, bus.ReadMemory8(reason));

                bus.WriteMemory32(0xA05F74B8, 0x8843407F);
                bus.WriteMemory32(0xA05F7404, 0x8C000000);
                bus.WriteMemory32(0xA05F7408, 4704);
                bus.WriteMemory32(0xA05F740C, 1);
                bus.WriteMemory32(0xA05F7414, 1);
                bus.WriteMemory8(0xA05F7084, 1);
                SendPacket([0x31, 2, 0, 0, 150, 0, 0, 2, 0, 0, 0, 0]);
                bus.WriteMemory32(0xA05F7418, 1);
                core.RunFrame();
                Assert.Equal(4704u, bus.ReadMemory32(0xA05F74F8));
                Assert.Equal(0x96, bus.ReadMemory8(0x8C000000 + 2351));
                Assert.Equal(0xFF, bus.ReadMemory8(0x8C000000 + 2352));
                Assert.Equal(0x97, bus.ReadMemory8(0x8C000000 + 4703));
                Assert.Equal(3, bus.ReadMemory8(reason));

                void SendPacket(ReadOnlySpan<byte> packet)
                {
                    bus.WriteMemory8(status, 0xA0);
                    Assert.Equal(1, bus.ReadMemory8(reason));
                    for (int index = 0; index < packet.Length; index += 2)
                        bus.WriteMemory16(data, BinaryPrimitives.ReadUInt16LittleEndian(packet[index..]));
                }
            }
            finally
            {
                GdRom.Media.Unmount(core);
            }
        });
    }
}
