using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private static byte ReadTimerByte(in TimerChannel timer, uint offset)
    {
        switch (offset)
        {
            case 0:
                return timer.Tcr;
            case 1:
                return timer.Tior;
            case 2:
                return timer.Tier;
            case 3:
                return timer.Tsr;
            case 4:
                return (byte)(timer.Tcnt >> 8);
            case 5:
                return (byte)(timer.Tcnt & 0xFF);
            case 6:
                return (byte)(timer.Gra >> 8);
            case 7:
                return (byte)(timer.Gra & 0xFF);
            case 8:
                return (byte)(timer.Grb >> 8);
            case 9:
                return (byte)(timer.Grb & 0xFF);
            case 10:
                return (byte)(timer.Bra >> 8);
            case 11:
                return (byte)(timer.Bra & 0xFF);
            case 12:
                return (byte)(timer.Brb >> 8);
            case 13:
                return (byte)(timer.Brb & 0xFF);
        }

        Debug.Fail("Unknown SH-1 timer register.");
        return 0;
    }

    private static void WriteTimerByte(ref TimerChannel timer, uint offset, byte data)
    {
        switch (offset)
        {
            case 0:
                timer.Tcr = data;
                return;
            case 1:
                timer.Tior = data;
                return;
            case 2:
                timer.Tier = data;
                return;
            case 3:
                if ((data & 1) == 0)
                    timer.Tsr &= 0xFE;
                if ((data & 2) == 0)
                    timer.Tsr &= 0xFD;
                if ((data & 4) == 0)
                    timer.Tsr &= 0xFB;
                return;
            case 4:
                timer.Tcnt = (ushort)((timer.Tcnt & 0xFF) | (data << 8));
                return;
            case 5:
                timer.Tcnt = (ushort)((timer.Tcnt & 0xFF00) | data);
                return;
            case 6:
                timer.Gra = (ushort)((timer.Gra & 0xFF) | (data << 8));
                return;
            case 7:
                timer.Gra = (ushort)((timer.Gra & 0xFF00) | data);
                return;
            case 8:
                timer.Grb = (ushort)((timer.Grb & 0xFF) | (data << 8));
                return;
            case 9:
                timer.Grb = (ushort)((timer.Grb & 0xFF00) | data);
                return;
            case 10:
                timer.Bra = (ushort)((timer.Bra & 0xFF) | (data << 8));
                return;
            case 11:
                timer.Bra = (ushort)((timer.Bra & 0xFF00) | data);
                return;
            case 12:
                timer.Brb = (ushort)((timer.Brb & 0xFF) | (data << 8));
                return;
            case 13:
                timer.Brb = (ushort)((timer.Brb & 0xFF00) | data);
                return;
        }

        Debug.Fail("Unknown SH-1 timer register.");
    }

    internal byte ReadItuByte(uint address)
    {
        switch (address)
        {
            case 0x05FFFF00:
                return _itu.Tstr;
            case 0x05FFFF01:
                return _itu.Tsnc;
            case 0x05FFFF02:
                return _itu.Tmdr;
            case 0x05FFFF03:
                return _itu.Tfcr;
            case >= 0x05FFFF04 and <= 0x05FFFF0D:
                return ReadTimerByte(_itu.Channels[0], address - 0x05FFFF04);
            case >= 0x05FFFF0E and <= 0x05FFFF17:
                return ReadTimerByte(_itu.Channels[1], address - 0x05FFFF0E);
            case >= 0x05FFFF18 and <= 0x05FFFF21:
                return ReadTimerByte(_itu.Channels[2], address - 0x05FFFF18);
            case >= 0x05FFFF22 and <= 0x05FFFF2F:
                return ReadTimerByte(_itu.Channels[3], address - 0x05FFFF22);
            case 0x05FFFF30:
                return 0;
            case 0x05FFFF31:
                return _itu.Tocr;
            case >= 0x05FFFF32 and <= 0x05FFFF3F:
                return ReadTimerByte(_itu.Channels[4], address - 0x05FFFF32);
        }

        Debug.Fail("Address outside SH-1 ITU registers.");
        return 0;
    }

    internal void WriteItuByte(uint address, byte data)
    {
        switch (address)
        {
            case 0x05FFFF00:
                _itu.Tstr = data;
                return;
            case 0x05FFFF01:
                _itu.Tsnc = data;
                return;
            case 0x05FFFF02:
                _itu.Tmdr = data;
                return;
            case 0x05FFFF03:
                _itu.Tfcr = data;
                return;
            case >= 0x05FFFF04 and <= 0x05FFFF0D:
                WriteTimerByte(ref _itu.Channels[0], address - 0x05FFFF04, data);
                return;
            case >= 0x05FFFF0E and <= 0x05FFFF17:
                WriteTimerByte(ref _itu.Channels[1], address - 0x05FFFF0E, data);
                return;
            case >= 0x05FFFF18 and <= 0x05FFFF21:
                WriteTimerByte(ref _itu.Channels[2], address - 0x05FFFF18, data);
                return;
            case >= 0x05FFFF22 and <= 0x05FFFF2F:
                WriteTimerByte(ref _itu.Channels[3], address - 0x05FFFF22, data);
                return;
            case 0x05FFFF30:
                return;
            case 0x05FFFF31:
                _itu.Tocr = data;
                return;
            case >= 0x05FFFF32 and <= 0x05FFFF3F:
                WriteTimerByte(ref _itu.Channels[4], address - 0x05FFFF32, data);
                return;
        }

        Debug.Fail("Address outside SH-1 ITU registers.");
    }

    internal ushort ReadItuWord(uint address)
    {
        switch (address)
        {
            case >= 0x05FFFF00 and <= 0x05FFFF07:
            case >= 0x05FFFF0E and <= 0x05FFFF11:
            case >= 0x05FFFF18 and <= 0x05FFFF1B:
            case >= 0x05FFFF22 and <= 0x05FFFF25:
            case 0x05FFFF30:
            case >= 0x05FFFF32 and <= 0x05FFFF35:
                return 0;
            case 0x05FFFF08:
                return _itu.Channels[0].Tcnt;
            case 0x05FFFF0A:
                return _itu.Channels[0].Gra;
            case 0x05FFFF0C:
                return _itu.Channels[0].Grb;
            case 0x05FFFF12:
                return _itu.Channels[1].Tcnt;
            case 0x05FFFF14:
                return _itu.Channels[1].Gra;
            case 0x05FFFF16:
                return _itu.Channels[1].Grb;
            case 0x05FFFF1C:
                return _itu.Channels[2].Tcnt;
            case 0x05FFFF1E:
                return _itu.Channels[2].Gra;
            case 0x05FFFF20:
                return _itu.Channels[2].Grb;
            case 0x05FFFF26:
                return _itu.Channels[3].Tcnt;
            case 0x05FFFF28:
                return _itu.Channels[3].Gra;
            case 0x05FFFF2A:
                return _itu.Channels[3].Grb;
            case 0x05FFFF2C:
                return _itu.Channels[3].Bra;
            case 0x05FFFF2E:
                return _itu.Channels[3].Brb;
            case 0x05FFFF36:
                return _itu.Channels[4].Tcnt;
            case 0x05FFFF38:
                return _itu.Channels[4].Gra;
            case 0x05FFFF3A:
                return _itu.Channels[4].Grb;
            case 0x05FFFF3C:
                return _itu.Channels[4].Bra;
            case 0x05FFFF3E:
                return _itu.Channels[4].Brb;
        }

        Debug.Fail("Unknown SH-1 timer word register.");
        return 0;
    }

    internal void WriteItuWord(uint address, ushort data)
    {
        switch (address)
        {
            case >= 0x05FFFF00 and <= 0x05FFFF07:
            case >= 0x05FFFF0E and <= 0x05FFFF11:
            case >= 0x05FFFF18 and <= 0x05FFFF1B:
            case >= 0x05FFFF22 and <= 0x05FFFF25:
            case 0x05FFFF30:
            case >= 0x05FFFF32 and <= 0x05FFFF35:
                return;
            case 0x05FFFF08:
                _itu.Channels[0].Tcnt = data;
                return;
            case 0x05FFFF0A:
                _itu.Channels[0].Gra = data;
                return;
            case 0x05FFFF0C:
                _itu.Channels[0].Grb = data;
                return;
            case 0x05FFFF12:
                _itu.Channels[1].Tcnt = data;
                return;
            case 0x05FFFF14:
                _itu.Channels[1].Gra = data;
                return;
            case 0x05FFFF16:
                _itu.Channels[1].Grb = data;
                return;
            case 0x05FFFF1C:
                _itu.Channels[2].Tcnt = data;
                return;
            case 0x05FFFF1E:
                _itu.Channels[2].Gra = data;
                return;
            case 0x05FFFF20:
                _itu.Channels[2].Grb = data;
                return;
            case 0x05FFFF26:
                _itu.Channels[3].Tcnt = data;
                return;
            case 0x05FFFF28:
                _itu.Channels[3].Gra = data;
                return;
            case 0x05FFFF2A:
                _itu.Channels[3].Grb = data;
                return;
            case 0x05FFFF2C:
                _itu.Channels[3].Bra = data;
                return;
            case 0x05FFFF2E:
                _itu.Channels[3].Brb = data;
                return;
            case 0x05FFFF36:
                _itu.Channels[4].Tcnt = data;
                return;
            case 0x05FFFF38:
                _itu.Channels[4].Gra = data;
                return;
            case 0x05FFFF3A:
                _itu.Channels[4].Grb = data;
                return;
            case 0x05FFFF3C:
                _itu.Channels[4].Bra = data;
                return;
            case 0x05FFFF3E:
                _itu.Channels[4].Brb = data;
                return;
        }

        Debug.Fail("Unknown SH-1 timer word register.");
    }

    internal uint ReadItuLong(uint address)
    {
        switch (address)
        {
            case >= 0x05FFFF00 and <= 0x05FFFF07:
            case >= 0x05FFFF0E and <= 0x05FFFF11:
            case >= 0x05FFFF18 and <= 0x05FFFF1B:
            case >= 0x05FFFF22 and <= 0x05FFFF25:
            case 0x05FFFF30:
            case >= 0x05FFFF32 and <= 0x05FFFF35:
                return 0;
            case 0x05FFFF08:
                return ((uint)_itu.Channels[0].Tcnt << 16) | _itu.Channels[0].Gra;
            case 0x05FFFF0A:
                return ((uint)_itu.Channels[0].Gra << 16) | _itu.Channels[0].Grb;
            case 0x05FFFF0C:
                return 0;
            case 0x05FFFF12:
                return 0;
            case 0x05FFFF14:
                return ((uint)_itu.Channels[1].Gra << 16) | _itu.Channels[1].Grb;
            case 0x05FFFF16:
                return ((uint)_itu.Channels[1].Grb << 16);
            case 0x05FFFF1C:
                return ((uint)_itu.Channels[2].Tcnt << 16) | _itu.Channels[2].Gra;
            case 0x05FFFF1E:
                return ((uint)_itu.Channels[2].Gra << 16) | _itu.Channels[2].Grb;
            case 0x05FFFF20:
                return 0;
            case 0x05FFFF26:
                return 0;
            case 0x05FFFF28:
                return ((uint)_itu.Channels[3].Gra << 16) | _itu.Channels[3].Grb;
            case 0x05FFFF2A:
                return ((uint)_itu.Channels[3].Grb << 16) | _itu.Channels[3].Bra;
            case 0x05FFFF2C:
                return ((uint)_itu.Channels[3].Bra << 16) | _itu.Channels[3].Brb;
            case 0x05FFFF2E:
                return ((uint)_itu.Channels[3].Brb << 16);
            case 0x05FFFF36:
                return 0;
            case 0x05FFFF38:
                return ((uint)_itu.Channels[4].Gra << 16) | _itu.Channels[4].Grb;
            case 0x05FFFF3A:
                return ((uint)_itu.Channels[4].Grb << 16) | _itu.Channels[4].Bra;
            case 0x05FFFF3C:
                return ((uint)_itu.Channels[4].Bra << 16) | _itu.Channels[4].Brb;
            case 0x05FFFF3E:
                return ((uint)_itu.Channels[4].Brb << 16);
        }

        Debug.Fail("Unknown SH-1 timer long register.");
        return 0;
    }

    internal void WriteItuLong(uint address, uint data)
    {
        ushort high = (ushort)(data >> 16);
        switch (address)
        {
            case >= 0x05FFFF00 and <= 0x05FFFF07:
            case >= 0x05FFFF0E and <= 0x05FFFF11:
            case >= 0x05FFFF18 and <= 0x05FFFF1B:
            case >= 0x05FFFF22 and <= 0x05FFFF25:
            case 0x05FFFF30:
            case >= 0x05FFFF32 and <= 0x05FFFF35:
                return;
            case 0x05FFFF08:
                _itu.Channels[0].Tcnt = high;
                _itu.Channels[0].Gra = high;
                return;
            case 0x05FFFF0A:
                _itu.Channels[0].Gra = high;
                _itu.Channels[0].Grb = high;
                return;
            case 0x05FFFF0C:
                return;
            case 0x05FFFF12:
                return;
            case 0x05FFFF14:
                _itu.Channels[1].Gra = high;
                _itu.Channels[1].Grb = high;
                return;
            case 0x05FFFF16:
                _itu.Channels[1].Grb = high;
                return;
            case 0x05FFFF1C:
                _itu.Channels[2].Tcnt = high;
                _itu.Channels[2].Gra = high;
                return;
            case 0x05FFFF1E:
                _itu.Channels[2].Gra = high;
                _itu.Channels[2].Grb = high;
                return;
            case 0x05FFFF20:
                return;
            case 0x05FFFF26:
                return;
            case 0x05FFFF28:
                _itu.Channels[3].Gra = high;
                _itu.Channels[3].Grb = high;
                return;
            case 0x05FFFF2A:
                _itu.Channels[3].Grb = high;
                _itu.Channels[3].Bra = high;
                return;
            case 0x05FFFF2C:
                _itu.Channels[3].Bra = high;
                _itu.Channels[3].Brb = high;
                return;
            case 0x05FFFF2E:
                _itu.Channels[3].Brb = high;
                return;
            case 0x05FFFF36:
                return;
            case 0x05FFFF38:
                _itu.Channels[4].Gra = high;
                _itu.Channels[4].Grb = high;
                return;
            case 0x05FFFF3A:
                _itu.Channels[4].Grb = high;
                _itu.Channels[4].Bra = high;
                return;
            case 0x05FFFF3C:
                _itu.Channels[4].Bra = high;
                _itu.Channels[4].Brb = high;
                return;
            case 0x05FFFF3E:
                _itu.Channels[4].Brb = high;
                return;
        }

        Debug.Fail("Unknown SH-1 timer long register.");
    }
}
