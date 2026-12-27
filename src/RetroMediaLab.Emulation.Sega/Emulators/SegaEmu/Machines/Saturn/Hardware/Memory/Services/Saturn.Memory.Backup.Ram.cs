using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory.SaturnMemoryImage;
using MemoryHandlers = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts.Sh2MemoryHandlers;
using System.IO;
using RetroMediaLab.Chips.Audio.Yamaha.SCSP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH2;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

using RetroMediaLab.Chips.Controllers.Sega;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

public sealed partial class SaturnMemory
{
    public byte BupRamMemoryReadByte(uint address) => ReadByteBigEndian(_backupRam, address & 0xFFFF);

    public ushort BupRamMemoryReadWord(uint address) => 0;

    public uint BupRamMemoryReadLong(uint address) => 0;

    public void BupRamMemoryWriteByte(uint address, byte value)
    {
        WriteByteBigEndian(_backupRam, (address & 0xFFFF) | 1, value);
        BackupRamWritten = true;
    }

    public void BupRamMemoryWriteWord(uint address, ushort value) { }

    public void BupRamMemoryWriteLong(uint address, uint value) { }

    // Each board-owned external CPU bus has its own six mapping tables.
    public bool LoadBackupRam(Stream? image) => Load(_backupRam, SaturnMemoryImageLayout.Linear, image);

    public bool SaveBackupRam(Stream output) => Save(_backupRam, SaturnMemoryImageLayout.Linear, output);

    public void FormatBackupRam() => FormatBackupRam(_backupRam);

    public static void FormatBackupRam(Span<byte> memory)
    {
        ReadOnlySpan<byte> header =
        [
            0xFF, (byte)'B', 0xFF, (byte)'a', 0xFF, (byte)'c', 0xFF, (byte)'k',
            0xFF, (byte)'U', 0xFF, (byte)'p', 0xFF, (byte)'R', 0xFF, (byte)'a',
            0xFF, (byte)'m', 0xFF, (byte)' ', 0xFF, (byte)'F', 0xFF, (byte)'o',
            0xFF, (byte)'r', 0xFF, (byte)'m', 0xFF, (byte)'a', 0xFF, (byte)'t'
        ];

        for (uint block = 0; block < 4; block++)
            for (uint index = 0; index < 32; index++)
                WriteByteBigEndian(memory, block * 32 + index, header[(int)index]);

        for (uint index = 0x80; index < memory.Length; index += 2)
        {
            WriteByteBigEndian(memory, index, 0xFF);
            WriteByteBigEndian(memory, index + 1, 0);
        }
    }
}
