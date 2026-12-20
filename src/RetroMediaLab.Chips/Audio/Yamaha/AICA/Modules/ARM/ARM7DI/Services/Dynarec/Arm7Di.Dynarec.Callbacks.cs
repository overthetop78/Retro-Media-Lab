using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Arm7DiCompilationConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7DiCompilationConstants;
using Arm7Register = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableFrontend
    {
        private static Arm7Di Cpu(Dynarec.NativeContext* context)
        {
            if (context == null || context->ServiceOwner == 0 ||
                GCHandle.FromIntPtr(context->ServiceOwner).Target is not PortableFrontend frontend)
                throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
            return frontend._cpu;
        }

        private static Dynarec.ServiceSet CreateServices()
        {
            var hardware = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
                Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
                Dynarec.TimingEffects.None, false, false);
            return new([
                new((int)Arm7DiCompilationConstants.Helper.Read8,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadByteService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
                new((int)Arm7DiCompilationConstants.Helper.Read16,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadHalfWordService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
                new((int)Arm7DiCompilationConstants.Helper.Read32,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadWordService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
                new((int)Arm7DiCompilationConstants.Helper.ReadSigned16,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadSignedHalfWordService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
                new((int)Arm7DiCompilationConstants.Helper.Write8,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteByteService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new((int)Arm7DiCompilationConstants.Helper.Write16,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteHalfWordService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new((int)Arm7DiCompilationConstants.Helper.Write32,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteWordService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new((int)Arm7DiCompilationConstants.Helper.UpdateCpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&UpdateCpsrService,
                    null, [], hardware, true),
                new((int)Arm7DiCompilationConstants.Helper.RestoreCpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&RestoreCpsrService,
                    null, [], hardware, true),
                new((int)Arm7DiCompilationConstants.Helper.MsrCpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteCpsrService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new((int)Arm7DiCompilationConstants.Helper.MsrSpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteSpsrService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new((int)Arm7DiCompilationConstants.Helper.SoftwareInterrupt,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&SoftwareInterruptService,
                    null, [Dynarec.DataType.I32], hardware, true),
                new((int)Arm7DiCompilationConstants.Helper.Undefined,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&UndefinedService,
                    null, [Dynarec.DataType.I32], hardware, true)
            ]);
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadByteService(Dynarec.NativeContext* context, uint address)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { return cpu.CPUReadByte(address); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadHalfWordService(Dynarec.NativeContext* context, uint address)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { return cpu.CPUReadHalfWord(address); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadWordService(Dynarec.NativeContext* context, uint address)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { return cpu.CPUReadMemory(address); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadSignedHalfWordService(Dynarec.NativeContext* context, uint address)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { return unchecked((uint)cpu.CPUReadHalfWordSigned(address)); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteByteService(Dynarec.NativeContext* context, uint address, uint value)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { cpu.CPUWriteByte(address, unchecked((byte)value)); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteHalfWordService(Dynarec.NativeContext* context, uint address, uint value)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { cpu.CPUWriteHalfWord(address, unchecked((ushort)value)); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteWordService(Dynarec.NativeContext* context, uint address, uint value)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { cpu.CPUWriteMemory(address, value); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void UpdateCpsrService(Dynarec.NativeContext* context)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { cpu.CPUUpdateCPSR(); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void RestoreCpsrService(Dynarec.NativeContext* context)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { cpu.CPUSwitchMode((int)(cpu.Reg[(int)Arm7Register.RN_SPSR].I & 31), false); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteCpsrService(Dynarec.NativeContext* context, uint value, uint mask)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { cpu.ApplyPortableStatus(value, mask, false); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteSpsrService(Dynarec.NativeContext* context, uint value, uint mask)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { cpu.ApplyPortableStatus(value, mask, true); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void SoftwareInterruptService(Dynarec.NativeContext* context, uint instruction)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { cpu.CPUSoftwareInterrupt(unchecked((int)instruction)); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void UndefinedService(Dynarec.NativeContext* context, uint instruction)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { cpu.UndefinedDispatchOpcode(instruction); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
    }
}
