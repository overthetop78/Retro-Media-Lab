using System.Buffers.Binary;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Memory.Flash;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

/// <summary>Minimal guest firmware for starting a preloaded GD-ROM bootstrap without a BIOS image.</summary>
internal static class DreamcastBootstrapFirmware
{
    internal const uint BootstrapAddress = 0x0C008000;
    internal const uint ExecutableAddress = 0x0C010000;
    internal const uint MiscVector = 0x0C0000E0;
    internal const uint MiscEntry = 0xA0000040;
    internal const uint GdRomVector = 0x0C0000BC;
    internal const uint GdRomEntry = 0xA0000068;
    internal const uint SysInfoVector = 0x0C0000B0;
    internal const uint SysInfoEntry = 0xA0000070;
    internal const uint FlashRomVector = 0x0C0000B8;
    internal const uint FlashRomEntry = 0xA0000078;
    internal const byte ServiceTrap = 0xFF;
    private const uint SysInfoAddress = 0x8C000068;

    internal static byte[] CreateDefaultFlash()
    {
        const int blockSize = 64;
        var image = new byte[DreamcastFlash.Size];
        Array.Fill(image, byte.MaxValue);

        // The factory area contains two copies of the console identity and settings.
        "00210Dreamcast  "u8.CopyTo(image.AsSpan(0x1A000));
        "00210Dreamcast  "u8.CopyTo(image.AsSpan(0x1A0A0));

        FormatBlockPartition(image, 2);
        FormatBlockPartition(image, 3);
        FormatBlockPartition(image, 4);

        DreamcastFlash.TryGetPartition(2, out uint userOffset, out uint userLength);
        var preferences = image.AsSpan((int)userOffset + blockSize, blockSize);
        BinaryPrimitives.WriteUInt16LittleEndian(preferences, 5);
        preferences.Slice(2, 8).Clear();
        preferences[7] = 1; // English.
        preferences[9] = 1; // Auto-start discs.
        BinaryPrimitives.WriteUInt16LittleEndian(preferences[62..], FlashBlockChecksum(preferences[..62]));
        image[(int)(userOffset + userLength) - blockSize] = 0x7F; // First data block allocated.
        return image;
    }

    private static void FormatBlockPartition(Span<byte> image, byte partition)
    {
        DreamcastFlash.TryGetPartition(partition, out uint offset, out _);
        var header = image[(int)offset..];
        "KATANA_FLASH____"u8.CopyTo(header);
        header[16] = partition;
        header[17] = 0;
    }

    private static ushort FlashBlockChecksum(ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFF;
        foreach (byte value in data)
        {
            crc ^= (uint)value << 8;
            for (int bit = 0; bit < 8; bit++)
                crc = (crc << 1) ^ ((crc & 0x8000) != 0 ? 0x1021u : 0);
        }
        return unchecked((ushort)~crc);
    }

    internal static byte[] CreateRom()
    {
        var rom = new byte[DreamcastMachine.BootRomSize];
        WriteInstructions(rom, 0,
        [
            0xD207, 0xD308, 0x6F33, 0x420E, // Load SR and stack; LDC R2,SR changes the active bank.
            0xD107, 0xD208, 0x421E, 0x422E, // Load the bootstrap entry and initialize GBR and VBR.
            0x412B, 0x0009
        ]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x20), 0x400000F1);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x24), 0x8D000000);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x28), 0xAC008300);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x2C), 0x8C000000);

        // SYS_MISC command 0 sets the border color and clears the level-2 normal interrupt mask.
        // Other commands hit an unimplemented opcode, so a caller cannot mistake them for success.
        WriteInstructions(rom, 0x40,
        [
            0x2448, 0x8B07,                 // TST R4,R4; BF unsupported
            0xD004, 0xD105, 0x2102,         // Return value in R0 and write it to VO_BORDER_COL.
            0xD105, 0xE200, 0x2122,         // Clear SB_IML2NRM.
            0x000B, 0x0009, 0x0000          // RTS; NOP; unsupported
        ]);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x58), 0x00C0BEBC);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x5C), 0xA05F8040);
        BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(0x60), 0xA05F6910);
        ReadOnlySpan<ushort> serviceStub = [(ushort)(0xC300 | ServiceTrap), 0x000B, 0x0009];
        WriteInstructions(rom, (int)(GdRomEntry & 0x1FFFFFFF), serviceStub);
        WriteInstructions(rom, (int)(SysInfoEntry & 0x1FFFFFFF), serviceStub);
        WriteInstructions(rom, (int)(FlashRomEntry & 0x1FFFFFFF), serviceStub);
        return rom;
    }

    internal static uint InvokeSysInfo(Sh4 cpu, DreamcastFlash flash, uint command)
    {
        switch (command)
        {
            case 0:
                for (uint i = 0; i < 8; i++)
                    cpu.WriteOperand8(SysInfoAddress + i, flash.ReadByte(0x1A056 + (int)i));
                for (uint i = 0; i < 5; i++)
                    cpu.WriteOperand8(SysInfoAddress + 8 + i, flash.ReadByte(0x1A000 + (int)i));
                for (uint i = 13; i < 24; i++)
                    cpu.WriteOperand8(SysInfoAddress + i, 0);
                return 0;
            case 3:
                return SysInfoAddress;
            default:
                throw new NotSupportedException($"Dreamcast SYSINFO command {command} is not implemented.");
        }
    }

    internal static uint InvokeFlashRom(Sh4 cpu, DreamcastFlash flash, ReadOnlySpan<uint> registers)
    {
        uint command = registers[7];
        uint address = registers[5];
        uint offset = registers[4];
        if (command == 0)
        {
            if (!DreamcastFlash.TryGetPartition(offset, out uint start, out uint size))
                return uint.MaxValue;

            cpu.WriteOperand32(address, start);
            cpu.WriteOperand32(address + sizeof(uint), size);
            return 0;
        }
        if (command == 3)
            return flash.TryErasePartition(offset) ? 0u : uint.MaxValue;

        uint length = registers[6];
        if (command == 2)
        {
            if (!DreamcastFlash.CanProgramRange(offset, length))
                return uint.MaxValue;

            for (uint i = 0; i < length; i++)
                flash.ProgramByte((int)(offset + i), cpu.ReadOperand8(address + i));
            return length;
        }
        if (command != 1)
            throw new NotSupportedException($"Dreamcast FLASHROM command {command} is not implemented.");

        if ((ulong)offset + length > DreamcastFlash.Size)
            return uint.MaxValue;

        for (uint i = 0; i < length; i++)
            cpu.WriteOperand8(address + i, flash.ReadByte((int)(offset + i)));
        return length;
    }

    private static void WriteInstructions(Span<byte> rom, int offset, ReadOnlySpan<ushort> instructions)
    {
        foreach (ushort instruction in instructions)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(rom[offset..], instruction);
            offset += sizeof(ushort);
        }
    }
}
