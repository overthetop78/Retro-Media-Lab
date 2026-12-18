using System.ComponentModel;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Linux
{
    internal sealed unsafe class CodeMapping : Native.CodeMapping
    {
        private nint _writable = Native.MappingConstants.InvalidMap;
        private nint _executable = Native.MappingConstants.InvalidMap;
        internal CodeMapping(int length) : base(length)
        {
            int descriptor = -1;
            nint executable = Native.MappingConstants.InvalidMap;
            bool complete = false;
            try
            {
                descriptor = MemfdCreate(Native.MappingConstants.RegionName,
                    Native.MappingConstants.LinuxCloseOnExec);
                if (descriptor < 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
                if (Truncate(descriptor, length) != 0)
                    throw new Win32Exception(Marshal.GetLastPInvokeError());
                _writable = Map(0, (nuint)length, Native.MappingConstants.UnixReadWrite,
                    Native.MappingConstants.UnixShared, descriptor, 0);
                if (_writable == Native.MappingConstants.InvalidMap)
                    throw new Win32Exception(Marshal.GetLastPInvokeError());
                executable = Map(0, (nuint)length, Native.MappingConstants.UnixReadExecute,
                    Native.MappingConstants.UnixShared, descriptor, 0);
                _executable = executable;
                if (executable == Native.MappingConstants.InvalidMap)
                    throw new Win32Exception(Marshal.GetLastPInvokeError());
                if (executable == 0 || _writable == 0)
                    throw new InvalidOperationException(Native.MappingErrors.NullAddress);
                SetHandle(executable);
                complete = true;
            }
            finally
            {
                if (descriptor >= 0) Close(descriptor);
                if (!complete) AbortConstruction();
            }
        }

        protected override void Copy(int offset, ReadOnlySpan<byte> code)
            => code.CopyTo(new Span<byte>((void*)(_writable + offset), code.Length));

        protected override void Synchronize(int offset, int length)
        {
            if (length != 0 && RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.Arm64)
            {
                ClearCache(_writable + offset, _writable + offset + length);
                ClearCache(handle + offset, handle + offset + length);
            }
        }

        protected override bool TryReleaseResources()
        {
            bool complete = true;
            if (_executable != Native.MappingConstants.InvalidMap)
            {
                if (Unmap(_executable, (nuint)Length) == 0) _executable = Native.MappingConstants.InvalidMap;
                else complete = false;
            }
            if (_writable != Native.MappingConstants.InvalidMap)
            {
                if (Unmap(_writable, (nuint)Length) == 0) _writable = Native.MappingConstants.InvalidMap;
                else complete = false;
            }
            return complete;
        }

        [DllImport(Native.MappingConstants.LibC, EntryPoint = "memfd_create", SetLastError = true)]
        private static extern int MemfdCreate([MarshalAs(UnmanagedType.LPUTF8Str)] string name, uint flags);
        [DllImport(Native.MappingConstants.LibC, EntryPoint = "ftruncate", SetLastError = true)]
        private static extern int Truncate(int descriptor, nint length);
        [DllImport(Native.MappingConstants.LibC, EntryPoint = "mmap", SetLastError = true)]
        private static extern nint Map(nint address, nuint bytes, int protection, int flags,
            int descriptor, nint offset);
        [DllImport(Native.MappingConstants.LibC, EntryPoint = "munmap", SetLastError = true)]
        private static extern int Unmap(nint address, nuint bytes);
        [DllImport(Native.MappingConstants.LibC, EntryPoint = "close", SetLastError = true)]
        private static extern int Close(int descriptor);
        [DllImport(Native.MappingConstants.LibGcc, EntryPoint = "__clear_cache")]
        private static extern void ClearCache(nint begin, nint end);
    }
}
