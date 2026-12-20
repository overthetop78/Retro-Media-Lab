using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Metadata = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000InstructionMetadata;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private void Push32(Dynarec.Value value)
        {
            Dynarec.Value address = Sub(Read(StackPointer), Const(sizeof(uint)));
            Write(StackPointer, address);
            WriteMemory(address, value, M68000Constants.LongBits);
        }
        private Dynarec.Value Pull(int bits)
        {
            Dynarec.Value address = Read(StackPointer);
            Write(StackPointer, Add(address, Const(checked((uint)bits / M68000Constants.ByteBits))));
            return ReadMemory(address, bits);
        }
        private void Raise(M68000NativeConstants.ExceptionAction action, Dynarec.Value vector)
            => Call(M68000NativeConstants.Helper.Exception, Const((uint)action), vector);

        private void EmitLink()
        {
            RegisterReference destination = AddressY;
            Push32(Read(destination));
            Write(destination, Read(StackPointer));
            Dynarec.Value before = Read(StackPointer);
            Dynarec.Value displacement = M68000Arithmetic.SignExtend(_b, Immediate16(), M68000Constants.WordBits);
            Write(StackPointer, Add(before, displacement));
        }
        private void EmitUnlink()
        {
            RegisterReference destination = AddressY;
            Write(StackPointer, Read(destination));
            Write(destination, Pull(M68000Constants.LongBits));
        }
        private void EmitReturnException()
        {
            RequireSupervisor();
            Dynarec.Value status = Pull(M68000Constants.WordBits);
            Dynarec.Value pc = Pull(M68000Constants.LongBits);
            SetPc(pc);
            WriteStatus(status);
            Call(M68000NativeConstants.Helper.FinishRte);
        }
        private void EmitStop()
        {
            RequireSupervisor();
            Dynarec.Value status = Immediate16();
            int stopped = M68000NativeConstants.StateField(nameof(Cpu68000State.stopped));
            Store(stopped, Or(Load(stopped), Const(_cpu.STOP_LEVEL_STOP)));
            WriteStatus(status);
            Call(M68000NativeConstants.Helper.FinishStop);
        }

        private bool TryEmitSystem()
        {
            switch (_descriptor.Operation)
            {
                case M68000Metadata.Operation.Lea:
                {
                    RegisterReference destination = AddressX;
                    Dynarec.Value address = EffectiveAddress(_descriptor.First, M68000Constants.LongBits, x: false);
                    Write(destination, address);
                    return true;
                }
                case M68000Metadata.Operation.Pea:
                    Push32(EffectiveAddress(_descriptor.First, M68000Constants.LongBits, x: false));
                    return true;
                case M68000Metadata.Operation.Jmp:
                    SetPc(EffectiveAddress(_descriptor.First, M68000Constants.LongBits, x: false));
                    return true;
                case M68000Metadata.Operation.Jsr:
                {
                    Dynarec.Value address = EffectiveAddress(_descriptor.First, M68000Constants.LongBits, x: false);
                    Push32(Pc);
                    SetPc(address);
                    return true;
                }
                case M68000Metadata.Operation.Link: EmitLink(); return true;
                case M68000Metadata.Operation.Unlk: EmitUnlink(); return true;
                case M68000Metadata.Operation.Rts: SetPc(Pull(M68000Constants.LongBits)); return true;
                case M68000Metadata.Operation.Rtr:
                    WriteConditionCodes(Pull(M68000Constants.WordBits));
                    SetPc(Pull(M68000Constants.LongBits));
                    return true;
                case M68000Metadata.Operation.Rte: EmitReturnException(); return true;
                case M68000Metadata.Operation.Stop: EmitStop(); return true;
                case M68000Metadata.Operation.Reset:
                    RequireSupervisor();
                    Call(M68000NativeConstants.Helper.ResetTiming);
                    return true;
                case M68000Metadata.Operation.Nop: return true;
                case M68000Metadata.Operation.Trap:
                    Raise(M68000NativeConstants.ExceptionAction.TrapN, Add(Const(_cpu.EXCEPTION_TRAP_BASE), And(Ir, 15)));
                    return true;
                case M68000Metadata.Operation.Trapv:
                    Call(M68000NativeConstants.Helper.ConditionalTrap, NonZero(And(Load(M68000NativeConstants.Overflow), M68000Constants.OverflowFlag)),
                        Const(_cpu.EXCEPTION_TRAPV), Const(4));
                    return true;
                case M68000Metadata.Operation.Illegal: Raise(M68000NativeConstants.ExceptionAction.Illegal, Const(0)); return true;
                case M68000Metadata.Operation.LineA: Raise(M68000NativeConstants.ExceptionAction.LineA, Const(0)); return true;
                case M68000Metadata.Operation.LineF: Raise(M68000NativeConstants.ExceptionAction.LineF, Const(0)); return true;
                default: return false;
            }
        }
    }
}
