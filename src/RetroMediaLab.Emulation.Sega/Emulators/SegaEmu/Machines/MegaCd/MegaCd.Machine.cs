using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards;
using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed class MegaCdMachine : SegaBoard
{
    internal MegaCdMachine(MachineResources resources, bool enable32X = false, Lc8951Profile? dataControllerProfile = null)
        : base(SystemHardware.MegaCd, Configure(resources, enable32X, dataControllerProfile)) { }

    private static MachineResources Configure(MachineResources resources, bool enable32X, Lc8951Profile? dataControllerProfile)
    {
        resources.Configuration.Enable32X |= enable32X;
        resources.Configuration.add_on = 1;
        if (dataControllerProfile.HasValue) resources.Configuration.CdDataControllerProfile = dataControllerProfile.Value;
        return resources;
    }

    protected override void InitializeMachineBus() => InitializeMegaDriveMapping();
    protected override void InitializeSixteenBitDevices() => InitializeMegaCdDevices();
    protected override void ConfigureZ80Ports() => UsePowerBasePorts();
    protected override Action<int> CreateFrameScheduler() => CreateMegaCdFrameScheduler();
    protected override bool AcceptsHardware(byte hardware) => hardware == SystemHardware.MegaCd;
}
