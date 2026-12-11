
namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

public static partial class MapleMachine
{
    public static IMapleBus Bus { get; } = new ProtocolBus();

    private sealed class ProtocolBus : IMapleBus
    {
        private readonly uint[] LastKeys = new uint[MapleDevices.PortCount];

        public MapleDevice? ResolveDevice(uint bus, uint recipient, out uint port)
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

        public MapleDevice? GetMainDevice(uint bus) => MapleInterface.Devices[bus, 5];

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
