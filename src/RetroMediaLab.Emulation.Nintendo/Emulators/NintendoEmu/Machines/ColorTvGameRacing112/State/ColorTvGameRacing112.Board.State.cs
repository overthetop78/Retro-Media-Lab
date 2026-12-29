using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Functions;
using Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants.Racing112ConfigurationConstants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112;
internal sealed partial class ColorTvGameRacing112Board
{
    bool INintendoMachine.SupportsSaveStates => true;
    byte[] INintendoMachine.SaveState() => NintendoMachineState.Capture(Settings.Model, writer =>
    {
        writer.Write(_previousOptions);
        writer.Write(_previousDriver);
        writer.Write(_left);
        writer.Write(_right);
        writer.Write(_highGear);
        writer.Write(_resetPulse);
        writer.Write(_stopped);
        NintendoMachineState.WriteOptions(writer, _runtimeOptions); NintendoMachineState.WriteBlob(writer, _chip.CaptureState());
    });
    void INintendoMachine.LoadState(ReadOnlySpan<byte> state)
    {
        using var reader = NintendoMachineState.Open(state, Settings.Model);
        var savedpreviousOptions = reader.ReadUInt32();
        var savedpreviousDriver = reader.ReadUInt32();
        var savedleft = reader.ReadInt16();
        var savedright = reader.ReadInt16();
        var savedhighGear = reader.ReadBoolean();
        var savedresetPulse = reader.ReadBoolean();
        var savedstopped = reader.ReadBoolean();
        var options = NintendoMachineState.ReadOptions(reader, Racing112Configuration.Defaults);
        _ = Racing112Configuration.Read(options); var chip = NintendoMachineState.ReadBlob(reader);
        NintendoMachineState.End(reader);
        _chip.RestoreState(chip); _runtimeOptions.Clear(); foreach (var item in options) _runtimeOptions.Add(item.Key, item.Value);
        _input = EmulationInputSnapshot.Empty;
        _previousOptions = savedpreviousOptions;
        _previousDriver = savedpreviousDriver;
        _left = savedleft;
        _right = savedright;
        _highGear = savedhighGear;
        _resetPulse = savedresetPulse;
        _stopped = savedstopped;
    }
}
