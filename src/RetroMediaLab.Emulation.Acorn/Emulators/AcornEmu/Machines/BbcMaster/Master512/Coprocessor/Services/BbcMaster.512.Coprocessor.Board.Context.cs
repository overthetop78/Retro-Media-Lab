using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512.Coprocessor.Constants;
using RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Contracts;
using RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using System.Collections.Concurrent;
using System.Threading;
using System.Runtime.ExceptionServices;
using Master512BoardContextConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512.Coprocessor.Constants.Master512BoardContextConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512.Coprocessor.Services;

internal sealed partial class Master512Board
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Master512BoardContextConstants.StateVersion,
        Refresh = _refresh.SaveContext(),
        Ram = _ram,
        Rom = _rom,
        Cpu = _cpu.SaveContext(),
        Target = _target,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Master512BoardContextConstants.StateVersion ||
            s.Refresh is null || !_refresh.CanLoadContext(s.Refresh) ||
            s.Ram is null || s.Ram.Length != _ram.Length ||
            s.Rom is null || s.Rom.Length != _rom.Length ||
            !s.Rom.AsSpan().SequenceEqual(_rom) ||
            s.Cpu is null || !_cpu.CanLoadContext(s.Cpu)) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _refresh.LoadContext(s.Refresh);
        s.Ram.CopyTo(_ram, 0);
        _cpu.LoadContext(s.Cpu);
        _target = s.Target;
    }
}
