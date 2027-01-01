using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BlackJack.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BlackJack;

internal sealed partial class BlackJackBoard
{
    // Chiffres décimaux du programme BJ-60, unités avant dizaines ; heure sur 24 h.
    internal int ReadClockSeconds()
    {
        var memory = _chip.CaptureDataMemory();
        return (memory[5] * 10 + memory[4]) * 3600 + (memory[3] * 10 + memory[2]) * 60 + memory[1] * 10 + memory[0];
    }
    internal int ReadAlarmSeconds()
    {
        var memory = _chip.CaptureDataMemory();
        return (memory[9] * 10 + memory[8]) * 3600 + (memory[7] * 10 + memory[6]) * 60;
    }
    internal bool AlarmEnabled => (_chip.CaptureDataMemory()[0x2e] & 4) != 0;

    private void WriteTime(int seconds, bool alarm)
    {
        var memory = _chip.CaptureDataMemory();
        var start = alarm ? 6 : 0;
        if (!alarm)
        {
            memory[0] = (byte)(seconds % 10);
            memory[1] = (byte)(seconds / 10 % 6);
            start = 2;
        }
        memory[start] = (byte)(seconds / 60 % 10);
        memory[start + 1] = (byte)(seconds / 600 % 6);
        memory[start + 2] = (byte)(seconds / 3600 % 10);
        memory[start + 3] = (byte)(seconds / 36000);
        _chip.RestoreDataMemory(memory);
    }

    private void WriteMaximum(int start, int value)
    {
        var memory = _chip.CaptureDataMemory();
        for (var index = 0; index < 4; index++)
        {
            memory[start + index] = (byte)(value == 0 && index != 0 ? 11 : value % 10);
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
            using var reader = NintendoMachineState.Open(File.ReadAllBytes(path), BlackJackConstants.Model + ".clock");
            if (reader.ReadInt32() != 1) throw new InvalidDataException();
            var seconds = reader.ReadInt32();
            var phase = reader.ReadInt32();
            var utc = reader.ReadInt64();
            var bestA = reader.ReadInt32();
            var bestB = reader.ReadInt32();
            var alarm = reader.ReadInt32();
            var enabled = reader.ReadBoolean();
            NintendoMachineState.End(reader);
            if (seconds is < 0 or >= 86400 || phase is < 0 or >= BlackJackConstants.OscillatorHz
                || utc < DateTime.MinValue.Ticks || utc > DateTime.MaxValue.Ticks
                || bestA is < 0 or > BlackJackConstants.MaximumWallet
                || bestB is < 0 or > BlackJackConstants.MaximumWallet
                || alarm is < 0 or >= 86400 || alarm % 60 != 0) throw new InvalidDataException();
            var elapsed = Math.Max(0, DateTimeOffset.UtcNow.UtcTicks - utc);
            var fractional = elapsed % TimeSpan.TicksPerSecond * BlackJackConstants.OscillatorHz
                / TimeSpan.TicksPerSecond + phase;
            seconds = (int)((seconds + elapsed / TimeSpan.TicksPerSecond % 86400
                + fractional / BlackJackConstants.OscillatorHz) % 86400);
            _panel = 1; _chip.SetWakeup(true); _chip.Advance(8192);
            _panel = 0; _chip.SetWakeup(false); _chip.Advance(8192);
            WriteTime(seconds, alarm: false); WriteTime(alarm, alarm: true);
            WriteMaximum(0x10, bestA); WriteMaximum(0x20, bestB);
            var memory = _chip.CaptureDataMemory();
            memory[0x2e] = (byte)((memory[0x2e] & ~4) | (enabled ? 4 : 0));
            _chip.RestoreDataMemory(memory);
            _chip.RestoreDividerPhase((int)(fractional % BlackJackConstants.OscillatorHz));
            _frameSegments.CopyTo(_visibleSegments, 0);
            _visibleL = _frameL; _visibleX = _frameX;
            _dirty = true; RenderVideo();
        }
        _clockDirectory = root;
    }

    private void SavePersistentClock()
    {
        if (_clockDirectory is null) return;
        var data = NintendoMachineState.Capture(BlackJackConstants.Model + ".clock", writer =>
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
