using System;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal static int Bytes(DataType type) => type switch
    {
        DataType.I8 => sizeof(byte),
        DataType.I16 => sizeof(ushort),
        DataType.I32 or DataType.F32 => sizeof(uint),
        DataType.I64 or DataType.F64 => sizeof(ulong),
        DataType.V128 => 2 * sizeof(ulong),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct TranslationLocation
    {
        internal readonly ulong Pc;
        internal readonly ulong Mode;
        internal readonly ulong Variant;
        internal readonly ulong MemoryView;
        internal readonly uint Continuation;
        internal TranslationLocation(ulong pc, ulong mode, ulong variant,
            ulong memoryView, uint continuation = 0)
        {
            Pc = pc; Mode = mode; Variant = variant; MemoryView = memoryView;
            Continuation = continuation;
        }
    }

    internal readonly record struct TranslationIdentity(
        Guid Frontend, ulong Revision, ulong StateLayout, ulong ServiceLayout);

    internal readonly record struct StateField(int Id, int Offset, DataType Type)
    {
        internal void Validate(int stateBytes)
        {
            int bytes = Bytes(Type);
            if (Id < 0 || Offset < 0 || stateBytes < bytes || Offset > stateBytes - bytes)
                throw Errors.Create(ErrorCode.State);
        }
    }

    internal sealed class FieldSet
    {
        private readonly int[] _fields;
        internal bool All { get; }
        internal ReadOnlySpan<int> Fields => _fields;
        internal static FieldSet Empty { get; } = new(false, []);
        internal static FieldSet Every { get; } = new(true, []);

        internal FieldSet(bool all, ReadOnlySpan<int> fields)
        {
            if (all && !fields.IsEmpty)
                throw Errors.Create(ErrorCode.Service);
            _fields = fields.ToArray();
            Array.Sort(_fields);
            for (int i = 0; i < _fields.Length; i++)
                if (_fields[i] < 0 || i != 0 && _fields[i] == _fields[i - 1])
                    throw Errors.Create(ErrorCode.Service);
            All = all;
        }

        internal bool Contains(int id)
            => All || Array.BinarySearch(_fields, id) >= 0;
    }

    internal sealed class ServiceEffects
    {
        internal FieldSet Reads { get; }
        internal FieldSet Writes { get; }
        internal MemoryEffects Memory { get; }
        internal TimingEffects Timing { get; }
        internal bool MayExit { get; }
        internal bool ChangesFloatingEnvironment { get; }

        internal ServiceEffects(FieldSet reads, FieldSet writes,
            MemoryEffects memory, TimingEffects timing, bool mayExit,
            bool changesFloatingEnvironment)
        {
            ArgumentNullException.ThrowIfNull(reads);
            ArgumentNullException.ThrowIfNull(writes);
            if ((memory & ~(MemoryEffects.Read | MemoryEffects.Write |
                MemoryEffects.Mapping | MemoryEffects.Observable)) != 0 ||
                (timing & ~(TimingEffects.Observe | TimingEffects.Advance |
                TimingEffects.Reschedule)) != 0)
                throw Errors.Create(ErrorCode.Service);
            Reads = reads;
            Writes = writes;
            Memory = memory;
            Timing = timing;
            MayExit = mayExit;
            ChangesFloatingEnvironment = changesFloatingEnvironment;
        }

        internal bool IsPure => !Reads.All && Reads.Fields.IsEmpty &&
            !Writes.All && Writes.Fields.IsEmpty && Memory == MemoryEffects.None &&
            Timing == TimingEffects.None && !MayExit && !ChangesFloatingEnvironment;
    }


    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeContext
    {
        internal nint State;
        internal nint Memory;
        internal nint Dispatch;
        internal nint Spills;
        internal nint ReturnAddress;
        internal nint DispatchAddress;
        internal nint ServiceOwner;
        internal nint FaultOwner;
        internal nuint SpillBytes;
        internal ulong Budget;
        internal ulong RunLimit;
        internal ulong Executed;
        internal ulong Committed;
        internal TranslationLocation Location;
        internal int PendingFlags;
        internal ExitReason Reason;
        internal uint ExitMap;
        internal uint HostMxcsr;
        internal uint GuestMxcsr;
        internal ulong HostFpcr;
        internal ulong HostFpsr;
        internal ulong GuestFpcr;
        internal ulong GuestFpsr;
    }

    internal static class LocationOffsets
    {
        internal static readonly int Pc = Offset(nameof(TranslationLocation.Pc));
        internal static readonly int Mode = Offset(nameof(TranslationLocation.Mode));
        internal static readonly int Variant = Offset(nameof(TranslationLocation.Variant));
        internal static readonly int MemoryView = Offset(nameof(TranslationLocation.MemoryView));
        internal static readonly int Continuation = Offset(nameof(TranslationLocation.Continuation));
        private static int Offset(string field)
            => checked((int)Marshal.OffsetOf<TranslationLocation>(field));
    }

    internal static class ContextOffsets
    {
        internal static readonly int State = Offset(nameof(NativeContext.State));
        internal static readonly int Memory = Offset(nameof(NativeContext.Memory));
        internal static readonly int Dispatch = Offset(nameof(NativeContext.Dispatch));
        internal static readonly int Spills = Offset(nameof(NativeContext.Spills));
        internal static readonly int ReturnAddress = Offset(nameof(NativeContext.ReturnAddress));
        internal static readonly int DispatchAddress = Offset(nameof(NativeContext.DispatchAddress));
        internal static readonly int Budget = Offset(nameof(NativeContext.Budget));
        internal static readonly int Executed = Offset(nameof(NativeContext.Executed));
        internal static readonly int Location = Offset(nameof(NativeContext.Location));
        internal static readonly int Pending = Offset(nameof(NativeContext.PendingFlags));
        internal static readonly int Reason = Offset(nameof(NativeContext.Reason));
        internal static readonly int ExitMap = Offset(nameof(NativeContext.ExitMap));
        internal static readonly int HostMxcsr = Offset(nameof(NativeContext.HostMxcsr));
        internal static readonly int GuestMxcsr = Offset(nameof(NativeContext.GuestMxcsr));
        internal static readonly int HostFpcr = Offset(nameof(NativeContext.HostFpcr));
        internal static readonly int HostFpsr = Offset(nameof(NativeContext.HostFpsr));
        internal static readonly int GuestFpcr = Offset(nameof(NativeContext.GuestFpcr));
        internal static readonly int GuestFpsr = Offset(nameof(NativeContext.GuestFpsr));

        private static int Offset(string name)
            => checked((int)Marshal.OffsetOf<NativeContext>(name));
    }
}
