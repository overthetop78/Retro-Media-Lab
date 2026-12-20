using ElectronConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Constants.ElectronConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Services;

internal sealed partial class ElectronMachine
{
    private bool _cpuPrepared;

    public void PrepareRead(ushort address) => PrepareCpuAccess(address, false, 0);
    public void PrepareWrite(ushort address, byte data) => PrepareCpuAccess(address, true, data);

    private void PrepareCpuAccess(ushort address, bool write, byte data)
    {
        _ula.BeginCpuCycle(address, write, data);
        _cpuPrepared = true;
    }

    private void EndCpuAccess()
    {
        _ula.EndCpuCycle();
        _cpuPrepared = false;
    }

    public byte Read(ushort address)
    {
        SynchronizeBus(address, false, 0);
        if (address < ElectronConstants.RamBytes) return _ula.CpuRamData;
        if (address >= ElectronConstants.UlaStart && address < ElectronConstants.IoEnd) return _ula.Read(address);
        if (address >= ElectronConstants.IoStart && address < ElectronConstants.UlaStart) return ElectronConstants.UnconnectedBus;
        if (address >= ElectronConstants.MosStart) return _mos[address - ElectronConstants.MosStart];
        return _ula.RomPage switch
        {
            ElectronConstants.KeyboardPage or ElectronConstants.KeyboardPageMirror => _keyboard.Read(address),
            ElectronConstants.BasicPage or ElectronConstants.BasicPageMirror => _basic[address - ElectronConstants.PagedRomStart],
            _ => ElectronConstants.UnconnectedBus
        };
    }

    public void Write(ushort address, byte value)
    {
        SynchronizeBus(address, true, value);
        if (address >= ElectronConstants.UlaStart && address < ElectronConstants.IoEnd) _ula.Write(address, value);
    }

    private void SynchronizeBus(ushort address, bool write, byte data)
    {
        // Direct board accesses have no preceding CPU Tick. Prepared CPU accesses already do.
        if (!_cpuPrepared) _ula.BeginCpuCycle(address, write, data);
        while (_ula.CpuWaiting) Tick();
        EndCpuAccess();
    }
}
