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

    private void SetUbc16Raw(int offset, ushort value)
    {
        _io[offset] = (byte)(value >> 8);
        _io[offset + 1] = (byte)value;
    }

    private void SetUbc16(int offset, ushort value)
    {
        ushort old = ReadUbc16(offset);
        if (offset == C.UbBrcr)
        {
            // Flags are hardware-set and software-cleared (manual 6.2.7).
            value = (ushort)((value & ~C.UbcFlags | old & value & C.UbcFlags) & C.UbcDefined);
            if ((value & C.UbcFlags) == 0) _ubcPending = false;
        }
        if (offset is C.UbBbrA or C.UbBbrB) value &= 0xff;
        SetUbc16Raw(offset, value);
        if (offset is C.UbBbrA or C.UbBbrB or C.UbBrcr) RefreshUbcEnabled();
        if (old != value)
        {
            _ubcSequenceMatched = false;
            _ubcAfterInstruction = 0;
            Cpu.YieldExecution();
            Cpu.ClearCodeCache();
            _fetchMapVersion++;
            UpdateInterrupt();
        }
    }

    private void WriteUbc32(int offset, uint value)
    {
        if (offset is C.UbBbrA or C.UbBbrB or C.UbBrcr) { SetUbc16(offset, (ushort)(value >> 16)); return; }
        if (Io32(offset) == value) return;
        SetIo32(offset, value);
        _ubcSequenceMatched = false;
        Cpu.YieldExecution(); Cpu.ClearCodeCache(); _fetchMapVersion++;
    }

    // Byte access is prohibited by table 6.1. Retain the old raw read value without inventing a bus exception.
    private byte ReadUnsupportedUbcByte(int offset) => _io[offset];
}
