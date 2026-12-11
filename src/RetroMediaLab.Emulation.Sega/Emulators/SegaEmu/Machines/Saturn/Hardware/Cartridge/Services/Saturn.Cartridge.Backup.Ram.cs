using System.IO;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed partial class SaturnCartridge<TSh2>
{

    private byte BUP4MBITCs1ReadByte(TSh2 sh, uint address)
    {
        return ReadByteBigEndian(_backupRam, address & 0xFFFFF);
    }

    private ushort BUP4MBITCs1ReadWord(TSh2 sh, uint address)
    {
        return ReadWordBigEndian(_backupRam, address & 0xFFFFF);
    }

    private uint BUP4MBITCs1ReadLong(TSh2 sh, uint address)
    {
        return ReadLongBigEndian(_backupRam, address & 0xFFFFF);
    }

    private void BUP4MBITCs1WriteByte(TSh2 sh, uint address, byte value)
    {
        WriteByteBigEndian(_backupRam, address & 0xFFFFF, value);
    }

    private void BUP4MBITCs1WriteWord(TSh2 sh, uint address, ushort value)
    {
        WriteWordBigEndian(_backupRam, address & 0xFFFFF, value);
    }

    private void BUP4MBITCs1WriteLong(TSh2 sh, uint address, uint value)
    {
        WriteLongBigEndian(_backupRam, address & 0xFFFFF, value);
    }

    private byte BUP8MBITCs1ReadByte(TSh2 sh, uint address)
    {
        return ReadByteBigEndian(_backupRam, address & 0x1FFFFF);
    }

    private ushort BUP8MBITCs1ReadWord(TSh2 sh, uint address)
    {
        return ReadWordBigEndian(_backupRam, address & 0x1FFFFF);
    }

    private uint BUP8MBITCs1ReadLong(TSh2 sh, uint address)
    {
        return ReadLongBigEndian(_backupRam, address & 0x1FFFFF);
    }

    private void BUP8MBITCs1WriteByte(TSh2 sh, uint address, byte value)
    {
        WriteByteBigEndian(_backupRam, address & 0x1FFFFF, value);
    }

    private void BUP8MBITCs1WriteWord(TSh2 sh, uint address, ushort value)
    {
        WriteWordBigEndian(_backupRam, address & 0x1FFFFF, value);
    }

    private void BUP8MBITCs1WriteLong(TSh2 sh, uint address, uint value)
    {
        WriteLongBigEndian(_backupRam, address & 0x1FFFFF, value);
    }

    private byte BUP16MBITCs1ReadByte(TSh2 sh, uint address)
    {
        return ReadByteBigEndian(_backupRam, address & 0x3FFFFF);
    }

    private ushort BUP16MBITCs1ReadWord(TSh2 sh, uint address)
    {
        return ReadWordBigEndian(_backupRam, address & 0x3FFFFF);
    }

    private uint BUP16MBITCs1ReadLong(TSh2 sh, uint address)
    {
        return ReadLongBigEndian(_backupRam, address & 0x3FFFFF);
    }

    private void BUP16MBITCs1WriteByte(TSh2 sh, uint address, byte value)
    {
        WriteByteBigEndian(_backupRam, address & 0x3FFFFF, value);
    }

    private void BUP16MBITCs1WriteWord(TSh2 sh, uint address, ushort value)
    {
        WriteWordBigEndian(_backupRam, address & 0x3FFFFF, value);
    }

    private void BUP16MBITCs1WriteLong(TSh2 sh, uint address, uint value)
    {
        WriteLongBigEndian(_backupRam, address & 0x3FFFFF, value);
    }

    private byte BUP32MBITCs1ReadByte(TSh2 sh, uint address)
    {
        return ReadByteBigEndian(_backupRam, address & 0x7FFFFF);
    }

    private ushort BUP32MBITCs1ReadWord(TSh2 sh, uint address)
    {
        return ReadWordBigEndian(_backupRam, address & 0x7FFFFF);
    }

    private uint BUP32MBITCs1ReadLong(TSh2 sh, uint address)
    {
        return ReadLongBigEndian(_backupRam, address & 0x7FFFFF);
    }

    private void BUP32MBITCs1WriteByte(TSh2 sh, uint address, byte value)
    {
        WriteByteBigEndian(_backupRam, address & 0x7FFFFF, value);
    }

    private void BUP32MBITCs1WriteWord(TSh2 sh, uint address, ushort value)
    {
        WriteWordBigEndian(_backupRam, address & 0x7FFFFF, value);
    }

    private void BUP32MBITCs1WriteLong(TSh2 sh, uint address, uint value)
    {
        WriteLongBigEndian(_backupRam, address & 0x7FFFFF, value);
    }

    public void FormatBackup()
    {
        if (_cartridgeId is >= 0x21 and <= 0x24)
            _formatBackupRam(_backupRam);
    }

}
