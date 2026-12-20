using RetroMediaLab.Chips.Video.VLSI.VL86C310.Enums;
using RetroMediaLab.Chips.Video.VLSI.VL86C310.Interfaces;
using System.IO;

namespace RetroMediaLab.Chips.Video.VLSI.VL86C310.Services;

public sealed partial class Vl86C310Fifo
{
    internal void WriteContext(BinaryWriter writer)
    {
        writer.Write(_read); writer.Write(_write); writer.Write(Count);
        foreach (uint word in _words) writer.Write(word);
    }

    internal void ReadContext(BinaryReader reader)
    {
        int read = reader.ReadInt32(), write = reader.ReadInt32(), count = reader.ReadInt32();
        if ((uint)read >= (uint)Capacity || (uint)write >= (uint)Capacity
            || (uint)count > (uint)Capacity || (read + count) % Capacity != write)
            throw new InvalidDataException("Invalid VIDC FIFO context.");
        for (int i = 0; i < _words.Length; i++) _words[i] = reader.ReadUInt32();
        _read = read; _write = write; Count = count;
    }

    internal void CopyContextFrom(Vl86C310Fifo source)
    {
        source._words.CopyTo(_words, 0);
        _read = source._read; _write = source._write; Count = source.Count;
    }
}
