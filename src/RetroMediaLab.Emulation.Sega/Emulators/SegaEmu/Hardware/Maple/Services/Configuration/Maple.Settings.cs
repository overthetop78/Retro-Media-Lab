using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDeviceType;


namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleSettings
{
    internal static void BindGraphicsPointingInput(HollyChip holly) => holly.GraphicsBindPointingInput(
        static port => MainDevices[port] == MapleDeviceType.LightGun,
        static port => (MapleConfiguration.InputState[port].AbsolutePosition.X,
            MapleConfiguration.InputState[port].AbsolutePosition.Y),
        static () => Input.LightGunGame,
        static () => Input.FourPlayerGames);
    internal static Sh4MachinePlatform Platform => DreamcastBoard.Instance.Sh4.Platform;

    internal static (string Path, string GameId, string FileName) Content => DreamcastBoard.Instance.Sh4.Content;

    internal static InputSettings Input { get; } = new();

    internal static byte[] EepromDigest { get; } = new byte[16];

    internal static byte[] VmuDigest { get; } = new byte[16];

    internal static Func<(bool Slave, int DrivingSimSlave)>? ReadArcadeSettings { get; set; }

    internal static (bool Slave, int DrivingSimSlave) Naomi => ReadArcadeSettings?.Invoke() ?? default;


    internal sealed class InputSettings
    {
        internal bool LightGunGame { get; set; }
        internal bool KeyboardGame { get; set; }
        internal bool MouseGame { get; set; }
        internal bool FourPlayerGames { get; set; }
    }


    internal static bool ActAsServer { get; set; }

    internal static bool GgpoEnabled => DreamcastBoard.Instance.Sh4.RollbackEnabled;

    internal static int MultiboardSlaves { get; set; } = 1;

    internal const int ExpansionSlotCount = 5;

    internal static MapleDeviceType[] MainDevices { get; } = [None, None, None, None];

    internal static MapleDeviceType[,] ExpansionDevices { get; } =
    {
        { None, None, None, None, None },
        { None, None, None, None, None },
        { None, None, None, None, None },
        { None, None, None, None, None }
    };

}
