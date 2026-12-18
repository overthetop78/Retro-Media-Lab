namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X86
{
    internal sealed partial class Emitter
    {
        public int ReserveAddress(Register destination)
        {
            int offset = checked(Position + sizeof(byte));
            MoveImmediate(0, destination);
            return offset;
        }
    }
}
