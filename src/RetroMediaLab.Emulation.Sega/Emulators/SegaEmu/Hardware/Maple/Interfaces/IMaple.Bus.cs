using RetroMediaLab.Chips.Controllers.Sega.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public interface IMapleBus : IHollyMapleBus
{
    uint GetAttachedDevices(uint bus);
}
