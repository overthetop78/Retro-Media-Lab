using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.TurtleBridge.Enums;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.TurtleBridge.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.TurtleBridge;
internal sealed partial class TurtleBridgeBoard
{
    bool INintendoMachine.SupportsSaveStates => true;
    byte[] INintendoMachine.SaveState() => NintendoMachineState.Capture(TurtleBridgeConstants.Model, writer =>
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
        writer.Write(_stepPhase);
        writer.Write(_tick);
        writer.Write(_chance);
        writer.Write(_bonusFrames);
        writer.Write(_jumpFrames);
        writer.Write(_jumpDirection);
        writer.Write(_tripFrames);
        writer.Write(_centerFrames);
        writer.Write(_porterTick);
        writer.Write(_porterPose);
        writer.Write(_bonusTick);
        writer.Write(_gameB);
        writer.Write(_stopped);
        writer.Write(_alarmEnabled);
        writer.Write(_baggage);
        writer.Write(_pad);
        writer.Write(_panel);
        writer.Write(_previousPad);
        writer.Write(_previousPanel);
        writer.Write(_random);
        writer.Write(_elapsedSamples);
        foreach (var value in _fish) writer.Write(value);
        foreach (var value in _fishLoops) writer.Write(value);
        foreach (var value in _turtles) writer.Write(value);
        foreach (var value in _turtleLoops) writer.Write(value);
        foreach (var value in _diveTicks) writer.Write(value);
        foreach (var value in _audio) writer.Write(value);
    });
    void INintendoMachine.LoadState(ReadOnlySpan<byte> state)
    {
        using var reader = NintendoMachineState.Open(state, TurtleBridgeConstants.Model);
        if (reader.ReadInt32() != 1) throw new InvalidDataException();
        var mode = reader.ReadInt32();
        if (!Enum.IsDefined((TurtleBridgeMode)mode)) throw new InvalidDataException();
        var score = reader.ReadInt32();
        if (score < 0 || score > 999) throw new InvalidDataException();
        var bestA = reader.ReadInt32();
        if (bestA < 0 || bestA > 999) throw new InvalidDataException();
        var bestB = reader.ReadInt32();
        if (bestB < 0 || bestB > 999) throw new InvalidDataException();
        var lives = reader.ReadInt32();
        if (lives < 0 || lives > 3) throw new InvalidDataException();
        var pose = reader.ReadInt32();
        if (pose < 0 || pose > 6) throw new InvalidDataException();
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
        var stepPhase = reader.ReadInt32();
        if (stepPhase < -100000 || stepPhase > 100000) throw new InvalidDataException();
        var tick = reader.ReadInt32();
        if (tick < 0 || tick > 100000000) throw new InvalidDataException();
        var chance = reader.ReadInt32();
        if (chance < 200 || chance > 100000) throw new InvalidDataException();
        var bonusFrames = reader.ReadInt32();
        if (bonusFrames < 0 || bonusFrames > 100000) throw new InvalidDataException();
        var jumpFrames = reader.ReadInt32();
        if (jumpFrames < 0 || jumpFrames > 1000) throw new InvalidDataException();
        var jumpDirection = reader.ReadInt32();
        if (jumpDirection < -1 || jumpDirection > 1) throw new InvalidDataException();
        var tripFrames = reader.ReadInt32();
        if (tripFrames < 0 || tripFrames > 10000000) throw new InvalidDataException();
        var centerFrames = reader.ReadInt32();
        if (centerFrames < 0 || centerFrames > 10000000) throw new InvalidDataException();
        var porterTick = reader.ReadInt32();
        if (porterTick < 0 || porterTick > 100000) throw new InvalidDataException();
        var porterPose = reader.ReadInt32();
        if (porterPose < 0 || porterPose > 2) throw new InvalidDataException();
        var bonusTick = reader.ReadInt32();
        if (bonusTick < 0 || bonusTick > 20) throw new InvalidDataException();
        var gameB = reader.ReadBoolean();
        var stopped = reader.ReadBoolean();
        var alarmEnabled = reader.ReadBoolean();
        var baggage = reader.ReadBoolean();
        var pad = reader.ReadUInt32();
        var panel = reader.ReadUInt32();
        var previousPad = reader.ReadUInt32();
        var previousPanel = reader.ReadUInt32();
        var random = reader.ReadUInt32();
        var elapsedSamples = reader.ReadInt64();
        if (pad > 15 || previousPad > 15 || panel > 31 || previousPanel > 31 || random == 0 || elapsedSamples < 0) throw new InvalidDataException();
        var fish = new int[5];
        for (var index = 0; index < 5; index++)
        {
            var value = reader.ReadInt32();
            if (value < 0 || value > 31) throw new InvalidDataException();
            fish[index] = value;
        }
        var fishLoops = new int[5];
        for (var index = 0; index < 5; index++)
        {
            var value = reader.ReadInt32();
            if (value < 0 || value > 5) throw new InvalidDataException();
            fishLoops[index] = value;
        }
        var turtles = new int[5];
        for (var index = 0; index < 5; index++)
        {
            var value = reader.ReadInt32();
            if (value < 0 || value > 2) throw new InvalidDataException();
            turtles[index] = value;
        }
        var turtleLoops = new int[5];
        for (var index = 0; index < 5; index++)
        {
            var value = reader.ReadInt32();
            if (value < 0 || value > 100000) throw new InvalidDataException();
            turtleLoops[index] = value;
        }
        var diveTicks = new int[5];
        for (var index = 0; index < 5; index++)
        {
            var value = reader.ReadInt32();
            if (value < 0 || value > 5) throw new InvalidDataException();
            diveTicks[index] = value;
        }
        var audio = new short[_audio.Length];
        for (var index = 0; index < audio.Length; index++) audio[index] = reader.ReadInt16();
        NintendoMachineState.End(reader);
        _mode = (TurtleBridgeMode)mode;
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
        _stepPhase = stepPhase;
        _tick = tick;
        _chance = chance;
        _bonusFrames = bonusFrames;
        _jumpFrames = jumpFrames;
        _jumpDirection = jumpDirection;
        _tripFrames = tripFrames;
        _centerFrames = centerFrames;
        _porterTick = porterTick;
        _porterPose = porterPose;
        _bonusTick = bonusTick;
        _gameB = gameB;
        _stopped = stopped;
        _alarmEnabled = alarmEnabled;
        _baggage = baggage;
        _pad = pad;
        _panel = panel;
        _previousPad = previousPad;
        _previousPanel = previousPanel;
        _random = random;
        _elapsedSamples = elapsedSamples;
        fish.CopyTo(_fish, 0);
        fishLoops.CopyTo(_fishLoops, 0);
        turtles.CopyTo(_turtles, 0);
        turtleLoops.CopyTo(_turtleLoops, 0);
        diveTicks.CopyTo(_diveTicks, 0);
        audio.CopyTo(_audio, 0);
        _dirty = true; RenderVideo();
    }
}
