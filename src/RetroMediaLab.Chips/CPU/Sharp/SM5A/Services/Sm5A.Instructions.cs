using RetroMediaLab.Chips.CPU.Sharp.SM5A.Tables;

namespace RetroMediaLab.Chips.CPU.Sharp.SM5A.Services;

public sealed partial class Sm5A
{
    private int ExecuteNext()
    {
        var previous = _opcode; _opcode = Fetch();
        var parameter = _opcode is 0x5e or 0x5f ? Fetch() : (byte)0;
        var cycles = _opcode is 0x5e or 0x5f ? 2 : 1;
        if (_skip) { _skip = false; _opcode = 0; return cycles; }
        InstructionCount++;
        var op = _opcode;
        switch (op & 0xf0)
        {
            case 0x20: if ((previous & 0xfff0) != 0x20) _acc = op & 15; return cycles;
            case 0x30: _acc += op & 15; _skip = (op & 15) != 10 && (_acc & 16) != 0; _acc &= 15; return cycles;
            case 0x40: _bm = op & 3; _bl = (op >> 2 & 3) | ((op & 12) != 0 ? 8 : 0); return cycles;
            case 0x70: _stack = (ushort)((_stack & ~0x3c0) | (op << 6 & 0x3c0)); return cycles;
            case 0x80: case 0x90: case 0xa0: case 0xb0:
                _pc = (ushort)((_pc & ~0x3f) | (op & 0x3f));
                if (!_subroutine) Branch(_cb, _stack >> 6 & 15, _pc & 0x3f);
                return cycles;
            case 0xc0: case 0xd0: case 0xe0: case 0xf0:
                if (!_subroutine)
                {
                    _subroutine = true; var upper = _stack >> 6 & 15; _stack = _pc;
                    Branch(1, 0, op & 0x3f);
                    if ((previous & 0xf0) == 0x70) Branch(_cb, upper, _pc & 0x3f);
                }
                else _pc = (ushort)((_pc & ~0xff) | (op << 2 & 0xc0) | (op & 15));
                return cycles;
        }
        switch (op & 0xfc)
        {
            case 0x04: WriteRam(ReadRam() & ~(1 << (op & 3))); return cycles;
            case 0x0c: WriteRam(ReadRam() | (1 << (op & 3))); return cycles;
            case 0x10: Exchange(op); return cycles;
            case 0x14: Exchange(op); _bl = (_bl + 1) & 15; _skip = _bl == 8; return cycles;
            case 0x18: _acc = ReadRam(); _bm ^= op & 3; return cycles;
            case 0x1c: Exchange(op); _bl = (_bl - 1) & 15; _skip = _bl == 15; return cycles;
            case 0x54: _skip = (ReadRam() & (1 << (op & 3))) != 0; return cycles;
        }
        switch (op)
        {
            case 0x00: break;
            case 0x01: _r = _acc; SetR(); break;
            case 0x02: _bm |= 4; break;
            case 0x03: _bp = _acc; break;
            case 0x08: _acc = (_acc + ReadRam()) & 15; break;
            case 0x09: _acc += ReadRam() + _carry; _carry = _acc >> 4 & 1; _skip = _carry != 0; _acc &= 15; break;
            case 0x0a: _acc ^= 15; break;
            case 0x0b: (_acc, _bl) = (_bl, _acc); break;
            case 0x50: _skip = _pins.ReadBA(); break;
            case 0x51: _skip = _pins.ReadB(); break;
            case 0x52: _skip = _carry == 0; break;
            case 0x53: _skip = _acc == ReadRam(); break;
            case 0x58: _skip = _gamma == 0; _gamma = 0; break;
            case 0x59: _outputs[7] = _shift[7]; _outputs[8] = _shift[8]; break;
            case 0x5a: _skip = _acc == 0; break;
            case 0x5b: _skip = _acc == _bl; break;
            case 0x5c: _shift.CopyTo(_outputs, 0); break;
            case 0x5d: Shift(); _shift[8] = Digit(); break;
            case 0x5e:
                _opcode = (ushort)(op << 8 | parameter);
                if (parameter == 0) _halted = true;
                else if (parameter == 4) _acc = _divider >> 11 & 15;
                else IllegalInstructionCount++;
                break;
            case 0x5f: _bl = parameter & 15; _bm = parameter >> 4 & 7; break;
            case 0x60: _bp ^= 8; break;
            case 0x61: _shift[7] = _shift[8]; _shift[8] = Digit(); break;
            case 0x62: Shift(); _shift[8] = (byte)(_acc & 7); break;
            case 0x63: Shift(); _shift[8] = (byte)(_acc | 8); break;
            case 0x64: _bl = (_bl + 1) & 15; _skip = _bl == 8; break;
            case 0x65: _divider &= 0x3f; break;
            case 0x66: _carry = 0; break;
            case 0x67: _carry = 1; break;
            case 0x68: _mx = _acc = 0; break;
            case 0x69: _mx = 1; break;
            case 0x6a: _acc = _pins.ReadK() & 15; break;
            case 0x6b: _bm &= ~4; break;
            case 0x6c: _bl = (_bl - 1) & 15; _skip = _bl == 15; break;
            case 0x6d: _cb ^= 1; break;
            case 0x6e: _pc = _stack; _subroutine = false; break;
            case 0x6f: _pc = _stack; _subroutine = false; _skip = true; break;
            default: IllegalInstructionCount++; break;
        }
        return cycles;
    }
    private void Exchange(int opcode) { var value = _acc; _acc = ReadRam(); WriteRam(value); _bm ^= opcode & 3; }
    private void Shift() => Array.Copy(_shift, 1, _shift, 0, _shift.Length - 1);
    private byte Digit()
    {
        var select = _bp >> 3 & 1;
        return (byte)(Sm5ADigits.Values[select * 16 + _acc] | ((~select & 1) & _mx));
    }
}
