using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X64
{

    /// <summary>Owns one immutable Windows x64 executable allocation.</summary>
    internal sealed class CodeBuffer : SafeHandle
    {
        // RCX/RDX carry borrowed register-file/state pointers. The owner pins them
        // for the call; this buffer never owns or releases either pointer.
        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate ulong Entry(nint registers, nint state, nint memory, nint links);
        private Entry? _entry;
        private nint _functionTable;
        private Native.ExecutableMemory? _allocation;
        private bool _allocationLease;
        private static readonly object PendingReleaseLock = new();
        private static CodeBuffer? _pendingReleases;
        private CodeBuffer? _nextPendingRelease;

        internal static int PendingReleaseCount
        {
            get
            {
                lock (PendingReleaseLock)
                {
                    int count = 0;
                    for (CodeBuffer? buffer = _pendingReleases; buffer is not null; buffer = buffer._nextPendingRelease)
                        count++;
                    return count;
                }
            }
        }

        internal static int RetryPendingReleases()
        {
            lock (PendingReleaseLock)
            {
                int released = 0;
                CodeBuffer? previous = null;
                CodeBuffer? buffer = _pendingReleases;
                while (buffer is not null)
                {
                    CodeBuffer? next = buffer._nextPendingRelease;
                    if (buffer.TryReleaseAllocation())
                    {
                        if (previous is null) _pendingReleases = next;
                        else previous._nextPendingRelease = next;
                        buffer._nextPendingRelease = null;
                        released++;
                    }
                    else previous = buffer;
                    buffer = next;
                }
                return released;
            }
        }
        public int Length { get; }
        public override bool IsInvalid => handle == 0;

        private CodeBuffer(int length) : base(0, true) => Length = length;

        public static X64.CodeBuffer Create(ReadOnlySpan<byte> code) => Create(code, default);

        /// <summary>Registers optional Windows v1 unwind data owned by this allocation.</summary>
        public static unsafe X64.CodeBuffer Create(ReadOnlySpan<byte> code, ReadOnlySpan<byte> unwindInfo)
        {
            if (!OperatingSystem.IsWindows() ||
                RuntimeInformation.ProcessArchitecture != System.Runtime.InteropServices.Architecture.X64)
                throw new PlatformNotSupportedException(Native.AbiErrors.Platform);
            if (code.IsEmpty)
                throw new ArgumentException(Native.MappingErrors.Allocation, nameof(code));
            int alignment = CodeBufferConstants.UnwindAlignment;
            if (!unwindInfo.IsEmpty &&
                (unwindInfo.Length < CodeBufferConstants.UnwindHeaderBytes ||
                 unwindInfo[0] != CodeBufferConstants.UnwindVersion ||
                 unwindInfo[1] > code.Length || unwindInfo[3] != 0 ||
                 unwindInfo.Length != ((CodeBufferConstants.UnwindHeaderBytes +
                    unwindInfo[2] * CodeBufferConstants.UnwindSlotBytes + alignment - 1) & ~(alignment - 1))))
                throw new ArgumentException(CodeBufferConstants.UnwindDescription, nameof(unwindInfo));
            RetryPendingReleases();
            var buffer = new X64.CodeBuffer(code.Length);
            int unwindOffset = checked((code.Length + alignment - 1) & ~(alignment - 1));
            int tableOffset = checked(unwindOffset + unwindInfo.Length);
            int size = unwindInfo.IsEmpty ? code.Length
                : checked(tableOffset + CodeBufferConstants.RuntimeFunctionBytes);
            bool published = false;
            try
            {
                buffer._allocation = Native.ExecutableMemory.Allocate(size);
                buffer.SetHandle(buffer._allocation.Address);
                buffer._allocation.DangerousAddRef(ref buffer._allocationLease);
                buffer._allocation.Write(0, code);
                nint table = 0;
                if (!unwindInfo.IsEmpty)
                {
                    buffer._allocation.Write(unwindOffset, unwindInfo);
                    Span<byte> entry = stackalloc byte[CodeBufferConstants.RuntimeFunctionBytes];
                    System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(entry, 0);
                    System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(
                        entry.Slice(sizeof(uint)), checked((uint)code.Length));
                    System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(
                        entry.Slice(2 * sizeof(uint)), checked((uint)unwindOffset));
                    buffer._allocation.Write(tableOffset, entry);
                    table = buffer.handle + tableOffset;
                }
                buffer._allocation.Publish();
                if (table != 0)
                {
                    Windows.Unwind.Register(table, buffer.handle);
                    buffer._functionTable = table;
                }
                buffer._entry = Marshal.GetDelegateForFunctionPointer<Entry>(buffer.handle);
                published = true;
                return buffer;
            }
            finally
            {
                if (!published)
                    buffer.Dispose();
            }
        }

        public uint Execute(nint registers, nint state, nint memory = 0) => unchecked((uint)ExecuteLinked(registers, state, memory, 0));

        internal ulong ExecuteLinked(nint registers, nint state, nint memory, nint links)
        {
            if (registers == 0) throw new ArgumentNullException(nameof(registers));
            if (state == 0) throw new ArgumentNullException(nameof(state));
            bool borrowed = false;
            try
            {
                DangerousAddRef(ref borrowed); // Prevent release during an in-flight call.
                return _entry!(registers, state, memory, links);
            }
            finally { if (borrowed) DangerousRelease(); }
        }

        protected override bool ReleaseHandle()
        {
            if (TryReleaseAllocation()) return true;
            // SafeHandle does not retry failed releases. Root both the table and
            // its allocation lease explicitly until Windows accepts removal.
            lock (PendingReleaseLock)
            {
                _nextPendingRelease = _pendingReleases;
                _pendingReleases = this;
            }
            return false;
        }

        private bool TryReleaseAllocation()
        {
            if (_functionTable != 0 && !Windows.Unwind.Unregister(_functionTable)) return false;
            _functionTable = 0;
            if (_allocationLease)
            {
                _allocation!.DangerousRelease();
                _allocationLease = false;
            }
            _allocation?.Dispose();
            _allocation = null;
            return true;
        }
    }
}
