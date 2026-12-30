using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Squish.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Squish;

internal sealed partial class SquishBoard
{
    bool INintendoMachine.SupportsSaveStates => true;

    byte[] INintendoMachine.SaveState()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_remainingTicks != 0) throw new InvalidOperationException("MG-61 : capture pendant une routine active.");
        return NintendoMachineState.Capture(SquishConstants.Model, writer =>
        {
            writer.Write(1);
            writer.Write(_continuation);
            writer.Write(_accumulator);
            writer.Write(_bank);
            writer.Write(_cell);
            writer.Write(_bankOverride);
            writer.Write(_carry);
            writer.Write(_return0);
            writer.Write(_return1);
            writer.Write(_clockDivisor);
            writer.Write(_pendingInstructionTicks);
            writer.Write(_dividerTicks);
            writer.Write(_shiftLatch);
            writer.Write(_inputScan);
            writer.Write(_backplate);
            writer.Write(_lcdL);
            writer.Write(_lcdX);
            writer.Write(_lcdBlink);
            writer.Write(_visibleL);
            writer.Write(_visibleX);
            writer.Write(_oscillatorPhase);
            writer.Write(_cueTicks);
            writer.Write(_tonePhase);
            writer.Write(_elapsedSamples);
            writer.Write(_pad);
            writer.Write(_panel);
            writer.Write(_previousPanel);
            writer.Write(_skipInstruction);
            writer.Write(_previousWasLoad);
            writer.Write(_halted);
            writer.Write(_secondPending);
            writer.Write(_bleeder);
            writer.Write(_cueEnabled);
            writer.Write(_cueEnd);
            writer.Write(_cueStarted);
            writer.Write(_stopped);
            writer.Write(_memory);
            writer.Write(_visibleSegments);
            writer.Write(_lcdPhase);
            writer.Write(_lcdCharge);
            foreach (var sample in _audio) writer.Write(sample);
        });
    }

    void INintendoMachine.LoadState(ReadOnlySpan<byte> state)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        using var reader = NintendoMachineState.Open(state, SquishConstants.Model);
        if (reader.ReadInt32() != 1) throw new InvalidDataException();
        var continuation = ReadStateInteger(reader, 0, 4095);
        var accumulator = ReadStateInteger(reader, 0, 15);
        var bank = ReadStateInteger(reader, 0, 7);
        var cell = ReadStateInteger(reader, 0, 15);
        var bankOverride = ReadStateInteger(reader, 0, 64);
        var carry = ReadStateInteger(reader, 0, 1);
        var return0 = ReadStateInteger(reader, 0, 4095);
        var return1 = ReadStateInteger(reader, 0, 4095);
        var clockDivisor = ReadStateInteger(reader, 2, 4);
        var pendingInstructionTicks = ReadStateInteger(reader, 0, 8);
        var dividerTicks = ReadStateInteger(reader, 0, 32767);
        var shiftLatch = ReadStateInteger(reader, 0, 255);
        var inputScan = ReadStateInteger(reader, 0, 255);
        var backplate = ReadStateInteger(reader, 0, 15);
        var lcdL = ReadStateInteger(reader, 0, 15);
        var lcdX = ReadStateInteger(reader, 0, 15);
        var lcdBlink = ReadStateInteger(reader, 0, 15);
        var visibleL = ReadStateInteger(reader, 0, 15);
        var visibleX = ReadStateInteger(reader, 0, 15);
        var oscillatorPhase = ReadStateInteger(reader, 0, 44099);
        var cueTicks = ReadStateInteger(reader, 0, 2048);
        var tonePhase = ReadStateInteger(reader, 0, 88199);
        if (bankOverride is not (0 or 64) || clockDivisor != 2) throw new InvalidDataException();
        var elapsedSamples = reader.ReadInt64();
        if (elapsedSamples < 0) throw new InvalidDataException();
        var pad = reader.ReadUInt32();
        var panel = reader.ReadUInt32();
        var previousPanel = reader.ReadUInt32();
        if (pad > 15 || panel > 31 || previousPanel > 31) throw new InvalidDataException();
        var skipInstruction = reader.ReadBoolean();
        var previousWasLoad = reader.ReadBoolean();
        var halted = reader.ReadBoolean();
        var secondPending = reader.ReadBoolean();
        var bleeder = reader.ReadBoolean();
        var cueEnabled = reader.ReadBoolean();
        var cueEnd = reader.ReadBoolean();
        var cueStarted = reader.ReadBoolean();
        var stopped = reader.ReadBoolean();
        var memory = reader.ReadBytes(128);
        var visibleSegments = reader.ReadBytes(32);
        if (memory.Length != 128 || visibleSegments.Length != 32) throw new InvalidDataException();
        foreach (var value in memory) if (value > 15) throw new InvalidDataException();
        foreach (var value in visibleSegments) if (value > 15) throw new InvalidDataException();
        var lcdPhase = ReadStateInteger(reader, 0, SquishConstants.LcdSampleTicks - 1);
        var lcdCharge = reader.ReadBytes(136);
        if (lcdCharge.Length != 136) throw new InvalidDataException();
        foreach (var value in lcdCharge) if (value > SquishConstants.LcdMaximumCharge) throw new InvalidDataException();
        var audio = new short[SquishConstants.SamplesPerFrame];
        for (var index = 0; index < audio.Length; index++) audio[index] = reader.ReadInt16();
        NintendoMachineState.End(reader);

        // Tous les champs sont validés avant la première mutation de la board.
        _continuation = continuation;
        _accumulator = accumulator;
        _bank = bank;
        _cell = cell;
        _bankOverride = bankOverride;
        _carry = carry;
        _return0 = return0;
        _return1 = return1;
        _clockDivisor = clockDivisor;
        _pendingInstructionTicks = pendingInstructionTicks;
        _dividerTicks = dividerTicks;
        _shiftLatch = shiftLatch;
        _inputScan = inputScan;
        _backplate = backplate;
        _lcdL = lcdL;
        _lcdX = lcdX;
        _lcdBlink = lcdBlink;
        _visibleL = visibleL;
        _visibleX = visibleX;
        _oscillatorPhase = oscillatorPhase;
        _cueTicks = cueTicks;
        _tonePhase = tonePhase;
        _elapsedSamples = elapsedSamples;
        _pad = pad;
        _panel = panel;
        _previousPanel = previousPanel;
        _skipInstruction = skipInstruction;
        _previousWasLoad = previousWasLoad;
        _halted = halted;
        _secondPending = secondPending;
        _bleeder = bleeder;
        _cueEnabled = cueEnabled;
        _cueEnd = cueEnd;
        _cueStarted = cueStarted;
        _stopped = stopped;
        memory.CopyTo(_memory, 0);
        visibleSegments.CopyTo(_visibleSegments, 0);
        visibleSegments.CopyTo(_frameSegments, 0);
        audio.CopyTo(_audio, 0);
        _lcdPhase = lcdPhase; lcdCharge.CopyTo(_lcdCharge, 0);
        _remainingTicks = 0; _frameL = _visibleL; _frameX = _visibleX;
        _dirty = true;
        RenderVideo();
    }

    private static int ReadStateInteger(BinaryReader reader, int minimum, int maximum)
    {
        var value = reader.ReadInt32();
        if (value < minimum || value > maximum) throw new InvalidDataException();
        return value;
    }
}
