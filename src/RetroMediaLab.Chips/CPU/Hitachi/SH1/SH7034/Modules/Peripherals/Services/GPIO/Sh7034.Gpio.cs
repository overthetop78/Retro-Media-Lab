using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private ushort _padr, _pbdr, _pcdr, _cascr;
    private PortFunctionController _pfc;
    private ref ushort PortRegister(uint offset)
    {
        switch (offset)
        {
            case 0x0:
                return ref _padr;
            case 0x2:
                return ref _pbdr;
            case 0x4:
                return ref _pfc.Paior;
            case 0x6:
                return ref _pfc.Pbior;
            case 0x8:
                return ref _pfc.Pacr1;
            case 0xA:
                return ref _pfc.Pacr2;
            case 0xC:
                return ref _pfc.Pbcr1;
            case 0xE:
                return ref _pfc.Pbcr2;
            case 0x10:
                return ref _pcdr;
        }

        throw new NotSupportedException($"SH-1 port register at offset 0x{offset:X}.");
    }

    private uint ReadPortLong(uint offset)
    {
        switch (offset)
        {
            case 0 or 2 or 4 or 6 or 8 or 0xA:
                return ((uint)PortRegister(offset) << 16) | PortRegister(offset + 2);
            case 0xC or 0xE:
                return 0;
            case 0x10:
                return (uint)_pcdr << 16;
        }

        Debug.Fail($"SH-1 port long read at offset 0x{offset:X}.");
        return 0;
    }

    private void WritePortLong(uint offset, uint data)
    {
        ushort high = (ushort)(data >> 16);
        ushort low = unchecked((ushort)data);
        switch (offset)
        {
            case 0:
                _padr = (ushort)((_padr & ~_pfc.Paior) | (high & _pfc.Paior));
                _pbdr = (ushort)((_pbdr & ~_pfc.Pbior) | (low & _pfc.Pbior));
                return;
            case 2 or 4 or 6 or 8 or 0xA or 0xC or 0xE:
                PortRegister(offset) = high;
                PortRegister(offset + 2) = low;
                return;
            case 0x10:
                _pcdr = high;
                return;
        }

        Debug.Fail($"SH-1 port long write at offset 0x{offset:X}.");
    }

    public void SetStart(bool state)
    {
        if (state)
            _pbdr &= 0xFFFB;
        else
            _pbdr |= 0x0004;
    }
}
