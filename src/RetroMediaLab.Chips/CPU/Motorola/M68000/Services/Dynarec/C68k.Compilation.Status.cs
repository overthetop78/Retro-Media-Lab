using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private Dynarec.Value ReadConditionCodes()
            => M68000Arithmetic.ReadConditionCodes(_b, Flags, Load(C68kConstants.Word.Extend));
        private Dynarec.Value ReadStatusBits()
            => Or(Load(C68kConstants.Word.Supervisor), Or(Shl(Load(C68kConstants.Word.InterruptMask), M68000Constants.ByteBits), ReadConditionCodes()));
        private void WriteConditionCodes(Dynarec.Value value)
        {
            // Deliberately retain the unmasked shifts of SetConditionCodes.
            Store(C68kConstants.Word.Carry, Shl(value, CarryShift));
            Store(C68kConstants.Word.Overflow, Shl(value, OverflowShift - 1));
            Store(C68kConstants.Word.NotZero, And(Not(value), M68000Constants.CcrZero));
            Store(C68kConstants.Word.Negative, Shl(value, NegativeShift - 3));
            Store(C68kConstants.Word.Extend, Shl(value, ExtendShift - 4));
        }
        private void WriteStatusBits(Dynarec.Value value)
        {
            WriteConditionCodes(value);
            Store(C68kConstants.Word.InterruptMask, And(Shr(value, M68000Constants.ByteBits), C68kConstants.OperandRegisterMask));
            Store(C68kConstants.Word.Supervisor, And(value, Supervisor));
        }
        private Dynarec.IrOp ImmediateStatusOperation()
            => _tag is C68kConstants.OriCcr or C68kConstants.OriSr ? Dynarec.IrOp.Or
                : _tag is C68kConstants.AndiCcr or C68kConstants.AndiSr ? Dynarec.IrOp.And : Dynarec.IrOp.Xor;

        private bool TryEmitImmediateStatus()
        {
            bool ccr = _tag is C68kConstants.OriCcr or C68kConstants.AndiCcr or C68kConstants.EoriCcr;
            bool sr = _tag is C68kConstants.OriSr or C68kConstants.AndiSr or C68kConstants.EoriSr;
            if (!ccr && !sr) return false;
            Dynarec.IrOp operation = ImmediateStatusOperation();
            if (ccr)
            {
                Dynarec.Value source = And(Immediate(M68000Constants.ByteBits), ConditionCodeMask);
                WriteConditionCodes(B(operation, source, ReadConditionCodes()));
                Ret();
                return true;
            }

            Dynarec.Value supervisor = NonZero(Load(C68kConstants.Word.Supervisor));
            BeginIf(supervisor);
            Dynarec.Value immediate = And(Immediate(M68000Constants.WordBits), StatusRegisterMask);
            WriteStatusBits(B(operation, immediate, ReadStatusBits()));
            if (_tag != C68kConstants.OriSr) SwapToUserIfNeeded();
            EndIf();
            BeginIf(Equal(supervisor, 0));
            PrivilegeViolation(postBefore: false);
            EndIf();
            PostIo();
            EndWithFixedDebit();
            return true;
        }

        private bool TryEmitStatusMove()
        {
            ushort operation = (ushort)(_tag & C68kConstants.OperandFormMask);
            if (operation == C68kConstants.MoveFromSrTag)
            {
                Dynarec.Value source = ReadStatusBits();
                OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, M68000Constants.WordBits);
                if (destination.IsMemory) PreIo();
                WriteOperand(destination, source, M68000Constants.WordBits);
                if (destination.IsMemory) PostIo();
                Ret();
                return true;
            }
            if (operation == C68kConstants.MoveToCcrTag)
            {
                Dynarec.Value value = ReadSource(M68000Constants.WordBits, out bool memory);
                WriteConditionCodes(value);
                if (memory) PostIo();
                Ret();
                return true;
            }
            if (operation != C68kConstants.MoveToSrTag) return false;

            Dynarec.Value supervisor = NonZero(Load(C68kConstants.Word.Supervisor));
            BeginIf(supervisor);
            Dynarec.Value status = ReadSource(M68000Constants.WordBits, out _);
            WriteStatusBits(status);
            SwapToUserIfNeeded();
            EndIf();
            BeginIf(Equal(supervisor, 0));
            bool sourceMemory = SourceMode >= 2 && !(SourceMode == 7 && SourceRegister == 4);
            PrivilegeViolation(postBefore: sourceMemory);
            EndIf();
            PostIo();
            EndWithFixedDebit();
            return true;
        }
    }
}
