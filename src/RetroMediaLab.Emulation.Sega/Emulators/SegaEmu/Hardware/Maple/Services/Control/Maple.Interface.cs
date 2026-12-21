using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;






namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleInterface
{
    private readonly MapleMachine _owner;
    internal MapleInterface(MapleMachine owner) => _owner = owner;
    internal partial void Reset(bool hard);

    internal partial void Term();

    internal partial void ReconnectDevices();

    internal partial void ReconnectDevice(int bus, int port);


    internal partial void VBlank();

}

internal sealed unsafe partial class MapleInterface
{
    internal readonly MapleDevice?[,] Devices = new MapleDevice?[MapleBusConstants.PortCount, 6];




    private ulong _reconnectTime;


    internal static uint GetPort(uint address)
    {
        for (int i = 0; i < 6; i++)
            if (((1u << i) & address) != 0)
                return (uint)i;
        return 5;
    }


    internal partial void VBlank()
    {
        if (_owner.Settings.Platform.IsConsole)
            HandleReconnect();
    }


    internal partial void Reset(bool hard) => _reconnectTime = 0;


    internal partial void Term() => _owner.Configuration.DestroyDevices();


    internal partial void ReconnectDevices()
    {
        _owner.Configuration.DestroyDevices();
        _reconnectTime = _owner.Owner.Sh4.GetClockCycles() + Sh4Machine.MainClock / 10;
    }


    internal partial void ReconnectDevice(int bus, int port)
    {
        if (port == 5)
        {
            for (int i = 0; i <= 5; i++)
            {
                MapleDevice? device = Devices[bus, i];
                Devices[bus, i] = null;
                device?.Dispose();
            }
        }
        else
        {
            MapleDevice? device = Devices[bus, port];
            Devices[bus, port] = null;
            device?.Dispose();
        }
        _reconnectTime = _owner.Owner.Sh4.GetClockCycles() + Sh4Machine.MainClock / 10;
    }


    private void HandleReconnect()
    {
        if (_reconnectTime != 0 && _reconnectTime <= _owner.Owner.Sh4.GetClockCycles())
        {
            _reconnectTime = 0;
            _owner.Configuration.CreateDevices();
        }
    }

}
