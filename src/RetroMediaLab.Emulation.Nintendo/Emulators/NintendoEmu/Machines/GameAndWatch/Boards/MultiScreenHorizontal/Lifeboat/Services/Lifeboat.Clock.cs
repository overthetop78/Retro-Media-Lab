using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenHorizontal.Lifeboat.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenHorizontal.Lifeboat;

internal sealed partial class LifeboatBoard
{
    // L'indicateur PM est le bit 3 du quartet des dizaines d'heures.
    // Les autres chiffres sont les données décimales du programme fixe.
    internal int ReadClockSeconds() => ReadTime(0x0a, includeSeconds: true);
    internal int ReadAlarmSeconds() => ReadTime(0x1a, includeSeconds: false);
    internal bool AlarmEnabled => (_chip.CaptureDataMemory()[0x10] & 8) != 0;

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
        for (var index = 2; index >= 0; index--)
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
            using var reader = NintendoMachineState.Open(File.ReadAllBytes(path), LifeboatConstants.Model + ".clock");
            if (reader.ReadInt32() != 1) throw new InvalidDataException();
            var seconds = reader.ReadInt32();
            var phase = reader.ReadInt32();
            var utc = reader.ReadInt64();
            var bestA = reader.ReadInt32();
            var bestB = reader.ReadInt32();
            var alarm = reader.ReadInt32();
            var enabled = reader.ReadBoolean();
            NintendoMachineState.End(reader);
            if (seconds is < 0 or >= 86400 || phase is < 0 or >= LifeboatConstants.OscillatorHz
                || utc < DateTime.MinValue.Ticks || utc > DateTime.MaxValue.Ticks
                || bestA is < 0 or > LifeboatConstants.MaximumScore
                || bestB is < 0 or > LifeboatConstants.MaximumScore
                || alarm is < 0 or >= 86400) throw new InvalidDataException();
            var elapsed = Math.Max(0, DateTimeOffset.UtcNow.UtcTicks - utc);
            var fractional = elapsed % TimeSpan.TicksPerSecond * LifeboatConstants.OscillatorHz
                / TimeSpan.TicksPerSecond + phase;
            seconds = (int)((seconds + elapsed / TimeSpan.TicksPerSecond % 86400
                + fractional / LifeboatConstants.OscillatorHz) % 86400);
            WriteTime(0x0a, seconds, includeSeconds: true);
            WriteTime(0x1a, alarm, includeSeconds: false);
            WriteDecimal(0x4b, bestA); WriteDecimal(0x5b, bestB);
            _chip.RestoreDividerPhase(0);
            var memory = _chip.CaptureDataMemory();
            memory[0x10] = (byte)((memory[0x10] & ~8) | (enabled ? 8 : 0));
            _chip.RestoreDataMemory(memory);
            _panel = 1; _chip.SetWakeup(true); _chip.Advance(2048);
            _panel = 0; _chip.SetWakeup(false); _chip.Advance(2048);
            // Le premier appui Time après ACL remet les secondes à zéro.
            // Appliquer l'heure persistée après cette initialisation du firmware.
            WriteTime(0x0a, seconds, includeSeconds: true);
            _chip.RestoreDividerPhase((int)(fractional % LifeboatConstants.OscillatorHz));
            _frameSegments.CopyTo(_visibleSegments, 0);
            _visibleL = _frameL; _visibleX = _frameX;
            _dirty = true; RenderVideo();
        }
        _clockDirectory = root;
    }

    private void SavePersistentClock()
    {
        if (_clockDirectory is null) return;
        // Le firmware échange temporairement les deux records pendant leur
        // affichage. Lire au début d'une boucle évite de persister cet échange.
        // Le contexte intégral est restauré, y compris les charges de la dalle.
        var seconds = (ReadClockSeconds() + (_chip.DividerOverflowPending ? 1 : 0)) % 86400;
        var phase = _chip.DividerPhase;
        var alarm = ReadAlarmSeconds(); var enabled = AlarmEnabled;
        var saved = ((INintendoMachine)this).SaveState();
        byte[] data;
        try
        {
            // Entrées du tour principal et des deux scrutations clavier :
            // les échanges temporaires 634/607 et 960/97A sont terminés.
            var budget = LifeboatConstants.OscillatorHz * 2;
            while (_chip.ProgramCounter is not (0xe00 or 0xc00 or 0xcd4))
            {
                _chip.Advance(1);
                if (--budget == 0) throw new InvalidOperationException("TC-58 : frontière de pile non atteinte.");
            }
            data = NintendoMachineState.Capture(LifeboatConstants.Model + ".clock", writer =>
            {
                writer.Write(1);
                writer.Write(seconds);
                writer.Write(phase);
                writer.Write(DateTimeOffset.UtcNow.UtcTicks);
                writer.Write(BestA); writer.Write(BestB);
                writer.Write(alarm); writer.Write(enabled);
            });
        }
        finally { ((INintendoMachine)this).LoadState(saved); }

        Directory.CreateDirectory(_clockDirectory);
        File.WriteAllBytes(Path.Combine(_clockDirectory, "clock.bin"), data);
    }
}
