using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal enum DataType : byte { I8, I16, I32, I64, F32, F64, V128 }

    internal enum ExecutionTimingModel : byte { RuntimeBudget, GuestCounter }

    internal enum ExitReason : uint
    {
        None, Budget, Stop, Interrupt, CodeMissing, Invalidated,
        Service, Fault, Unsupported, Pending
    }

    [Flags]
    internal enum Pending : int
    {
        None = 0, Stop = 1, Interrupt = 2, Invalidated = 4, Deadline = 8
    }

    [Flags]
    internal enum MemoryEffects : byte
    {
        None = 0, Read = 1, Write = 2, Mapping = 4, Observable = 8
    }

    [Flags]
    internal enum TimingEffects : byte
    {
        None = 0, Observe = 1, Advance = 2, Reschedule = 4
    }

    internal enum HostArchitecture : byte { X86, X64, Arm64 }

    internal enum HostSystem : byte { Windows, Linux, MacOS }
    [Flags]
    internal enum PageAccess : uint { None = 0, Read = 1, Write = 2, Device = 4 }
    [Flags]
    internal enum BackingFlags : uint { None = 0, ObservedCode = 1 }

    internal enum IrOp : byte
    {
        Constant, Copy, Add, Subtract, Multiply, And, Or, Xor, Not, Negate,
        ShiftLeft, ShiftRight, ShiftArithmetic, RotateRight,
        Equal, LessSigned, LessUnsigned, Select, ZeroExtend, SignExtend, Truncate,
        LoadState, StoreState, LoadMemory, StoreMemory,
        FloatAdd, FloatSubtract, FloatMultiply, FloatDivide, FloatSqrt,
        VectorAnd, VectorOr, VectorXor,
        Service, BudgetGuard, ChargeCycles, Guard,
        // A * B + C with one rounding in the active floating environment.
        FloatMultiplyAdd,
        ReadFloatingStatus, ClearFloatingStatus,
        // Preserve the bit pattern; no arithmetic or floating status changes.
        Bitcast
    }

    [Flags]
    internal enum FloatingStatus : uint
    {
        None = 0, Invalid = 1, DivideByZero = 2, Overflow = 4,
        Underflow = 8, Inexact = 16, InputDenormal = 32
    }

    internal enum TerminalKind : byte { Jump, Branch, Exit }
    internal enum LocationField : byte { Pc, Mode, Variant, MemoryView, Continuation }
    internal enum CallArgumentKind : byte { Value, Context, SpillAddress }
    internal enum CacheImageKind : byte { Region, Entry, MissingCode }
    internal enum FrameActionKind : byte
    {
        PushGeneral, Allocate, SaveVector, SetFrame, PushPairGeneral, SaveVectorPair,
        RestoreGeneral, RestoreVector, Release, PopGeneral, PopPairGeneral,
        RestoreVectorPair, SetStackFromFrame
    }

    internal enum ErrorCode : ushort
    {
        Target = 1, Layout = 2, State = 3, Service = 4, Code = 5,
        Session = 6, Capacity = 7, Graph = 8, SystemFailure = 9, Unwind = 10
    }
}
