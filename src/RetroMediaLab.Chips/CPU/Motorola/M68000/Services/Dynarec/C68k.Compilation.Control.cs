using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private void RequireControlSupervisor(bool advanceWord = false)
        {
            BeginIf(Equal(Load(C68kConstants.Word.Supervisor), 0));
            if (advanceWord) SetPc(Add(Pc, U(sizeof(ushort))));
            PrivilegeViolation(postBefore: false);
            PostIo();
            Ret(U(C68kConstants.PrivilegedControlDebit));
            EndIf();
        }

        private bool TryEmitStackControl()
        {
            int register = SourceRegister;
            switch ((ushort)(_tag & C68kConstants.RegisterFormMask))
            {
                case C68kConstants.LinkTag:
                    if (_tag == C68kConstants.LinkSpTag)
                    {
                        SetStackPointer(Sub(StackPointer, U(sizeof(uint))));
                        PreIo();
                        WriteMemory(StackPointer, StackPointer, M68000Constants.LongBits, decrementOrder: true);
                    }
                    else
                    {
                        Dynarec.Value oldFrame = ReadRegister(true, register);
                        PreIo();
                        PushLong(oldFrame);
                        WriteRegister(true, register, StackPointer);
                    }
                    // The compound assignment captures SP before FetchWord callbacks.
                    Dynarec.Value frame = StackPointer;
                    Dynarec.Value displacement = M68000Arithmetic.SignExtend(_b, Immediate(M68000Constants.WordBits), M68000Constants.WordBits);
                    SetStackPointer(Add(frame, displacement));
                    PostIo();
                    Ret();
                    return true;
                case C68kConstants.UnlinkTag:
                    if (_tag == C68kConstants.UnlinkSpTag)
                    {
                        PreIo();
                        SetStackPointer(ReadMemory(StackPointer, M68000Constants.LongBits));
                    }
                    else
                    {
                        Dynarec.Value address = ReadRegister(true, register);
                        SetStackPointer(Add(address, U(sizeof(uint))));
                        PreIo();
                        WriteRegister(true, register, ReadMemory(address, M68000Constants.LongBits));
                    }
                    PostIo();
                    Ret();
                    return true;
                case C68kConstants.AddressToUspTag:
                    RequireControlSupervisor();
                    Store(C68kConstants.Word.UserStack, ReadRegister(true, register));
                    Ret();
                    return true;
                case C68kConstants.UspToAddressTag:
                    RequireControlSupervisor();
                    WriteRegister(true, register, Load(C68kConstants.Word.UserStack));
                    Ret();
                    return true;
                default:
                    return false;
            }
        }

        private bool TryEmitSystemControl()
        {
            switch (_tag)
            {
                case C68kConstants.ResetTag:
                    RequireControlSupervisor();
                    PreIo();
                    Call(C68kConstants.Helper.ResetSignal);
                    PostIo();
                    Ret(U(C68kConstants.ResetControlDebit));
                    return true;
                case C68kConstants.NopTag:
                    Ret();
                    return true;
                case C68kConstants.StopTag:
                    RequireControlSupervisor(advanceWord: true);
                    WriteStatusBits(And(Immediate(M68000Constants.WordBits), StatusRegisterMask));
                    SwapToUserIfNeeded();
                    Store(C68kConstants.Word.Status, Or(Load(C68kConstants.Word.Status), U(Halted)));
                    Store(C68kConstants.Word.ExecutionCycles, U(0));
                    EndWithFixedDebit();
                    return true;
                case C68kConstants.RteTag:
                    RequireControlSupervisor();
                    PreIo();
                    WriteStatusBits(PopWord());
                    Jump(PopLong());
                    SwapToUserIfNeeded();
                    PostIo();
                    EndWithFixedDebit();
                    return true;
                case C68kConstants.RtsTag:
                    PreIo();
                    Jump(PopLong());
                    PostIo();
                    Ret();
                    return true;
                case C68kConstants.RtrTag:
                    PreIo();
                    WriteConditionCodes(PopWord());
                    Jump(PopLong());
                    PostIo();
                    Ret();
                    return true;
                case C68kConstants.TrapVTag:
                    BeginIf(NonZero(And(Load(C68kConstants.Word.Overflow), M68000Constants.OverflowFlag)));
                    ExceptionWithStackSelection(TrapOverflowException);
                    EndIf();
                    PostIo();
                    Ret();
                    return true;
                case C68kConstants.IllegalTag:
                    ExceptionWithStackSelection(IllegalInstructionException);
                    PostIo();
                    Ret();
                    return true;
            }
            if ((_tag & C68kConstants.TrapMask) == C68kConstants.TrapTag)
            {
                ExceptionWithStackSelection(TrapBaseException + (_opcode & C68kConstants.TrapNumberMask));
                PostIo();
                Ret();
                return true;
            }
            if (_tag is C68kConstants.LineATag or C68kConstants.LineFTag)
            {
                SetPc(Sub(Pc, U(sizeof(ushort))));
                ExceptionWithStackSelection(_tag == C68kConstants.LineATag ? LineAException : LineFException);
                PostIo();
                Ret();
                return true;
            }
            return false;
        }
    }
}
