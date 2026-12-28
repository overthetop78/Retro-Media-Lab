using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;
namespace RetroMediaLab.Chips.CPU.Motorola.M68000;
internal sealed partial class C68k
{
    private sealed unsafe partial class PortableFrontend
    {
        private static PortableFrontend Owner(Dynarec.NativeContext* context)
        {
            if (context == null || context->ServiceOwner == 0 ||
                GCHandle.FromIntPtr(context->ServiceOwner).Target is not PortableFrontend frontend)
                throw new InvalidOperationException(C68kConstants.StateError);
            return frontend;
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadWindowByte(Dynarec.NativeContext* context, ulong offset)
        {
            try
            {
                var window = Owner(context)._readWindow;
                if (window is not { } current || offset >= (ulong)current.Memory.Length)
                    throw new InvalidOperationException(C68kConstants.StateError);
                return current.Memory.Span[(int)offset];
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }

        private static Dynarec.ServiceSet CreateServices()
        {
            var hardware = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
                Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
                Dynarec.TimingEffects.None, false, false);
            return new([
                new((int)C68kConstants.Helper.ReadByte,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadByte,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
                new((int)C68kConstants.Helper.ReadWord,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadWord,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
                new((int)C68kConstants.Helper.ReadLong,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadLong,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
                new((int)C68kConstants.Helper.ReadLongDecrement,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadLongDecrement,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
                new((int)C68kConstants.Helper.WriteByte,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteByte,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new((int)C68kConstants.Helper.WriteWord,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteWord,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new((int)C68kConstants.Helper.WriteLong,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteLong,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new((int)C68kConstants.Helper.WriteLongDecrement,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteLongDecrement,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new((int)C68kConstants.Helper.SetExecutionPc,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&SetExecutionPc,
                    null, [Dynarec.DataType.I32], hardware, true),
                new((int)C68kConstants.Helper.ResetSignal,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&ResetSignal,
                    null, [], hardware, true),
                new((int)C68kConstants.Helper.FetchWord,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&FetchWord,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], hardware, true),
                new((int)C68kConstants.Helper.ReadDataRegister,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadDataRegister,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], hardware, true),
                new((int)C68kConstants.Helper.WriteDataRegister,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteDataRegister,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], hardware, true),
                new((int)C68kConstants.Helper.ReadAddressRegister,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadAddressRegister,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], hardware, true),
                new((int)C68kConstants.Helper.WriteAddressRegister,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteAddressRegister,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], hardware, true),
                new((int)C68kConstants.Helper.ReadWindowByte,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadWindowByte,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], hardware, true),
            ]);
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadByte(Dynarec.NativeContext* context, uint address)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                try { return frontend._cpu.ReadByteFast(address); }
                finally { frontend.AfterService(context); }
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);
                return 0;
            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadWord(Dynarec.NativeContext* context, uint address)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                try { return frontend._cpu.ReadWordFast(address); }
                finally { frontend.AfterService(context); }
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);
                return 0;
            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadLong(Dynarec.NativeContext* context, uint address)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                try { return frontend._cpu.ReadLongFast(address); }
                finally { frontend.AfterService(context); }
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);
                return 0;
            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadLongDecrement(Dynarec.NativeContext* context, uint address)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                try { return frontend._cpu.ReadLongDecrementFast(address); }
                finally { frontend.AfterService(context); }
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);
                return 0;
            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteByte(Dynarec.NativeContext* context, uint address, uint value)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                try { frontend._cpu.WriteByteFast(address, value); }
                finally { frontend.AfterService(context); }
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteWord(Dynarec.NativeContext* context, uint address, uint value)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                try { frontend._cpu.WriteWordFast(address, value); }
                finally { frontend.AfterService(context); }
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteLong(Dynarec.NativeContext* context, uint address, uint value)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                try { frontend._cpu.WriteLongFast(address, value); }
                finally { frontend.AfterService(context); }
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteLongDecrement(Dynarec.NativeContext* context, uint address, uint value)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                try { frontend._cpu.WriteLongDecrementFast(address, value); }
                finally { frontend.AfterService(context); }
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void SetExecutionPc(Dynarec.NativeContext* context, uint address)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                try { frontend._cpu.SetExecutionProgramCounter(ref frontend._cpu._jitExecutionPc, address); }
                finally { frontend.AfterService(context); }
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void ResetSignal(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                try { frontend._cpu._resetCallback(); }
                finally { frontend.AfterService(context); }
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint FetchWord(Dynarec.NativeContext* context, ulong address)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                try { return frontend._cpu.FetchWord(checked((uint)address)); }
                finally { frontend.AfterService(context); }
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);
                return 0;
            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadDataRegister(Dynarec.NativeContext* context, ulong address)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                try { return frontend._cpu._data[RegisterIndex(address)]; }
                finally { frontend.AfterService(context); }
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);
                return 0;
            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteDataRegister(Dynarec.NativeContext* context, ulong address, uint value)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                try { frontend._cpu._data[RegisterIndex(address)] = value; }
                finally { frontend.AfterService(context); }
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadAddressRegister(Dynarec.NativeContext* context, ulong address)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                try { return frontend._cpu._address[RegisterIndex(address)]; }
                finally { frontend.AfterService(context); }
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);
                return 0;
            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteAddressRegister(Dynarec.NativeContext* context, ulong address, uint value)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                try { frontend._cpu._address[RegisterIndex(address)] = value; }
                finally { frontend.AfterService(context); }
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }
    }
}
