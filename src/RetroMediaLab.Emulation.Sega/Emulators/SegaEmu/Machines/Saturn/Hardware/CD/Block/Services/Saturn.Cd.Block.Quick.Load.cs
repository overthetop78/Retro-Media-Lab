using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using System.IO;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.SaturnCdBlockState;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;
using Block = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.SaturnCdBlockState.Block;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;

internal sealed partial class SaturnCdBlock
{

    public void SelectQuickLoadPartition()
    {
        Area.CdDeviceOutput = Area.Filters[0];
        Area.CdDeviceOutputNumber = 0;
    }

    public bool ReadQuickLoadSector(uint fad, out ReadOnlySpan<byte> data)
    {
        Partition? partition = ReadUnfilteredSector(fad);
        if (partition is null)
        {
            data = default;
            return false;
        }

        Block block = partition.Blocks[partition.BlockCount - 1]!;
        data = block.Data.AsSpan(0, block.Size);
        return true;
    }

    public void ReleaseQuickLoadSector()
    {
        Partition partition = GetPartition(Area.CdDeviceOutput!);
        int last = partition.BlockCount - 1;
        partition.Size = 0;
        FreeBlock(partition.Blocks[last]);
        partition.Blocks[last] = null;
        partition.BlockNumbers[last] = 0xFF;
        partition.BlockCount = 0;
    }

    public static int ReadQuickLoadDirectoryRecord(ReadOnlySpan<byte> data, out uint lba, out uint size)
    {
        DirectoryRecord record = default;
        CopyDirectoryRecord(data, ref record);
        lba = record.Lba;
        size = record.Size;
        return record.RecordSize;
    }

    public void SetupQuickLoad()
    {
        _ejectPhase = EjectPhase.None;
        _ejectMicroseconds = 0;
        _driveStartupMicroseconds = 0;
        Area.Reg.Hirq = 0xFC1;
        UpdateInterruptLine();
        Area.DiskChanged = 0;
        Area.Reg.Cr1 = (ushort)((Area.Status << 8) | ((Area.Options & 0xF) << 4) | (Area.RepeatCount & 0xF));
        Area.Reg.Cr2 = (ushort)((Area.ControlAddress << 8) | Area.Track);
        Area.Reg.Cr3 = (ushort)(((uint)Area.Index << 8) | ((Area.Fad >> 16) & 0xFF));
        Area.Reg.Cr4 = unchecked((ushort)Area.Fad);
        Area.SaturnAuthentication = 4;
    }

    public uint GetMasterStackAddress() => _initialProgram?.MasterSh2Stack ?? 0x06002000;

    public uint GetSlaveStackAddress() => _initialProgram?.SlaveSh2Stack ?? 0x06001000;

}
