using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.CD;
public sealed partial class Cdd : IDisposable
{
    public bool CanLoadContext(ReadOnlySpan<byte> state)
    {
        if (state.Length < ContextSize) return false;
        int index = BinaryPrimitives.ReadInt32LittleEndian(state[ContextIndexOffset..]);
        int lba = BinaryPrimitives.ReadInt32LittleEndian(state[ContextLbaOffset..]);
        return index >= 0 && index <= cdd.toc.last && lba >= MinimumDiscLba && lba <= cdd.toc.end;
    }

    public int LoadContext(ReadOnlySpan<byte> state)
    {
        if (state.Length < ContextSize)
            throw new ArgumentException(null, nameof(state));
        if (!CanLoadContext(state)) return 0;
        int index = BinaryPrimitives.ReadInt32LittleEndian(state[ContextIndexOffset..]);
        int lba = BinaryPrimitives.ReadInt32LittleEndian(state[ContextLbaOffset..]);
        cdd.cycles = BinaryPrimitives.ReadUInt32LittleEndian(state);
        cdd.latency = BinaryPrimitives.ReadUInt32LittleEndian(state[4..]);
        cdd.index = index;
        cdd.lba = lba;
        cdd.scanOffset = BinaryPrimitives.ReadInt32LittleEndian(state[16..]);
        cdd.fader[0] = BinaryPrimitives.ReadUInt16LittleEndian(state[20..]);
        cdd.fader[1] = BinaryPrimitives.ReadUInt16LittleEndian(state[22..]);
        cdd.status = (byte)(state[24] & 15);
        cdd.pending = (byte)(state[24] >> 4);
        _audioSamplePosition = BinaryPrimitives.ReadInt64LittleEndian(state[25..]);
        cdd.audio[0] = BinaryPrimitives.ReadInt16LittleEndian(state[33..]);
        cdd.audio[1] = BinaryPrimitives.ReadInt16LittleEndian(state[35..]);
        _subchannelLba = BinaryPrimitives.ReadInt32LittleEndian(state[37..]);
        return ContextSize;
    }
}
