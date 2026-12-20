namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sc3000;
internal sealed partial class Sc3000Machine
{
    private const int AdditionalRamStart = 8192;
    private const int AdditionalRamSize = 65536 - AdditionalRamStart;
    private const int BasicCartridgeFlagOffset = sizeof(uint);
    private const int ContextHeaderSize = BasicCartridgeFlagOffset + sizeof(byte);
    private const uint ContextSignature = 0x53433301;
    private static ReadOnlySpan<byte> MachineStateSignature => "SC3000 000000001"u8;
}
