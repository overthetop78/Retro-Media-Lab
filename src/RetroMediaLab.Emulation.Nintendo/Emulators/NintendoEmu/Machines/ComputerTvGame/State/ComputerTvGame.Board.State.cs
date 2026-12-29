using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Contracts;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame;
internal sealed partial class ComputerTvGameBoard
{
    bool INintendoMachine.SupportsSaveStates => true;
    byte[] INintendoMachine.SaveState() => NintendoMachineState.Capture(ComputerTvGameConfigurationConstants.Model, writer =>
    {
        writer.Write(_input);
        writer.Write(_soundData);
        writer.Write(_cycleDebt);
        writer.Write(_samplePhase);
        writer.Write(_beeperCycles);
        writer.Write(_beeperDivider);
        writer.Write(_beeperPhase);
        writer.Write(_stopped);
        writer.Write(System.Security.Cryptography.SHA256.HashData(_rom));
        NintendoMachineState.WriteBlob(writer, _ram); NintendoMachineState.WriteBlob(writer, _videoRam);
        var cpu = _cpu.CaptureContext(); writer.Write(cpu.A);
        writer.Write(cpu.B);
        writer.Write(cpu.C);
        writer.Write(cpu.D);
        writer.Write(cpu.E);
        writer.Write(cpu.H);
        writer.Write(cpu.L);
        writer.Write(cpu.Flags);
        writer.Write(cpu.ProgramCounter);
        writer.Write(cpu.StackPointer);
        writer.Write(cpu.Halted);
        writer.Write(cpu.InterruptEnabled);
        writer.Write(cpu.EnableDelay);
        writer.Write(cpu.InterruptLine);
        writer.Write(cpu.InterruptInstruction);
        foreach (var sample in _audio) writer.Write(sample);
    });
    void INintendoMachine.LoadState(ReadOnlySpan<byte> state)
    {
        using var reader = NintendoMachineState.Open(state, ComputerTvGameConfigurationConstants.Model);
        var savedinput = reader.ReadByte();
        var savedsoundData = reader.ReadByte();
        var savedcycleDebt = reader.ReadInt32();
        var savedsamplePhase = reader.ReadInt32();
        var savedbeeperCycles = reader.ReadInt32();
        var savedbeeperDivider = reader.ReadInt32();
        var savedbeeperPhase = reader.ReadInt32();
        var savedstopped = reader.ReadBoolean();
        if (!reader.ReadBytes(System.Security.Cryptography.SHA256.HashSizeInBytes).AsSpan().SequenceEqual(System.Security.Cryptography.SHA256.HashData(_rom))) throw new InvalidDataException();
        var ram = NintendoMachineState.ReadBlob(reader); var videoRam = NintendoMachineState.ReadBlob(reader);
        if (ram.Length != _ram.Length || videoRam.Length != _videoRam.Length || savedbeeperDivider <= 0 || savedsamplePhase < 0 || savedsamplePhase >= ComputerTvGameBoardConstants.SampleRate) throw new InvalidDataException();
        var cpu = new M58710SContext(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadUInt16(), reader.ReadUInt16(), reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadByte(), reader.ReadBoolean(), reader.ReadByte());
        var audio = new short[_audio.Length]; for (var index = 0; index < audio.Length; index++) audio[index] = reader.ReadInt16();
        NintendoMachineState.End(reader);
        ram.CopyTo(_ram, 0); videoRam.CopyTo(_videoRam, 0); audio.CopyTo(_audio, 0); _cpu.RestoreContext(cpu); _video.RunFrame();
        _input = savedinput;
        _soundData = savedsoundData;
        _cycleDebt = savedcycleDebt;
        _samplePhase = savedsamplePhase;
        _beeperCycles = savedbeeperCycles;
        _beeperDivider = savedbeeperDivider;
        _beeperPhase = savedbeeperPhase;
        _stopped = savedstopped;
    }
}
