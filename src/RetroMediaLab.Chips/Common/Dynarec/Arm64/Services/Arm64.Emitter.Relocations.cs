namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Arm64
{
    internal static class AddressEncoding
    {
        internal const uint MoveZero64 = 0xd2800000u;
        internal const uint MoveKeep64 = 0xf2800000u;
        internal const uint PageAddress = 0x90000000u;
        internal const uint AddAddress = 0x91000000u;
        internal const int HalfwordShift = 21;
    }

    internal sealed partial class Emitter
    {
        public int ReserveAddress(Register destination)
        {
            if ((uint)destination > (uint)Register.X30)
                throw new ArgumentOutOfRangeException(nameof(destination));
            uint rd = Reg(destination);
            int offset = Position;
            for (int i = 0; i < Native.RelocationConstants.ArmMoveChunks; i++)
                Word((i == 0 ? AddressEncoding.MoveZero64 : AddressEncoding.MoveKeep64)
                    | ((uint)i << AddressEncoding.HalfwordShift) | rd);
            return offset;
        }

        public int ReservePageAddress(Register destination)
        {
            if ((uint)destination > (uint)Register.X30)
                throw new ArgumentOutOfRangeException(nameof(destination));
            uint rd = Reg(destination);
            int offset = Position;
            Word(AddressEncoding.PageAddress | rd);
            Word(AddressEncoding.AddAddress | (rd << 5) | rd);
            return offset;
        }
    }
}
