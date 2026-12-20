using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private InterruptController _intc;
    internal ushort Iprc => _intc.Iprc;
    public ushort Iprb => _intc.Iprb;
    internal ushort Iprd => _intc.Iprd;

    internal void InitializeIntc()
    {
        _intc.Ipra = 0;
        _intc.Iprb = 0;
        _intc.Iprc = 0;
        _intc.Iprd = 0;
        _intc.Ipre = 0;
    }

    internal byte ReadIntcByte(uint address)
    {
        switch (address)
        {
            case 0x05FFFF84:
                return (byte)(_intc.Ipra >> 8);
            case 0x05FFFF85:
                return (byte)(_intc.Ipra & 0xFF);
            case 0x05FFFF86:
                return (byte)(_intc.Iprb >> 8);
            case 0x05FFFF87:
                return (byte)(_intc.Iprb & 0xFF);
            case 0x05FFFF88:
                return (byte)(_intc.Iprc >> 8);
            case 0x05FFFF89:
                return (byte)(_intc.Iprc & 0xFF);
            case 0x05FFFF8A:
                return (byte)(_intc.Iprd >> 8);
            case 0x05FFFF8B:
                return (byte)(_intc.Iprd & 0xFF);
            case 0x05FFFF8C:
                return (byte)(_intc.Ipre >> 8);
            case 0x05FFFF8D:
                return (byte)(_intc.Ipre & 0xFF);
            case 0x05FFFF8E:
                return (byte)(_intc.Icr >> 8);
            case 0x05FFFF8F:
                return (byte)(_intc.Icr & 0xFF);
        }

        Debug.Fail("Unknown SH-1 interrupt byte register.");
        return 0;
    }

    internal void WriteIntcByte(uint address, byte data)
    {
        switch (address)
        {
            case >= 0x05FFFF80 and <= 0x05FFFF83:
                return;
            case 0x05FFFF84:
                _intc.Ipra = (ushort)((_intc.Ipra & 0xFF) | (data << 8));
                return;
            case 0x05FFFF85:
                _intc.Ipra = (ushort)((_intc.Ipra & 0xFF00) | data);
                return;
            case 0x05FFFF86:
                _intc.Iprb = (ushort)((_intc.Iprb & 0xFF) | (data << 8));
                return;
            case 0x05FFFF87:
                _intc.Iprb = (ushort)((_intc.Iprb & 0xFF00) | data);
                return;
            case 0x05FFFF88:
                _intc.Iprc = (ushort)((_intc.Iprc & 0xFF) | (data << 8));
                return;
            case 0x05FFFF89:
                _intc.Iprc = (ushort)((_intc.Iprc & 0xFF00) | data);
                return;
            case 0x05FFFF8A:
                _intc.Iprd = (ushort)((_intc.Iprd & 0xFF) | (data << 8));
                return;
            case 0x05FFFF8B:
                _intc.Iprd = (ushort)((_intc.Iprd & 0xFF00) | data);
                return;
            case 0x05FFFF8C:
                _intc.Ipre = (ushort)((_intc.Ipre & 0xFF) | (data << 8));
                return;
            case 0x05FFFF8D:
                _intc.Ipre = (ushort)((_intc.Ipre & 0xFF00) | data);
                return;
            case 0x05FFFF8E:
                _intc.Icr = (ushort)((_intc.Icr & 0xFF) | (data << 8));
                return;
            case 0x05FFFF8F:
                _intc.Icr = (ushort)((_intc.Icr & 0xFF00) | data);
                return;
        }

        Debug.Fail("Unknown SH-1 interrupt byte register.");
    }

    internal ushort ReadIntcWord(uint address)
    {
        switch (address)
        {
            case 0x05FFFF80:
            case 0x05FFFF82:
                return 0;
            case 0x05FFFF84:
                return _intc.Ipra;
            case 0x05FFFF86:
                return _intc.Iprb;
            case 0x05FFFF88:
                return _intc.Iprc;
            case 0x05FFFF8A:
                return _intc.Iprd;
            case 0x05FFFF8C:
                return _intc.Ipre;
            case 0x05FFFF8E:
                return _intc.Icr;
        }

        Debug.Fail("Unknown SH-1 interrupt word register.");
        return 0;
    }

    internal void WriteIntcWord(uint address, ushort data)
    {
        switch (address)
        {
            case 0x05FFFF80:
            case 0x05FFFF82:
                return;
            case 0x05FFFF84:
                _intc.Ipra = data;
                return;
            case 0x05FFFF86:
                _intc.Iprb = data;
                return;
            case 0x05FFFF88:
                _intc.Iprc = data;
                return;
            case 0x05FFFF8A:
                _intc.Iprd = data;
                return;
            case 0x05FFFF8C:
                _intc.Ipre = data;
                return;
            case 0x05FFFF8E:
                _intc.Icr = data;
                return;
        }

        Debug.Fail("Unknown SH-1 interrupt word register.");
    }

    internal uint ReadIntcLong(uint address)
    {
        switch (address)
        {
            case 0x05FFFF80:
            case 0x05FFFF82:
                return 0;
            case 0x05FFFF84:
                return ((uint)_intc.Ipra << 16) | _intc.Iprb;
            case 0x05FFFF86:
                return ((uint)_intc.Iprb << 16) | _intc.Iprc;
            case 0x05FFFF88:
                return ((uint)_intc.Iprc << 16) | _intc.Iprd;
            case 0x05FFFF8A:
                return ((uint)_intc.Iprd << 16) | _intc.Ipre;
            case 0x05FFFF8C:
                return ((uint)_intc.Ipre << 16) | _intc.Icr;
            case 0x05FFFF8E:
                return ((uint)_intc.Icr << 16);
        }

        Debug.Fail("Unknown SH-1 interrupt long register.");
        return 0;
    }

    internal void WriteIntcLong(uint address, uint data)
    {
        switch (address)
        {
            case 0x05FFFF80:
            case 0x05FFFF82:
                return;
            case 0x05FFFF84:
                _intc.Ipra = (ushort)(data >> 16);
                _intc.Iprb = (ushort)(data & 0xFFFF);
                return;
            case 0x05FFFF86:
                _intc.Iprb = (ushort)(data >> 16);
                _intc.Iprc = (ushort)(data & 0xFFFF);
                return;
            case 0x05FFFF88:
                _intc.Iprc = (ushort)(data >> 16);
                _intc.Iprd = (ushort)(data & 0xFFFF);
                return;
            case 0x05FFFF8A:
                _intc.Iprd = (ushort)(data >> 16);
                _intc.Ipre = (ushort)(data & 0xFFFF);
                return;
            case 0x05FFFF8C:
                _intc.Ipre = (ushort)(data >> 16);
                _intc.Icr = (ushort)(data & 0xFFFF);
                return;
            case 0x05FFFF8E:
                _intc.Icr = (ushort)(data >> 16);
                return;
        }

        Debug.Fail("Unknown SH-1 interrupt long register.");
    }
}
