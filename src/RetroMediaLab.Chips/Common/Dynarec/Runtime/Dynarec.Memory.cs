using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed class ExecutableMemory : SafeHandle
    {
        private readonly HostSystem _system;
        private nint _mapping;
        private nint _writable;
        private nint _executable;
        private nint _region;
        internal int Length { get; }
        public override bool IsInvalid => handle == 0;
        internal nint Address
        {
            get
            {
                ObjectDisposedException.ThrowIf(IsClosed, this);
                return _executable;
            }
        }

        private ExecutableMemory(HostSystem system, int length) : base(0, true)
        {
            _system = system;
            Length = length;
            // An ownership token also covers partially initialized mappings.
            SetHandle(1);
        }

        internal static ExecutableMemory Create(int length)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
            HostTarget target = HostTarget.Current;
            var memory = new ExecutableMemory(target.System, length);
            try
            {
                memory.Initialize();
                if (memory._executable == 0 || memory._writable == 0)
                    throw Errors.Create(ErrorCode.Code);
                return memory;
            }
            catch
            {
                memory.Dispose();
                throw;
            }
        }

        private void Initialize()
        {
            if (_system == HostSystem.Windows)
            {
                _mapping = CreateFileMappingW(PlatformConstants.AnonymousFile, 0,
                    PlatformConstants.WindowsMaximumProtection, 0, (uint)Length, 0);
                if (_mapping == 0) SystemError();
                _writable = MapViewOfFile(_mapping,
                    PlatformConstants.WindowsReadWriteView, 0, 0, (nuint)Length);
                if (_writable == 0) SystemError();
                _executable = MapViewOfFile(_mapping,
                    PlatformConstants.WindowsReadExecuteView, 0, 0, (nuint)Length);
                if (_executable == 0) SystemError();
                return;
            }
            if (_system == HostSystem.MacOS)
            {
                _region = CreateRegion(Length, out _executable, out int error);
                if (_region == 0) throw Errors.Wrap(new Win32Exception(error));
                _writable = _executable;
                return;
            }

            int descriptor = MemfdCreate(PlatformConstants.RegionName,
                PlatformConstants.LinuxCloseOnExec);
            if (descriptor < 0) SystemError();
            try
            {
                if (Truncate(descriptor, Length) != 0) SystemError();
                nint writable = Map(0, (nuint)Length, PlatformConstants.UnixReadWrite,
                    PlatformConstants.UnixShared, descriptor, 0);
                if (writable == PlatformConstants.InvalidMapping) SystemError();
                _writable = writable;
                nint executable = Map(0, (nuint)Length, PlatformConstants.UnixReadExecute,
                    PlatformConstants.UnixShared, descriptor, 0);
                if (executable == PlatformConstants.InvalidMapping) SystemError();
                _executable = executable;
            }
            finally { Close(descriptor); }
        }

        // The arena owner only writes unpublished ranges, never live blocks.
        internal void Write(int offset, ReadOnlySpan<byte> code)
        {
            if (offset < 0 || offset > Length || code.Length > Length - offset)
                throw Errors.Create(ErrorCode.Capacity);
            bool borrowed = false;
            try
            {
                DangerousAddRef(ref borrowed);
                if (code.IsEmpty) return;
                if (_system == HostSystem.MacOS)
                {
                    fixed (byte* source = code)
                    {
                        int error = WriteRegion(_region, offset, source, code.Length);
                        if (error != 0) throw Errors.Wrap(new Win32Exception(error));
                    }
                }
                else
                {
                    code.CopyTo(new Span<byte>((void*)(_writable + offset), code.Length));
                    if (_system == HostSystem.Windows)
                    {
                        if (!FlushInstructionCache(GetCurrentProcess(),
                            _executable + offset, (nuint)code.Length)) SystemError();
                    }
                    else if (RuntimeInformation.ProcessArchitecture ==
                        System.Runtime.InteropServices.Architecture.Arm64)
                    {
                        ClearCache(_writable + offset, _writable + offset + code.Length);
                        ClearCache(_executable + offset, _executable + offset + code.Length);
                    }
                }
                Thread.MemoryBarrier();
            }
            finally { if (borrowed) DangerousRelease(); }
        }

        protected override bool ReleaseHandle()
        {
            bool success = true;
            if (_system == HostSystem.MacOS)
            {
                if (_region != 0)
                {
                    success = DestroyRegion(_region) == 0;
                    if (success) _region = 0;
                }
                return success;
            }
            if (_system == HostSystem.Windows)
            {
                if (_executable != 0)
                {
                    if (UnmapViewOfFile(_executable)) _executable = 0;
                    else success = false;
                }
                if (_writable != 0)
                {
                    if (UnmapViewOfFile(_writable)) _writable = 0;
                    else success = false;
                }
                if (_mapping != 0)
                {
                    if (CloseHandle(_mapping)) _mapping = 0;
                    else success = false;
                }
                return success;
            }
            if (_executable != 0)
            {
                if (Unmap(_executable, (nuint)Length) == 0) _executable = 0;
                else success = false;
            }
            if (_writable != 0)
            {
                if (Unmap(_writable, (nuint)Length) == 0) _writable = 0;
                else success = false;
            }
            return success;
        }

        private static void SystemError()
            => throw Errors.Wrap(new Win32Exception(Marshal.GetLastPInvokeError()));

        [DllImport(PlatformConstants.WindowsLibrary, SetLastError = true)]
        private static extern nint CreateFileMappingW(nint file, nint attributes,
            uint protection, uint high, uint low, nint name);
        [DllImport(PlatformConstants.WindowsLibrary, SetLastError = true)]
        private static extern nint MapViewOfFile(nint mapping, uint access,
            uint high, uint low, nuint bytes);
        [DllImport(PlatformConstants.WindowsLibrary, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnmapViewOfFile(nint address);
        [DllImport(PlatformConstants.WindowsLibrary, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(nint handle);
        [DllImport(PlatformConstants.WindowsLibrary, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FlushInstructionCache(nint process, nint address, nuint bytes);
        [DllImport(PlatformConstants.WindowsLibrary)]
        private static extern nint GetCurrentProcess();
        [DllImport(PlatformConstants.LibC, EntryPoint = PlatformConstants.MemfdCreate,
            SetLastError = true)]
        private static extern int MemfdCreate([MarshalAs(UnmanagedType.LPUTF8Str)] string name, uint flags);
        [DllImport(PlatformConstants.LibC, EntryPoint = PlatformConstants.Truncate,
            SetLastError = true)]
        private static extern int Truncate(int descriptor, long bytes);
        [DllImport(PlatformConstants.LibC, EntryPoint = PlatformConstants.Map,
            SetLastError = true)]
        private static extern nint Map(nint address, nuint bytes, int protection,
            int flags, int descriptor, nint offset);
        [DllImport(PlatformConstants.LibC, EntryPoint = PlatformConstants.Unmap,
            SetLastError = true)]
        private static extern int Unmap(nint address, nuint bytes);
        [DllImport(PlatformConstants.LibC, EntryPoint = PlatformConstants.Close)]
        private static extern int Close(int descriptor);
        [DllImport(PlatformConstants.LibGcc, EntryPoint = PlatformConstants.ClearCache)]
        private static extern void ClearCache(nint begin, nint end);
        [DllImport(PlatformConstants.MacLibrary, EntryPoint = PlatformConstants.CreateRegion,
            CallingConvention = CallingConvention.Cdecl)]
        private static extern nint CreateRegion(int bytes, out nint executable, out int error);
        [DllImport(PlatformConstants.MacLibrary, EntryPoint = PlatformConstants.WriteRegion,
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int WriteRegion(nint region, int offset, byte* source, int bytes);
        [DllImport(PlatformConstants.MacLibrary, EntryPoint = PlatformConstants.DestroyRegion,
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int DestroyRegion(nint region);
    }
}
