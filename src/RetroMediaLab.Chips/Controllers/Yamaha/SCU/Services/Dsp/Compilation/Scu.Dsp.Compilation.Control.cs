using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;

public sealed partial class Scu
{
    private sealed partial class DspPortableEmitter
    {
        private void FinishInstruction()
        {
            if (_multiplyDirty)
            {
                Set(DspSlot.Multiply, And(B(Dynarec.IrOp.Multiply, Get(DspSlot.RX), Get(DspSlot.RY)), DspValueMask));
                _multiplyDirty = false;
            }
            Set(DspSlot.PC, And(Add(Get(DspSlot.PC), K(1)), byte.MaxValue));
            if (_setsJump) _possiblePending = DspPendingBranchInstructions;
            if (_possiblePending == 0) return;
            _possiblePending--;
            Dynarec.Value pending = Binary(Dynarec.IrOp.Equal,
                Predicate(Equal(Get(DspSlot.Jump), uint.MaxValue)), C(0u), Dynarec.DataType.I32);
            Dynarec.Value delayed = Binary(Dynarec.IrOp.Equal,
                Predicate(Equal(Get(DspSlot.Delayed), 0)), C(0u), Dynarec.DataType.I32);
            BeginIf(pending);
            BeginIf(delayed);
            Set(DspSlot.PC, And(Get(DspSlot.Jump), byte.MaxValue));
            Set(DspSlot.Jump, K(uint.MaxValue));
            EndIf();
            BeginIf(Binary(Dynarec.IrOp.Equal, delayed, C(0u), Dynarec.DataType.I32));
            Set(DspSlot.Delayed, K(1));
            EndIf();
            EndIf();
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
