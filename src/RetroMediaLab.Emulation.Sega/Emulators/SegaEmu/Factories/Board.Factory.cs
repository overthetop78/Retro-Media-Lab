using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.GameGear;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MarkIII;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MasterSystem;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Pico;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sc3000;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Disk;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Ports;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Printer;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sg1000;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Factories;

internal static class BoardFactory
{
    internal static ISegaMachine Create(string model, MachineResources resources) => model switch
    {
        ModelConstants.Sg1000 => resources.Configuration.system switch
        {
            SystemHardware.Sg1000II => new Sg1000IIMachine(resources),
            SystemHardware.Sg1000IIExtendedRam => new Sg1000IIRamExpansionMachine(resources),
            _ => new Sg1000Machine(resources)
        },
        ModelConstants.Sc3000 => new Sc3000Machine(resources),
        ModelConstants.Sf7000 => new Sf7000Machine(resources),
        ModelConstants.MarkIII => new MarkIIIMachine(resources),
        ModelConstants.MasterSystem => new MasterSystemMachine(resources),
        ModelConstants.MasterSystemII => new MasterSystemIIMachine(resources),
        ModelConstants.GameGear => new GameGearMachine(resources),
        ModelConstants.MegaDrive => new MegaDriveMachine(resources),
        ModelConstants.MegaDriveII => new MegaDriveIIMachine(resources),
        ModelConstants.MegaCdThirtyTwoX => new MegaCdThirtyTwoXMachine(resources),
        ModelConstants.MegaCd => new MegaCdMachine(resources),
        ModelConstants.MegaCdSecond => new MegaCdIIMachine(resources),
        ModelConstants.Pico => new PicoMachine(resources),
        ModelConstants.ThirtyTwoX => new Machines.ThirtyTwoX.ThirtyTwoXMachine(resources),
        _ => throw new ArgumentOutOfRangeException(nameof(model), model, "Unsupported SegaEmu machine.")
    };
}
