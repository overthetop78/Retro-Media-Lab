using System.ComponentModel;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class MacOS
{
    internal sealed unsafe class CodeMapping : Native.CodeMapping
    {
        private readonly nint _region;
        internal CodeMapping(int length) : base(length)
        {
            _region = CreateRegion(length, out nint executable, out int error);
            if (_region == 0) throw new Win32Exception(error);
            if (executable == 0)
            {
                AbortConstruction();
                throw new InvalidOperationException(Native.MappingErrors.NullAddress);
            }
            SetHandle(executable);
        }

        protected override void Copy(int offset, ReadOnlySpan<byte> code)
        {
            fixed (byte* source = code)
            {
                int error = WriteRegion(_region, offset, source, code.Length);
                if (error != 0) throw new Win32Exception(error);
            }
        }

        // The native copy restores write protection and flushes the I-cache.
        protected override void Synchronize(int offset, int length) { }
        protected override bool TryReleaseResources() => DestroyRegion(_region) == 0;

        [DllImport(Native.MappingConstants.MacLibrary, EntryPoint = "rml_jit_region_create",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern nint CreateRegion(int bytes, out nint executable, out int error);
        [DllImport(Native.MappingConstants.MacLibrary, EntryPoint = "rml_jit_region_write",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int WriteRegion(nint region, int offset, byte* source, int bytes);
        [DllImport(Native.MappingConstants.MacLibrary, EntryPoint = "rml_jit_region_destroy",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int DestroyRegion(nint region);
    }
}
