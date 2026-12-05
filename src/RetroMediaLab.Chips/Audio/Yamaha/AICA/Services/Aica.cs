using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.ARM.ARMv3.ARM7;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast.Holly;
using static RetroMediaLab.Chips.Audio.Yamaha.AICA.AicaMemory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class Aica
{
    internal static readonly Queue<byte> MidiSendBuffer = new();

    internal static readonly AicaTimer[] Timers = [new(), new(), new()];

}

internal static partial class AicaInterface
{
    internal static void TimeStep() => Aica.TimeStep();
}
