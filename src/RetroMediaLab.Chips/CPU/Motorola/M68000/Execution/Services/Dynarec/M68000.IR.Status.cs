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
        private J.Destination CurrentDestination()
            => new(_b.Unary(J.IrOp.ZeroExtend, Pc, J.IrType.I64),
                _b.LoadState(N.ModeOffset, J.IrType.I64), _b.LoadState(N.VariantOffset, J.IrType.I64));
        private void RequireSupervisor()
        {
            Scratch(N.Temporary.Fault, Const((uint)N.Fault.Privilege));
            _b.Guard(Equal(Load(N.Supervisor), 0), CurrentDestination(), J.Exit.Fault, 0);
        }
        private J.Value ReadConditionCodes() => A.ReadConditionCodes(_b, Flags, Load(N.Extend));
        private J.Value ReadStatus()
            => Or(Or(Load(N.StateField(nameof(Cpu68000State.t1_flag))),
                ShiftLeft(Load(N.Supervisor), C.StatusSupervisorShift)),
                Or(Load(N.StateField(nameof(Cpu68000State.int_mask))), ReadConditionCodes()));
        private void WriteConditionCodes(J.Value value)
        {
            Store(N.Extend, ShiftLeft(And(value, C.CcrExtend), C.CarryShift - 4));
            Store(N.Negative, ShiftLeft(And(value, C.CcrNegative), C.SignShift - 3));
            Store(N.NotZero, Equal(And(value, C.CcrZero), 0));
            Store(N.Overflow, ShiftLeft(And(value, C.CcrOverflow), C.SignShift - 1));
            Store(N.Carry, ShiftLeft(And(value, C.CcrCarry), C.CarryShift));
        }
        private void WriteStatus(J.Value value)
        {
            Store(N.StateField(nameof(Cpu68000State.t1_flag)), And(value, C.StatusTraceMask));
            Store(N.StateField(nameof(Cpu68000State.int_mask)), And(value, C.StatusInterruptMask));
            WriteConditionCodes(value);
            Call(N.Helper.SupervisorAndCheck,
                And(ShiftRight(value, C.StatusSupervisorShift), _cpu.SFLAG_SET));
        }

        private bool TryEmitStatus()
        {
            if (_descriptor.Operation == M.Operation.Move)
            {
                switch (_descriptor.First)
                {
                    case M.Form.Frs:
                    {
                        OperandLocation destination = ResolveOperand(_descriptor.Second, C.WordBits);
                        WriteOperand(destination, ReadStatus(), C.WordBits);
                        return true;
                    }
                    case M.Form.Toc:
                        WriteConditionCodes(ReadSource(_descriptor.Second, C.WordBits));
                        return true;
                    case M.Form.Tos:
                        RequireSupervisor();
                        WriteStatus(ReadSource(_descriptor.Second, C.WordBits));
                        return true;
                    case M.Form.Tou:
                        RequireSupervisor();
                        Call(N.Helper.WriteUserStack, Read(AddressY));
                        return true;
                    case M.Form.Fru:
                    {
                        RequireSupervisor();
                        RegisterReference destination = AddressY;
                        Write(destination, CallValue(N.Helper.ReadUserStack));
                        return true;
                    }
                }
                return false;
            }
            if (_descriptor.Operation is not (M.Operation.Ori or M.Operation.Andi or M.Operation.Eori)
                || _descriptor.First is not (M.Form.Toc or M.Form.Tos))
                return false;
            J.Value before, immediate;
            bool status = _descriptor.First == M.Form.Tos;
            if (status)
            {
                RequireSupervisor();
                immediate = Immediate16();
                before = ReadStatus();
            }
            else
            {
                before = ReadConditionCodes();
                immediate = Immediate16();
            }
            J.Value result = Binary(LogicalOperation, before, immediate);
            if (status) WriteStatus(result);
            else WriteConditionCodes(result);
            return true;
        }
    }
}
