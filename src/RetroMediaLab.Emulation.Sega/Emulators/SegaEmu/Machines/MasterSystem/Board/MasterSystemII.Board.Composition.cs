using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MasterSystem;
internal sealed partial class MasterSystemIIMachine
{
    private MasterSystemIIMachine(byte hardware, MachineResources resources) : this(hardware, resources.Configuration, resources.Framebuffer, resources.Width, resources.Height, resources.Pitch, resources.SampleRate, resources.OpenFile, resources.LoadFirmware, resources.Cancellation, resources.UseDynamicCpuBlocks, resources.UseNative68000Blocks)
    {
    }
}
