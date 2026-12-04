using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Sega.PWM32X;

public sealed partial class Pwm32X
{
    public const int ContextSize = 96;
    public void SaveContext(Span<byte> data)
    {
        if (data.Length != ContextSize) throw new ArgumentException(nameof(data));
        data.Clear();
        int[] words = [0x32a0002, _control, _cycle, _head[0], _head[1], _count[0], _count[1], _sample[0], _sample[1], _periods, _lastLeft, _lastRight, InterruptPending ? 1 : 0];
        int offset = 0;
        foreach (int word in words) { BinaryPrimitives.WriteInt32LittleEndian(data[offset..], word); offset += 4; }
        foreach (ushort word in _fifo) { BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], word); offset += 2; }
        BinaryPrimitives.WriteInt64LittleEndian(data[64..], _nextTick);
        BinaryPrimitives.WriteUInt32LittleEndian(data[72..], _tick);
        data[76] = (byte)(0x80 | (_dmaRequest ? 1 : 0));
        for (int i = 0; i < _writeLatch.Length; i++) BinaryPrimitives.WriteUInt16LittleEndian(data[(78 + i * 2)..], _writeLatch[i]);
        BinaryPrimitives.WriteInt64LittleEndian(data[88..], _lastTime);
    }
    public static bool CanLoadContext(ReadOnlySpan<byte> data)
    {
        if (data.Length != ContextSize || BinaryPrimitives.ReadUInt32LittleEndian(data) != 0x32a0002) return false;
        if ((BinaryPrimitives.ReadUInt32LittleEndian(data[4..]) & ~0xf9fu) != 0 || BinaryPrimitives.ReadUInt32LittleEndian(data[8..]) > 4095) return false;
        if (BinaryPrimitives.ReadUInt32LittleEndian(data[12..]) >= 3 || BinaryPrimitives.ReadUInt32LittleEndian(data[16..]) >= 3 || BinaryPrimitives.ReadUInt32LittleEndian(data[20..]) > 3 || BinaryPrimitives.ReadUInt32LittleEndian(data[24..]) > 3) return false;
        if (BinaryPrimitives.ReadUInt32LittleEndian(data[28..]) > 4095 || BinaryPrimitives.ReadUInt32LittleEndian(data[32..]) > 4095 || BinaryPrimitives.ReadUInt32LittleEndian(data[36..]) > 15 || BinaryPrimitives.ReadUInt32LittleEndian(data[48..]) > 1) return false;
        for (int offset = 40; offset <= 44; offset += 4)
        {
            int value = BinaryPrimitives.ReadInt32LittleEndian(data[offset..]);
            if (value is < short.MinValue or > short.MaxValue) return false;
        }
        for (int offset = 52; offset < 64; offset += 2)
            if (BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]) > 4095) return false;
        long next = BinaryPrimitives.ReadInt64LittleEndian(data[64..]);
        if (next < 0 || next > uint.MaxValue * 3L + 4095 * 7) return false;
        if (data[76] is not (0 or 0x80 or 0x81)) return false;
        for (int i = 0; i < 3; i++)
            if (BinaryPrimitives.ReadUInt16LittleEndian(data[(78 + i * 2)..]) > 4095) return false;
        long last = BinaryPrimitives.ReadInt64LittleEndian(data[88..]);
        if (last < 0 || last > uint.MaxValue * 3L + 2 || last / 3 != BinaryPrimitives.ReadUInt32LittleEndian(data[72..])) return false;
        return data[76] != 0x81 || (BinaryPrimitives.ReadUInt32LittleEndian(data[4..]) & 0x80) != 0;
    }
    public void LoadContext(ReadOnlySpan<byte> data)
    {
        if (!CanLoadContext(data)) throw new ArgumentException(nameof(data));
        int[] w = new int[13];
        int offset = 0;
        for (int i = 0; i < w.Length; i++) { w[i] = BinaryPrimitives.ReadInt32LittleEndian(data[offset..]); offset += 4; }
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
        for (int i = 0; i < _fifo.Length; i++) { _fifo[i] = BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]); offset += 2; }
        _nextTick = BinaryPrimitives.ReadInt64LittleEndian(data[64..]);
        _tick = BinaryPrimitives.ReadUInt32LittleEndian(data[72..]);
        _dmaRequest = data[76] == 0 ? InterruptPending && (_control & 0x80) != 0 : data[76] == 0x81;
        for (int i = 0; i < _writeLatch.Length; i++) _writeLatch[i] = BinaryPrimitives.ReadUInt16LittleEndian(data[(78 + i * 2)..]);
        _lastTime = BinaryPrimitives.ReadInt64LittleEndian(data[88..]);
        // The owner restores the borrowed output buffer, including its amplitude.
        InterruptChanged?.Invoke();
    }
}
