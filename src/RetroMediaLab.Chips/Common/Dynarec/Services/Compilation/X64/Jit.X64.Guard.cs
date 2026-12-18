namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitGuard(Instruction node, InstructionAllocation allocation)
        {
            Location condition = allocation.Inputs[0];
            X64.Register value = ReadGeneral(condition, X64.Register.Rax);
            _emitter.Test(value, value, X64.Width.Dword);
            int continueBlock = _emitter.ReserveJump(X64.Condition.Zero);
            StoreKeyValue(FrameOffsets.Pc, allocation.Inputs[IrConstants.GuardKeyFirstOperand]);
            StoreKeyValue(FrameOffsets.Mode, allocation.Inputs[IrConstants.GuardKeyFirstOperand + 1]);
            StoreKeyValue(FrameOffsets.Variant, allocation.Inputs[IrConstants.GuardVariantOperand]);
            EmitCharge(checked((uint)node.Immediate));
            StoreReason((Exit)checked((uint)node.High));
            EmitReturn();
            _emitter.PatchJump(continueBlock, _emitter.Position);
        }
    }
}
