namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitStateLoad(int offset, Location result)
        {
            _emitter.Load(Context, FrameOffsets.State, X86.Register.Ecx);
            if (result.IsVector)
            {
                int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
                LoadVector(result.Type, X86.Register.Ecx, offset, destination);
                WriteVector(result, destination);
            }
            else if (result.Type == IrType.I64)
            {
                _emitter.Load(X86.Register.Ecx, offset, X86.Register.Eax);
                _emitter.Load(X86.Register.Ecx, checked(offset + sizeof(uint)), X86.Register.Edx);
                WritePair(result);
            }
            else
            {
                X86.Register destination = result.Kind == LocationKind.Register
                    ? (X86.Register)result.Register : X86.Register.Eax;
                _emitter.Load(X86.Register.Ecx, offset, destination);
                WriteWord(result, destination);
            }
        }
        private void EmitStateStore(int offset, Location source)
        {
            if (source.IsVector)
            {
                int value = ReadVector(source, VectorScratch);
                _emitter.Load(Context, FrameOffsets.State, X86.Register.Ecx);
                StoreVector(source.Type, value, X86.Register.Ecx, offset);
            }
            else if (source.Type == IrType.I64)
            {
                ReadPair(source);
                _emitter.Load(Context, FrameOffsets.State, X86.Register.Ecx);
                _emitter.Store(X86.Register.Eax, X86.Register.Ecx, offset);
                _emitter.Store(X86.Register.Edx, X86.Register.Ecx, checked(offset + sizeof(uint)));
            }
            else
            {
                X86.Register value = ReadWord(source, high: false, X86.Register.Eax);
                _emitter.Load(Context, FrameOffsets.State, X86.Register.Ecx);
                _emitter.Store(value, X86.Register.Ecx, offset);
            }
        }
    }
}
