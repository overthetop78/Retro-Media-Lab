using RetroMediaLab.Chips.Common.Diagnostics;

namespace RetroMediaLab.Chips.IO.Yamaha.YM6046;

public sealed partial class Ym6046
{
    public int SaveContext(Span<byte> destination)
    {
        if (destination.Length < ContextSize)
            throw new ChipException(ChipError.BufferTooSmall, ComponentName, nameof(destination), destination.Length);
        _registers.CopyTo(destination);
        return ContextSize;
    }

    public int LoadContext(ReadOnlySpan<byte> source)
    {
        if (source.Length < ContextSize)
            throw new ChipException(ChipError.InvalidContext, ComponentName, nameof(source), source.Length);
        source[..ContextSize].CopyTo(_registers);
        return ContextSize;
    }
}
