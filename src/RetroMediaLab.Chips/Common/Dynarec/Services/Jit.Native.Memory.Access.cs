using System.Numerics;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class NativeMemoryKernel
    {
        private bool _directAccess;

        internal bool TryRead(Access access, ulong address, out Slot value)
        {
            EnsureOwner();
            if (_mappingChange)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            ValidateAccess(access, write: false);
            if (!Resolve(access, address, write: false, out nint host, out _, out _))
            {
                value = default;
                return false;
            }
            value = MemoryValueCodec.Decode(new ReadOnlySpan<byte>((void*)host, access.Bytes), access);
            return true;
        }

        internal bool TryWrite(Access access, ulong address, Slot value,
            Action<BlockBinding> onRetired)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(onRetired);
            if (_mappingChange || _directAccess)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            ValidateAccess(access, write: true);
            DependencyIndex index = Index;
            if (!Resolve(access, address, write: true, out nint host,
                out Dependency physical, out bool observed))
                return false;

            Span<byte> storage = stackalloc byte[AllocationConstants.SlotBytes];
            Span<byte> bytes = storage.Slice(0, access.Bytes);
            MemoryValueCodec.Encode(value, access, bytes);
            _directAccess = true;
            try
            {
                if (observed)
                    index.BeforeWrite(physical, onRetired);
                bytes.CopyTo(new Span<byte>((void*)host, access.Bytes));
                return true;
            }
            finally
            {
                _directAccess = false;
            }
        }

        internal void BeforePhysicalWrite(Dependency physical, Action<BlockBinding> onRetired)
        {
            EnsureOwner();
            if (_mappingChange || _directAccess)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            _directAccess = true;
            try
            {
                Index.BeforeWrite(physical, onRetired);
            }
            finally
            {
                _directAccess = false;
            }
        }

        private bool Resolve(Access access, ulong address, bool write,
            out nint host, out Dependency physical, out bool observed)
        {
            host = 0;
            physical = default;
            observed = false;
            NativePageTable table = Table(access.Space);
            MemoryLayout layout = table.Layout;
            if (!layout.Contains(address) ||
                (address & (uint)(access.Alignment - 1)) != 0 ||
                (ulong)(access.Bytes - 1) > ulong.MaxValue - address ||
                !layout.Contains(address + (ulong)(access.Bytes - 1)))
                return false;
            ulong offset = address & layout.PageMask;
            if ((ulong)access.Bytes > layout.PageBytes - offset)
                return false;
            FastPage* page = table.GetPage(address);
            if (page == null || page->Host == 0 ||
                (page->Flags & (write ? PageFlags.Write : PageFlags.Read)) == 0 ||
                offset > page->ValidBytes || (ulong)access.Bytes > page->ValidBytes - offset)
                return false;

            host = unchecked((nint)(unchecked((nuint)page->Host) + (nuint)offset));
            physical = new Dependency(page->PhysicalSpace,
                checked(page->PhysicalAddress + offset), checked((ulong)access.Bytes));
            observed = (page->Flags & PageFlags.Observed) != 0;
            return true;
        }

        private static void ValidateAccess(Access access, bool write)
        {
            if (access.Bytes is not (1 or 2 or 4 or 8 or AllocationConstants.SlotBytes) ||
                access.Alignment <= 0 || access.Alignment > access.Bytes ||
                !BitOperations.IsPow2((uint)access.Alignment) ||
                (uint)access.Order > (uint)ByteOrder.Big ||
                (access.SignExtend && (write || access.Bytes >= sizeof(uint))))
                throw new ArgumentException(IrErrors.Access);
        }
    }
}
