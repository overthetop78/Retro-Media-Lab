using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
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
                throw new InvalidOperationException();
            return frontend._cpu;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint AdvanceSampleService(Dynarec.NativeContext* context)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { return cpu.AdvanceNativeSample(); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint FetchOpcodeService(Dynarec.NativeContext* context, ulong address)
        {
            try { return Cpu(context).CPUReadMemoryQuick(unchecked((uint)address)); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadByteService(Dynarec.NativeContext* context, ulong address)
        {
            try { return Cpu(context).CPUReadByte(unchecked((uint)address)); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadHalfWordService(Dynarec.NativeContext* context, ulong address)
        {
            try { return Cpu(context).CPUReadHalfWord(unchecked((uint)address)); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadWordService(Dynarec.NativeContext* context, ulong address)
        {
            try { return Cpu(context).CPUReadMemory(unchecked((uint)address)); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadSignedHalfWordService(
            Dynarec.NativeContext* context, ulong address)
        {
            try
            {
                return unchecked((uint)Cpu(context).CPUReadHalfWordSigned(
                    unchecked((uint)address)));
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static ulong FetchOpcodePairService(
            Dynarec.NativeContext* context, ulong address)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                uint first = cpu.CPUReadMemoryQuick(unchecked((uint)address));
                uint second = cpu.CPUReadMemoryQuick(
                    unchecked((uint)address + sizeof(uint)));
                return first | ((ulong)second << 32);
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);
                return 0;
            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteByteService(Dynarec.NativeContext* context, ulong address, uint value)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { cpu.CPUWriteByte(unchecked((uint)address), unchecked((byte)value)); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteHalfWordService(Dynarec.NativeContext* context, ulong address, uint value)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { cpu.CPUWriteHalfWord(unchecked((uint)address), unchecked((ushort)value)); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteWordService(Dynarec.NativeContext* context, ulong address, uint value)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { cpu.CPUWriteMemory(unchecked((uint)address), value); }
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
        private static void SoftwareInterruptService(Dynarec.NativeContext* context)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { cpu.CPUSoftwareInterrupt(); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void UndefinedService(Dynarec.NativeContext* context)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                try { cpu.CPUUndefinedException(); }
                finally { context->Location = cpu.GetPortableKey(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
    }
}
