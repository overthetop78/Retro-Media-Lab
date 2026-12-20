using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private static readonly ulong[] RegisterStorage =
        GC.AllocateArray<ulong>(Arm7JitConstants.StateWords / 2, pinned: true);
    internal static Span<Arm7RegisterPair> Reg
        => MemoryMarshal.Cast<ulong, Arm7RegisterPair>(RegisterStorage.AsSpan())[..(int)RN_ARM_REG_COUNT];
    internal static ref uint ArmNextPC => ref Reg[(int)R15_ARM_NEXT].I;

    internal static uint* RegisterAddress
    {
        get
        {
            fixed (ulong* registers = RegisterStorage)
                return (uint*)registers;
        }
    }

    private static uint CPUReadMemoryQuick(uint address) => *(uint*)&AicaInterface.Ram[address & AicaInterface.RamMask];
    private static byte CPUReadByte(uint address) => AicaArmMemory.ReadMemory<byte>(address);
    private static uint CPUReadMemory(uint address) => AicaArmMemory.ReadMemory<uint>(address);
    private static ushort CPUReadHalfWord(uint address) => AicaArmMemory.ReadMemory<ushort>(address);
    private static short CPUReadHalfWordSigned(uint address) => unchecked((short)AicaArmMemory.ReadMemory<ushort>(address));
    private static void CPUWriteMemory(uint address, uint data) => AicaArmMemory.WriteMemory(address, data);
    private static void CPUWriteHalfWord(uint address, ushort data) => AicaArmMemory.WriteMemory(address, data);
    private static void CPUWriteByte(uint address, byte data) => AicaArmMemory.WriteMemory(address, data);
    private static int CPUUpdateTicksAccessSeq32(uint address) => 1;
    private static int CPUUpdateTicksAccess32(uint address) => 1;
    private static int CPUUpdateTicksAccess16(uint address) => 1;

    private static void CPUSwap(ref uint a, ref uint b)
    {
        uint c = b;
        b = a;
        a = c;
    }

    internal static bool ArmIrqEnable;
    internal static bool ArmFiqEnable;
    internal static int ArmMode;
    internal static bool Enabled;
    internal static int Arm7ClockTicks;
    internal static readonly byte[] CpuBitsSet = new byte[256];

    static Arm7Di()
    {
        for (int i = 0; i < CpuBitsSet.Length; i++)
        {
            int count = 0;
            for (int j = 0; j < 8; j++)
                if ((i & (1 << j)) != 0)
                    count++;

            CpuBitsSet[i] = (byte)count;
        }
    }


    private static void RunInterpreter(uint cycleCount)
    {
        if (!Enabled)
            return;

        Arm7ClockTicks = unchecked(Arm7ClockTicks - (int)cycleCount);
        while (Arm7ClockTicks < 0)
        {
            if (Reg[(int)INTR_PEND].I != 0)
                CPUFiq();

            Reg[15].I = ArmNextPC + 8;
            ExecuteInstruction(0, ref Arm7ClockTicks, readOpcode: true);
        }
    }

    internal static void AvoidRaceCondition()
    {
        if (UseDynarec && RetroMediaLab.Chips.Common.Dynarec.Native.Platform.IsSupported)
            Reg[(int)CYCL_CNT].I = unchecked((uint)Math.Max(unchecked((int)Reg[(int)CYCL_CNT].I), 50));
        else
            Arm7ClockTicks = Math.Min(Arm7ClockTicks, -50);
    }

    internal static void Run(uint samples) => RunSelected(samples);

    internal static void Init()
    {
        lock (PortableGate)
        {
            TermPortable();
            Reset();
        }
    }

    internal static void Term() => TermPortable();

    private static void CPUSwitchMode(int mode, bool saveState)
    {
        CPUUpdateCPSR();

        switch (ArmMode)
        {
            case 0x10:
            case 0x1F:
                Reg[(int)R13_USR].I = Reg[13].I;
                Reg[(int)R14_USR].I = Reg[14].I;
                Reg[(int)RN_SPSR].I = Reg[(int)RN_CPSR].I;
                break;
            case 0x11:
                CPUSwap(ref Reg[(int)R8_FIQ].I, ref Reg[8].I);
                CPUSwap(ref Reg[(int)R9_FIQ].I, ref Reg[9].I);
                CPUSwap(ref Reg[(int)R10_FIQ].I, ref Reg[10].I);
                CPUSwap(ref Reg[(int)R11_FIQ].I, ref Reg[11].I);
                CPUSwap(ref Reg[(int)R12_FIQ].I, ref Reg[12].I);
                Reg[(int)R13_FIQ].I = Reg[13].I;
                Reg[(int)R14_FIQ].I = Reg[14].I;
                Reg[(int)SPSR_FIQ].I = Reg[(int)RN_SPSR].I;
                break;
            case 0x12:
                Reg[(int)R13_IRQ].I = Reg[13].I;
                Reg[(int)R14_IRQ].I = Reg[14].I;
                Reg[(int)SPSR_IRQ].I = Reg[(int)RN_SPSR].I;
                break;
            case 0x13:
                Reg[(int)R13_SVC].I = Reg[13].I;
                Reg[(int)R14_SVC].I = Reg[14].I;
                Reg[(int)SPSR_SVC].I = Reg[(int)RN_SPSR].I;
                break;
            case 0x17:
                Reg[(int)R13_ABT].I = Reg[13].I;
                Reg[(int)R14_ABT].I = Reg[14].I;
                Reg[(int)SPSR_ABT].I = Reg[(int)RN_SPSR].I;
                break;
            case 0x1B:
                Reg[(int)R13_UND].I = Reg[13].I;
                Reg[(int)R14_UND].I = Reg[14].I;
                Reg[(int)SPSR_UND].I = Reg[(int)RN_SPSR].I;
                break;
        }

        uint cpsr = Reg[(int)RN_CPSR].I;
        uint spsr = Reg[(int)RN_SPSR].I;

        switch (mode)
        {
            case 0x10:
            case 0x1F:
                Reg[13].I = Reg[(int)R13_USR].I;
                Reg[14].I = Reg[(int)R14_USR].I;
                Reg[(int)RN_CPSR].I = spsr;
                break;
            case 0x11:
                CPUSwap(ref Reg[8].I, ref Reg[(int)R8_FIQ].I);
                CPUSwap(ref Reg[9].I, ref Reg[(int)R9_FIQ].I);
                CPUSwap(ref Reg[10].I, ref Reg[(int)R10_FIQ].I);
                CPUSwap(ref Reg[11].I, ref Reg[(int)R11_FIQ].I);
                CPUSwap(ref Reg[12].I, ref Reg[(int)R12_FIQ].I);
                Reg[13].I = Reg[(int)R13_FIQ].I;
                Reg[14].I = Reg[(int)R14_FIQ].I;
                if (saveState)
                    Reg[(int)RN_SPSR].I = cpsr;
                else
                    Reg[(int)RN_SPSR].I = Reg[(int)SPSR_FIQ].I;
                break;
            case 0x12:
                Reg[13].I = Reg[(int)R13_IRQ].I;
                Reg[14].I = Reg[(int)R14_IRQ].I;
                Reg[(int)RN_CPSR].I = spsr;
                if (saveState)
                    Reg[(int)RN_SPSR].I = cpsr;
                else
                    Reg[(int)RN_SPSR].I = Reg[(int)SPSR_IRQ].I;
                break;
            case 0x13:
                Reg[13].I = Reg[(int)R13_SVC].I;
                Reg[14].I = Reg[(int)R14_SVC].I;
                Reg[(int)RN_CPSR].I = spsr;
                if (saveState)
                    Reg[(int)RN_SPSR].I = cpsr;
                else
                    Reg[(int)RN_SPSR].I = Reg[(int)SPSR_SVC].I;
                break;
            case 0x17:
                Reg[13].I = Reg[(int)R13_ABT].I;
                Reg[14].I = Reg[(int)R14_ABT].I;
                Reg[(int)RN_CPSR].I = spsr;
                if (saveState)
                    Reg[(int)RN_SPSR].I = cpsr;
                else
                    Reg[(int)RN_SPSR].I = Reg[(int)SPSR_ABT].I;
                break;
            case 0x1B:
                Reg[13].I = Reg[(int)R13_UND].I;
                Reg[14].I = Reg[(int)R14_UND].I;
                Reg[(int)RN_CPSR].I = spsr;
                if (saveState)
                    Reg[(int)RN_SPSR].I = cpsr;
                else
                    Reg[(int)RN_SPSR].I = Reg[(int)SPSR_UND].I;
                break;
            default:
                Trace.TraceError($"Unsupported ARM mode {mode:x2}");
                Enabled = false;
                break;
        }
        ArmMode = mode;
        CPUUpdateFlags();
        CPUUpdateCPSR();
    }

    internal static void CPUUpdateCPSR()
    {
        Arm7RegisterPair cpsr = default;
        cpsr.I = Reg[(int)RN_CPSR].I & 0x40;
        cpsr.PSR.NZCV = Reg[(int)RN_PSR_FLAGS].FLG.NZCV;
        if (!ArmFiqEnable)
            cpsr.I |= 0x40;
        if (!ArmIrqEnable)
            cpsr.I |= 0x80;
        cpsr.PSR.M = (uint)ArmMode;
        Reg[(int)RN_CPSR].I = cpsr.I;
    }

    private static void CPUUpdateFlags()
    {
        uint cpsr = Reg[(int)RN_CPSR].I;
        Reg[(int)RN_PSR_FLAGS].FLG.NZCV = Reg[(int)RN_CPSR].PSR.NZCV;
        ArmIrqEnable = (cpsr & 0x80) == 0;
        ArmFiqEnable = (cpsr & 0x40) == 0;
        UpdateInterruptController();
    }

    private static void CPUSoftwareInterrupt(int comment)
    {
        uint pc = Reg[(int)R15_ARM_NEXT].I + 4;
        CPUSwitchMode(0x13, true);
        Reg[14].I = pc;
        ArmIrqEnable = false;
        ArmNextPC = 0x08;
    }

    private static void CPUUndefinedException()
    {
        Trace.TraceWarning("arm7: CPUUndefinedException(). SOMETHING WENT WRONG");
        uint pc = Reg[(int)R15_ARM_NEXT].I + 4;
        CPUSwitchMode(0x1B, true);
        Reg[14].I = pc;
        ArmIrqEnable = false;
        ArmNextPC = 0x04;
    }

    internal static void Reset()
    {
        Trace.TraceInformation("AICA ARM Reset");
        InvalidatePortableCode();
        AicaArmMemory.AicaInterrupt = false;
        AicaArmMemory.AicaRegisterL = 0;
        AicaArmMemory.E68kOutput = false;
        AicaArmMemory.E68kRegisterL = 0;
        AicaArmMemory.E68kRegisterM = 0;

        Enabled = false;
        Reg.Clear();
        ArmMode = 0x13;
        Reg[13].I = 0x03007F00;
        Reg[15].I = 0;
        Reg[(int)RN_CPSR].I = 0;
        Reg[(int)R13_IRQ].I = 0x03007FA0;
        Reg[(int)R13_SVC].I = 0x03007FE0;
        ArmIrqEnable = true;
        ArmFiqEnable = false;
        UpdateInterruptController();

        Reg[(int)RN_PSR_FLAGS].FLG.C =
            Reg[(int)RN_PSR_FLAGS].FLG.V =
            Reg[(int)RN_PSR_FLAGS].FLG.N =
            Reg[(int)RN_PSR_FLAGS].FLG.Z = false;

        Reg[(int)RN_CPSR].I |= 0x40;
        CPUUpdateCPSR();
        ArmNextPC = Reg[15].I;
        Reg[15].I += 4;
    }

    internal static void CPUFiq()
    {
        uint pc = Reg[(int)R15_ARM_NEXT].I + 4;
        CPUSwitchMode(0x11, true);
        Reg[14].I = pc;
        ArmIrqEnable = false;
        ArmFiqEnable = false;
        UpdateInterruptController();
        ArmNextPC = 0x1C;
    }

    internal static void Enable(bool enabled)
    {
        if (!Enabled && enabled)
            Reset();
        Enabled = enabled;
    }

    internal static void UpdateInterruptController()
    {
        Reg[(int)INTR_PEND].I = AicaArmMemory.E68kOutput && ArmFiqEnable ? 1u : 0u;
    }

}
