namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitMemory(Instruction node, InstructionAllocation allocation)
        {
            Access access = _block.Accesses[node.Auxiliary];
            bool write = node.Op == IrOp.WriteMemory;
            int? directEnd = null;
            var slow = new List<int>();
            if (_identity.Options.FastMemory)
            {
                int preparedVector = AllocationConstants.NoRegister;
                if (write && !Integer(allocation.Inputs[1].Type))
                    preparedVector = ReadVector(allocation.Inputs[1], VectorScratch);
                EmitMemoryLookup(access, allocation.Inputs[0], write, slow);
                if (write)
                    EmitFastWrite(access, allocation.Inputs[1], preparedVector);
                else
                    EmitFastRead(access, allocation.Result);
                directEnd = _emitter.ReserveJump();
            }

            int slowOffset = _emitter.Position;
            foreach (int patch in slow)
                _emitter.PatchJump(patch, slowOffset);
            EmitArguments(allocation.Inputs);
            _emitter.StoreImmediate(node.Auxiliary, Context, FrameOffsets.AccessId, X64.Width.Dword);
            EmitNativeCallback(write ? CallbackSlots.WriteMemory : CallbackSlots.ReadMemory,
                allocation.AcrossCall, checked((uint)node.Immediate));
            if (!write)
                EmitCallbackValue(allocation.Result);
            if (directEnd is int end)
                _emitter.PatchJump(end, _emitter.Position);
        }
    }
}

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

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitMemoryLookup(Access access, Location address, bool write, List<int> slow)
        {
            if (_canRequestDeferred)
            {
                _emitter.TestMemoryImmediate((int)PendingExit.Deadline, Context,
                    FrameOffsets.Pending, X64.Width.Dword);
                slow.Add(_emitter.ReserveJump(X64.Condition.NotZero));
            }
            MemoryLayout layout = FindMemoryLayout(access.Space, out int spaceIndex);
            X64.Register guest = ReadGeneral(address, X64.Register.Rax);
            if (guest != X64.Register.Rax)
                _emitter.Move(guest, X64.Register.Rax, Width(address.Type));

            if (layout.AddressBits < MemoryConstants.AddressBits)
            {
                _emitter.Move(X64.Register.Rax, X64.Register.Rcx, X64.Width.Qword);
                _emitter.Shift(X64.Shift.Right, checked((byte)layout.AddressBits),
                    X64.Register.Rcx, X64.Width.Qword);
                _emitter.Test(X64.Register.Rcx, X64.Register.Rcx, X64.Width.Qword);
                slow.Add(_emitter.ReserveJump(X64.Condition.NotZero));
            }
            if (access.Alignment != 1)
            {
                _emitter.TestImmediate(access.Alignment - 1, X64.Register.Rax, X64.Width.Qword);
                slow.Add(_emitter.ReserveJump(X64.Condition.NotZero));
            }

            _emitter.Move(X64.Register.Rax, X64.Register.Rdx, X64.Width.Qword);
            _emitter.BinaryImmediate(X64.Arithmetic.And, checked((int)layout.PageMask),
                X64.Register.Rdx, X64.Width.Qword);
            _emitter.BinaryImmediate(X64.Arithmetic.Compare,
                checked((int)layout.PageBytes - access.Bytes), X64.Register.Rdx, X64.Width.Qword);
            slow.Add(_emitter.ReserveJump(X64.Condition.Above));

            _emitter.Load(Context, FrameOffsets.MemorySpaces, AddressScratch, X64.Width.Qword);
            _emitter.Load(AddressScratch, checked(spaceIndex * sizeof(ulong)),
                AddressScratch, X64.Width.Qword);
            _emitter.Test(AddressScratch, AddressScratch, X64.Width.Qword);
            slow.Add(_emitter.ReserveJump(X64.Condition.Zero));

            if (layout.Flat)
            {
                PageIndex(layout.PageShift);
                _emitter.Shift(X64.Shift.Left, MemoryConstants.DescriptorShift,
                    X64.Register.Rcx, X64.Width.Qword);
                _emitter.Binary(X64.Arithmetic.Add, X64.Register.Rcx, AddressScratch, X64.Width.Qword);
            }
            else
            {
                for (int level = layout.Levels - 1; level > 0; level--)
                {
                    PageIndex(layout.PageShift + level * MemoryConstants.RadixBits);
                    _emitter.BinaryImmediate(X64.Arithmetic.And, checked((int)MemoryConstants.RadixMask),
                        X64.Register.Rcx, X64.Width.Qword);
                    _emitter.LoadIndexed(AddressScratch, X64.Register.Rcx, MemoryConstants.X64PointerScale,
                        0, AddressScratch, X64.Width.Qword);
                    _emitter.Test(AddressScratch, AddressScratch, X64.Width.Qword);
                    slow.Add(_emitter.ReserveJump(X64.Condition.Zero));
                }
                PageIndex(layout.PageShift);
                _emitter.BinaryImmediate(X64.Arithmetic.And, checked((int)MemoryConstants.RadixMask),
                    X64.Register.Rcx, X64.Width.Qword);
                _emitter.Shift(X64.Shift.Left, MemoryConstants.DescriptorShift,
                    X64.Register.Rcx, X64.Width.Qword);
                _emitter.Binary(X64.Arithmetic.Add, X64.Register.Rcx, AddressScratch, X64.Width.Qword);
            }

            _emitter.Load(AddressScratch, MemoryConstants.FlagsOffset, X64.Register.Rcx, X64.Width.Dword);
            _emitter.TestImmediate((int)(write ? PageFlags.Write : PageFlags.Read),
                X64.Register.Rcx, X64.Width.Dword);
            slow.Add(_emitter.ReserveJump(X64.Condition.Zero));
            if (write)
            {
                _emitter.TestImmediate((int)PageFlags.Observed, X64.Register.Rcx, X64.Width.Dword);
                slow.Add(_emitter.ReserveJump(X64.Condition.NotZero));
            }
            _emitter.Load(AddressScratch, MemoryConstants.ValidBytesOffset, X64.Register.Rcx, X64.Width.Dword);
            _emitter.BinaryImmediate(X64.Arithmetic.Subtract, access.Bytes, X64.Register.Rcx, X64.Width.Dword);
            slow.Add(_emitter.ReserveJump(X64.Condition.Carry));
            _emitter.Binary(X64.Arithmetic.Compare, X64.Register.Rdx, X64.Register.Rcx, X64.Width.Qword);
            slow.Add(_emitter.ReserveJump(X64.Condition.Carry));
            _emitter.Load(AddressScratch, MemoryConstants.HostOffset, AddressScratch, X64.Width.Qword);
            _emitter.Test(AddressScratch, AddressScratch, X64.Width.Qword);
            slow.Add(_emitter.ReserveJump(X64.Condition.Zero));
            _emitter.Binary(X64.Arithmetic.Add, X64.Register.Rdx, AddressScratch, X64.Width.Qword);
        }

        private void PageIndex(int shift)
        {
            _emitter.Move(X64.Register.Rax, X64.Register.Rcx, X64.Width.Qword);
            _emitter.Shift(X64.Shift.Right, checked((byte)shift), X64.Register.Rcx, X64.Width.Qword);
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
