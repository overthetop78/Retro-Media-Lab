using RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Contracts;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Contracts;

internal sealed record MasterClockState(int Version, Hd146818State Clock,
    byte PortA, byte PortB, byte Latch, bool Enabled);
