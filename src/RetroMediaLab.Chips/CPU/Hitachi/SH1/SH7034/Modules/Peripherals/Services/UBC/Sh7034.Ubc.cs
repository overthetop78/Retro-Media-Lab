using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private UserBreakController _ubc;
    private byte ReadUbcByte(uint offset)
    {
        // In sh7034.c the shift applies to the mask, so each BAR/BAMR byte read uses the low byte.
        return offset switch
        {
            <= 3 => unchecked((byte)_ubc.Bar),
            <= 7 => unchecked((byte)_ubc.Bamr),
            8 => (byte)(_ubc.Bbr >> 8),
            9 => unchecked((byte)_ubc.Bbr),
            _ => 0
        };
    }

    private void WriteUbcByte(uint offset, byte data)
    {
        int shift = (3 - (int)(offset & 3)) * 8;
        switch (offset)
        {
            case <= 3:
                _ubc.Bar = (_ubc.Bar & ~(0xFFu << shift)) | ((uint)data << shift);
                return;
            case <= 7:
                _ubc.Bamr = (_ubc.Bamr & ~(0xFFu << shift)) | ((uint)data << shift);
                return;
            case 8:
                _ubc.Bbr = (ushort)((_ubc.Bar & 0x00FF) | ((uint)data << 8));
                return;
            case 9:
                _ubc.Bbr = (ushort)((_ubc.Bar & 0xFF00) | data);
                return;
        }
    }

    private ushort ReadUbcWord(uint offset)
    {
        switch (offset)
        {
            case 0:
                return (ushort)(_ubc.Bar >> 16);
            case 2:
                return unchecked((ushort)_ubc.Bar);
            case 4:
                return (ushort)(_ubc.Bamr >> 16);
            case 6:
                return unchecked((ushort)_ubc.Bamr);
            case 8:
                return _ubc.Bbr;
        }

        Debug.Fail($"SH-1 UBC word read at offset 0x{offset:X}.");
        return 0;
    }

    private void WriteUbcWord(uint offset, ushort data)
    {
        switch (offset)
        {
            case 0:
                _ubc.Bar = (_ubc.Bar & 0xFFFF) | ((uint)data << 16);
                return;
            case 2:
                _ubc.Bar = (_ubc.Bar & 0xFFFF0000) | data;
                return;
            case 4:
                _ubc.Bamr = (_ubc.Bamr & 0xFFFF) | ((uint)data << 16);
                return;
            case 6:
                _ubc.Bamr = (_ubc.Bamr & 0xFFFF0000) | data;
                return;
            case 8:
                _ubc.Bbr = data;
                return;
        }

        Debug.Fail($"SH-1 UBC word write at offset 0x{offset:X}.");
    }

    private uint ReadUbcLong(uint offset)
    {
        switch (offset)
        {
            case 0:
                return _ubc.Bar;
            case 2 or 6:
                return 0;
            case 4:
                return _ubc.Bamr;
            case 8:
                return _ubc.Bar << 16;
        }

        Debug.Fail($"SH-1 UBC long read at offset 0x{offset:X}.");
        return 0;
    }

    private void WriteUbcLong(uint offset, uint data)
    {
        switch (offset)
        {
            case 0:
                _ubc.Bar = data;
                return;
            case 2 or 6:
                return;
            case 4:
                _ubc.Bamr = data;
                return;
            case 8:
                _ubc.Bbr = (ushort)(data >> 16);
                return;
        }

        Debug.Fail($"SH-1 UBC long write at offset 0x{offset:X}.");
    }
}
