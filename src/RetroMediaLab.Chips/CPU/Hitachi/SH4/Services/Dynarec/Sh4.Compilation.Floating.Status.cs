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

    private bool TryEmitTypedFloating(Sh4ShilOpcode op)
    {
        if (!op.HasFpscrEffects) return false;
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