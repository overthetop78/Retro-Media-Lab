using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X64
{
    /// <summary>
    /// Managed port of the scalar encoding helpers in BlastEm gen_x86.c,
    /// tree ec73825ece2a134beb7825a5fd6fd21a398ff12e. Owns bytes, not executable memory.
    /// Register identities are normalized to hardware numbers. Stack alignment and
    /// the Windows x64 shadow space belong to the caller of CallRegister/CallRelative.
    /// </summary>
    internal partial class Emitter
    {
        private readonly List<byte> _code = [];
        internal int StackBytes { get; set; }
        public int Position => _code.Count;
        public byte[] ToArray() => _code.ToArray();
        public void Append(ReadOnlySpan<byte> code)
        {
            int offset = _code.Count;
            _code.EnsureCapacity(checked(offset + code.Length));
            CollectionsMarshal.SetCount(_code, offset + code.Length);
            code.CopyTo(CollectionsMarshal.AsSpan(_code).Slice(offset));
        }
        private void Byte(int value) => _code.Add(unchecked((byte)value));
        private void Integer(ulong value, int bytes)
        {
            for (int i = 0; i < bytes; i++) { Byte((int)value); value >>= 8; }
        }
        private static bool High(X64.Register register) => register >= X64.Register.Ah;
        private static int Encoded(X64.Register register) => High(register) ? (int)register - 12 : (int)register;
        private static void Register(X64.Register register)
        {
            if (register > X64.Register.Bh) throw new ArgumentOutOfRangeException(nameof(register));
        }
        private void Prefix(X64.Width width, X64.Register? reg, X64.Register rm, bool memory = false,
            X64.Register? index = null)
        {
            Register(rm);
            if (reg is { } r) Register(r);
            if (index is { } i)
            {
                Register(i);
                if (High(i) || i == X64.Register.Rsp) throw new ArgumentException("Invalid address index.", nameof(index));
            }
            if (width > X64.Width.Qword) throw new ArgumentOutOfRangeException(nameof(width));
            if (memory && High(rm)) throw new ArgumentException("A byte register cannot address memory.", nameof(rm));
            if (width != X64.Width.Byte && (High(rm) || reg is { } high && High(high)))
                throw new ArgumentException("High byte registers require byte operands.");
            int rex = width == X64.Width.Qword ? 0x48 : 0x40;
            if (reg is { } field && !High(field) && (int)field >= 8) rex |= 4;
            if (!High(rm) && (int)rm >= 8) rex |= 1;
            if (index is { } extendedIndex && (int)extendedIndex >= 8) rex |= 2;
            bool lowByte = width == X64.Width.Byte &&
                (reg is >= X64.Register.Rsp and <= X64.Register.Rdi
                    || !memory && rm is >= X64.Register.Rsp and <= X64.Register.Rdi);
            if ((rex != 0x40 || lowByte) && (High(rm) || reg is { } h && High(h)))
                throw new ArgumentException("High byte registers cannot be encoded with REX.");
            if (width == X64.Width.Word) Byte(0x66);
            if (rex != 0x40 || lowByte) Byte(rex);
        }
        private static int ImmediateBytes(X64.Width width) => width switch
        {
            X64.Width.Byte => 1,
            X64.Width.Word => 2,
            _ => 4
        };
        private static int Sized(int opcode, X64.Width width) => opcode | (width == X64.Width.Byte ? 0 : 1);
    }
}
