using System;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    private static partial class WindowsArm64Unwind
    {
        internal sealed class Registration : IDisposable
        {
            private nint _table;
            private bool _registered;
            internal Registration(nint code, int codeBytes, int unwindOffset)
            {
                if (HostTarget.Current != new HostTarget(HostArchitecture.Arm64, HostSystem.Windows) ||
                    code == 0 || codeBytes <= 0 || unwindOffset < codeBytes ||
                    unwindOffset % UnwindEncoding.RecordAlignment != 0) throw Errors.Create(ErrorCode.Unwind);
                try
                {
                    _table = (nint)NativeMemory.AllocZeroed(ArmUnwindEncoding.PdataBytes);
                    if (_table == 0) throw new OutOfMemoryException();
                    ((uint*)_table)[0] = 0; ((uint*)_table)[1] = (uint)unwindOffset;
                    if (!RtlAddFunctionTable(_table, UnwindEncoding.SingleFunction, unchecked((ulong)(nuint)code)))
                        throw Errors.Create(ErrorCode.Unwind);
                    _registered = true;
                }
                catch { Dispose(); throw; }
            }
            public void Dispose()
            {
                if (_registered)
                {
                    if (!RtlDeleteFunctionTable(_table)) throw Errors.Create(ErrorCode.Unwind);
                    _registered = false;
                }
                NativeMemory.Free((void*)_table); _table = 0;
            }
            [DllImport(PlatformConstants.WindowsLibrary)]
            [return: MarshalAs(UnmanagedType.U1)]
            private static extern bool RtlAddFunctionTable(nint table, uint count, ulong imageBase);
            [DllImport(PlatformConstants.WindowsLibrary)]
            [return: MarshalAs(UnmanagedType.U1)]
            private static extern bool RtlDeleteFunctionTable(nint table);
        }
    }
}
