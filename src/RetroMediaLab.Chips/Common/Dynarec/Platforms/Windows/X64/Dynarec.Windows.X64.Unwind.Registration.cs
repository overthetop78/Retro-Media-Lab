using System;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    private static partial class WindowsX64Unwind
    {
        internal sealed class Registration : IDisposable
        {
            private RuntimeFunction* _table;
            private bool _registered;
            private Registration() { }

            internal static Registration RegisterX64(nint code, int codeBytes, int unwindOffset)
            {
                if (!OperatingSystem.IsWindows() || HostTarget.Current.Architecture != HostArchitecture.X64 ||
                    code == 0 || codeBytes <= 0 || unwindOffset < codeBytes ||
                    unwindOffset % UnwindEncoding.RecordAlignment != 0)
                    throw Errors.Create(ErrorCode.Unwind);
                var registration = new Registration();
                try
                {
                    registration._table = (RuntimeFunction*)NativeMemory.AllocZeroed((nuint)sizeof(RuntimeFunction));
                    if (registration._table == null) throw new OutOfMemoryException();
                    *registration._table = new() { Begin = 0, End = (uint)codeBytes, Unwind = (uint)unwindOffset };
                    if (!RtlAddFunctionTable((nint)registration._table, UnwindEncoding.SingleFunction,
                        unchecked((ulong)(nuint)code))) throw Errors.Create(ErrorCode.Unwind);
                    registration._registered = true;
                    return registration;
                }
                catch
                {
                    registration.Dispose();
                    throw;
                }
            }

            public void Dispose()
            {
                if (_table == null) return;
                if (_registered)
                {
                    if (!RtlDeleteFunctionTable((nint)_table)) throw Errors.Create(ErrorCode.Unwind);
                    _registered = false;
                }
                NativeMemory.Free(_table);
                _table = null;
            }
        }

        [DllImport(PlatformConstants.WindowsLibrary)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool RtlAddFunctionTable(nint table, uint count, ulong imageBase);
        [DllImport(PlatformConstants.WindowsLibrary)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool RtlDeleteFunctionTable(nint table);
    }
}
