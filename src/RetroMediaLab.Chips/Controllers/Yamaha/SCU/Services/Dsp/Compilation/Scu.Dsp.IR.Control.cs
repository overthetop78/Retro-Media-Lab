using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;

public sealed partial class Scu
{
    private sealed partial class DspPortableEmitter
    {
        private void FinishInstruction()
        {
            if (_multiplyDirty)
            {
                Set(DspSlot.Multiply, And(B(J.IrOp.Multiply, Get(DspSlot.RX), Get(DspSlot.RY)), DspValueMask));
                _multiplyDirty = false;
            }
            Set(DspSlot.PC, And(Add(Get(DspSlot.PC), K(1)), byte.MaxValue));
            if (_setsJump) _possiblePending = DspPendingBranchInstructions;
            if (_possiblePending == 0) return;
            _possiblePending--;
            J.Value pending = _b.Binary(J.IrOp.Equal,
                Predicate(Equal(Get(DspSlot.Jump), uint.MaxValue)), _b.Constant(0u), J.IrType.I32);
            J.Value delayed = _b.Binary(J.IrOp.Equal,
                Predicate(Equal(Get(DspSlot.Delayed), 0)), _b.Constant(0u), J.IrType.I32);
            _b.BeginIf(pending);
            _b.BeginIf(delayed);
            Set(DspSlot.PC, And(Get(DspSlot.Jump), byte.MaxValue));
            Set(DspSlot.Jump, K(uint.MaxValue));
            _b.EndIf();
            _b.BeginIf(_b.Binary(J.IrOp.Equal, delayed, _b.Constant(0u), J.IrType.I32));
            Set(DspSlot.Delayed, K(1));
            _b.EndIf();
            _b.EndIf();
        }

        private static int DmaKind(uint word)
        {
            if (((word >> 10) & 31) == 0) return 0;
            if (((word >> 10) & 31) == 4) return 1;
            if (((word >> 11) & 15) == 4) return 2;
            if (((word >> 10) & 31) == 12) return 3;
            if (((word >> 11) & 15) == 8) return 4;
            if (((word >> 10) & 31) == 20) return 5;
            if (((word >> 11) & 15) == 12) return 6;
            if (((word >> 10) & 31) == 28) return 7;
            return 8;
        }
    }
}
