using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.MCE;
public sealed partial class MceGraphics
{
    public int LoadContext(ReadOnlySpan<byte> state)
    {
        if (state.Length < ContextSize)
            throw new ArgumentException("GFX context buffer is too short.", nameof(state));
        gfx.cycles = BinaryPrimitives.ReadUInt32LittleEndian(state);
        gfx.cyclesPerLine = BinaryPrimitives.ReadUInt32LittleEndian(state[4..]);
        gfx.dotMask = BinaryPrimitives.ReadUInt32LittleEndian(state[8..]);
        gfx.stampShift = state[12];
        gfx.mapShift = state[13];
        gfx.bufferOffset = BinaryPrimitives.ReadUInt16LittleEndian(state[14..]);
        gfx.bufferStart = BinaryPrimitives.ReadUInt32LittleEndian(state[16..]);
        gfx.tracePtrOffset = (int)(BinaryPrimitives.ReadUInt32LittleEndian(state[20..]) & 0x3fff8) / 2;
        uint map = BinaryPrimitives.ReadUInt32LittleEndian(state[24..]);
        map &= unchecked((uint)~((1 << (2 * gfx.mapShift + 1)) - 1)) & 0x3ffff;
        gfx.mapPtrOffset = (int)map / 2;
        return ContextSize;
    }
}
