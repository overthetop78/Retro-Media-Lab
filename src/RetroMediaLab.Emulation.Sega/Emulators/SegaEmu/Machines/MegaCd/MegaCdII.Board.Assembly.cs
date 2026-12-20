using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdIIMachine
{
    internal MegaCdIIMachine(MachineResources resources) : this(SystemHardware.MegaCd, Configure(resources)) { }
    private void InitializeMachineBus() => InitializeMegaDriveMapping();
    private void ConfigureZ80Ports() => UsePowerBasePorts();
    private Action<int> CreateFrameScheduler() => CreateMegaCdFrameScheduler();
    private bool AcceptsHardware(byte hardware) => hardware == SystemHardware.MegaCd;
    private static MachineResources Configure(MachineResources resources)
    {
        resources.Configuration.add_on = 1;
        resources.Configuration.CdDataControllerProfile = global::RetroMediaLab.Chips.Controllers.Sanyo.LC8951.Lc8951Profile.Lc89515;
        return resources;
    }
    private void InitializeSixteenBitDevices() => InitializeMegaCdDevices();
}