using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private J.Value ReadConditionCodes()
            => A.ReadConditionCodes(_b, Flags, Load(N.Word.Extend));
        private J.Value ReadStatusBits()
            => Or(Load(N.Word.Supervisor), Or(Shl(Load(N.Word.InterruptMask), C.ByteBits), ReadConditionCodes()));
        private void WriteConditionCodes(J.Value value)
        {
            // Deliberately retain the unmasked shifts of SetConditionCodes.
            Store(N.Word.Carry, Shl(value, CarryShift));
            Store(N.Word.Overflow, Shl(value, OverflowShift - 1));
            Store(N.Word.NotZero, And(Not(value), C.CcrZero));
            Store(N.Word.Negative, Shl(value, NegativeShift - 3));
            Store(N.Word.Extend, Shl(value, ExtendShift - 4));
        }
        private void WriteStatusBits(J.Value value)
        {
            WriteConditionCodes(value);
            Store(N.Word.InterruptMask, And(Shr(value, C.ByteBits), N.OperandRegisterMask));
            Store(N.Word.Supervisor, And(value, Supervisor));
        }
        private J.IrOp ImmediateStatusOperation()
            => _tag is N.OriCcr or N.OriSr ? J.IrOp.Or
                : _tag is N.AndiCcr or N.AndiSr ? J.IrOp.And : J.IrOp.Xor;

        private bool TryEmitImmediateStatus()
        {
            bool ccr = _tag is N.OriCcr or N.AndiCcr or N.EoriCcr;
            bool sr = _tag is N.OriSr or N.AndiSr or N.EoriSr;
            if (!ccr && !sr) return false;
            J.IrOp operation = ImmediateStatusOperation();
            if (ccr)
            {
                J.Value source = And(Immediate(C.ByteBits), ConditionCodeMask);
                WriteConditionCodes(B(operation, source, ReadConditionCodes()));
                Ret();
                return true;
            }

            J.Value supervisor = NonZero(Load(N.Word.Supervisor));
            _b.BeginIf(supervisor);
            J.Value immediate = And(Immediate(C.WordBits), StatusRegisterMask);
            WriteStatusBits(B(operation, immediate, ReadStatusBits()));
            if (_tag != N.OriSr) SwapToUserIfNeeded();
            _b.EndIf();
            _b.BeginIf(Equal(supervisor, 0));
            PrivilegeViolation(postBefore: false);
            _b.EndIf();
            PostIo();
            EndWithFixedDebit();
            return true;
        }

        private bool TryEmitStatusMove()
        {
            ushort operation = (ushort)(_tag & N.OperandFormMask);
            if (operation == N.MoveFromSrTag)
            {
                J.Value source = ReadStatusBits();
                OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, C.WordBits);
                if (destination.IsMemory) PreIo();
                WriteOperand(destination, source, C.WordBits);
                if (destination.IsMemory) PostIo();
                Ret();
                return true;
            }
            if (operation == N.MoveToCcrTag)
            {
                J.Value value = ReadSource(C.WordBits, out bool memory);
                WriteConditionCodes(value);
                if (memory) PostIo();
                Ret();
                return true;
            }
            if (operation != N.MoveToSrTag) return false;

            J.Value supervisor = NonZero(Load(N.Word.Supervisor));
            _b.BeginIf(supervisor);
            J.Value status = ReadSource(C.WordBits, out _);
            WriteStatusBits(status);
            SwapToUserIfNeeded();
            _b.EndIf();
            _b.BeginIf(Equal(supervisor, 0));
            bool sourceMemory = SourceMode >= 2 && !(SourceMode == 7 && SourceRegister == 4);
            PrivilegeViolation(postBefore: sourceMemory);
            _b.EndIf();
            PostIo();
            EndWithFixedDebit();
            return true;
        }
    }
}
