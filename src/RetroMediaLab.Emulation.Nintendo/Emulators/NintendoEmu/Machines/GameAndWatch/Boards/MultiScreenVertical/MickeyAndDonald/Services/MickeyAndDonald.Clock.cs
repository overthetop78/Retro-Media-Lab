using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.MickeyAndDonald.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.MickeyAndDonald.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.MickeyAndDonald;
internal sealed partial class MickeyAndDonaldBoard
{
    internal int ReadClockSeconds() => _clockSeconds;
    internal int ReadAlarmSeconds() => _alarmSeconds;
    internal bool AlarmEnabled => _alarmEnabled;
    internal bool AlarmRinging => _alarmFrames > 0;
    private void ShowClock() { _mode = MickeyAndDonaldMode.Clock; _dirty = true; }
    private void AdvanceClock()
    {
        if (_alarmFrames > 0) { _alarmFrames--; _dirty = true; if (_mode is MickeyAndDonaldMode.Clock or MickeyAndDonaldMode.SettingAlarm && _alarmFrames % 30 == 0) Tone(2048, 100); }
        if (_mode == MickeyAndDonaldMode.SettingClock || ++_clockFrames < MickeyAndDonaldConstants.FrameRate) return;
        _clockFrames = 0; _clockSeconds = (_clockSeconds + 1) % 86400;
        if (_alarmEnabled && _clockSeconds == _alarmSeconds) _alarmFrames = 60 * MickeyAndDonaldConstants.FrameRate;
        if (_mode == MickeyAndDonaldMode.GameOver && --_idleSeconds <= 0) ShowClock();
        if (_mode == MickeyAndDonaldMode.Clock || _doubleScore) _dirty = true;
    }
    void INintendoMachine.ConfigurePersistentStorage(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory)) return;
        var root = Path.GetFullPath(directory); var path = Path.Combine(root, "clock.bin");
        if (File.Exists(path))
        {
            using var reader = NintendoMachineState.Open(File.ReadAllBytes(path), MickeyAndDonaldConstants.Model + ".clock");
            if (reader.ReadInt32() != 1) throw new InvalidDataException();
            var seconds = reader.ReadInt32(); var utc = reader.ReadInt64(); var bestA = reader.ReadInt32(); var bestB = reader.ReadInt32(); var alarm = reader.ReadInt32(); var alarmEnabled = reader.ReadBoolean();
            NintendoMachineState.End(reader);
            if (alarm is < 0 or >= 86400 || seconds is < 0 or >= 86400 || utc < DateTime.MinValue.Ticks || utc > DateTime.MaxValue.Ticks || bestA is < 0 or > 999 || bestB is < 0 or > 999) throw new InvalidDataException();
            var elapsed = Math.Max(0, DateTimeOffset.UtcNow.UtcTicks - utc) / TimeSpan.TicksPerSecond;
            _clockSeconds = (int)((seconds + elapsed % 86400) % 86400); _bestA = bestA; _bestB = bestB; _alarmSeconds = alarm; _alarmEnabled = alarmEnabled; ShowClock(); RenderVideo();
        }
        _clockDirectory = root;
    }
    private void SavePersistentClock()
    {
        if (_clockDirectory is null) return;
        var data = NintendoMachineState.Capture(MickeyAndDonaldConstants.Model + ".clock", writer =>
        {
            writer.Write(1); writer.Write(_clockSeconds); writer.Write(DateTimeOffset.UtcNow.UtcTicks); writer.Write(_bestA); writer.Write(_bestB); writer.Write(_alarmSeconds); writer.Write(_alarmEnabled);
        });
        Directory.CreateDirectory(_clockDirectory); File.WriteAllBytes(Path.Combine(_clockDirectory, "clock.bin"), data);
    }
}
