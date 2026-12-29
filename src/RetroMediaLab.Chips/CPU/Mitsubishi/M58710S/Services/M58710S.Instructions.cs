using RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Constants;

namespace RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Services;

public sealed partial class M58710S
{
    private int Execute(byte opcode)
    {
        if (opcode is >= 0x40 and < 0x80)
        {
            if (opcode == 0x76) _halted = true;
            else WriteRegister(opcode >> 3 & 7, ReadRegister(opcode & 7));
            return 0;
        }
        if (opcode is >= 0x80 and < 0xc0) { Arithmetic(opcode >> 3 & 7, ReadRegister(opcode & 7)); return 0; }
        if (opcode < 0x40)
        {
            var pair = opcode >> 4;
            switch (opcode & 0x0f)
            {
                case 1: WritePair(pair, FetchWord()); return 0;
                case 3: WritePair(pair, (ushort)(ReadPair(pair) + 1)); return 0;
                case 11: WritePair(pair, (ushort)(ReadPair(pair) - 1)); return 0;
                case 9:
                    var sum = Hl + ReadPair(pair); Hl = (ushort)sum;
                    _flags = (byte)((_flags & ~M58710SConstants.Carry) | (sum >> 16)); return 0;
            }
            var register = opcode >> 3 & 7;
            if ((opcode & 7) == 4) { WriteRegister(register, Increment(ReadRegister(register), false)); return 0; }
            if ((opcode & 7) == 5) { WriteRegister(register, Increment(ReadRegister(register), true)); return 0; }
            if ((opcode & 7) == 6) { WriteRegister(register, Fetch()); return 0; }
        }
        if ((opcode & 0xc7) == 0xc0)
        { if (!Condition(opcode >> 3 & 7)) return 0; _pc = Pop(); return M58710SConstants.ConditionalCycles; }
        if ((opcode & 0xc7) == 0xc2)
        { var address = FetchWord(); if (Condition(opcode >> 3 & 7)) _pc = address; return 0; }
        if ((opcode & 0xc7) == 0xc4)
        { var address = FetchWord(); if (!Condition(opcode >> 3 & 7)) return 0; Push(_pc); _pc = address; return M58710SConstants.ConditionalCycles; }
        if ((opcode & 0xc7) == 0xc6) { Arithmetic(opcode >> 3 & 7, Fetch()); return 0; }
        if ((opcode & 0xc7) == 0xc7) { Push(_pc); _pc = (ushort)(opcode & 0x38); return 0; }
        if ((opcode & 0xcf) == 0xc1)
        {
            var value = Pop();
            if (opcode == 0xf1) { _a = (byte)(value >> 8); _flags = (byte)((value & M58710SConstants.FlagMask) | M58710SConstants.Reserved); }
            else WritePair(opcode >> 4 & 3, value);
            return 0;
        }
        if ((opcode & 0xcf) == 0xc5)
        { Push(opcode == 0xf5 ? (ushort)(_a << 8 | _flags) : ReadPair(opcode >> 4 & 3)); return 0; }
        switch (opcode)
        {
            case 0x02: _bus.WriteMemory(Bc, _a); break;
            case 0x12: _bus.WriteMemory(De, _a); break;
            case 0x0a: _a = _bus.ReadMemory(Bc); break;
            case 0x1a: _a = _bus.ReadMemory(De); break;
            case 0x07:
                _a = (byte)(_a << 1 | _a >> 7); _flags = (byte)((_flags & ~M58710SConstants.Carry) | (_a & 1)); break;
            case 0x0f:
                _flags = (byte)((_flags & ~M58710SConstants.Carry) | (_a & 1)); _a = (byte)(_a >> 1 | _a << 7); break;
            case 0x17:
                var left = _a >> 7; _a = (byte)(_a << 1 | (_flags & M58710SConstants.Carry));
                _flags = (byte)((_flags & ~M58710SConstants.Carry) | left); break;
            case 0x1f:
                var right = _a & 1; _a = (byte)(_a >> 1 | (_flags & M58710SConstants.Carry) << 7);
                _flags = (byte)((_flags & ~M58710SConstants.Carry) | right); break;
            case 0x22:
                var store = FetchWord(); _bus.WriteMemory(store, _l); _bus.WriteMemory((ushort)(store + 1), _h); break;
            case 0x2a:
                var load = FetchWord(); _l = _bus.ReadMemory(load); _h = _bus.ReadMemory((ushort)(load + 1)); break;
            case 0x27: DecimalAdjust(); break;
            case 0x2f: _a = (byte)~_a; break;
            case 0x32: _bus.WriteMemory(FetchWord(), _a); break;
            case 0x3a: _a = _bus.ReadMemory(FetchWord()); break;
            case 0x37: _flags |= M58710SConstants.Carry; break;
            case 0x3f: _flags ^= M58710SConstants.Carry; break;
            case 0xc3: case 0xcb: _pc = FetchWord(); break;
            case 0xc9: case 0xd9: _pc = Pop(); break;
            case 0xcd: case 0xdd: case 0xed: case 0xfd:
                var target = FetchWord(); Push(_pc); _pc = target; break;
            case 0xd3: _bus.WritePort(Fetch(), _a); break;
            case 0xdb: _a = _bus.ReadPort(Fetch()); break;
            case 0xe3:
                var low = _bus.ReadMemory(_sp); var high = _bus.ReadMemory((ushort)(_sp + 1));
                _bus.WriteMemory(_sp, _l); _bus.WriteMemory((ushort)(_sp + 1), _h); _l = low; _h = high; break;
            case 0xe9: _pc = Hl; break;
            case 0xeb: var swap = De; De = Hl; Hl = swap; break;
            case 0xf3: _interruptEnabled = false; _enableDelay = 0; break;
            case 0xf9: _sp = Hl; break;
            case 0xfb: _interruptEnabled = true; _enableDelay = 2; break;
            // Les huit codes NOP du 8080 n’ont aucun effet architectural.
        }
        return 0;
    }
}
