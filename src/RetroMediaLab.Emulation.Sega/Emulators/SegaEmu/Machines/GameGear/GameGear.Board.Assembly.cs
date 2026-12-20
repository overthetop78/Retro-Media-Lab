using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.GameGear;
internal sealed partial class GameGearMachine
{
    internal GameGearMachine(MachineResources resources) : this(SystemHardware.GameGear, resources)
    {
    }

    private void InitializeMachineBus() => InitializeEightBitMapping();
    private void ConfigureZ80Ports() => UseGameGearPorts();
    private Action<int> CreateFrameScheduler() => CreateEightBitFrameScheduler();
    private bool AcceptsHardware(byte hardware) => hardware is SystemHardware.GameGear or SystemHardware.GameGearMasterSystem;
}
