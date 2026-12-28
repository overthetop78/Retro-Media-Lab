using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemCpuClock.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS74A.Services;
using SystemCpuClockConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemCpuClock.Constants.SystemCpuClockConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemCpuClock.Services;

public sealed partial class SystemCpuClockControl
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = SystemCpuClockConstants.StateVersion,
        Ic5 = _ic5.SaveContext(),
        WaitHigh = _waitHigh,
        BusRequestHigh = _busRequestHigh,
        CpuRead = _cpuRead,
        MemoryReady = _memoryReady,
        ClockFrequency = ClockFrequency,
        SelectedClockHigh = SelectedClockHigh,
        CpuClockHigh = CpuClockHigh,
        Ready = Ready,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != SystemCpuClockConstants.StateVersion ||
            s.Ic5 is null || !_ic5.CanLoadContext(s.Ic5) ||
            s.ClockFrequency != ClockFrequency) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _ic5.LoadContext(s.Ic5);
        _waitHigh = s.WaitHigh;
        _busRequestHigh = s.BusRequestHigh;
        _cpuRead = s.CpuRead;
        _memoryReady = s.MemoryReady;
        SelectedClockHigh = s.SelectedClockHigh;
        CpuClockHigh = s.CpuClockHigh;
        Ready = s.Ready;
    }
}
