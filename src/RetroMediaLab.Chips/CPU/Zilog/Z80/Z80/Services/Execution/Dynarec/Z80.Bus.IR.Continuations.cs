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
        private J.Value Sample => Load(N.Word.SampledData);
        private J.Value AcquiredWord => Or(Load(N.Word.Low), Shl(Sample, N.ByteBits));

        private void EmitInterruptAcknowledge()
        {
            switch (_interruptMode)
            {
                case Z80InterruptMode.Mode0:
                    Control(N.ControlAction.InterruptSequence, false);
                    Store(N.Word.Opcode, Sample);
                    EmitBase();
                    break;
                case Z80InterruptMode.Mode1:
                    Store(N.Word.Address, N.Mode1Vector);
                    Store(N.Word.WZ, N.Mode1Vector);
                    Push(CpuZ80Operation.Restart, Load(N.Word.PC));
                    break;
                case Z80InterruptMode.Mode2:
                    Store(N.Word.Address, Or(Shl(Load(N.Word.I), N.ByteBits), Sample));
                    Push(CpuZ80Operation.InterruptMode2, Load(N.Word.PC));
                    break;
                default: throw new InvalidOperationException(N.StateError);
            }
        }

        private void EmitBusCompleted()
        {
            switch (_flow)
            {
                case CpuZ80Flow.HaltFetch:
                case CpuZ80Flow.SpecialResetFetch:
                    Call(N.Helper.Boundary);
                    break;
                case CpuZ80Flow.NmiFetch:
                    Store(N.Word.Address, N.NmiVector);
                    Store(N.Word.WZ, N.NmiVector);
                    Push(CpuZ80Operation.InterruptNmi, Load(N.Word.PC));
                    break;
                case CpuZ80Flow.InterruptAcknowledge:
                    EmitInterruptAcknowledge();
                    break;
                case CpuZ80Flow.InterruptVectorLow:
                    Store(N.Word.Low, Sample);
                    Read(Word(Add(Load(N.Word.Address), C(1))), CpuZ80Flow.InterruptVectorHigh);
                    break;
                case CpuZ80Flow.InterruptVectorHigh:
                    Store(N.Word.PC, AcquiredWord);
                    Store(N.Word.WZ, Load(N.Word.PC));
                    Control(N.ControlAction.InterruptSequence, false);
                    Call(N.Helper.Boundary);
                    break;
                case CpuZ80Flow.Fetch:
                case CpuZ80Flow.PrefixIndex:
                    Store(N.Word.Opcode, Sample);
                    EmitBase();
                    break;
                case CpuZ80Flow.PrefixEd:
                    Store(N.Word.Opcode, Sample);
                    EmitEd();
                    break;
                case CpuZ80Flow.PrefixCb:
                    Store(N.Word.Opcode, Sample);
                    EmitCb();
                    break;
                case CpuZ80Flow.ImmediateByte:
                    EmitImmediateByte(Sample);
                    break;
                case CpuZ80Flow.ImmediateLow:
                    Store(N.Word.Low, Sample);
                    Operand(CpuZ80Flow.ImmediateHigh);
                    break;
                case CpuZ80Flow.ImmediateHigh:
                    Store(N.Word.Address, AcquiredWord);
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
                    Store(N.Word.Low, Sample);
                    Internal(2, CpuZ80Flow.InternalIndexedAccess);
                    break;
                case CpuZ80Flow.IndexCbDisplacement:
                    Store(N.Word.Address, Word(Add(ActivePair, SignedByte(Sample))));
                    Store(N.Word.WZ, Load(N.Word.Address));
                    Operand(CpuZ80Flow.IndexCbOpcode);
                    break;
                case CpuZ80Flow.IndexCbOpcode:
                    Store(N.Word.Opcode, Sample);
                    EmitIndexedCb();
                    break;
                case CpuZ80Flow.ExchangeLow:
                    Store(N.Word.Low, Sample);
                    Read(Word(Add(Load(N.Word.SP), C(1))), CpuZ80Flow.ExchangeHigh);
                    break;
                case CpuZ80Flow.ExchangeHigh:
                    Store(N.Word.Address, AcquiredWord);
                    Internal(1, CpuZ80Flow.InternalExchangeWrite);
                    break;
                case CpuZ80Flow.ExchangeWriteHigh:
                    Write(Load(N.Word.SP), Byte(Load(N.Word.TemporaryWord)),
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
                    Store(N.Word.Low, Sample);
                    Internal(1, CpuZ80Flow.InternalBitFinish);
                    break;
                case CpuZ80Flow.BlockReadMemory:
                    EmitBlockRead(Sample);
                    break;
                case CpuZ80Flow.BlockInput:
                    Store(N.Word.Low, Sample);
                    Write(Load(N.Word.HL), Load(N.Word.Low), CpuZ80Flow.BlockWriteMemory);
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
                    Store(N.Word.Low, Sample);
                    Internal(_operation is CpuZ80Operation.RotateDigitsLeft or CpuZ80Operation.RotateDigitsRight
                        ? 4 : 1, CpuZ80Flow.InternalModifyWrite);
                    break;
                case CpuZ80Flow.PushHigh:
                    Store(N.Word.SP, Word(Sub(Load(N.Word.SP), C(1))));
                    Write(Load(N.Word.SP), Byte(Load(N.Word.TemporaryWord)), CpuZ80Flow.PushLow);
                    break;
                case CpuZ80Flow.PushLow:
                    if (_interruptSequence)
                    {
                        if (_operation == CpuZ80Operation.InterruptMode2)
                            Read(Load(N.Word.Address), CpuZ80Flow.InterruptVectorLow);
                        else
                        {
                            Store(N.Word.PC, Load(N.Word.Address));
                            Store(N.Word.WZ, Load(N.Word.Address));
                            Control(N.ControlAction.InterruptSequence, false);
                            Call(N.Helper.Boundary);
                        }
                    }
                    else
                    {
                        if (_operation is CpuZ80Operation.Call or CpuZ80Operation.Restart)
                            Store(N.Word.PC, Load(N.Word.Address));
                        Retire();
                    }
                    break;
                case CpuZ80Flow.ReadWordLow:
                    Store(N.Word.Low, Sample);
                    Read(Word(Add(Load(N.Word.Address), C(1))), CpuZ80Flow.ReadWordHigh);
                    break;
                case CpuZ80Flow.ReadWordHigh:
                    SetPair(_pairCode, AcquiredWord);
                    Retire();
                    break;
                case CpuZ80Flow.WriteWordLow:
                    Write(Word(Add(Load(N.Word.Address), C(1))),
                        Shr(Load(N.Word.TemporaryWord), N.ByteBits), CpuZ80Flow.WriteWordHigh);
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
                    A.Result result = A.Logic8(_b, Sample, C(0), 6);
                    SetFlags(Or(result.Flags, And(Flags, F.Carry)));
                    if (_registerCode != 6) SetRegister(_registerCode, Sample);
                    Retire();
                    break;
                }
                case CpuZ80Flow.PopLow:
                    Store(N.Word.Low, Sample);
                    Store(N.Word.SP, Word(Add(Load(N.Word.SP), C(1))));
                    Read(Load(N.Word.SP), CpuZ80Flow.PopHigh);
                    break;
                case CpuZ80Flow.PopHigh:
                    Store(N.Word.SP, Word(Add(Load(N.Word.SP), C(1))));
                    if (_operation is CpuZ80Operation.Return or CpuZ80Operation.ReturnNmi)
                    {
                        Store(N.Word.PC, AcquiredWord);
                        Store(N.Word.WZ, Load(N.Word.PC));
                        if (_operation == CpuZ80Operation.ReturnNmi) Interrupt(N.InterruptAction.ReturnNmi);
                    }
                    else SetPair(_pairCode, AcquiredWord, stack: true);
                    Retire();
                    break;
                default: throw new InvalidOperationException(N.StateError);
            }
        }

        private void EmitSpecialTransfer()
        {
            switch (_operation)
            {
                case CpuZ80Operation.LoadIFromAccumulator: Store(N.Word.I, Accumulator); return;
                case CpuZ80Operation.LoadRFromAccumulator: Store(N.Word.R, Accumulator); return;
                case CpuZ80Operation.LoadAccumulatorFromI: SetAccumulator(Load(N.Word.I)); break;
                case CpuZ80Operation.LoadAccumulatorFromR: SetAccumulator(Load(N.Word.R)); break;
                default: throw new InvalidOperationException(N.StateError);
            }
            SetFlags(Or(And(Accumulator, F.Sign | F.ResultBits),
                Or(_b.Choose(Eq(Accumulator, 0), C(F.Zero), C(0)),
                    Or(_b.Choose(Load(N.Word.Iff2), C(F.ParityOverflow), C(0)), And(Flags, F.Carry)))));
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
                case CpuZ80Operation.LoadStackPointer: Store(N.Word.SP, ActivePair); break;
                case CpuZ80Operation.AddPair:
                {
                    LatchNext(ActivePair);
                    A.Result result = A.Add16(_b, ActivePair, Pair(_pairCode), Flags);
                    SetActivePair(result.Value);
                    SetFlags(result.Flags);
                    break;
                }
                case CpuZ80Operation.AddCarryPair:
                case CpuZ80Operation.SubtractCarryPair:
                {
                    LatchNext(Load(N.Word.HL));
                    A.Result result = A.Carry16(_b, Load(N.Word.HL), Pair(_pairCode), Flags,
                        _operation == CpuZ80Operation.SubtractCarryPair);
                    Store(N.Word.HL, result.Value);
                    SetFlags(result.Flags);
                    break;
                }
                default: throw new InvalidOperationException(N.StateError);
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
                    Store(N.Word.SP, Word(Sub(Load(N.Word.SP), C(1))));
                    Write(Load(N.Word.SP), Shr(Load(N.Word.TemporaryWord), N.ByteBits), CpuZ80Flow.PushHigh);
                    break;
                case CpuZ80Flow.InternalRelativeRead:
                    SetRegister(0, Sub(Register(0), C(1)));
                    Operand(CpuZ80Flow.ImmediateByte);
                    break;
                case CpuZ80Flow.InternalRelativeJump:
                    Store(N.Word.PC, Load(N.Word.Address));
                    Store(N.Word.WZ, Load(N.Word.Address));
                    Retire();
                    break;
                case CpuZ80Flow.InternalConditionalReturn:
                {
                    J.Value taken = Condition((_opcode >> 3) & 7);
                    ConditionalStore(N.Word.Operation, taken, C((uint)CpuZ80Operation.Return));
                    ConditionalRead(taken, Load(N.Word.SP), CpuZ80Flow.PopLow);
                    break;
                }
                case CpuZ80Flow.InternalModifyWrite: EmitMemoryModification(); break;
                case CpuZ80Flow.InternalIndexedAccess: EmitIndexedAccess(); break;
                case CpuZ80Flow.InternalIndexCbRead:
                    Read(Load(N.Word.Address), (_opcode >> 6) == 1
                        ? CpuZ80Flow.ReadBit : CpuZ80Flow.ReadModifyWrite);
                    break;
                case CpuZ80Flow.InternalBitFinish:
                    SetFlags(A.Bit(_b, Load(N.Word.Low), Shr(Load(N.Word.WZ), N.ByteBits),
                        Flags, (_opcode >> 3) & 7));
                    Retire();
                    break;
                case CpuZ80Flow.InternalExchangeWrite:
                    Write(Word(Add(Load(N.Word.SP), C(1))), Shr(Load(N.Word.TemporaryWord), N.ByteBits),
                        CpuZ80Flow.ExchangeWriteHigh);
                    break;
                case CpuZ80Flow.InternalExchangeFinish:
                    SetActivePair(Load(N.Word.Address));
                    Store(N.Word.WZ, Load(N.Word.Address));
                    Call(N.Helper.ReleaseWrite);
                    Retire();
                    break;
                default: throw new InvalidOperationException(N.StateError);
            }
        }
    }
}
