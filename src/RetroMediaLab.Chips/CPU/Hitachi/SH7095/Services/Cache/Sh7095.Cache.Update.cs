namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool IsLittleEndianCacheAddress(uint address) => (address & 0x06000000) == 0x04000000 && (Io32(0x1e0) & 0x1000) != 0;
    private void UpdateCached(uint address, byte value)
    {
        int line = FindLine(address);
        if (line < 0) return;
        TouchCacheLine(line);
        int offset = (line << 4) + (int)(address & 15);
        if (_physicalBus is not null && IsLittleEndianCacheAddress(address)) offset ^= 3;
        if (_cache[offset] == value) return;
        _cache[offset] = value;
        _codeVersions[line]++;
        if ((_compiledCacheWords[line] & (1 << ((offset >> 1) & 7))) != 0)
            _codeEpochCounter++;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void UpdateCached16(uint address, ushort value)
    {
        int line = FindLine(address);
        if (line < 0) return;
        TouchCacheLine(line);
        int offset = (line << 4) + (int)(address & 15);
        if (_physicalBus is not null && IsLittleEndianCacheAddress(address)) offset ^= 2;
        var bytes = _cache.AsSpan(offset, 2);
        ushort previous = System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(bytes);
        if (previous == value) return;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16BigEndian(bytes, value);
        _codeVersions[line]++;
        int word = (offset & 15) >> 1;
        if ((_compiledCacheWords[line] & (1 << word)) != 0) _codeEpochCounter++;
    }

    private void UpdateCached32(uint address, uint value)
    {
        int line = FindLine(address);
        if (line < 0) return;
        TouchCacheLine(line);
        int offset = (line << 4) + (int)(address & 15);
        var bytes = _cache.AsSpan(offset, 4);
        uint previous = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes);
        uint changed = previous ^ value;
        if (changed == 0) return;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        _codeVersions[line]++;
        int word = (offset & 15) >> 1, mask = 0;
        if ((changed & 0xffff0000u) != 0) mask |= 1 << word;
        if ((changed & 0x0000ffffu) != 0) mask |= 1 << (word + 1);
        if ((_compiledCacheWords[line] & mask) != 0) _codeEpochCounter++;
    }
}
