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
        MemoryReadPc8, MemoryReadPc16, MemoryWrite8, MemoryWrite16
    }
    internal enum Fault { None, Privilege, DivideZero }
    internal enum ExceptionAction { Trap, TrapN, Illegal, LineA, LineF }
    internal enum Temporary
    {
        Point, SourceValue, DestinationValue, SourceAddress, DestinationAddress,
        Extension, TransferMask, TransferCursor, TransferValue, TransferCycles,
        LatchedOpcode, InstructionGroup, Fault, MemoryValue, WindowReady, Count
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
    internal const int OpcodeShift = sizeof(byte) * 8;
    internal const int GroupShift = OpcodeShift + sizeof(ushort) * 8;
    internal const ulong RegisterSpace = 1;
    internal const ulong DataReadSpace = 2;
    internal const ulong DataWriteSpace = 3;
    internal const ulong MappedReadSpace = 4;
    internal const ulong CodeSpace = 7;
    internal const int DispatchAddressBits = 32;
    internal const int InstructionAlignmentShift = 1;
    internal const int ArenaBytes = 16 * 1024 * 1024;
    internal const int GuestAddressBits = 24;
    internal const uint GuestAddressMask = (1u << GuestAddressBits) - 1;
    internal const int BankShift = 16;
    internal const int BankBytes = 1 << BankShift;
    internal const int BankCount = 1 << (GuestAddressBits - BankShift);
    internal enum WindowKind { DataRead, DataWrite, MappedRead }
    internal const int WindowKinds = 3;
    internal const int WindowSlots = BankCount * WindowKinds;
    internal const int WindowPageShift = 10;
    internal const int WindowPageBytes = 1 << WindowPageShift;
    internal const int PagesPerBank = BankBytes / WindowPageBytes;
    internal const int RegisterAddressBits = 6;
    internal const int RegisterPageShift = RegisterAddressBits;
    internal const string FrontendId = "69cc934b-0e61-4721-9c4a-78e791b162fd";
    internal const ulong FrontendRevision = 3;
    internal const ulong StateRevision = 2;
    internal const ulong HelperRevision = 2;
    internal const int MaximumBindings = 4096;
    internal const ulong BodyBudget = 1;
    internal const string MemoryError = "Invalid 68000 borrowed memory window.";
    internal const string StateError = "Invalid 68000 native continuation.";

    internal static int StateField(string name)
        => checked(RegisterBytes + (int)Marshal.OffsetOf<Cpu68000State>(name));
    internal static int Scratch(Temporary slot)
        => checked(TemporaryOffset + (int)slot * sizeof(uint));

    internal static readonly int Pc = StateField(nameof(Cpu68000State.pc));
    internal static readonly int Ir = StateField(nameof(Cpu68000State.ir));
    internal static readonly int Cycles = StateField(nameof(Cpu68000State.cycles));
    internal static readonly int Negative = StateField(nameof(Cpu68000State.n_flag));
    internal static readonly int NotZero = StateField(nameof(Cpu68000State.not_z_flag));
    internal static readonly int Overflow = StateField(nameof(Cpu68000State.v_flag));
    internal static readonly int Carry = StateField(nameof(Cpu68000State.c_flag));
    internal static readonly int Extend = StateField(nameof(Cpu68000State.x_flag));
    internal static readonly int Supervisor = StateField(nameof(Cpu68000State.s_flag));
}
