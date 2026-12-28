using System.IO;
using System.Text.Json;
using SystemKeyboardRepeatConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemKeyboard.Constants.SystemKeyboardRepeatConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemKeyboard.Services;

public sealed partial class SystemKeyboardRepeat
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = SystemKeyboardRepeatConstants.StateVersion,
        Delay = _delay,
        HalfPeriod = _halfPeriod,
        AnyKeyDown = _anyKeyDown,
        Repeat = _repeat,
        ClockFrequency = ClockFrequency,
        ClockCount = ClockCount,
        Strobe = Strobe,
        NextClockEvent = NextClockEvent,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != SystemKeyboardRepeatConstants.StateVersion ||
            s.Delay != _delay ||
            s.HalfPeriod != _halfPeriod ||
            s.ClockFrequency != ClockFrequency ||
            s.ClockCount < 0 ||
            s.NextClockEvent is { } next && next < s.ClockCount) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _anyKeyDown = s.AnyKeyDown;
        _repeat = s.Repeat;
        ClockCount = s.ClockCount;
        Strobe = s.Strobe;
        NextClockEvent = s.NextClockEvent;
    }
}
