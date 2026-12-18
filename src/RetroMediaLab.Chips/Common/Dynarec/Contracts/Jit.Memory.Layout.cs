using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal readonly record struct MemoryLayout(
        ulong Space, int AddressBits, int PageShift, bool Flat)
    {
        internal int IndexBits => Math.Max(0, AddressBits - PageShift);
        internal int Levels => Flat ? 1 : Math.Max(1,
            (IndexBits + MemoryConstants.RadixBits - 1) / MemoryConstants.RadixBits);
        internal uint PageBytes => 1u << PageShift;
        internal ulong PageMask => PageBytes - 1UL;
        internal int FlatEntries
        {
            get
            {
                Validate();
                if (!Flat) throw new ArgumentException(IrErrors.MemoryLayout);
                return 1 << IndexBits;
            }
        }

        internal void Validate()
        {
            if (AddressBits is < 1 or > MemoryConstants.AddressBits ||
                PageShift is < MemoryConstants.MinimumPageShift or > MemoryConstants.MaximumPageShift ||
                (Flat && IndexBits > MemoryConstants.MaximumFlatIndexBits))
                throw new ArgumentException(IrErrors.MemoryLayout);
        }

        internal bool Contains(ulong address)
            => AddressBits == MemoryConstants.AddressBits || address >> AddressBits == 0;
    }

    [Flags]
    internal enum PageFlags : uint
    {
        None = 0,
        Read = 1u << 0,
        Write = 1u << 1,
        Observed = 1u << 2
    }

    [StructLayout(LayoutKind.Explicit, Size = MemoryConstants.DescriptorBytes)]
    internal struct FastPage
    {
        [FieldOffset(MemoryConstants.HostOffset)] internal nint Host;
        [FieldOffset(MemoryConstants.FlagsOffset)] internal PageFlags Flags;
        [FieldOffset(MemoryConstants.ValidBytesOffset)] internal uint ValidBytes;
        [FieldOffset(MemoryConstants.PhysicalSpaceOffset)] internal ulong PhysicalSpace;
        [FieldOffset(MemoryConstants.PhysicalAddressOffset)] internal ulong PhysicalAddress;
    }
}
