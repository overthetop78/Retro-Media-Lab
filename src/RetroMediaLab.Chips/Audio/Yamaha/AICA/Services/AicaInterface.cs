using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Memory;
using RetroMediaLab.Chips.CPU.ARM.ARMv3.ARM7;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast;
using RetroMediaLab.Chips.Dreamcast.Holly;
using static RetroMediaLab.Chips.Dreamcast.Holly.HollySystemBus;
using static RetroMediaLab.Chips.Dreamcast.Holly.HollyInterruptId;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaInterface
{
    internal static readonly RamRegion RamRegion = new();

    internal static byte* Ram
    {
        get
        {
            fixed (byte* ram = &RamRegion[0])
                return ram;
        }
    }

    private static uint _vreg;
    private static uint _armReset;

}
