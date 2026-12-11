using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    private static T ReadMemoryNotMapped<T>(uint address) where T : unmanaged
    {
        Trace.TraceInformation($"[sh4]read{sizeof(T)} from {address:x8}, not mapped (default handler)");
        return default;
    }

    private static void WriteMemoryNotMapped<T>(uint address, T data) where T : unmanaged
    {
        Trace.TraceInformation($"[sh4]Write{sizeof(T)} to {address:x8} = {data:x}, not mapped (default handler)");
    }

    internal int RegisterHandler(
        Func<uint, byte>? read8, Func<uint, ushort>? read16, Func<uint, uint>? read32,
        Action<uint, byte>? write8, Action<uint, ushort>? write16, Action<uint, uint>? write32)
    {
        int id = (int)_lastRegisteredHandler++;
        Debug.Assert(id < HandlerCount);
        ReadHandlers8[id] = read8 ?? ReadMemoryNotMapped<byte>;
        ReadHandlers16[id] = read16 ?? ReadMemoryNotMapped<ushort>;
        ReadHandlers32[id] = read32 ?? ReadMemoryNotMapped<uint>;
        WriteHandlers8[id] = write8 ?? WriteMemoryNotMapped<byte>;
        WriteHandlers16[id] = write16 ?? WriteMemoryNotMapped<ushort>;
        WriteHandlers32[id] = write32 ?? WriteMemoryNotMapped<uint>;
        return id;
    }


}
