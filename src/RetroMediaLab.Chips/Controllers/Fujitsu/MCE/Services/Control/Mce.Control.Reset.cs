namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    private void ClearState()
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

    public void Reset() => ResetGraphics();
    private void ResetGraphics()
    {
        unchecked
        {
            _graphicsState.Cycles = unchecked((uint)(0));
        }
    }
}
