using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MarkIII;
internal sealed partial class MarkIIIMachine
{
    internal MarkIIIMachine(MachineResources resources) : this(SystemHardware.MarkIII, resources)
    {
    }

    private void InitializeMachineBus() => InitializeEightBitMapping();
    private void ConfigureZ80Ports() => UseMarkIIIPorts();
    private Action<int> CreateFrameScheduler() => CreateEightBitFrameScheduler();
    private bool AcceptsHardware(byte hardware) => hardware == SystemHardware.MarkIII;
}
