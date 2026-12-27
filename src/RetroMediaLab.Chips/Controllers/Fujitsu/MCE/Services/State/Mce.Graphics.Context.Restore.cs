using RetroMediaLab.Chips.Common.Diagnostics;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public int LoadContext(ReadOnlySpan<byte> state)
    {
        if (state.Length < ContextSize)
            throw new ChipException(ChipError.BufferTooSmall, nameof(Mce), nameof(state), state.Length);
        _graphicsState.Cycles = BinaryPrimitives.ReadUInt32LittleEndian(state[CyclesOffset..]);
        _graphicsState.CyclesPerLine = BinaryPrimitives.ReadUInt32LittleEndian(state[CyclesPerLineOffset..]);
        _graphicsState.DotMask = BinaryPrimitives.ReadUInt32LittleEndian(state[DotMaskOffset..]);
        _graphicsState.StampShift = state[StampShiftOffset];
        _graphicsState.MapShift = state[MapShiftOffset];
        _graphicsState.BufferOffset = BinaryPrimitives.ReadUInt16LittleEndian(state[BufferOffsetOffset..]);
        _graphicsState.BufferStart = BinaryPrimitives.ReadUInt32LittleEndian(state[BufferStartOffset..]);
        _graphicsState.TracePointerOffset = (int)(BinaryPrimitives.ReadUInt32LittleEndian(state[TracePointerOffset..]) & TracePointerMask) / 2;
        uint map = BinaryPrimitives.ReadUInt32LittleEndian(state[MapPointerOffset..]);
        map &= unchecked((uint)~((1 << (2 * _graphicsState.MapShift + 1)) - 1)) & MapPointerMask;
        _graphicsState.MapPointerOffset = (int)map / 2;
        return ContextSize;
    }
}
