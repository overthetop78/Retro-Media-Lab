namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

public sealed record M68000MemoryBus(
    Func<uint, uint> ReadByte,
    Func<uint, uint> ReadWord,
    Action<uint, uint> WriteByte,
    Action<uint, uint> WriteWord)
{
    public Func<M68000ReadWindow?>? ReadWindow { get; init; }
}
