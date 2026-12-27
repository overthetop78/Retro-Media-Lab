using RetroMediaLab.Chips.Common.Diagnostics;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize)
            throw new ChipException(ChipError.BufferTooSmall, nameof(Mce), nameof(state), state.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(state[CyclesOffset..], _graphicsState.Cycles);
        BinaryPrimitives.WriteUInt32LittleEndian(state[CyclesPerLineOffset..], _graphicsState.CyclesPerLine);
        BinaryPrimitives.WriteUInt32LittleEndian(state[DotMaskOffset..], _graphicsState.DotMask);
        state[StampShiftOffset] = _graphicsState.StampShift;
        state[MapShiftOffset] = _graphicsState.MapShift;
        BinaryPrimitives.WriteUInt16LittleEndian(state[BufferOffsetOffset..], _graphicsState.BufferOffset);
        BinaryPrimitives.WriteUInt32LittleEndian(state[BufferStartOffset..], _graphicsState.BufferStart);
        BinaryPrimitives.WriteUInt32LittleEndian(state[TracePointerOffset..], unchecked((uint)(_graphicsState.TracePointerOffset * 2)));
        BinaryPrimitives.WriteUInt32LittleEndian(state[MapPointerOffset..], unchecked((uint)(_graphicsState.MapPointerOffset * 2)));
        return ContextSize;
    }
}
