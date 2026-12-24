using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private sealed unsafe partial class PortableFrontend
        {
            private uint Read(PortableSpace space, ulong address)
            {
                View view = Validate(space, address, false);
                ReadOnlySpan<byte> bytes = view.Memory.Span.Slice((int)address);
                return view.Word ? BinaryPrimitives.ReadUInt16LittleEndian(bytes) : BinaryPrimitives.ReadUInt32LittleEndian(bytes);
            }
            private void Write(PortableSpace space, ulong address, uint value)
            {
                View view = Validate(space, address, true);
                Span<byte> bytes = view.Memory.Span.Slice((int)address);
                if (view.Word) BinaryPrimitives.WriteUInt16LittleEndian(bytes, (ushort)value);
                else BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
            }
            private View Validate(PortableSpace space, ulong address, bool write)
            {
                if (!_views.TryGetValue(space, out View view) || write && !view.Writable)
                    throw new InvalidOperationException();
                int bytes = view.Word ? sizeof(ushort) : sizeof(uint);
                if (address % (ulong)bytes != 0 || address > (ulong)view.Memory.Length ||
                    (ulong)bytes > (ulong)view.Memory.Length - address)
                    throw new InvalidOperationException();
                return view;
            }

            // The chip owns this address and keeps its storage alive throughout Run().
            private sealed class ContextAddress : SafeHandle
            {
                internal ContextAddress() : base(0, true) { }
                public override bool IsInvalid => handle == 0;
                internal void Bind(nint address)
                {
                    ObjectDisposedException.ThrowIf(IsClosed, this);
                    SetHandle(address);
                }
                protected override bool ReleaseHandle() { handle = 0; return true; }
            }

            private sealed class PinnedView : MemoryManager<byte>
            {
                private sealed class ArrayStorage : SafeHandle
                {
                    private GCHandle _pin;
                    internal ArrayStorage(Array array) : base(0, true)
                    {
                        _pin = GCHandle.Alloc(array, GCHandleType.Pinned);
                        SetHandle(_pin.AddrOfPinnedObject());
                    }
                    public override bool IsInvalid => handle == 0;
                    protected override bool ReleaseHandle()
                    {
                        _pin.Free();
                        handle = 0;
                        return true;
                    }
                }

                private readonly ArrayStorage _storage;
                private readonly int _bytes;
                internal PinnedView(Array array)
                {
                    ArgumentNullException.ThrowIfNull(array);
                    _bytes = Buffer.ByteLength(array);
                    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_bytes);
                    _storage = new(array);
                }
                public override Span<byte> GetSpan()
                {
                    ObjectDisposedException.ThrowIf(_storage.IsClosed, this);
                    return new((void*)_storage.DangerousGetHandle(), _bytes);
                }
                public override MemoryHandle Pin(int elementIndex = 0)
                {
                    if ((uint)elementIndex > (uint)_bytes)
                        throw new ArgumentOutOfRangeException(nameof(elementIndex));
                    bool acquired = false;
                    _storage.DangerousAddRef(ref acquired);
                    return new((byte*)_storage.DangerousGetHandle() + elementIndex, default, this);
                }
                public override void Unpin() => _storage.DangerousRelease();
                protected override void Dispose(bool disposing) => _storage.Dispose();
            }
        }
    }
}
