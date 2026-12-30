using System.Runtime.CompilerServices;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BombSweeper.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BombSweeper;

internal sealed partial class BombSweeperBoard
{
    private void ResetGame()
    {
        Array.Clear(_memory); Array.Clear(_frameSegments); Array.Clear(_visibleSegments);
        _continuation = 0xdc0; _clockDivisor = 4; _backplate = 1;
        _accumulator = _bank = _cell = _bankOverride = _carry = _return0 = _return1 = 0;
        _pendingInstructionTicks = _remainingTicks = _dividerTicks = _shiftLatch = _inputScan = 0;
        _lcdL = _lcdX = _lcdBlink = _frameL = _frameX = _visibleL = _visibleX = 0;
        _oscillatorPhase = _cueTicks = _tonePhase = 0; _elapsedSamples = 0;
        _skipInstruction = _previousWasLoad = _halted = _secondPending = _bleeder = false;
        _cueEnabled = _cueEnd = _cueStarted = false; _dirty = true;
        // Le raccordement de la pile intervient après l'initialisation réelle
        // des données fixes ; il ne sera pas écrasé par le démarrage suivant.
        var resetBudget = BombSweeperConstants.OscillatorHz;
        do
        {
            AdvanceFixedProgram(1);
            if (--resetBudget == 0)
                throw new InvalidOperationException("BD-62 : initialisation non terminée.");
        }
        while (_continuation != 0xdc8);
        _memory.AsSpan(80, 48).CopyTo(_visibleSegments);
        _frameL = _visibleL = EffectiveLcdL();
        _frameX = _visibleX = _lcdX;
    }

    private void AdvanceGame()
    {
        if ((_backplate & 1) != 0 && !_bleeder)
            _memory.AsSpan(80, 48).CopyTo(_frameSegments);
        else Array.Clear(_frameSegments);
        _frameL = EffectiveLcdL(); _frameX = _lcdX;
        for (var sample = 0; sample < _audio.Length; sample++)
        {
            _oscillatorPhase += BombSweeperConstants.OscillatorHz;
            var ticks = _oscillatorPhase / BombSweeperConstants.SampleRate;
            _oscillatorPhase %= BombSweeperConstants.SampleRate;
            if (ticks != 0) AdvanceFixedProgram(ticks);
            _audio[sample] = NextSample();
        }
        _elapsedSamples += _audio.Length;
        if (!_frameSegments.AsSpan().SequenceEqual(_visibleSegments)
            || _frameL != _visibleL || _frameX != _visibleX) _dirty = true;
        _frameSegments.CopyTo(_visibleSegments, 0); _visibleL = _frameL; _visibleX = _frameX;
    }

    private void AdvanceFixedProgram(int ticks)
    {
        _remainingTicks = ticks;
        while (_remainingTicks != 0)
        {
            if (_halted)
            {
                if (_pad == 0 && (_panel & 23) == 0 && !_secondPending)
                {
                    var elapsed = Math.Min(_remainingTicks, BombSweeperConstants.OscillatorHz - _dividerTicks);
                    AdvanceOscillator(elapsed); _remainingTicks -= elapsed;
                    continue;
                }
                if (!AdvanceRoutineClock(1)) return;
                _halted = false; _continuation = 0x400;
                if (_remainingTicks == 0) return;
            }
            switch (_continuation >> 6)
            {
                case 0: Routine00(); break;
                case 1: Routine01(); break;
                case 2: Routine02(); break;
                case 3: Routine03(); break;
                case 4: Routine04(); break;
                case 5: Routine05(); break;
                case 6: Routine06(); break;
                case 7: Routine07(); break;
                case 8: Routine08(); break;
                case 9: Routine09(); break;
                case 10: Routine0A(); break;
                case 11: Routine0B(); break;
                case 12: Routine0C(); break;
                case 13: Routine0D(); break;
                case 14: Routine0E(); break;
                case 15: Routine0F(); break;
                case 16: Routine10(); break;
                case 17: Routine11(); break;
                case 18: Routine12(); break;
                case 19: Routine13(); break;
                case 20: Routine14(); break;
                case 21: Routine15(); break;
                case 22: Routine16(); break;
                case 23: Routine17(); break;
                case 24: Routine18(); break;
                case 25: Routine19(); break;
                case 26: Routine1A(); break;
                case 27: Routine1B(); break;
                case 28: Routine1C(); break;
                case 29: Routine1D(); break;
                case 30: Routine1E(); break;
                case 31: Routine1F(); break;
                case 32: Routine20(); break;
                case 33: Routine21(); break;
                case 34: Routine22(); break;
                case 35: Routine23(); break;
                case 36: Routine24(); break;
                case 37: Routine25(); break;
                case 38: Routine26(); break;
                case 39: Routine27(); break;
                case 40: Routine28(); break;
                case 41: Routine29(); break;
                case 42: Routine2A(); break;
                case 43: Routine2B(); break;
                case 44: Routine2C(); break;
                case 45: Routine2D(); break;
                case 46: Routine2E(); break;
                case 47: Routine2F(); break;
                case 48: Routine30(); break;
                case 49: Routine31(); break;
                case 50: Routine32(); break;
                case 51: Routine33(); break;
                case 52: Routine34(); break;
                case 53: Routine35(); break;
                case 54: Routine36(); break;
                case 55: Routine37(); break;
                case 56: Routine38(); break;
                case 57: Routine39(); break;
                case 58: Routine3A(); break;
                case 59: Routine3B(); break;
                case 60: Routine3C(); break;
                case 61: Routine3D(); break;
                case 62: Routine3E(); break;
                case 63: Routine3F(); break;
                default: throw new InvalidOperationException("BD-62 : continuation hors programme.");
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool AdvanceRoutineClock(int cycles)
    {
        var required = _pendingInstructionTicks == 0 ? cycles * _clockDivisor : _pendingInstructionTicks;
        var elapsed = Math.Min(required, _remainingTicks);
        AdvanceOscillator(elapsed); _remainingTicks -= elapsed;
        _pendingInstructionTicks = required - elapsed;
        return _pendingInstructionTicks == 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void AdvanceOscillator(int ticks)
    {
        var divider = _dividerTicks + ticks;
        if (divider >= BombSweeperConstants.OscillatorHz) _secondPending = true;
        var blinkChanged = ((_dividerTicks ^ divider) & 0x4000) != 0;
        _dividerTicks = divider & 0x7fff;
        if (_cueStarted)
        {
            _cueTicks = Math.Max(0, _cueTicks - ticks);
            if (_cueTicks == 0) _cueEnd = true;
        }
        if (blinkChanged && _lcdBlink != 0) _dirty = true;
        if ((_backplate & 1) != 0 && !_bleeder)
        {
            _frameL |= EffectiveLcdL(); _frameX |= _lcdX;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int MemoryAddress() => (_bankOverride | (_bank << 4) | _cell) & 127;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void WriteMemory(int address, int value)
    {
        var data = (byte)(value & 15);
        if (_memory[address] != data && address >= 80) _dirty = true;
        _memory[address] = data;
        if (address >= 80 && (_backplate & 1) != 0 && !_bleeder)
            _frameSegments[address - 80] |= data;
    }

    private int EffectiveLcdL() => (_backplate & 1) == 0 || _bleeder ? 0
        : _lcdL & ~((_dividerTicks & 0x4000) != 0 ? _lcdBlink : 0);
}
