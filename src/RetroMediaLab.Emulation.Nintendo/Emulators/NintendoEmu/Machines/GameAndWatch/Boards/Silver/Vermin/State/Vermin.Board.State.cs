using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin.Enums;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin;
internal sealed partial class VerminBoard
{
    bool INintendoMachine.SupportsSaveStates => true;
    byte[] INintendoMachine.SaveState() => NintendoMachineState.Capture(VerminConstants.Model, writer =>
    {
        writer.Write(1); writer.Write((int)_mode);
        foreach(var value in new[] {_score, _bestA, _bestB, _lives, _pose, _phaseFrames, _settingRepeat, _clockSeconds, _clockFrames, _idleSeconds, _toneSamples, _toneFrequency, _tonePhase, _stepClock, _speedMs, _missLane, _hitFrames, _hitSide, _spawnTrigger, _concurrency}) writer.Write(value);
        writer.Write(_gameB); writer.Write(_stopped); writer.Write(_pad); writer.Write(_panel);
        writer.Write(_previousPad); writer.Write(_previousPanel); writer.Write(_random); writer.Write(_elapsedSamples);
        writer.Write(_lanes);
        foreach(var sample in _audio) writer.Write(sample);
    });
    void INintendoMachine.LoadState(ReadOnlySpan<byte> state)
    {
        using var reader = NintendoMachineState.Open(state,VerminConstants.Model);
        if(reader.ReadInt32()!=1) throw new InvalidDataException();
        var mode=reader.ReadInt32(); var values=new int[20]; for(var i=0;i<values.Length;i++) values[i]=reader.ReadInt32();
        var gameB=reader.ReadBoolean(); var stopped=reader.ReadBoolean(); var pad=reader.ReadUInt32(); var panel=reader.ReadUInt32();
        var previousPad=reader.ReadUInt32(); var previousPanel=reader.ReadUInt32(); var random=reader.ReadUInt32(); var elapsed=reader.ReadInt64();
        var lanes = reader.ReadBytes(5); if(lanes.Length != 5 || lanes.Any(value => value > 31)) throw new InvalidDataException();
        var audio=new short[_audio.Length]; for(var i=0;i<audio.Length;i++) audio[i]=reader.ReadInt16(); NintendoMachineState.End(reader);
        if(mode<0 || mode>(int)VerminMode.GameOver || values.Any(value=>value < -1 || value > 100000)
            || values[0]<0 || values[0]>999 || values[1]<0 || values[1]>999 || values[2]<0 || values[2]>999 || values[3]<0 || values[3]>3
            || values[4]<0 || values[4]>2 || values[7]<0 || values[7]>=43200 || values[8]<0 || values[8]>=60
            || values[10]<0 || values[10]>VerminConstants.SampleRate || values[11]<0 || values[11]>20000 || values[12]<0 || values[12]>=VerminConstants.SampleRate*2
            || pad>3 || panel>15 || previousPad>3 || previousPanel>15 || random==0 || elapsed<0) throw new InvalidDataException();
        _mode=(VerminMode)mode;
        _score=values[0]; _bestA=values[1]; _bestB=values[2]; _lives=values[3]; _pose=values[4]; _phaseFrames=values[5]; _settingRepeat=values[6]; _clockSeconds=values[7]; _clockFrames=values[8]; _idleSeconds=values[9]; _toneSamples=values[10]; _toneFrequency=values[11]; _tonePhase=values[12]; _stepClock=values[13]; _speedMs=values[14]; _missLane=values[15]; _hitFrames=values[16]; _hitSide=values[17]; _spawnTrigger=values[18]; _concurrency=values[19];
        _gameB=gameB; _stopped=stopped; _pad=pad; _panel=panel; _previousPad=previousPad; _previousPanel=previousPanel; _random=random; _elapsedSamples=elapsed;
        lanes.CopyTo(_lanes,0); audio.CopyTo(_audio,0); _dirty=true; RenderVideo();
    }
}
