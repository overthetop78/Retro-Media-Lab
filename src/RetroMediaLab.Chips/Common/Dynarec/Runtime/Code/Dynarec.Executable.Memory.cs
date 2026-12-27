using System;
using System.ComponentModel;
using System.IO;
using System.IO.MemoryMappedFiles;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed partial class ExecutableMemory : SafeHandle
    {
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
            SetHandle(Limits.ExecutableMappingHandleToken);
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
                using var file = new SafeFileHandle(descriptor, ownsHandle: false);
                RandomAccess.SetLength(file, Length);
                using var mapping = MemoryMappedFile.CreateFromFile(file, null, Length,
                    MemoryMappedFileAccess.ReadWriteExecute, HandleInheritability.None, leaveOpen: true);
                _linuxWritableView = mapping.CreateViewAccessor(0, Length, MemoryMappedFileAccess.ReadWrite);
                _writable = _linuxWritableView.SafeMemoryMappedViewHandle.DangerousGetHandle();
                _linuxExecutableView = mapping.CreateViewAccessor(0, Length, MemoryMappedFileAccess.ReadExecute);
                _executable = _linuxExecutableView.SafeMemoryMappedViewHandle.DangerousGetHandle();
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
            try { _linuxExecutableView?.Dispose(); }
            catch { success = false; }
            finally { _linuxExecutableView = null; _executable = 0; }
            try { _linuxWritableView?.Dispose(); }
            catch { success = false; }
            finally { _linuxWritableView = null; _writable = 0; }
            return success;
        }

        private static void SystemError()
            => throw Errors.Wrap(new Win32Exception(Marshal.GetLastPInvokeError()));

    }
}
