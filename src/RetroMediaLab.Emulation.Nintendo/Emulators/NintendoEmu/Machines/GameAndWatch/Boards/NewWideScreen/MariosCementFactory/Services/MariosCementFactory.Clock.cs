using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.MariosCementFactory.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.MariosCementFactory;

internal sealed partial class MariosCementFactoryBoard
{
    // L'indicateur PM est le bit 3 du quartet des dizaines d'heures.
    // Les autres chiffres sont les données décimales du programme fixe.
    internal int ReadClockSeconds() => ReadTime(0x14, includeSeconds: true);
    internal int ReadAlarmSeconds() => ReadTime(0x54, includeSeconds: false);
    internal bool AlarmEnabled => (_chip.CaptureDataMemory()[0x0f] & 4) != 0;

    private int ReadTime(int start, bool includeSeconds)
    {
        var memory = _chip.CaptureDataMemory();
        var hour = (memory[start] & 1) * 10 + memory[start + 1];
        var minute = memory[start + 2] * 10 + memory[start + 3];
        return (hour % 12 + ((memory[start] & 8) != 0 ? 12 : 0)) * 3600
            + minute * 60 + (includeSeconds ? memory[start + 4] * 10 + memory[start + 5] : 0);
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
        if (!includeSeconds) { _chip.RestoreDataMemory(memory); return; }
        memory[start + 4] = (byte)(seconds / 10 % 6);
        memory[start + 5] = (byte)(seconds % 10);
        _chip.RestoreDataMemory(memory);
    }

    private void WriteDecimal(int start, int points)
    {
        var memory = _chip.CaptureDataMemory();
        var value = points;
        for (var index = 3; index >= 0; index--)
        {
            memory[start + index] = (byte)(value % 10);
            value /= 10;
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
            using var reader = NintendoMachineState.Open(File.ReadAllBytes(path), MariosCementFactoryConstants.Model + ".clock");
            if (reader.ReadInt32() != 1) throw new InvalidDataException();
            var seconds = reader.ReadInt32();
            var phase = reader.ReadInt32();
            var utc = reader.ReadInt64();
            var bestA = reader.ReadInt32();
            var bestB = reader.ReadInt32();
            var alarm = reader.ReadInt32();
            var enabled = reader.ReadBoolean();
            NintendoMachineState.End(reader);
            if (seconds is < 0 or >= 86400 || phase is < 0 or >= MariosCementFactoryConstants.OscillatorHz
                || utc < DateTime.MinValue.Ticks || utc > DateTime.MaxValue.Ticks
                || bestA is < 0 or > MariosCementFactoryConstants.MaximumScore
                || bestB is < 0 or > MariosCementFactoryConstants.MaximumScore
                || alarm is < 0 or >= 86400) throw new InvalidDataException();
            var elapsed = Math.Max(0, DateTimeOffset.UtcNow.UtcTicks - utc);
            var fractional = elapsed % TimeSpan.TicksPerSecond * MariosCementFactoryConstants.OscillatorHz
                / TimeSpan.TicksPerSecond + phase;
            seconds = (int)((seconds + elapsed / TimeSpan.TicksPerSecond % 86400
                + fractional / MariosCementFactoryConstants.OscillatorHz) % 86400);
            WriteTime(0x14, seconds, includeSeconds: true);
            WriteTime(0x54, alarm, includeSeconds: false);
            WriteDecimal(0x50, bestA); WriteDecimal(0x10, bestB);
            _chip.RestoreDividerPhase(0);
            var memory = _chip.CaptureDataMemory();
            // Réouverture sur l'heure : ces indicateurs appartiennent aux
            // routines ML-102, et non à une configuration de jeu interchangeable.

            memory[0x0f] = (byte)(enabled ? 4 : 0);
            memory[0x3e] = 0; memory[0x3f] = 1;
            _chip.RestoreDataMemory(memory);
            _panel = 1; _chip.SetWakeup(true); _chip.Advance(2048);
            _panel = 0; _chip.SetWakeup(false); _chip.Advance(2048);
            _chip.RestoreDividerPhase((int)(fractional % MariosCementFactoryConstants.OscillatorHz));
            _frameSegments.CopyTo(_visibleSegments, 0);
            _visibleL = _frameL; _visibleX = _frameX;
            _dirty = true; RenderVideo();
        }
        _clockDirectory = root;
    }

    private void SavePersistentClock()
    {
        if (_clockDirectory is null) return;
        var data = NintendoMachineState.Capture(MariosCementFactoryConstants.Model + ".clock", writer =>
        {
            writer.Write(1);
            writer.Write((ReadClockSeconds() + (_chip.DividerOverflowPending ? 1 : 0)) % 86400);
            writer.Write(_chip.DividerPhase);
            writer.Write(DateTimeOffset.UtcNow.UtcTicks);
            writer.Write(BestA); writer.Write(BestB);
            writer.Write(ReadAlarmSeconds()); writer.Write(AlarmEnabled);
        });
        Directory.CreateDirectory(_clockDirectory);
        File.WriteAllBytes(Path.Combine(_clockDirectory, "clock.bin"), data);
    }
}
