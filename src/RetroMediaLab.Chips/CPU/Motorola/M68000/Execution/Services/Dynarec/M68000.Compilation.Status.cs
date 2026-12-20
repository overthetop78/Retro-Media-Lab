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
        private int CurrentDestination(bool committed = true)
            => _b.AddExit(new(0, 0, 0, 0), [], committed,
            [
                new(Dynarec.LocationField.Pc, Unary(Dynarec.IrOp.ZeroExtend, Pc, Dynarec.DataType.I64)),
                new(Dynarec.LocationField.Mode, LoadWide(M68000NativeConstants.ModeOffset)),
                new(Dynarec.LocationField.Variant, LoadWide(M68000NativeConstants.VariantOffset))
            ]);
        private void RequireSupervisor()
        {
            Scratch(M68000NativeConstants.Temporary.Fault, Const((uint)M68000NativeConstants.Fault.Privilege));
            ExitWhen(Equal(Load(M68000NativeConstants.Supervisor), 0), CurrentDestination(), Dynarec.ExitReason.Service);
        }
        private Dynarec.Value ReadConditionCodes() => M68000Arithmetic.ReadConditionCodes(_b, Flags, Load(M68000NativeConstants.Extend));
        private Dynarec.Value ReadStatus()
            => Or(Or(Load(M68000NativeConstants.StateField(nameof(Cpu68000State.t1_flag))),
                ShiftLeft(Load(M68000NativeConstants.Supervisor), M68000Constants.StatusSupervisorShift)),
                Or(Load(M68000NativeConstants.StateField(nameof(Cpu68000State.int_mask))), ReadConditionCodes()));
        private void WriteConditionCodes(Dynarec.Value value)
        {
            Store(M68000NativeConstants.Extend, ShiftLeft(And(value, M68000Constants.CcrExtend), M68000Constants.CarryShift - 4));
            Store(M68000NativeConstants.Negative, ShiftLeft(And(value, M68000Constants.CcrNegative), M68000Constants.SignShift - 3));
            Store(M68000NativeConstants.NotZero, Equal(And(value, M68000Constants.CcrZero), 0));
            Store(M68000NativeConstants.Overflow, ShiftLeft(And(value, M68000Constants.CcrOverflow), M68000Constants.SignShift - 1));
            Store(M68000NativeConstants.Carry, ShiftLeft(And(value, M68000Constants.CcrCarry), M68000Constants.CarryShift));
        }
        private void WriteStatus(Dynarec.Value value)
        {
            Store(M68000NativeConstants.StateField(nameof(Cpu68000State.t1_flag)), And(value, M68000Constants.StatusTraceMask));
            Store(M68000NativeConstants.StateField(nameof(Cpu68000State.int_mask)), And(value, M68000Constants.StatusInterruptMask));
            WriteConditionCodes(value);
            Call(M68000NativeConstants.Helper.SupervisorAndCheck,
                And(ShiftRight(value, M68000Constants.StatusSupervisorShift), _cpu.SFLAG_SET));
        }

        private bool TryEmitStatus()
        {
            if (_descriptor.Operation == M68000Metadata.Operation.Move)
            {
                switch (_descriptor.First)
                {
                    case M68000Metadata.Form.Frs:
                    {
                        OperandLocation destination = ResolveOperand(_descriptor.Second, M68000Constants.WordBits);
                        WriteOperand(destination, ReadStatus(), M68000Constants.WordBits);
                        return true;
                    }
                    case M68000Metadata.Form.Toc:
                        WriteConditionCodes(ReadSource(_descriptor.Second, M68000Constants.WordBits));
                        return true;
                    case M68000Metadata.Form.Tos:
                        RequireSupervisor();
                        WriteStatus(ReadSource(_descriptor.Second, M68000Constants.WordBits));
                        return true;
                    case M68000Metadata.Form.Tou:
                        RequireSupervisor();
                        Call(M68000NativeConstants.Helper.WriteUserStack, Read(AddressY));
                        return true;
                    case M68000Metadata.Form.Fru:
                    {
                        RequireSupervisor();
                        RegisterReference destination = AddressY;
                        Write(destination, CallValue(M68000NativeConstants.Helper.ReadUserStack));
                        return true;
                    }
                }
                return false;
            }
            if (_descriptor.Operation is not (M68000Metadata.Operation.Ori or M68000Metadata.Operation.Andi or M68000Metadata.Operation.Eori)
                || _descriptor.First is not (M68000Metadata.Form.Toc or M68000Metadata.Form.Tos))
                return false;
            Dynarec.Value before, immediate;
            bool status = _descriptor.First == M68000Metadata.Form.Tos;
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
            Dynarec.Value result = Binary(LogicalOperation, before, immediate);
            if (status) WriteStatus(result);
            else WriteConditionCodes(result);
            return true;
        }
    }
}
