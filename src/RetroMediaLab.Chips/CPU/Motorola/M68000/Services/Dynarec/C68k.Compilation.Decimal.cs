using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitNegateDecimal()
        {
            if ((_tag & C68kConstants.OperandFormMask) != C68kConstants.NegateDecimalTag) return false;
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, M68000Constants.ByteBits);
            if (destination.IsMemory) PreIo();
            Dynarec.Value source = ReadOperand(destination, M68000Constants.ByteBits);
            Dynarec.Value raw = Sub(Sub(U(C68kConstants.DecimalNegation), source), And(Shr(Load(C68kConstants.Word.Extend), ExtendShift), 1));
            Dynarec.Value adjusted = Choose(Equal(And(raw, C68kConstants.DecimalLowMask), C68kConstants.DecimalLowOverflow),
                Add(And(raw, C68kConstants.DecimalHighMask), U(C68kConstants.DecimalHighStep)), raw);
            Dynarec.Value result = And(adjusted, M68000Constants.ByteMask);
            Dynarec.Value changed = B(Dynarec.IrOp.LessUnsigned, U(0), Xor(raw, U(C68kConstants.DecimalNegation)));
            BeginIf(changed);
            WriteOperand(destination, result, M68000Constants.ByteBits);
            Store(C68kConstants.Word.NotZero, Or(Load(C68kConstants.Word.NotZero), result));
            Store(C68kConstants.Word.Extend, U(M68000Constants.CarryFlag));
            Store(C68kConstants.Word.Carry, U(M68000Constants.CarryFlag));
            EndIf();
            BeginIf(Equal(changed, 0));
            Store(C68kConstants.Word.Extend, U(0));
            Store(C68kConstants.Word.Carry, U(0));
            EndIf();
            Store(C68kConstants.Word.Negative, Choose(changed, result, raw));
            if (destination.IsMemory) PostIo();
            Ret();
            return true;
        }
        private bool TryEmitDecimalPair()
        {
            ushort form = (ushort)(_tag & C68kConstants.DecimalPairMask);
            if (form is not (C68kConstants.AddDecimalTag or C68kConstants.SubtractDecimalTag)) return false;
            bool subtract = form == C68kConstants.SubtractDecimalTag;
            bool memory = SourceMode == 1;
            Dynarec.Value source;
            Dynarec.Value destination;
            OperandLocation target = default;
            if (memory)
            {
                OperandLocation first = ResolveOperand(4, SourceRegister, M68000Constants.ByteBits);
                PreIo();
                source = ReadOperand(first, M68000Constants.ByteBits);
                target = ResolveOperand(4, RegisterX, M68000Constants.ByteBits);
                destination = ReadOperand(target, M68000Constants.ByteBits);
            }
            else
            {
                source = ReadRegister(false, SourceRegister, M68000Constants.ByteBits);
                destination = ReadRegister(false, RegisterX, M68000Constants.ByteBits);
            }
            Dynarec.Value extend = And(Shr(Load(C68kConstants.Word.Extend), ExtendShift), 1);
            Dynarec.Value low = subtract
                ? Sub(Sub(And(destination, C68kConstants.DecimalLowMask), And(source, C68kConstants.DecimalLowMask)), extend)
                : Add(Add(And(destination, C68kConstants.DecimalLowMask), And(source, C68kConstants.DecimalLowMask)), extend);
            Dynarec.Value lowAdjusted = Choose(B(Dynarec.IrOp.LessUnsigned, U(C68kConstants.DecimalDigitMaximum), low),
                subtract ? Sub(low, U(C68kConstants.DecimalAdjustment)) : Add(low, U(C68kConstants.DecimalAdjustment)), low);
            Dynarec.Value high = subtract
                ? Sub(And(destination, C68kConstants.DecimalHighMask), And(source, C68kConstants.DecimalHighMask))
                : Add(And(destination, C68kConstants.DecimalHighMask), And(source, C68kConstants.DecimalHighMask));
            Dynarec.Value total = Add(lowAdjusted, high);
            Dynarec.Value carry = B(Dynarec.IrOp.LessUnsigned, U(C68kConstants.DecimalMaximum), total);
            Dynarec.Value result = Choose(carry,
                subtract ? Add(total, U(C68kConstants.DecimalHighAdjustment)) : Sub(total, U(C68kConstants.DecimalHighAdjustment)), total);
            Dynarec.Value carryRaw = Choose(carry, U(M68000Constants.CarryFlag), U(0));
            Store(C68kConstants.Word.Extend, carryRaw);
            Store(C68kConstants.Word.Carry, carryRaw);
            Store(C68kConstants.Word.NotZero, Or(Load(C68kConstants.Word.NotZero), And(result, M68000Constants.ByteMask)));
            Store(C68kConstants.Word.Negative, result);
            if (memory)
            {
                WriteOperand(target, result, M68000Constants.ByteBits);
                PostIo();
            }
            else WriteRegisterSized(false, RegisterX, result, M68000Constants.ByteBits);
            Ret();
            return true;
        }
    }
}
