using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Constants;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Contracts;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Enums;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;

namespace RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Services;

// Références : sm510op.cpp, sm510.cpp et sm511.cpp de MAME (hap, BSD-3-Clause).
internal sealed partial class Sm51xCore
{
    internal Sm51xCore(Sm51xModel model, Sm51xFixedProgram program, ISm51xPins pins, int rMask = 2)
    {
        ArgumentNullException.ThrowIfNull(program);
        ArgumentNullException.ThrowIfNull(pins);
        if (rMask is < -1 or > 14) throw new ArgumentOutOfRangeException(nameof(rMask));
        _model = model; _program = program; _pins = pins; _rMask = rMask;
        Reset();
    }

    internal void SetWakeup(bool active) => _wake = active;

    internal void Reset()
    {
        if (_advancing) throw new InvalidOperationException();
        _pc = Sm51xConstants.ResetVector;
        _bankMask = 0; _pendingTicks = 0;
        _clockDivisor = _model == Sm51xModel.Sm510 ? 2 : 4;
        _backplate = 1; _blink = 0; _r = _rOutput = 0;
        _skip = _previousLoad = _halted = _bleeder = _waking = false;
        _melodyEnabled = false;
        _pins.WriteR(0); UpdateLcd();
    }

    internal void Advance(int oscillatorTicks)
    {
        if (oscillatorTicks < 0) throw new ArgumentOutOfRangeException(nameof(oscillatorTicks));
        if (_advancing) throw new InvalidOperationException("Exécution réentrante du MCU.");
        _advancing = true;
        try
        {
            while (oscillatorTicks != 0)
            {
                if (_halted && !_waking)
                {
                    if (!_wake && !_secondPending)
                    {
                        var idle = Math.Min(oscillatorTicks, Sm51xConstants.OscillatorHz - _divider);
                        AdvanceClock(idle); oscillatorTicks -= idle;
                        continue;
                    }
                    _pendingTicks = _clockDivisor; _waking = true;
                }
                var word = _program.At(_pc);
                if (_pendingTicks == 0)
                    _pendingTicks = _clockDivisor * (1 + (word.TwoWords ? 1 : 0)
                        + (word.Operation == Sm51xInstruction.Tm && !_skip ? 1 : 0));
                var elapsed = Math.Min(oscillatorTicks, _pendingTicks);
                AdvanceClock(elapsed); oscillatorTicks -= elapsed; _pendingTicks -= elapsed;
                if (_pendingTicks != 0) continue;
                if (_waking)
                {
                    _waking = _halted = false; _pc = Sm51xConstants.WakeVector;
                    continue;
                }
                var address = _pc;
                _pc = NextAddress(_pc);
                if (word.TwoWords) _pc = NextAddress(_pc);
                if (_skip)
                {
                    _skip = _previousLoad = false; _bankMask = 0;
                    continue;
                }
                Execute(word, address);
                InstructionCount++;
            }
        }
        finally { _advancing = false; }
    }

    private void WriteS(int value)
    {
        _sOutput = value; _pins.WriteS((byte)value);
    }

    private static int NextAddress(int pc) => (pc & ~63) | ((pc >> 1) & 31)
        | (((pc ^ (pc >> 1)) & 1) == 0 ? 32 : 0);

    private int MemoryAddress => (_bankMask | (_bank << 4) | _cell) & 127;

