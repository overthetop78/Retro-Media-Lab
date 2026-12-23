namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed unsafe partial class DreamcastReios
{
    private const uint BiosSyscallSystem = 0x8c0000b0;
    private const uint BiosSyscallFont = 0x8c0000b4;
    private const uint BiosSyscallFlashRom = 0x8c0000b8;
    private const uint BiosSyscallGd = 0x8c0000bc;
    private const uint BiosSyscallGd2 = 0x8c0000c0;
    private const uint BiosSyscallMisc = 0x8c0000e0;
    private const uint BiosEntryPointGd2 = 0x8c0010f0;
    private const uint FontTableAddress = 0xa0100020;

    private const uint BootProgramOffset = 0x10000;
    internal const ushort Opcode = 0x085b;

    internal sealed partial class BootMetadata
    {
        internal const int Size = 256;
    }
}
