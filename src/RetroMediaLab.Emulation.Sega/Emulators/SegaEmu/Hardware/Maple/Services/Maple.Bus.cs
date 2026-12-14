using RetroMediaLab.Chips.Controllers.Sega.Holly;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public static partial class MapleMachine
{
    public static IMapleBus Bus { get; } = new ProtocolBus();


    private sealed class ProtocolBus : IMapleBus
    {
        public uint GetAttachedDevices(uint bus)
        {
            Sh4Machine.Verify(MapleInterface.Devices[bus, 5] is not null, "MapleDevices[bus][5] != nullptr");
            uint attached = 0;
            for (int port = 0; port < 5; port++)
            {
                MapleDevice? device = MapleInterface.Devices[bus, port];
                if (device is not null && device.LinkStatus())
                    attached |= 1u << port;
            }
            return attached;
        }
        private readonly uint[] LastKeys = new uint[MapleBusConstants.PortCount];

        public IHollyMapleDevice? ResolveDevice(uint bus, uint recipient, out uint port)
        {
            port = 5;
            MapleDevice? device = MapleInterface.Devices[bus, 5];
            if (device is not null && MapleConfiguration.GetPortCount(device.DeviceType) != 0)
            {
                port = MapleInterface.GetPort(recipient);
                if (port != 5)
                    device = MapleInterface.Devices[bus, port];
            }

            return device;
        }

        public IHollyMapleDevice? GetMainDevice(uint bus) => MapleInterface.Devices[bus, 5];

        public void PrepareTransfer()
        {
            MapleMachine.RefreshInput?.Invoke(MapleConfiguration.InputState);
            if (MapleSettings.Platform.IsNaomi)
            {
                for (int i = 0; i < MapleConfiguration.InputState.Length; i++)
                {
                    uint keys = MapleConfiguration.InputState[i].Keys;
                    if ((keys & (uint)DreamcastKey.ButtonInsertCard) == 0 && (LastKeys[i] & (uint)DreamcastKey.ButtonInsertCard) != 0)
                        MapleArcadeDevices.Require().InsertCard(i);
                    LastKeys[i] = keys;
                }
            }

        }

        public void Reset(bool hard) => MapleInterface.Reset(hard);
        public void Terminate() => MapleInterface.Term();
    }

}
