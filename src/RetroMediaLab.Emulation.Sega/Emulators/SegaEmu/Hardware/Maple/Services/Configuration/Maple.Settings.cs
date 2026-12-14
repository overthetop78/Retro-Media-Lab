using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDeviceType;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleSettings
{
    static MapleSettings() => PvrMachineLink.BindPointingInput(
        static port => MainDevices[port] == MapleDeviceType.LightGun,
        static port => (MapleConfiguration.InputState[port].AbsolutePosition.X,
            MapleConfiguration.InputState[port].AbsolutePosition.Y),
        static () => Input.LightGunGame,
        static () => Input.FourPlayerGames);
    internal static Sh4MachinePlatform Platform => Sh4Machine.Platform;

    internal static (string Path, string GameId, string FileName) Content => Sh4Machine.Content;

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

    internal static bool GgpoEnabled => Sh4Machine.RollbackEnabled;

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
