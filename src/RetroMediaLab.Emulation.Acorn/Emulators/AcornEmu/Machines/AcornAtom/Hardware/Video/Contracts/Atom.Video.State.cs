using RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Contracts;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Hardware.Video.Contracts;
internal sealed record AtomVideoState(byte[] Chip, byte[] Drawing, byte[] Completed, Mc6847Mode Controls);
