namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private const Arm64.Register MemoryValue = Arm64.Register.X4;
        private const Arm64.Register MemoryHigh = Arm64.Register.X5;

        private int PrepareMemoryWrite(Access access, Location value)
        {
            if (!value.IsVector)
            {
                Arm64.Register source = ReadGeneral(value, Arm64.Register.X0);
                _emitter.Move(source, MemoryValue, Wide(value.Type));
                if (access.Order == ByteOrder.Big)
                    ReverseMemoryValue(MemoryValue, access.Bytes);
                return AllocationConstants.NoRegister;
            }
            int vector = ReadVector(value, VectorScratch);
            if (access.Order == ByteOrder.Little)
                return vector;
            if (access.Bytes == AllocationConstants.SlotBytes)
            {
                StoreVector(vector, Context, FrameOffsets.Result, IrType.V128);
                LoadGeneral(Context, FrameOffsets.Result, MemoryValue, sizeof(ulong));
                LoadGeneral(Context, FrameOffsets.Result + sizeof(ulong), MemoryHigh, sizeof(ulong));
                _emitter.ReverseBytes(MemoryValue, MemoryValue);
                _emitter.ReverseBytes(MemoryHigh, MemoryHigh);
            }
            else
            {
                _emitter.MoveScalarToGeneral(vector, MemoryValue, access.Bytes == sizeof(ulong));
                ReverseMemoryValue(MemoryValue, access.Bytes);
            }
            return vector;
        }

        private void EmitFastWrite(Access access, Location value, int preparedVector)
        {
            if (value.IsVector && access.Order == ByteOrder.Little)
            {
                switch (value.Type)
                {
                    case IrType.F32: _emitter.StoreSingle(preparedVector, AddressScratch, 0); break;
                    case IrType.F64: _emitter.StoreDouble(preparedVector, AddressScratch, 0); break;
                    case IrType.V128: _emitter.StoreVector128(preparedVector, AddressScratch, 0); break;
                    default: throw new ArgumentException(IrErrors.Type);
                }
            }
            else if (access.Bytes == AllocationConstants.SlotBytes)
            {
                _emitter.Store(MemoryHigh, AddressScratch, 0, sizeof(ulong));
                _emitter.Store(MemoryValue, AddressScratch, sizeof(ulong), sizeof(ulong));
            }
            else
                _emitter.Store(MemoryValue, AddressScratch, 0, access.Bytes);
        }

        private void EmitFastRead(Access access, Location result)
        {
            if (!result.IsVector)
            {
                ReadMemoryInteger(access);
                WriteGeneral(result, Arm64.Register.X0);
            }
            else if (access.Order == ByteOrder.Little)
            {
                int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
                switch (result.Type)
                {
                    case IrType.F32: _emitter.LoadSingle(AddressScratch, 0, destination); break;
                    case IrType.F64: _emitter.LoadDouble(AddressScratch, 0, destination); break;
                    case IrType.V128: _emitter.LoadVector128(AddressScratch, 0, destination); break;
                    default: throw new ArgumentException(IrErrors.Type);
                }
                WriteVector(result, destination);
            }
            else if (result.Type == IrType.V128)
            {
                _emitter.Load(AddressScratch, 0, Arm64.Register.X0, sizeof(ulong));
                _emitter.Load(AddressScratch, sizeof(ulong), Arm64.Register.X1, sizeof(ulong));
                _emitter.ReverseBytes(Arm64.Register.X0, Arm64.Register.X0);
                _emitter.ReverseBytes(Arm64.Register.X1, Arm64.Register.X1);
                StoreGeneral(Arm64.Register.X1, Context, FrameOffsets.Result, sizeof(ulong));
                StoreGeneral(Arm64.Register.X0, Context, FrameOffsets.Result + sizeof(ulong), sizeof(ulong));
                LoadVector(Context, FrameOffsets.Result, VectorScratch, IrType.V128);
                WriteVector(result, VectorScratch);
            }
            else
            {
                ReadMemoryInteger(access);
                _emitter.MoveGeneralToScalar(Arm64.Register.X0, VectorScratch, access.Bytes == sizeof(ulong));
                WriteVector(result, VectorScratch);
            }
        }

        private void ReadMemoryInteger(Access access)
        {
            _emitter.Load(AddressScratch, 0, Arm64.Register.X0, access.Bytes);
            if (access.Order == ByteOrder.Big)
                ReverseMemoryValue(Arm64.Register.X0, access.Bytes);
            if (access.SignExtend)
            {
                int shift = checked((sizeof(uint) - access.Bytes) * 8);
                _emitter.ShiftLeft(Arm64.Register.X0, shift, Arm64.Register.X0, wide: false);
                _emitter.ShiftRight(Arm64.Register.X0, shift, Arm64.Register.X0,
                    wide: false, arithmetic: true);
            }
        }

        private void ReverseMemoryValue(Arm64.Register value, int bytes)
        {
            if (bytes == sizeof(byte))
                return;
            if (bytes == sizeof(ushort))
                _emitter.ReverseHalfWords(value, value);
            else if (bytes is sizeof(uint) or sizeof(ulong))
                _emitter.ReverseBytes(value, value, bytes == sizeof(ulong));
            else
                throw new ArgumentException(IrErrors.Access);
        }
    }
}
