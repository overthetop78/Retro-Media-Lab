using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball;
internal sealed partial class BallBoard
{
    bool INintendoMachine.SupportsSaveStates => true;
    byte[] INintendoMachine.SaveState() => NintendoMachineState.Capture(BallConstants.Model, writer =>
    {
        writer.Write(BallGameConstants.StateVersion); writer.Write((int)_mode);
        foreach (var value in _positions) writer.Write(value);
        foreach (var value in _directions) writer.Write(value);
        writer.Write(_pose); writer.Write(_score); writer.Write(_bestA); writer.Write(_bestB);
        writer.Write(_turn); writer.Write(_lastMoved); writer.Write(_previousPlace);
        writer.Write(_gameB); writer.Write(_stopped);
        writer.Write(_pad); writer.Write(_panel); writer.Write(_previousPad); writer.Write(_previousPanel);
        writer.Write(_clockSeconds); writer.Write(_clockFrames); writer.Write(_settingRepeat); writer.Write(_idleSeconds);
        writer.Write(_stepSamples); writer.Write(_toneSamples); writer.Write(_toneFrequency); writer.Write(_tonePhase);
        writer.Write(_queuedToneSamples); writer.Write(_queuedToneFrequency);
        foreach (var sample in _audio) writer.Write(sample);
    });
    void INintendoMachine.LoadState(ReadOnlySpan<byte> state)
    {
        using var reader = NintendoMachineState.Open(state, BallConstants.Model);
        if (reader.ReadInt32() != BallGameConstants.StateVersion) throw new InvalidDataException();
        var mode = reader.ReadInt32();
        var positions = new int[3]; var directions = new int[3];
        for (var index = 0; index < 3; index++) positions[index] = reader.ReadInt32();
        for (var index = 0; index < 3; index++) directions[index] = reader.ReadInt32();
        var pose = reader.ReadInt32(); var score = reader.ReadInt32(); var bestA = reader.ReadInt32(); var bestB = reader.ReadInt32();
        var turn = reader.ReadInt32(); var lastMoved = reader.ReadInt32(); var previousPlace = reader.ReadInt32();
        var gameB = reader.ReadBoolean(); var stopped = reader.ReadBoolean();
        var pad = reader.ReadUInt32(); var panel = reader.ReadUInt32(); var previousPad = reader.ReadUInt32(); var previousPanel = reader.ReadUInt32();
        var clock = reader.ReadInt32(); var clockFrames = reader.ReadInt32(); var repeat = reader.ReadInt32(); var idle = reader.ReadInt32();
        var step = reader.ReadInt64(); var tone = reader.ReadInt32(); var frequency = reader.ReadInt32(); var phase = reader.ReadInt32();
        var queued = reader.ReadInt32(); var queuedFrequency = reader.ReadInt32();
        var audio = new short[_audio.Length]; for (var index = 0; index < audio.Length; index++) audio[index] = reader.ReadInt16();
        NintendoMachineState.End(reader);
        if (mode is < 0 or > (int)BallMode.GameOver || pose is < 0 or > 2 || score is < 0 or >= BallGameConstants.MaximumScore
            || bestA is < 0 or >= BallGameConstants.MaximumScore || bestB is < 0 or >= BallGameConstants.MaximumScore
            || turn < 0 || turn >= (gameB ? 3 : 2) || lastMoved is < -1 or > 2 || previousPlace is < 0 or > 12
            || pad > 3 || previousPad > 3 || panel > 15 || previousPanel > 15
            || clock is < 0 or >= BallClockConstants.SecondsPerCycle || clockFrames is < 0 or >= BallConstants.FrameRate
            || repeat is < 0 or > BallGameConstants.SettingRepeatFrames || idle is < 0 or > 360
            || step is < 0 or > BallConstants.SampleRate * 2 || tone is < 0 or > BallConstants.SampleRate
            || queued is < 0 or > BallConstants.SampleRate || frequency is < 0 or > BallGameConstants.OuterFrequency
            || queuedFrequency is < 0 or > BallGameConstants.OuterFrequency || phase is < 0 or >= BallConstants.SampleRate * 2)
            throw new InvalidDataException();
        for (var index = 0; index < 3; index++)
            if (positions[index] < -1 || positions[index] > BallGameTables.LastPlace[index] + 1 || directions[index] is not (-1 or 1))
                throw new InvalidDataException();
        _mode = (BallMode)mode; positions.CopyTo(_positions, 0); directions.CopyTo(_directions, 0);
        _pose = pose; _score = score; _bestA = bestA; _bestB = bestB; _turn = turn;
        _lastMoved = lastMoved; _previousPlace = previousPlace; _gameB = gameB; _stopped = stopped;
        _pad = pad; _panel = panel; _previousPad = previousPad; _previousPanel = previousPanel;
        _clockSeconds = clock; _clockFrames = clockFrames; _settingRepeat = repeat; _idleSeconds = idle;
        _stepSamples = step; _toneSamples = tone; _toneFrequency = frequency; _tonePhase = phase;
        _queuedToneSamples = queued; _queuedToneFrequency = queuedFrequency; audio.CopyTo(_audio, 0);
        _dirty = true; RenderVideo();
    }
}
