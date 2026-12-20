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
        private Dynarec.Value Sample => Load(Z80BusCompilationConstants.Word.SampledData);
        private Dynarec.Value AcquiredWord => Or(Load(Z80BusCompilationConstants.Word.Low), Shl(Sample, Z80BusCompilationConstants.ByteBits));

        private void EmitInterruptAcknowledge()
        {
            switch (_interruptMode)
            {
                case Z80InterruptMode.Mode0:
                    Control(Z80BusCompilationConstants.ControlAction.InterruptSequence, false);
                    Store(Z80BusCompilationConstants.Word.Opcode, Sample);
                    EmitBase();
                    break;
                case Z80InterruptMode.Mode1:
                    Store(Z80BusCompilationConstants.Word.Address, Z80BusCompilationConstants.Mode1Vector);
                    Store(Z80BusCompilationConstants.Word.WZ, Z80BusCompilationConstants.Mode1Vector);
                    Push(CpuZ80Operation.Restart, Load(Z80BusCompilationConstants.Word.PC));
                    break;
                case Z80InterruptMode.Mode2:
                    Store(Z80BusCompilationConstants.Word.Address, Or(Shl(Load(Z80BusCompilationConstants.Word.I), Z80BusCompilationConstants.ByteBits), Sample));
                    Push(CpuZ80Operation.InterruptMode2, Load(Z80BusCompilationConstants.Word.PC));
                    break;
                default: throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            }
        }

        private void EmitBusCompleted()
        {
            switch (_flow)
            {
                case CpuZ80Flow.HaltFetch:
                case CpuZ80Flow.SpecialResetFetch:
                    Call(Z80BusCompilationConstants.Helper.Boundary);
                    break;
                case CpuZ80Flow.NmiFetch:
                    Store(Z80BusCompilationConstants.Word.Address, Z80BusCompilationConstants.NmiVector);
                    Store(Z80BusCompilationConstants.Word.WZ, Z80BusCompilationConstants.NmiVector);
                    Push(CpuZ80Operation.InterruptNmi, Load(Z80BusCompilationConstants.Word.PC));
                    break;
                case CpuZ80Flow.InterruptAcknowledge:
                    EmitInterruptAcknowledge();
                    break;
                case CpuZ80Flow.InterruptVectorLow:
                    Store(Z80BusCompilationConstants.Word.Low, Sample);
                    Read(Word(Add(Load(Z80BusCompilationConstants.Word.Address), C(1))), CpuZ80Flow.InterruptVectorHigh);
                    break;
                case CpuZ80Flow.InterruptVectorHigh:
                    Store(Z80BusCompilationConstants.Word.PC, AcquiredWord);
                    Store(Z80BusCompilationConstants.Word.WZ, Load(Z80BusCompilationConstants.Word.PC));
                    Control(Z80BusCompilationConstants.ControlAction.InterruptSequence, false);
                    Call(Z80BusCompilationConstants.Helper.Boundary);
                    break;
                case CpuZ80Flow.Fetch:
                case CpuZ80Flow.PrefixIndex:
                    Store(Z80BusCompilationConstants.Word.Opcode, Sample);
                    EmitBase();
                    break;
                case CpuZ80Flow.PrefixEd:
                    Store(Z80BusCompilationConstants.Word.Opcode, Sample);
                    EmitEd();
                    break;
                case CpuZ80Flow.PrefixCb:
                    Store(Z80BusCompilationConstants.Word.Opcode, Sample);
                    EmitCb();
                    break;
                case CpuZ80Flow.ImmediateByte:
                    EmitImmediateByte(Sample);
                    break;
                case CpuZ80Flow.ImmediateLow:
                    Store(Z80BusCompilationConstants.Word.Low, Sample);
                    Operand(CpuZ80Flow.ImmediateHigh);
                    break;
                case CpuZ80Flow.ImmediateHigh:
                    Store(Z80BusCompilationConstants.Word.Address, AcquiredWord);
                    EmitImmediateWord();
                    break;
                case CpuZ80Flow.ReadRegister:
                case CpuZ80Flow.ReadIndexedRegister:
                    SetRegister(_registerCode, Sample, substituteIndex: _flow == CpuZ80Flow.ReadRegister);
                    Retire();
                    break;
                case CpuZ80Flow.IndexDisplacement:
                    EmitDisplacement(Sample);
                    break;
                case CpuZ80Flow.IndexImmediate:
                    Store(Z80BusCompilationConstants.Word.Low, Sample);
                    Internal(2, CpuZ80Flow.InternalIndexedAccess);
                    break;
                case CpuZ80Flow.IndexCbDisplacement:
                    Store(Z80BusCompilationConstants.Word.Address, Word(Add(ActivePair, SignedByte(Sample))));
                    Store(Z80BusCompilationConstants.Word.WZ, Load(Z80BusCompilationConstants.Word.Address));
                    Operand(CpuZ80Flow.IndexCbOpcode);
                    break;
                case CpuZ80Flow.IndexCbOpcode:
                    Store(Z80BusCompilationConstants.Word.Opcode, Sample);
                    EmitIndexedCb();
                    break;
                case CpuZ80Flow.ExchangeLow:
                    Store(Z80BusCompilationConstants.Word.Low, Sample);
                    Read(Word(Add(Load(Z80BusCompilationConstants.Word.SP), C(1))), CpuZ80Flow.ExchangeHigh);
                    break;
                case CpuZ80Flow.ExchangeHigh:
                    Store(Z80BusCompilationConstants.Word.Address, AcquiredWord);
                    Internal(1, CpuZ80Flow.InternalExchangeWrite);
                    break;
                case CpuZ80Flow.ExchangeWriteHigh:
                    Write(Load(Z80BusCompilationConstants.Word.SP), Byte(Load(Z80BusCompilationConstants.Word.TemporaryWord)),
                        CpuZ80Flow.ExchangeWriteLow, holdData: true);
                    break;
                case CpuZ80Flow.ExchangeWriteLow:
                    Internal(2, CpuZ80Flow.InternalExchangeFinish);
                    break;
                case CpuZ80Flow.ReadArithmetic:
                    Arithmetic(Sample);
                    Retire();
                    break;
                case CpuZ80Flow.ReadBit:
                    Store(Z80BusCompilationConstants.Word.Low, Sample);
                    Internal(1, CpuZ80Flow.InternalBitFinish);
                    break;
                case CpuZ80Flow.BlockReadMemory:
                    EmitBlockRead(Sample);
                    break;
                case CpuZ80Flow.BlockInput:
                    Store(Z80BusCompilationConstants.Word.Low, Sample);
                    Write(Load(Z80BusCompilationConstants.Word.HL), Load(Z80BusCompilationConstants.Word.Low), CpuZ80Flow.BlockWriteMemory);
                    break;
                case CpuZ80Flow.BlockWriteMemory:
                    if (_operation == CpuZ80Operation.BlockTransfer)
                        Internal(2, CpuZ80Flow.InternalBlockFinish);
                    else EmitBlockOperation();
                    break;
                case CpuZ80Flow.BlockOutput:
                    EmitBlockOperation();
                    break;
                case CpuZ80Flow.ReadModifyWrite:
                    Store(Z80BusCompilationConstants.Word.Low, Sample);
                    Internal(_operation is CpuZ80Operation.RotateDigitsLeft or CpuZ80Operation.RotateDigitsRight
                        ? 4 : 1, CpuZ80Flow.InternalModifyWrite);
                    break;
                case CpuZ80Flow.PushHigh:
                    Store(Z80BusCompilationConstants.Word.SP, Word(Sub(Load(Z80BusCompilationConstants.Word.SP), C(1))));
                    Write(Load(Z80BusCompilationConstants.Word.SP), Byte(Load(Z80BusCompilationConstants.Word.TemporaryWord)), CpuZ80Flow.PushLow);
                    break;
                case CpuZ80Flow.PushLow:
                    if (_interruptSequence)
                    {
                        if (_operation == CpuZ80Operation.InterruptMode2)
                            Read(Load(Z80BusCompilationConstants.Word.Address), CpuZ80Flow.InterruptVectorLow);
                        else
                        {
                            Store(Z80BusCompilationConstants.Word.PC, Load(Z80BusCompilationConstants.Word.Address));
                            Store(Z80BusCompilationConstants.Word.WZ, Load(Z80BusCompilationConstants.Word.Address));
                            Control(Z80BusCompilationConstants.ControlAction.InterruptSequence, false);
                            Call(Z80BusCompilationConstants.Helper.Boundary);
                        }
                    }
                    else
                    {
                        if (_operation is CpuZ80Operation.Call or CpuZ80Operation.Restart)
                            Store(Z80BusCompilationConstants.Word.PC, Load(Z80BusCompilationConstants.Word.Address));
                        Retire();
                    }
                    break;
                case CpuZ80Flow.ReadWordLow:
                    Store(Z80BusCompilationConstants.Word.Low, Sample);
                    Read(Word(Add(Load(Z80BusCompilationConstants.Word.Address), C(1))), CpuZ80Flow.ReadWordHigh);
                    break;
                case CpuZ80Flow.ReadWordHigh:
                    SetPair(_pairCode, AcquiredWord);
                    Retire();
                    break;
                case CpuZ80Flow.WriteWordLow:
                    Write(Word(Add(Load(Z80BusCompilationConstants.Word.Address), C(1))),
                        Shr(Load(Z80BusCompilationConstants.Word.TemporaryWord), Z80BusCompilationConstants.ByteBits), CpuZ80Flow.WriteWordHigh);
                    break;
                case CpuZ80Flow.WriteMemory:
                case CpuZ80Flow.WriteWordHigh:
                case CpuZ80Flow.IoWrite:
                    Retire();
                    break;
                case CpuZ80Flow.IoRead:
                    SetAccumulator(Sample);
                    Retire();
                    break;
                case CpuZ80Flow.IoReadRegister:
                {
                    Z80CompilationArithmetic.Result result = Z80CompilationArithmetic.Logic8(_b, FlagsAccess, Sample, C(0), 6);
                    SetFlags(Or(result.Flags, And(Flags, Z80Flags.Carry)));
                    if (_registerCode != 6) SetRegister(_registerCode, Sample);
                    Retire();
                    break;
                }
                case CpuZ80Flow.PopLow:
                    Store(Z80BusCompilationConstants.Word.Low, Sample);
                    Store(Z80BusCompilationConstants.Word.SP, Word(Add(Load(Z80BusCompilationConstants.Word.SP), C(1))));
                    Read(Load(Z80BusCompilationConstants.Word.SP), CpuZ80Flow.PopHigh);
                    break;
                case CpuZ80Flow.PopHigh:
                    Store(Z80BusCompilationConstants.Word.SP, Word(Add(Load(Z80BusCompilationConstants.Word.SP), C(1))));
                    if (_operation is CpuZ80Operation.Return or CpuZ80Operation.ReturnNmi)
                    {
                        Store(Z80BusCompilationConstants.Word.PC, AcquiredWord);
                        Store(Z80BusCompilationConstants.Word.WZ, Load(Z80BusCompilationConstants.Word.PC));
                        if (_operation == CpuZ80Operation.ReturnNmi) Interrupt(Z80BusCompilationConstants.InterruptAction.ReturnNmi);
                    }
                    else SetPair(_pairCode, AcquiredWord, stack: true);
                    Retire();
                    break;
                default: throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            }
        }

        private void EmitSpecialTransfer()
        {
            switch (_operation)
            {
                case CpuZ80Operation.LoadIFromAccumulator: Store(Z80BusCompilationConstants.Word.I, Accumulator); return;
                case CpuZ80Operation.LoadRFromAccumulator: Store(Z80BusCompilationConstants.Word.R, Accumulator); return;
                case CpuZ80Operation.LoadAccumulatorFromI: SetAccumulator(Load(Z80BusCompilationConstants.Word.I)); break;
                case CpuZ80Operation.LoadAccumulatorFromR: SetAccumulator(Load(Z80BusCompilationConstants.Word.R)); break;
                default: throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            }
            SetFlags(Or(And(Accumulator, Z80Flags.Sign | Z80Flags.ResultBits),
                Or(Choose(Eq(Accumulator, 0), C(Z80Flags.Zero), C(0)),
                    Or(Choose(Load(Z80BusCompilationConstants.Word.Iff2), C(Z80Flags.ParityOverflow), C(0)), And(Flags, Z80Flags.Carry)))));
        }

        private void EmitPairOperation()
        {
            switch (_operation)
            {
                case CpuZ80Operation.LoadIFromAccumulator:
                case CpuZ80Operation.LoadRFromAccumulator:
                case CpuZ80Operation.LoadAccumulatorFromI:
                case CpuZ80Operation.LoadAccumulatorFromR:
                    EmitSpecialTransfer();
                    break;
                case CpuZ80Operation.IncrementPair: SetPair(_pairCode, Add(Pair(_pairCode), C(1))); break;
                case CpuZ80Operation.DecrementPair: SetPair(_pairCode, Sub(Pair(_pairCode), C(1))); break;
                case CpuZ80Operation.LoadStackPointer: Store(Z80BusCompilationConstants.Word.SP, ActivePair); break;
                case CpuZ80Operation.AddPair:
                {
                    LatchNext(ActivePair);
                    Z80CompilationArithmetic.Result result = Z80CompilationArithmetic.Add16Word(_b, ActivePair, Pair(_pairCode), Flags);
                    SetActivePair(result.Value);
                    SetFlags(result.Flags);
                    break;
                }
                case CpuZ80Operation.AddCarryPair:
                case CpuZ80Operation.SubtractCarryPair:
                {
                    LatchNext(Load(Z80BusCompilationConstants.Word.HL));
                    Z80CompilationArithmetic.Result result = Z80CompilationArithmetic.Carry16Word(_b, Load(Z80BusCompilationConstants.Word.HL), Pair(_pairCode), Flags,
                        _operation == CpuZ80Operation.SubtractCarryPair);
                    Store(Z80BusCompilationConstants.Word.HL, result.Value);
                    SetFlags(result.Flags);
                    break;
                }
                default: throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            }
        }

        private void EmitInternalCompleted()
        {
            switch (_flow)
            {
                case CpuZ80Flow.InternalResetRecovery: Fetch(); break;
                case CpuZ80Flow.InternalBlockStart: EmitBlockIo(); break;
                case CpuZ80Flow.InternalBlockFinish: EmitBlockOperation(); break;
                case CpuZ80Flow.InternalBlockRepeat: EmitBlockRepeat(); break;
                case CpuZ80Flow.InternalOperation: EmitPairOperation(); Retire(); break;
                case CpuZ80Flow.InternalPush:
                    Store(Z80BusCompilationConstants.Word.SP, Word(Sub(Load(Z80BusCompilationConstants.Word.SP), C(1))));
                    Write(Load(Z80BusCompilationConstants.Word.SP), Shr(Load(Z80BusCompilationConstants.Word.TemporaryWord), Z80BusCompilationConstants.ByteBits), CpuZ80Flow.PushHigh);
                    break;
                case CpuZ80Flow.InternalRelativeRead:
                    SetRegister(0, Sub(Register(0), C(1)));
                    Operand(CpuZ80Flow.ImmediateByte);
                    break;
                case CpuZ80Flow.InternalRelativeJump:
                    Store(Z80BusCompilationConstants.Word.PC, Load(Z80BusCompilationConstants.Word.Address));
                    Store(Z80BusCompilationConstants.Word.WZ, Load(Z80BusCompilationConstants.Word.Address));
                    Retire();
                    break;
                case CpuZ80Flow.InternalConditionalReturn:
                {
                    Dynarec.Value taken = Condition((_opcode >> 3) & 7);
                    ConditionalStore(Z80BusCompilationConstants.Word.Operation, taken, C((uint)CpuZ80Operation.Return));
                    ConditionalRead(taken, Load(Z80BusCompilationConstants.Word.SP), CpuZ80Flow.PopLow);
                    break;
                }
                case CpuZ80Flow.InternalModifyWrite: EmitMemoryModification(); break;
                case CpuZ80Flow.InternalIndexedAccess: EmitIndexedAccess(); break;
                case CpuZ80Flow.InternalIndexCbRead:
                    Read(Load(Z80BusCompilationConstants.Word.Address), (_opcode >> 6) == 1
                        ? CpuZ80Flow.ReadBit : CpuZ80Flow.ReadModifyWrite);
                    break;
                case CpuZ80Flow.InternalBitFinish:
                    SetFlags(Z80CompilationArithmetic.BitOperand(_b, Load(Z80BusCompilationConstants.Word.Low), Shr(Load(Z80BusCompilationConstants.Word.WZ), Z80BusCompilationConstants.ByteBits),
                        Flags, (_opcode >> 3) & 7));
                    Retire();
                    break;
                case CpuZ80Flow.InternalExchangeWrite:
                    Write(Word(Add(Load(Z80BusCompilationConstants.Word.SP), C(1))), Shr(Load(Z80BusCompilationConstants.Word.TemporaryWord), Z80BusCompilationConstants.ByteBits),
                        CpuZ80Flow.ExchangeWriteHigh);
                    break;
                case CpuZ80Flow.InternalExchangeFinish:
                    SetActivePair(Load(Z80BusCompilationConstants.Word.Address));
                    Store(Z80BusCompilationConstants.Word.WZ, Load(Z80BusCompilationConstants.Word.Address));
                    Call(Z80BusCompilationConstants.Helper.ReleaseWrite);
                    Retire();
                    break;
                default: throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            }
        }
    }
}
