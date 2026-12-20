using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdThirtyTwoXMachine
{
    internal MegaCdThirtyTwoXMachine(MachineResources resources) : this(SystemHardware.MegaCd, Configure(resources)) { }
    private void InitializeMachineBus() => InitializeMegaDriveMapping();
    private void ConfigureZ80Ports() => UsePowerBasePorts();
    private Action<int> CreateFrameScheduler() => CreateMegaCdFrameScheduler();
    private bool AcceptsHardware(byte hardware) => hardware == SystemHardware.MegaCd;
    private static MachineResources Configure(MachineResources resources)
    {
        resources.Configuration.add_on = 1;
        resources.Configuration.Enable32X = true;
        return resources;
    }
    private void InitializeSixteenBitDevices() => InitializeMegaCdDevices();
}