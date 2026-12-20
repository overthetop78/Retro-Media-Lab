using System.IO;
using Pcf8583Constants = RetroMediaLab.Chips.Timers.Philips.PCF85xx.PCF8583.Constants.Pcf8583Constants;
using Pcf8583BusState = RetroMediaLab.Chips.Timers.Philips.PCF85xx.PCF8583.Enums.Pcf8583BusState;

namespace RetroMediaLab.Chips.Timers.Philips.PCF85xx.PCF8583.Services;

public sealed partial class Pcf8583
{
    public const int ContextSize = 12 + Pcf8583Constants.MemorySize + Pcf8583Constants.ClockCounterCount + 8 + 8 + 5 + 12;

    public byte[] SaveContext()
    {
        using var stream = new MemoryStream(ContextSize);
        using var writer = new BinaryWriter(stream);
        writer.Write(0x85830001u); writer.Write(_ticksPerSecond); writer.Write(_slaveAddress);
        writer.Write(_memory); writer.Write(_capture);
        writer.Write(_fraction);
        writer.Write((int)_state);
        writer.Write((int)_afterAcknowledge);
        writer.Write(_scl);
        writer.Write(_hostSda);
        writer.Write(_pullSdaLow);
        writer.Write(_acknowledged);
        writer.Write(_ackClocked);
        writer.Write(_bits);
        writer.Write(_shift);
        writer.Write(_pointer);
        return stream.ToArray();
    }

    public bool CanLoadContext(ReadOnlySpan<byte> state) => ParseContext(Pcf8583BusState) is not null;

    public void LoadContext(ReadOnlySpan<byte> state)
    {
        var parsed = ParseContext(Pcf8583BusState) ?? throw new ArgumentException("Invalid PCF8583 context.", nameof(Pcf8583BusState));
        parsed._memory.CopyTo(_memory, 0); parsed._capture.CopyTo(_capture, 0);
        _fraction = parsed._fraction;
        _state = parsed._state;
        _afterAcknowledge = parsed._afterAcknowledge;
        _scl = parsed._scl;
        _hostSda = parsed._hostSda;
        _pullSdaLow = parsed._pullSdaLow;
        _acknowledged = parsed._acknowledged;
        _ackClocked = parsed._ackClocked;
        _bits = parsed._bits;
        _shift = parsed._shift;
        _pointer = parsed._pointer;
    }

    private Pcf8583? ParseContext(ReadOnlySpan<byte> state)
    {
        if (Pcf8583BusState.Length != ContextSize) return null;
        try
        {
            using var stream = new MemoryStream(Pcf8583BusState.ToArray(), writable: false);
            using var reader = new BinaryReader(stream);
            if (reader.ReadUInt32() != 0x85830001u || reader.ReadInt32() != _ticksPerSecond
                || reader.ReadInt32() != _slaveAddress) return null;
            var parsed = new Pcf8583(_ticksPerSecond, new DateTime(2000, 1, 1), _slaveAddress != Pcf8583Constants.SlaveAddress);
            stream.ReadExactly(parsed._memory); stream.ReadExactly(parsed._capture);
            parsed._fraction = reader.ReadInt64();
            parsed._state = (Pcf8583BusState)reader.ReadInt32();
            parsed._afterAcknowledge = (Pcf8583BusState)reader.ReadInt32();
            parsed._scl = ReadContextFlag(reader);
            parsed._hostSda = ReadContextFlag(reader);
            parsed._pullSdaLow = ReadContextFlag(reader);
            parsed._acknowledged = ReadContextFlag(reader);
            parsed._ackClocked = ReadContextFlag(reader);
            parsed._bits = reader.ReadInt32();
            parsed._shift = reader.ReadInt32();
            parsed._pointer = reader.ReadInt32();
            if (parsed._fraction < 0 || parsed._fraction >= _ticksPerSecond
                || (uint)parsed._state > (uint)Pcf8583BusState.MasterAcknowledge
                || (uint)parsed._afterAcknowledge > (uint)Pcf8583BusState.MasterAcknowledge
                || (uint)parsed._bits > Pcf8583Constants.BitsPerByte || (uint)parsed._shift > byte.MaxValue
                || (uint)parsed._pointer > Pcf8583Constants.AddressMask) return null;
            return parsed;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException) { return null; }
    }

    private static bool ReadContextFlag(BinaryReader reader)
    {
        byte value = reader.ReadByte();
        if (value > 1) throw new InvalidDataException("Invalid PCF8583 flag.");
        return value != 0;
    }
}
