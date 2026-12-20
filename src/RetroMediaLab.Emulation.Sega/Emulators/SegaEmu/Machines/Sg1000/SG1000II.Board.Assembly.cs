using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sg1000;
internal sealed partial class Sg1000IIMachine
{
    internal Sg1000IIMachine(MachineResources resources) : this(SystemHardware.Sg1000II, resources with { UseDynamicCpuBlocks = false })
    {
    }

    private void InitializeMachineBus() => InitializeEightBitMapping(sg1000Console: true);
    private void ConfigureZ80Ports() => UseSg1000Ports();
    private Action<int> CreateFrameScheduler() => CreateEightBitFrameScheduler();
    private bool AcceptsHardware(byte hardware) => hardware == SystemHardware.Sg1000II;
}
