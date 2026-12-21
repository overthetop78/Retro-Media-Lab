using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private Dynarec.Value OrdinaryFloatingOperand(Sh4ShilParameter parameter, bool wide, bool allowZero)
    {
        Dynarec.Value bits = FloatingBits(parameter, wide);
        Dynarec.DataType integer = wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32;
        Dynarec.Value mask = wide ? Constant(0x7FFFFFFFFFFFFFFFUL) : U(Sh4CompilationConstants.FloatMagnitude);
        Dynarec.Value exponentMask = wide ? Constant(0x7FF0000000000000UL) : U(Sh4CompilationConstants.FloatInfinity);
        Dynarec.Value zero = wide ? Constant(0UL) : U(0);
        Dynarec.Value magnitude = EmitBinary(Dynarec.IrOp.And, bits, mask, integer);
        Dynarec.Value exponent = EmitBinary(Dynarec.IrOp.And, magnitude, exponentMask, integer);
        Dynarec.Value nonzeroExponent = Zero(EmitBinary(Dynarec.IrOp.Equal, exponent, zero, Dynarec.DataType.I32));
        Dynarec.Value finite = Zero(EmitBinary(Dynarec.IrOp.Equal, exponent, exponentMask, Dynarec.DataType.I32));
        Dynarec.Value ordinary = Binary(Dynarec.IrOp.And, nonzeroExponent, finite);
        return allowZero ? Or(ordinary, EmitBinary(Dynarec.IrOp.Equal, magnitude, zero, Dynarec.DataType.I32)) : ordinary;
    }

    private void PublishFloatingStatus(Dynarec.Value status)
    {
        Dynarec.Value causes = Or(Binary(Dynarec.IrOp.ShiftRight, And(status, 16), U(4)),
            Or(Binary(Dynarec.IrOp.ShiftRight, And(status, 8), U(2)),
                Or(And(status, 4), Or(Binary(Dynarec.IrOp.ShiftLeft, And(status, 2), U(2)),
                    Binary(Dynarec.IrOp.ShiftLeft, And(status, 1), U(4))))));
        Dynarec.Value previous = ContextWord(Sh4ContextLayout.Fpscr);
        ContextWord(Sh4ContextLayout.Fpscr,
            Or(And(previous, ~(0x3Fu << 12)), Or(
                Binary(Dynarec.IrOp.ShiftLeft, causes, U(12)),
                Binary(Dynarec.IrOp.ShiftLeft, causes, U(2)))));
    }

    private void EmitProtectedFloating(Sh4ShilOpcode op)
    {
        uint pc = unchecked(_block.VirtualAddress + (uint)op.GuestOffset);
        ContextWord(Sh4ContextLayout.Pc, U(unchecked(pc + sizeof(ushort))));
        Dynarec.Value failed = CallValue(Sh4CompilationConstants.Helper.FloatProtected, Dynarec.DataType.I32,
            U(op.GuestOpcode), U(unchecked(pc - (op.DelaySlot ? 1u : 0u))));
        Guard(NonZero(failed), Destination(ContextWord(Sh4ContextLayout.Pc)), Dynarec.ExitReason.Stop, _instructionCycles);
    }

    private Dynarec.Value NativeFloatingOperand(Sh4ShilParameter parameter, bool wide)
    {
        int offset = wide ? Sh4CompilationConstants.ResumeWideOffset
            : Sh4CompilationConstants.ResumeWordOffset;
        StoreState(offset, FloatingBits(parameter, wide));
        return LoadState(offset, wide ? Dynarec.DataType.F64 : Dynarec.DataType.F32);
    }

    private void EmitNativeFloating(Sh4ShilOpcode op)
    {
        bool wide = op.DoublePrecision;
        Dynarec.DataType type = wide ? Dynarec.DataType.F64 : Dynarec.DataType.F32;
        Dynarec.IrOp operation = op.Operation switch
        {
            shop_fadd => Dynarec.IrOp.FloatAdd,
            shop_fsub => Dynarec.IrOp.FloatSubtract,
            shop_fmul => Dynarec.IrOp.FloatMultiply,
            shop_fmac => Dynarec.IrOp.FloatMultiplyAdd,
            shop_fdiv => Dynarec.IrOp.FloatDivide,
            shop_fsqrt => Dynarec.IrOp.FloatSqrt,
            shop_fsrra => Dynarec.IrOp.FloatSqrt,
            _ => throw new InvalidOperationException(Sh4CompilationConstants.StateError)
        };
        Dynarec.Value first = NativeFloatingOperand(op.Source1, wide);
        Dynarec.Value second = operation == Dynarec.IrOp.FloatSqrt ? Dynarec.Value.None
            : NativeFloatingOperand(op.Source2, wide);
        // SHIL FMAC stores the accumulator in Source1, and its factors in Source2/3.
        Dynarec.Value result = operation == Dynarec.IrOp.FloatMultiplyAdd
            ? _b.Emit(operation, type, second, NativeFloatingOperand(op.Source3, wide), first)
            : _b.Emit(operation, type, first, second);
        if (op.Operation == shop_fsrra)
            result = _b.Emit(Dynarec.IrOp.FloatDivide, type,
                _b.Constant(Dynarec.DataType.F32, 0x3F800000), result);
        uint pc = unchecked(_block.VirtualAddress + (uint)op.GuestOffset);
        ContextWord(Sh4ContextLayout.Pc, U(unchecked(pc + sizeof(ushort))));
        Dynarec.Value failed = CallValue(wide ? Sh4CompilationConstants.Helper.FloatCommit64
                : Sh4CompilationConstants.Helper.FloatCommit32,
            Dynarec.DataType.I32, U(op.GuestOpcode),
            U(unchecked(pc - (op.DelaySlot ? 1u : 0u))), U(op.Destination.GetRegisterOffset()), result);
        Guard(NonZero(failed), Destination(ContextWord(Sh4ContextLayout.Pc)),
            Dynarec.ExitReason.Stop, _instructionCycles);
    }

    private bool TryEmitTypedFloating(Sh4ShilOpcode op)
    {
        if (!op.HasFpscrEffects) return false;
        if (TryEmitNativeConversion(op)) return true;
        if (op.Operation == shop_fmac)
        {
            if (op.DoublePrecision || !Dynarec.SupportsFusedMultiplyAdd ||
                (_key.Mode & Sh4CompilationConstants.RollbackMode) != 0)
            {
                EmitProtectedFloating(op);
                return true;
            }
            Dynarec.Value ordinary = Binary(Dynarec.IrOp.And,
                OrdinaryFloatingOperand(op.Source1, false, true),
                Binary(Dynarec.IrOp.And,
                    OrdinaryFloatingOperand(op.Source2, false, true),
                    OrdinaryFloatingOperand(op.Source3, false, true)));
            BeginIf(ordinary);
            EmitNativeFloating(op);
            EndIf();
            BeginIf(Zero(ordinary));
            EmitProtectedFloating(op);
            EndIf();
            return true;
        }
        if (op.Operation is shop_fipr or shop_ftrv)
        {
            Dynarec.Value ordinary = Zero(And(ContextWord(Sh4ContextLayout.Fpscr),
                Sh4CompilationConstants.VectorFloatingExceptionEnables));
            BeginIf(ordinary);
            if (!TryEmitSpecialFloating(op)) throw new InvalidOperationException(Sh4CompilationConstants.StateError);
            EndIf();
            BeginIf(Zero(ordinary));
            EmitProtectedFloating(op);
            EndIf();
            return true;
        }
        if (op.Operation == shop_fsrra && !op.DoublePrecision)
        {
            Dynarec.Value bits = FloatingBits(op.Source1, false);
            Dynarec.Value ordinary = Binary(Dynarec.IrOp.And,
                OrdinaryFloatingOperand(op.Source1, false, false),
                Zero(And(bits, Sh4CompilationConstants.FloatSign)));
            BeginIf(ordinary);
            EmitNativeFloating(op);
            EndIf();
            BeginIf(Zero(ordinary));
            EmitProtectedFloating(op);
            EndIf();
            return true;
        }
        if (op.Operation is shop_fadd or shop_fsub or shop_fmul or shop_fdiv or shop_fsqrt)
        {
            bool wideArithmetic = op.DoublePrecision;
            Dynarec.Value ordinary = OrdinaryFloatingOperand(op.Source1, wideArithmetic, true);
            if (op.Operation != shop_fsqrt)
                ordinary = Binary(Dynarec.IrOp.And, ordinary,
                    OrdinaryFloatingOperand(op.Source2, wideArithmetic, true));
            BeginIf(ordinary);
            EmitNativeFloating(op);
            EndIf();
            BeginIf(Zero(ordinary));
            EmitProtectedFloating(op);
            EndIf();
            return true;
        }
        if (op.Operation is not (shop_fseteq or shop_fsetgt))
        {
            EmitProtectedFloating(op);
            return true;
        }

        bool wide = op.DoublePrecision;
        Dynarec.Value safe = Binary(Dynarec.IrOp.And,
            OrdinaryFloatingOperand(op.Source1, wide, true),
            OrdinaryFloatingOperand(op.Source2, wide, true));
        BeginIf(safe);
        if (!TryEmitFloating(op)) throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        PublishFloatingStatus(U(0));
        EndIf();
        BeginIf(Zero(safe));
        EmitProtectedFloating(op);
        EndIf();
        return true;
    }
}