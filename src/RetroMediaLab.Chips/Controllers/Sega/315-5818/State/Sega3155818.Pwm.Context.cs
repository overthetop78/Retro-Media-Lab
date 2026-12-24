using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.Chip3155818;

public sealed partial class Sega3155818
{
    public void SaveContext(Span<byte> data)
    {
        if (data.Length != ContextSize) throw new ArgumentException(nameof(data));
        data.Clear();
        ReadOnlySpan<int> words = stackalloc int[PwmContextHeaderWordCount] { PwmContextSignature, _control, _cycle, _head[0], _head[1], _count[0], _count[1], _sample[0], _sample[1], _periods, _lastLeft, _lastRight, InterruptPending ? 1 : 0 };
        int offset = 0;
        foreach (int word in words) { BinaryPrimitives.WriteInt32LittleEndian(data[offset..], word); offset += sizeof(int); }
        foreach (ushort word in _fifo) { BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], word); offset += sizeof(ushort); }
        BinaryPrimitives.WriteInt64LittleEndian(data[PwmContextNextTickOffset..], _nextTick);
        BinaryPrimitives.WriteUInt32LittleEndian(data[PwmContextTickOffset..], (uint)(_lastTime / PwmTimeUnitsPerMasterClock));
        data[PwmContextRequestFlagsOffset] = (byte)(PwmContextRequestFlagPresent | (_dmaRequest ? PwmContextRequestFlagAsserted : 0));
        for (int i = 0; i < _writeLatch.Length; i++) BinaryPrimitives.WriteUInt16LittleEndian(data[(PwmContextWriteLatchesOffset + i * sizeof(ushort))..], _writeLatch[i]);
        BinaryPrimitives.WriteInt64LittleEndian(data[PwmContextLastTimeOffset..], _lastTime);
    }
    public static bool CanLoadContext(ReadOnlySpan<byte> data)
    {
        if (data.Length != ContextSize || BinaryPrimitives.ReadUInt32LittleEndian(data) != PwmContextSignature) return false;
        if ((BinaryPrimitives.ReadUInt32LittleEndian(data[PwmContextControlOffset..]) & ~(uint)PwmControlMask) != 0 || BinaryPrimitives.ReadUInt32LittleEndian(data[PwmContextCycleOffset..]) > PwmSampleMask) return false;
        if (BinaryPrimitives.ReadUInt32LittleEndian(data[PwmContextLeftHeadOffset..]) >= PwmFifoDepth || BinaryPrimitives.ReadUInt32LittleEndian(data[PwmContextRightHeadOffset..]) >= PwmFifoDepth || BinaryPrimitives.ReadUInt32LittleEndian(data[PwmContextLeftCountOffset..]) > PwmFifoDepth || BinaryPrimitives.ReadUInt32LittleEndian(data[PwmContextRightCountOffset..]) > PwmFifoDepth) return false;
        if (BinaryPrimitives.ReadUInt32LittleEndian(data[PwmContextLeftSampleOffset..]) > PwmSampleMask || BinaryPrimitives.ReadUInt32LittleEndian(data[PwmContextRightSampleOffset..]) > PwmSampleMask || BinaryPrimitives.ReadUInt32LittleEndian(data[PwmContextPeriodsOffset..]) >= PwmTimerMaximumInterval || BinaryPrimitives.ReadUInt32LittleEndian(data[PwmContextInterruptOffset..]) > 1) return false;
        for (int offset = PwmContextLeftOutputOffset; offset <= PwmContextRightOutputOffset; offset += sizeof(int))
        {
            int value = BinaryPrimitives.ReadInt32LittleEndian(data[offset..]);
            if (value is < short.MinValue or > short.MaxValue) return false;
        }
        for (int offset = PwmContextFifoOffset; offset < PwmContextNextTickOffset; offset += sizeof(ushort))
            if (BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]) > PwmSampleMask) return false;
        long next = BinaryPrimitives.ReadInt64LittleEndian(data[PwmContextNextTickOffset..]);
        if (next < 0 || next > PwmMaximumNextTick) return false;
        if (data[PwmContextRequestFlagsOffset] is not (0 or PwmContextRequestFlagPresent or PwmContextRequestFlagsActive)) return false;
        for (int i = 0; i < PwmPulseRegisterCount; i++)
            if (BinaryPrimitives.ReadUInt16LittleEndian(data[(PwmContextWriteLatchesOffset + i * sizeof(ushort))..]) > PwmSampleMask) return false;
        long last = BinaryPrimitives.ReadInt64LittleEndian(data[PwmContextLastTimeOffset..]);
        if (last < 0 || last > PwmMaximumTime || last / PwmTimeUnitsPerMasterClock != BinaryPrimitives.ReadUInt32LittleEndian(data[PwmContextTickOffset..])) return false;
        return data[PwmContextRequestFlagsOffset] != PwmContextRequestFlagsActive || (BinaryPrimitives.ReadUInt32LittleEndian(data[PwmContextControlOffset..]) & PwmDmaEnableMask) != 0;
    }
    public void LoadContext(ReadOnlySpan<byte> data)
    {
        if (!CanLoadContext(data)) throw new ArgumentException(nameof(data));
        unchecked { _stateRevision++; }
        Span<int> w = stackalloc int[PwmContextHeaderWordCount];
        int offset = 0;
        for (int i = 0; i < w.Length; i++) { w[i] = BinaryPrimitives.ReadInt32LittleEndian(data[offset..]); offset += sizeof(int); }
        _control = (ushort)w[1];
        _cycle = (ushort)w[2];
        _head[0] = w[3];
        _head[1] = w[4];
        _count[0] = w[5];
        _count[1] = w[6];
        _sample[0] = w[7];
        _sample[1] = w[8];
        _periods = w[9];
        _lastLeft = w[10];
        _lastRight = w[11];
        InterruptPending = w[12] != 0;
        for (int i = 0; i < _fifo.Length; i++) { _fifo[i] = BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]); offset += sizeof(ushort); }
        _nextTick = BinaryPrimitives.ReadInt64LittleEndian(data[PwmContextNextTickOffset..]);
        _dmaRequest = data[PwmContextRequestFlagsOffset] == 0 ? InterruptPending && (_control & PwmDmaEnableMask) != 0 : data[PwmContextRequestFlagsOffset] == PwmContextRequestFlagsActive;
        for (int i = 0; i < _writeLatch.Length; i++) _writeLatch[i] = BinaryPrimitives.ReadUInt16LittleEndian(data[(PwmContextWriteLatchesOffset + i * sizeof(ushort))..]);
        _lastTime = BinaryPrimitives.ReadInt64LittleEndian(data[PwmContextLastTimeOffset..]);
        // The owner restores the borrowed output buffer, including its amplitude.
        InterruptChanged?.Invoke();
    }
}
