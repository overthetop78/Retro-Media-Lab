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
        private static int ConditionCode(M68000Metadata.Operation operation) => operation switch
        {
            M68000Metadata.Operation.St or M68000Metadata.Operation.Dbt => 0,
            M68000Metadata.Operation.Sf or M68000Metadata.Operation.Dbf => 1,
            M68000Metadata.Operation.Shi or M68000Metadata.Operation.Bhi or M68000Metadata.Operation.Dbhi => 2,
            M68000Metadata.Operation.Sls or M68000Metadata.Operation.Bls or M68000Metadata.Operation.Dbls => 3,
            M68000Metadata.Operation.Scc or M68000Metadata.Operation.Bcc or M68000Metadata.Operation.Dbcc => 4,
            M68000Metadata.Operation.Scs or M68000Metadata.Operation.Bcs or M68000Metadata.Operation.Dbcs => 5,
            M68000Metadata.Operation.Sne or M68000Metadata.Operation.Bne or M68000Metadata.Operation.Dbne => 6,
            M68000Metadata.Operation.Seq or M68000Metadata.Operation.Beq or M68000Metadata.Operation.Dbeq => 7,
            M68000Metadata.Operation.Svc or M68000Metadata.Operation.Bvc or M68000Metadata.Operation.Dbvc => 8,
            M68000Metadata.Operation.Svs or M68000Metadata.Operation.Bvs or M68000Metadata.Operation.Dbvs => 9,
            M68000Metadata.Operation.Spl or M68000Metadata.Operation.Bpl or M68000Metadata.Operation.Dbpl => 10,
            M68000Metadata.Operation.Smi or M68000Metadata.Operation.Bmi or M68000Metadata.Operation.Dbmi => 11,
            M68000Metadata.Operation.Sge or M68000Metadata.Operation.Bge or M68000Metadata.Operation.Dbge => 12,
            M68000Metadata.Operation.Slt or M68000Metadata.Operation.Blt or M68000Metadata.Operation.Dblt => 13,
            M68000Metadata.Operation.Sgt or M68000Metadata.Operation.Bgt or M68000Metadata.Operation.Dbgt => 14,
            M68000Metadata.Operation.Sle or M68000Metadata.Operation.Ble or M68000Metadata.Operation.Dble => 15,
            _ => -1
        };
        private Dynarec.Value NotCondition(Dynarec.Value condition) => Xor(condition, Const(1));
        private Dynarec.Value SignedClocks(int value) => Const(unchecked((uint)value));

        private void EmitBranch(bool subroutine)
        {
            if (_descriptor.HandlerWidth == M68000Constants.WordBits)
            {
                Dynarec.Value offset = Immediate16();
                if (subroutine) Push32(Pc);
                SetPc(Add(Sub(Pc, Const(sizeof(ushort))), M68000Arithmetic.SignExtend(_b, offset, M68000Constants.WordBits)));
            }
            else
            {
                if (subroutine) Push32(Pc);
                SetPc(Add(Pc, M68000Arithmetic.SignExtend(_b, Ir, M68000Constants.ByteBits)));
            }
        }
        private void EmitConditionalBranch(int condition)
        {
            Dynarec.Value taken = Condition(condition);
            if (_descriptor.HandlerWidth == M68000Constants.WordBits)
            {
                Dynarec.Value offset = CallValue(M68000NativeConstants.Helper.ConditionalImmediate16, taken);
                Dynarec.Value target = Add(Sub(Pc, Const(sizeof(ushort))), M68000Arithmetic.SignExtend(_b, offset, M68000Constants.WordBits));
                SetPc(Choose(taken, target, Add(Pc, Const(sizeof(ushort)))));
                ChargeClocks(Choose(taken, Const(0), SignedClocks(2)));
            }
            else
            {
                SetPc(Choose(taken, Add(Pc, M68000Arithmetic.SignExtend(_b, Ir, M68000Constants.ByteBits)), Pc));
                ChargeClocks(Choose(taken, Const(0), SignedClocks(-2)));
            }
        }
        private void EmitDecrementBranch(int condition)
        {
            Dynarec.Value satisfied = Condition(condition);
            RegisterReference destination = DataY;
            Dynarec.Value before = Read(destination);
            Dynarec.Value value = And(Sub(before, Const(1)), M68000Constants.WordMask);
            Write(destination, Choose(satisfied, before, M68000Arithmetic.MergeRegister(_b, before, value, M68000Constants.WordBits)));
            Dynarec.Value taken = Binary(Dynarec.IrOp.And, NotCondition(satisfied), NotCondition(Equal(value, M68000Constants.WordMask)));
            Dynarec.Value offset = CallValue(M68000NativeConstants.Helper.ConditionalImmediate16, taken);
            Dynarec.Value target = Add(Sub(Pc, Const(sizeof(ushort))), M68000Arithmetic.SignExtend(_b, offset, M68000Constants.WordBits));
            SetPc(Choose(taken, target, Add(Pc, Const(sizeof(ushort)))));
            Dynarec.Value clocks = Choose(taken, SignedClocks(-2), SignedClocks(2));
            ChargeClocks(Choose(satisfied, Const(0), clocks));
            int poll = M68000NativeConstants.StateField(nameof(Cpu68000State.poll_detected));
            Store(poll, Choose(taken, Const(0), Load(poll)));
        }
        private void EmitSetCondition(int condition)
        {
            if (_descriptor.First == M68000Metadata.Form.D)
            {
                Dynarec.Value satisfied = Condition(condition);
                RegisterReference destination = DataY;
                WriteSized(destination, Choose(satisfied, Const(M68000Constants.ByteMask), Const(0)), M68000Constants.ByteBits);
                if (condition >= 2) ChargeClocks(Choose(satisfied, Const(2), Const(0)));
            }
            else
            {
                OperandLocation destination = ResolveOperand(_descriptor.First, M68000Constants.ByteBits);
                Dynarec.Value satisfied = Condition(condition);
                WriteOperand(destination, Choose(satisfied, Const(M68000Constants.ByteMask), Const(0)), M68000Constants.ByteBits);
            }
        }
        private void EmitCheckBounds()
        {
            Dynarec.Value source = M68000Arithmetic.SignExtend(_b, Read(DataX), M68000Constants.WordBits);
            Dynarec.Value bound = M68000Arithmetic.SignExtend(_b, ReadSource(_descriptor.First, M68000Constants.WordBits), M68000Constants.WordBits);
            Store(M68000NativeConstants.NotZero, And(source, M68000Constants.WordMask));
            Store(M68000NativeConstants.Overflow, Const(0));
            Store(M68000NativeConstants.Carry, Const(0));
            Dynarec.Value negative = Binary(Dynarec.IrOp.LessSigned, source, Const(0));
            Dynarec.Value above = Binary(Dynarec.IrOp.LessSigned, bound, source);
            Dynarec.Value fault = Or(negative, above);
            Store(M68000NativeConstants.Negative, Choose(negative, Const(M68000Constants.NegativeFlag), Load(M68000NativeConstants.Negative)));
            ChargeClocks(Choose(negative, Const(2), Const(0)));
            Call(M68000NativeConstants.Helper.ConditionalTrap, fault, Const(_cpu.EXCEPTION_CHK), Const(10));
        }

        private bool TryEmitControl()
        {
            M68000Metadata.Operation operation = _descriptor.Operation;
            if (operation == M68000Metadata.Operation.Bra) { EmitBranch(subroutine: false); return true; }
            if (operation == M68000Metadata.Operation.Bsr) { EmitBranch(subroutine: true); return true; }
            if (operation == M68000Metadata.Operation.Chk) { EmitCheckBounds(); return true; }
            int condition = ConditionCode(operation);
            if (condition < 0) return false;
            if (operation is M68000Metadata.Operation.Dbt or M68000Metadata.Operation.Dbf or M68000Metadata.Operation.Dbhi or M68000Metadata.Operation.Dbls
                or M68000Metadata.Operation.Dbcc or M68000Metadata.Operation.Dbcs or M68000Metadata.Operation.Dbne or M68000Metadata.Operation.Dbeq
                or M68000Metadata.Operation.Dbvc or M68000Metadata.Operation.Dbvs or M68000Metadata.Operation.Dbpl or M68000Metadata.Operation.Dbmi
                or M68000Metadata.Operation.Dbge or M68000Metadata.Operation.Dblt or M68000Metadata.Operation.Dbgt or M68000Metadata.Operation.Dble)
                EmitDecrementBranch(condition);
            else if (operation is M68000Metadata.Operation.St or M68000Metadata.Operation.Sf or M68000Metadata.Operation.Shi or M68000Metadata.Operation.Sls
                or M68000Metadata.Operation.Scc or M68000Metadata.Operation.Scs or M68000Metadata.Operation.Sne or M68000Metadata.Operation.Seq
                or M68000Metadata.Operation.Svc or M68000Metadata.Operation.Svs or M68000Metadata.Operation.Spl or M68000Metadata.Operation.Smi
                or M68000Metadata.Operation.Sge or M68000Metadata.Operation.Slt or M68000Metadata.Operation.Sgt or M68000Metadata.Operation.Sle)
                EmitSetCondition(condition);
            else EmitConditionalBranch(condition);
            return true;
        }
    }
}
