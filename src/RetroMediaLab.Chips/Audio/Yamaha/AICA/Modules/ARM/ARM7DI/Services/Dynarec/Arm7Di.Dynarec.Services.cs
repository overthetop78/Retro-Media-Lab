using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Arm7Register = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableFrontend
    {
        private static Dynarec.ServiceSet CreateServices()
        {
            int[] keyReads = [
                CompilationConstants.PointWord,
                CompilationConstants.OpcodeWord,
                CompilationConstants.FetchWord];
            int[] keyWrites = [
                CompilationConstants.ModeWord,
                CompilationConstants.VariantWord];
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
                new((int)PortableHelper.FetchOpcode,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&FetchOpcodeService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], fetch, true),
                new((int)PortableHelper.Read8,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadByteService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new((int)PortableHelper.Read16,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadHalfWordService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new((int)PortableHelper.Read32,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadWordService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new((int)PortableHelper.ReadSigned16,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadSignedHalfWordService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new((int)PortableHelper.Write8,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteByteService,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                new((int)PortableHelper.Write16,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteHalfWordService,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                new((int)PortableHelper.Write32,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteWordService,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                new((int)PortableHelper.UpdateCpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&UpdateCpsrService,
                    null, [], updateCpsr, true),
                new((int)PortableHelper.RestoreCpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&RestoreCpsrService,
                    null, [], mode, true),
                new((int)PortableHelper.MsrCpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteCpsrService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], mode, true),
                new((int)PortableHelper.MsrSpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteSpsrService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], savedStatus, true),
                new((int)PortableHelper.SoftwareInterrupt,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&SoftwareInterruptService,
                    null, [], exception, true),
                new((int)PortableHelper.Undefined,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&UndefinedService,
                    null, [], exception, true),
                new((int)PortableHelper.AdvanceSample,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint>)&AdvanceSampleService,
                    Dynarec.DataType.I32, [], sample, true),
                new((int)PortableHelper.FetchOpcodePair,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong>)&FetchOpcodePairService,
                    Dynarec.DataType.I64, [Dynarec.DataType.I64], fetch, true)
            ]);
        }
    }
}
