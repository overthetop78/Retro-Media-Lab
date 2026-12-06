namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X86
{
    internal sealed partial class Emitter
    {
        internal sealed class Label(Emitter owner)
        {
            internal readonly Emitter Owner = owner;
            internal int? Offset;
            internal readonly List<int> Fixups = [];
        }
        public Label CreateLabel() => new(this);
        public void Mark(Label label)
        {
            if (label.Owner != this || label.Offset.HasValue) throw new ArgumentException("Label has a different owner or is already bound.", nameof(label));
            label.Offset = Position;
            foreach (int patch in label.Fixups) { Patch(patch, Position); _unresolved--; }
            label.Fixups.Clear();
        }
        private void Patch(int offset, int target) => _code.PatchUInt32(offset, unchecked((uint)checked(target - (offset + 4))));
        private void Relative(Label label, int opcode, Condition? condition)
        {
            if (label.Owner != this) throw new ArgumentException("Label has a different owner.", nameof(label));
            if (condition is { } cc && (uint)cc > 15) throw new ArgumentOutOfRangeException(nameof(condition));
            if (condition is { } c) { Byte(0x0f); Byte(0x80 | (int)c); } else Byte(opcode);
            int offset = Position; _code.WriteUInt32(0);
            if (label.Offset is { } target) Patch(offset, target);
            else { label.Fixups.Add(offset); _unresolved++; }
        }
        public void Jump(Label label, Condition? condition = null) => Relative(label, 0xe9, condition);
        public void Call(Label label) => Relative(label, 0xe8, null);
        public void CallRegister(Register target) { Reg(target); Byte(0xff); ModRm(2, target); }
        public void JumpRegister(Register target) { Reg(target); Byte(0xff); ModRm(4, target); }
        public void Push(Register register) => Byte(0x50 + Reg(register));
        public void Pop(Register register) => Byte(0x58 + Reg(register));
        public void AllocateStack(int bytes) { ArgumentOutOfRangeException.ThrowIfNegative(bytes); BinaryImmediate(Arithmetic.Subtract, bytes, Register.Esp); }
        public void ReleaseStack(int bytes) { ArgumentOutOfRangeException.ThrowIfNegative(bytes); BinaryImmediate(Arithmetic.Add, bytes, Register.Esp); }
        public void Return(ushort argumentBytes = 0) { Byte(argumentBytes == 0 ? 0xc3 : 0xc2); if (argumentBytes != 0) _code.WriteUInt16(argumentBytes); }
    }
}
