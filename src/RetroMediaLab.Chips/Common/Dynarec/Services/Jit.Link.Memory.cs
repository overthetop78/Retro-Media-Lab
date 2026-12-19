using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe class LinkMemory : SafeHandle
    {
        internal LinkMemory() : base(0, ownsHandle: true)
        {
            nuint bytes = checked((nuint)(LinkOffsets.Stride * LinkConstants.StorageCount));
            void* slots = NativeMemory.AllocZeroed(bytes);
            if (slots == null)
                throw new OutOfMemoryException();
            SetHandle((nint)slots);
        }

        public override bool IsInvalid => handle == 0;
        internal nint Pointer
        {
            get
            {
                ObjectDisposedException.ThrowIf(IsClosed, this);
                return handle;
            }
        }

        internal void Publish(int index, Key key, nint entry, nint links)
        {
            if (entry == 0 || links == 0)
                throw new ArgumentException(IrErrors.Link);
            LinkSlot* slot = Get(index);
            Volatile.Write(ref slot->Entry, 0);
            slot->Links = links;
            slot->Pc = key.Pc;
            slot->Mode = key.Mode;
            slot->Variant = key.Variant;
            Volatile.Write(ref slot->Entry, entry);
        }

        internal void Clear(int index)
        {
            LinkSlot* slot = Get(index);
            Volatile.Write(ref slot->Entry, 0);
            slot->Links = 0;
            slot->Pc = 0;
            slot->Mode = 0;
            slot->Variant = 0;
        }

        private LinkSlot* Get(int index)
        {
            ObjectDisposedException.ThrowIf(IsClosed, this);
            if ((uint)index >= LinkConstants.StorageCount)
                throw new ArgumentOutOfRangeException(nameof(index));
            return (LinkSlot*)handle + index;
        }

        protected override bool ReleaseHandle()
        {
            NativeMemory.Free((void*)handle);
            handle = 0;
            return true;
        }
    }
}
