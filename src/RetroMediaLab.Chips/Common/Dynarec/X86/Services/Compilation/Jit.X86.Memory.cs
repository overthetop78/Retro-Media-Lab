namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitMemory(Instruction node, InstructionAllocation allocation)
        {
            Access access = _block.Accesses[node.Auxiliary];
            bool write = node.Op == IrOp.WriteMemory;
            var slow = _emitter.CreateLabel();
            var done = _emitter.CreateLabel();
            if (_identity.Options.FastMemory)
            {
                EmitMemoryLookup(access, allocation.Inputs[0], write, slow);
                if (write)
                    EmitFastWrite(access, allocation.Inputs[1]);
                else
                    EmitFastRead(access, allocation.Result);
                _emitter.Jump(done);
            }
            _emitter.Mark(slow);
            EmitArguments(allocation.Inputs);
            StoreConstantWord(Context, FrameOffsets.AccessId, checked((uint)node.Auxiliary));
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

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitMemoryLookup(Access access, Location address, bool write, X86.Emitter.Label slow)
        {
            if (_canRequestDeferred)
            {
                _emitter.Load(Context, FrameOffsets.Pending, X86.Register.Edx);
                _emitter.BinaryImmediate(X86.Arithmetic.And, (int)PendingExit.Deadline, X86.Register.Edx);
                _emitter.Jump(slow, X86.Condition.NotZero);
            }
            MemoryLayout layout = FindMemoryLayout(access.Space, out int spaceIndex);
            CheckAddressWidth(address, layout.AddressBits, slow);
            LoadAddressLow(address);
            _emitter.Move(X86.Register.Eax, X86.Register.Edx);
            if (access.Alignment > 1)
            {
                _emitter.BinaryImmediate(X86.Arithmetic.And, access.Alignment - 1, X86.Register.Edx);
                _emitter.Jump(slow, X86.Condition.NotZero);
                _emitter.Move(X86.Register.Eax, X86.Register.Edx);
            }
            _emitter.BinaryImmediate(X86.Arithmetic.And, checked((int)layout.PageMask), X86.Register.Edx);
            _emitter.BinaryImmediate(X86.Arithmetic.Compare,
                checked((int)layout.PageBytes - access.Bytes), X86.Register.Edx);
            _emitter.Jump(slow, X86.Condition.Above);
            _emitter.Load(Context, FrameOffsets.MemorySpaces, X86.Register.Ecx);
            _emitter.Load(X86.Register.Ecx, checked(spaceIndex * IntPtr.Size), X86.Register.Ecx);
            JumpIfNull(X86.Register.Ecx, slow);
            if (layout.Flat)
            {
                PageIndex(address, layout.PageShift);
                _emitter.ShiftLeft(X86.Register.Eax, MemoryConstants.DescriptorShift);
                _emitter.Binary(X86.Arithmetic.Add, X86.Register.Eax, X86.Register.Ecx);
            }
            else
            {
                for (int level = layout.Levels - 1; level > 0; level--)
                {
                    PageIndex(address, checked(layout.PageShift + level * MemoryConstants.RadixBits));
                    _emitter.BinaryImmediate(X86.Arithmetic.And, checked((int)MemoryConstants.RadixMask), X86.Register.Eax);
                    _emitter.LoadIndexed(X86.Register.Ecx, X86.Register.Eax, IntPtr.Size, 0, X86.Register.Ecx);
                    JumpIfNull(X86.Register.Ecx, slow);
                }
                PageIndex(address, layout.PageShift);
                _emitter.BinaryImmediate(X86.Arithmetic.And, checked((int)MemoryConstants.RadixMask), X86.Register.Eax);
                _emitter.ShiftLeft(X86.Register.Eax, MemoryConstants.DescriptorShift);
                _emitter.Binary(X86.Arithmetic.Add, X86.Register.Eax, X86.Register.Ecx);
            }
            _emitter.Load(X86.Register.Ecx, MemoryConstants.FlagsOffset, X86.Register.Edx);
            if (write)
            {
                _emitter.BinaryImmediate(X86.Arithmetic.And, (int)(PageFlags.Write | PageFlags.Observed), X86.Register.Edx);
                _emitter.BinaryImmediate(X86.Arithmetic.Compare, (int)PageFlags.Write, X86.Register.Edx);
                _emitter.Jump(slow, X86.Condition.NotZero);
            }
            else
            {
                _emitter.BinaryImmediate(X86.Arithmetic.And, (int)PageFlags.Read, X86.Register.Edx);
                _emitter.Jump(slow, X86.Condition.Zero);
            }
            LoadAddressLow(address);
            _emitter.BinaryImmediate(X86.Arithmetic.And, checked((int)layout.PageMask), X86.Register.Eax);
            _emitter.Load(X86.Register.Ecx, MemoryConstants.ValidBytesOffset, X86.Register.Edx);
            _emitter.BinaryImmediate(X86.Arithmetic.Subtract, access.Bytes, X86.Register.Edx);
            _emitter.Jump(slow, X86.Condition.Carry);
            _emitter.Binary(X86.Arithmetic.Compare, X86.Register.Eax, X86.Register.Edx);
            _emitter.Jump(slow, X86.Condition.Carry);
            _emitter.Load(X86.Register.Ecx, MemoryConstants.HostOffset, X86.Register.Ecx);
            JumpIfNull(X86.Register.Ecx, slow);
            _emitter.Binary(X86.Arithmetic.Add, X86.Register.Eax, X86.Register.Ecx);
        }
        private void LoadAddressLow(Location address)
        {
            X86.Register low = ReadWord(address, high: false, X86.Register.Eax);
            if (low != X86.Register.Eax) _emitter.Move(low, X86.Register.Eax);
        }
        private void LoadAddressHigh(Location address, X86.Register destination)
        {
            if (address.Type == IrType.I32)
                _emitter.MoveImmediate(0, destination);
            else
            {
                X86.Register high = ReadWord(address, high: true, destination);
                if (high != destination) _emitter.Move(high, destination);
            }
        }
        private void CheckAddressWidth(Location address, int bits, X86.Emitter.Label slow)
        {
            if (bits >= MemoryConstants.AddressBits)
                return;
            if (bits >= sizeof(uint) * 8)
            {
                LoadAddressHigh(address, X86.Register.Edx);
                int shift = bits - sizeof(uint) * 8;
                if (shift != 0) _emitter.ShiftRight(X86.Register.Edx, checked((byte)shift));
            }
            else
            {
                LoadAddressHigh(address, X86.Register.Edx);
                _emitter.Test(X86.Register.Edx, X86.Register.Edx);
                _emitter.Jump(slow, X86.Condition.NotZero);
                LoadAddressLow(address);
                _emitter.Move(X86.Register.Eax, X86.Register.Edx);
                _emitter.ShiftRight(X86.Register.Edx, checked((byte)bits));
            }
            _emitter.Test(X86.Register.Edx, X86.Register.Edx);
            _emitter.Jump(slow, X86.Condition.NotZero);
        }
        private void PageIndex(Location address, int shift)
        {
            if (shift >= sizeof(uint) * 8)
            {
                LoadAddressHigh(address, X86.Register.Eax);
                int remaining = shift - sizeof(uint) * 8;
                if (remaining != 0) _emitter.ShiftRight(X86.Register.Eax, checked((byte)remaining));
            }
            else
            {
                LoadAddressLow(address);
                if (shift != 0)
                {
                    LoadAddressHigh(address, X86.Register.Edx);
                    _emitter.DoubleShiftImmediate(X86.Register.Edx, X86.Register.Eax, checked((byte)shift), right: true);
                }
            }
        }
        private void JumpIfNull(X86.Register register, X86.Emitter.Label slow)
        {
            _emitter.Test(register, register);
            _emitter.Jump(slow, X86.Condition.Zero);
        }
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
