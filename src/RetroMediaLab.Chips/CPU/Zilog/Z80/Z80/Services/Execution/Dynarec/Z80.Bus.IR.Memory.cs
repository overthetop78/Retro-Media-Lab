using RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Enums;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80BusJitConstants;
using F = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80Flags;
using A = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services.Z80BusIrArithmetic;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services;

public sealed partial class CpuZ80
{
    private sealed partial class BusInstructionEmitter
    {
        private void EmitRelative(J.Value displacement)
        {
            J.Value taken = _operation == CpuZ80Operation.JumpRelative ? C(1)
                : _operation == CpuZ80Operation.DecrementJumpRelative ? NonZero(Register(0))
                : Condition((_opcode >> 3) & 3);
            ConditionalStore(N.Word.Address, taken,
                Word(Add(Load(N.Word.PC), SignedByte(displacement))));
            ConditionalInternal(taken, 5, CpuZ80Flow.InternalRelativeJump);
        }

        private void EmitImmediateByte(J.Value data)
        {
            switch (_operation)
            {
                case CpuZ80Operation.JumpRelative:
                case CpuZ80Operation.JumpRelativeConditional:
                case CpuZ80Operation.DecrementJumpRelative:
                    EmitRelative(data);
                    break;
                case CpuZ80Operation.ArithmeticImmediate:
                    Arithmetic(data);
                    Retire();
                    break;
                case CpuZ80Operation.LoadImmediateByte:
                    if (_registerCode == 6) Write(Load(N.Word.HL), data);
                    else { SetRegister(_registerCode, data); Retire(); }
                    break;
                case CpuZ80Operation.InputImmediate:
                    Store(N.Word.Flow, (uint)CpuZ80Flow.IoRead);
                    Store(N.Word.WZ, Word(Add(Add(Shl(Accumulator, N.ByteBits), data), C(1))));
                    Cycle(Z80BusCycle.IoRead, Or(Shl(Accumulator, N.ByteBits), data), C(0));
                    break;
                case CpuZ80Operation.OutputImmediate:
                    Store(N.Word.Flow, (uint)CpuZ80Flow.IoWrite);
                    LatchByteStore(data);
                    Cycle(Z80BusCycle.IoWrite, Or(Shl(Accumulator, N.ByteBits), data), Accumulator);
                    break;
                default: throw new InvalidOperationException(N.StateError);
            }
        }

        private void EmitImmediateWord()
        {
            J.Value address = Load(N.Word.Address);
            switch (_operation)
            {
                case CpuZ80Operation.Call:
                    Store(N.Word.WZ, address);
                    Push(CpuZ80Operation.Call, Load(N.Word.PC));
                    break;
                case CpuZ80Operation.CallConditional:
                {
                    Store(N.Word.WZ, address);
                    J.Value taken = Condition((_opcode >> 3) & 7);
                    ConditionalStore(N.Word.Operation, taken, C((uint)CpuZ80Operation.Call));
                    ConditionalStore(N.Word.TemporaryWord, taken, Load(N.Word.PC));
                    ConditionalInternal(taken, 1, CpuZ80Flow.InternalPush);
                    break;
                }
                case CpuZ80Operation.LoadImmediatePair:
                    SetPair(_pairCode, address);
                    Retire();
                    break;
                case CpuZ80Operation.ReadAbsoluteByte:
                    LatchNext(address);
                    Store(N.Word.RegisterCode, 7);
                    Read(address, CpuZ80Flow.ReadRegister);
                    break;
                case CpuZ80Operation.WriteAbsoluteByte:
                    LatchByteStore(address);
                    Write(address, Accumulator);
                    break;
                case CpuZ80Operation.ReadAbsoluteWord:
                    LatchNext(address);
                    Read(address, CpuZ80Flow.ReadWordLow);
                    break;
                case CpuZ80Operation.WriteAbsoluteWord:
                    LatchNext(address);
                    Store(N.Word.TemporaryWord, Pair(_pairCode));
                    Write(address, Byte(Load(N.Word.TemporaryWord)), CpuZ80Flow.WriteWordLow);
                    break;
                case CpuZ80Operation.JumpAbsolute:
                    Store(N.Word.WZ, address);
                    Store(N.Word.PC, address);
                    Retire();
                    break;
                case CpuZ80Operation.JumpConditional:
                    Store(N.Word.WZ, address);
                    ConditionalStore(N.Word.PC, Condition((_opcode >> 3) & 7), address);
                    Retire();
                    break;
                default: throw new InvalidOperationException(N.StateError);
            }
        }

        private void EmitDisplacement(J.Value displacement)
        {
            Store(N.Word.Address, Word(Add(ActivePair, SignedByte(displacement))));
            Store(N.Word.WZ, Load(N.Word.Address));
            if (_operation == CpuZ80Operation.IndexedImmediate) Operand(CpuZ80Flow.IndexImmediate);
            else Internal(5, CpuZ80Flow.InternalIndexedAccess);
        }

        private void EmitIndexedAccess()
        {
            J.Value address = Load(N.Word.Address);
            switch (_operation)
            {
                case CpuZ80Operation.IndexedReadRegister:
                    Read(address, CpuZ80Flow.ReadIndexedRegister); break;
                case CpuZ80Operation.IndexedWriteRegister:
                    Write(address, Register(_registerCode, substituteIndex: false)); break;
                case CpuZ80Operation.IndexedImmediate:
                    Write(address, Load(N.Word.Low)); break;
                case CpuZ80Operation.IndexedArithmetic:
                    Read(address, CpuZ80Flow.ReadArithmetic); break;
                case CpuZ80Operation.IncrementMemory:
                case CpuZ80Operation.DecrementMemory:
                    Read(address, CpuZ80Flow.ReadModifyWrite); break;
                default: throw new InvalidOperationException(N.StateError);
            }
        }

        private J.Value EmitRotateDigits(J.Value data)
        {
            J.Value accumulator = Accumulator, result;
            if (_operation == CpuZ80Operation.RotateDigitsLeft)
            {
                result = Byte(Or(Shl(data, 4), And(accumulator, 15)));
                SetAccumulator(Or(And(accumulator, 0xf0), Shr(data, 4)));
            }
            else
            {
                result = Or(Shl(And(accumulator, 15), 4), Shr(data, 4));
                SetAccumulator(Or(And(accumulator, 0xf0), And(data, 15)));
            }
            A.Result logical = A.Logic8(_b, Accumulator, C(0), 6);
            SetFlags(Or(logical.Flags, And(Flags, F.Carry)));
            return result;
        }

        private void EmitMemoryModification()
        {
            J.Value value;
            if (_operation == CpuZ80Operation.CbMemory)
            {
                value = ModifyBits(Load(N.Word.Low));
                if (_index != CpuZ80Index.None && _registerCode != 6)
                    SetRegister(_registerCode, value, substituteIndex: false);
            }
            else if (_operation is CpuZ80Operation.RotateDigitsLeft or CpuZ80Operation.RotateDigitsRight)
                value = EmitRotateDigits(Load(N.Word.Low));
            else
            {
                A.Result result = A.IncrementDecrement8(_b, Load(N.Word.Low), Flags,
                    _operation != CpuZ80Operation.IncrementMemory);
                SetFlags(result.Flags);
                value = result.Value;
            }
            Write(Load(N.Word.Address), value);
        }
    }
}
