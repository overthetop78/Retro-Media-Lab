namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitStateLoad(int offset, Location result)
        {
            _emitter.Load(Context, FrameOffsets.State, AddressScratch, X64.Width.Qword);
            if (Integer(result.Type))
            {
                _emitter.Load(AddressScratch, offset, X64.Register.Rax, Width(result.Type));
                WriteGeneral(result, X64.Register.Rax);
            }
            else
            {
                LoadVector(result.Type, AddressScratch, offset, VectorScratch);
                WriteVector(result, VectorScratch);
            }
        }

        private void EmitStateStore(int offset, Location source)
        {
            if (Integer(source.Type))
            {
                X64.Register value = ReadGeneral(source, X64.Register.Rax);
                _emitter.Load(Context, FrameOffsets.State, AddressScratch, X64.Width.Qword);
                _emitter.Store(value, AddressScratch, offset, Width(source.Type));
            }
            else
            {
                int value = ReadVector(source, VectorScratch);
                _emitter.Load(Context, FrameOffsets.State, AddressScratch, X64.Width.Qword);
                StoreVector(source.Type, value, AddressScratch, offset);
            }
        }
    }
}
