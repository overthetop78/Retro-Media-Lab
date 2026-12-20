using Cpu80186Timings = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;
using static RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private int Execute(byte opcode)
    {
        if (opcode < 0x40 && (opcode & 7) < 6) return ArithmeticInstruction(opcode);
        if (opcode is >= 0x40 and <= 0x4f) { var registerIndex = opcode & 7; _registers[registerIndex] = (ushort)Increment(_registers[registerIndex], (opcode & 8) != 0, true); return Cpu80186Timings.RegisterAlu; }
        if (opcode is >= 0x50 and <= 0x57) { PushRegister(opcode & RegisterMask); return Cpu80186Timings.RegisterPush; }
        if (opcode is >= 0x58 and <= 0x5f) { _registers[opcode & 7] = Pop(); return Cpu80186Timings.RegisterPop; }
        if (opcode is >= 0x70 and <= 0x7f) { var displacement = (sbyte)Fetch(); if (Condition(opcode & 15)) { TransferControl((ushort)(IP + displacement)); return Cpu80186Timings.ConditionalJumpTaken; } return Cpu80186Timings.ConditionalJumpNotTaken; }
        if (opcode is >= 0x90 and <= 0x97) { var registerIndex = opcode & 7; (_registers[Ax], _registers[registerIndex]) = (_registers[registerIndex], _registers[Ax]); return Cpu80186Timings.AccumulatorExchange; }
        if (opcode is >= 0xb0 and <= 0xb7) { SetByteRegister(opcode & 7, Fetch()); return Cpu80186Timings.ByteImmediateMove; }
        if (opcode is >= 0xb8 and <= 0xbf) { _registers[opcode & 7] = FetchWord(); return Cpu80186Timings.WordImmediateMove; }
        byte modrm; Operand operand; ushort offset; int value; int source; int index; bool word;
        switch (opcode)
        {
            case 0x06: case 0x0e: case 0x16: case 0x1e: Push(_segments[(opcode >> 3) & 3]); return Cpu80186Timings.SegmentPush;
            case 0x07: case 0x17: case 0x1f:
                index = (opcode >> 3) & 3; _segments[index] = Pop();
                _interruptDelay = 1; _suppressSingleStep = true; return Cpu80186Timings.SegmentPop;
            case 0x27: case 0x2f: DecimalAdjust(opcode == 0x2f); return Cpu80186Timings.DecimalAdjust;
            case 0x37: case 0x3f: AsciiAdjust(opcode == 0x3f); return opcode == 0x3f ? Cpu80186Timings.AsciiSubtractAdjust : Cpu80186Timings.AsciiAddAdjust;
            case 0x60:
                var stack = _registers[Sp];
                for (var i = 0; i < 8; i++) Push(i == Sp ? stack : _registers[i]); return Cpu80186Timings.PushAll;
            case 0x61:
                for (var i = 7; i >= 0; i--) { var popped = Pop(); if (i != Sp) _registers[i] = popped; } return Cpu80186Timings.PopAll;
            case 0x62:
                modrm = Fetch(); operand = Decode(modrm);
                if (operand.Register) { Interrupt(InvalidOpcodeVector); return Cpu80186Timings.ExceptionDecode; }
                var bound = (short)_registers[(modrm >> 3) & 7];
                var lowerBound = (short)ReadWord(operand.Segment, operand.Offset);
                var upperBound = (short)ReadWord(operand.Segment, operand.Offset, 2);
                if (bound < lowerBound || bound > upperBound) Interrupt(BoundsVector);
                return Cpu80186Timings.Bounds;
            case 0x68: Push(FetchWord()); return Cpu80186Timings.RegisterPush;
            case 0x6a: Push((ushort)(short)(sbyte)Fetch()); return Cpu80186Timings.RegisterPush;
            case 0x69: case 0x6b:
                modrm = Fetch(); operand = Decode(modrm); value = (short)Load(operand, true); source = opcode == 0x69 ? (short)FetchWord() : (sbyte)Fetch();
                var product = value * source; _registers[(modrm >> 3) & 7] = (ushort)product;
                Flag(Carry, product != (short)product); Flag(Overflow, Has(Carry));
                return (opcode == 0x69 ? Cpu80186Timings.ImmediateMultiplyWord : Cpu80186Timings.ImmediateMultiplyByte) + (operand.Register ? 0 : Cpu80186Timings.ImmediateMultiplyMemoryOperand);
            case 0x6c: case 0x6d: case 0x6e: case 0x6f:
            case 0xa4: case 0xa5: case 0xa6: case 0xa7: case 0xaa: case 0xab: case 0xac: case 0xad: case 0xae: case 0xaf:
                return StringInstruction(opcode);
            case 0x80: case 0x81: case 0x82: case 0x83:
                word = (opcode & 1) != 0; modrm = Fetch(); operand = Decode(modrm);
                source = opcode == 0x83 ? (ushort)(short)(sbyte)Fetch() : word ? FetchWord() : Fetch();
                value = Alu((modrm >> 3) & 7, Load(operand, word), source, word);
                if (((modrm >> 3) & 7) != 7) Store(operand, word, value);
                return operand.Register ? Cpu80186Timings.ImmediateAlu : ((modrm >> 3) & 7) == 7 ? Cpu80186Timings.MemoryAlu : Cpu80186Timings.ImmediateMemoryAlu;
            case 0x84: case 0x85:
                word = (opcode & 1) != 0; modrm = Fetch(); operand = Decode(modrm); index = (modrm >> 3) & 7;
                Alu(4, Load(operand, word), word ? _registers[index] : ByteRegister(index), word); return operand.Register ? Cpu80186Timings.RegisterAlu : Cpu80186Timings.MemoryAlu;
            case 0x86: case 0x87:
                word = (opcode & 1) != 0; modrm = Fetch(); operand = Decode(modrm); index = (modrm >> 3) & 7;
                value = Load(operand, word); Store(operand, word, word ? _registers[index] : ByteRegister(index));
                if (word) _registers[index] = (ushort)value; else SetByteRegister(index, value); return operand.Register ? Cpu80186Timings.RegisterExchange : Cpu80186Timings.MemoryExchange;
            case 0x88: case 0x89: case 0x8a: case 0x8b:
                word = (opcode & 1) != 0; modrm = Fetch(); operand = Decode(modrm); index = (modrm >> 3) & 7;
                if ((opcode & 2) == 0) Store(operand, word, word ? _registers[index] : ByteRegister(index));
                else { value = Load(operand, word); if (word) _registers[index] = (ushort)value; else SetByteRegister(index, value); } return operand.Register ? Cpu80186Timings.RegisterMove : (opcode & 2) != 0 ? Cpu80186Timings.MemoryToRegisterMove : Cpu80186Timings.RegisterToMemoryMove;
            case 0x8c: case 0x8e:
                modrm = Fetch(); operand = Decode(modrm); index = (modrm >> 3) & 7;
                if (index >= _segments.Length || opcode == 0x8e && index == Cs) { Interrupt(InvalidOpcodeVector); return Cpu80186Timings.ExceptionDecode; }
                if (opcode == 0x8c) Store(operand, true, _segments[index]);
                else { _segments[index] = (ushort)Load(operand, true); _interruptDelay = 1; _suppressSingleStep = true; } return operand.Register ? Cpu80186Timings.RegisterMove : opcode == 0x8c ? Cpu80186Timings.SegmentToMemoryMove : Cpu80186Timings.MemoryToRegisterMove;
            case 0x8d:
                modrm = Fetch(); operand = Decode(modrm);
                if (operand.Register) Interrupt(InvalidOpcodeVector); else _registers[(modrm >> 3) & 7] = operand.Offset; return Cpu80186Timings.EffectiveAddress;
            case 0x8f:
                modrm = Fetch(); operand = Decode(modrm);
                if (((modrm >> ModRmOperationShift) & RegisterMask) != 0) { Interrupt(InvalidOpcodeVector); return Cpu80186Timings.ExceptionDecode; }
                Store(operand, true, Pop()); return operand.Register ? Cpu80186Timings.RegisterPop : Cpu80186Timings.MemoryPop;
            case 0x98: _registers[Ax] = (ushort)(short)(sbyte)ByteRegister(Ax); return Cpu80186Timings.ByteToWord;
            case 0x99: _registers[Dx] = (short)_registers[Ax] < 0 ? ushort.MaxValue : (ushort)0; return Cpu80186Timings.WordToDoubleWord;
            case 0x9a:
                offset = FetchWord(); var segment = FetchWord(); Push(_segments[Cs]); Push(IP); TransferControl(offset, segment); return Cpu80186Timings.FarCall;
            case 0x9b:
                _suppressSingleStep = true;
                if (CoprocessorBusy) { _waiting = true; IP = _start; }
                else _interruptDelay = 1;
                return Cpu80186Timings.Wait;
            case 0x9c: Push((ushort)(_flags | ReservedHigh)); return Cpu80186Timings.PushFlags;
            case 0x9d: _flags = (ushort)((Pop() & 0x0fd5) | Reserved); return Cpu80186Timings.PopFlags;
            case 0x9e: _flags = (ushort)((_flags & 0xff00) | (ByteRegister(4) & 0xd5) | Reserved); return Cpu80186Timings.StoreFlags;
            case 0x9f: SetByteRegister(4, _flags); return Cpu80186Timings.LoadFlags;
            case 0xa0: case 0xa1: case 0xa2: case 0xa3:
                word = (opcode & 1) != 0; offset = FetchWord(); operand = new(false, 0, _segmentOverride >= 0 ? _segmentOverride : Ds, offset);
                if ((opcode & 2) != 0) Store(operand, word, word ? _registers[Ax] : ByteRegister(Ax));
                else { value = Load(operand, word); if (word) _registers[Ax] = (ushort)value; else SetByteRegister(Ax, value); } return (opcode & 2) != 0 ? Cpu80186Timings.AccumulatorStore : Cpu80186Timings.AccumulatorLoad;
            case 0xa8: case 0xa9: word = (opcode & 1) != 0; Alu(4, word ? _registers[Ax] : ByteRegister(Ax), word ? FetchWord() : Fetch(), word); return word ? Cpu80186Timings.ImmediateAlu : Cpu80186Timings.ByteAccumulatorAlu;
            case 0xc0: case 0xc1: case 0xd0: case 0xd1: case 0xd2: case 0xd3:
                word = (opcode & 1) != 0; modrm = Fetch(); operand = Decode(modrm);
                var count = opcode < 0xd0 ? Fetch() : opcode < 0xd2 ? 1 : ByteRegister(Cx);
                value = Load(operand, word);
                count &= ShiftCountMask;
                if (count != 0) Store(operand, word, Shift((modrm >> 3) & 7, value, count, word)); return opcode is 0xd0 or 0xd1 ? operand.Register ? Cpu80186Timings.RegisterShiftOne : Cpu80186Timings.MemoryShiftOne : (operand.Register ? Cpu80186Timings.RegisterShiftBase : Cpu80186Timings.MemoryShiftBase) + count;
            case 0xc2: offset = FetchWord(); TransferControl(Pop()); _registers[Sp] += offset; return Cpu80186Timings.ReturnNearImmediate;
            case 0xc3: TransferControl(Pop()); return Cpu80186Timings.ReturnNear;
            case 0xc4: case 0xc5:
                modrm = Fetch(); operand = Decode(modrm);
                if (operand.Register) { Interrupt(InvalidOpcodeVector); return Cpu80186Timings.ExceptionDecode; }
                _registers[(modrm >> 3) & 7] = ReadWord(operand.Segment, operand.Offset);
                _segments[opcode == 0xc4 ? Es : Ds] = ReadWord(operand.Segment, operand.Offset, 2); return Cpu80186Timings.PointerLoad;
            case 0xc6: case 0xc7:
                word = (opcode & 1) != 0; modrm = Fetch(); operand = Decode(modrm);
                if (((modrm >> ModRmOperationShift) & RegisterMask) != 0) { Interrupt(InvalidOpcodeVector); return Cpu80186Timings.ExceptionDecode; }
                Store(operand, word, word ? FetchWord() : Fetch()); return operand.Register ? word ? Cpu80186Timings.WordImmediateMove : Cpu80186Timings.ByteImmediateMove : word ? Cpu80186Timings.WordImmediateMemoryMove : Cpu80186Timings.ByteImmediateMemoryMove;
            case 0xc8:
                var allocation = FetchWord(); var nesting = Fetch() & 31;
                Push(_registers[Bp]); var frame = _registers[Sp];
                if (nesting > 0) { for (var i = 1; i < nesting; i++) { _registers[Bp] -= 2; Push(ReadWord(Ss, _registers[Bp])); } Push(frame); }
                _registers[Bp] = frame; _registers[Sp] -= allocation; return nesting == 0 ? Cpu80186Timings.EnterZero : nesting == 1 ? Cpu80186Timings.EnterOne : Cpu80186Timings.EnterNestedBase + Cpu80186Timings.EnterNestedLevel * (nesting - 1);
            case 0xc9: _registers[Sp] = _registers[Bp]; _registers[Bp] = Pop(); return Cpu80186Timings.Leave;
            case 0xca:
                var stackAdjustment = FetchWord();
                offset = Pop();
                TransferControl(offset, Pop());
                _registers[Sp] += stackAdjustment;
                return Cpu80186Timings.ReturnFarImmediate;
            case 0xcb: offset = Pop(); TransferControl(offset, Pop()); return Cpu80186Timings.ReturnFar;
            case 0xcc: Interrupt(3); return 0;
            case 0xcd: Interrupt(Fetch()); return Cpu80186Timings.InterruptImmediate;
            case 0xce: if (!Has(Overflow)) return Cpu80186Timings.OverflowInterruptNotTaken; Interrupt(4); return Cpu80186Timings.OverflowInterruptTaken;
            case 0xcf:
                offset = Pop();
                TransferControl(offset, Pop());
                _flags = (ushort)((Pop() & 0x0fd5) | Reserved);
                _interruptStatus &= unchecked((ushort)~Constants.Interrupt80186Constants.DmaHalt);
                return Cpu80186Timings.ReturnInterrupt;
            case 0xd4:
                var radix = Fetch(); if (radix == 0) { Interrupt(DivideVector); return Cpu80186Timings.ExceptionDecode; }
                value = ByteRegister(Ax); SetByteRegister(4, value / radix); SetByteRegister(Ax, SetResult(value % radix, false)); return Cpu80186Timings.AsciiMultiplyAdjust;
            case 0xd5: value = ByteRegister(Ax) + ByteRegister(4) * Fetch(); _registers[Ax] = (ushort)SetResult(value, false); return Cpu80186Timings.AsciiDivideAdjust;
            case 0xd6: SetByteRegister(Ax, Has(Carry) ? 255 : 0); return Cpu80186Timings.SetCarryAccumulator;
            case 0xd7: SetByteRegister(Ax, ReadByte(_segmentOverride >= 0 ? _segmentOverride : Ds, (ushort)(_registers[Bx] + ByteRegister(Ax)))); return Cpu80186Timings.Translate;
            case >= 0xd8 and <= 0xdf: return EscapeInstruction();
            case 0xe0: case 0xe1: case 0xe2: case 0xe3:
                var displacement = (sbyte)Fetch();
                var taken = opcode == 0xe3 ? _registers[Cx] == 0 : --_registers[Cx] != 0 && (opcode == 0xe2 || Has(Zero) == (opcode == 0xe1));
                if (taken) TransferControl((ushort)(IP + displacement)); return opcode == 0xe3 ? taken ? Cpu80186Timings.CountZeroTaken : Cpu80186Timings.CountZeroNotTaken : taken ? Cpu80186Timings.LoopTaken : Cpu80186Timings.LoopNotTaken;
            case 0xe4: case 0xe5: case 0xec: case 0xed:
                var port = opcode < 0xec ? Fetch() : _registers[Dx];
                if ((opcode & 1) != 0) _registers[Ax] = ReadIoWord(port);
                else SetByteRegister(Ax, ReadIoByte(port));
                return opcode < 0xec ? Cpu80186Timings.ImmediateInput : Cpu80186Timings.RegisterInput;
            case 0xe6: case 0xe7: case 0xee: case 0xef:
                var outPort = opcode < 0xee ? Fetch() : _registers[Dx];
                if ((opcode & 1) != 0) WriteIoWord(outPort, _registers[Ax]);
                else WriteIoAccumulatorByte(outPort);
                return opcode < 0xee ? Cpu80186Timings.ImmediateOutput : Cpu80186Timings.RegisterOutput;
            case 0xe8: offset = FetchWord(); var next = IP; Push(next); TransferControl((ushort)(next + (short)offset)); return Cpu80186Timings.NearCall;
            case 0xe9: offset = FetchWord(); TransferControl((ushort)(IP + (short)offset)); return Cpu80186Timings.Jump;
            case 0xea: offset = FetchWord(); TransferControl(offset, FetchWord()); return Cpu80186Timings.Jump;
            case 0xeb: var relative = (sbyte)Fetch(); TransferControl((ushort)(IP + relative)); return Cpu80186Timings.Jump;
            case 0xf4: _halted = true; return Cpu80186Timings.Halt;
            case 0xf5: Flag(Carry, !Has(Carry)); return Cpu80186Timings.FlagOperation;
            case 0xf6: case 0xf7:
                word = (opcode & 1) != 0; modrm = Fetch(); operand = Decode(modrm); value = Load(operand, word); index = (modrm >> 3) & 7;
                if (index <= 1) Alu(4, value, word ? FetchWord() : Fetch(), word);
                else if (index == 2) Store(operand, word, ~value);
                else if (index == 3) Store(operand, word, Alu(5, 0, value, word));
                else MultiplyDivide(index, value, word);
                return index >= 4 ? MultiplyDivideCycles(index, word, operand.Register) : operand.Register ? index <= 1 ? Cpu80186Timings.ImmediateAlu : Cpu80186Timings.RegisterUnary : Cpu80186Timings.MemoryUnary;
            case 0xf8: Flag(Carry, false); return Cpu80186Timings.FlagOperation;
            case 0xf9: Flag(Carry, true); return Cpu80186Timings.FlagOperation;
            case 0xfa: Flag(InterruptEnable, false); return Cpu80186Timings.FlagOperation;
            case 0xfb: Flag(InterruptEnable, true); _interruptDelay = 1; return Cpu80186Timings.FlagOperation;
            case 0xfc: Flag(Direction, false); return Cpu80186Timings.FlagOperation;
            case 0xfd: Flag(Direction, true); return Cpu80186Timings.FlagOperation;
            case 0xfe: case 0xff: return GroupFive(opcode);
            default: Interrupt(InvalidOpcodeVector); return Cpu80186Timings.ExceptionDecode;
        }
    }
    private int ArithmeticInstruction(byte opcode)
    {
        var operation = opcode >> 3; var form = opcode & 7; var word = (form & 1) != 0;
        if (form >= 4)
        {
            var result = Alu(operation, word ? _registers[Ax] : ByteRegister(Ax), word ? FetchWord() : Fetch(), word);
            if (operation != 7) { if (word) _registers[Ax] = (ushort)result; else SetByteRegister(Ax, result); }
            return word ? Cpu80186Timings.ImmediateAlu : Cpu80186Timings.ByteAccumulatorAlu;
        }
        var modrm = Fetch(); var operand = Decode(modrm); var register = (modrm >> 3) & 7;
        var left = Load(operand, word); var right = word ? _registers[register] : ByteRegister(register);
        var toRegister = (form & 2) != 0;
        var value = toRegister ? Alu(operation, right, left, word) : Alu(operation, left, right, word);
        if (operation != 7)
        {
            if (!toRegister) Store(operand, word, value);
            else if (word) _registers[register] = (ushort)value; else SetByteRegister(register, value);
        }
        return operand.Register ? Cpu80186Timings.RegisterAlu : Cpu80186Timings.MemoryAlu;
    }
    private int GroupFive(byte opcode)
    {
        var word = opcode == 0xff; var modrm = Fetch(); var operand = Decode(modrm); var operation = (modrm >> 3) & 7;
        var value = Load(operand, word);
        if (operation <= 1) Store(operand, word, Increment(value, operation == 1, word));
        else if (!word || operation == 7) Interrupt(InvalidOpcodeVector);
        else if (operation == 2) { Push(IP); TransferControl((ushort)value); }
        else if (operation is 3 or 5)
        {
            if (operand.Register) { Interrupt(InvalidOpcodeVector); return Cpu80186Timings.ExceptionDecode; }
            var segment = ReadWord(operand.Segment, operand.Offset, 2);
            if (operation == 3) { Push(_segments[Cs]); Push(IP); }
            TransferControl((ushort)value, segment);
        }
        else if (operation == 4) TransferControl((ushort)value);
        else if (operation == 6)
        {
            if (operand.Register) PushRegister(operand.Index);
            else Push((ushort)value);
        }
        return operation switch
        {
            0 or 1 => operand.Register ? Cpu80186Timings.RegisterAlu : Cpu80186Timings.MemoryIncrement,
            2 => operand.Register ? Cpu80186Timings.RegisterCall : Cpu80186Timings.MemoryNearCall,
            3 => Cpu80186Timings.MemoryFarCall,
            4 => operand.Register ? Cpu80186Timings.RegisterJump : Cpu80186Timings.MemoryNearJump,
            5 => Cpu80186Timings.MemoryFarJump,
            6 => operand.Register ? Cpu80186Timings.RegisterPush : Cpu80186Timings.MemoryPush,
            _ => 0
        };
    }

    private static int MultiplyDivideCycles(int operation, bool word, bool register)
    {
        var cycles = operation switch
        {
            4 => word ? Cpu80186Timings.MultiplyWord : Cpu80186Timings.MultiplyByte,
            5 => word ? Cpu80186Timings.SignedMultiplyWord : Cpu80186Timings.SignedMultiplyByte,
            6 => word ? Cpu80186Timings.DivideWord : Cpu80186Timings.DivideByte,
            _ => word ? Cpu80186Timings.SignedDivideWord : Cpu80186Timings.SignedDivideByte
        };
        return cycles + (register ? 0 : Cpu80186Timings.ArithmeticMemoryOperand);
    }
}
