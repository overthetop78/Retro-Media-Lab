using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire.Enums;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire;
internal sealed partial class FireBoard
{
    bool INintendoMachine.SupportsSaveStates => true;
    byte[] INintendoMachine.SaveState() => NintendoMachineState.Capture(FireConstants.Model, writer =>
    {
        writer.Write(1); writer.Write((int)_mode);
        foreach(var value in new[] {_score, _bestA, _bestB, _lives, _pose, _phaseFrames, _settingRepeat, _clockSeconds, _clockFrames, _idleSeconds, _toneSamples, _toneFrequency, _tonePhase, _stepClock, _speedMs, _gap, _sequence, _missLane, _flashFrames}) writer.Write(value);
        writer.Write(_gameB); writer.Write(_stopped); writer.Write(_pad); writer.Write(_panel);
        writer.Write(_previousPad); writer.Write(_previousPanel); writer.Write(_random); writer.Write(_elapsedSamples);
        foreach(var value in _jumpers) writer.Write(value); foreach(var value in _caught) writer.Write(value);
        foreach(var sample in _audio) writer.Write(sample);
    });
    void INintendoMachine.LoadState(ReadOnlySpan<byte> state)
    {
        using var reader = NintendoMachineState.Open(state,FireConstants.Model);
        if(reader.ReadInt32()!=1) throw new InvalidDataException();
        var mode=reader.ReadInt32(); var values=new int[19]; for(var i=0;i<values.Length;i++) values[i]=reader.ReadInt32();
        var gameB=reader.ReadBoolean(); var stopped=reader.ReadBoolean(); var pad=reader.ReadUInt32(); var panel=reader.ReadUInt32();
        var previousPad=reader.ReadUInt32(); var previousPanel=reader.ReadUInt32(); var random=reader.ReadUInt32(); var elapsed=reader.ReadInt64();
        var jumpers = new bool[24]; for(var i=0;i<24;i++) jumpers[i]=reader.ReadBoolean(); var caught = new bool[3]; for(var i=0;i<3;i++) caught[i]=reader.ReadBoolean();
        var audio=new short[_audio.Length]; for(var i=0;i<audio.Length;i++) audio[i]=reader.ReadInt16(); NintendoMachineState.End(reader);
        if(mode<0 || mode>(int)FireMode.GameOver || values.Any(value=>value < -1 || value > 100000)
            || values[0]<0 || values[0]>999 || values[1]<0 || values[1]>999 || values[2]<0 || values[2]>999 || values[3]<0 || values[3]>3
            || values[4]<0 || values[4]>2 || values[7]<0 || values[7]>=43200 || values[8]<0 || values[8]>=60
            || values[10]<0 || values[10]>FireConstants.SampleRate || values[11]<0 || values[11]>20000 || values[12]<0 || values[12]>=FireConstants.SampleRate*2
            || pad>3 || panel>15 || previousPad>3 || previousPanel>15 || random==0 || elapsed<0) throw new InvalidDataException();
        _mode=(FireMode)mode;
        _score=values[0]; _bestA=values[1]; _bestB=values[2]; _lives=values[3]; _pose=values[4]; _phaseFrames=values[5]; _settingRepeat=values[6]; _clockSeconds=values[7]; _clockFrames=values[8]; _idleSeconds=values[9]; _toneSamples=values[10]; _toneFrequency=values[11]; _tonePhase=values[12]; _stepClock=values[13]; _speedMs=values[14]; _gap=values[15]; _sequence=values[16]; _missLane=values[17]; _flashFrames=values[18];
        _gameB=gameB; _stopped=stopped; _pad=pad; _panel=panel; _previousPad=previousPad; _previousPanel=previousPanel; _random=random; _elapsedSamples=elapsed;
        jumpers.CopyTo(_jumpers,0); caught.CopyTo(_caught,0); audio.CopyTo(_audio,0); _dirty=true; RenderVideo();
    }
}
