using RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;

public sealed partial class SaturnYgrBus(
    Ygr019a chip,
    Func<uint, ushort> readMpegWord,
    Action<uint, ushort> writeMpegWord)
{
    internal Ygr019a Chip => chip;
}
