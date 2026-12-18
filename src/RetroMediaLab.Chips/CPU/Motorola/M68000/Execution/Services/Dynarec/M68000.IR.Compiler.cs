using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000JitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        internal J.IrBlock Compile()
        {
            if ((N.Point)(uint)(_key.Mode & byte.MaxValue) != N.Point.Execute)
                throw new InvalidOperationException(N.StateError);

            bool emitted = TryEmitTransfer()
                || TryEmitArithmetic()
                || TryEmitLogical()
                || TryEmitUnary()
                || TryEmitBits()
                || TryEmitStatus()
                || TryEmitSystem()
                || TryEmitControl()
                || TryEmitMultiplyDivide()
                || TryEmitDecimal()
                || TryEmitMultiple()
                || TryEmitMemoryShift()
                || TryEmitRegisterShift();
            if (!emitted) throw new InvalidOperationException(N.StateError);

            // Refresh the continuation key only after the actual instruction effects.
            Call(N.Helper.Finish);
            J.Destination destination = CurrentDestination();
            var terminal = new J.Terminal(J.Value.None, destination, destination,
                0, J.Exit.Stopped);
            byte[] snapshot = [(byte)_opcode, (byte)(_opcode >> 8)];
            return _b.Finish(terminal, snapshot, []);
        }
    }
}
