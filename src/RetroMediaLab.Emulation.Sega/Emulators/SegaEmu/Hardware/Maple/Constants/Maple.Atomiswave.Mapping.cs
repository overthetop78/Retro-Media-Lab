using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDeviceType;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.AtomiswaveKey;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleConfigMap
{

    internal static readonly uint[] AtomiswaveButtons = new uint[32]
    {
        (uint)Button2, (uint)Button1, (uint)Button0, (uint)Start,
        (uint)Up, (uint)Down, (uint)Left, (uint)Right,
        (uint)Button4, (uint)Button4, (uint)Button3, (uint)Coin,
        (uint)Service, (uint)Test, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0
    };


    internal static readonly uint[] AtomiswaveLightGunButtons = new uint[32]
    {
        (uint)Button1, (uint)Button0, (uint)Trigger, (uint)Start,
        (uint)Up, (uint)Down, (uint)Left, (uint)Right,
        (uint)Button4, (uint)Button3, (uint)Button2, (uint)Coin,
        (uint)Service, (uint)Test, 0, 0,
        (uint)Button0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0
    };

}
