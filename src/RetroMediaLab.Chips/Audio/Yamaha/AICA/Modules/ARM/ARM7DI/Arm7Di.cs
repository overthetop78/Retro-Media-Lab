using System.Diagnostics;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private readonly Aica _aica;

    internal Arm7Di(Aica aica) => _aica = aica;

    internal Span<Arm7RegisterPair> Reg
        => MemoryMarshal.Cast<ulong, Arm7RegisterPair>(RegisterStorage.AsSpan())[..(int)RN_ARM_REG_COUNT];
    internal ref uint ArmNextPC => ref Reg[(int)R15_ARM_NEXT].I;

    internal uint* RegisterAddress
    {
        get
        {
            fixed (ulong* registers = RegisterStorage)
                return (uint*)registers;
        }
    }

#if RML_DYNAREC_COUNTERS
    internal Action<long, uint>? ObserveBatch { get; set; }
#endif

    internal void Run(uint samples)
    {
#if RML_DYNAREC_COUNTERS
        var observe = ObserveBatch;
        long start = observe is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        RunSelected(samples);
#if RML_DYNAREC_COUNTERS
        observe?.Invoke(System.Diagnostics.Stopwatch.GetTimestamp() - start, LastAdvancedSamples);
#endif
    }

    internal void Init()
    {
        lock (PortableGate)
        {
            TermPortable();
            Reset();
        }
    }

    internal void Term() => TermPortable();

    internal void Reset()
    {
        Trace.TraceInformation(ResetDiagnostic);
        InvalidatePortableCode();
        _aica.ArmMemory.SourceInterruptPending = false;
        _aica.ArmMemory.SourceInterruptLevel = 0;
        _aica.ArmMemory.ArmInterruptLatched = false;
        _aica.ArmMemory.ArmInterruptLevel = 0;
        _aica.ArmMemory.ArmAcknowledgeRegister = 0;

        Enabled = false;
        Reg.Clear();
        Arm7ClockTicks = 0;
        ArmMode = SupervisorMode;
        Reg[StackPointerRegister].I = ResetStackPointer;
        Reg[(int)RN_PC].I = 0;
        Reg[(int)RN_CPSR].I = 0;
        Reg[(int)R13_IRQ].I = ResetIrqStackPointer;
        Reg[(int)R13_SVC].I = ResetSupervisorStackPointer;
        ArmIrqEnable = true;
        ArmFiqEnable = false;
        UpdateInterruptController();

        Reg[(int)RN_PSR_FLAGS].FLG.C =
            Reg[(int)RN_PSR_FLAGS].FLG.V =
            Reg[(int)RN_PSR_FLAGS].FLG.N =
            Reg[(int)RN_PSR_FLAGS].FLG.Z = false;

        Reg[(int)RN_CPSR].I |= FiqDisableMask;
        CPUUpdateCPSR();
        ArmNextPC = Reg[(int)RN_PC].I;
        Reg[(int)RN_PC].I += CompilationConstants.InstructionBytes;
    }

    internal void Enable(bool enabled)
    {
        if (!Enabled && enabled)
            Reset();
        Enabled = enabled;
    }

}
