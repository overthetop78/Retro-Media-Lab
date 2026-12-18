namespace RetroMediaLab.Chips.Common.Dynarec;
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
