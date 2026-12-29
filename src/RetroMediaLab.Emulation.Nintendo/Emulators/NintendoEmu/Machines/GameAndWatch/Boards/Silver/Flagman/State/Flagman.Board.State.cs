using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman;
internal sealed partial class FlagmanBoard
{
    bool INintendoMachine.SupportsSaveStates => true;
    byte[] INintendoMachine.SaveState() => NintendoMachineState.Capture(FlagmanConstants.Model, writer =>
    {
        writer.Write(FlagmanConstants.StateVersion); writer.Write((int)_mode); writer.Write(_sequence);
        foreach (var value in new[] { _score, _bestA, _bestB, _lives, _position, _target, _shownFlags, _bars, _phaseFrames, _settingRepeat,
            _clockSeconds, _clockFrames, _idleSeconds, _toneSamples, _toneFrequency, _tonePhase }) writer.Write(value);
        writer.Write(_gameB); writer.Write(_replayRound); writer.Write(_stopped);
        writer.Write(_pad); writer.Write(_panel); writer.Write(_previousPad); writer.Write(_previousPanel);
        writer.Write(_elapsedSamples); writer.Write(_responseSamples);
        foreach (var sample in _audio) writer.Write(sample);
    });
    void INintendoMachine.LoadState(ReadOnlySpan<byte> state)
    {
        using var reader = NintendoMachineState.Open(state, FlagmanConstants.Model);
        if (reader.ReadInt32() != FlagmanConstants.StateVersion) throw new InvalidDataException();
        var mode = reader.ReadInt32(); var sequence = reader.ReadBytes(FlagmanConstants.StoredFlags);
        var values = new int[16]; for (var index = 0; index < values.Length; index++) values[index] = reader.ReadInt32();
        var gameB = reader.ReadBoolean(); var replay = reader.ReadBoolean(); var stopped = reader.ReadBoolean();
        var pad = reader.ReadUInt32(); var panel = reader.ReadUInt32(); var previousPad = reader.ReadUInt32(); var previousPanel = reader.ReadUInt32();
        var elapsed = reader.ReadInt64(); var response = reader.ReadInt64();
        var audio = new short[_audio.Length]; for (var index = 0; index < audio.Length; index++) audio[index] = reader.ReadInt16();
        NintendoMachineState.End(reader);
        if (mode is < 0 or > (int)FlagmanMode.GameOver || sequence.Length != FlagmanConstants.StoredFlags || sequence.Any(value => value > 4)
            || values[0] is < 0 or > 99 || values[1] is < 0 or > 99 || values[2] is < 0 or > 99 || values[3] is < 0 or > 3
            || values[4] is < 0 or > 100 || values[5] is < 0 or > 4 || values[6] is < 0 or > 15 || values[7] is < 0 or > 5
            || values[8] is < 0 or > 10000 || values[9] is < 0 or > 15 || values[10] is < 0 or >= 43200 || values[11] is < 0 or >= 60
            || values[12] is < 0 or > 360 || values[13] is < 0 or > FlagmanConstants.SampleRate || values[14] is < 0 or > 3000
            || values[15] is < 0 or >= FlagmanConstants.SampleRate * 2 || pad > 15 || panel > 15 || previousPad > 15 || previousPanel > 15
            || elapsed < 0 || response < 0 || response > FlagmanConstants.GameAResponseSamples) throw new InvalidDataException();
        _mode = (FlagmanMode)mode; sequence.CopyTo(_sequence, 0);
        _score = values[0]; _bestA = values[1]; _bestB = values[2]; _lives = values[3]; _position = values[4]; _target = values[5];
        _shownFlags = values[6]; _bars = values[7]; _phaseFrames = values[8]; _settingRepeat = values[9]; _clockSeconds = values[10];
        _clockFrames = values[11]; _idleSeconds = values[12]; _toneSamples = values[13]; _toneFrequency = values[14]; _tonePhase = values[15];
        _gameB = gameB; _replayRound = replay; _stopped = stopped; _pad = pad; _panel = panel; _previousPad = previousPad; _previousPanel = previousPanel;
        _elapsedSamples = elapsed; _responseSamples = response; audio.CopyTo(_audio, 0); _dirty = true; RenderVideo();
    }
}
