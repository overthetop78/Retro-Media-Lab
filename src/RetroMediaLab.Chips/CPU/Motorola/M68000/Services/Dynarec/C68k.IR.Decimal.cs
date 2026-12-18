using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitNegateDecimal()
        {
            if ((_tag & N.OperandFormMask) != N.NegateDecimalTag) return false;
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, C.ByteBits);
            if (destination.IsMemory) PreIo();
            J.Value source = ReadOperand(destination, C.ByteBits);
            J.Value raw = Sub(Sub(U(N.DecimalNegation), source), And(Shr(Load(N.Word.Extend), ExtendShift), 1));
            J.Value adjusted = _b.Choose(Equal(And(raw, N.DecimalLowMask), N.DecimalLowOverflow),
                Add(And(raw, N.DecimalHighMask), U(N.DecimalHighStep)), raw);
            J.Value result = And(adjusted, C.ByteMask);
            J.Value changed = B(J.IrOp.LessUnsigned, U(0), Xor(raw, U(N.DecimalNegation)));
            _b.BeginIf(changed);
            WriteOperand(destination, result, C.ByteBits);
            Store(N.Word.NotZero, Or(Load(N.Word.NotZero), result));
            Store(N.Word.Extend, U(C.CarryFlag));
            Store(N.Word.Carry, U(C.CarryFlag));
            _b.EndIf();
            _b.BeginIf(Equal(changed, 0));
            Store(N.Word.Extend, U(0));
            Store(N.Word.Carry, U(0));
            _b.EndIf();
            Store(N.Word.Negative, _b.Choose(changed, result, raw));
            if (destination.IsMemory) PostIo();
            Ret();
            return true;
        }
        private bool TryEmitDecimalPair()
        {
            ushort form = (ushort)(_tag & N.DecimalPairMask);
            if (form is not (N.AddDecimalTag or N.SubtractDecimalTag)) return false;
            bool subtract = form == N.SubtractDecimalTag;
            bool memory = SourceMode == 1;
            J.Value source;
            J.Value destination;
            OperandLocation target = default;
            if (memory)
            {
                OperandLocation first = ResolveOperand(4, SourceRegister, C.ByteBits);
                PreIo();
                source = ReadOperand(first, C.ByteBits);
                target = ResolveOperand(4, RegisterX, C.ByteBits);
                destination = ReadOperand(target, C.ByteBits);
            }
            else
            {
                source = ReadRegister(false, SourceRegister, C.ByteBits);
                destination = ReadRegister(false, RegisterX, C.ByteBits);
            }
            J.Value extend = And(Shr(Load(N.Word.Extend), ExtendShift), 1);
            J.Value low = subtract
                ? Sub(Sub(And(destination, N.DecimalLowMask), And(source, N.DecimalLowMask)), extend)
                : Add(Add(And(destination, N.DecimalLowMask), And(source, N.DecimalLowMask)), extend);
            J.Value lowAdjusted = _b.Choose(B(J.IrOp.LessUnsigned, U(N.DecimalDigitMaximum), low),
                subtract ? Sub(low, U(N.DecimalAdjustment)) : Add(low, U(N.DecimalAdjustment)), low);
            J.Value high = subtract
                ? Sub(And(destination, N.DecimalHighMask), And(source, N.DecimalHighMask))
                : Add(And(destination, N.DecimalHighMask), And(source, N.DecimalHighMask));
            J.Value total = Add(lowAdjusted, high);
            J.Value carry = B(J.IrOp.LessUnsigned, U(N.DecimalMaximum), total);
            J.Value result = _b.Choose(carry,
                subtract ? Add(total, U(N.DecimalHighAdjustment)) : Sub(total, U(N.DecimalHighAdjustment)), total);
            J.Value carryRaw = _b.Choose(carry, U(C.CarryFlag), U(0));
            Store(N.Word.Extend, carryRaw);
            Store(N.Word.Carry, carryRaw);
            Store(N.Word.NotZero, Or(Load(N.Word.NotZero), And(result, C.ByteMask)));
            Store(N.Word.Negative, result);
            if (memory)
            {
                WriteOperand(target, result, C.ByteBits);
                PostIo();
            }
            else WriteRegisterSized(false, RegisterX, result, C.ByteBits);
            Ret();
            return true;
        }
    }
}
