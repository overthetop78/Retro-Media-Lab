using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion.Enums;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion;
internal sealed partial class LionBoard
{
    bool INintendoMachine.SupportsSaveStates => true;
    byte[] INintendoMachine.SaveState() => NintendoMachineState.Capture(LionConstants.Model, writer =>
    {
        writer.Write(1); writer.Write((int)_mode);
        writer.Write(_score);
        writer.Write(_bestA);
        writer.Write(_bestB);
        writer.Write(_lives);
        writer.Write(_pose);
        writer.Write(_phaseFrames);
        writer.Write(_settingRepeat);
        writer.Write(_clockSeconds);
        writer.Write(_clockFrames);
        writer.Write(_idleSeconds);
        writer.Write(_toneSamples);
        writer.Write(_toneFrequency);
        writer.Write(_tonePhase);
        writer.Write(_alarmSeconds);
        writer.Write(_alarmFrames);
        writer.Write(_rightPose);
        writer.Write(_stepFrames);
        writer.Write(_activeLion);
        writer.Write(_escapeLion);
        writer.Write(_escapeFrames);
        writer.Write(_gameB);
        writer.Write(_stopped);
        writer.Write(_alarmEnabled);
        writer.Write(_committedEscape);
        writer.Write(_pad);
        writer.Write(_panel);
        writer.Write(_previousPad);
        writer.Write(_previousPanel);
        writer.Write(_random);
        writer.Write(_elapsedSamples);
        foreach (var value in _lionRows) writer.Write(value);
        foreach (var value in _lionColumns) writer.Write(value);
        foreach (var value in _lionPhases) writer.Write(value);
        foreach (var sample in _audio) writer.Write(sample);
    });
    void INintendoMachine.LoadState(ReadOnlySpan<byte> state)
    {
        using var reader = NintendoMachineState.Open(state, LionConstants.Model);
        if (reader.ReadInt32() != 1) throw new InvalidDataException();
        var mode = reader.ReadInt32();
        if (!Enum.IsDefined((LionMode)mode)) throw new InvalidDataException();
        var score = reader.ReadInt32();
        if (score < 0 || score > 999) throw new InvalidDataException();
        var bestA = reader.ReadInt32();
        if (bestA < 0 || bestA > 999) throw new InvalidDataException();
        var bestB = reader.ReadInt32();
        if (bestB < 0 || bestB > 999) throw new InvalidDataException();
        var lives = reader.ReadInt32();
        if (lives < 0 || lives > 3) throw new InvalidDataException();
        var pose = reader.ReadInt32();
        if (pose < 0 || pose > 4) throw new InvalidDataException();
        var phaseFrames = reader.ReadInt32();
        if (phaseFrames < 0 || phaseFrames > 100000) throw new InvalidDataException();
        var settingRepeat = reader.ReadInt32();
        if (settingRepeat < 0 || settingRepeat > 100000) throw new InvalidDataException();
        var clockSeconds = reader.ReadInt32();
        if (clockSeconds < 0 || clockSeconds > 86399) throw new InvalidDataException();
        var clockFrames = reader.ReadInt32();
        if (clockFrames < 0 || clockFrames > 59) throw new InvalidDataException();
        var idleSeconds = reader.ReadInt32();
        if (idleSeconds < 0 || idleSeconds > 100000) throw new InvalidDataException();
        var toneSamples = reader.ReadInt32();
        if (toneSamples < 0 || toneSamples > 100000) throw new InvalidDataException();
        var toneFrequency = reader.ReadInt32();
        if (toneFrequency < 0 || toneFrequency > 100000) throw new InvalidDataException();
        var tonePhase = reader.ReadInt32();
        if (tonePhase < 0 || tonePhase > 100000) throw new InvalidDataException();
        var alarmSeconds = reader.ReadInt32();
        if (alarmSeconds < 0 || alarmSeconds > 86399) throw new InvalidDataException();
        var alarmFrames = reader.ReadInt32();
        if (alarmFrames < 0 || alarmFrames > 3600) throw new InvalidDataException();
        var rightPose = reader.ReadInt32();
        if (rightPose < 0 || rightPose > 4) throw new InvalidDataException();
        var stepFrames = reader.ReadInt32();
        if (stepFrames < -1 || stepFrames > 100000) throw new InvalidDataException();
        var activeLion = reader.ReadInt32();
        if (activeLion < 0 || activeLion > 2) throw new InvalidDataException();
        var escapeLion = reader.ReadInt32();
        if (escapeLion < -1 || escapeLion > 2) throw new InvalidDataException();
        var escapeFrames = reader.ReadInt32();
        if (escapeFrames < 0 || escapeFrames > 100000) throw new InvalidDataException();
        var gameB = reader.ReadBoolean();
        var stopped = reader.ReadBoolean();
        var alarmEnabled = reader.ReadBoolean();
        var committedEscape = reader.ReadBoolean();
        var pad = reader.ReadUInt32();
        var panel = reader.ReadUInt32();
        var previousPad = reader.ReadUInt32();
        var previousPanel = reader.ReadUInt32();
        var random = reader.ReadUInt32();
        var elapsed = reader.ReadInt64();
        if (pad > 15 || previousPad > 15 || panel > 31 || previousPanel > 31 || random == 0 || elapsed < 0) throw new InvalidDataException();
        var lionRows = new int[3];
        for (var index = 0; index < 3; index++)
        {
            var value = reader.ReadInt32(); if (value < 0 || value > 3) throw new InvalidDataException();
            lionRows[index] = value;
        }
        var lionColumns = new int[3];
        for (var index = 0; index < 3; index++)
        {
            var value = reader.ReadInt32(); if (value < 0 || value > 7) throw new InvalidDataException();
            lionColumns[index] = value;
        }
        var lionPhases = new int[3];
        for (var index = 0; index < 3; index++)
        {
            var value = reader.ReadInt32(); if (value < 0 || value > 2) throw new InvalidDataException();
            lionPhases[index] = value;
        }
        var audio = new short[_audio.Length];
        for (var index = 0; index < audio.Length; index++) audio[index] = reader.ReadInt16();
        NintendoMachineState.End(reader);
        _mode = (LionMode)mode;
        _score = score;
        _bestA = bestA;
        _bestB = bestB;
        _lives = lives;
        _pose = pose;
        _phaseFrames = phaseFrames;
        _settingRepeat = settingRepeat;
        _clockSeconds = clockSeconds;
        _clockFrames = clockFrames;
        _idleSeconds = idleSeconds;
        _toneSamples = toneSamples;
        _toneFrequency = toneFrequency;
        _tonePhase = tonePhase;
        _alarmSeconds = alarmSeconds;
        _alarmFrames = alarmFrames;
        _rightPose = rightPose;
        _stepFrames = stepFrames;
        _activeLion = activeLion;
        _escapeLion = escapeLion;
        _escapeFrames = escapeFrames;
        _gameB = gameB;
        _stopped = stopped;
        _alarmEnabled = alarmEnabled;
        _committedEscape = committedEscape;
        _pad = pad;
        _panel = panel;
        _previousPad = previousPad;
        _previousPanel = previousPanel;
        _random = random;
        _elapsedSamples = elapsed;
        lionRows.CopyTo(_lionRows, 0);
        lionColumns.CopyTo(_lionColumns, 0);
        lionPhases.CopyTo(_lionPhases, 0);
        audio.CopyTo(_audio, 0); _dirty = true; RenderVideo();
    }
}
