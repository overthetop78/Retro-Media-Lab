using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDeviceType;


namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleSettings
{
    private readonly MapleMachine _owner;
    internal MapleSettings(MapleMachine owner) => _owner = owner;
    internal void BindGraphicsPointingInput(HollyChip holly) => holly.GraphicsBindPointingInput(
        port => MainDevices[port] == MapleDeviceType.LightGun,
        port => (_owner.Configuration.InputState[port].AbsolutePosition.X,
            _owner.Configuration.InputState[port].AbsolutePosition.Y),
        () => Input.LightGunGame,
        () => Input.FourPlayerGames);
    internal Sh4MachinePlatform Platform => _owner.Owner.Sh4.Platform;

    internal (string Path, string GameId, string FileName) Content => _owner.Owner.Sh4.Content;

    internal InputSettings Input { get; } = new();

    internal byte[] EepromDigest { get; } = new byte[16];

    internal byte[] VmuDigest { get; } = new byte[16];

    internal Func<(bool Slave, int DrivingSimSlave)>? ReadArcadeSettings { get; set; }

    internal (bool Slave, int DrivingSimSlave) Naomi => ReadArcadeSettings?.Invoke() ?? default;


    internal sealed class InputSettings
    {
        internal bool LightGunGame { get; set; }
        internal bool KeyboardGame { get; set; }
        internal bool MouseGame { get; set; }
        internal bool FourPlayerGames { get; set; }
    }


    internal bool ActAsServer { get; set; }

    internal bool GgpoEnabled => _owner.Owner.Sh4.RollbackEnabled;

    internal int MultiboardSlaves { get; set; } = 1;

    internal const int ExpansionSlotCount = 5;

    internal MapleDeviceType[] MainDevices { get; } = [None, None, None, None];

    internal MapleDeviceType[,] ExpansionDevices { get; } =
    {
        { None, None, None, None, None },
        { None, None, None, None, None },
        { None, None, None, None, None },
        { None, None, None, None, None }
    };

}
