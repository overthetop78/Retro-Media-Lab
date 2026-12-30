using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.MariosCementFactory.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.MariosCementFactory;

internal sealed partial class MariosCementFactoryBoard
{
    bool INintendoMachine.SupportsSaveStates => true;
    byte[] INintendoMachine.SaveState()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return NintendoMachineState.Capture(MariosCementFactoryConstants.Model, writer =>
        {
            writer.Write(1);
            var cpu = _chip.CaptureState(); writer.Write(cpu.Length); writer.Write(cpu);
            writer.Write(_oscillatorPhase); writer.Write(_elapsedSamples);
            writer.Write(_pad); writer.Write(_panel); writer.Write(_previousPanel); writer.Write(_stopped);
            writer.Write(_frameL); writer.Write(_frameX); writer.Write(_visibleL); writer.Write(_visibleX);
            writer.Write(_lcdCharge); writer.Write(_frameSegments); writer.Write(_visibleSegments);
            foreach (var sample in _audio) writer.Write(sample);
        });
    }
    void INintendoMachine.LoadState(ReadOnlySpan<byte> state)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        using var reader = NintendoMachineState.Open(state, MariosCementFactoryConstants.Model);
        var version = reader.ReadInt32();
        if (version != 1) throw new InvalidDataException();
        var size = reader.ReadInt32();
        if (size is < 1 or > 4096) throw new InvalidDataException();
        var cpu = reader.ReadBytes(size);
        if (cpu.Length != size) throw new InvalidDataException();
        var phase = reader.ReadInt32(); var elapsed = reader.ReadInt64();
        var pad = reader.ReadUInt32(); var panel = reader.ReadUInt32(); var previousPanel = reader.ReadUInt32();
        var stoppedByte = reader.ReadByte();
        var frameL = reader.ReadInt32(); var frameX = reader.ReadInt32();
        var visibleL = reader.ReadInt32(); var visibleX = reader.ReadInt32();
        if (phase is < 0 or >= MariosCementFactoryConstants.SampleRate || elapsed < 0 || pad > 7 || panel > 31
            || previousPanel > 31 || stoppedByte > 1 || frameL is < 0 or > 15 || frameX is < 0 or > 15
            || visibleL is < 0 or > 15 || visibleX is < 0 or > 15) throw new InvalidDataException();
        var charge = reader.ReadBytes(136); var frame = reader.ReadBytes(32); var visible = reader.ReadBytes(32);
        if (charge.Length != 136 || frame.Length != 32 || visible.Length != 32) throw new InvalidDataException();
        foreach (var value in charge) if (value > MariosCementFactoryConstants.LcdMaximumCharge) throw new InvalidDataException();
        foreach (var value in frame) if (value > 15) throw new InvalidDataException();
        foreach (var value in visible) if (value > 15) throw new InvalidDataException();
        var audio = new short[_audio.Length];
        for (var index = 0; index < audio.Length; index++) audio[index] = reader.ReadInt16();
        NintendoMachineState.End(reader);
        _chip.RestoreState(cpu);
        _oscillatorPhase = phase; _elapsedSamples = elapsed; _pad = pad; _panel = panel;
        _previousPanel = previousPanel; _stopped = stoppedByte != 0;
        _frameL = frameL; _frameX = frameX; _visibleL = visibleL; _visibleX = visibleX;
        charge.CopyTo(_lcdCharge, 0); frame.CopyTo(_frameSegments, 0); visible.CopyTo(_visibleSegments, 0);
        audio.CopyTo(_audio, 0); _dirty = true; RenderVideo();
    }
}