    private void Execute(Sm51xInstructionWord word, int address)
    {
        var operand = word.Operand;
        var bit = 1 << (operand & 3);
        var memory = _ram[MemoryAddress];
        switch (word.Operation)
        {
            case Sm51xInstruction.Illegal: IllegalInstructionCount++; break;
            case Sm51xInstruction.Skip: break;
            case Sm51xInstruction.Lb:
                _bank = (_bank & 4) | (operand & 3);
                _cell = ((operand >> 2) & 3) | ((operand & 12) != 0 ? 12 : 0); break;
            case Sm51xInstruction.Lbl: _cell = operand & 15; _bank = (operand >> 4) & 7; break;
            case Sm51xInstruction.Sbm: break;
            case Sm51xInstruction.Exbla: (_accumulator, _cell) = (_cell, _accumulator); break;
            case Sm51xInstruction.Incb: _cell = (_cell + 1) & 15; _skip = _cell == 0; break;
            case Sm51xInstruction.Decb: _cell = (_cell - 1) & 15; _skip = _cell == 15; break;
            case Sm51xInstruction.Atpl: _pc = (address & ~15) | _accumulator; break;
            case Sm51xInstruction.Rtn1: _skip = true; goto case Sm51xInstruction.Rtn0;
            case Sm51xInstruction.Rtn0: _pc = _return0; _return0 = _return1; break;
            case Sm51xInstruction.T:
            case Sm51xInstruction.Tl: _pc = word.Target; break;
            case Sm51xInstruction.Tm:
            case Sm51xInstruction.Tml: _return1 = _return0; _return0 = _pc; _pc = word.Target; break;
            case Sm51xInstruction.Exc:
            case Sm51xInstruction.Exci:
            case Sm51xInstruction.Excd:
                _ram[MemoryAddress] = (byte)_accumulator; _accumulator = memory; _bank ^= operand & 3;
                if (word.Operation == Sm51xInstruction.Exci) { _cell = (_cell + 1) & 15; _skip = _cell == 0; }
                if (word.Operation == Sm51xInstruction.Excd) { _cell = (_cell - 1) & 15; _skip = _cell == 15; }
                break;
            case Sm51xInstruction.Lda: _accumulator = memory; _bank ^= operand & 3; break;
            case Sm51xInstruction.Lax: if (!_previousLoad) _accumulator = operand & 15; break;
            case Sm51xInstruction.Ptw: WriteS(_scan); break;
            case Sm51xInstruction.Wr:
            case Sm51xInstruction.Ws:
                _scan = ((_scan << 1) | (word.Operation == Sm51xInstruction.Ws ? 1 : 0)) & 255;
                if (_model == Sm51xModel.Sm510) WriteS(_scan);
                break;
            case Sm51xInstruction.Kta: _accumulator = _pins.ReadK() & 15; break;
            case Sm51xInstruction.Atbp: _backplate = _accumulator; break;
            case Sm51xInstruction.Bdc: _bleeder = _carry != 0; break;
            case Sm51xInstruction.Atl: _lcdL = _accumulator; break;
            case Sm51xInstruction.Atx: _lcdX = _accumulator; break;
            case Sm51xInstruction.Atfc: _blink = _accumulator; break;
            case Sm51xInstruction.Atr: _r = _accumulator; break;
            case Sm51xInstruction.Add: _accumulator = (_accumulator + memory) & 15; break;
            case Sm51xInstruction.Add11:
                var sum = _accumulator + memory + _carry;
                _carry = (sum >> 4) & 1; _accumulator = sum & 15; _skip = _carry != 0; break;
            case Sm51xInstruction.Adx:
                var added = _accumulator + (operand & 15);
                _accumulator = added & 15; _skip = (operand & 15) != 10 && added > 15; break;
            case Sm51xInstruction.Coma: _accumulator ^= 15; break;
            case Sm51xInstruction.Rot:
                var carry = _accumulator & 1; _accumulator = (_accumulator >> 1) | (_carry << 3); _carry = carry; break;
            case Sm51xInstruction.Rc: _carry = 0; break;
            case Sm51xInstruction.Sc: _carry = 1; break;
            case Sm51xInstruction.Tb: _skip = _pins.ReadB(); break;
            case Sm51xInstruction.Tal: _skip = _pins.ReadBA(); break;
            case Sm51xInstruction.Tc: _skip = _carry == 0; break;
            case Sm51xInstruction.Tam: _skip = _accumulator == memory; break;
            case Sm51xInstruction.Tmi: _skip = (memory & bit) != 0; break;
            case Sm51xInstruction.Ta0: _skip = _accumulator == 0; break;
            case Sm51xInstruction.Tabl: _skip = _accumulator == _cell; break;
            case Sm51xInstruction.Tis: _skip = !_secondPending; _secondPending = false; break;
            case Sm51xInstruction.Tf1: _skip = (_divider & 0x4000) != 0; break;
            case Sm51xInstruction.Tf4: _skip = (_divider & 0x0800) != 0; break;
            case Sm51xInstruction.Rm: _ram[MemoryAddress] = (byte)(memory & ~bit); break;
            case Sm51xInstruction.Sm: _ram[MemoryAddress] = (byte)(memory | bit); break;
            case Sm51xInstruction.Pre: _melodyAddress = operand; _melodyStep = 0; break;
            case Sm51xInstruction.Sme: _melodyEnabled = true; break;
            case Sm51xInstruction.Rme: _melodyEnabled = false; break;
            case Sm51xInstruction.Tmel: _skip = _melodyEnded; _melodyEnded = false; break;
            case Sm51xInstruction.Cend: _halted = true; break;
            case Sm51xInstruction.Dr:
            case Sm51xInstruction.Idiv: _divider = 0; break;
            case Sm51xInstruction.Dta: _accumulator = (_divider >> 11) & 15; break;
            case Sm51xInstruction.Clkhi: _clockDivisor = 2; break;
            case Sm51xInstruction.Clklo: _clockDivisor = 4; break;
            default: throw new InvalidOperationException();
        }
        _bankMask = word.Operation == Sm51xInstruction.Sbm ? 64 : 0;
        _previousLoad = word.Operation == Sm51xInstruction.Lax;
    }
}
