using Z80CompilationArithmetic = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation.Z80CompilationArithmetic;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Enums;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Z80BusCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80BusCompilationConstants;
using Z80Flags = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80Flags;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Services;

public sealed partial class CpuZ80
{
    private sealed partial class BusInstructionEmitter
    {
        private void EmitRelative(Dynarec.Value displacement)
        {
            Dynarec.Value taken = _operation == CpuZ80Operation.JumpRelative ? C(1)
                : _operation == CpuZ80Operation.DecrementJumpRelative ? NonZero(Register(0))
                : Condition((_opcode >> 3) & 3);
            ConditionalStore(Z80BusCompilationConstants.Word.Address, taken,
                Word(Add(Load(Z80BusCompilationConstants.Word.PC), SignedByte(displacement))));
            ConditionalInternal(taken, 5, CpuZ80Flow.InternalRelativeJump);
        }

        private void EmitImmediateByte(Dynarec.Value data)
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
                    if (_registerCode == 6) Write(Load(Z80BusCompilationConstants.Word.HL), data);
                    else { SetRegister(_registerCode, data); Retire(); }
                    break;
                case CpuZ80Operation.InputImmediate:
                    Store(Z80BusCompilationConstants.Word.Flow, (uint)CpuZ80Flow.IoRead);
                    Store(Z80BusCompilationConstants.Word.WZ, Word(Add(Add(Shl(Accumulator, Z80BusCompilationConstants.ByteBits), data), C(1))));
                    Cycle(Z80BusCycle.IoRead, Or(Shl(Accumulator, Z80BusCompilationConstants.ByteBits), data), C(0));
                    break;
                case CpuZ80Operation.OutputImmediate:
                    Store(Z80BusCompilationConstants.Word.Flow, (uint)CpuZ80Flow.IoWrite);
                    LatchByteStore(data);
                    Cycle(Z80BusCycle.IoWrite, Or(Shl(Accumulator, Z80BusCompilationConstants.ByteBits), data), Accumulator);
                    break;
                default: throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            }
        }

        private void EmitImmediateWord()
        {
            Dynarec.Value address = Load(Z80BusCompilationConstants.Word.Address);
            switch (_operation)
            {
                case CpuZ80Operation.Call:
                    Store(Z80BusCompilationConstants.Word.WZ, address);
                    Push(CpuZ80Operation.Call, Load(Z80BusCompilationConstants.Word.PC));
                    break;
                case CpuZ80Operation.CallConditional:
                {
                    Store(Z80BusCompilationConstants.Word.WZ, address);
                    Dynarec.Value taken = Condition((_opcode >> 3) & 7);
                    ConditionalStore(Z80BusCompilationConstants.Word.Operation, taken, C((uint)CpuZ80Operation.Call));
                    ConditionalStore(Z80BusCompilationConstants.Word.TemporaryWord, taken, Load(Z80BusCompilationConstants.Word.PC));
                    ConditionalInternal(taken, 1, CpuZ80Flow.InternalPush);
                    break;
                }
                case CpuZ80Operation.LoadImmediatePair:
                    SetPair(_pairCode, address);
                    Retire();
                    break;
                case CpuZ80Operation.ReadAbsoluteByte:
                    LatchNext(address);
                    Store(Z80BusCompilationConstants.Word.RegisterCode, 7);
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
                    Store(Z80BusCompilationConstants.Word.TemporaryWord, Pair(_pairCode));
                    Write(address, Byte(Load(Z80BusCompilationConstants.Word.TemporaryWord)), CpuZ80Flow.WriteWordLow);
                    break;
                case CpuZ80Operation.JumpAbsolute:
                    Store(Z80BusCompilationConstants.Word.WZ, address);
                    Store(Z80BusCompilationConstants.Word.PC, address);
                    Retire();
                    break;
                case CpuZ80Operation.JumpConditional:
                    Store(Z80BusCompilationConstants.Word.WZ, address);
                    ConditionalStore(Z80BusCompilationConstants.Word.PC, Condition((_opcode >> 3) & 7), address);
                    Retire();
                    break;
                default: throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            }
        }

        private void EmitDisplacement(Dynarec.Value displacement)
        {
            Store(Z80BusCompilationConstants.Word.Address, Word(Add(ActivePair, SignedByte(displacement))));
            Store(Z80BusCompilationConstants.Word.WZ, Load(Z80BusCompilationConstants.Word.Address));
            if (_operation == CpuZ80Operation.IndexedImmediate) Operand(CpuZ80Flow.IndexImmediate);
            else Internal(5, CpuZ80Flow.InternalIndexedAccess);
        }

        private void EmitIndexedAccess()
        {
            Dynarec.Value address = Load(Z80BusCompilationConstants.Word.Address);
            switch (_operation)
            {
                case CpuZ80Operation.IndexedReadRegister:
                    Read(address, CpuZ80Flow.ReadIndexedRegister); break;
                case CpuZ80Operation.IndexedWriteRegister:
                    Write(address, Register(_registerCode, substituteIndex: false)); break;
                case CpuZ80Operation.IndexedImmediate:
                    Write(address, Load(Z80BusCompilationConstants.Word.Low)); break;
                case CpuZ80Operation.IndexedArithmetic:
                    Read(address, CpuZ80Flow.ReadArithmetic); break;
                case CpuZ80Operation.IncrementMemory:
                case CpuZ80Operation.DecrementMemory:
                    Read(address, CpuZ80Flow.ReadModifyWrite); break;
                default: throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            }
        }

        private Dynarec.Value EmitRotateDigits(Dynarec.Value data)
        {
            Dynarec.Value accumulator = Accumulator, result;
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
            Z80CompilationArithmetic.Result logical = Z80CompilationArithmetic.Logic8(_b, FlagsAccess, Accumulator, C(0), 6);
            SetFlags(Or(logical.Flags, And(Flags, Z80Flags.Carry)));
            return result;
        }

        private void EmitMemoryModification()
        {
            Dynarec.Value value;
            if (_operation == CpuZ80Operation.CbMemory)
            {
                value = ModifyBits(Load(Z80BusCompilationConstants.Word.Low));
                if (_index != CpuZ80Index.None && _registerCode != 6)
                    SetRegister(_registerCode, value, substituteIndex: false);
            }
            else if (_operation is CpuZ80Operation.RotateDigitsLeft or CpuZ80Operation.RotateDigitsRight)
                value = EmitRotateDigits(Load(Z80BusCompilationConstants.Word.Low));
            else
            {
                Z80CompilationArithmetic.Result result = Z80CompilationArithmetic.IncrementDecrement8(_b, FlagsAccess, Load(Z80BusCompilationConstants.Word.Low), Flags,
                    _operation != CpuZ80Operation.IncrementMemory);
                SetFlags(result.Flags);
                value = result.Value;
            }
            Write(Load(Z80BusCompilationConstants.Word.Address), value);
        }
    }
}
