using Cpu80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186CompilationConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186CompilationConstants;
using Interrupt80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Interrupt80186Constants;
using Cpu80186Timings = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private int Enter(int nesting)
            {
                Push(Register(Cpu80186Constants.Bp));
                Dynarec.Value frame = Register(Cpu80186Constants.Sp);
                if (nesting > 0)
                {
                    for (int i = 1; i < nesting; i++)
                    {
                        Register(Cpu80186Constants.Bp, Sub(Register(Cpu80186Constants.Bp), Const(Cpu80186Constants.StackWordBytes)));
                        Push(MemoryRead(Physical(Segment(Cpu80186Constants.Ss), Register(Cpu80186Constants.Bp)), true));
                    }
                    Push(frame);
                }
                Register(Cpu80186Constants.Bp, frame);
                Register(Cpu80186Constants.Sp, Sub(Register(Cpu80186Constants.Sp), Load(Cpu80186CompilationConstants.Word.Allocation)));
                return nesting == 0 ? Cpu80186Timings.EnterZero : nesting == 1 ? Cpu80186Timings.EnterOne
                    : Cpu80186Timings.EnterNestedBase + Cpu80186Timings.EnterNestedLevel * (nesting - 1);
            }

            private int SimpleInstruction(byte opcode)
            {
                if (opcode < 0x40 && (opcode & Cpu80186Constants.RegisterMask) is 4 or 5)
                {
                    bool word = (opcode & 1) != 0;
                    int operation = opcode >> Cpu80186Constants.ModRmOperationShift;
                    Dynarec.Value left = ReadRegister(Cpu80186Constants.Ax, word);
                    Dynarec.Value right = word ? FetchWord() : Fetch();
                    Dynarec.Value result = Alu(operation, left, right, word);
                    if (operation != 7) WriteRegister(Cpu80186Constants.Ax, result, word);
                    return word ? Cpu80186Timings.ImmediateAlu : Cpu80186Timings.ByteAccumulatorAlu;
                }
                if (opcode is >= 0x40 and <= 0x4f)
                {
                    int register = opcode & Cpu80186Constants.RegisterMask;
                    Register(register, Increment(Register(register), (opcode & Cpu80186CompilationConstants.DecrementOpcodeMask) != 0, true));
                    return Cpu80186Timings.RegisterAlu;
                }
                if (opcode is >= 0x50 and <= 0x57) { PushRegister(opcode & Cpu80186Constants.RegisterMask); return Cpu80186Timings.RegisterPush; }
                if (opcode is >= 0x58 and <= 0x5f) { Register(opcode & Cpu80186Constants.RegisterMask, Pop()); return Cpu80186Timings.RegisterPop; }
                if (opcode is >= 0x70 and <= 0x7f)
                {
                    Dynarec.Value displacement = SignedByte(Fetch());
                    TransferIf(Cpu80186CompilationArithmetic.Condition(_b, opcode & Cpu80186Constants.DecimalDigitMask, Load(Cpu80186CompilationConstants.Word.Flags)),
                        Add(Load(Cpu80186CompilationConstants.Word.Ip), displacement), Cpu80186Timings.ConditionalJumpTaken);
                    return Cpu80186Timings.ConditionalJumpNotTaken;
                }
                if (opcode is >= 0x90 and <= 0x97)
                {
                    int register = opcode & Cpu80186Constants.RegisterMask;
                    Dynarec.Value accumulator = Register(Cpu80186Constants.Ax);
                    Dynarec.Value other = Register(register);
                    Register(Cpu80186Constants.Ax, other);
                    Register(register, accumulator);
                    return Cpu80186Timings.AccumulatorExchange;
                }
                if (opcode is >= 0xb0 and <= 0xb7) { ByteRegister(opcode & Cpu80186Constants.RegisterMask, Fetch()); return Cpu80186Timings.ByteImmediateMove; }
                if (opcode is >= 0xb8 and <= 0xbf) { Register(opcode & Cpu80186Constants.RegisterMask, FetchWord()); return Cpu80186Timings.WordImmediateMove; }
                switch (opcode)
                {
                    case 0x06: case 0x0e: case 0x16: case 0x1e:
                        Push(Segment(opcode >> Cpu80186Constants.ModRmOperationShift & (Cpu80186CompilationConstants.SegmentCount - 1)));
                        return Cpu80186Timings.SegmentPush;
                    case 0x07: case 0x17: case 0x1f:
                        Segment(opcode >> Cpu80186Constants.ModRmOperationShift & (Cpu80186CompilationConstants.SegmentCount - 1), Pop());
                        Store(Cpu80186CompilationConstants.Word.InterruptDelay, Const(1));
                        Store(Cpu80186CompilationConstants.Word.SuppressSingleStep, Const(1));
                        return Cpu80186Timings.SegmentPop;
                    case 0x27: case 0x2f: DecimalAdjust(opcode == 0x2f); return Cpu80186Timings.DecimalAdjust;
                    case 0x37: case 0x3f:
                        AsciiAdjust(opcode == 0x3f);
                        return opcode == 0x3f ? Cpu80186Timings.AsciiSubtractAdjust : Cpu80186Timings.AsciiAddAdjust;
                    case 0x60:
                    {
                        Dynarec.Value stack = Register(Cpu80186Constants.Sp);
                        for (int i = 0; i < Cpu80186CompilationConstants.GeneralRegisterCount; i++) Push(i == Cpu80186Constants.Sp ? stack : Register(i));
                        return Cpu80186Timings.PushAll;
                    }
                    case 0x61:
                        for (int i = Cpu80186CompilationConstants.GeneralRegisterCount - 1; i >= 0; i--)
                        {
                            Dynarec.Value value = Pop();
                            if (i != Cpu80186Constants.Sp) Register(i, value);
                        }
                        return Cpu80186Timings.PopAll;
                    case 0x68: Push(FetchWord()); return Cpu80186Timings.RegisterPush;
                    case 0x6a: Push(Word(SignedByte(Fetch()))); return Cpu80186Timings.RegisterPush;
                    case 0x98: Register(Cpu80186Constants.Ax, SignedByte(ByteRegister(Cpu80186Constants.Ax))); return Cpu80186Timings.ByteToWord;
                    case 0x99:
                        Register(Cpu80186Constants.Dx, Choose(Binary(Dynarec.IrOp.LessSigned, SignedWord(Register(Cpu80186Constants.Ax)), Const(0)), Const(Cpu80186CompilationConstants.WordMask), Const(0)));
                        return Cpu80186Timings.WordToDoubleWord;
                    case 0x9a:
                    {
                        Dynarec.Value offset = FetchWord();
                        Dynarec.Value segment = FetchWord();
                        Push(Segment(Cpu80186Constants.Cs));
                        Push(Load(Cpu80186CompilationConstants.Word.Ip));
                        TransferControl(offset, segment);
                        return Cpu80186Timings.FarCall;
                    }
                    case 0x9b:
                    {
                        Store(Cpu80186CompilationConstants.Word.SuppressSingleStep, Const(1));
                        Dynarec.Value busy = Load(Cpu80186CompilationConstants.Word.CoprocessorBusy);
                        Store(Cpu80186CompilationConstants.Word.Waiting, Choose(busy, Const(1), Load(Cpu80186CompilationConstants.Word.Waiting)));
                        Store(Cpu80186CompilationConstants.Word.Ip, Choose(busy, Load(Cpu80186CompilationConstants.Word.Start), Load(Cpu80186CompilationConstants.Word.Ip)));
                        Store(Cpu80186CompilationConstants.Word.InterruptDelay, Choose(busy, Load(Cpu80186CompilationConstants.Word.InterruptDelay), Const(1)));
                        return Cpu80186Timings.Wait;
                    }
                    case 0x9c: Push(Or(Load(Cpu80186CompilationConstants.Word.Flags), Const(Cpu80186Constants.ReservedHigh))); return Cpu80186Timings.PushFlags;
                    case 0x9d: Store(Cpu80186CompilationConstants.Word.Flags, Or(And(Pop(), Cpu80186CompilationConstants.RestoredFlagsMask), Const(Cpu80186Constants.Reserved))); return Cpu80186Timings.PopFlags;
                    case 0x9e:
                        Store(Cpu80186CompilationConstants.Word.Flags, Or(Or(And(Load(Cpu80186CompilationConstants.Word.Flags), Cpu80186CompilationConstants.HighStatusFlagsMask),
                            And(ByteRegister(Cpu80186Constants.HighAccumulatorByte), Cpu80186CompilationConstants.LowStatusFlagsMask)), Const(Cpu80186Constants.Reserved)));
                        return Cpu80186Timings.StoreFlags;
                    case 0x9f: ByteRegister(Cpu80186Constants.HighAccumulatorByte, Load(Cpu80186CompilationConstants.Word.Flags)); return Cpu80186Timings.LoadFlags;
                    case >= 0xa0 and <= 0xa3:
                    {
                        bool word = (opcode & 1) != 0;
                        OperandRef operand = DirectOperand(FetchWord());
                        if ((opcode & 2) != 0) WriteOperand(operand, ReadRegister(Cpu80186Constants.Ax, word), word);
                        else WriteRegister(Cpu80186Constants.Ax, ReadOperand(operand, word), word);
                        return (opcode & 2) != 0 ? Cpu80186Timings.AccumulatorStore : Cpu80186Timings.AccumulatorLoad;
                    }
                    case 0xa8: case 0xa9:
                    {
                        bool word = (opcode & 1) != 0;
                        Dynarec.Value left = ReadRegister(Cpu80186Constants.Ax, word);
                        Alu(4, left, word ? FetchWord() : Fetch(), word);
                        return word ? Cpu80186Timings.ImmediateAlu : Cpu80186Timings.ByteAccumulatorAlu;
                    }
                    case 0xc2:
                    {
                        Dynarec.Value adjustment = FetchWord();
                        TransferControl(Pop());
                        Register(Cpu80186Constants.Sp, Add(Register(Cpu80186Constants.Sp), adjustment));
                        return Cpu80186Timings.ReturnNearImmediate;
                    }
                    case 0xc3: TransferControl(Pop()); return Cpu80186Timings.ReturnNear;
                    case 0xc9: Register(Cpu80186Constants.Sp, Register(Cpu80186Constants.Bp)); Register(Cpu80186Constants.Bp, Pop()); return Cpu80186Timings.Leave;
                    case 0xca:
                    {
                        Dynarec.Value adjustment = FetchWord();
                        Dynarec.Value offset = Pop();
                        TransferControl(offset, Pop());
                        Register(Cpu80186Constants.Sp, Add(Register(Cpu80186Constants.Sp), adjustment));
                        return Cpu80186Timings.ReturnFarImmediate;
                    }
                    case 0xcb:
                    {
                        Dynarec.Value offset = Pop(); TransferControl(offset, Pop()); return Cpu80186Timings.ReturnFar;
                    }
                    case 0xcc: RaiseIf(Const(1), Cpu80186CompilationConstants.BreakpointVector, false, 0); return 0;
                    case 0xcd: RaiseIf(Const(1), Fetch(), false, Cpu80186Timings.InterruptImmediate); return Cpu80186Timings.InterruptImmediate;
                    case 0xce:
                        RaiseIf(Has(Cpu80186Constants.Overflow), Cpu80186CompilationConstants.OverflowVector, false, Cpu80186Timings.OverflowInterruptTaken);
                        return Cpu80186Timings.OverflowInterruptNotTaken;
                    case 0xcf:
                    {
                        Dynarec.Value offset = Pop();
                        TransferControl(offset, Pop());
                        Store(Cpu80186CompilationConstants.Word.Flags, Or(And(Pop(), Cpu80186CompilationConstants.RestoredFlagsMask), Const(Cpu80186Constants.Reserved)));
                        Store(Cpu80186CompilationConstants.Word.InterruptStatus, And(Load(Cpu80186CompilationConstants.Word.InterruptStatus), unchecked((uint)~Interrupt80186Constants.DmaHalt)));
                        return Cpu80186Timings.ReturnInterrupt;
                    }
                    case 0xd5: return AsciiDivideAdjust();
                    case 0xd6: ByteRegister(Cpu80186Constants.Ax, Choose(Has(Cpu80186Constants.Carry), Const(Cpu80186CompilationConstants.ByteMask), Const(0))); return Cpu80186Timings.SetCarryAccumulator;
                    case 0xd7:
                        ByteRegister(Cpu80186Constants.Ax, MemoryRead(Physical(SegmentValue(DataSegment()),
                            Add(Register(Cpu80186Constants.Bx), ByteRegister(Cpu80186Constants.Ax))), false));
                        return Cpu80186Timings.Translate;
                    case >= 0xe0 and <= 0xe3:
                    {
                        Dynarec.Value displacement = SignedByte(Fetch());
                        Dynarec.Value taken;
                        if (opcode == 0xe3) taken = Equal(Register(Cpu80186Constants.Cx), Const(0));
                        else
                        {
                            Register(Cpu80186Constants.Cx, Sub(Register(Cpu80186Constants.Cx), Const(1)));
                            Dynarec.Value flagsMatch = opcode == 0xe2 ? Const(1) : Equal(Has(Cpu80186Constants.Zero), Const(opcode == 0xe1 ? 1u : 0u));
                            taken = Binary(Dynarec.IrOp.And, NonZero(Register(Cpu80186Constants.Cx)), flagsMatch);
                        }
                        TransferIf(taken, Add(Load(Cpu80186CompilationConstants.Word.Ip), displacement), opcode == 0xe3 ? Cpu80186Timings.CountZeroTaken : Cpu80186Timings.LoopTaken);
                        return opcode == 0xe3 ? Cpu80186Timings.CountZeroNotTaken : Cpu80186Timings.LoopNotTaken;
                    }
                    case 0xe4: case 0xe5: case 0xec: case 0xed:
                    {
                        Dynarec.Value port = opcode < 0xec ? Fetch() : Register(Cpu80186Constants.Dx);
                        WriteRegister(Cpu80186Constants.Ax, IoRead(port, (opcode & 1) != 0), (opcode & 1) != 0);
                        return opcode < 0xec ? Cpu80186Timings.ImmediateInput : Cpu80186Timings.RegisterInput;
                    }
                    case 0xe6: case 0xe7: case 0xee: case 0xef:
                    {
                        Dynarec.Value port = opcode < 0xee ? Fetch() : Register(Cpu80186Constants.Dx);
                        if ((opcode & 1) != 0) IoWrite(port, Register(Cpu80186Constants.Ax), true);
                        else Call(Cpu80186CompilationConstants.OutputAccumulatorHelper, [Word(port)]);
                        return opcode < 0xee ? Cpu80186Timings.ImmediateOutput : Cpu80186Timings.RegisterOutput;
                    }
                    case 0xe8:
                    {
                        Dynarec.Value displacement = SignedWord(FetchWord());
                        Dynarec.Value next = Load(Cpu80186CompilationConstants.Word.Ip);
                        Push(next);
                        TransferControl(Add(next, displacement));
                        return Cpu80186Timings.NearCall;
                    }
                    case 0xe9:
                    {
                        Dynarec.Value displacement = SignedWord(FetchWord());
                        TransferControl(Add(Load(Cpu80186CompilationConstants.Word.Ip), displacement));
                        return Cpu80186Timings.Jump;
                    }
                    case 0xea:
                    {
                        Dynarec.Value offset = FetchWord(); TransferControl(offset, FetchWord()); return Cpu80186Timings.Jump;
                    }
                    case 0xeb:
                    {
                        Dynarec.Value displacement = SignedByte(Fetch()); TransferControl(Add(Load(Cpu80186CompilationConstants.Word.Ip), displacement)); return Cpu80186Timings.Jump;
                    }
                    case 0xf4: Store(Cpu80186CompilationConstants.Word.Halted, Const(1)); return Cpu80186Timings.Halt;
                    case 0xf5: Flag(Cpu80186Constants.Carry, NotBool(Has(Cpu80186Constants.Carry))); return Cpu80186Timings.FlagOperation;
                    case 0xf8: Flag(Cpu80186Constants.Carry, Const(0)); return Cpu80186Timings.FlagOperation;
                    case 0xf9: Flag(Cpu80186Constants.Carry, Const(1)); return Cpu80186Timings.FlagOperation;
                    case 0xfa: Flag(Cpu80186Constants.InterruptEnable, Const(0)); return Cpu80186Timings.FlagOperation;
                    case 0xfb: Flag(Cpu80186Constants.InterruptEnable, Const(1)); Store(Cpu80186CompilationConstants.Word.InterruptDelay, Const(1)); return Cpu80186Timings.FlagOperation;
                    case 0xfc: Flag(Cpu80186Constants.Direction, Const(0)); return Cpu80186Timings.FlagOperation;
                    case 0xfd: Flag(Cpu80186Constants.Direction, Const(1)); return Cpu80186Timings.FlagOperation;
                    default: RaiseIf(Const(1), Cpu80186Constants.InvalidOpcodeVector, false, Cpu80186Timings.ExceptionDecode); return Cpu80186Timings.ExceptionDecode;
                }
            }
        }
    }
}
