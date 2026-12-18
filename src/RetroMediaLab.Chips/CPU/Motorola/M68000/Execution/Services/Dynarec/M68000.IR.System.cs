using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000JitConstants;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using M = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000InstructionMetadata;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private void Push32(J.Value value)
        {
            J.Value address = Sub(Read(StackPointer), Const(sizeof(uint)));
            Write(StackPointer, address);
            WriteMemory(address, value, C.LongBits);
        }
        private J.Value Pull(int bits)
        {
            J.Value address = Read(StackPointer);
            Write(StackPointer, Add(address, Const(checked((uint)bits / C.ByteBits))));
            return ReadMemory(address, bits);
        }
        private void Raise(N.ExceptionAction action, J.Value vector)
            => Call(N.Helper.Exception, Const((uint)action), vector);

        private void EmitLink()
        {
            RegisterReference destination = AddressY;
            Push32(Read(destination));
            Write(destination, Read(StackPointer));
            J.Value before = Read(StackPointer);
            J.Value displacement = A.SignExtend(_b, Immediate16(), C.WordBits);
            Write(StackPointer, Add(before, displacement));
        }
        private void EmitUnlink()
        {
            RegisterReference destination = AddressY;
            Write(StackPointer, Read(destination));
            Write(destination, Pull(C.LongBits));
        }
        private void EmitReturnException()
        {
            RequireSupervisor();
            J.Value status = Pull(C.WordBits);
            J.Value pc = Pull(C.LongBits);
            SetPc(pc);
            WriteStatus(status);
            Call(N.Helper.FinishRte);
        }
        private void EmitStop()
        {
            RequireSupervisor();
            J.Value status = Immediate16();
            int stopped = N.StateField(nameof(Cpu68000State.stopped));
            Store(stopped, Or(Load(stopped), Const(_cpu.STOP_LEVEL_STOP)));
            WriteStatus(status);
            Call(N.Helper.FinishStop);
        }

        private bool TryEmitSystem()
        {
            switch (_descriptor.Operation)
            {
                case M.Operation.Lea:
                {
                    RegisterReference destination = AddressX;
                    J.Value address = EffectiveAddress(_descriptor.First, C.LongBits, x: false);
                    Write(destination, address);
                    return true;
                }
                case M.Operation.Pea:
                    Push32(EffectiveAddress(_descriptor.First, C.LongBits, x: false));
                    return true;
                case M.Operation.Jmp:
                    SetPc(EffectiveAddress(_descriptor.First, C.LongBits, x: false));
                    return true;
                case M.Operation.Jsr:
                {
                    J.Value address = EffectiveAddress(_descriptor.First, C.LongBits, x: false);
                    Push32(Pc);
                    SetPc(address);
                    return true;
                }
                case M.Operation.Link: EmitLink(); return true;
                case M.Operation.Unlk: EmitUnlink(); return true;
                case M.Operation.Rts: SetPc(Pull(C.LongBits)); return true;
                case M.Operation.Rtr:
                    WriteConditionCodes(Pull(C.WordBits));
                    SetPc(Pull(C.LongBits));
                    return true;
                case M.Operation.Rte: EmitReturnException(); return true;
                case M.Operation.Stop: EmitStop(); return true;
                case M.Operation.Reset:
                    RequireSupervisor();
                    Call(N.Helper.ResetTiming);
                    return true;
                case M.Operation.Nop: return true;
                case M.Operation.Trap:
                    Raise(N.ExceptionAction.TrapN, Add(Const(_cpu.EXCEPTION_TRAP_BASE), And(Ir, 15)));
                    return true;
                case M.Operation.Trapv:
                    Call(N.Helper.ConditionalTrap, NonZero(And(Load(N.Overflow), C.OverflowFlag)),
                        Const(_cpu.EXCEPTION_TRAPV), Const(4));
                    return true;
                case M.Operation.Illegal: Raise(N.ExceptionAction.Illegal, Const(0)); return true;
                case M.Operation.LineA: Raise(N.ExceptionAction.LineA, Const(0)); return true;
                case M.Operation.LineF: Raise(N.ExceptionAction.LineF, Const(0)); return true;
                default: return false;
            }
        }
    }
}
