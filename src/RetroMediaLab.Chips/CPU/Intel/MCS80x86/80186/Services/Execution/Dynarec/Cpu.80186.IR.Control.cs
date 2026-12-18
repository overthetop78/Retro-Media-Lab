using C = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using N = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using I = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Interrupt80186Constants;
using T = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private int Enter(int nesting)
            {
                Push(Register(C.Bp));
                J.Value frame = Register(C.Sp);
                if (nesting > 0)
                {
                    for (int i = 1; i < nesting; i++)
                    {
                        Register(C.Bp, Sub(Register(C.Bp), Const(C.StackWordBytes)));
                        Push(MemoryRead(Physical(Segment(C.Ss), Register(C.Bp)), true));
                    }
                    Push(frame);
                }
                Register(C.Bp, frame);
                Register(C.Sp, Sub(Register(C.Sp), Load(N.Word.Allocation)));
                return nesting == 0 ? T.EnterZero : nesting == 1 ? T.EnterOne
                    : T.EnterNestedBase + T.EnterNestedLevel * (nesting - 1);
            }

            private int SimpleInstruction(byte opcode)
            {
                if (opcode < 0x40 && (opcode & C.RegisterMask) is 4 or 5)
                {
                    bool word = (opcode & 1) != 0;
                    int operation = opcode >> C.ModRmOperationShift;
                    J.Value left = ReadRegister(C.Ax, word);
                    J.Value right = word ? FetchWord() : Fetch();
                    J.Value result = Alu(operation, left, right, word);
                    if (operation != 7) WriteRegister(C.Ax, result, word);
                    return word ? T.ImmediateAlu : T.ByteAccumulatorAlu;
                }
                if (opcode is >= 0x40 and <= 0x4f)
                {
                    int register = opcode & C.RegisterMask;
                    Register(register, Increment(Register(register), (opcode & N.DecrementOpcodeMask) != 0, true));
                    return T.RegisterAlu;
                }
                if (opcode is >= 0x50 and <= 0x57) { PushRegister(opcode & C.RegisterMask); return T.RegisterPush; }
                if (opcode is >= 0x58 and <= 0x5f) { Register(opcode & C.RegisterMask, Pop()); return T.RegisterPop; }
                if (opcode is >= 0x70 and <= 0x7f)
                {
                    J.Value displacement = SignedByte(Fetch());
                    TransferIf(Cpu80186Ir.Condition(_b, opcode & C.DecimalDigitMask, Load(N.Word.Flags)),
                        Add(Load(N.Word.Ip), displacement), T.ConditionalJumpTaken);
                    return T.ConditionalJumpNotTaken;
                }
                if (opcode is >= 0x90 and <= 0x97)
                {
                    int register = opcode & C.RegisterMask;
                    J.Value accumulator = Register(C.Ax);
                    J.Value other = Register(register);
                    Register(C.Ax, other);
                    Register(register, accumulator);
                    return T.AccumulatorExchange;
                }
                if (opcode is >= 0xb0 and <= 0xb7) { ByteRegister(opcode & C.RegisterMask, Fetch()); return T.ByteImmediateMove; }
                if (opcode is >= 0xb8 and <= 0xbf) { Register(opcode & C.RegisterMask, FetchWord()); return T.WordImmediateMove; }
                switch (opcode)
                {
                    case 0x06: case 0x0e: case 0x16: case 0x1e:
                        Push(Segment(opcode >> C.ModRmOperationShift & (N.SegmentCount - 1)));
                        return T.SegmentPush;
                    case 0x07: case 0x17: case 0x1f:
                        Segment(opcode >> C.ModRmOperationShift & (N.SegmentCount - 1), Pop());
                        Store(N.Word.InterruptDelay, Const(1));
                        Store(N.Word.SuppressSingleStep, Const(1));
                        return T.SegmentPop;
                    case 0x27: case 0x2f: DecimalAdjust(opcode == 0x2f); return T.DecimalAdjust;
                    case 0x37: case 0x3f:
                        AsciiAdjust(opcode == 0x3f);
                        return opcode == 0x3f ? T.AsciiSubtractAdjust : T.AsciiAddAdjust;
                    case 0x60:
                    {
                        J.Value stack = Register(C.Sp);
                        for (int i = 0; i < N.GeneralRegisterCount; i++) Push(i == C.Sp ? stack : Register(i));
                        return T.PushAll;
                    }
                    case 0x61:
                        for (int i = N.GeneralRegisterCount - 1; i >= 0; i--)
                        {
                            J.Value value = Pop();
                            if (i != C.Sp) Register(i, value);
                        }
                        return T.PopAll;
                    case 0x68: Push(FetchWord()); return T.RegisterPush;
                    case 0x6a: Push(Word(SignedByte(Fetch()))); return T.RegisterPush;
                    case 0x98: Register(C.Ax, SignedByte(ByteRegister(C.Ax))); return T.ByteToWord;
                    case 0x99:
                        Register(C.Dx, _b.Choose(Binary(J.IrOp.LessSigned, SignedWord(Register(C.Ax)), Const(0)), Const(N.WordMask), Const(0)));
                        return T.WordToDoubleWord;
                    case 0x9a:
                    {
                        J.Value offset = FetchWord();
                        J.Value segment = FetchWord();
                        Push(Segment(C.Cs));
                        Push(Load(N.Word.Ip));
                        TransferControl(offset, segment);
                        return T.FarCall;
                    }
                    case 0x9b:
                    {
                        Store(N.Word.SuppressSingleStep, Const(1));
                        J.Value busy = Load(N.Word.CoprocessorBusy);
                        Store(N.Word.Waiting, _b.Choose(busy, Const(1), Load(N.Word.Waiting)));
                        Store(N.Word.Ip, _b.Choose(busy, Load(N.Word.Start), Load(N.Word.Ip)));
                        Store(N.Word.InterruptDelay, _b.Choose(busy, Load(N.Word.InterruptDelay), Const(1)));
                        return T.Wait;
                    }
                    case 0x9c: Push(Or(Load(N.Word.Flags), Const(C.ReservedHigh))); return T.PushFlags;
                    case 0x9d: Store(N.Word.Flags, Or(And(Pop(), N.RestoredFlagsMask), Const(C.Reserved))); return T.PopFlags;
                    case 0x9e:
                        Store(N.Word.Flags, Or(Or(And(Load(N.Word.Flags), N.HighStatusFlagsMask),
                            And(ByteRegister(C.HighAccumulatorByte), N.LowStatusFlagsMask)), Const(C.Reserved)));
                        return T.StoreFlags;
                    case 0x9f: ByteRegister(C.HighAccumulatorByte, Load(N.Word.Flags)); return T.LoadFlags;
                    case >= 0xa0 and <= 0xa3:
                    {
                        bool word = (opcode & 1) != 0;
                        OperandRef operand = DirectOperand(FetchWord());
                        if ((opcode & 2) != 0) WriteOperand(operand, ReadRegister(C.Ax, word), word);
                        else WriteRegister(C.Ax, ReadOperand(operand, word), word);
                        return (opcode & 2) != 0 ? T.AccumulatorStore : T.AccumulatorLoad;
                    }
                    case 0xa8: case 0xa9:
                    {
                        bool word = (opcode & 1) != 0;
                        J.Value left = ReadRegister(C.Ax, word);
                        Alu(4, left, word ? FetchWord() : Fetch(), word);
                        return word ? T.ImmediateAlu : T.ByteAccumulatorAlu;
                    }
                    case 0xc2:
                    {
                        J.Value adjustment = FetchWord();
                        TransferControl(Pop());
                        Register(C.Sp, Add(Register(C.Sp), adjustment));
                        return T.ReturnNearImmediate;
                    }
                    case 0xc3: TransferControl(Pop()); return T.ReturnNear;
                    case 0xc9: Register(C.Sp, Register(C.Bp)); Register(C.Bp, Pop()); return T.Leave;
                    case 0xca:
                    {
                        J.Value adjustment = FetchWord();
                        J.Value offset = Pop();
                        TransferControl(offset, Pop());
                        Register(C.Sp, Add(Register(C.Sp), adjustment));
                        return T.ReturnFarImmediate;
                    }
                    case 0xcb:
                    {
                        J.Value offset = Pop(); TransferControl(offset, Pop()); return T.ReturnFar;
                    }
                    case 0xcc: RaiseIf(Const(1), N.BreakpointVector, false, 0); return 0;
                    case 0xcd: RaiseIf(Const(1), Fetch(), false, T.InterruptImmediate); return T.InterruptImmediate;
                    case 0xce:
                        RaiseIf(Has(C.Overflow), N.OverflowVector, false, T.OverflowInterruptTaken);
                        return T.OverflowInterruptNotTaken;
                    case 0xcf:
                    {
                        J.Value offset = Pop();
                        TransferControl(offset, Pop());
                        Store(N.Word.Flags, Or(And(Pop(), N.RestoredFlagsMask), Const(C.Reserved)));
                        Store(N.Word.InterruptStatus, And(Load(N.Word.InterruptStatus), unchecked((uint)~I.DmaHalt)));
                        return T.ReturnInterrupt;
                    }
                    case 0xd5: return AsciiDivideAdjust();
                    case 0xd6: ByteRegister(C.Ax, _b.Choose(Has(C.Carry), Const(N.ByteMask), Const(0))); return T.SetCarryAccumulator;
                    case 0xd7:
                        ByteRegister(C.Ax, MemoryRead(Physical(SegmentValue(DataSegment()),
                            Add(Register(C.Bx), ByteRegister(C.Ax))), false));
                        return T.Translate;
                    case >= 0xe0 and <= 0xe3:
                    {
                        J.Value displacement = SignedByte(Fetch());
                        J.Value taken;
                        if (opcode == 0xe3) taken = Equal(Register(C.Cx), Const(0));
                        else
                        {
                            Register(C.Cx, Sub(Register(C.Cx), Const(1)));
                            J.Value flagsMatch = opcode == 0xe2 ? Const(1) : Equal(Has(C.Zero), Const(opcode == 0xe1 ? 1u : 0u));
                            taken = Binary(J.IrOp.And, NonZero(Register(C.Cx)), flagsMatch);
                        }
                        TransferIf(taken, Add(Load(N.Word.Ip), displacement), opcode == 0xe3 ? T.CountZeroTaken : T.LoopTaken);
                        return opcode == 0xe3 ? T.CountZeroNotTaken : T.LoopNotTaken;
                    }
                    case 0xe4: case 0xe5: case 0xec: case 0xed:
                    {
                        J.Value port = opcode < 0xec ? Fetch() : Register(C.Dx);
                        WriteRegister(C.Ax, IoRead(port, (opcode & 1) != 0), (opcode & 1) != 0);
                        return opcode < 0xec ? T.ImmediateInput : T.RegisterInput;
                    }
                    case 0xe6: case 0xe7: case 0xee: case 0xef:
                    {
                        J.Value port = opcode < 0xee ? Fetch() : Register(C.Dx);
                        if ((opcode & 1) != 0) IoWrite(port, Register(C.Ax), true);
                        else Call(N.OutputAccumulatorHelper, [Word(port)]);
                        return opcode < 0xee ? T.ImmediateOutput : T.RegisterOutput;
                    }
                    case 0xe8:
                    {
                        J.Value displacement = SignedWord(FetchWord());
                        J.Value next = Load(N.Word.Ip);
                        Push(next);
                        TransferControl(Add(next, displacement));
                        return T.NearCall;
                    }
                    case 0xe9:
                    {
                        J.Value displacement = SignedWord(FetchWord());
                        TransferControl(Add(Load(N.Word.Ip), displacement));
                        return T.Jump;
                    }
                    case 0xea:
                    {
                        J.Value offset = FetchWord(); TransferControl(offset, FetchWord()); return T.Jump;
                    }
                    case 0xeb:
                    {
                        J.Value displacement = SignedByte(Fetch()); TransferControl(Add(Load(N.Word.Ip), displacement)); return T.Jump;
                    }
                    case 0xf4: Store(N.Word.Halted, Const(1)); return T.Halt;
                    case 0xf5: Flag(C.Carry, NotBool(Has(C.Carry))); return T.FlagOperation;
                    case 0xf8: Flag(C.Carry, Const(0)); return T.FlagOperation;
                    case 0xf9: Flag(C.Carry, Const(1)); return T.FlagOperation;
                    case 0xfa: Flag(C.InterruptEnable, Const(0)); return T.FlagOperation;
                    case 0xfb: Flag(C.InterruptEnable, Const(1)); Store(N.Word.InterruptDelay, Const(1)); return T.FlagOperation;
                    case 0xfc: Flag(C.Direction, Const(0)); return T.FlagOperation;
                    case 0xfd: Flag(C.Direction, Const(1)); return T.FlagOperation;
                    default: RaiseIf(Const(1), C.InvalidOpcodeVector, false, T.ExceptionDecode); return T.ExceptionDecode;
                }
            }
        }
    }
}
