using System.IO;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class Aica
{
    internal void SerializeMidiState(BinaryWriter writer)
    {
        writer.Write((uint)_midiInputFifo.Count);
        foreach (byte value in _midiInputFifo)
            writer.Write(value);
    }

    internal void DeserializeMidiState(BinaryReader reader)
    {
        uint size = reader.ReadUInt32();
        Span<byte> pending = stackalloc byte[MidiInputFifoCapacity];
        int retained = (int)Math.Min(size, (uint)MidiInputFifoCapacity);
        for (uint index = 0; index < size; index++)
        {
            byte value = reader.ReadByte();
            if (index < MidiInputFifoCapacity)
                pending[(int)index] = value;
        }
        _midiInputFifo.Clear();
        foreach (byte value in pending[..retained])
            _midiInputFifo.Enqueue(value);
        if (size > MidiInputFifoCapacity)
            Memory.CommonData->MIOVF = 1;
    }
}
