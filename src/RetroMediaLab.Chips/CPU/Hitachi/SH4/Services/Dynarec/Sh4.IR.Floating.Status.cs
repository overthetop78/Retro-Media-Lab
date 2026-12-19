using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private J.Value OrdinaryFloatingOperand(Sh4ShilParameter parameter, bool wide, bool allowZero)
    {
        J.Value bits = FloatingBits(parameter, wide);
        J.IrType integer = wide ? J.IrType.I64 : J.IrType.I32;
        J.Value mask = wide ? _b.Constant(0x7FFFFFFFFFFFFFFFUL) : U(N.FloatMagnitude);
        J.Value exponentMask = wide ? _b.Constant(0x7FF0000000000000UL) : U(N.FloatInfinity);
        J.Value zero = wide ? _b.Constant(0UL) : U(0);
        J.Value magnitude = _b.Binary(J.IrOp.And, bits, mask, integer);
        J.Value exponent = _b.Binary(J.IrOp.And, magnitude, exponentMask, integer);
        J.Value nonzeroExponent = Zero(_b.Binary(J.IrOp.Equal, exponent, zero, J.IrType.I32));
        J.Value finite = Zero(_b.Binary(J.IrOp.Equal, exponent, exponentMask, J.IrType.I32));
        J.Value ordinary = Binary(J.IrOp.And, nonzeroExponent, finite);
        return allowZero ? Or(ordinary, _b.Binary(J.IrOp.Equal, magnitude, zero, J.IrType.I32)) : ordinary;
    }

    private void PublishFloatingStatus(J.Value status)
    {
        J.Value causes = Or(Binary(J.IrOp.ShiftRight, And(status, 16), U(4)),
            Or(Binary(J.IrOp.ShiftRight, And(status, 8), U(2)),
                Or(And(status, 4), Or(Binary(J.IrOp.ShiftLeft, And(status, 2), U(2)),
                    Binary(J.IrOp.ShiftLeft, And(status, 1), U(4))))));
        J.Value previous = ContextWord(Sh4ContextLayout.Fpscr);
        ContextWord(Sh4ContextLayout.Fpscr,
            Or(And(previous, ~(0x3Fu << 12)), Or(
                Binary(J.IrOp.ShiftLeft, causes, U(12)),
                Binary(J.IrOp.ShiftLeft, causes, U(2)))));
    }

    private void EmitProtectedFloating(Sh4ShilOpcode op)
    {
        uint pc = unchecked(_block.VirtualAddress + (uint)op.GuestOffset);
        ContextWord(Sh4ContextLayout.Pc, U(unchecked(pc + sizeof(ushort))));
        J.Value failed = CallValue(N.Helper.FloatProtected, J.IrType.I32,
            U(op.GuestOpcode), U(unchecked(pc - (op.DelaySlot ? 1u : 0u))));
        _b.Guard(NonZero(failed), Destination(ContextWord(Sh4ContextLayout.Pc)), J.Exit.Stopped, _instructionCycles);
    }

    private void EmitTypedFloatingConversion(Sh4ShilOpcode op)
    {
        bool wide = op.DoublePrecision;
        bool toInteger = op.Operation == shop_cvt_f2i_t;
        J.Value safe;
        if (toInteger)
        {
            J.IrType integer = wide ? J.IrType.I64 : J.IrType.I32;
            J.Value bits = FloatingBits(op.Source1, wide);
            J.Value mask = wide ? _b.Constant(0x7FFFFFFFFFFFFFFFUL) : U(N.FloatMagnitude);
            J.Value magnitude = _b.Binary(J.IrOp.And, bits, mask, integer);
            J.Value limit = wide ? _b.Constant(0x41E0000000000000UL) : U(0x4F000000);
            safe = Binary(J.IrOp.And, OrdinaryFloatingOperand(op.Source1, wide, true),
                _b.Binary(J.IrOp.LessUnsigned, magnitude, limit, J.IrType.I32));
        }
        else
        {
            safe = Zero(And(ContextWord(Sh4ContextLayout.Fpscr), 7u << 7));
        }
        _b.BeginIf(safe);
        _b.ClearFloatingStatus();
        if (toInteger)
        {
            Write(op.Destination, _b.TruncateFloatToSignedInteger(Floating(op.Source1, wide)));
            // Le chemin existant efface les causes pour toute conversion normale vers I32.
            // Une valeur hors plage, y compris le résultat sentinelle INT_MIN, reste protégée.
            PublishFloatingStatus(U(0));
        }
        else
        {
            J.Value result = _b.SignedIntegerToFloat(Read(op.Source1), wide ? J.IrType.F64 : J.IrType.F32);
            WriteFloating(op.Destination, result, wide, normalizeNaN: false);
            PublishFloatingStatus(wide ? U(0) : _b.ReadFloatingStatus());
        }
        _b.EndIf();
        _b.BeginIf(Zero(safe));
        EmitProtectedFloating(op);
        _b.EndIf();
    }

    private bool TryEmitTypedFloating(Sh4ShilOpcode op)
    {
        if (!op.HasFpscrEffects) return false;
        if (op.Operation is shop_cvt_f2i_t or shop_cvt_i2f_n or shop_cvt_i2f_z)
        {
            EmitTypedFloatingConversion(op);
            return true;
        }
        bool compare = op.Operation is shop_fseteq or shop_fsetgt;
        bool root = op.Operation is shop_fsqrt or shop_fsrra;
        bool fused = op.Operation == shop_fmac;
        bool arithmetic = op.Operation is shop_fadd or shop_fsub or shop_fmul or shop_fdiv;
        if (fused && (!HardwareFmaAvailable || Sh4Configuration.RollbackEnabled || op.DoublePrecision))
        {
            EmitProtectedFloating(op);
            return true;
        }
        if (!(compare || root || arithmetic || fused))
        {
            EmitProtectedFloating(op);
            return true;
        }
        bool wide = op.DoublePrecision;
        J.Value safe = OrdinaryFloatingOperand(op.Source1, wide, op.Operation != shop_fsrra);
        if (!root)
            safe = Binary(J.IrOp.And, safe,
                OrdinaryFloatingOperand(op.Source2, wide, op.Operation != shop_fdiv));
        if (fused)
            safe = Binary(J.IrOp.And, safe, OrdinaryFloatingOperand(op.Source3, false, true));
        if (root)
        {
            J.Value bits = FloatingBits(op.Source1, wide);
            J.Value zero = wide ? _b.Constant(0UL) : U(0);
            safe = Binary(J.IrOp.And, safe, Zero(_b.Binary(J.IrOp.LessSigned, bits, zero, J.IrType.I32)));
        }
        if (!compare)
            safe = Binary(J.IrOp.And, safe, Zero(And(ContextWord(Sh4ContextLayout.Fpscr),
                op.Operation == shop_fsrra ? 1u << 7 : 7u << 7)));

        _b.BeginIf(safe);
        _b.ClearFloatingStatus();
        bool emitted = TryEmitFloating(op) || TryEmitSpecialFloating(op);
        if (!emitted) throw new InvalidOperationException(N.StateError);
        if (compare) PublishFloatingStatus(U(0));
        else if (op.Operation == shop_fsrra) PublishFloatingStatus(U(16));
        else PublishFloatingStatus(_b.ReadFloatingStatus());
        _b.EndIf();
        _b.BeginIf(Zero(safe));
        EmitProtectedFloating(op);
        _b.EndIf();
        return true;
    }
}
