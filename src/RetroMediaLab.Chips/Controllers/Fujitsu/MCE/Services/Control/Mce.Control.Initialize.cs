namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void Initialize()
    {
        _graphicsState.Cycles = default;
        _graphicsState.CyclesPerLine = default;
        _graphicsState.DotMask = default;
        _graphicsState.TracePointerOffset = 0;
        _graphicsState.MapPointerOffset = 0;
        _graphicsState.StampShift = default;
        _graphicsState.MapShift = default;
        _graphicsState.BufferOffset = default;
        _graphicsState.BufferStart = default;
    }

    public void InitializeMemory()
    {
        Array.Clear(_programRam);
        Array.Clear(_wordRam1M);
        Array.Clear(_wordRam2M);
    }
}
