using Cpu6809Constants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private int Execute(byte opcode, int page)
    {
        if (opcode == Cpu6809Constants.FreeRunOpcode) { _freeRun = true; return page == 0 ? 1 : 2; }
        if (opcode == 0x3f) return SoftwareInterrupt(page);
        if (opcode == 0x3e) return UndocumentedInterrupt(page);
        if (page == 0x10 && opcode is >= 0x20 and <= 0x2f)
        {
            var displacement = (short)FetchWord();
            var taken = Condition(opcode & Cpu6809Constants.NibbleMask);
            if (taken) PC = (ushort)(PC + displacement);
            return taken && opcode != 0x20 ? 6 : 5;
        }
        if (opcode >= 0x80) return DataInstruction(opcode, page);
        if (page != 0) return Execute(opcode, 0) + 1;
        if (opcode <= 0x0f || opcode is >= 0x40 and <= 0x7f) return UnaryInstruction(opcode);
        if (opcode is >= 0x20 and <= 0x2f)
        {
            var displacement = (sbyte)Fetch();
            if (Condition(opcode & Cpu6809Constants.NibbleMask)) PC = (ushort)(PC + displacement);
            return 3;
        }
        switch (opcode)
        {
            case 0x12:
            case 0x1b: Read(PC); return 2;
            case 0x13: Read(PC); _sync = true; SetBusStatus(true, false); return 4;
            case 0x14:
            case 0x15: _freeRun = true; return 1;
            case 0x16:
                var jump = (short)FetchWord(); PC = (ushort)(PC + jump); return 5;
            case 0x17:
                var call = (short)FetchWord(); Idle(4); PushPc(); PC = (ushort)(PC + call); return 9;
            case 0x18:
                CC = (byte)(((CC & Read(PC)) << 1) | ((CC & Cpu6809Constants.Zero) >> 1)); return 3;
            case 0x19: Read(PC); DecimalAdjust(); return 2;
            case 0x1a: CC |= Fetch(); return 3;
            case 0x1c: CC &= Fetch(); return 3;
            case 0x1d: Read(PC); A = (B & Cpu6809Constants.ByteSign) != 0 ? byte.MaxValue : (byte)0; Nz(D); return 2;
            case 0x1e: Transfer(true); return 8;
            case 0x1f: Transfer(false); return 6;
            case 0x30: X = Indexed(); Flag(Cpu6809Constants.Zero, X == 0); return 4;
            case 0x31: Y = Indexed(); Flag(Cpu6809Constants.Zero, Y == 0); return 4;
            case 0x32: S = Indexed(); _stackInitialized = true; return 4;
            case 0x33: U = Indexed(); return 4;
            case 0x34: return StackInstruction(false, false);
            case 0x35: return StackInstruction(true, false);
            case 0x36: return StackInstruction(false, true);
            case 0x37: return StackInstruction(true, true);
            case 0x38: Idle(); CC &= Fetch(); return 4;
            case 0x39: Read(PC); PC = PullPc(); Read(S); return 5;
            case 0x3a: Read(PC); X = (ushort)(X + B); return 3;
            case 0x3b: return ReturnInterrupt();
            case 0x3c:
                CC &= Fetch(); Read(PC); Idle(); Flag(Cpu6809Constants.EntireState, true);
                // CWAI minimum 20 includes the four vector cycles after waiting.
                PushRegisters(byte.MaxValue, false); _cwai = true; return 16;
            case 0x3d:
                Read(PC); D = (ushort)(A * B); Flag(Cpu6809Constants.Zero, D == 0); Flag(Cpu6809Constants.Carry, (B & Cpu6809Constants.ByteSign) != 0); return 11;
            default: throw Illegal(opcode);
        }
    }

    private int UnaryInstruction(byte opcode)
    {
        var operation = opcode & Cpu6809Constants.NibbleMask;
        var accumulator = opcode is >= 0x40 and <= 0x5f;
        if (operation == 0x01) operation = 0x00;
        if (operation == 0x05) operation = 0x04;
        var address = accumulator ? (ushort)0 : Address(opcode < 0x10 ? 1 : opcode < 0x70 ? 2 : 3);
        if (operation == 0x0e && !accumulator)
        {
            PC = address;
            return opcode >= 0x70 ? 4 : 3;
        }
        var value = accumulator ? opcode < 0x50 ? A : B : Read(address);
        byte result;
        switch (operation)
        {
            case 0x00: result = Subtract(value: 0, operand: value); break;
            case 0x02:
                if (IsSet(Cpu6809Constants.Carry)) { result = Load((byte)~value); Flag(Cpu6809Constants.Carry, true); }
                else result = Subtract(value: 0, operand: value);
                break;
            case 0x03: result = Nz((byte)~value); Flag(Cpu6809Constants.Overflow, false); Flag(Cpu6809Constants.Carry, true); break;
            case 0x04: Flag(Cpu6809Constants.Carry, (value & 1) != 0); result = Nz((byte)(value >> 1)); break;
            case 0x06:
                var carry = IsSet(Cpu6809Constants.Carry) ? Cpu6809Constants.ByteSign : 0;
                Flag(Cpu6809Constants.Carry, (value & 1) != 0); result = Nz((byte)(value >> 1 | carry)); break;
            case 0x07: Flag(Cpu6809Constants.Carry, (value & 1) != 0); result = Nz((byte)((sbyte)value >> 1)); break;
            case 0x08:
                result = Nz((byte)(value << 1)); Flag(Cpu6809Constants.Carry, (value & Cpu6809Constants.ByteSign) != 0);
                Flag(Cpu6809Constants.Overflow, ((value ^ result) & Cpu6809Constants.ByteSign) != 0); break;
            case 0x09:
                var low = IsSet(Cpu6809Constants.Carry) ? 1 : 0;
                result = Nz((byte)(value << 1 | low)); Flag(Cpu6809Constants.Carry, (value & Cpu6809Constants.ByteSign) != 0);
                Flag(Cpu6809Constants.Overflow, ((value ^ result) & Cpu6809Constants.ByteSign) != 0); break;
            case 0x0a: result = Nz((byte)(value - 1)); Flag(Cpu6809Constants.Overflow, value == Cpu6809Constants.ByteSign); break;
            case 0x0b:
                result = Nz((byte)(value - 1)); Flag(Cpu6809Constants.Overflow, value == Cpu6809Constants.ByteSign); Flag(Cpu6809Constants.Carry, value != 0); break;
            case 0x0c: result = Nz((byte)(value + 1)); Flag(Cpu6809Constants.Overflow, value == Cpu6809Constants.ByteSign - 1); break;
            case 0x0d: Read(PC); Load(value); return accumulator ? 2 : opcode >= 0x70 ? 7 : 6;
            case 0x0e: result = Load((byte)0); break;
            case 0x0f: result = Load((byte)0); Flag(Cpu6809Constants.Carry, false); break;
            default: throw Illegal(opcode);
        }
        if (accumulator) { Read(PC); if (opcode < 0x50) A = result; else B = result; }
        else { Read(PC); Write(address, result); }
        return accumulator ? 2 : opcode >= 0x70 ? 7 : 6;
    }

    private int DataInstruction(byte opcode, int page)
    {
        var mode = opcode >> 4 & Cpu6809Constants.RegisterMask;
        var operation = opcode & Cpu6809Constants.NibbleMask;
        var second = opcode >= 0xc0;
        if (page != 0) return PrefixedData(opcode, page, mode, operation, second);
        if (!second && operation == 0x0d)
        {
            if (mode == 0)
            {
                var displacement = (sbyte)Fetch(); Idle(3); PushPc(); PC = (ushort)(PC + displacement); return 7;
            }
            var target = Address(mode); Read(PC); Idle(); PushPc(); PC = target; return mode == 3 ? 8 : 7;
        }
        var word = operation == 3 || operation >= 0x0c;
        var store = operation == 7 || operation == 0x0f || second && operation == 0x0d;
        if (mode == 0 && store) return StoreImmediate(opcode, page);
        var address = mode == 0 ? (ushort)0 : Address(mode);
        var cycles = mode == 0 ? 2 : mode == 3 ? 5 : 4;
        if (word)
        {
            if (store)
            {
                var stored = operation == 0x0d ? D : second ? U : X;
                WriteWord(address, Load(stored));
                return cycles + 1;
            }
            var operand = mode == 0 ? FetchWord() : ReadWord(address);
            switch (operation)
            {
                case 3:
                    D = second ? AddWord(D, operand) : SubtractWord(D, operand); Read(PC); return cycles + 2;
                case 0x0c:
                    if (second) { D = Load(operand); return cycles + 1; }
                    SubtractWord(X, operand); Read(PC); return cycles + 2;
                case 0x0e:
                    if (second) U = Load(operand); else X = Load(operand); return cycles + 1;
                default: throw Illegal(opcode);
            }
        }
        var value = second ? B : A;
        if (store) { Write(address, Load(value)); return cycles; }
        var data = mode == 0 ? Fetch() : Read(address);
        byte result;
        switch (operation)
        {
            case 0: result = Subtract(value, data); break;
            case 1: Subtract(value, data); return cycles;
            case 2: result = Subtract(value, data, IsSet(Cpu6809Constants.Carry) ? 1 : 0); break;
            case 4: result = Load((byte)(value & data)); break;
            case 5: Load((byte)(value & data)); return cycles;
            case 6: result = Load(data); break;
            case 8: result = Load((byte)(value ^ data)); break;
            case 9: result = Add(value, data, IsSet(Cpu6809Constants.Carry) ? 1 : 0); break;
            case 0x0a: result = Load((byte)(value | data)); break;
            case 0x0b: result = Add(value, data); break;
            default: throw Illegal(opcode);
        }
        if (second) B = result; else A = result;
        return cycles;
    }

    private int PrefixedData(byte opcode, int page, int mode, int operation, bool second)
    {
        var compare = !second && (operation == 3 || operation == 0x0c);
        var addCompare = second && operation == 3;
        var load = page == 0x10 && operation == 0x0e;
        var store = page == 0x10 && operation == 0x0f && mode != 0;
        if (mode == 0 && operation is 7 or 0x0f) return StoreImmediate(opcode, page);
        if (!compare && !load && !store && !addCompare) return DataInstruction(opcode, 0) + 1;
        var address = mode == 0 ? (ushort)0 : Address(mode);
        var cycles = mode == 0 ? 4 : mode == 3 ? 7 : 6;
        if (store) { WriteWord(address, Load(second ? S : Y)); return cycles; }
        var operand = mode == 0 ? FetchWord() : ReadWord(address);
        if (addCompare)
        {
            AddWord(page == Cpu6809Constants.FirstPrefix ? D : (ushort)(U | Cpu6809Constants.WordHighByte), operand);
            Read(PC);
            return cycles + 1;
        }
        if (compare)
        {
            var register = page == 0x10 ? operation == 3 ? D : Y : operation == 3 ? U : S;
            SubtractWord(register, operand);
            Read(PC);
            return cycles + 1;
        }
        if (second) { S = Load(operand); _stackInitialized = true; }
        else Y = Load(operand);
        return cycles;
    }

    private byte Add(byte value, byte operand, int carry = 0)
    {
        var sum = value + operand + carry;
        Flag(Cpu6809Constants.HalfCarry, ((value & Cpu6809Constants.NibbleMask) + (operand & Cpu6809Constants.NibbleMask) + carry) > Cpu6809Constants.NibbleMask);
        Flag(Cpu6809Constants.Carry, sum > byte.MaxValue);
        Flag(Cpu6809Constants.Overflow, (~(value ^ operand) & (value ^ sum) & Cpu6809Constants.ByteSign) != 0);
        return Nz((byte)sum);
    }

    private byte Subtract(byte value, byte operand, int carry = 0)
    {
        var difference = value - operand - carry;
        Flag(Cpu6809Constants.Carry, difference < 0);
        Flag(Cpu6809Constants.Overflow, ((value ^ operand) & (value ^ difference) & Cpu6809Constants.ByteSign) != 0);
        return Nz((byte)difference);
    }

    private ushort AddWord(ushort value, ushort operand)
    {
        var sum = value + operand;
        Flag(Cpu6809Constants.Carry, sum > ushort.MaxValue);
        Flag(Cpu6809Constants.Overflow, (~(value ^ operand) & (value ^ sum) & Cpu6809Constants.WordSign) != 0);
        _wordResult = (ushort)sum;
        return Nz(_wordResult);
    }

    private ushort SubtractWord(ushort value, ushort operand)
    {
        var difference = value - operand;
        Flag(Cpu6809Constants.Carry, difference < 0);
        Flag(Cpu6809Constants.Overflow, ((value ^ operand) & (value ^ difference) & Cpu6809Constants.WordSign) != 0);
        _wordResult = (ushort)difference;
        return Nz(_wordResult);
    }

    private bool Condition(int condition)
    {
        var signed = IsSet(Cpu6809Constants.Negative) != IsSet(Cpu6809Constants.Overflow);
        return condition switch
        {
            0 => true, 1 => false, 2 => !IsSet(Cpu6809Constants.Carry) && !IsSet(Cpu6809Constants.Zero), 3 => IsSet(Cpu6809Constants.Carry) || IsSet(Cpu6809Constants.Zero),
            4 => !IsSet(Cpu6809Constants.Carry), 5 => IsSet(Cpu6809Constants.Carry), 6 => !IsSet(Cpu6809Constants.Zero), 7 => IsSet(Cpu6809Constants.Zero),
            8 => !IsSet(Cpu6809Constants.Overflow), 9 => IsSet(Cpu6809Constants.Overflow), 10 => !IsSet(Cpu6809Constants.Negative), 11 => IsSet(Cpu6809Constants.Negative),
            12 => !signed, 13 => signed, 14 => !signed && !IsSet(Cpu6809Constants.Zero), _ => signed || IsSet(Cpu6809Constants.Zero)
        };
    }

    private void PushPc() { var stack = S; PushWord(ref stack, PC); S = stack; }
    private ushort PullPc() { var stack = S; var value = PullWord(ref stack); S = stack; return value; }

    private void DecimalAdjust()
    {
        var correction = 0;
        if ((A & Cpu6809Constants.NibbleMask) > 9 || IsSet(Cpu6809Constants.HalfCarry)) correction |= 0x06;
        if (A > 0x99 || IsSet(Cpu6809Constants.Carry)) correction |= 0x60;
        var sum = A + correction;
        Flag(Cpu6809Constants.Carry, IsSet(Cpu6809Constants.Carry) || sum > byte.MaxValue);
        A = Nz((byte)sum);
        Flag(Cpu6809Constants.Overflow, IsSet(Cpu6809Constants.Carry) != ((A & Cpu6809Constants.ByteSign) != 0));
    }

    private ushort ReadTransferRegister(int register, bool exchangeFromWord = false) => register switch
    {
        0 => D, 1 => X, 2 => Y, 3 => U, 4 => S, 5 => PC,
        8 => (ushort)(Cpu6809Constants.WordHighByte | A), 9 => (ushort)(Cpu6809Constants.WordHighByte | B),
        10 => (ushort)(exchangeFromWord ? Cpu6809Constants.WordHighByte | CC : CC << Cpu6809Constants.ByteBits | CC),
        11 => (ushort)(exchangeFromWord ? Cpu6809Constants.WordHighByte | DP : DP << Cpu6809Constants.ByteBits | DP),
        _ => ushort.MaxValue
    };

    private void WriteTransferRegister(int register, ushort value)
    {
        switch (register)
        {
            case 0: D = value; break;
            case 1: X = value; break;
            case 2: Y = value; break;
            case 3: U = value; break;
            case 4: S = value; _stackInitialized = true; break;
            case 5: PC = value; break;
            case 8: A = (byte)value; break;
            case 9: B = (byte)value; break;
            case 10: CC = (byte)value; break;
            case 11: DP = (byte)value; break;
        }
    }

    private void Transfer(bool exchange)
    {
        var post = Fetch();
        var source = post >> 4;
        var destination = post & Cpu6809Constants.NibbleMask;
        var exchangeFromWord = exchange && (source & Cpu6809Constants.ByteRegisterMask) == 0;
        var first = ReadTransferRegister(source, exchangeFromWord);
        var second = ReadTransferRegister(destination, exchangeFromWord);
        WriteTransferRegister(destination, first);
        if (exchange) WriteTransferRegister(source, second);
    }
}
