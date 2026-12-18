namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void ReverseMemoryWord(int bytes)
        {
            if (bytes == sizeof(byte))
                return;
            _emitter.SwapBytes(X86.Register.Eax);
            if (bytes == sizeof(ushort))
                _emitter.ShiftRight(X86.Register.Eax, (sizeof(uint) - sizeof(ushort)) * 8);
            else if (bytes != sizeof(uint))
                throw new ArgumentException(IrErrors.Access);
        }
        private void ReverseMemoryPair()
        {
            _emitter.SwapBytes(X86.Register.Eax);
            _emitter.SwapBytes(X86.Register.Edx);
            _emitter.Exchange(X86.Register.Eax, X86.Register.Edx);
        }
        private void ReadMemoryWord(Access access)
        {
            _emitter.LoadUnsigned(X86.Register.Ecx, 0, X86.Register.Eax, access.Bytes);
            if (access.Order == ByteOrder.Big)
                ReverseMemoryWord(access.Bytes);
            if (access.SignExtend)
            {
                byte shift = checked((byte)((sizeof(uint) - access.Bytes) * 8));
                _emitter.ShiftLeft(X86.Register.Eax, shift);
                _emitter.ShiftRight(X86.Register.Eax, shift, arithmetic: true);
            }
        }
        private void ReadMemoryPair(Access access)
        {
            _emitter.Load(X86.Register.Ecx, 0, X86.Register.Eax);
            _emitter.Load(X86.Register.Ecx, sizeof(uint), X86.Register.Edx);
            if (access.Order == ByteOrder.Big)
                ReverseMemoryPair();
        }
        private void EmitFastRead(Access access, Location result)
        {
            if (!result.IsVector)
            {
                if (result.Type == IrType.I64)
                {
                    ReadMemoryPair(access);
                    WritePair(result);
                }
                else
                {
                    ReadMemoryWord(access);
                    WriteWord(result, X86.Register.Eax);
                }
                return;
            }
            if (access.Order == ByteOrder.Little)
            {
                int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
                LoadVector(result.Type, X86.Register.Ecx, 0, destination);
                WriteVector(result, destination);
            }
            else if (result.Type == IrType.F32)
            {
                ReadMemoryWord(access);
                _emitter.MoveGeneralToScalar(X86.Register.Eax, VectorScratch);
                WriteVector(result, VectorScratch);
            }
            else if (result.Type == IrType.F64)
            {
                ReadMemoryPair(access);
                _emitter.Store(X86.Register.Eax, Context, FrameOffsets.Result);
                _emitter.Store(X86.Register.Edx, Context, FrameOffsets.Result + sizeof(uint));
                LoadVector(IrType.F64, Context, FrameOffsets.Result, VectorScratch);
                WriteVector(result, VectorScratch);
            }
            else
            {
                for (int word = 0; word < AllocationConstants.SlotBytes / sizeof(uint); word++)
                {
                    _emitter.Load(X86.Register.Ecx, word * sizeof(uint), X86.Register.Eax);
                    _emitter.SwapBytes(X86.Register.Eax);
                    _emitter.Store(X86.Register.Eax, Context,
                        FrameOffsets.Result + AllocationConstants.SlotBytes - (word + 1) * sizeof(uint));
                }
                LoadVector(IrType.V128, Context, FrameOffsets.Result, VectorScratch);
                WriteVector(result, VectorScratch);
            }
        }
        private void EmitFastWrite(Access access, Location value)
        {
            if (value.IsVector && access.Order == ByteOrder.Little)
            {
                int vector = ReadVector(value, VectorScratch);
                StoreVector(value.Type, vector, X86.Register.Ecx, 0);
                return;
            }
            if (value.Type == IrType.V128)
            {
                int vector = ReadVector(value, VectorScratch);
                StoreVector(IrType.V128, vector, Context, FrameOffsets.Result);
                for (int word = 0; word < AllocationConstants.SlotBytes / sizeof(uint); word++)
                {
                    _emitter.Load(Context,
                        FrameOffsets.Result + AllocationConstants.SlotBytes - (word + 1) * sizeof(uint), X86.Register.Eax);
                    _emitter.SwapBytes(X86.Register.Eax);
                    _emitter.Store(X86.Register.Eax, X86.Register.Ecx, word * sizeof(uint));
                }
                return;
            }
            if (value.Type is IrType.I64 or IrType.F64)
            {
                if (value.IsVector)
                {
                    int vector = ReadVector(value, VectorScratch);
                    StoreVector(IrType.F64, vector, Context, FrameOffsets.Result);
                    _emitter.Load(Context, FrameOffsets.Result, X86.Register.Eax);
                    _emitter.Load(Context, FrameOffsets.Result + sizeof(uint), X86.Register.Edx);
                }
                else
                    ReadPair(value);
                if (access.Order == ByteOrder.Big)
                    ReverseMemoryPair();
                _emitter.Store(X86.Register.Eax, X86.Register.Ecx, 0);
                _emitter.Store(X86.Register.Edx, X86.Register.Ecx, sizeof(uint));
                return;
            }
            if (value.IsVector)
                _emitter.MoveScalarToGeneral(ReadVector(value, VectorScratch), X86.Register.Eax);
            else
            {
                X86.Register source = ReadWord(value, high: false, X86.Register.Eax);
                if (source != X86.Register.Eax) _emitter.Move(source, X86.Register.Eax);
            }
            if (access.Order == ByteOrder.Big)
                ReverseMemoryWord(access.Bytes);
            _emitter.StoreSized(X86.Register.Eax, X86.Register.Ecx, 0, access.Bytes);
        }
    }
}
