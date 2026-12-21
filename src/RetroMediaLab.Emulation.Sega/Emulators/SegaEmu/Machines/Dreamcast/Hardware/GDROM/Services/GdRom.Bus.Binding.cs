using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal sealed unsafe partial class GdRom
{
    internal GdRomMedia Media { get; }
    internal IGdRomBus Bus { get; }
    internal IHollyG1Device BusDevice { get; }

    internal GdRom(IGdRomBus bus)
    {
        ArgumentNullException.ThrowIfNull(bus);
        Bus = bus;
        Media = new GdRomMedia(this);
        Dma = new DmaBuffer(this);
        BusDevice = new BusBinding(this);
    }

    private sealed partial class BusBinding : IHollyG1Device
    {
        private readonly GdRom _drive;
        internal BusBinding(GdRom drive) => _drive = drive;
        public void Initialize() => _drive.RegInit();
        public void Reset(bool hard) => _drive.RegReset(hard);
        public void Terminate() => _drive.RegTerm();
        public uint ReadRegister(uint address, uint size) => _drive.ReadMem(address, size);
        public void WriteRegister(uint address, uint data, uint size) => _drive.WriteMem(address, data, size);
    }
}