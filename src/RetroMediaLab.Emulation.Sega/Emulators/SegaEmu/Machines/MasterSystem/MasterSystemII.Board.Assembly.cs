using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MasterSystem;
internal sealed partial class MasterSystemIIMachine
{
    internal MasterSystemIIMachine(MachineResources resources) : this(SystemHardware.MasterSystemII, resources)
    {
    }

    private void InitializeMachineBus() => InitializeEightBitMapping();
    private void ConfigureZ80Ports() => UseMasterSystemPorts();
    private Action<int> CreateFrameScheduler() => CreateEightBitFrameScheduler();
    private bool AcceptsHardware(byte hardware) => hardware == SystemHardware.MasterSystemII;
}
