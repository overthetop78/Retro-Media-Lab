namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    internal const int DspAddressMask = 0x0fff;
    private const byte DspByteAccess = 1;
    private const byte DspSplitWordAccess = 2;
    private const byte DspWordAccess = 3;
    private const byte DspReadOnlyWordAccess = 4;
    private const byte DspReadOnlyByteAccess = 5;
    private const byte DspReadOnlySplitWordAccess = 6;
    private const ushort DspPreservedHighByteMask = 0xff00;
    private const byte DspMemoryInterruptDisabledMask = 0x40;
    private const int DspByteShift = 8;
    private const int DspRateSequenceHighAddress = 0x209;
    private static readonly byte[] DspAccessMethods = CreateDspAccessMethods();
    private static byte[] CreateDspAccessMethods()
    {
        var methods = new byte[DspAccessCodeCount];
        ReadOnlySpan<int> bytes = [0x2e4, 0x2e5, 0x2db, 0x218, 0x2dc, 0x219, 0x22c, 0x21c, 0x2d9, 0x290, 0x2da, 0x291, 0x247, 0x089, 0x38a, 0x370, 0x371, 0x270, 0x271, 0x10d, 0x21f, 0x21e, 0x0b3, 0x28e, 0x28b, 0x2e3, 0x101, 0x0e6, 0x100, 0x133, 0x3a5, 0x13f, 0x32c, 0x701, 0x702, 0x105, 0x0e2, 0x605, 0x604, 0x301, 0x302, 0x303, 0x304, 0x305, 0x306, 0x307, 0x308, 0x309, 0x30b, 0x30c, 0x30d, 0x30e, 0x30f, 0x312, 0x313, 0x314, 0x31c];
        foreach (int address in bytes)
            methods[address] = DspByteAccess;
        ReadOnlySpan<int> splitWords = [0x2c0, 0x2c2, 0x2c4, 0x2c6, 0x2c8, 0x29b, 0x29d, 0x21a, 0x3da, 0x280, 0x282, 0x284, 0x286, 0x245, 0x243, 0x241, 0x27c, 0x202, 0x228, 0x22a, 0x134, 0x136, 0x138, 0x288, 0x382];
        foreach (int address in splitWords)
        {
            methods[address] = DspSplitWordAccess;
            methods[address + 1] = DspByteAccess;
        }

        methods[0x204] = DspReadOnlySplitWordAccess;
        methods[0x205] = DspReadOnlyByteAccess;
        methods[0x206] = DspReadOnlySplitWordAccess;
        methods[0x207] = DspReadOnlyByteAccess;
        ReadOnlySpan<int> words = [0xb57, 0xb46, 0xa29, 0xe96, 0xc96, 0xd96, 0xf96, 0xe95, 0xc94, 0xe94, 0xd95, 0xc95, 0xe87, 0xf21];
        foreach (int address in words)
            methods[address] = DspWordAccess;
        for (int address = 0xaa0; address <= 0xab6; address++)
            methods[address] = DspWordAccess;
        for (int address = 0xba0; address <= 0xbb6; address++)
            methods[address] = DspWordAccess;
        for (int address = 0xab8; address <= 0xaba; address++)
            methods[address] = DspWordAccess;
        for (int address = 0xbb8; address <= 0xbba; address++)
            methods[address] = DspWordAccess;
        ReadOnlySpan<int> diagnostics = [0x208, 0x20a, 0x852, 0xb52, 0xa00, 0x239, 0x811, 0x20c, 0x80e, 0x80d, 0xb44];
        foreach (int address in diagnostics)
            methods[address] = DspReadOnlyWordAccess;
        methods[0x209] = DspReadOnlyByteAccess;
        return methods;
    }
}
