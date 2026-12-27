namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public static partial class Acb4000ErrorCheck
{
    private static partial class Crc32Msb
    {
        private const int BitsPerByte = 8;
        private const int HighByteShift = 24;
        private const uint HighBit = 0x80000000u;
    }
}
