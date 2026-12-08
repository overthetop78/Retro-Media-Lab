using System.Buffers.Binary;
using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void WriteDataArray16(uint address, ushort value)
    {
        int offset = (int)(address & 4094), line = offset >> 4;
        var bytes = _cache.AsSpan(offset, 2);
        if (BinaryPrimitives.ReadUInt16BigEndian(bytes) == value) return;
        BinaryPrimitives.WriteUInt16BigEndian(bytes, value); _codeVersions[line]++;
        if ((_compiledCacheWords[line] & (1 << ((offset & 15) >> 1))) != 0) _codeEpochCounter++;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void WriteDataArray32(uint address, uint value)
    {
        int offset = (int)(address & 4092), line = offset >> 4;
        var bytes = _cache.AsSpan(offset, 4);
        uint changed = BinaryPrimitives.ReadUInt32BigEndian(bytes) ^ value;
        if (changed == 0) return;
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value); _codeVersions[line]++;
        int mask = ((changed & 0xffff0000u) != 0 ? 1 : 0) | ((changed & 0xffffu) != 0 ? 2 : 0);
        if ((_compiledCacheWords[line] & (mask << ((offset & 15) >> 1))) != 0) _codeEpochCounter++;
    }
}
