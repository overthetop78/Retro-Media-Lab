using System.Buffers.Binary;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public void SaveContext(Span<byte> data)
    {
        SynchronizePeripherals();
        if (data.Length != ContextSize) throw new ArgumentException(nameof(data)); data.Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(data, 0x70950001);
        Cpu.SaveContext(data.Slice(4, global::RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2<CpuBus>.ContextSize));
        int offset = 140;
        foreach (var bytes in new[] { _io, _cache, _valid, _lru }) { bytes.CopyTo(data[offset..]); offset += bytes.Length; }
        foreach (uint tag in _tags) { BinaryPrimitives.WriteUInt32LittleEndian(data[offset..], tag); offset += 4; }
        int[] words = [_ocra, _ocrb, _frtRemainder, _wdtRemainder, _dmaBudget, _externalLevel, _externalVector, Dreq[0] ? 1 : 0, Dreq[1] ? 1 : 0];
        foreach (int word in words) { BinaryPrimitives.WriteInt32LittleEndian(data[offset..], word); offset += 4; }
        BinaryPrimitives.WriteUInt64LittleEndian(data[offset..], Ticks); BinaryPrimitives.WriteUInt64LittleEndian(data[(offset + 8)..], _serialReady);
    }
}
