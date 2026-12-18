namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X64
{
    internal partial class Emitter
    {
        public void SaveFloatingState(X64.Register @base, int offset)
        {
            Prefix(X64.Width.Dword, null, @base, memory: true);
            Byte(X86.InstructionEncoding.Escape);
            Byte(X86.SimdEncoding.Environment);
            Memory(Native.FloatingConstants.FxSaveExtension, @base, offset);
        }
    }
}
