using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BombSweeper.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BombSweeper;

internal sealed partial class BombSweeperBoard
{
    // L'indicateur PM est le bit 1 du quartet des dizaines d'heures.
    // Les autres chiffres sont les données décimales du programme fixe.
    internal int ReadClockSeconds() => ReadTime(0x10, includeSeconds: true);
    internal int ReadAlarmSeconds() => ReadTime(0x00, includeSeconds: false);
    internal bool AlarmEnabled => (_memory[0x4b] & 1) != 0;

    private int ReadTime(int start, bool includeSeconds)
    {
        var hour = (_memory[start] & 1) * 10 + _memory[start + 1];
        var minute = _memory[start + 2] * 10 + _memory[start + 3];
        return (hour % 12 + ((_memory[start] & 2) != 0 ? 12 : 0)) * 3600
            + minute * 60 + (includeSeconds ? _memory[start + 4] * 10 + _memory[start + 5] : 0);
    }

    private void WriteTime(int start, int seconds, bool includeSeconds)
    {
        var hour = seconds / 3600 % 12;
        if (hour == 0) hour = 12;
        _memory[start] = (byte)(hour / 10 | (seconds >= 43200 ? 2 : 0));
        _memory[start + 1] = (byte)(hour % 10);
        _memory[start + 2] = (byte)(seconds / 600 % 6);
        _memory[start + 3] = (byte)(seconds / 60 % 10);
        if (!includeSeconds) return;
        _memory[start + 4] = (byte)(seconds / 10 % 6);
        _memory[start + 5] = (byte)(seconds % 10);
    }

    private void WriteDecimal(int start, int points)
    {
        var value = points;
        for (var index = 3; index >= 0; index--)
        {
            _memory[start + index] = (byte)(value % 10);
            value /= 10;
        }
    }

    void INintendoMachine.ConfigurePersistentStorage(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory)) return;
        var root = Path.GetFullPath(directory);
        var path = Path.Combine(root, "clock.bin");
        if (File.Exists(path))
        {
            using var reader = NintendoMachineState.Open(File.ReadAllBytes(path), BombSweeperConstants.Model + ".clock");
            if (reader.ReadInt32() != 1) throw new InvalidDataException();
            var seconds = reader.ReadInt32();
            var phase = reader.ReadInt32();
            var utc = reader.ReadInt64();
            var bestA = reader.ReadInt32();
            var bestB = reader.ReadInt32();
            var alarm = reader.ReadInt32();
            var enabled = reader.ReadBoolean();
            NintendoMachineState.End(reader);
            if (seconds is < 0 or >= 86400 || phase is < 0 or >= BombSweeperConstants.OscillatorHz
                || utc < DateTime.MinValue.Ticks || utc > DateTime.MaxValue.Ticks
                || bestA is < 0 or > BombSweeperConstants.MaximumScore
                || bestB is < 0 or > BombSweeperConstants.MaximumScore
                || alarm is < 0 or >= 86400) throw new InvalidDataException();
            var elapsed = Math.Max(0, DateTimeOffset.UtcNow.UtcTicks - utc);
            var fractional = elapsed % TimeSpan.TicksPerSecond * BombSweeperConstants.OscillatorHz
                / TimeSpan.TicksPerSecond + phase;
            seconds = (int)((seconds + elapsed / TimeSpan.TicksPerSecond % 86400
                + fractional / BombSweeperConstants.OscillatorHz) % 86400);
            WriteTime(0x10, seconds, includeSeconds: true);
            WriteTime(0x00, alarm, includeSeconds: false);
            WriteDecimal(0x20, bestA); WriteDecimal(0x30, bestB);
            _dividerTicks = (int)(fractional % BombSweeperConstants.OscillatorHz);
            _secondPending = false;
            // Réouverture sur l'heure : ces indicateurs appartiennent aux
            // routines BD-62, et non à une configuration de jeu interchangeable.
            _memory[0x04] = 0; _memory[0x06] = 1; _memory[0x07] = 0;
            _memory[0x36] = 1; _memory[0x4b] = (byte)(enabled ? 1 : 0);
            _continuation = 0x400; _halted = false; _pendingInstructionTicks = 0;
            AdvanceFixedProgram(2048);
            _frameSegments.CopyTo(_visibleSegments, 0);
            _visibleL = _frameL; _visibleX = _frameX;
            _dirty = true; RenderVideo();
        }
        _clockDirectory = root;
    }

    private void SavePersistentClock()
    {
        if (_clockDirectory is null) return;
        var data = NintendoMachineState.Capture(BombSweeperConstants.Model + ".clock", writer =>
        {
            writer.Write(1);
            writer.Write((ReadClockSeconds() + (_secondPending ? 1 : 0)) % 86400);
            writer.Write(_dividerTicks);
            writer.Write(DateTimeOffset.UtcNow.UtcTicks);
            writer.Write(BestA); writer.Write(BestB);
            writer.Write(ReadAlarmSeconds()); writer.Write(AlarmEnabled);
        });
        Directory.CreateDirectory(_clockDirectory);
        File.WriteAllBytes(Path.Combine(_clockDirectory, "clock.bin"), data);
    }
}
