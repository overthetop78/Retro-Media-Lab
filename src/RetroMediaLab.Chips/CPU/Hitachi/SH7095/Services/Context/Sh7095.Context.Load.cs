using System.Buffers.Binary;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public void LoadContext(ReadOnlySpan<byte> data)
    {
        if (!CanLoadContext(data)) throw new ArgumentException(nameof(data));
        ResetCodeTracking();
        Array.Clear(_codeVersions);
        _fetchMapVersion++;
        Cpu.LoadContext(data.Slice(4, global::RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2<CpuBus>.ContextSize)); int offset = 140;
        foreach (var bytes in new[] { _io, _cache, _valid, _lru }) { data.Slice(offset, bytes.Length).CopyTo(bytes); offset += bytes.Length; }
        for (int i = 0; i < _tags.Length; i++) { _tags[i] = BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]); offset += 4; }
        int[] words = new int[9]; for (int i = 0; i < words.Length; i++) { words[i] = BinaryPrimitives.ReadInt32LittleEndian(data[offset..]); offset += 4; }
        _ocra = (ushort)words[0]; _ocrb = (ushort)words[1]; _frtRemainder = words[2]; _wdtRemainder = words[3]; _dmaBudget = words[4];
        _externalLevel = words[5]; _externalVector = words[6]; _dreq[0] = words[7] != 0; _dreq[1] = words[8] != 0;
        Ticks = BinaryPrimitives.ReadUInt64LittleEndian(data[offset..]); _serialReady = BinaryPrimitives.ReadUInt64LittleEndian(data[(offset + 8)..]); _peripheralTicks = Ticks;
        _inDma = false; UpdateInterrupt(); SchedulePeripheralEvent(); Cpu.SynchronizeBusClock();
    }
}
