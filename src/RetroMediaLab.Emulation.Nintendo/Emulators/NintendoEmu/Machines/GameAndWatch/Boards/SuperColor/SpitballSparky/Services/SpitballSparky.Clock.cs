using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.SuperColor.SpitballSparky.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.SuperColor.SpitballSparky;

internal sealed partial class SpitballSparkyBoard
{
    // BU-201 : heure 0A..0F, alarme 1A..1D ; PM est le bit 3 des dizaines d’heures.
    internal int ReadClockSeconds() => ReadTime(0x0a, true);
    internal int ReadAlarmSeconds() => ReadTime(0x1a, false);
    internal bool AlarmEnabled => (_chip.CaptureDataMemory()[0x10] & 8) != 0;
    private int ReadTime(int start, bool seconds)
    {
        var memory = _chip.CaptureDataMemory();
        var hour = (memory[start] & 1) * 10 + memory[start + 1];
        return (hour % 12 + ((memory[start] & 8) != 0 ? 12 : 0)) * 3600
            + (memory[start + 2] * 10 + memory[start + 3]) * 60
            + (seconds ? memory[start + 4] * 10 + memory[start + 5] : 0);
    }
    private void WriteTime(int start, int seconds, bool includeSeconds)
    {
        var memory = _chip.CaptureDataMemory();
        var hour = seconds / 3600 % 12;
        if (hour == 0) hour = 12;
        memory[start] = (byte)(hour / 10 | (seconds >= 43200 ? 8 : 0));
        memory[start + 1] = (byte)(hour % 10);
        memory[start + 2] = (byte)(seconds / 600 % 6);
        memory[start + 3] = (byte)(seconds / 60 % 10);
        if (includeSeconds)
        {
            memory[start + 4] = (byte)(seconds / 10 % 6);
            memory[start + 5] = (byte)(seconds % 10);
        }
        _chip.RestoreDataMemory(memory);
    }
    void INintendoMachine.ConfigurePersistentStorage(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory)) return;
        var root = Path.GetFullPath(directory);
        var path = Path.Combine(root, "clock.bin");
        if (File.Exists(path))
        {
            using var reader = NintendoMachineState.Open(File.ReadAllBytes(path), SpitballSparkyConstants.Model + ".clock");
            if (reader.ReadInt32() != 1) throw new InvalidDataException();
            var seconds = reader.ReadInt32(); var phase = reader.ReadInt32();
            var utc = reader.ReadInt64(); var alarm = reader.ReadInt32(); var enabled = reader.ReadBoolean();
            NintendoMachineState.End(reader);
            if (seconds is < 0 or >= 86400 || phase is < 0 or >= SpitballSparkyConstants.OscillatorHz
                || utc < DateTime.MinValue.Ticks || utc > DateTime.MaxValue.Ticks
                || alarm is < 0 or >= 86400) throw new InvalidDataException();
            var elapsed = Math.Max(0, DateTimeOffset.UtcNow.UtcTicks - utc);
            var fractional = elapsed % TimeSpan.TicksPerSecond * SpitballSparkyConstants.OscillatorHz / TimeSpan.TicksPerSecond + phase;
            seconds = (int)((seconds + elapsed / TimeSpan.TicksPerSecond % 86400
                + fractional / SpitballSparkyConstants.OscillatorHz) % 86400);
            // Retour au mode heure par son entrée physique, sans simuler une partie hors session.
            _panel = 1; _chip.SetWakeup(true); _chip.Advance(4096);
            _panel = 0; _chip.SetWakeup(false); _chip.Advance(4096);
            WriteTime(0x0a, seconds, true); WriteTime(0x1a, alarm, false);
            var memory = _chip.CaptureDataMemory();
            memory[0x10] = (byte)((memory[0x10] & ~8) | (enabled ? 8 : 0));
            _chip.RestoreDataMemory(memory);
            _chip.RestoreDividerPhase((int)(fractional % SpitballSparkyConstants.OscillatorHz));
            _frameSegments.CopyTo(_visibleSegments, 0); _visibleL = _frameL; _visibleX = _frameX;
            _dirty = true; RenderVideo();
        }
        _clockDirectory = root;
    }
    private void SavePersistentClock()
    {
        if (_clockDirectory is null) return;
        var data = NintendoMachineState.Capture(SpitballSparkyConstants.Model + ".clock", writer =>
        {
            writer.Write(1);
            writer.Write((ReadClockSeconds() + (_chip.DividerOverflowPending ? 1 : 0)) % 86400);
            writer.Write(_chip.DividerPhase); writer.Write(DateTimeOffset.UtcNow.UtcTicks);
            writer.Write(ReadAlarmSeconds()); writer.Write(AlarmEnabled);
        });
        Directory.CreateDirectory(_clockDirectory);
        File.WriteAllBytes(Path.Combine(_clockDirectory, "clock.bin"), data);
    }
}
