using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.MarioTheJuggler.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.MarioTheJuggler;

internal sealed partial class MarioTheJugglerBoard
{
    // MB-108 : heure 18..1D, alarme 08..0B ; PM est le bit 1 des dizaines d'heures.
    internal int ReadClockSeconds() => ReadTime(0x18, true);
    internal int ReadAlarmSeconds() => ReadTime(0x08, false);
    internal bool AlarmEnabled => (_chip.CaptureDataMemory()[0x0f] & 4) != 0;
    private int ReadTime(int start, bool seconds)
    {
        var memory = _chip.CaptureDataMemory();
        var hour = (memory[start] & 1) * 10 + memory[start + 1];
        return (hour % 12 + ((memory[start] & 2) != 0 ? 12 : 0)) * 3600
            + (memory[start + 2] * 10 + memory[start + 3]) * 60
            + (seconds ? memory[start + 4] * 10 + memory[start + 5] : 0);
    }
    private void WriteTime(int start, int seconds, bool includeSeconds)
    {
        var memory = _chip.CaptureDataMemory();
        var hour = seconds / 3600 % 12;
        if (hour == 0) hour = 12;
        memory[start] = (byte)(hour / 10 | (seconds >= 43200 ? 2 : 0));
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
            using var reader = NintendoMachineState.Open(File.ReadAllBytes(path), MarioTheJugglerConstants.Model + ".clock");
            if (reader.ReadInt32() != 1) throw new InvalidDataException();
            var seconds = reader.ReadInt32(); var phase = reader.ReadInt32();
            var utc = reader.ReadInt64(); var alarm = reader.ReadInt32(); var enabled = reader.ReadBoolean();
            NintendoMachineState.End(reader);
            if (seconds is < 0 or >= 86400 || phase is < 0 or >= MarioTheJugglerConstants.OscillatorHz
                || utc < DateTime.MinValue.Ticks || utc > DateTime.MaxValue.Ticks
                || alarm is < 0 or >= 86400) throw new InvalidDataException();
            var elapsed = Math.Max(0, DateTimeOffset.UtcNow.UtcTicks - utc);
            var fractional = elapsed % TimeSpan.TicksPerSecond * MarioTheJugglerConstants.OscillatorHz / TimeSpan.TicksPerSecond + phase;
            seconds = (int)((seconds + elapsed / TimeSpan.TicksPerSecond % 86400
                + fractional / MarioTheJugglerConstants.OscillatorHz) % 86400);
            // Retour au mode heure par son entrée physique, sans simuler une partie hors session.
            _panel = 1; _chip.SetWakeup(true); _chip.Advance(4096);
            _panel = 0; _chip.SetWakeup(false); _chip.Advance(4096);
            WriteTime(0x18, seconds, true); WriteTime(0x08, alarm, false);
            var memory = _chip.CaptureDataMemory();
            memory[0x0f] = (byte)((memory[0x0f] & ~4) | (enabled ? 4 : 0));
            _chip.RestoreDataMemory(memory);
            _chip.RestoreDividerPhase((int)(fractional % MarioTheJugglerConstants.OscillatorHz));
            _frameSegments.CopyTo(_visibleSegments, 0); _visibleL = _frameL; _visibleX = _frameX;
            _dirty = true; RenderVideo();
        }
        _clockDirectory = root;
    }
    private void SavePersistentClock()
    {
        if (_clockDirectory is null) return;
        var data = NintendoMachineState.Capture(MarioTheJugglerConstants.Model + ".clock", writer =>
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
