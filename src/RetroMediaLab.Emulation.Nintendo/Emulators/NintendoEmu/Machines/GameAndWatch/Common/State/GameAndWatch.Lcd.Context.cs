using System.IO;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common.Services;
internal sealed partial class GameAndWatchLcd
{
    internal byte[] CaptureState()
    {
        using var stream = new MemoryStream(); using var writer = new BinaryWriter(stream);
        writer.Write(1); writer.Write(Width); writer.Write(Height);
        writer.Write(_layout.Groups); writer.Write(_layout.SegmentsPerGroup); writer.Write(_layout.Commons);
        writer.Write(_layout.TickPeriod); writer.Write(_layout.DecayPivot); writer.Write(_layout.DecayLength);
        writer.Write(_ticks);
        foreach (var pin in _pins) writer.Write(pin);
        writer.Write(_decay); return stream.ToArray();
    }
    internal void RestoreState(ReadOnlySpan<byte> context)
    {
        using var stream = new MemoryStream(context.ToArray(), false); using var reader = new BinaryReader(stream);
        if (reader.ReadInt32() != 1 || reader.ReadInt32() != Width || reader.ReadInt32() != Height ||
            reader.ReadInt32() != _layout.Groups || reader.ReadInt32() != _layout.SegmentsPerGroup || reader.ReadInt32() != _layout.Commons ||
            reader.ReadInt32() != _layout.TickPeriod || reader.ReadInt32() != _layout.DecayPivot || reader.ReadInt32() != _layout.DecayLength) throw new InvalidDataException();
        var ticks = reader.ReadInt32();
        if (ticks < 0 || ticks >= _layout.TickPeriod) throw new InvalidDataException();
        var pins = new ushort[_pins.Length]; for (var index = 0; index < pins.Length; index++) pins[index] = reader.ReadUInt16();
        var decay = reader.ReadBytes(_decay.Length);
        if (decay.Length != _decay.Length || decay.Any(value => value > _layout.DecayPivot + _layout.DecayLength) || stream.Position != stream.Length) throw new InvalidDataException();
        pins.CopyTo(_pins, 0); decay.CopyTo(_decay, 0); _ticks = ticks;
        for (var index = 0; index < _active.Length; index++) _active[index] = _decay[index] >= _layout.DecayPivot;
        _dirty = true; Render();
    }
}
