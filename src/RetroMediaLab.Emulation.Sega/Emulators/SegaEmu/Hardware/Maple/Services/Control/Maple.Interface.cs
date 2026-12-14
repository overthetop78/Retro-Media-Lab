using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static unsafe partial class MapleInterface
{
    internal static partial void Reset(bool hard);

    internal static partial void Term();

    internal static partial void ReconnectDevices();

    internal static partial void ReconnectDevice(int bus, int port);


    internal static partial void VBlank();

}

internal static unsafe partial class MapleInterface
{
    internal static readonly MapleDevice?[,] Devices = new MapleDevice?[MapleBusConstants.PortCount, 6];




    private static ulong _reconnectTime;


    internal static uint GetPort(uint address)
    {
        for (int i = 0; i < 6; i++)
            if (((1u << i) & address) != 0)
                return (uint)i;
        return 5;
    }


    internal static partial void VBlank()
    {
        if (MapleSettings.Platform.IsConsole)
            HandleReconnect();
    }


    internal static partial void Reset(bool hard) => _reconnectTime = 0;


    internal static partial void Term() => MapleConfiguration.DestroyDevices();


    internal static partial void ReconnectDevices()
    {
        MapleConfiguration.DestroyDevices();
        _reconnectTime = Sh4Machine.GetClockCycles() + Sh4Machine.MainClock / 10;
    }


    internal static partial void ReconnectDevice(int bus, int port)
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
        _reconnectTime = Sh4Machine.GetClockCycles() + Sh4Machine.MainClock / 10;
    }


    private static void HandleReconnect()
    {
        if (_reconnectTime != 0 && _reconnectTime <= Sh4Machine.GetClockCycles())
        {
            _reconnectTime = 0;
            MapleConfiguration.CreateDevices();
        }
    }

}
