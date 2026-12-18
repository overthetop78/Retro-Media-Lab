namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        public void ShiftLeftVariable(Register source, Register count, Register destination, bool wide = true)
            => Three(JitEncoding.ShiftLeftVariable, source, count, destination, wide);
        public void ShiftRightVariable(Register source, Register count, Register destination, bool wide = true)
            => Three(JitEncoding.ShiftRightVariable, source, count, destination, wide);
        public void ShiftArithmeticVariable(Register source, Register count, Register destination, bool wide = true)
            => Three(JitEncoding.ShiftArithmeticVariable, source, count, destination, wide);
        public void RotateRightVariable(Register source, Register count, Register destination, bool wide = true)
            => Three(JitEncoding.RotateVariable, source, count, destination, wide);
        public void Select(Register whenTrue, Register whenFalse, Register destination,
            Condition condition, bool wide = true)
        {
            if ((uint)condition > (uint)Condition.Always)
                throw new ArgumentOutOfRangeException(nameof(condition));
            Word(JitEncoding.Select | (wide ? JitEncoding.Wide : 0) |
                (Reg(whenFalse) << JitEncoding.RightRegisterShift) |
                ((uint)condition << JitEncoding.ConditionShift) |
                (Reg(whenTrue) << JitEncoding.LeftRegisterShift) | Reg(destination));
        }
        public void SetCondition(Condition condition, Register destination)
        {
            if ((uint)condition >= (uint)Condition.Always)
                throw new ArgumentOutOfRangeException(nameof(condition));
            Word(JitEncoding.SetCondition | (((uint)condition ^ 1u) << JitEncoding.ConditionShift) |
                Reg(destination));
        }
        public void Complement(Register source, Register destination, bool wide = true)
            => Word(JitEncoding.Complement | (wide ? JitEncoding.Wide : 0) |
                (Reg(source) << JitEncoding.RightRegisterShift) | Reg(destination));
        public void ReverseBytes(Register source, Register destination, bool wide = true)
            => Word((wide ? JitEncoding.ReverseDoubleWord : JitEncoding.ReverseWord) |
                (Reg(source) << JitEncoding.LeftRegisterShift) | Reg(destination));
        public void ReverseHalfWords(Register source, Register destination)
            => Word(JitEncoding.ReverseHalfWords |
                (Reg(source) << JitEncoding.LeftRegisterShift) | Reg(destination));
    }
}
