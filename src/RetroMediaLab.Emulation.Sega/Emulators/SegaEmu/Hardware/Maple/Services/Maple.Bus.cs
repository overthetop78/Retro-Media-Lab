using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;






namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public sealed partial class MapleMachine
{
    public IMapleBus Bus { get; }


    private sealed class ProtocolBus : IMapleBus
    {
        private readonly MapleMachine _owner;
        internal ProtocolBus(MapleMachine owner) => _owner = owner;
        public uint GetAttachedDevices(uint bus)
        {
            Sh4Machine.Verify(_owner.Interface.Devices[bus, 5] is not null, "MapleDevices[bus][5] != nullptr");
            uint attached = 0;
            for (int port = 0; port < 5; port++)
            {
                MapleDevice? device = _owner.Interface.Devices[bus, port];
                if (device is not null && device.LinkStatus())
                    attached |= 1u << port;
            }
            return attached;
        }
        private readonly uint[] LastKeys = new uint[MapleBusConstants.PortCount];

        public IHollyMapleDevice? ResolveDevice(uint bus, uint recipient, out uint port)
        {
            port = 5;
            MapleDevice? device = _owner.Interface.Devices[bus, 5];
            if (device is not null && MapleConfiguration.GetPortCount(device.DeviceType) != 0)
            {
                port = MapleInterface.GetPort(recipient);
                if (port != 5)
                    device = _owner.Interface.Devices[bus, port];
            }

            return device;
        }

        public IHollyMapleDevice? GetMainDevice(uint bus) => _owner.Interface.Devices[bus, 5];

        public void PrepareTransfer()
        {
            _owner.RefreshInput?.Invoke(_owner.Configuration.InputState);
            if (_owner.Settings.Platform.IsNaomi)
            {
                for (int i = 0; i < _owner.Configuration.InputState.Length; i++)
                {
                    uint keys = _owner.Configuration.InputState[i].Keys;
                    if ((keys & (uint)DreamcastKey.ButtonInsertCard) == 0 && (LastKeys[i] & (uint)DreamcastKey.ButtonInsertCard) != 0)
                        _owner.Arcade.Require().InsertCard(i);
                    LastKeys[i] = keys;
                }
            }

        }

        public void Reset(bool hard) => _owner.Interface.Reset(hard);
        public void Terminate() => _owner.Interface.Term();
    }

}
