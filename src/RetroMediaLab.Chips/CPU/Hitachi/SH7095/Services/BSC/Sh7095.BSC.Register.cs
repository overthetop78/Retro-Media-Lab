using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool _refreshCompareRead;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsBscRegister(uint address) => address is >= 0xffffffe0 and <= 0xfffffff8 && (address & 3) == 0;

    private uint ReadBscRegister(uint address)
    {
        uint value = Io32((int)(address & 511));
        if (address == 0xfffffff0) _refreshCompareRead = (value & 0x80) != 0;
        return value;
    }

    private void WriteBscRegister(uint address, uint value)
    {
        // SH7095 manual 7.1.4: only a longword with upper half A55A writes BSC.
        if ((value >> 16) != 0xa55a) return;
        int offset = (int)(address & 511);
        uint data = value & 0xffff;
        switch (address)
        {
            case 0xffffffe0:
                data = (Io32(offset) & 0x8000) | (data & 0x1ff7);
                break;
            case 0xffffffe4: data &= 0x00fc; break;
            case 0xffffffe8: break;
            case 0xffffffec:
                data &= _busSlave == true ? 0xfef4u : 0xfefcu;
                break;
            case 0xfffffff0:
            {
                uint previous = Io32(offset);
                uint match = previous & 0x80;
                if (_refreshCompareRead && (data & 0x80) == 0)
                { match = 0; _refreshCompareRead = false; }
                uint next = match | (data & 0x78);
                // Divider phase on CKS change is an explicit emulation assumption, not confirmed on silicon.
                if (((previous ^ next) & 0x38) != 0) _refreshRemainder = 0;
                data = next;
                break;
            }
            default: data &= 0xff; break;
        }
        bool endianChanged = address == 0xffffffe0 && ((Io32(offset) ^ data) & 0x1000) != 0;
        SetIo32(offset, data);
        if (endianChanged)
        {
            _fetchMapVersion++;
            if (_executingCpu) Cpu.YieldExecution(); // Reacquire the native cache view after its endian policy changes.
        }
        UpdateInterrupt();
    }
}
