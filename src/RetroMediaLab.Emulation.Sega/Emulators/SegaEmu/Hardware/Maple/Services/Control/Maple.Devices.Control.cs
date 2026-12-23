using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDeviceType;





namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleConfiguration
{

    private void Create(MapleDeviceType type, uint bus, uint port, int playerNumber = -1)
    {
        if (_owner.Interface.Devices[bus, port] is not null)
            return;
        bool physicalStorage = _owner.Links.GetMapleLink(bus, port)?.StorageEnabled ?? false;
        var device = MapleDevices.Create(_owner, type, physicalStorage);
        if (device is not null)
        {
            device.BindMachine(_owner);
            bool attached = false;
            try
            {
                if (device is DreamcastMapleVmu vmu) _owner.Audio.Attach(vmu);
                device.Bus = _owner.Bus;
                device.Setup(bus, port, playerNumber);
                _owner.Interface.Devices[bus, port] = device;
                attached = true;
            }
            finally
            {
                if (!attached) device.Dispose();
            }
        }
    }


    internal void CreateDevices()
    {
        _owner.Settings.Input.LightGunGame = false;
        _owner.Settings.Input.KeyboardGame = false;
        _owner.Settings.Input.MouseGame = false;
        _owner.Settings.Input.FourPlayerGames = false;
        switch (_owner.Settings.Platform.System)
        {
            case Sh4PlatformSystem.Dreamcast:
                CreateDreamcastDevices();
                break;
            case Sh4PlatformSystem.Naomi:
            case Sh4PlatformSystem.Naomi2:
                CreateNaomiDevices();
                break;
            case Sh4PlatformSystem.Atomiswave:
                CreateAtomiswaveDevices();
                break;
            case Sh4PlatformSystem.SystemSp:
                if (_owner.Settings.Content.GameId == "INW PUPPY 2008 VER1.001")
                    _owner.Settings.Input.LightGunGame = true;
                return;
            default:
                Sh4Machine.Die("Unknown system");
                break;
        }
        VmuDigest();
    }


    internal void DestroyDevices(bool full = true)
    {
        List<Exception>? failures = null;
        for (int bus = 0; bus < MapleBusConstants.PortCount; bus++)
        for (int port = 0; port <= 5; port++)
        {
            if (_owner.Interface.Devices[bus, port] is { } device && (full || device.DeviceType != NaomiJamma))
            {
                _owner.Interface.Devices[bus, port] = null;
                try
                {
                    device.Dispose();
                }
                catch (Exception error)
                {
                    (failures ??= []).Add(error);
                }
            }
        }
        if (failures is not null)
            throw new AggregateException("Maple peripheral cleanup failed.", failures);
    }

}
