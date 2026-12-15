using System.Buffers.Binary;
using RetroMediaLab.Chips.Controllers.Yamaha.SCU;

namespace RetroMediaLab.Chips.Tests.Controllers.Yamaha.SCU;
internal sealed class ScuTestBus : IScuBus
{
    private const int Mask = 0xfffff;
    internal readonly byte[] Memory = new byte[Mask + 1];
    internal readonly List<(int Vector, int Level)> Interrupts = [];
    internal bool Wait { get; set; }
    internal Action<int, int>? InterruptCallback { get; set; }

    internal int Writes;
    internal int Reads;
    public byte ReadByte(uint address)
    {
        Reads++;
        return Memory[(int)address & Mask];
    }

    public ushort ReadWord(uint address)
    {
        Reads++;
        return BinaryPrimitives.ReadUInt16BigEndian(Memory.AsSpan((int)address & Mask));
    }

    public uint ReadLong(uint address)
    {
        Reads++;
        return BinaryPrimitives.ReadUInt32BigEndian(Memory.AsSpan((int)address & Mask));
    }

    public void WriteByte(uint address, byte value)
    {
        Writes++;
        Memory[(int)address & Mask] = value;
    }

    public void WriteWord(uint address, ushort value)
    {
        Writes++;
        BinaryPrimitives.WriteUInt16BigEndian(Memory.AsSpan((int)address & Mask), value);
    }

    public void WriteLong(uint address, uint value)
    {
        Writes++;
        BinaryPrimitives.WriteUInt32BigEndian(Memory.AsSpan((int)address & Mask), value);
    }

    public void NotifyMemoryWrite(uint address, uint length)
    {
    }

    public void RaiseInterrupt(int vector, int level)
    {
        Interrupts.Add((vector, level));
        InterruptCallback?.Invoke(vector, level);
    }

    public bool CheckWait(uint address, int accessSize) => Wait;
}
