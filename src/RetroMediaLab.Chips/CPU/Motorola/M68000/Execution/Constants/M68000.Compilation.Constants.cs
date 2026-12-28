using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

internal static class M68000NativeConstants
{
    internal enum Point : uint { None, Execute, Transfer, Complete }
    internal enum Helper
    {
        Immediate16, Immediate32, Read8, Read16, Read32, Write8, Write16, Write32,
        ReadPcRelative8, ReadPcRelative16, ReadPcRelative32,
        ChargeClocks, SkipRefresh, Finish, Synchronize, TasWrite, SupervisorAndCheck, ReadUserStack, WriteUserStack,
        ResetTiming, FinishStop, FinishRte, Exception, ConditionalTrap, ConditionalImmediate16, MuluTiming, MulsTiming, DivuTiming, DivsTiming, ConditionalWrite8,
        MemoryReadRegister, MemoryWriteRegister, MemoryRead8, MemoryRead16,
        MemoryReadPc8, MemoryReadPc16, MemoryWrite8, MemoryWrite16, AdvanceInstruction, DecodeInstruction
    }
    internal enum Fault { None, Privilege, DivideZero }
    internal enum ExceptionAction { Trap, TrapN, Illegal, LineA, LineF }
    internal enum Temporary
    {
        Point, SourceValue, DestinationValue, SourceAddress, DestinationAddress,
        Extension, TransferMask, TransferCursor, TransferValue, TransferCycles,
        InstructionGroup, Fault, MemoryValue, WindowReady,
        ExitRequested, ScaledClock, Deadline, FinalEntry, Count
    }

    internal const int DataRegisters = 8;
    internal const int AddressRegisters = 8;
    internal const int RegisterCount = DataRegisters + AddressRegisters;
    internal const int RegisterBytes = RegisterCount * sizeof(uint);
    internal static readonly int CpuStateBytes = Unsafe.SizeOf<Cpu68000State>();
    internal static readonly int TemporaryOffset = checked(RegisterBytes + CpuStateBytes);
    internal static readonly int ModeOffset = checked(TemporaryOffset + (int)Temporary.Count * sizeof(uint)
        + sizeof(ulong) - 1) & -sizeof(ulong);
    internal static readonly int VariantOffset = checked(ModeOffset + sizeof(ulong));
    internal static readonly int NativeEntriesOffset = checked(VariantOffset + sizeof(ulong));
    internal static readonly int StateBytes = checked(NativeEntriesOffset + sizeof(ulong));
    internal static readonly int StorageWords = StateBytes / sizeof(uint);
    internal const ulong RegisterSpace = 1;
    internal const ulong DataReadSpace = 2;
    internal const ulong DataWriteSpace = 3;
    internal const ulong MappedReadSpace = 4;
    internal const ulong DecodeSpace = 5;
    internal const int DecodeAddressBits = sizeof(ushort) * 8 + InstructionAlignmentShift;
    internal const ulong CodeSpace = 7;
    internal const int DispatchAddressBits = 32;
    internal const int InstructionAlignmentShift = 1;
    internal const int ArenaBytes = 16 * 1024 * 1024;
    internal const int GuestAddressBits = 24;
    internal const uint GuestAddressMask = (1u << GuestAddressBits) - 1;
    internal const int BankShift = 16;
    internal const int BankBytes = 1 << BankShift;
    internal const int BankCount = 1 << (GuestAddressBits - BankShift);
    internal const int WriteLimitBytes = BankCount * sizeof(uint);
    internal const int WriteLimitIndexShift = BankShift - 2; // byte offset of the bank's uint
    internal const int RegisterAddressBits = 6;
    internal const int RegisterPageShift = RegisterAddressBits;
    internal const string FrontendId = "69cc934b-0e61-4721-9c4a-78e791b162fd";
    internal const ulong FrontendRevision = 13;
    internal const ulong StateRevision = 5;
    internal const ulong HelperRevision = 4;
    internal const int MaximumBindings = 4096;
    internal const ulong BodyBudget = 1;
    internal const string MemoryError = "Invalid 68000 borrowed memory window.";
    internal const string StateError = "Invalid 68000 native continuation.";

    internal static int StateField(string name)
        => checked(RegisterBytes + (int)Marshal.OffsetOf<Cpu68000State>(name));
    internal static int Scratch(Temporary slot)
        => checked(TemporaryOffset + (int)slot * sizeof(uint));

    internal static readonly int Pc = StateField(nameof(Cpu68000State.pc));
    internal static readonly int PreviousPc = StateField(nameof(Cpu68000State.prev_pc));
    internal static readonly int PrefetchAddress = StateField(nameof(Cpu68000State.pref_addr));
    internal static readonly int PrefetchData = StateField(nameof(Cpu68000State.pref_data));
    internal static readonly int Refresh = StateField(nameof(Cpu68000State.refresh_cycles));
    internal static readonly int Ir = StateField(nameof(Cpu68000State.ir));
    internal static readonly int Cycles = StateField(nameof(Cpu68000State.cycles));
    internal static readonly int Negative = StateField(nameof(Cpu68000State.n_flag));
    internal static readonly int NotZero = StateField(nameof(Cpu68000State.not_z_flag));
    internal static readonly int Overflow = StateField(nameof(Cpu68000State.v_flag));
    internal static readonly int Carry = StateField(nameof(Cpu68000State.c_flag));
    internal static readonly int Extend = StateField(nameof(Cpu68000State.x_flag));
    internal static readonly int Supervisor = StateField(nameof(Cpu68000State.s_flag));
}
