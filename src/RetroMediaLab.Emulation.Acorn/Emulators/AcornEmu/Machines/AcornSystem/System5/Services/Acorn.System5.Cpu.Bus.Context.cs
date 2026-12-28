using System.IO;
using System.Text.Json;
using RetroMediaLab.Chips.CPU.Common.Contracts;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using SystemFastCpuBusContextConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.SystemFastCpuBusContextConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5;

internal sealed partial class SystemFastCpuBus
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = SystemFastCpuBusContextConstants.StateVersion,
        ReadHigh = ReadHigh,
        BuffersEnabled = _buffersEnabled,
        PhaseHigh = _phaseHigh,
        LatchedRead = _latchedRead,
        RepresentedPrivateCycles = _representedPrivateCycles,
        Prepared = _prepared,
        PreparedAddress = _preparedAddress,
        PreparedValue = _preparedValue,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != SystemFastCpuBusContextConstants.StateVersion) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        ReadHigh = s.ReadHigh;
        _buffersEnabled = s.BuffersEnabled;
        _phaseHigh = s.PhaseHigh;
        _latchedRead = s.LatchedRead;
        _representedPrivateCycles = s.RepresentedPrivateCycles;
        _prepared = s.Prepared;
        _preparedAddress = s.PreparedAddress;
        _preparedValue = s.PreparedValue;
    }
}
