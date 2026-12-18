using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal sealed unsafe class CodeOwner : IDisposable
    {
        private const int X64RuntimeFunctionBytes = 3 * sizeof(uint);
        private const int Arm64RuntimeFunctionBytes = 2 * sizeof(uint);
        private const int UnwindAlignment = sizeof(uint);

        private readonly CodePool.Allocation _allocation;
        private readonly PendingReleases.Record _release;
        private nint _windowsTable;
        private bool _windowsRegistered;
        private DwarfRegistration? _dwarf;
        private int _disposed;

        private CodeOwner(CodePool.Allocation allocation)
        {
            _allocation = allocation;
            _release = new PendingReleases.Record(ReleaseResources);
        }

        internal nint Entry
        {
            get
            {
                ObjectDisposedException.ThrowIf(
                    Volatile.Read(ref _disposed) != 0, this);
                return _allocation.Address;
            }
        }

        internal static CodeOwner Publish(MachineImage image)
        {
            bool windows = OperatingSystem.IsWindows();
            byte[]? x64Unwind = windows && image.Target.Architecture == Architecture.X64
                ? WindowsUnwindEncoding.EncodeX64(image.Unwind)
                : null;
            int unwindOffset = checked(
                (image.Bytes.Length + UnwindAlignment - 1) & -UnwindAlignment);
            int allocationBytes = x64Unwind is null
                ? image.Bytes.Length
                : checked(unwindOffset + x64Unwind.Length);

            var bytes = new byte[allocationBytes];
            image.Bytes.CopyTo(bytes);
            if (x64Unwind is not null)
                x64Unwind.CopyTo(bytes, unwindOffset);

            CodePool.Allocation? allocation = CodePool.Allocate(allocationBytes);
            CodeOwner? owner = null;
            bool transferred = false;
            try
            {
                owner = new CodeOwner(allocation);
                allocation = null;

                Relocations.Apply(
                    bytes.AsSpan(0, image.Bytes.Length),
                    unchecked((nuint)owner._allocation.Address),
                    image.Fixups);
                owner._allocation.Publish(bytes);

                if (windows)
                    owner.RegisterWindows(image, unwindOffset);
                else
                {
                    DwarfImage dwarf = DwarfUnwindEncoding.Build(
                        image.Unwind,
                        unchecked((nuint)owner._allocation.Address));
                    owner._dwarf = new DwarfRegistration(dwarf.Bytes, dwarf.FdeOffset);
                }

                transferred = true;
                return owner;
            }
            finally
            {
                if (!transferred)
                {
                    // Once the owner exists, only it may release the allocation.
                    // A failed unregister must retain both table and executable pages.
                    if (owner is not null)
                        owner.Dispose();
                    else
                        allocation?.Dispose();
                }
            }
        }

        private void RegisterWindows(MachineImage image, int unwindOffset)
        {
            byte[] table;
            int recordBytes;
            switch (image.Target.Architecture)
            {
                case Architecture.X64:
                    table = new byte[X64RuntimeFunctionBytes];
                    BinaryPrimitives.WriteUInt32LittleEndian(table.AsSpan(sizeof(uint)),
                        checked((uint)image.Bytes.Length));
                    BinaryPrimitives.WriteUInt32LittleEndian(table.AsSpan(2 * sizeof(uint)),
                        checked((uint)unwindOffset));
                    recordBytes = X64RuntimeFunctionBytes;
                    break;

                case Architecture.Arm64:
                    table = WindowsUnwindEncoding.EncodeArm64Table(image.Unwind);
                    recordBytes = Arm64RuntimeFunctionBytes;
                    break;

                case Architecture.X86:
                    // Windows x86 has no RUNTIME_FUNCTION registration protocol.
                    // No managed exception is permitted to unwind through generated code.
                    return;

                default:
                    throw new UnavailableException(UnavailableReason.UnsupportedAbi);
            }

            _windowsTable = (nint)NativeMemory.Alloc((nuint)table.Length);
            if (_windowsTable == 0)
                throw new OutOfMemoryException();
            table.CopyTo(new Span<byte>((void*)_windowsTable, table.Length));
            if (!Windows.Unwind.TryRegister(
                _windowsTable,
                _allocation.Address,
                checked((uint)(table.Length / recordBytes))))
            {
                throw new InvalidOperationException(MappingErrors.Unwind);
            }
            _windowsRegistered = true;
        }

        private bool ReleaseResources()
        {
            if (_windowsRegistered)
            {
                if (!Windows.Unwind.Unregister(_windowsTable))
                    return false;
                _windowsRegistered = false;
            }

            _dwarf?.Dispose();
            _dwarf = null;

            if (_windowsTable != 0)
            {
                NativeMemory.Free((void*)_windowsTable);
                _windowsTable = 0;
            }

            _allocation.Dispose();
            return true;
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;
            PendingReleases.ReleaseOrQueue(_release);
            GC.SuppressFinalize(this);
        }

        ~CodeOwner()
        {
            // A constructor can fail before the preallocated release record exists.
            if (_release is not null)
                PendingReleases.ReleaseOrQueue(_release);
        }
    }
}
