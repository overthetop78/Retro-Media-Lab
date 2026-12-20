using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX;

internal sealed partial class ThirtyTwoXMachine
{
    internal ThirtyTwoXMachine(MachineResources resources) : this(SystemHardware.MegaDrive, Enable(resources)) { }
    private void InitializeMachineBus() => InitializeMegaDriveMapping();
    private void ConfigureZ80Ports() => UsePowerBasePorts();
    private Action<int> CreateFrameScheduler() => Hardware == SystemHardware.MegaCd ? CreateMegaCdFrameScheduler() : CreateMegaDriveFrameScheduler();
    private bool AcceptsHardware(byte hardware) => hardware is SystemHardware.MegaDrive or SystemHardware.MegaCd;
    private static MachineResources Enable(MachineResources resources)
    {
        resources.Configuration.Enable32X = true;
        return resources;
    }
    private void InitializeSixteenBitDevices()
    {
        if (Hardware == SystemHardware.MegaCd) InitializeMegaCdDevices();
        else InitializeCartridgeDevices();
    }
}