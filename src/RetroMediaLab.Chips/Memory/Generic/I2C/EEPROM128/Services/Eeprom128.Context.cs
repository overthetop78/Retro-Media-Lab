using System.IO;
using System.Text.Json;
using Eeprom128TimingConstants = RetroMediaLab.Chips.Memory.Generic.I2C.EEPROM128.Constants.Eeprom128TimingConstants;
using RetroMediaLab.Chips.Memory.Generic.I2C.EEPROM128.Interfaces;
namespace RetroMediaLab.Chips.Memory.Generic.I2C.EEPROM128.Services;

public sealed partial class Eeprom128
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Eeprom128TimingConstants.StateVersion,
        WriteCycleClocks = _writeCycleClocks,
        WriteAddresses = _writeAddresses,
        WriteValues = _writeValues,
        WriteCount = _writeCount,
        ReferenceFrequency = ReferenceFrequency,
        ClockCount = ClockCount,
        NextClockEvent = NextClockEvent,
        DeviceAddress = _deviceAddress,
        Bytes = _bytes,
        Phase = _phase,
        Clock = _clock,
        Data = _data,
        Output = _output,
        Device = _device,
        Pointer = _pointer,
        Read = _read,
        AckSeen = _ackSeen,
        Accepted = _accepted,
        Bits = _bits,
        Shift = _shift,
        Address = _address,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Eeprom128TimingConstants.StateVersion ||
            s.WriteCycleClocks != _writeCycleClocks ||
            s.WriteAddresses is null || s.WriteAddresses.Length != _writeAddresses.Length ||
            s.WriteValues is null || s.WriteValues.Length != _writeValues.Length ||
            s.ReferenceFrequency != ReferenceFrequency ||
            s.DeviceAddress != _deviceAddress ||
            s.Bytes is null || s.Bytes.Length != _bytes.Length ||
            !Enum.IsDefined(s.Phase) ||
            s.Bits < 0 || s.Bits > 8 ||
            s.WriteCount < 0 || s.WriteCount > s.WriteValues.Length) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        s.WriteAddresses.CopyTo(_writeAddresses, 0);
        s.WriteValues.CopyTo(_writeValues, 0);
        _writeCount = s.WriteCount;
        ClockCount = s.ClockCount;
        NextClockEvent = s.NextClockEvent;
        s.Bytes.CopyTo(_bytes, 0);
        _phase = s.Phase;
        _clock = s.Clock;
        _data = s.Data;
        _output = s.Output;
        _device = s.Device;
        _pointer = s.Pointer;
        _read = s.Read;
        _ackSeen = s.AckSeen;
        _accepted = s.Accepted;
        _bits = s.Bits;
        _shift = s.Shift;
        _address = s.Address;
    }
}
