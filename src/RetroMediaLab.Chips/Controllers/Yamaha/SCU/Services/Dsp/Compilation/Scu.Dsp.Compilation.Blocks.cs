using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;

public sealed partial class Scu
{
    private sealed partial class DspPortableEmitter
    {
        private int Snapshot(bool committed, uint continuation = 0)
        {
            Dynarec.Value pc = Get(DspSlot.PC);
            return _b.AddExit(new(_key.Pc, _key.Mode & ~DspPortableFetchedMode, 0, 0, continuation),
                [], committed, [new(Dynarec.LocationField.Pc, pc)]);
        }

        private void ChargeInstruction()
            => _b.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None, immediate: 1);

        private void Call(DspPortableHelper helper, ReadOnlySpan<Dynarec.Value> arguments)
        {
            int before = Snapshot(false);
            int after = Snapshot(true, helper == DspPortableHelper.EndInterrupt
                ? DspPortableEndContinuation : DspPortableFinishContinuation);
            _b.Call((int)helper, arguments, null, before, out int site);
            _b.SetCallSuccessExit(site, after);
        }

        internal Dynarec.IrRegion Compile(ReadOnlySpan<uint> program)
        {
            int length = checked((int)(_key.Mode >> DspPortableLengthShift));
            if (program.Length != DspProgramWords || _key.Pc > DspProgramAddressMask ||
                length is not (1 or DspBudgetGroupInstructions or DspCompiledBlockLength) ||
                _key.Continuation > DspPortableEndContinuation)
                throw new InvalidOperationException(DspPortableStateError);
            if (_key.Continuation != 0)
            {
                _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None,
                    immediate: 1, auxiliary: Snapshot(false, _key.Continuation));
                if (_key.Continuation == DspPortableEndContinuation)
                {
                    Dynarec.Value next = And(Add(Get(DspSlot.PC), K(1)), byte.MaxValue);
                    Set(DspSlot.Control, Or(And(Get(DspSlot.Control), ~((long)byte.MaxValue)), next));
                }
                _setsJump = true;
                FinishInstruction();
                ChargeInstruction();
                _b.Exit(Dynarec.ExitReason.Stop, Snapshot(true));
                return _b.Finish(_entry);
            }
            bool supplied = (_key.Mode & DspPortableFetchedMode) != 0;
            if (supplied && length != 1) throw new InvalidOperationException(DspPortableStateError);
            byte start = (byte)_key.Pc;
            bool stopped = false;
            for (int index = 0; index < length; index++)
            {
                byte pc = unchecked((byte)(start + index));
                uint word = index == 0 && supplied ? (uint)_key.Variant : program[pc];
                _b.AddDependency(new(DspPortableProgramSpace, (ulong)pc * sizeof(uint),
                    sizeof(uint), program[pc]));
                int before = Snapshot(false);
                _b.Effect(Dynarec.IrOp.Guard, Predicate(Equal(Get(DspSlot.PC), pc)),
                    Dynarec.Value.None, Dynarec.Value.None, immediate: (ulong)Dynarec.ExitReason.Stop, auxiliary: before);
                _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None,
                    immediate: 1, auxiliary: before);
                _increments = 0;
                _setsJump = false;
                if (word >> DspInstructionClassShift == 12)
                {
                    Call(DspPortableHelper.Dma, [C((uint)DmaKind(word)), C(word)]);
                    _multiplyDirty = true;
                    _setsJump = true;
                    FinishInstruction();
                    ChargeInstruction();
                    stopped = true;
                    break;
                }
                Alu(word);
                if (word >> DspInstructionClassShift == 15)
                {
                    Dynarec.Value control = And(Get(DspSlot.Control), ~(long)DspExecuteMask);
                    bool interrupt = (word & DspPortableLoopTargetMask) != 0;
                    if (interrupt) control = Or(control, K(DspEndMask));
                    Set(DspSlot.Control, control);
                    if (interrupt) Call(DspPortableHelper.EndInterrupt, []);
                    Dynarec.Value next = And(Add(Get(DspSlot.PC), K(1)), byte.MaxValue);
                    Set(DspSlot.Control, Or(And(Get(DspSlot.Control), ~((long)byte.MaxValue)), next));
                    _multiplyDirty = true;
                    _setsJump = true;
                    FinishInstruction();
                    ChargeInstruction();
                    stopped = true;
                    break;
                }
                Transfer(word);
                FinishInstruction();
                ChargeInstruction();
            }
            _b.Exit(stopped || length == 1 ? Dynarec.ExitReason.Stop : Dynarec.ExitReason.None, Snapshot(true));
            return _b.Finish(_entry);
        }
    }
}
