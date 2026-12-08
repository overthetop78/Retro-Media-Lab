using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private static bool IsUbcRegister16(uint address) => address switch
    {
        0xffffff40 or 0xffffff42 or 0xffffff44 or 0xffffff46 or 0xffffff48 or
        0xffffff60 or 0xffffff62 or 0xffffff64 or 0xffffff66 or 0xffffff68 or
        0xffffff70 or 0xffffff72 or 0xffffff74 or 0xffffff76 or 0xffffff78 => true,
        _ => false
    };

    private static bool IsUbcRegister32(uint address) => address >= 0xffffff40 && (int)(address & 511) is
        C.UbBarA or C.UbBamrA or C.UbBbrA or C.UbBarB or C.UbBamrB or C.UbBbrB or C.UbBdrB or C.UbBdmrB or C.UbBrcr;

    private ushort ReadUbc16(int offset) => (ushort)(_io[offset] << 8 | _io[offset + 1]);

    private void SetUbc16(int offset, ushort value)
    {
        _io[offset] = (byte)(value >> 8);
        _io[offset + 1] = (byte)value;
    }

    // Byte access is prohibited by table 6.1. Retain the old raw read value without inventing a bus exception.
    private byte ReadUnsupportedUbcByte(int offset) => _io[offset];
}
