namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X64
{
    internal partial class Emitter
    {
        // Unlike MoveImmediate(0), this always reserves the complete imm64 field.
        public int ReserveAddress(X64.Register destination)
        {
            if ((uint)destination > (uint)X64.Register.R15)
                throw new ArgumentOutOfRangeException(nameof(destination));
            Prefix(X64.Width.Qword, null, destination);
            Byte(0xb8 | ((int)destination & 7));
            int offset = Position;
            Integer(0, sizeof(ulong));
            return offset;
        }
    }
}
