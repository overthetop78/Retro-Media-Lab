using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    private const uint HandlerMax = 0x1F;
    private const int HandlerCount = (int)HandlerMax + 1;
    private static uint _lastRegisteredHandler;
    private static readonly Func<uint, byte>?[] ReadHandlers8 = new Func<uint, byte>?[HandlerCount];
    private static readonly Action<uint, byte>?[] WriteHandlers8 = new Action<uint, byte>?[HandlerCount];
    private static readonly Func<uint, ushort>?[] ReadHandlers16 = new Func<uint, ushort>?[HandlerCount];
    private static readonly Action<uint, ushort>?[] WriteHandlers16 = new Action<uint, ushort>?[HandlerCount];
    private static readonly Func<uint, uint>?[] ReadHandlers32 = new Func<uint, uint>?[HandlerCount];
    private static readonly Action<uint, uint>?[] WriteHandlers32 = new Action<uint, uint>?[HandlerCount];
    private static readonly nuint[] MemoryInformation = new nuint[0x100];

    internal static bool IsMappedHandler(uint address, int handler) =>
        MemoryInformation[address >> 24] == (nuint)handler;

}
