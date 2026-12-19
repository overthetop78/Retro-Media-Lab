using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;
using K = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2NativeInstructionEmitter
{
    private J.Value Wide(J.Value value, bool signed)
        => _b.Unary(signed ? J.IrOp.SignExtend : J.IrOp.ZeroExtend, value, J.IrType.I64);
    private J.Value Product64(J.Value first, J.Value second, bool signed)
        => _b.Binary(J.IrOp.Multiply, Wide(first, signed), Wide(second, signed), J.IrType.I64);
    private J.Value Low32(J.Value value) => _b.Unary(J.IrOp.Truncate, value, J.IrType.I32);
    private J.Value High32(J.Value value)
        => Low32(_b.Binary(J.IrOp.ShiftRight, value, U(N.RegisterBits), J.IrType.I64));
    private void StoreProduct(J.Value product)
    {
        Store(N.Word.MultiplyHigh, High32(product));
        Store(N.Word.MultiplyLow, Low32(product));
    }
    private void EmitDivideStep()
    {
        J.Value oldQ = StatusBit(N.QuotientBit);
        J.Value sign = Shr(Register(Rn), 31);
        StatusBit(N.QuotientBit, sign);
        Register(Rn, Or(Shl(Register(Rn), 1), T));
        J.Value divisorSign = StatusBit(N.DivisorSignBit);
        J.Value add = Xor(oldQ, divisorSign);
        J.Value first = Register(Rn);
        // Rm is read after the shift: m == n must see the shifted value.
        J.Value source = Register(Rm);
        J.Value result = _b.Choose(add, Add(first, source), Sub(first, source));
        Register(Rn, result);
        J.Value carry = _b.Choose(add, Binary(J.IrOp.LessUnsigned, result, first),
            Binary(J.IrOp.LessUnsigned, first, result));
        J.Value q = Xor(Xor(sign, carry), divisorSign);
        StatusBit(N.QuotientBit, q);
        SetT(Binary(J.IrOp.Equal, q, divisorSign));
        Sequential();
    }
    private void EmitMacLong()
    {
        J.Value first = ReadBus(Register(Rn), sizeof(uint));
        Register(Rn, Add(Register(Rn), U(sizeof(uint))));
        J.Value second = ReadBus(Register(Rm), sizeof(uint));
        Register(Rm, Add(Register(Rm), U(sizeof(uint))));
        J.Value product = Product64(first, second, signed: true);
        J.Value oldLow = Load(N.Word.MultiplyLow);
        J.Value low = Add(oldLow, Low32(product));
        J.Value carry = Binary(J.IrOp.LessUnsigned, low, oldLow);
        J.Value high = Add(High32(product), carry);
        J.Value oldHigh = Load(N.Word.MultiplyHigh);
        J.Value saturated = StatusBit(N.SaturationBit);
        _b.BeginIf(saturated);
        // Preserve the actual source's MACH extension and second low-half add.
        J.Value extended = _b.Choose(Equal(And(oldHigh, N.AccumulatorSign), 0),
            Add(high, Or(oldHigh, U(N.AccumulatorHighExtension))), high);
        J.Value sumHigh = Add(extended, And(oldHigh, ushort.MaxValue));
        J.Value negativeOverflow = Binary(J.IrOp.And,
            Binary(J.IrOp.LessSigned, sumHigh, U(0)),
            Binary(J.IrOp.LessUnsigned, sumHigh, U(N.AccumulatorNegativeLimit)));
        J.Value firstHigh = _b.Choose(negativeOverflow, U(N.AccumulatorSign), sumHigh);
        J.Value firstLow = _b.Choose(negativeOverflow, U(0), low);
        // The second source test observes the result of its first test.
        J.Value positiveOverflow = Binary(J.IrOp.And,
            Binary(J.IrOp.LessSigned, U(0), firstHigh),
            Binary(J.IrOp.LessUnsigned, U(N.AccumulatorPositiveLimit), firstHigh));
        Store(N.Word.MultiplyHigh, _b.Choose(positiveOverflow, U(N.AccumulatorPositiveLimit), firstHigh));
        Store(N.Word.MultiplyLow, _b.Choose(positiveOverflow, U(uint.MaxValue), firstLow));
        _b.EndIf();
        _b.BeginIf(Equal(saturated, 0));
        Store(N.Word.MultiplyHigh, Add(high, oldHigh));
        Store(N.Word.MultiplyLow, low);
        _b.EndIf();
        Sequential(3);
    }
    private void EmitMacWord()
    {
        J.Value first = SignedWord(ReadBus(Register(Rn), sizeof(ushort)));
        Register(Rn, Add(Register(Rn), U(sizeof(ushort))));
        J.Value second = SignedWord(ReadBus(Register(Rm), sizeof(ushort)));
        Register(Rm, Add(Register(Rm), U(sizeof(ushort))));
        J.Value product = Binary(J.IrOp.Multiply, first, second);
        J.Value oldLow = Load(N.Word.MultiplyLow);
        J.Value sum = Add(oldLow, product);
        Store(N.Word.MultiplyLow, sum);
        J.Value saturated = StatusBit(N.SaturationBit);
        _b.BeginIf(saturated);
        J.Value overflow = Shr(Binary(J.IrOp.And, Not(Xor(oldLow, product)), Xor(oldLow, sum)), 31);
        J.Value limit = _b.Choose(NonZero(And(oldLow, N.LongSign)), U(N.LongSign), U(N.LongPositiveMaximum));
        Store(N.Word.MultiplyLow, _b.Choose(overflow, limit, sum));
        _b.EndIf();
        _b.BeginIf(Equal(saturated, 0));
        J.Value sign = Binary(J.IrOp.ShiftArithmetic, product, U(31));
        Store(N.Word.MultiplyHigh, Add(Add(Load(N.Word.MultiplyHigh), sign),
            Binary(J.IrOp.LessUnsigned, sum, oldLow)));
        _b.EndIf();
        Sequential(3);
    }
    private bool TryEmitControlTransfer()
    {
        N.Word field;
        bool load;
        bool memory;
        bool control;
        switch (_kind)
        {
            case K.Ldcsr: case K.Ldcmsr: case K.Stcsr: case K.Stcmsr:
                field = N.Word.Status; break;
            case K.Ldcgbr: case K.Ldcmgbr: case K.Stcgbr: case K.Stcmgbr:
                field = N.Word.GlobalBase; break;
            case K.Ldcvbr: case K.Ldcmvbr: case K.Stcvbr: case K.Stcmvbr:
                field = N.Word.VectorBase; break;
            case K.Ldsmach: case K.Ldsmmach: case K.Stsmach: case K.Stsmmach:
                field = N.Word.MultiplyHigh; break;
            case K.Ldsmacl: case K.Ldsmmacl: case K.Stsmacl: case K.Stsmmacl:
                field = N.Word.MultiplyLow; break;
            case K.Ldspr: case K.Ldsmpr: case K.Stspr: case K.Stsmpr:
                field = N.Word.Procedure; break;
            default: return false;
        }
        load = _kind is K.Ldcsr or K.Ldcmsr or K.Ldcgbr or K.Ldcmgbr or K.Ldcvbr or K.Ldcmvbr
            or K.Ldsmach or K.Ldsmmach or K.Ldsmacl or K.Ldsmmacl or K.Ldspr or K.Ldsmpr;
        memory = _kind is K.Ldcmsr or K.Ldcmgbr or K.Ldcmvbr or K.Ldsmmach or K.Ldsmmacl or K.Ldsmpr
            or K.Stcmsr or K.Stcmgbr or K.Stcmvbr or K.Stsmmach or K.Stsmmacl or K.Stsmpr;
        control = field is N.Word.Status or N.Word.GlobalBase or N.Word.VectorBase;
        if (load)
        {
            J.Value value = memory ? ReadBus(Register(Rn), sizeof(uint)) : Register(Rn);
            if (field == N.Word.Status) value = And(value, N.StatusMask);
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
        Register(N.RegisterCount - 1, Sub(Register(N.RegisterCount - 1), U(sizeof(uint))));
        WriteBus(Register(N.RegisterCount - 1), Load(N.Word.Status), sizeof(uint));
        Register(N.RegisterCount - 1, Sub(Register(N.RegisterCount - 1), U(sizeof(uint))));
        WriteBus(Register(N.RegisterCount - 1), Add(Pc, U(sizeof(ushort))), sizeof(uint));
        Store(N.Word.ProgramCounter, ReadBus(Add(Load(N.Word.VectorBase), U(vector * sizeof(uint))), sizeof(uint)));
        Charge(cycles);
        Complete();
    }
    private bool TryEmitSystem()
    {
        switch (_kind)
        {
            case K.Nop: Sequential(); return true;
            case K.Clrt: SetT(U(0)); Sequential(); return true;
            case K.Sett: SetT(U(1)); Sequential(); return true;
            case K.Clrmac:
                Store(N.Word.MultiplyHigh, U(0)); Store(N.Word.MultiplyLow, U(0));
                Sequential(); return true;
            case K.Div0u:
                StatusBit(N.DivisorSignBit, U(0)); StatusBit(N.QuotientBit, U(0)); SetT(U(0));
                Sequential(); return true;
            case K.Div0s:
            {
                J.Value q = Shr(Register(Rn), 31), m = Shr(Register(Rm), 31);
                StatusBit(N.QuotientBit, q); StatusBit(N.DivisorSignBit, m); SetT(Xor(q, m));
                Sequential(); return true;
            }
            case K.Div1: EmitDivideStep(); return true;
            case K.Dmuls: case K.Dmulu:
                StoreProduct(Product64(Register(Rn), Register(Rm), _kind == K.Dmuls));
                Sequential(2); return true;
            case K.Macl: EmitMacLong(); return true;
            case K.Macw: EmitMacWord(); return true;
            case K.Sleep: Charge(3); Complete(); return true;
            case K.Trapa: EmitTrap((byte)_opcode, 8); return true;
            case K.Undecoded:
                _b.BeginIf(NonZero(CallValue(N.Helper.HandleBiosFunction)));
                Complete();
                _b.EndIf();
                EmitTrap(N.IllegalVector, 1);
                return true;
            default: return TryEmitControlTransfer();
        }
    }
}
