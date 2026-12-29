using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman;
internal sealed partial class FlagmanBoard
{
    internal int ReadClockSeconds() => _clockSeconds;
    private void ShowClock() { _mode = FlagmanMode.Clock; _shownFlags = _bars = 0; _dirty = true; }
    private void AdvanceClock()
    {
        if (_mode == FlagmanMode.SettingClock || ++_clockFrames < FlagmanConstants.FrameRate) return;
        _clockFrames = 0; _clockSeconds = (_clockSeconds + 1) % 43200;
        if (_mode == FlagmanMode.GameOver && --_idleSeconds <= 0) ShowClock();
        if (_mode == FlagmanMode.Clock) _dirty = true;
    }
    void INintendoMachine.ConfigurePersistentStorage(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory)) return;
        var root = Path.GetFullPath(directory); var path = Path.Combine(root, "clock.bin");
        if (File.Exists(path))
        {
            using var reader = NintendoMachineState.Open(File.ReadAllBytes(path), FlagmanConstants.Model + ".clock");
            if (reader.ReadInt32() != 1) throw new InvalidDataException();
            var seconds = reader.ReadInt32(); var utc = reader.ReadInt64(); var bestA = reader.ReadInt32(); var bestB = reader.ReadInt32();
            NintendoMachineState.End(reader);
            if (seconds is < 0 or >= 43200 || utc < DateTime.MinValue.Ticks || utc > DateTime.MaxValue.Ticks || bestA is < 0 or > 99 || bestB is < 0 or > 99) throw new InvalidDataException();
            var elapsed = Math.Max(0, DateTimeOffset.UtcNow.UtcTicks - utc) / TimeSpan.TicksPerSecond;
            _clockSeconds = (int)((seconds + elapsed % 43200) % 43200); _bestA = bestA; _bestB = bestB; ShowClock(); RenderVideo();
        }
        _clockDirectory = root;
    }
    private void SavePersistentClock()
    {
        if (_clockDirectory is null) return;
        var data = NintendoMachineState.Capture(FlagmanConstants.Model + ".clock", writer =>
        {
            writer.Write(1); writer.Write(_clockSeconds); writer.Write(DateTimeOffset.UtcNow.UtcTicks); writer.Write(_bestA); writer.Write(_bestB);
        });
        Directory.CreateDirectory(_clockDirectory); File.WriteAllBytes(Path.Combine(_clockDirectory, "clock.bin"), data);
    }
}
