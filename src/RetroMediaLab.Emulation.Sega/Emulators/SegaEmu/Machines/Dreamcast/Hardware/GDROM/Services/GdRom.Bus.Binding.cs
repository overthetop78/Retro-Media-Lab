using RetroMediaLab.Chips.Controllers.Sega.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    internal static GdRomMedia Media { get; set; } = new();
    internal static IGdRomBus Bus { get; set; } = new DreamcastGdRomBus();
    internal static IHollyG1Device BusDevice { get; } = new BusBinding();

    private sealed partial class BusBinding : IHollyG1Device
    {
        public void Initialize() => RegInit();
        public void Reset(bool hard) => RegReset(hard);
        public void Terminate() => RegTerm();
        public uint ReadRegister(uint address, uint size) => ReadMem(address, size);
        public void WriteRegister(uint address, uint data, uint size) => WriteMem(address, data, size);

    }
}
