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
        private static int ConditionCode(M.Operation operation) => operation switch
        {
            M.Operation.St or M.Operation.Dbt => 0,
            M.Operation.Sf or M.Operation.Dbf => 1,
            M.Operation.Shi or M.Operation.Bhi or M.Operation.Dbhi => 2,
            M.Operation.Sls or M.Operation.Bls or M.Operation.Dbls => 3,
            M.Operation.Scc or M.Operation.Bcc or M.Operation.Dbcc => 4,
            M.Operation.Scs or M.Operation.Bcs or M.Operation.Dbcs => 5,
            M.Operation.Sne or M.Operation.Bne or M.Operation.Dbne => 6,
            M.Operation.Seq or M.Operation.Beq or M.Operation.Dbeq => 7,
            M.Operation.Svc or M.Operation.Bvc or M.Operation.Dbvc => 8,
            M.Operation.Svs or M.Operation.Bvs or M.Operation.Dbvs => 9,
            M.Operation.Spl or M.Operation.Bpl or M.Operation.Dbpl => 10,
            M.Operation.Smi or M.Operation.Bmi or M.Operation.Dbmi => 11,
            M.Operation.Sge or M.Operation.Bge or M.Operation.Dbge => 12,
            M.Operation.Slt or M.Operation.Blt or M.Operation.Dblt => 13,
            M.Operation.Sgt or M.Operation.Bgt or M.Operation.Dbgt => 14,
            M.Operation.Sle or M.Operation.Ble or M.Operation.Dble => 15,
            _ => -1
        };
        private J.Value NotCondition(J.Value condition) => Xor(condition, Const(1));
        private J.Value SignedClocks(int value) => Const(unchecked((uint)value));

        private void EmitBranch(bool subroutine)
        {
            if (_descriptor.HandlerWidth == C.WordBits)
            {
                J.Value offset = Immediate16();
                if (subroutine) Push32(Pc);
                SetPc(Add(Sub(Pc, Const(sizeof(ushort))), A.SignExtend(_b, offset, C.WordBits)));
            }
            else
            {
                if (subroutine) Push32(Pc);
                SetPc(Add(Pc, A.SignExtend(_b, Ir, C.ByteBits)));
            }
        }
        private void EmitConditionalBranch(int condition)
        {
            J.Value taken = Condition(condition);
            if (_descriptor.HandlerWidth == C.WordBits)
            {
                J.Value offset = CallValue(N.Helper.ConditionalImmediate16, taken);
                J.Value target = Add(Sub(Pc, Const(sizeof(ushort))), A.SignExtend(_b, offset, C.WordBits));
                SetPc(_b.Choose(taken, target, Add(Pc, Const(sizeof(ushort)))));
                ChargeClocks(_b.Choose(taken, Const(0), SignedClocks(2)));
            }
            else
            {
                SetPc(_b.Choose(taken, Add(Pc, A.SignExtend(_b, Ir, C.ByteBits)), Pc));
                ChargeClocks(_b.Choose(taken, Const(0), SignedClocks(-2)));
            }
        }
        private void EmitDecrementBranch(int condition)
        {
            J.Value satisfied = Condition(condition);
            RegisterReference destination = DataY;
            J.Value before = Read(destination);
            J.Value value = And(Sub(before, Const(1)), C.WordMask);
            Write(destination, _b.Choose(satisfied, before, A.MergeRegister(_b, before, value, C.WordBits)));
            J.Value taken = Binary(J.IrOp.And, NotCondition(satisfied), NotCondition(Equal(value, C.WordMask)));
            J.Value offset = CallValue(N.Helper.ConditionalImmediate16, taken);
            J.Value target = Add(Sub(Pc, Const(sizeof(ushort))), A.SignExtend(_b, offset, C.WordBits));
            SetPc(_b.Choose(taken, target, Add(Pc, Const(sizeof(ushort)))));
            J.Value clocks = _b.Choose(taken, SignedClocks(-2), SignedClocks(2));
            ChargeClocks(_b.Choose(satisfied, Const(0), clocks));
            int poll = N.StateField(nameof(Cpu68000State.poll_detected));
            Store(poll, _b.Choose(taken, Const(0), Load(poll)));
        }
        private void EmitSetCondition(int condition)
        {
            if (_descriptor.First == M.Form.D)
            {
                J.Value satisfied = Condition(condition);
                RegisterReference destination = DataY;
                WriteSized(destination, _b.Choose(satisfied, Const(C.ByteMask), Const(0)), C.ByteBits);
                if (condition >= 2) ChargeClocks(_b.Choose(satisfied, Const(2), Const(0)));
            }
            else
            {
                OperandLocation destination = ResolveOperand(_descriptor.First, C.ByteBits);
                J.Value satisfied = Condition(condition);
                WriteOperand(destination, _b.Choose(satisfied, Const(C.ByteMask), Const(0)), C.ByteBits);
            }
        }
        private void EmitCheckBounds()
        {
            J.Value source = A.SignExtend(_b, Read(DataX), C.WordBits);
            J.Value bound = A.SignExtend(_b, ReadSource(_descriptor.First, C.WordBits), C.WordBits);
            Store(N.NotZero, And(source, C.WordMask));
            Store(N.Overflow, Const(0));
            Store(N.Carry, Const(0));
            J.Value negative = Binary(J.IrOp.LessSigned, source, Const(0));
            J.Value above = Binary(J.IrOp.LessSigned, bound, source);
            J.Value fault = Or(negative, above);
            Store(N.Negative, _b.Choose(negative, Const(C.NegativeFlag), Load(N.Negative)));
            ChargeClocks(_b.Choose(negative, Const(2), Const(0)));
            Call(N.Helper.ConditionalTrap, fault, Const(_cpu.EXCEPTION_CHK), Const(10));
        }

        private bool TryEmitControl()
        {
            M.Operation operation = _descriptor.Operation;
            if (operation == M.Operation.Bra) { EmitBranch(subroutine: false); return true; }
            if (operation == M.Operation.Bsr) { EmitBranch(subroutine: true); return true; }
            if (operation == M.Operation.Chk) { EmitCheckBounds(); return true; }
            int condition = ConditionCode(operation);
            if (condition < 0) return false;
            if (operation is M.Operation.Dbt or M.Operation.Dbf or M.Operation.Dbhi or M.Operation.Dbls
                or M.Operation.Dbcc or M.Operation.Dbcs or M.Operation.Dbne or M.Operation.Dbeq
                or M.Operation.Dbvc or M.Operation.Dbvs or M.Operation.Dbpl or M.Operation.Dbmi
                or M.Operation.Dbge or M.Operation.Dblt or M.Operation.Dbgt or M.Operation.Dble)
                EmitDecrementBranch(condition);
            else if (operation is M.Operation.St or M.Operation.Sf or M.Operation.Shi or M.Operation.Sls
                or M.Operation.Scc or M.Operation.Scs or M.Operation.Sne or M.Operation.Seq
                or M.Operation.Svc or M.Operation.Svs or M.Operation.Spl or M.Operation.Smi
                or M.Operation.Sge or M.Operation.Slt or M.Operation.Sgt or M.Operation.Sle)
                EmitSetCondition(condition);
            else EmitConditionalBranch(condition);
            return true;
        }
    }
}
