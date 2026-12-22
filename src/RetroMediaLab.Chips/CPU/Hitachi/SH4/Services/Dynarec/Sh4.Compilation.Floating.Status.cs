using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private uint _ordinarySingles, _ordinaryDoubles;

    private static uint OrdinaryRegisterBit(Sh4ShilParameter parameter, bool wide)
    {
        if (!parameter.IsRegister) return 0;
        int offset = checked((int)parameter.GetRegisterOffset());
        int bytes = wide ? sizeof(ulong) : sizeof(uint);
        if (offset < Sh4ContextLayout.ExtendedFloatingRegisters ||
            offset + bytes > Sh4ContextLayout.GeneralRegisters ||
            (offset & (bytes - 1)) != 0) return 0;
        return 1u << ((offset - (int)Sh4ContextLayout.ExtendedFloatingRegisters) / bytes);
    }

    private void RememberOrdinaryOperand(Sh4ShilParameter parameter, bool wide)
    {
        uint bit = OrdinaryRegisterBit(parameter, wide);
        if (wide) _ordinaryDoubles |= bit;
        else _ordinarySingles |= bit;
    }

    private void ForgetOrdinary(int offset, int bytes)
    {
        long end = (long)offset + bytes;
        int start = (int)Sh4ContextLayout.ExtendedFloatingRegisters;
        int limit = (int)Sh4ContextLayout.GeneralRegisters;
        if (end <= start || offset >= limit) return;
        int first = Math.Max(offset, start) - start;
        int last = checked((int)Math.Min(end, limit)) - start;
        int singleFirst = first / sizeof(uint), singleLast = (last + sizeof(uint) - 1) / sizeof(uint);
        int doubleFirst = first / sizeof(ulong), doubleLast = (last + sizeof(ulong) - 1) / sizeof(ulong);
        _ordinarySingles &= ~(uint)(((1UL << (singleLast - singleFirst)) - 1) << singleFirst);
        _ordinaryDoubles &= ~(uint)(((1UL << (doubleLast - doubleFirst)) - 1) << doubleFirst);
    }

    private void ForgetOrdinary()
        => _ordinarySingles = _ordinaryDoubles = 0;

    private Dynarec.Value OrdinaryFloatingBits(Dynarec.Value bits, bool wide, bool allowZero)
    {
        Dynarec.DataType integer = wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32;
        Dynarec.Value magnitude = EmitBinary(Dynarec.IrOp.And, bits,
            wide ? Constant(Sh4CompilationConstants.DoubleMagnitude) : U(Sh4CompilationConstants.FloatMagnitude), integer);
        ulong minimum = 1UL << (wide ? Sh4CompilationConstants.DoubleFractionBits : Sh4CompilationConstants.FloatFractionBits);
        ulong infinity = wide ? Sh4CompilationConstants.DoubleInfinity : Sh4CompilationConstants.FloatInfinity;
        Dynarec.Value lower = wide ? Constant(minimum) : U((uint)minimum);
        Dynarec.Value length = wide ? Constant(infinity - minimum) : U((uint)(infinity - minimum));
        Dynarec.Value ordinary = EmitBinary(Dynarec.IrOp.LessUnsigned,
            EmitBinary(Dynarec.IrOp.Subtract, magnitude, lower, integer), length, Dynarec.DataType.I32);
        return allowZero ? Or(ordinary, EmitBinary(Dynarec.IrOp.Equal, magnitude,
            wide ? Constant(0UL) : U(0), Dynarec.DataType.I32)) : ordinary;
    }

    private Dynarec.Value OrdinaryFloatingOperand(Sh4ShilParameter parameter, bool wide, bool allowZero)
    {
        uint bit = OrdinaryRegisterBit(parameter, wide);
        if (((wide ? _ordinaryDoubles : _ordinarySingles) & bit) != 0)
        {
            if (allowZero) return U(1);
            Dynarec.Value magnitude = EmitBinary(Dynarec.IrOp.And, FloatingBits(parameter, wide),
                wide ? Constant(Sh4CompilationConstants.DoubleMagnitude) : U(Sh4CompilationConstants.FloatMagnitude),
                wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32);
            return EmitBinary(Dynarec.IrOp.LessUnsigned, wide ? Constant(0UL) : U(0),
                magnitude, Dynarec.DataType.I32);
        }
        return OrdinaryFloatingBits(FloatingBits(parameter, wide), wide, allowZero);
    }

    // Called only for status 0/Inexact; all other causes take the protected path.
    private void PublishOrdinaryFloatingStatus(Dynarec.Value status)
    {
        Dynarec.Value inexact = And(status, (uint)Dynarec.FloatingStatus.Inexact);
        Dynarec.Value previous = ContextWord(Sh4ContextLayout.Fpscr);
        ContextWord(Sh4ContextLayout.Fpscr,
            Or(And(previous, ~(0x3Fu << 12)), Or(
                Binary(Dynarec.IrOp.ShiftLeft, inexact, U(8)),
                Binary(Dynarec.IrOp.ShiftRight, inexact, U(2)))));
    }

    private void RequireOrdinaryFloating(Dynarec.Value ordinary)
    {
        _b.Effect(Dynarec.IrOp.Guard, ordinary, Dynarec.Value.None, Dynarec.Value.None,
            immediate: (ulong)Dynarec.ExitReason.CodeMissing,
            auxiliary: ResumeExit(Sh4CompilationConstants.ResumeProtectedFloating, Dynarec.Value.None));
    }

    private void EmitProtectedFloating(Sh4ShilOpcode op)
    {
        uint pc = unchecked(_block.VirtualAddress + (uint)op.GuestOffset);
        ContextWord(Sh4ContextLayout.Pc, U(unchecked(pc + sizeof(ushort))));
        Dynarec.Value failed = CallValue(Sh4CompilationConstants.Helper.FloatProtected, Dynarec.DataType.I32,
            U(op.GuestOpcode), U(unchecked(pc - (op.DelaySlot ? 1u : 0u))));
        Guard(NonZero(failed), ContextWord(Sh4ContextLayout.Pc), Dynarec.ExitReason.Stop, _instructionCycles);
    }

    private Dynarec.Value NativeFloatingOperand(Sh4ShilParameter parameter, bool wide)
    {
        if (!wide && parameter.IsRegister)
        {
            int register = checked((int)parameter.GetRegisterOffset());
            if (register >= Sh4ContextLayout.ExtendedFloatingRegisters &&
                register < Sh4ContextLayout.GeneralRegisters)
                return LoadState(register, Dynarec.DataType.F32);
        }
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
        _b.Effect(Dynarec.IrOp.ClearFloatingStatus, Dynarec.Value.None,
            Dynarec.Value.None, Dynarec.Value.None);
        Dynarec.Value first = NativeFloatingOperand(op.Source1, wide);
        Dynarec.Value second = operation == Dynarec.IrOp.FloatSqrt ? Dynarec.Value.None
            : NativeFloatingOperand(op.Source2, wide);
        Dynarec.Value result = operation == Dynarec.IrOp.FloatMultiplyAdd
            ? _b.Emit(operation, type, second, NativeFloatingOperand(op.Source3, wide), first)
            : _b.Emit(operation, type, first, second);
        if (op.Operation == shop_fsrra)
            result = _b.Emit(Dynarec.IrOp.FloatDivide, type,
                _b.Constant(Dynarec.DataType.F32, 0x3F800000), result);
        Dynarec.Value status = _b.Emit(Dynarec.IrOp.ReadFloatingStatus, Dynarec.DataType.I32);
        if (op.Operation == shop_fsrra)
            status = Or(status, U((uint)Dynarec.FloatingStatus.Inexact));

        int scratch = wide ? Sh4CompilationConstants.ResumeWideOffset : Sh4CompilationConstants.ResumeWordOffset;
        StoreState(scratch, result);
        Dynarec.DataType integer = wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32;
        Dynarec.Value bits = LoadState(scratch, integer);
        Dynarec.Value ordinary = OrdinaryFloatingBits(bits, wide, true);
        Dynarec.Value precision = NonZero(And(status, (uint)Dynarec.FloatingStatus.Inexact));
        Dynarec.Value protectedPath = Or(Zero(ordinary), Or(
            NonZero(And(status, ~(uint)Dynarec.FloatingStatus.Inexact)),
            Binary(Dynarec.IrOp.And, precision, NonZero(And(ContextWord(Sh4ContextLayout.Fpscr), 1u << 7)))));
        RequireOrdinaryFloating(Zero(protectedPath));
        PublishOrdinaryFloatingStatus(status);
        WriteFloatingBits(op.Destination, bits, wide);
        RememberOrdinaryOperand(op.Destination, wide);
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
            RequireOrdinaryFloating(ordinary);
            RememberOrdinaryOperand(op.Source1, false);
            RememberOrdinaryOperand(op.Source2, false);
            RememberOrdinaryOperand(op.Source3, false);
            EmitNativeFloating(op);
            return true;
        }
        if (op.Operation is shop_fipr or shop_ftrv)
        {
            Dynarec.Value ordinary = Zero(And(ContextWord(Sh4ContextLayout.Fpscr),
                Sh4CompilationConstants.VectorFloatingExceptionEnables));
            RequireOrdinaryFloating(ordinary);
            if (!TryEmitSpecialFloating(op)) throw new InvalidOperationException(Sh4CompilationConstants.StateError);
            return true;
        }
        if (op.Operation == shop_fsrra && !op.DoublePrecision)
        {
            Dynarec.Value bits = FloatingBits(op.Source1, false);
            Dynarec.Value ordinary = Binary(Dynarec.IrOp.And,
                OrdinaryFloatingOperand(op.Source1, false, false),
                Zero(And(bits, Sh4CompilationConstants.FloatSign)));
            RequireOrdinaryFloating(ordinary);
            RememberOrdinaryOperand(op.Source1, false);
            EmitNativeFloating(op);
            return true;
        }
        if (op.Operation is shop_fadd or shop_fsub or shop_fmul or shop_fdiv or shop_fsqrt)
        {
            bool wideArithmetic = op.DoublePrecision;
            Dynarec.Value ordinary = OrdinaryFloatingOperand(op.Source1, wideArithmetic, true);
            if (op.Operation != shop_fsqrt)
                ordinary = Binary(Dynarec.IrOp.And, ordinary,
                    OrdinaryFloatingOperand(op.Source2, wideArithmetic, true));
            RequireOrdinaryFloating(ordinary);
            RememberOrdinaryOperand(op.Source1, wideArithmetic);
            if (op.Operation != shop_fsqrt) RememberOrdinaryOperand(op.Source2, wideArithmetic);
            EmitNativeFloating(op);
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
        RequireOrdinaryFloating(safe);
        RememberOrdinaryOperand(op.Source1, wide);
        RememberOrdinaryOperand(op.Source2, wide);
        if (!TryEmitFloating(op)) throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        PublishOrdinaryFloatingStatus(U(0));
        return true;
    }
}
