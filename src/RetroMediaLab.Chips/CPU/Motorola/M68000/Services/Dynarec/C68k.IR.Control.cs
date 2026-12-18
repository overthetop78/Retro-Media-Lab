using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private void RequireControlSupervisor(bool advanceWord = false)
        {
            _b.BeginIf(Equal(Load(N.Word.Supervisor), 0));
            if (advanceWord) SetPc(Add(Pc, U(sizeof(ushort))));
            PrivilegeViolation(postBefore: false);
            PostIo();
            Ret(U(N.PrivilegedControlDebit));
            _b.EndIf();
        }

        private bool TryEmitStackControl()
        {
            int register = SourceRegister;
            switch ((ushort)(_tag & N.RegisterFormMask))
            {
                case N.LinkTag:
                    if (_tag == N.LinkSpTag)
                    {
                        SetStackPointer(Sub(StackPointer, U(sizeof(uint))));
                        PreIo();
                        WriteMemory(StackPointer, StackPointer, C.LongBits, decrementOrder: true);
                    }
                    else
                    {
                        J.Value oldFrame = ReadRegister(true, register);
                        PreIo();
                        PushLong(oldFrame);
                        WriteRegister(true, register, StackPointer);
                    }
                    // The compound assignment captures SP before FetchWord callbacks.
                    J.Value frame = StackPointer;
                    J.Value displacement = A.SignExtend(_b, Immediate(C.WordBits), C.WordBits);
                    SetStackPointer(Add(frame, displacement));
                    PostIo();
                    Ret();
                    return true;
                case N.UnlinkTag:
                    if (_tag == N.UnlinkSpTag)
                    {
                        PreIo();
                        SetStackPointer(ReadMemory(StackPointer, C.LongBits));
                    }
                    else
                    {
                        J.Value address = ReadRegister(true, register);
                        SetStackPointer(Add(address, U(sizeof(uint))));
                        PreIo();
                        WriteRegister(true, register, ReadMemory(address, C.LongBits));
                    }
                    PostIo();
                    Ret();
                    return true;
                case N.AddressToUspTag:
                    RequireControlSupervisor();
                    Store(N.Word.UserStack, ReadRegister(true, register));
                    Ret();
                    return true;
                case N.UspToAddressTag:
                    RequireControlSupervisor();
                    WriteRegister(true, register, Load(N.Word.UserStack));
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
                case N.ResetTag:
                    RequireControlSupervisor();
                    PreIo();
                    Call(N.Helper.ResetSignal);
                    PostIo();
                    Ret(U(N.ResetControlDebit));
                    return true;
                case N.NopTag:
                    Ret();
                    return true;
                case N.StopTag:
                    RequireControlSupervisor(advanceWord: true);
                    WriteStatusBits(And(Immediate(C.WordBits), StatusRegisterMask));
                    SwapToUserIfNeeded();
                    Store(N.Word.Status, Or(Load(N.Word.Status), U(Halted)));
                    Store(N.Word.ExecutionCycles, U(0));
                    EndWithFixedDebit();
                    return true;
                case N.RteTag:
                    RequireControlSupervisor();
                    PreIo();
                    WriteStatusBits(PopWord());
                    Jump(PopLong());
                    SwapToUserIfNeeded();
                    PostIo();
                    EndWithFixedDebit();
                    return true;
                case N.RtsTag:
                    PreIo();
                    Jump(PopLong());
                    PostIo();
                    Ret();
                    return true;
                case N.RtrTag:
                    PreIo();
                    WriteConditionCodes(PopWord());
                    Jump(PopLong());
                    PostIo();
                    Ret();
                    return true;
                case N.TrapVTag:
                    _b.BeginIf(NonZero(And(Load(N.Word.Overflow), C.OverflowFlag)));
                    ExceptionWithStackSelection(TrapOverflowException);
                    _b.EndIf();
                    PostIo();
                    Ret();
                    return true;
                case N.IllegalTag:
                    ExceptionWithStackSelection(IllegalInstructionException);
                    PostIo();
                    Ret();
                    return true;
            }
            if ((_tag & N.TrapMask) == N.TrapTag)
            {
                ExceptionWithStackSelection(TrapBaseException + (_opcode & N.TrapNumberMask));
                PostIo();
                Ret();
                return true;
            }
            if (_tag is N.LineATag or N.LineFTag)
            {
                SetPc(Sub(Pc, U(sizeof(ushort))));
                ExceptionWithStackSelection(_tag == N.LineATag ? LineAException : LineFException);
                PostIo();
                Ret();
                return true;
            }
            return false;
        }
    }
}
