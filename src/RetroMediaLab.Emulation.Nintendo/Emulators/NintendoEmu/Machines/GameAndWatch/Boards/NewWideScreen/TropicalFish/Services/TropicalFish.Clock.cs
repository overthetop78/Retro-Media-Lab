using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.TropicalFish.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.TropicalFish;

internal sealed partial class TropicalFishBoard
{
    // L'indicateur PM est le bit 3 du quartet des dizaines d'heures.
    // Les autres chiffres sont les données décimales du programme fixe.
    internal int ReadClockSeconds() => CaptureClockData().Seconds;
    internal int ReadAlarmSeconds() => CaptureClockData().Alarm;
    internal bool AlarmEnabled => (_chip.CaptureDataMemory()[0x3e] & 1) != 0;

    private int AdvanceToClockBoundary()
    {
        var ticks = 0;
        while (_chip.ProgramCounter is not (0x140 or 0x412))
        {
            _chip.Advance(1);
            if (++ticks == TropicalFishConstants.OscillatorHz * 2)
                throw new InvalidOperationException("TF-104 : frontière de pile non atteinte.");
        }
        return ticks;
    }

    private (int Seconds, int Phase, int Alarm, bool Enabled, int BestA, int BestB) CaptureClockData()
    {
        var phase = _chip.DividerPhase;
        var saved = ((INintendoMachine)this).SaveState();
        try
        {
            // Les échanges heure/alarme du sous-programme 86F sont terminés
            // à l'entrée du tour principal 140 et après la mise en veille 412.
            var ticks = AdvanceToClockBoundary();
            var seconds = (ReadTime(0x14, includeSeconds: true)
                + (_chip.DividerOverflowPending ? 1 : 0)
                - (phase + ticks) / TropicalFishConstants.OscillatorHz + 86400) % 86400;
            return (seconds, phase, ReadTime(0x54, includeSeconds: false), AlarmEnabled, BestA, BestB);
        }
        finally { ((INintendoMachine)this).LoadState(saved); }
    }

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
            using var reader = NintendoMachineState.Open(File.ReadAllBytes(path), TropicalFishConstants.Model + ".clock");
            if (reader.ReadInt32() != 1) throw new InvalidDataException();
            var seconds = reader.ReadInt32();
            var phase = reader.ReadInt32();
            var utc = reader.ReadInt64();
            var bestA = reader.ReadInt32();
            var bestB = reader.ReadInt32();
            var alarm = reader.ReadInt32();
            var enabled = reader.ReadBoolean();
            NintendoMachineState.End(reader);
            if (seconds is < 0 or >= 86400 || phase is < 0 or >= TropicalFishConstants.OscillatorHz
                || utc < DateTime.MinValue.Ticks || utc > DateTime.MaxValue.Ticks
                || bestA is < 0 or > TropicalFishConstants.MaximumScore
                || bestB is < 0 or > TropicalFishConstants.MaximumScore
                || alarm is < 0 or >= 86400) throw new InvalidDataException();
            var elapsed = Math.Max(0, DateTimeOffset.UtcNow.UtcTicks - utc);
            var fractional = elapsed % TimeSpan.TicksPerSecond * TropicalFishConstants.OscillatorHz
                / TimeSpan.TicksPerSecond + phase;
            seconds = (int)((seconds + elapsed / TimeSpan.TicksPerSecond % 86400
                + fractional / TropicalFishConstants.OscillatorHz) % 86400);
            // Initialiser le mode Time par les commandes du TF-104 avant
            // d'appliquer les valeurs persistées ; aucune modification de mode arbitraire.
            _panel = 1; _chip.SetWakeup(true); _chip.Advance(2048);
            _panel = 0; _chip.SetWakeup(false); _chip.Advance(2048);
            AdvanceToClockBoundary();
            WriteTime(0x14, seconds, includeSeconds: true);
            WriteTime(0x54, alarm, includeSeconds: false);
            WriteDecimal(0x50, bestA); WriteDecimal(0x10, bestB);
            var memory = _chip.CaptureDataMemory();
            memory[0x3e] = (byte)((memory[0x3e] & ~1) | (enabled ? 1 : 0));
            _chip.RestoreDataMemory(memory);
            _chip.RestoreDividerPhase((int)(fractional % TropicalFishConstants.OscillatorHz));
            _frameSegments.CopyTo(_visibleSegments, 0);
            _visibleL = _frameL; _visibleX = _frameX;
            _dirty = true; RenderVideo();
        }
        _clockDirectory = root;
    }

    private void SavePersistentClock()
    {
        if (_clockDirectory is null) return;
        var clock = CaptureClockData();
        var data = NintendoMachineState.Capture(TropicalFishConstants.Model + ".clock", writer =>
        {
            writer.Write(1);
            writer.Write(clock.Seconds);
            writer.Write(clock.Phase);
            writer.Write(DateTimeOffset.UtcNow.UtcTicks);
            writer.Write(clock.BestA); writer.Write(clock.BestB);
            writer.Write(clock.Alarm); writer.Write(clock.Enabled);
        });
        Directory.CreateDirectory(_clockDirectory);
        File.WriteAllBytes(Path.Combine(_clockDirectory, "clock.bin"), data);
    }
}
