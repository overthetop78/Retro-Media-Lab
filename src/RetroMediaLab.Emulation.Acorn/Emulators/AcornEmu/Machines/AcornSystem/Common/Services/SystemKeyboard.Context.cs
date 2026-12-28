using System.IO;
using System.Text.Json;
using SystemKeyboardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Constants.SystemKeyboardConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services;

internal sealed partial class SystemKeyboard
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = SystemKeyboardConstants.StateVersion,
        OutputCircuit = _outputCircuit?.SaveContext(),
        Active = _active,
        CapsLock = _capsLock,
        ShiftLock = _shiftLock,
        AsciiKeyboard = _asciiKeyboard,
        Selection = _selection,
        Matrix = _matrix,
        KeysSnapshot = _keys.OrderBy(key => key).ToArray(),
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.KeysSnapshot is null || (_outputCircuit is null) != (s.OutputCircuit is null) ||
            (_outputCircuit is not null && !_outputCircuit.CanLoadContext(s.OutputCircuit)) || s.Version != SystemKeyboardConstants.StateVersion ||
            s.AsciiKeyboard != _asciiKeyboard ||
            s.Matrix is null || s.Matrix.Length != _matrix.Length ||
            s.KeysSnapshot is null ||
            s.KeysSnapshot.Any(key => !Enum.IsDefined(key)) ||
            !Enum.IsDefined(s.Active)) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _active = s.Active;
        _capsLock = s.CapsLock;
        _shiftLock = s.ShiftLock;
        _selection = s.Selection;
        s.Matrix.CopyTo(_matrix, 0);
        _keys = new HashSet<EmulationKey>(s.KeysSnapshot);
        if (_outputCircuit is not null) _outputCircuit.LoadContext(s.OutputCircuit);
    }
}
