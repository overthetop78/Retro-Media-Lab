namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitMemory(Instruction node, InstructionAllocation allocation)
        {
            Access access = _block.Accesses[node.Auxiliary];
            bool write = node.Op == IrOp.WriteMemory;
            var slow = _emitter.CreateLabel();
            var done = _emitter.CreateLabel();
            if (_identity.Options.FastMemory)
            {
                int preparedVector = write
                    ? PrepareMemoryWrite(access, allocation.Inputs[1])
                    : AllocationConstants.NoRegister;
                EmitMemoryLookup(access, allocation.Inputs[0], write, slow);
                if (write)
                    EmitFastWrite(access, allocation.Inputs[1], preparedVector);
                else
                    EmitFastRead(access, allocation.Result);
                _emitter.Jump(done);
            }
            _emitter.Mark(slow);
            EmitArguments(allocation.Inputs);
            StoreFrame32(FrameOffsets.AccessId, checked((uint)node.Auxiliary));
            EmitNativeCallback(write ? CallbackSlots.WriteMemory : CallbackSlots.ReadMemory,
                allocation.AcrossCall, checked((uint)node.Immediate));
            if (!write)
                EmitCallbackValue(allocation.Result);
            _emitter.Mark(done);
        }
    }
}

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

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitMemoryLookup(Access access, Location address, bool write, Arm64.Emitter.Label slow)
        {
            if (_canRequestDeferred)
            {
                LoadGeneral(Context, FrameOffsets.Pending, Arm64.Register.X1, sizeof(uint));
                Mask(Arm64.Register.X1, (uint)PendingExit.Deadline, Arm64.Register.X1);
                BranchZero(Arm64.Register.X1, slow, zero: false);
            }
            MemoryLayout layout = FindMemoryLayout(access.Space, out int spaceIndex);
            Arm64.Register guest = ReadGeneral(address, Arm64.Register.X0);
            if (guest != Arm64.Register.X0)
                _emitter.Move(guest, Arm64.Register.X0);
            if (layout.AddressBits < MemoryConstants.AddressBits)
            {
                _emitter.ShiftRight(Arm64.Register.X0, layout.AddressBits, Arm64.Register.X1);
                BranchZero(Arm64.Register.X1, slow, zero: false);
            }
            if (access.Alignment > 1)
            {
                Mask(Arm64.Register.X0, checked((ulong)access.Alignment - 1), Arm64.Register.X1);
                BranchZero(Arm64.Register.X1, slow, zero: false);
            }
            Mask(Arm64.Register.X0, layout.PageMask, Arm64.Register.X2);
            _emitter.MoveImmediate(checked(layout.PageBytes - (ulong)access.Bytes), Arm64.Register.X3);
            _emitter.Compare(Arm64.Register.X2, Arm64.Register.X3);
            _emitter.Jump(slow, Arm64.Condition.Higher);
            LoadGeneral(Context, FrameOffsets.MemorySpaces, StateScratch, IntPtr.Size);
            LoadGeneral(StateScratch, checked(spaceIndex * IntPtr.Size), AddressScratch, IntPtr.Size);
            BranchZero(AddressScratch, slow, zero: true);
            if (layout.Flat)
            {
                PageIndex(layout.PageShift);
                _emitter.ShiftLeft(Arm64.Register.X1, MemoryConstants.DescriptorShift, Arm64.Register.X1);
                _emitter.Add(AddressScratch, Arm64.Register.X1, AddressScratch);
            }
            else
            {
                for (int level = layout.Levels - 1; level > 0; level--)
                {
                    PageIndex(checked(layout.PageShift + level * MemoryConstants.RadixBits));
                    Mask(Arm64.Register.X1, MemoryConstants.RadixMask, Arm64.Register.X1);
                    _emitter.ShiftLeft(Arm64.Register.X1, System.Numerics.BitOperations.Log2((uint)IntPtr.Size),
                        Arm64.Register.X1);
                    _emitter.Add(AddressScratch, Arm64.Register.X1, AddressScratch);
                    _emitter.Load(AddressScratch, 0, AddressScratch, IntPtr.Size);
                    BranchZero(AddressScratch, slow, zero: true);
                }
                PageIndex(layout.PageShift);
                Mask(Arm64.Register.X1, MemoryConstants.RadixMask, Arm64.Register.X1);
                _emitter.ShiftLeft(Arm64.Register.X1, MemoryConstants.DescriptorShift, Arm64.Register.X1);
                _emitter.Add(AddressScratch, Arm64.Register.X1, AddressScratch);
            }
            _emitter.Load(AddressScratch, MemoryConstants.FlagsOffset, Arm64.Register.X1, sizeof(uint));
            Mask(Arm64.Register.X1, (uint)(write ? PageFlags.Write : PageFlags.Read), Arm64.Register.X3);
            BranchZero(Arm64.Register.X3, slow, zero: true);
            if (write)
            {
                Mask(Arm64.Register.X1, (uint)PageFlags.Observed, Arm64.Register.X3);
                BranchZero(Arm64.Register.X3, slow, zero: false);
            }
            _emitter.Load(AddressScratch, MemoryConstants.ValidBytesOffset, Arm64.Register.X1, sizeof(uint));
            _emitter.MoveImmediate(checked((ulong)access.Bytes), Arm64.Register.X3);
            _emitter.Compare(Arm64.Register.X1, Arm64.Register.X3);
            _emitter.Jump(slow, Arm64.Condition.NoCarry);
            _emitter.Subtract(Arm64.Register.X1, Arm64.Register.X3, Arm64.Register.X1);
            _emitter.Compare(Arm64.Register.X2, Arm64.Register.X1);
            _emitter.Jump(slow, Arm64.Condition.Higher);
            _emitter.Load(AddressScratch, MemoryConstants.HostOffset, AddressScratch, IntPtr.Size);
            BranchZero(AddressScratch, slow, zero: true);
            _emitter.Add(AddressScratch, Arm64.Register.X2, AddressScratch);
        }
        private void Mask(Arm64.Register source, ulong mask, Arm64.Register destination)
        {
            // X3 is never the source of a mask operation in this backend.
            _emitter.MoveImmediate(mask, Arm64.Register.X3);
            _emitter.And(source, Arm64.Register.X3, destination);
        }
        private void BranchZero(Arm64.Register register, Arm64.Emitter.Label target, bool zero)
        {
            _emitter.Compare(register, Arm64.Register.Zero);
            _emitter.Jump(target, zero ? Arm64.Condition.Equal : Arm64.Condition.NotEqual);
        }
        private void PageIndex(int shift)
            => _emitter.ShiftRight(Arm64.Register.X0, shift, Arm64.Register.X1);
        private MemoryLayout FindMemoryLayout(ulong space, out int index)
        {
            ReadOnlySpan<MemoryLayout> layouts = _identity.MemoryLayouts;
            for (int candidate = 0; candidate < layouts.Length; candidate++)
            {
                if (layouts[candidate].Space == space)
                {
                    index = candidate;
                    return layouts[candidate];
                }
            }
            throw new ArgumentException(IrErrors.Access);
        }
    }
}
