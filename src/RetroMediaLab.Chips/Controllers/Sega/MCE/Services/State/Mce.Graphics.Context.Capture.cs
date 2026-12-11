using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.MCE;
public sealed partial class MceGraphics
{
    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize)
            throw new ArgumentException("GFX context buffer is too short.", nameof(state));
        BinaryPrimitives.WriteUInt32LittleEndian(state, gfx.cycles);
        BinaryPrimitives.WriteUInt32LittleEndian(state[4..], gfx.cyclesPerLine);
        BinaryPrimitives.WriteUInt32LittleEndian(state[8..], gfx.dotMask);
        state[12] = gfx.stampShift;
        state[13] = gfx.mapShift;
        BinaryPrimitives.WriteUInt16LittleEndian(state[14..], gfx.bufferOffset);
        BinaryPrimitives.WriteUInt32LittleEndian(state[16..], gfx.bufferStart);
        BinaryPrimitives.WriteUInt32LittleEndian(state[20..], unchecked((uint)(gfx.tracePtrOffset * 2)));
        BinaryPrimitives.WriteUInt32LittleEndian(state[24..], unchecked((uint)(gfx.mapPtrOffset * 2)));
        return ContextSize;
    }
}
