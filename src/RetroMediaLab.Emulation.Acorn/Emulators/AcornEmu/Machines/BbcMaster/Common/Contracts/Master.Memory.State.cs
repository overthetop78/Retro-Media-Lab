namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Contracts;

internal sealed record MasterMemoryState(int Version, byte[] Shadow, byte[] Andy, byte[] Hazel,
    byte RomSelect, byte AccessControl);
