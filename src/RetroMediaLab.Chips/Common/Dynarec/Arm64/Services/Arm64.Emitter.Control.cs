namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        internal sealed class Label(Emitter owner)
        {
            internal readonly Emitter Owner = owner;
            internal int? Offset;
            internal readonly List<(int Offset, bool Conditional)> Fixups = [];
        }
        public Label CreateLabel() => new(this);
        private void Patch(int offset, int target, bool conditional)
        {
            long delta = (long)target - offset;
            int bits = conditional ? 19 : 26;
            if ((delta & 3) != 0 || delta / 4 < -(1L << (bits - 1)) || delta / 4 >= (1L << (bits - 1))) throw new ArgumentOutOfRangeException(nameof(target));
            uint instruction = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(_code.WrittenSpan.Slice(offset, 4));
            uint mask = conditional ? 0x00ffffe0u : 0x03ffffffu;
            uint immediate = (unchecked((uint)(delta / 4)) << (conditional ? 5 : 0)) & mask;
            _code.PatchUInt32(offset, (instruction & ~mask) | immediate);
        }
        public void Mark(Label label)
        {
            if (label.Owner != this || label.Offset.HasValue) throw new ArgumentException("Label has a different owner or is already bound.", nameof(label));
            foreach (var fixup in label.Fixups) Patch(fixup.Offset, Position, fixup.Conditional);
            label.Offset = Position; _unresolved -= label.Fixups.Count; label.Fixups.Clear();
        }
        private void Branch(Label label, uint opcode, bool conditional)
        {
            if (label.Owner != this) throw new ArgumentException("Label has a different owner.", nameof(label));
            int offset = Position; Word(opcode);
            if (label.Offset is { } target) Patch(offset, target, conditional);
            else { label.Fixups.Add((offset, conditional)); _unresolved++; }
        }
        public void Jump(Label label, Condition? condition = null)
        {
            if (condition is { } cc && cc > Condition.Always) throw new ArgumentOutOfRangeException(nameof(condition));
            Branch(label, condition is { } c ? 0x54000000u | (uint)c : 0x14000000u, condition.HasValue);
        }
        public void Call(Label label) => Branch(label, 0x94000000, false);
        public void CallRegister(Register target) => Word(0xd63f0000u | (BranchRegister(target) << 5));
        private static uint BranchRegister(Register target) => (uint)target < 31
                ? (uint)target : throw new ArgumentOutOfRangeException(nameof(target));
            public void JumpRegister(Register target) => Word(0xd61f0000u | (BranchRegister(target) << 5));
        public void Return() => Word(0xd65f03c0);
        public void AllocateStack(ushort bytes) => AdjustStack(bytes, subtract: true);
        public void ReleaseStack(ushort bytes) => AdjustStack(bytes, subtract: false);
        private void AdjustStack(ushort bytes, bool subtract)
        {
            if ((bytes & 15) != 0)
                throw new ArgumentException("Stack must remain 16-byte aligned.", nameof(bytes));
            uint high = (uint)bytes >> 12;
            ushort low = (ushort)(bytes & 4095);
            if (high != 0)
                Word((subtract ? 0xd14003ffu : 0x914003ffu) | (high << 10));
            if (low != 0 || high == 0)
                AddImmediate(Register.Sp, low, Register.Sp, subtract: subtract);
        }
        public void PushPair(Register first, Register second)
        {
            uint rt = Reg(first);
            uint rt2 = Reg(second);
            Word(0xa9bf03e0u | (rt2 << 10) | rt);
        }
        public void PopPair(Register first, Register second)
        {
            uint rt = Reg(first);
            uint rt2 = Reg(second);
            if (rt == rt2)
                throw new ArgumentException("Pair loads require distinct destinations.", nameof(second));
            Word(0xa8c103e0u | (rt2 << 10) | rt);
        }
    }
}
