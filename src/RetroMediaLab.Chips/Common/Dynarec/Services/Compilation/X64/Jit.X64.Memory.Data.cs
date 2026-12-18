namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private static X64.Width MemoryWidth(int bytes) => bytes switch
        {
            sizeof(byte) => X64.Width.Byte,
            sizeof(ushort) => X64.Width.Word,
            sizeof(uint) => X64.Width.Dword,
            sizeof(ulong) => X64.Width.Qword,
            _ => throw new ArgumentException(IrErrors.Access)
        };

        private void EmitFastRead(Access access, Location result)
        {
            if (Integer(result.Type))
            {
                ReadMemoryInteger(access);
                WriteGeneral(result, X64.Register.Rax);
            }
            else if (access.Order == ByteOrder.Little)
            {
                LoadVector(result.Type, AddressScratch, 0, VectorScratch);
                WriteVector(result, VectorScratch);
            }
            else if (result.Type == IrType.V128)
            {
                _emitter.Load(AddressScratch, 0, X64.Register.Rax, X64.Width.Qword);
                _emitter.Load(AddressScratch, sizeof(ulong), X64.Register.Rcx, X64.Width.Qword);
                _emitter.SwapBytes(X64.Register.Rax, X64.Width.Qword);
                _emitter.SwapBytes(X64.Register.Rcx, X64.Width.Qword);
                _emitter.Store(X64.Register.Rcx, Context, FrameOffsets.Result, X64.Width.Qword);
                _emitter.Store(X64.Register.Rax, Context,
                    checked(FrameOffsets.Result + sizeof(ulong)), X64.Width.Qword);
                _emitter.LoadVector128(Context, FrameOffsets.Result, VectorScratch);
                WriteVector(result, VectorScratch);
            }
            else
            {
                ReadMemoryInteger(access);
                _emitter.MoveGeneralToScalar(X64.Register.Rax, VectorScratch, MemoryWidth(access.Bytes));
                WriteVector(result, VectorScratch);
            }
        }

        private void ReadMemoryInteger(Access access)
        {
            X64.Width width = MemoryWidth(access.Bytes);
            if (access.Bytes < sizeof(uint))
                _emitter.LoadExtend(AddressScratch, 0, X64.Register.Rax, width, X64.Width.Dword, signed: false);
            else
                _emitter.Load(AddressScratch, 0, X64.Register.Rax, width);
            if (access.Order == ByteOrder.Big)
                SwapMemoryInteger(access.Bytes);
            if (access.SignExtend)
                _emitter.MoveExtend(X64.Register.Rax, X64.Register.Rax,
                    width, X64.Width.Dword, signed: true);
        }

        private void SwapMemoryInteger(int bytes)
        {
            if (bytes == sizeof(ushort))
                _emitter.SwapWordBytes(X64.Register.Rax);
            else if (bytes >= sizeof(uint))
                _emitter.SwapBytes(X64.Register.Rax, MemoryWidth(bytes));
        }

        private void EmitFastWrite(Access access, Location value, int preparedVector)
        {
            if (Integer(value.Type))
            {
                X64.Register source = ReadGeneral(value, X64.Register.Rax);
                if (access.Order == ByteOrder.Big && access.Bytes > sizeof(byte))
                {
                    if (source != X64.Register.Rax)
                        _emitter.Move(source, X64.Register.Rax, Width(value.Type));
                    SwapMemoryInteger(access.Bytes);
                    source = X64.Register.Rax;
                }
                _emitter.Store(source, AddressScratch, 0, MemoryWidth(access.Bytes));
                return;
            }
            if (access.Order == ByteOrder.Little)
            {
                StoreVector(value.Type, preparedVector, AddressScratch, 0);
                return;
            }
            if (value.Type != IrType.V128)
            {
                _emitter.MoveScalarToGeneral(preparedVector, X64.Register.Rax, MemoryWidth(access.Bytes));
                SwapMemoryInteger(access.Bytes);
                _emitter.Store(X64.Register.Rax, AddressScratch, 0, MemoryWidth(access.Bytes));
                return;
            }

            _emitter.StoreVector128(preparedVector, Context, FrameOffsets.Result);
            _emitter.Load(Context, FrameOffsets.Result, X64.Register.Rax, X64.Width.Qword);
            _emitter.Load(Context, checked(FrameOffsets.Result + sizeof(ulong)),
                X64.Register.Rcx, X64.Width.Qword);
            _emitter.SwapBytes(X64.Register.Rax, X64.Width.Qword);
            _emitter.SwapBytes(X64.Register.Rcx, X64.Width.Qword);
            _emitter.Store(X64.Register.Rcx, AddressScratch, 0, X64.Width.Qword);
            _emitter.Store(X64.Register.Rax, AddressScratch, sizeof(ulong), X64.Width.Qword);
        }
    }
}
