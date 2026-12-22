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
            int[] keyReads = [
                Arm7DiCompilationConstants.PointWord,
                Arm7DiCompilationConstants.OpcodeWord,
                Arm7DiCompilationConstants.FetchWord];
            int[] keyWrites = [
                Arm7DiCompilationConstants.ModeWord,
                Arm7DiCompilationConstants.VariantWord];
            int[] modeWords = Enumerable.Range(8, 13)
                .Where(word => word != 15)
                .Concat(Enumerable.Range(26, 20))
                .Append((int)Arm7Register.INTR_PEND).ToArray();

            static Dynarec.FieldSet Fields(IEnumerable<int> words)
                => PortableInstructionEmitter.ServiceFields(words);
            static Dynarec.ServiceEffects Effects(
                IEnumerable<int> reads, IEnumerable<int> writes,
                Dynarec.MemoryEffects memory)
                => new(Fields(reads), Fields(writes), memory,
                    Dynarec.TimingEffects.None, false, false);

            Dynarec.MemoryEffects hardwareMemory = Dynarec.MemoryEffects.Read |
                Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable;
            var fetch = new Dynarec.ServiceEffects(
                Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
                Dynarec.MemoryEffects.Read, Dynarec.TimingEffects.None, false, false);
            var read = new Dynarec.ServiceEffects(
                Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
                hardwareMemory, Dynarec.TimingEffects.None, false, false);
            var write = Effects(
                Enumerable.Range(0, (int)Arm7Register.RN_ARM_REG_COUNT).Concat(keyReads),
                Enumerable.Range(0, (int)Arm7Register.RN_ARM_REG_COUNT).Concat(keyWrites),
                hardwareMemory);
            var updateCpsr = Effects(
                keyReads.Concat([(int)Arm7Register.RN_CPSR, (int)Arm7Register.RN_PSR_FLAGS]),
                keyWrites.Append((int)Arm7Register.RN_CPSR), Dynarec.MemoryEffects.None);
            var savedStatus = Effects(
                keyReads.Append((int)Arm7Register.RN_SPSR),
                keyWrites.Append((int)Arm7Register.RN_SPSR), Dynarec.MemoryEffects.None);
            var mode = Effects(modeWords.Concat(keyReads),
                modeWords.Concat(keyWrites), Dynarec.MemoryEffects.None);
            var exception = Effects(
                modeWords.Concat(keyReads).Append((int)Arm7Register.R15_ARM_NEXT),
                modeWords.Concat(keyWrites).Append((int)Arm7Register.R15_ARM_NEXT),
                Dynarec.MemoryEffects.None);
            var sample = Effects(
                keyReads.Append((int)Arm7Register.CYCL_CNT),
                keyWrites.Concat([(int)Arm7Register.CYCL_CNT, (int)Arm7Register.INTR_PEND]),
                hardwareMemory);

            return new([
                new((int)Arm7DiCompilationConstants.Helper.FetchOpcode,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&FetchOpcodeService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], fetch, true),
                new((int)Arm7DiCompilationConstants.Helper.Read8,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadByteService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new((int)Arm7DiCompilationConstants.Helper.Read16,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadHalfWordService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new((int)Arm7DiCompilationConstants.Helper.Read32,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadWordService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new((int)Arm7DiCompilationConstants.Helper.ReadSigned16,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadSignedHalfWordService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new((int)Arm7DiCompilationConstants.Helper.Write8,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteByteService,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                new((int)Arm7DiCompilationConstants.Helper.Write16,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteHalfWordService,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                new((int)Arm7DiCompilationConstants.Helper.Write32,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteWordService,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                new((int)Arm7DiCompilationConstants.Helper.UpdateCpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&UpdateCpsrService,
                    null, [], updateCpsr, true),
                new((int)Arm7DiCompilationConstants.Helper.RestoreCpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&RestoreCpsrService,
                    null, [], mode, true),
                new((int)Arm7DiCompilationConstants.Helper.MsrCpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteCpsrService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], mode, true),
                new((int)Arm7DiCompilationConstants.Helper.MsrSpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteSpsrService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], savedStatus, true),
                new((int)Arm7DiCompilationConstants.Helper.SoftwareInterrupt,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&SoftwareInterruptService,
                    null, [Dynarec.DataType.I32], exception, true),
                new((int)Arm7DiCompilationConstants.Helper.Undefined,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&UndefinedService,
                    null, [Dynarec.DataType.I32], exception, true),
                new((int)Arm7DiCompilationConstants.Helper.AdvanceSample,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint>)&AdvanceSampleService,
                    Dynarec.DataType.I32, [], sample, true),
                new((int)Arm7DiCompilationConstants.Helper.FetchOpcodePair,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong>)&FetchOpcodePairService,
                    Dynarec.DataType.I64, [Dynarec.DataType.I64], fetch, true)
            ]);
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
