using System.IO;
using System.Text.Json;
using ElectronUlaConstants = RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants.ElectronUlaConstants;

namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

internal sealed partial class ElectronRamSequencer
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = ElectronUlaConstants.StateVersion, Component = nameof(ElectronRamSequencer),
            Data = _data.SaveContext(),
            Address = _address,
            Row = _row,
            WriteData = _writeData,
            Write = _write,
            Refresh = _refresh,
            Phase = _phase,
            Event = _event,
            Busy = Busy,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != ElectronUlaConstants.StateVersion || s.Component != nameof(ElectronRamSequencer) ||
            s.Data is null || !_data.CanLoadContext(s.Data) ||
            s.Phase < 0 || s.Phase > 8) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        _data.LoadContext(s.Data);
        _address = s.Address;
        _row = s.Row;
        _writeData = s.WriteData;
        _write = s.Write;
        _refresh = s.Refresh;
        _phase = s.Phase;
        _event = s.Event;
        Busy = s.Busy;
    }
}
