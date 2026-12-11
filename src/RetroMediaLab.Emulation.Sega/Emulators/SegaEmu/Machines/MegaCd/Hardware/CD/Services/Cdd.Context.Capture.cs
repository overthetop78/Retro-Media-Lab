using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.CD;
public sealed partial class Cdd : IDisposable
{
    public const int ContextSize = 41;
    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize)
            throw new ArgumentException("CDD context is too short.", nameof(state));
        BinaryPrimitives.WriteUInt32LittleEndian(state, cdd.cycles);
        BinaryPrimitives.WriteUInt32LittleEndian(state[4..], cdd.latency);
        BinaryPrimitives.WriteInt32LittleEndian(state[8..], cdd.index);
        BinaryPrimitives.WriteInt32LittleEndian(state[12..], cdd.lba);
        BinaryPrimitives.WriteInt32LittleEndian(state[16..], cdd.scanOffset);
        BinaryPrimitives.WriteUInt16LittleEndian(state[20..], cdd.fader[0]);
        BinaryPrimitives.WriteUInt16LittleEndian(state[22..], cdd.fader[1]);
        state[24] = (byte)(cdd.status | cdd.pending << 4);
        BinaryPrimitives.WriteInt64LittleEndian(state[25..], _audioSamplePosition);
        BinaryPrimitives.WriteInt16LittleEndian(state[33..], cdd.audio[0]);
        BinaryPrimitives.WriteInt16LittleEndian(state[35..], cdd.audio[1]);
        BinaryPrimitives.WriteInt32LittleEndian(state[37..], _subchannelLba);
        return ContextSize;
    }
}
