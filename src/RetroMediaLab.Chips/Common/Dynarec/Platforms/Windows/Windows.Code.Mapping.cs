using System.ComponentModel;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Windows
{
    internal sealed unsafe class CodeMapping : Native.CodeMapping
    {
        private nint _mapping;
        private nint _writable;
        private nint _executable;

        internal CodeMapping(int length) : base(length)
        {
            bool complete = false;
            nint executable = 0;
            try
            {
                _mapping = CreateFileMappingW(Native.MappingConstants.AnonymousFile, 0,
                    Native.MappingConstants.WindowsMaximumProtection, 0, (uint)length, 0);
                if (_mapping == 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
                _writable = MapViewOfFile(_mapping, Native.MappingConstants.WindowsReadWriteView,
                    0, 0, (nuint)length);
                if (_writable == 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
                executable = MapViewOfFile(_mapping, Native.MappingConstants.WindowsReadExecuteView,
                    0, 0, (nuint)length);
                if (executable == 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
                _executable = executable;
                SetHandle(executable);
                complete = true;
            }
            finally
            {
                if (!complete) AbortConstruction();
            }
        }

        protected override void Copy(int offset, ReadOnlySpan<byte> code)
            => code.CopyTo(new Span<byte>((void*)(_writable + offset), code.Length));

        protected override void Synchronize(int offset, int length)
        {
            if (length != 0 && !FlushInstructionCache(GetCurrentProcess(), handle + offset, (nuint)length))
                throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        protected override bool TryReleaseResources()
        {
            bool complete = true;
            if (_executable != 0)
            {
                if (UnmapViewOfFile(_executable)) _executable = 0;
                else complete = false;
            }
            if (_writable != 0)
            {
                if (UnmapViewOfFile(_writable)) _writable = 0;
                else complete = false;
            }
            if (_mapping != 0)
            {
                if (CloseHandle(_mapping)) _mapping = 0;
                else complete = false;
            }
            return complete;
        }

        [DllImport(Native.MappingConstants.WindowsLibrary, SetLastError = true)]
        private static extern nint CreateFileMappingW(nint file, nint attributes, uint protection,
            uint maximumHigh, uint maximumLow, nint name);
        [DllImport(Native.MappingConstants.WindowsLibrary, SetLastError = true)]
        private static extern nint MapViewOfFile(nint mapping, uint access, uint offsetHigh,
            uint offsetLow, nuint bytes);
        [DllImport(Native.MappingConstants.WindowsLibrary, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnmapViewOfFile(nint address);
        [DllImport(Native.MappingConstants.WindowsLibrary, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(nint handle);
        [DllImport(Native.MappingConstants.WindowsLibrary, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FlushInstructionCache(nint process, nint address, nuint bytes);
        [DllImport(Native.MappingConstants.WindowsLibrary)]
        private static extern nint GetCurrentProcess();
    }
}
