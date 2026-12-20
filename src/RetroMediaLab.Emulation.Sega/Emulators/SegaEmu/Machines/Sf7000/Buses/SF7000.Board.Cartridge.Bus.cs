using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services;
internal sealed partial class Sf7000Machine
{
    byte ISmsCartridgeBus.Hardware { get => system_hw; set => system_hw = value; }

    byte ISmsCartridgeBus.BootRomFlags { get => system_bios; set => system_bios = value; }

    byte ISmsCartridgeBus.Region { get => region_code; set => region_code = value; }

    byte ISmsCartridgeBus.LastZ80Fetch => _z80.LastFetch;

    ReadOnlyMemory<byte> ISmsCartridgeBus.IoRegisters => _input.IoRegisters;

    int ISmsCartridgeBus.LoadBios(int hardware) => LoadBios(hardware);
}
