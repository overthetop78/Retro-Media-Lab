using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge.Enums;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge;
internal sealed partial class JudgeBoard
{
    bool INintendoMachine.SupportsSaveStates => true;
    byte[] INintendoMachine.SaveState() => NintendoMachineState.Capture(JudgeConstants.Model, writer =>
    {
        writer.Write(1); writer.Write((int)_mode);
        foreach(var value in new[] {_score, _bestA, _bestB, _lives, _pose, _phaseFrames, _settingRepeat, _clockSeconds, _clockFrames, _idleSeconds, _toneSamples, _toneFrequency, _tonePhase, _leftScore, _rightScore, _leftNumber, _rightNumber, _roundPhase, _leftAction, _rightAction, _leftFrame, _rightFrame, _aiFrame, _roundFrames, _bars, _idleRounds, _speedMs}) writer.Write(value);
        writer.Write(_gameB); writer.Write(_stopped); writer.Write(_pad); writer.Write(_panel);
        writer.Write(_previousPad); writer.Write(_previousPanel); writer.Write(_random); writer.Write(_elapsedSamples);
        writer.Write(_pad2); writer.Write(_previousPad2);
        foreach(var sample in _audio) writer.Write(sample);
    });
    void INintendoMachine.LoadState(ReadOnlySpan<byte> state)
    {
        using var reader = NintendoMachineState.Open(state,JudgeConstants.Model);
        if(reader.ReadInt32()!=1) throw new InvalidDataException();
        var mode=reader.ReadInt32(); var values=new int[27]; for(var i=0;i<values.Length;i++) values[i]=reader.ReadInt32();
        var gameB=reader.ReadBoolean(); var stopped=reader.ReadBoolean(); var pad=reader.ReadUInt32(); var panel=reader.ReadUInt32();
        var previousPad=reader.ReadUInt32(); var previousPanel=reader.ReadUInt32(); var random=reader.ReadUInt32(); var elapsed=reader.ReadInt64();
        var pad2=reader.ReadUInt32(); var previousPad2=reader.ReadUInt32(); if(pad2>3 || previousPad2>3) throw new InvalidDataException();
        var audio=new short[_audio.Length]; for(var i=0;i<audio.Length;i++) audio[i]=reader.ReadInt16(); NintendoMachineState.End(reader);
        if(mode<0 || mode>(int)JudgeMode.GameOver || values.Any(value=>value < -1 || value > 100000)
            || values[0]<0 || values[0]>999 || values[1]<0 || values[1]>999 || values[2]<0 || values[2]>999 || values[3]<0 || values[3]>3
            || values[4]<0 || values[4]>2 || values[7]<0 || values[7]>=43200 || values[8]<0 || values[8]>=60
            || values[10]<0 || values[10]>JudgeConstants.SampleRate || values[11]<0 || values[11]>20000 || values[12]<0 || values[12]>=JudgeConstants.SampleRate*2
            || pad>3 || panel>15 || previousPad>3 || previousPanel>15 || random==0 || elapsed<0) throw new InvalidDataException();
        _mode=(JudgeMode)mode;
        _score=values[0]; _bestA=values[1]; _bestB=values[2]; _lives=values[3]; _pose=values[4]; _phaseFrames=values[5]; _settingRepeat=values[6]; _clockSeconds=values[7]; _clockFrames=values[8]; _idleSeconds=values[9]; _toneSamples=values[10]; _toneFrequency=values[11]; _tonePhase=values[12]; _leftScore=values[13]; _rightScore=values[14]; _leftNumber=values[15]; _rightNumber=values[16]; _roundPhase=values[17]; _leftAction=values[18]; _rightAction=values[19]; _leftFrame=values[20]; _rightFrame=values[21]; _aiFrame=values[22]; _roundFrames=values[23]; _bars=values[24]; _idleRounds=values[25]; _speedMs=values[26];
        _gameB=gameB; _stopped=stopped; _pad=pad; _panel=panel; _previousPad=previousPad; _previousPanel=previousPanel; _random=random; _elapsedSamples=elapsed;
        _pad2=pad2; _previousPad2=previousPad2; audio.CopyTo(_audio,0); _dirty=true; RenderVideo();
    }
}
