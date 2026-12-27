using System;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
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
        internal ulong Executed;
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


}
