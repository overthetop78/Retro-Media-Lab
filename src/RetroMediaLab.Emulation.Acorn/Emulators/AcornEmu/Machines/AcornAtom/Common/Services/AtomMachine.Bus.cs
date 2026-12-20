using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Contracts;
using AtomConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Common.Constants.AtomConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Common.Services;

internal sealed partial class AtomMachine
{
    public byte Read(ushort address)
    {
        if (address >= AtomConstants.PpiStart && address < AtomConstants.PpiEnd) return _ppi.Read(address - AtomConstants.PpiStart);
        if (address >= AtomConstants.ViaStart && address < AtomConstants.ViaEnd) return _via.Read(address & AtomConstants.ViaRegisterMask);
        var disk = DiskRegister(address);
        if (_fdc is not null && disk >= 0)
        {
            SynchronizeDiskClock();
            return _fdc.Read(disk);
        }
        if (address >= AtomConstants.OsRomStart) return _basicOs[AtomConstants.BasicRomBytes + address - AtomConstants.OsRomStart];
        if (address >= AtomConstants.BasicRomStart && address < AtomConstants.BasicRomStart + AtomConstants.BasicRomBytes) return _basicOs[address - AtomConstants.BasicRomStart];
        if (_floatingPoint.Length != 0 && address >= AtomConstants.FloatingPointRomStart && address < AtomConstants.FloatingPointRomStart + _floatingPoint.Length)
            return _floatingPoint[address - AtomConstants.FloatingPointRomStart];
        if (_extension.Length != 0 && address >= AtomConstants.ExtensionRomStart && address < AtomConstants.ExtensionRomStart + _extension.Length)
            return _extension[address - AtomConstants.ExtensionRomStart];
        if (_dos.Length != 0 && address >= AtomConstants.DiscRomStart && address < AtomConstants.DiscRomStart + _dos.Length)
            return _dos[address - AtomConstants.DiscRomStart];
        return IsRam(address) ? _ram[address] : (byte)0;
    }

    public void Write(ushort address, byte value)
    {
        if (address >= AtomConstants.PpiStart && address < AtomConstants.PpiEnd) { _ppi.Write(address - AtomConstants.PpiStart, value); return; }
        if (address >= AtomConstants.ViaStart && address < AtomConstants.ViaEnd) { _via.Write(address & AtomConstants.ViaRegisterMask, value); return; }
        var disk = DiskRegister(address);
        if (_fdc is not null && disk >= 0)
        {
            SynchronizeDiskClock();
            if (disk == 0) _fdc.MechanicalSpeedPercent = _speeds[(value & (byte)Intel8271DrivePins.Drive1Select) != 0 ? 1 : 0];
            _fdc.Write(disk, value);
            _fdcDrive!.Synchronize();
            return;
        }
        if (IsRam(address)) _ram[address] = value;
    }

    private bool IsRam(int address) => address < AtomConstants.CpuRamBytes
        || address >= AtomConstants.TextRamStart && address < AtomConstants.TextRamStart + _textRamBytes
        || address >= AtomConstants.VideoRamStart && address < AtomConstants.VideoRamStart + _videoRamBytes
        || _fdc is not null && (address >= AtomConstants.DiscRamStart && address < AtomConstants.DiscRamStart + AtomConstants.DiscRamBytes
            || address >= AtomConstants.DiscUpperRamStart && address < AtomConstants.DiscUpperRamStart + AtomConstants.DiscUpperRamBytes);

    private static int DiskRegister(int address) => address >= AtomConstants.FdcStart && address < AtomConstants.FdcStart + AtomConstants.FdcRegisters
        ? address - AtomConstants.FdcStart : (address & ~AtomConstants.FdcDataMirror) == AtomConstants.FdcData ? AtomConstants.FdcRegisters : -1;
}
