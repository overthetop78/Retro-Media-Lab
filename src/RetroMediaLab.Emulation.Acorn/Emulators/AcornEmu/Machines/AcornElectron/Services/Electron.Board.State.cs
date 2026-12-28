using System.Security.Cryptography;
using RetroMediaLab.Emulation.Acorn.Common.Exceptions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Constants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Services;
internal sealed partial class ElectronMachine
{
    public Type? StateType => typeof(ElectronBoardState);
    private byte[] FirmwareStateHash() => SHA256.HashData(_basic.Concat(_mos).ToArray());
    public object CaptureState() => new ElectronBoardState
    {
        Version = ElectronStateConstants.Version,
        FirmwareHash = FirmwareStateHash(),
        Ram = (byte[])_ram.Clone(),
        Cpu = _cpu.CaptureState(),
        Keyboard = _keyboard.CaptureState(),
        Tape = _tape.CaptureState(),
        Ula = _ula.SaveContext(),
        Audio = _audio.ToArray(),
        AudioPhase = _audioPhase,
        Ticks = _ticks,
        Break = _break,
        CpuPrepared = _cpuPrepared,
        RamRow = _ramRow,
        RamInput = _ramInput,
        RamRasHigh = _ramRasHigh,
        RamCasHigh = _ramCasHigh,
    };
    public void RestoreState(object state)
    {
        if (state is not ElectronBoardState s || s.Version != ElectronStateConstants.Version || s.FirmwareHash is null ||
            !s.FirmwareHash.AsSpan().SequenceEqual(FirmwareStateHash()) || s.Ram?.Length != _ram.Length ||
            s.Audio is null || !_cpu.CanRestoreState(s.Cpu) || !_keyboard.CanRestoreState(s.Keyboard) ||
            !_tape.CanRestoreState(s.Tape) || s.Ula is null || !_ula.CanLoadContext(s.Ula) ||
            s.AudioPhase < 0 || s.AudioPhase >= ElectronConstants.CpuClock || s.Ticks < 0)
            throw new ArgumentException(ErrorMessages.StateInvalid, nameof(state));
        s.Ram.CopyTo(_ram, 0); _ula.LoadContext(s.Ula); _keyboard.RestoreState(s.Keyboard); _tape.RestoreState(s.Tape);
        _cpu.RestoreState(s.Cpu); _audio.Clear(); _audio.AddRange(s.Audio);
        _audioPhase = s.AudioPhase;
        _ticks = s.Ticks;
        _break = s.Break;
        _cpuPrepared = s.CpuPrepared;
        _ramRow = s.RamRow;
        _ramInput = s.RamInput;
        _ramRasHigh = s.RamRasHigh;
        _ramCasHigh = s.RamCasHigh;
    }
}
