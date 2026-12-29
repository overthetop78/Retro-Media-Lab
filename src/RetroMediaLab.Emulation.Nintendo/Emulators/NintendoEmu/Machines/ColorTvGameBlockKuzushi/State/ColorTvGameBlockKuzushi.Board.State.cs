using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Functions;
using Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants.BlockKuzushiConfigurationConstants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi;
internal sealed partial class ColorTvGameBlockKuzushiBoard
{
    bool INintendoMachine.SupportsSaveStates => true;
    byte[] INintendoMachine.SaveState() => NintendoMachineState.Capture(Settings.Model, writer =>
    {
        writer.Write(_previousOptions);
        writer.Write(_paddle);
        writer.Write(_resetPulse);
        writer.Write(_stopped);
        NintendoMachineState.WriteOptions(writer, _runtimeOptions); NintendoMachineState.WriteBlob(writer, _chip.CaptureState());
    });
    void INintendoMachine.LoadState(ReadOnlySpan<byte> state)
    {
        using var reader = NintendoMachineState.Open(state, Settings.Model);
        var savedpreviousOptions = reader.ReadUInt32();
        var savedpaddle = reader.ReadInt16();
        var savedresetPulse = reader.ReadBoolean();
        var savedstopped = reader.ReadBoolean();
        var options = NintendoMachineState.ReadOptions(reader, BlockKuzushiConfiguration.Defaults);
        _ = BlockKuzushiConfiguration.Read(options); var chip = NintendoMachineState.ReadBlob(reader);
        NintendoMachineState.End(reader);
        _chip.RestoreState(chip); _runtimeOptions.Clear(); foreach (var item in options) _runtimeOptions.Add(item.Key, item.Value);
        _input = EmulationInputSnapshot.Empty;
        _previousOptions = savedpreviousOptions;
        _paddle = savedpaddle;
        _resetPulse = savedresetPulse;
        _stopped = savedstopped;
    }
}
