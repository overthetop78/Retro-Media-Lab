namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitGuard(Instruction node, InstructionAllocation allocation)
        {
            Location condition = allocation.Inputs[0];
            X86.Register value = ReadWord(condition, high: false, X86.Register.Eax);
            _emitter.Test(value, value);
            var continueBlock = _emitter.CreateLabel();
            _emitter.Jump(continueBlock, X86.Condition.Zero);
            StoreKeyValue(FrameOffsets.Pc, allocation.Inputs[IrConstants.GuardKeyFirstOperand]);
            StoreKeyValue(FrameOffsets.Mode, allocation.Inputs[IrConstants.GuardKeyFirstOperand + 1]);
            StoreKeyValue(FrameOffsets.Variant, allocation.Inputs[IrConstants.GuardVariantOperand]);
            EmitCharge(checked((uint)node.Immediate));
            StoreReason((Exit)checked((uint)node.High));
            EmitReturn();
            _emitter.Mark(continueBlock);
        }
    }
}
