using RetroMediaLab.Chips.Video.Sega.VDP1;
using RetroMediaLab.Chips.Video.Sega.VDP2;
using RetroMediaLab.Chips.Controllers.Yamaha.SCU;
using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;
using MemoryHandlers = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts.Sh2MemoryHandlers;
using System.IO;
using RetroMediaLab.Chips.Audio.Yamaha.SCSP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH2;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

using RetroMediaLab.Chips.Controllers.Sega;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

public sealed partial class SaturnMemory
{
    public sealed record Peripherals(
        Smpc Smpc,
        ISaturnABusDevice Cs2,
        SaturnYgrBus? Ygr,
        MemoryHandlers SoundRam,
        MemoryHandlers Scsp,
        Vdp1 Vdp1,
        Vdp2 Vdp2,
        Scu Scu,
        Scsp? SoundChip = null,
        Action? SynchronizeSound = null);

}
