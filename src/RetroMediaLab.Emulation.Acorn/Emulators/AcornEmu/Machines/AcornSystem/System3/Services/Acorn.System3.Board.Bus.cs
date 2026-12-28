using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services;
using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Contracts;
using SystemConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Constants.SystemConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System3;
internal sealed partial class AcornSystem3Board
{
    public bool TryReadCode(ushort address, out byte value)
    {
        if (_video?.Handles(address) == true || RamIoAddress(address) || ViaAddress(address)
            || (_fdcDrive is not null && DiskRegister(address) >= 0))
        {
            value = 0;
            return false;
        }
        value = Read(address);
        return true;
    }

    public bool SupportsDeferredReadCycles => true;

    public bool TryGetDirectReadPage(ushort address, out ReadOnlyMemory<byte> bytes, out ushort physicalAddress)
        => SystemCpuMemory.TryGetPage(address, _ram, _rom, _romStart, out bytes, out physicalAddress);

    public byte Read(ushort address)
    {
        if (_video?.Handles(address) == true)
            return _video.Read(address);
        var disk = DiskRegister(address);
        if (_fdcDrive is not null && disk >= 0)
        {
            _fdcDrive!.SynchronizeClock();
            return _fdc!.Read(disk);
        }

        if (ViaAddress(address))
            return _via!.Read(address & SystemConstants.ViaRegisterMask);
        if (RamIoAddress(address))
            return (address & SystemConstants.RamIoRamSelect) == 0 ? _ramIo!.ReadIo(address & SystemConstants.RamIoMask) : _ramIo!.ReadRam(address & SystemConstants.RamIoMask);
        if (address >= _romStart)
            return _rom[(address - _romStart) % _rom.Length];
        if (_basic.Length != 0 && address >= SystemConstants.BasicRomStart && address < SystemConstants.BasicRomStart + _basic.Length)
            return _basic[address - SystemConstants.BasicRomStart];
        if (_ramMapped[address])
            return _ram[address];
        return ((byte)0);
    }

    public void Write(ushort address, byte value)
    {
        if (_video?.Handles(address) == true)
        {
            _video.Write(address, value);
            return;
        }

        var disk = DiskRegister(address);
        if (_fdcDrive is not null && disk >= 0)
        {
            _fdcDrive!.SynchronizeClock();
            if (disk == 0)
                _fdc!.MechanicalSpeedPercent = _speeds[(value & (byte)Intel8271DrivePins.Drive1Select) == 0 ? 0 : 1];
            _fdc!.Write(disk, value);
            _fdcDrive!.Synchronize();
            return;
        }

        if (ViaAddress(address))
        {
            var register = address & SystemConstants.ViaRegisterMask;
            _via!.Write(register, value);
            return;
        }

        if (RamIoAddress(address))
        {
            if ((address & SystemConstants.RamIoRamSelect) == 0)
                _ramIo!.WriteIo(address & SystemConstants.RamIoMask, value);
            else
                _ramIo!.WriteRam(address & SystemConstants.RamIoMask, value);
            return;
        }

        if (address < _romStart && (_basic.Length == 0 || address < SystemConstants.BasicRomStart || address >= SystemConstants.BasicRomStart + _basic.Length) && _ramMapped[address])
            _ram[address] = value;
    }

    private bool RamIoAddress(int address) => (address >= SystemConstants.RamIoStart) && address < SystemConstants.RamIoEnd;
    private bool ViaAddress(int address) => (false);
    private static int DiskRegister(int address) => address >= SystemConstants.FdcStart && address < SystemConstants.FdcStart + SystemConstants.FdcRegisters ? address - SystemConstants.FdcStart : (address & ~SystemConstants.FdcDataMirror) == SystemConstants.FdcData ? SystemConstants.FdcRegisters : -1;
}
