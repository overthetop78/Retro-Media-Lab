using System.IO;
using System.Text.Json;
using System.Numerics;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemClock.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Services;
using SystemClockConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemClock.Constants.SystemClockConstants;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemClock.Services;

public sealed partial class SystemClockGenerator
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = SystemClockConstants.StateVersion,
        Clock4PatternPublished = _clock4PatternPublished,
        Ic2 = _ic2.SaveContext(),
        Ic3 = _ic3.SaveContext(),
        Ic4 = _ic4.SaveContext(),
        Levels = _levels,
        PublishedLevels = _publishedLevels,
        InputClockCount = _inputClockCount,
        OscillatorHigh = _oscillatorHigh,
        ObservedClocks = _observedClocks,
        NextObserved = _nextObserved,
        DeferredNetworkClocks = _deferredNetworkClocks,
        DeferRepresentedResolution = _deferRepresentedResolution,
        StableClockOrigin = _stableClockOrigin,
        Clock12CanGroup = _clock12CanGroup,
        StableClock12Eligible = _stableClock12Eligible,
        StableDomainsAligned = _stableDomainsAligned,
        Ic4ClearHigh = _ic4ClearHigh,
        Ic2Pins = _ic2Pins,
        NextReceiverEdge = _nextReceiverEdge,
        Clock4CanChangeClock12Inputs = _clock4CanChangeClock12Inputs,
        ReceiverPreAdvancedEnd = _receiverPreAdvancedEnd,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != SystemClockConstants.StateVersion ||
            s.Ic2 is null || !_ic2.CanLoadContext(s.Ic2) ||
            s.Ic3 is null || !_ic3.CanLoadContext(s.Ic3) ||
            s.Ic4 is null || !_ic4.CanLoadContext(s.Ic4) ||
            s.NextObserved is null || s.NextObserved.Length != _nextObserved.Length) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _clock4PatternPublished = s.Clock4PatternPublished;
        _ic2.LoadContext(s.Ic2);
        _ic3.LoadContext(s.Ic3);
        _ic4.LoadContext(s.Ic4);
        _levels = s.Levels;
        _publishedLevels = s.PublishedLevels;
        _inputClockCount = s.InputClockCount;
        _oscillatorHigh = s.OscillatorHigh;
        _observedClocks = s.ObservedClocks;
        s.NextObserved.CopyTo(_nextObserved, 0);
        _deferredNetworkClocks = s.DeferredNetworkClocks;
        _deferRepresentedResolution = s.DeferRepresentedResolution;
        _stableClockOrigin = s.StableClockOrigin;
        _clock12CanGroup = s.Clock12CanGroup;
        _stableClock12Eligible = s.StableClock12Eligible;
        _stableDomainsAligned = s.StableDomainsAligned;
        _ic4ClearHigh = s.Ic4ClearHigh;
        _ic2Pins = s.Ic2Pins;
        _nextReceiverEdge = s.NextReceiverEdge;
        _clock4CanChangeClock12Inputs = s.Clock4CanChangeClock12Inputs;
        _receiverPreAdvancedEnd = s.ReceiverPreAdvancedEnd;
    }
}
