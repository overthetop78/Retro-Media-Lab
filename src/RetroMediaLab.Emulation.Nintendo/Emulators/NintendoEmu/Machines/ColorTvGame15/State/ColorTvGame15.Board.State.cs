using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Functions;
using ConfigurationConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Constants.ColorTvGame15ConfigurationConstants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15;
internal sealed partial class ColorTvGame15Board
{
    bool INintendoMachine.SupportsSaveStates => true;
    byte[] INintendoMachine.SaveState() => NintendoMachineState.Capture(ConfigurationConstants.Model, writer =>
    {
        writer.Write(_leftPosition);
        writer.Write(_rightPosition);
        writer.Write(_resetPulse);
        writer.Write(_stopped);
        writer.Write(_previousSwitchButtons);
        NintendoMachineState.WriteOptions(writer, _runtimeOptions); NintendoMachineState.WriteBlob(writer, _chip.CaptureState());
    });
    void INintendoMachine.LoadState(ReadOnlySpan<byte> state)
    {
        using var reader = NintendoMachineState.Open(state, ConfigurationConstants.Model);
        var savedleftPosition = reader.ReadUInt16();
        var savedrightPosition = reader.ReadUInt16();
        var savedresetPulse = reader.ReadBoolean();
        var savedstopped = reader.ReadBoolean();
        var savedpreviousSwitchButtons = reader.ReadUInt32();
        var options = NintendoMachineState.ReadOptions(reader, ColorTvGame15Configuration.Defaults);
        var settings = ColorTvGame15Configuration.Read(options);
        if (settings.Revision != Revision) throw new InvalidDataException();
        var chip = NintendoMachineState.ReadBlob(reader);
        NintendoMachineState.End(reader);
        _chip.RestoreState(chip); _runtimeOptions.Clear(); foreach (var item in options) _runtimeOptions.Add(item.Key, item.Value);
        _runtimeInput = EmulationInputSnapshot.Empty;
        _leftPosition = savedleftPosition;
        _rightPosition = savedrightPosition;
        _resetPulse = savedresetPulse;
        _stopped = savedstopped;
        _previousSwitchButtons = savedpreviousSwitchButtons;
    }
}
