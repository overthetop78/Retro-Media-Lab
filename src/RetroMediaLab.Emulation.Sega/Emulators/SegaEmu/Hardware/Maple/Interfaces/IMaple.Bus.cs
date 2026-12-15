using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public interface IMapleBus : IHollyMapleBus
{
    uint GetAttachedDevices(uint bus);
}
