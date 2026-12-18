namespace RetroMediaLab.Chips.Common.Dynarec;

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
