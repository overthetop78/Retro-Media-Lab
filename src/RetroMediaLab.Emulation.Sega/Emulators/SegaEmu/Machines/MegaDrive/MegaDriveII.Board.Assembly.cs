using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;

internal sealed partial class MegaDriveIIMachine
{
    internal MegaDriveIIMachine(MachineResources resources) : this(SystemHardware.MegaDrive, resources) { }
    private void InitializeMachineBus() => InitializeSelectedMapping();
    private void ConfigureZ80Ports() => UsePowerBasePorts();
    private Action<int> CreateFrameScheduler() => Hardware == SystemHardware.PowerBaseConverter ? CreateEightBitFrameScheduler() : Hardware == SystemHardware.MegaCd ? CreateMegaCdFrameScheduler() : CreateMegaDriveFrameScheduler();
    private bool AcceptsHardware(byte hardware) => hardware is SystemHardware.MegaDrive or SystemHardware.PowerBaseConverter or SystemHardware.MegaCd;
    private void InitializeSelectedMapping()
    {
        if (Hardware == SystemHardware.PowerBaseConverter) InitializeEightBitMapping();
        else InitializeMegaDriveMapping();
    }
    private void InitializeSixteenBitDevices()
    {
        if (Hardware == SystemHardware.MegaCd) InitializeMegaCdDevices();
        else InitializeCartridgeDevices();
    }
}