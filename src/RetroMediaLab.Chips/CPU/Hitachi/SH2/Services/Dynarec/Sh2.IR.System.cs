using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Sh2JitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2NativeInstructionEmitter
{
    private DynarecApi.Value Wide(DynarecApi.Value value, bool signed)
        => _b.Unary(signed ? DynarecApi.IrOp.SignExtend : DynarecApi.IrOp.ZeroExtend, value, DynarecApi.IrType.I64);
    private DynarecApi.Value Product64(DynarecApi.Value first, DynarecApi.Value second, bool signed)
        => _b.Binary(DynarecApi.IrOp.Multiply, Wide(first, signed), Wide(second, signed), DynarecApi.IrType.I64);
    private DynarecApi.Value Low32(DynarecApi.Value value) => _b.Unary(DynarecApi.IrOp.Truncate, value, DynarecApi.IrType.I32);
    private DynarecApi.Value High32(DynarecApi.Value value)
        => Low32(_b.Binary(DynarecApi.IrOp.ShiftRight, value, U(Sh2JitConstants.RegisterBits), DynarecApi.IrType.I64));
    private void StoreProduct(DynarecApi.Value product)
    {
        Store(Sh2JitConstants.Word.MultiplyHigh, High32(product));
        Store(Sh2JitConstants.Word.MultiplyLow, Low32(product));
    }
    private void EmitDivideStep()
    {
        DynarecApi.Value oldQ = StatusBit(Sh2JitConstants.QuotientBit);
        DynarecApi.Value sign = Shr(Register(Rn), 31);
        StatusBit(Sh2JitConstants.QuotientBit, sign);
        Register(Rn, Or(Shl(Register(Rn), 1), T));
        DynarecApi.Value divisorSign = StatusBit(Sh2JitConstants.DivisorSignBit);
        DynarecApi.Value add = Xor(oldQ, divisorSign);
        DynarecApi.Value first = Register(Rn);
        // Rm is read after the shift: m == n must see the shifted value.
        DynarecApi.Value source = Register(Rm);
        DynarecApi.Value result = _b.Choose(add, Add(first, source), Sub(first, source));
        Register(Rn, result);
        DynarecApi.Value carry = _b.Choose(add, Binary(DynarecApi.IrOp.LessUnsigned, result, first),
            Binary(DynarecApi.IrOp.LessUnsigned, first, result));
        DynarecApi.Value q = Xor(Xor(sign, carry), divisorSign);
        StatusBit(Sh2JitConstants.QuotientBit, q);
        SetT(Binary(DynarecApi.IrOp.Equal, q, divisorSign));
        Sequential();
    }
    private void EmitMacLong()
    {
        DynarecApi.Value first = ReadBus(Register(Rn), sizeof(uint));
        Register(Rn, Add(Register(Rn), U(sizeof(uint))));
        DynarecApi.Value second = ReadBus(Register(Rm), sizeof(uint));
        Register(Rm, Add(Register(Rm), U(sizeof(uint))));
        DynarecApi.Value product = Product64(first, second, signed: true);
        DynarecApi.Value oldLow = Load(Sh2JitConstants.Word.MultiplyLow);
        DynarecApi.Value low = Add(oldLow, Low32(product));
        DynarecApi.Value carry = Binary(DynarecApi.IrOp.LessUnsigned, low, oldLow);
        DynarecApi.Value high = Add(High32(product), carry);
        DynarecApi.Value oldHigh = Load(Sh2JitConstants.Word.MultiplyHigh);
        DynarecApi.Value saturated = StatusBit(Sh2JitConstants.SaturationBit);
        _b.BeginIf(saturated);
        // Preserve the actual source's MACH extension and second low-half add.
        DynarecApi.Value extended = _b.Choose(Equal(And(oldHigh, Sh2JitConstants.AccumulatorSign), 0),
            Add(high, Or(oldHigh, U(Sh2JitConstants.AccumulatorHighExtension))), high);
        DynarecApi.Value sumHigh = Add(extended, And(oldHigh, ushort.MaxValue));
        DynarecApi.Value negativeOverflow = Binary(DynarecApi.IrOp.And,
            Binary(DynarecApi.IrOp.LessSigned, sumHigh, U(0)),
            Binary(DynarecApi.IrOp.LessUnsigned, sumHigh, U(Sh2JitConstants.AccumulatorNegativeLimit)));
        DynarecApi.Value firstHigh = _b.Choose(negativeOverflow, U(Sh2JitConstants.AccumulatorSign), sumHigh);
        DynarecApi.Value firstLow = _b.Choose(negativeOverflow, U(0), low);
        // The second source test observes the result of its first test.
        DynarecApi.Value positiveOverflow = Binary(DynarecApi.IrOp.And,
            Binary(DynarecApi.IrOp.LessSigned, U(0), firstHigh),
            Binary(DynarecApi.IrOp.LessUnsigned, U(Sh2JitConstants.AccumulatorPositiveLimit), firstHigh));
        Store(Sh2JitConstants.Word.MultiplyHigh, _b.Choose(positiveOverflow, U(Sh2JitConstants.AccumulatorPositiveLimit), firstHigh));
        Store(Sh2JitConstants.Word.MultiplyLow, _b.Choose(positiveOverflow, U(uint.MaxValue), firstLow));
        _b.EndIf();
        _b.BeginIf(Equal(saturated, 0));
        Store(Sh2JitConstants.Word.MultiplyHigh, Add(high, oldHigh));
        Store(Sh2JitConstants.Word.MultiplyLow, low);
        _b.EndIf();
        Sequential(3);
    }
    private void EmitMacWord()
    {
        DynarecApi.Value first = SignedWord(ReadBus(Register(Rn), sizeof(ushort)));
        Register(Rn, Add(Register(Rn), U(sizeof(ushort))));
        DynarecApi.Value second = SignedWord(ReadBus(Register(Rm), sizeof(ushort)));
        Register(Rm, Add(Register(Rm), U(sizeof(ushort))));
        DynarecApi.Value product = Binary(DynarecApi.IrOp.Multiply, first, second);
        DynarecApi.Value oldLow = Load(Sh2JitConstants.Word.MultiplyLow);
        DynarecApi.Value sum = Add(oldLow, product);
        Store(Sh2JitConstants.Word.MultiplyLow, sum);
        DynarecApi.Value saturated = StatusBit(Sh2JitConstants.SaturationBit);
        _b.BeginIf(saturated);
        DynarecApi.Value overflow = Shr(Binary(DynarecApi.IrOp.And, Not(Xor(oldLow, product)), Xor(oldLow, sum)), 31);
        DynarecApi.Value limit = _b.Choose(NonZero(And(oldLow, Sh2JitConstants.LongSign)), U(Sh2JitConstants.LongSign), U(Sh2JitConstants.LongPositiveMaximum));
        Store(Sh2JitConstants.Word.MultiplyLow, _b.Choose(overflow, limit, sum));
        _b.EndIf();
        _b.BeginIf(Equal(saturated, 0));
        DynarecApi.Value sign = Binary(DynarecApi.IrOp.ShiftArithmetic, product, U(31));
        Store(Sh2JitConstants.Word.MultiplyHigh, Add(Add(Load(Sh2JitConstants.Word.MultiplyHigh), sign),
            Binary(DynarecApi.IrOp.LessUnsigned, sum, oldLow)));
        _b.EndIf();
        Sequential(3);
    }
    private bool TryEmitControlTransfer()
    {
        Sh2JitConstants.Word field;
        bool load;
        bool memory;
        bool control;
        switch (_kind)
        {
            case InstructionKind.Ldcsr: case InstructionKind.Ldcmsr: case InstructionKind.Stcsr: case InstructionKind.Stcmsr:
                field = Sh2JitConstants.Word.Status; break;
            case InstructionKind.Ldcgbr: case InstructionKind.Ldcmgbr: case InstructionKind.Stcgbr: case InstructionKind.Stcmgbr:
                field = Sh2JitConstants.Word.GlobalBase; break;
            case InstructionKind.Ldcvbr: case InstructionKind.Ldcmvbr: case InstructionKind.Stcvbr: case InstructionKind.Stcmvbr:
                field = Sh2JitConstants.Word.VectorBase; break;
            case InstructionKind.Ldsmach: case InstructionKind.Ldsmmach: case InstructionKind.Stsmach: case InstructionKind.Stsmmach:
                field = Sh2JitConstants.Word.MultiplyHigh; break;
            case InstructionKind.Ldsmacl: case InstructionKind.Ldsmmacl: case InstructionKind.Stsmacl: case InstructionKind.Stsmmacl:
                field = Sh2JitConstants.Word.MultiplyLow; break;
            case InstructionKind.Ldspr: case InstructionKind.Ldsmpr: case InstructionKind.Stspr: case InstructionKind.Stsmpr:
                field = Sh2JitConstants.Word.Procedure; break;
            default: return false;
        }
        load = _kind is InstructionKind.Ldcsr or InstructionKind.Ldcmsr or InstructionKind.Ldcgbr or InstructionKind.Ldcmgbr or InstructionKind.Ldcvbr or InstructionKind.Ldcmvbr
            or InstructionKind.Ldsmach or InstructionKind.Ldsmmach or InstructionKind.Ldsmacl or InstructionKind.Ldsmmacl or InstructionKind.Ldspr or InstructionKind.Ldsmpr;
        memory = _kind is InstructionKind.Ldcmsr or InstructionKind.Ldcmgbr or InstructionKind.Ldcmvbr or InstructionKind.Ldsmmach or InstructionKind.Ldsmmacl or InstructionKind.Ldsmpr
            or InstructionKind.Stcmsr or InstructionKind.Stcmgbr or InstructionKind.Stcmvbr or InstructionKind.Stsmmach or InstructionKind.Stsmmacl or InstructionKind.Stsmpr;
        control = field is Sh2JitConstants.Word.Status or Sh2JitConstants.Word.GlobalBase or Sh2JitConstants.Word.VectorBase;
        if (load)
        {
            DynarecApi.Value value = memory ? ReadBus(Register(Rn), sizeof(uint)) : Register(Rn);
            if (field == Sh2JitConstants.Word.Status) value = And(value, Sh2JitConstants.StatusMask);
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
        Register(Sh2JitConstants.RegisterCount - 1, Sub(Register(Sh2JitConstants.RegisterCount - 1), U(sizeof(uint))));
        WriteBus(Register(Sh2JitConstants.RegisterCount - 1), Load(Sh2JitConstants.Word.Status), sizeof(uint));
        Register(Sh2JitConstants.RegisterCount - 1, Sub(Register(Sh2JitConstants.RegisterCount - 1), U(sizeof(uint))));
        WriteBus(Register(Sh2JitConstants.RegisterCount - 1), Add(Pc, U(sizeof(ushort))), sizeof(uint));
        Store(Sh2JitConstants.Word.ProgramCounter, ReadBus(Add(Load(Sh2JitConstants.Word.VectorBase), U(vector * sizeof(uint))), sizeof(uint)));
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
                Store(Sh2JitConstants.Word.MultiplyHigh, U(0)); Store(Sh2JitConstants.Word.MultiplyLow, U(0));
                Sequential(); return true;
            case InstructionKind.Div0u:
                StatusBit(Sh2JitConstants.DivisorSignBit, U(0)); StatusBit(Sh2JitConstants.QuotientBit, U(0)); SetT(U(0));
                Sequential(); return true;
            case InstructionKind.Div0s:
            {
                DynarecApi.Value q = Shr(Register(Rn), 31), m = Shr(Register(Rm), 31);
                StatusBit(Sh2JitConstants.QuotientBit, q); StatusBit(Sh2JitConstants.DivisorSignBit, m); SetT(Xor(q, m));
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
                _b.BeginIf(NonZero(CallValue(Sh2JitConstants.Helper.HandleBiosFunction)));
                Complete();
                _b.EndIf();
                EmitTrap(Sh2JitConstants.IllegalVector, 1);
                return true;
            default: return TryEmitControlTransfer();
        }
    }
}
