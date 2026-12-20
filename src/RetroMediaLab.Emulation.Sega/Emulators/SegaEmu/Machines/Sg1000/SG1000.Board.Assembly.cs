using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sg1000;
internal sealed partial class Sg1000Machine
{
    internal Sg1000Machine(MachineResources resources) : this(SystemHardware.Sg1000, resources with { UseDynamicCpuBlocks = false })
    {
    }

    private void InitializeMachineBus() => InitializeEightBitMapping(sg1000Console: true);
    private void ConfigureZ80Ports() => UseSg1000Ports();
    private Action<int> CreateFrameScheduler() => CreateEightBitFrameScheduler();
    private bool AcceptsHardware(byte hardware) => hardware == SystemHardware.Sg1000;
}
