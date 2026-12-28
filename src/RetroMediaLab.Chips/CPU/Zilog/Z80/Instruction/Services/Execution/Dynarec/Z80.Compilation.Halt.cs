using System.Numerics;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Z80InstructionCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private void RepeatHalt(byte opcode)
            {
                // The first HALT was fetched and charged normally. Only a stable, direct
                // opcode page can repeat without any intervening bus operation.
                if (!_instructionBlock || !_versionedCode || !_captureAvailable ||
                    Page != Z80InstructionCompilationConstants.Page.Base) return;
                int page = unchecked((ushort)(_captureAddress - 1)) >> Z80InstructionCompilationConstants.WindowPageShift;
                if (_translationCpu._readMap[page].Length < Z80InstructionCompilationConstants.WindowPageBytes) return;

                uint period = InstructionCost(0, opcode);
                if (period == 0) return;
                Dynarec.Value cycles = Load(Z80InstructionCompilationConstants.Word.Cycles);
                Dynarec.Value target = Load(Z80InstructionCompilationConstants.Word.Target);
                // EI inhibits the interrupt for the first HALT only.
                Dynarec.Value interrupt = Bin(Dynarec.IrOp.And,
                    NonZero(Load(Z80InstructionCompilationConstants.Word.IrqState)),
                    NonZero(Load(Z80InstructionCompilationConstants.Word.Iff1)));
                Dynarec.Value repeat = Bin(Dynarec.IrOp.And, NotBool(interrupt),
                    Bin(Dynarec.IrOp.LessUnsigned, cycles, target));
                if (period > 1)
                    repeat = Bin(Dynarec.IrOp.And, repeat, NotBool(Bin(Dynarec.IrOp.LessUnsigned,
                        Const(uint.MaxValue - (period - 1)), target)));

                BeginIf(repeat);
                Dynarec.Value remaining = Sub(Sub(target, cycles), Const(1));
                Dynarec.Value count = Add(WholePeriods(remaining, period), Const(1));
                Store(Z80InstructionCompilationConstants.Word.Cycles,
                    Add(cycles, Bin(Dynarec.IrOp.Multiply, count, Const(period))));
                Store(Z80InstructionCompilationConstants.Word.R,
                    Byte(Add(Load(Z80InstructionCompilationConstants.Word.R), count)));
#if RML_DYNAREC_COUNTERS
                IncrementCounter(Z80InstructionCompilationConstants.NativeInstructionsOffset, count);
#endif
                EndIf();
            }

            private Dynarec.Value WholePeriods(Dynarec.Value remaining, uint period)
            {
                if (period == 1) return remaining;
                if (BitOperations.IsPow2(period)) return Shr(remaining, BitOperations.TrailingZeroCount(period));

                // With a 32-bit dividend the rounded-down reciprocal underestimates
                // the quotient by at most one. The remainder makes the result exact.
                const int bits = Z80InstructionCompilationConstants.StateBits;
                ulong reciprocal = (1UL << bits) / period;
                Dynarec.Value product = _b.Emit(Dynarec.IrOp.Multiply, Dynarec.DataType.I64,
                    Unary(Dynarec.IrOp.ZeroExtend, remaining, Dynarec.DataType.I64),
                    _b.Constant(Dynarec.DataType.I64, reciprocal));
                Dynarec.Value high = _b.Emit(Dynarec.IrOp.ShiftRight, Dynarec.DataType.I64, product, Const(bits));
                Dynarec.Value quotient = Unary(Dynarec.IrOp.Truncate, high, Dynarec.DataType.I32);
                Dynarec.Value remainder = Sub(remaining, Bin(Dynarec.IrOp.Multiply, quotient, Const(period)));
                return Add(quotient, NotBool(Bin(Dynarec.IrOp.LessUnsigned, remainder, Const(period))));
            }
        }
    }
}
