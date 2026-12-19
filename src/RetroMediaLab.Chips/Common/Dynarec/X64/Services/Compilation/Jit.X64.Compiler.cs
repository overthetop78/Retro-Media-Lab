namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private bool _compiled;

        internal Native.MachineImage Compile()
        {
            ObjectDisposedException.ThrowIf(_compiled, this);
            _compiled = true;
            EmitEntryGuard();
            for (int index = 0; index < _block.Instructions.Length; index++)
            {
                _instructionIndex = index;
                Instruction node = _block.Instructions[index];
                InstructionAllocation allocation = _plan.Instructions[index];
                EmitTransfers(allocation.Before);
                EmitInstruction(node, allocation);
            }
            if (_conditionalEnds.Count != 0)
                throw new ArgumentException(IrErrors.Definition);
            EmitTerminal();
            byte[] bytes = _emitter.ToArray();
            var unwind = new Native.UnwindDefinition(
                Native.EntryLayout.For(_identity.Target, _identity.Options.CompactEntry),
                Native.CodeShape.Body,
                bytes.Length, 0, []);
            return new Native.MachineImage(_identity.Target, bytes, 0, _fixups.ToArray(), unwind);
        }

        private void EmitInstruction(Instruction node, InstructionAllocation allocation)
        {
            Location[] values = allocation.Inputs;
            Location result = allocation.Result;
            switch (node.Op)
            {
                case IrOp.If:
                    EmitBeginIf(values[0]);
                    break;
                case IrOp.EndIf:
                    EmitEndIf();
                    break;
                case IrOp.ClearFloatingStatus:
                    EmitClearFloatingStatus();
                    break;
                case IrOp.ReadFloatingStatus:
                    EmitReadFloatingStatus(result);
                    break;
                case IrOp.FloatFusedMultiplyAdd:
                    EmitFusedMultiplyAdd(values[0], values[1], values[2], result);
                    break;
                case IrOp.SignedIntegerToFloat:
                    EmitSignedIntegerToFloat(values[0], result);
                    break;
                case IrOp.FloatToSignedIntegerInRange:
                    EmitFloatToSignedIntegerInRange(values[0], result);
                    break;
                case IrOp.CountLeadingZeros32:
                    EmitCountLeadingZeros32(values[0], result);
                    break;
                case IrOp.DivideWideWordUnsignedLow:
                    EmitDivideWideWordUnsignedLow(values[0], values[1], result);
                    break;
                case IrOp.Constant:
                    break;
                case IrOp.Copy:
                    EmitCopy(values[0], result);
                    break;
                case IrOp.LoadState:
                    EmitStateLoad(node.Offset, result);
                    break;
                case IrOp.StoreState:
                    EmitStateStore(node.Offset, values[0]);
                    break;
                case IrOp.DivideSigned32:
                case IrOp.DivideUnsigned32:
                    EmitIntegerDivision(node.Op, values[0], values[1], result);
                    break;
                case IrOp.Add:
                case IrOp.Subtract:
                case IrOp.Multiply:
                case IrOp.And:
                case IrOp.Or:
                case IrOp.Xor:
                    EmitIntegerBinary(node.Op, values[0], values[1], result);
                    break;
                case IrOp.Not:
                case IrOp.Negate:
                    EmitIntegerUnary(node.Op, values[0], result);
                    break;
                case IrOp.Equal:
                case IrOp.LessSigned:
                case IrOp.LessUnsigned:
                    EmitIntegerComparison(node.Op, values[0], values[1], result);
                    break;
                case IrOp.ShiftLeft:
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                case IrOp.RotateRight:
                    EmitIntegerShift(node.Op, values[0], values[1], result);
                    break;
                case IrOp.ZeroExtend:
                case IrOp.SignExtend:
                case IrOp.Truncate:
                    EmitIntegerConversion(node.Op, values[0], result);
                    break;
                case IrOp.Bitcast:
                    EmitBitcast(values[0], result);
                    break;
                case IrOp.Select:
                    EmitSelect(values[0], values[1], values[2], result);
                    break;
                case IrOp.FloatAdd:
                case IrOp.FloatSubtract:
                case IrOp.FloatMultiply:
                case IrOp.FloatDivide:
                case IrOp.VectorAnd:
                case IrOp.VectorOr:
                case IrOp.VectorXor:
                case IrOp.VectorAddF32:
                case IrOp.VectorMultiplyF32:
                    EmitVectorBinary(node.Op, values[0], values[1], result);
                    break;
                case IrOp.FloatSqrt:
                    EmitFloatSqrt(values[0], result);
                    break;
                case IrOp.ReadMemory:
                case IrOp.WriteMemory:
                    EmitMemory(node, allocation);
                    break;
                case IrOp.Call:
                    EmitUserCall(node, allocation);
                    break;
                case IrOp.Guard:
                    EmitGuard(node, allocation);
                    break;
                case IrOp.Checkpoint:
                    EmitCheckpoint(node);
                    break;
                default:
                    throw new ArgumentException(IrErrors.Operation);
            }
        }
    }
}
