namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        private static uint Vector(int register) => (uint)register < 32 ? (uint)register : throw new ArgumentOutOfRangeException(nameof(register));
        private void Floating(uint opcode, int left, int right, int destination) => Word(opcode | (Vector(right) << 16) | (Vector(left) << 5) | Vector(destination));
        public void AddSingle(int left, int right, int destination) => Floating(0x1e202800, left, right, destination);
        public void SubtractSingle(int left, int right, int destination) => Floating(0x1e203800, left, right, destination);
        public void MultiplySingle(int left, int right, int destination) => Floating(0x1e200800, left, right, destination);
        public void DivideSingle(int left, int right, int destination) => Floating(0x1e201800, left, right, destination);
        public void SqrtSingle(int source, int destination) => Word(0x1e21c000u | (Vector(source) << 5) | Vector(destination));
        public void AddPackedSingle(int left, int right, int destination) => Floating(0x4e20d400, left, right, destination);
        public void MultiplyPackedSingle(int left, int right, int destination) => Floating(0x6e20dc00, left, right, destination);
        private void VectorMemory(bool load, int value, Register @base, int offset, bool packed)
        {
            int bytes = packed ? 16 : 4;
            if (offset < 0 || offset % bytes != 0 || offset / bytes > 4095) throw new ArgumentOutOfRangeException(nameof(offset));
            if (@base == Register.Zero) throw new ArgumentException("Memory base cannot be ZR.", nameof(@base));
            uint opcode = packed ? (load ? 0x3dc00000u : 0x3d800000u) : (load ? 0xbd400000u : 0xbd000000u);
            Word(opcode | ((uint)(offset / bytes) << 10) | (Reg(@base, true) << 5) | Vector(value));
        }
        public void LoadSingle(Register @base, int offset, int destination, bool packed = false) => VectorMemory(true, destination, @base, offset, packed);
        public void StoreSingle(int source, Register @base, int offset, bool packed = false) => VectorMemory(false, source, @base, offset, packed);
    }
}
