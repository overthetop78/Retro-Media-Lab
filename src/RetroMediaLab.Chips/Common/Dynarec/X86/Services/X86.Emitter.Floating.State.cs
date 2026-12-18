namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X86
{
    internal sealed partial class Emitter
    {
        public void SaveFloatingState(Register @base, int offset)
        {
            Reg(@base);
            Byte(InstructionEncoding.Escape);
            Byte(SimdEncoding.Environment);
            Memory(Native.FloatingConstants.FxSaveExtension, @base, offset);
        }
    }
}
