using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball;
internal sealed partial class BallBoard
{
    private string? _clockDirectory;
    void INintendoMachine.ConfigurePersistentStorage(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory)) return;
        var clockDirectory = Path.GetFullPath(directory);
        var path = Path.Combine(clockDirectory, BallClockConstants.FileName);
        if (!File.Exists(path)) { _clockDirectory = clockDirectory; return; }
        using var reader = NintendoMachineState.Open(File.ReadAllBytes(path), BallClockConstants.StateIdentity);
        var version = reader.ReadInt32();
        if (version == 1)
        {
            if (reader.ReadBytes(BallClockConstants.LegacyProgramHashBytes).Length != BallClockConstants.LegacyProgramHashBytes) throw new InvalidDataException();
        }
        else if (version != BallClockConstants.Version) throw new InvalidDataException();
        var seconds = reader.ReadInt32(); var utcTicks = reader.ReadInt64();
        NintendoMachineState.End(reader);
        if (seconds is < 0 or >= BallClockConstants.SecondsPerCycle || utcTicks < DateTime.MinValue.Ticks || utcTicks > DateTime.MaxValue.Ticks) throw new InvalidDataException();
        var elapsed = Math.Max(0, DateTimeOffset.UtcNow.UtcTicks - utcTicks) / TimeSpan.TicksPerSecond;
        WriteClockSeconds((int)((seconds + elapsed % BallClockConstants.SecondsPerCycle) % BallClockConstants.SecondsPerCycle));
        ShowClock(); RenderVideo();
        _clockDirectory = clockDirectory;
    }
    private void SavePersistentClock()
    {
        if (_clockDirectory is null) return;
        var seconds = ReadClockSeconds();
        var data = NintendoMachineState.Capture(BallClockConstants.StateIdentity, writer =>
        {
            writer.Write(BallClockConstants.Version);
            writer.Write(seconds); writer.Write(DateTimeOffset.UtcNow.UtcTicks);
        });
        Directory.CreateDirectory(_clockDirectory);
        File.WriteAllBytes(Path.Combine(_clockDirectory, BallClockConstants.FileName), data);
    }
}
