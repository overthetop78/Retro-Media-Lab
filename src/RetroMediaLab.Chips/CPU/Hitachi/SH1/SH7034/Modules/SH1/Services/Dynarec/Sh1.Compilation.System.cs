using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh1CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1.Sh1CompilationConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Enums.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1;

internal sealed partial class Sh1NativeInstructionEmitter
{
    private Dynarec.Value Wide(Dynarec.Value value, bool signed)
        => Unary(signed ? Dynarec.IrOp.SignExtend : Dynarec.IrOp.ZeroExtend, value, Dynarec.DataType.I64);
    private Dynarec.Value Product64(Dynarec.Value first, Dynarec.Value second, bool signed)
        => EmitBinary(Dynarec.IrOp.Multiply, Wide(first, signed), Wide(second, signed), Dynarec.DataType.I64);
    private Dynarec.Value Low32(Dynarec.Value value) => Unary(Dynarec.IrOp.Truncate, value, Dynarec.DataType.I32);
    private Dynarec.Value High32(Dynarec.Value value)
        => Low32(EmitBinary(Dynarec.IrOp.ShiftRight, value, U(Sh1CompilationConstants.RegisterBits), Dynarec.DataType.I64));
    private void StoreProduct(Dynarec.Value product)
    {
        Store(Sh1CompilationConstants.Word.MultiplyHigh, High32(product));
        Store(Sh1CompilationConstants.Word.MultiplyLow, Low32(product));
    }
    private void EmitDivideStep()
    {
        Dynarec.Value oldQ = StatusBit(Sh1CompilationConstants.QuotientBit);
        Dynarec.Value sign = Shr(Register(Rn), 31);
        StatusBit(Sh1CompilationConstants.QuotientBit, sign);
        Register(Rn, Or(Shl(Register(Rn), 1), T));
        Dynarec.Value divisorSign = StatusBit(Sh1CompilationConstants.DivisorSignBit);
        Dynarec.Value add = Xor(oldQ, divisorSign);
        Dynarec.Value first = Register(Rn);
        // Rm is read after the shift: m == n must see the shifted value.
        Dynarec.Value source = Register(Rm);
        Dynarec.Value result = Choose(add, Add(first, source), Sub(first, source));
        Register(Rn, result);
        Dynarec.Value carry = Choose(add, Binary(Dynarec.IrOp.LessUnsigned, result, first),
            Binary(Dynarec.IrOp.LessUnsigned, first, result));
        Dynarec.Value q = Xor(Xor(sign, carry), divisorSign);
        StatusBit(Sh1CompilationConstants.QuotientBit, q);
        SetT(Binary(Dynarec.IrOp.Equal, q, divisorSign));
        Sequential();
    }
    private void EmitMacLong()
    {
        Dynarec.Value first = ReadBus(Register(Rn), sizeof(uint));
        Register(Rn, Add(Register(Rn), U(sizeof(uint))));
        Dynarec.Value second = ReadBus(Register(Rm), sizeof(uint));
        Register(Rm, Add(Register(Rm), U(sizeof(uint))));
        Dynarec.Value product = Product64(first, second, signed: true);
        Dynarec.Value oldLow = Load(Sh1CompilationConstants.Word.MultiplyLow);
        Dynarec.Value low = Add(oldLow, Low32(product));
        Dynarec.Value carry = Binary(Dynarec.IrOp.LessUnsigned, low, oldLow);
        Dynarec.Value high = Add(High32(product), carry);
        Dynarec.Value oldHigh = Load(Sh1CompilationConstants.Word.MultiplyHigh);
        Dynarec.Value saturated = StatusBit(Sh1CompilationConstants.SaturationBit);
        BeginIf(saturated);
        // Preserve the actual source's MACH extension and second low-half add.
        Dynarec.Value extended = Choose(Equal(And(oldHigh, Sh1CompilationConstants.AccumulatorSign), 0),
            Add(high, Or(oldHigh, U(Sh1CompilationConstants.AccumulatorHighExtension))), high);
        Dynarec.Value sumHigh = Add(extended, And(oldHigh, ushort.MaxValue));
        Dynarec.Value negativeOverflow = Binary(Dynarec.IrOp.And,
            Binary(Dynarec.IrOp.LessSigned, sumHigh, U(0)),
            Binary(Dynarec.IrOp.LessUnsigned, sumHigh, U(Sh1CompilationConstants.AccumulatorNegativeLimit)));
        Dynarec.Value firstHigh = Choose(negativeOverflow, U(Sh1CompilationConstants.AccumulatorSign), sumHigh);
        Dynarec.Value firstLow = Choose(negativeOverflow, U(0), low);
        // The second source test observes the result of its first test.
        Dynarec.Value positiveOverflow = Binary(Dynarec.IrOp.And,
            Binary(Dynarec.IrOp.LessSigned, U(0), firstHigh),
            Binary(Dynarec.IrOp.LessUnsigned, U(Sh1CompilationConstants.AccumulatorPositiveLimit), firstHigh));
        Store(Sh1CompilationConstants.Word.MultiplyHigh, Choose(positiveOverflow, U(Sh1CompilationConstants.AccumulatorPositiveLimit), firstHigh));
        Store(Sh1CompilationConstants.Word.MultiplyLow, Choose(positiveOverflow, U(uint.MaxValue), firstLow));
        EndIf();
        BeginIf(Equal(saturated, 0));
        Store(Sh1CompilationConstants.Word.MultiplyHigh, Add(high, oldHigh));
        Store(Sh1CompilationConstants.Word.MultiplyLow, low);
        EndIf();
        Sequential(3);
    }
    private void EmitMacWord()
    {
        Dynarec.Value first = SignedWord(ReadBus(Register(Rn), sizeof(ushort)));
        Register(Rn, Add(Register(Rn), U(sizeof(ushort))));
        Dynarec.Value second = SignedWord(ReadBus(Register(Rm), sizeof(ushort)));
        Register(Rm, Add(Register(Rm), U(sizeof(ushort))));
        Dynarec.Value product = Binary(Dynarec.IrOp.Multiply, first, second);
        Dynarec.Value oldLow = Load(Sh1CompilationConstants.Word.MultiplyLow);
        Dynarec.Value sum = Add(oldLow, product);
        Store(Sh1CompilationConstants.Word.MultiplyLow, sum);
        Dynarec.Value saturated = StatusBit(Sh1CompilationConstants.SaturationBit);
        BeginIf(saturated);
        Dynarec.Value overflow = Shr(Binary(Dynarec.IrOp.And, Not(Xor(oldLow, product)), Xor(oldLow, sum)), 31);
        Dynarec.Value limit = Choose(NonZero(And(oldLow, Sh1CompilationConstants.LongSign)), U(Sh1CompilationConstants.LongSign), U(Sh1CompilationConstants.LongPositiveMaximum));
        Store(Sh1CompilationConstants.Word.MultiplyLow, Choose(overflow, limit, sum));
        EndIf();
        BeginIf(Equal(saturated, 0));
        Dynarec.Value sign = Binary(Dynarec.IrOp.ShiftArithmetic, product, U(31));
        Store(Sh1CompilationConstants.Word.MultiplyHigh, Add(Add(Load(Sh1CompilationConstants.Word.MultiplyHigh), sign),
            Binary(Dynarec.IrOp.LessUnsigned, sum, oldLow)));
        EndIf();
        Sequential(3);
    }
    private bool TryEmitControlTransfer()
    {
        Sh1CompilationConstants.Word field;
        bool load;
        bool memory;
        bool control;
        switch (_kind)
        {
            case InstructionKind.Ldcsr: case InstructionKind.Ldcmsr: case InstructionKind.Stcsr: case InstructionKind.Stcmsr:
                field = Sh1CompilationConstants.Word.Status; break;
            case InstructionKind.Ldcgbr: case InstructionKind.Ldcmgbr: case InstructionKind.Stcgbr: case InstructionKind.Stcmgbr:
                field = Sh1CompilationConstants.Word.GlobalBase; break;
            case InstructionKind.Ldcvbr: case InstructionKind.Ldcmvbr: case InstructionKind.Stcvbr: case InstructionKind.Stcmvbr:
                field = Sh1CompilationConstants.Word.VectorBase; break;
            case InstructionKind.Ldsmach: case InstructionKind.Ldsmmach: case InstructionKind.Stsmach: case InstructionKind.Stsmmach:
                field = Sh1CompilationConstants.Word.MultiplyHigh; break;
            case InstructionKind.Ldsmacl: case InstructionKind.Ldsmmacl: case InstructionKind.Stsmacl: case InstructionKind.Stsmmacl:
                field = Sh1CompilationConstants.Word.MultiplyLow; break;
            case InstructionKind.Ldspr: case InstructionKind.Ldsmpr: case InstructionKind.Stspr: case InstructionKind.Stsmpr:
                field = Sh1CompilationConstants.Word.Procedure; break;
            default: return false;
        }
        load = _kind is InstructionKind.Ldcsr or InstructionKind.Ldcmsr or InstructionKind.Ldcgbr or InstructionKind.Ldcmgbr or InstructionKind.Ldcvbr or InstructionKind.Ldcmvbr
            or InstructionKind.Ldsmach or InstructionKind.Ldsmmach or InstructionKind.Ldsmacl or InstructionKind.Ldsmmacl or InstructionKind.Ldspr or InstructionKind.Ldsmpr;
        memory = _kind is InstructionKind.Ldcmsr or InstructionKind.Ldcmgbr or InstructionKind.Ldcmvbr or InstructionKind.Ldsmmach or InstructionKind.Ldsmmacl or InstructionKind.Ldsmpr
            or InstructionKind.Stcmsr or InstructionKind.Stcmgbr or InstructionKind.Stcmvbr or InstructionKind.Stsmmach or InstructionKind.Stsmmacl or InstructionKind.Stsmpr;
        control = field is Sh1CompilationConstants.Word.Status or Sh1CompilationConstants.Word.GlobalBase or Sh1CompilationConstants.Word.VectorBase;
        if (load)
        {
            Dynarec.Value value = memory ? ReadBus(Register(Rn), sizeof(uint)) : Register(Rn);
            if (field == Sh1CompilationConstants.Word.Status) value = And(value, Sh1CompilationConstants.StatusMask);
            Store(field, value);
            if (memory) Register(Rn, Add(Register(Rn), U(sizeof(uint))));
        }
        else if (memory)
        {
            Register(Rn, Sub(Register(Rn), U(sizeof(uint))));
            WriteBus(Register(Rn), Load(field), sizeof(uint));
        }
        else Register(Rn, Load(field));
        Sequential(memory && control ? load ? 3u : 2u : 1u);
        return true;
    }
    private void EmitTrap(uint vector, uint cycles)
    {
        Register(Sh1CompilationConstants.RegisterCount - 1, Sub(Register(Sh1CompilationConstants.RegisterCount - 1), U(sizeof(uint))));
        WriteBus(Register(Sh1CompilationConstants.RegisterCount - 1), Load(Sh1CompilationConstants.Word.Status), sizeof(uint));
        Register(Sh1CompilationConstants.RegisterCount - 1, Sub(Register(Sh1CompilationConstants.RegisterCount - 1), U(sizeof(uint))));
        WriteBus(Register(Sh1CompilationConstants.RegisterCount - 1), Add(Pc, U(sizeof(ushort))), sizeof(uint));
        Store(Sh1CompilationConstants.Word.ProgramCounter, ReadBus(Add(Load(Sh1CompilationConstants.Word.VectorBase), U(vector * sizeof(uint))), sizeof(uint)));
        Charge(cycles);
        Complete();
    }
    private bool TryEmitSystem()
    {
        switch (_kind)
        {
            case InstructionKind.Nop: Sequential(); return true;
            case InstructionKind.Clrt: SetT(U(0)); Sequential(); return true;
            case InstructionKind.Sett: SetT(U(1)); Sequential(); return true;
            case InstructionKind.Clrmac:
                Store(Sh1CompilationConstants.Word.MultiplyHigh, U(0)); Store(Sh1CompilationConstants.Word.MultiplyLow, U(0));
                Sequential(); return true;
            case InstructionKind.Div0u:
                StatusBit(Sh1CompilationConstants.DivisorSignBit, U(0)); StatusBit(Sh1CompilationConstants.QuotientBit, U(0)); SetT(U(0));
                Sequential(); return true;
            case InstructionKind.Div0s:
            {
                Dynarec.Value q = Shr(Register(Rn), 31), m = Shr(Register(Rm), 31);
                StatusBit(Sh1CompilationConstants.QuotientBit, q); StatusBit(Sh1CompilationConstants.DivisorSignBit, m); SetT(Xor(q, m));
                Sequential(); return true;
            }
            case InstructionKind.Div1: EmitDivideStep(); return true;
            case InstructionKind.Dmuls: case InstructionKind.Dmulu:
                StoreProduct(Product64(Register(Rn), Register(Rm), _kind == InstructionKind.Dmuls));
                Sequential(2); return true;
            case InstructionKind.Macl: EmitMacLong(); return true;
            case InstructionKind.Macw: EmitMacWord(); return true;
            case InstructionKind.Sleep: Charge(3); Complete(); return true;
            case InstructionKind.Trapa: EmitTrap((byte)_opcode, 8); return true;
            case InstructionKind.Undecoded:
                BeginIf(NonZero(CallValue(Sh1CompilationConstants.Helper.HandleBiosFunction)));
                Complete();
                EndIf();
                EmitTrap(Sh1CompilationConstants.IllegalVector, 1);
                return true;
            default: return TryEmitControlTransfer();
        }
    }
}
