using Master = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Turbo;

/// <summary>Décodage du bus du Master Turbo ; les adresses BBC remplacées restent déconnectées.</summary>
internal sealed partial class BbcMasterTurboBoard
{
    public byte[]? ReadNonvolatileMemory() => _masterClock.Export();
    public void WriteNonvolatileMemory(ReadOnlySpan<byte> bytes)
    {
        _masterClock.Import(bytes);
    }
    private bool TryReadMasterBus(ushort address, out byte value)
    {
        value = byte.MaxValue;
        if (address is >= Master.TubeStart and < Master.TubeEnd)
        {
            SynchronizeCoprocessor();
            value = _tube.HostRead(address);
            return true;
        }
        if (address is >= Master.AdcStart and < Master.AdcStart + Master.RegisterBlockBytes * 2) {
            // Preserve the converter's elapsed time before this bus transaction.
            _adc?.AdvanceTo(_ticks);
            value = _adc?.Read(address & (Master.RegisterBlockBytes - 1)) ?? byte.MaxValue;
            return true;
        }
        if (address is >= Master.DiskControl and < Master.DiskControl + Master.RegisterBlockBytes) return true;
        if (address is >= Master.DiskRegisters and < Master.DiskRegisters + Master.RegisterBlockBytes) { value = _disks.Read((ushort)(Master.BbcDriveRegisters | (address & (Master.RegisterBlockBytes - 1)))); return true; }
        if (address is >= Master.RomSelect and < Master.RomSelect + Master.RegisterBlockBytes) { value = _masterMemory.RomSelect; return true; }
        if (address is >= Master.AccessControl and < Master.AccessControl + Master.RegisterBlockBytes) { value = _masterMemory.AccessControl; return true; }
        if (address is >= Master.EconetStation and < Master.EconetStation + Master.RegisterBlockBytes) { value = _econet.ReadStation(); return true; }
        if (address is >= Master.EconetNmiEnable and < Master.EconetNmiEnable + Master.RegisterBlockBytes) { _econet.EnableNmi(); return true; }
        if (address is >= Master.LegacyDiskStart and < Master.LegacyDiskEnd || address is >= Master.LegacyAdcStart and < Master.LegacyAdcEnd) return true;
        return false;
    }
    private bool TryWriteMasterBus(ushort address, byte value)
    {
        if (address is >= Master.TubeStart and < Master.TubeEnd)
        {
            SynchronizeCoprocessor();
            _tube.HostWrite(address, value);
            // The very next cycle can raise the host interrupt. Return ownership
            // before running that cycle on the host thread.
            if (_tube.HostInterruptEnabled && _coprocessorWorker is not null)
                CloseCoprocessorWorker();
            return true;
        }
        if (address is >= Master.AdcStart and < Master.AdcStart + Master.RegisterBlockBytes * 2) {
            _adc?.AdvanceTo(_ticks);
            _adc?.Write(address & (Master.RegisterBlockBytes - 1), value);
            return true;
        }
        if (address is >= Master.DiskControl and < Master.DiskControl + Master.RegisterBlockBytes)
        {
            var control = (byte)((value & Master.MasterDriveMask) | ((value & Master.MasterDriveReset) != 0 ? Master.BbcDriveReset : 0) | ((value & Master.MasterDriveSide) != 0 ? Master.BbcDriveSide : 0) | ((value & Master.MasterDriveDensity) != 0 ? Master.BbcDriveDensity : 0));
            _disks.Write(Master.LegacyDiskStart, control); return true;
        }
        if (address is >= Master.DiskRegisters and < Master.DiskRegisters + Master.RegisterBlockBytes) { _disks.Write((ushort)(Master.BbcDriveRegisters | (address & (Master.RegisterBlockBytes - 1))), value); return true; }
        if (address is >= Master.RomSelect and < Master.AccessControl + Master.RegisterBlockBytes)
        {
            _masterMemory.Select(address, value);
            if (address < Master.AccessControl) _roms.Select(value);
            return true;
        }
        if (address is >= Master.EconetStation and < Master.EconetStation + Master.RegisterBlockBytes) { _econet.DisableNmi(); return true; }
        if (address is >= Master.EconetNmiEnable and < Master.EconetNmiEnable + Master.RegisterBlockBytes) return true;
        if (address is >= Master.LegacyDiskStart and < Master.LegacyDiskEnd || address is >= Master.LegacyAdcStart and < Master.LegacyAdcEnd || address is >= Master.UnusedUlaStart and < Master.RomSelect) return true;
        return false;
    }
}
